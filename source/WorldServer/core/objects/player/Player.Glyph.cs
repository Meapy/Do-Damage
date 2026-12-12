using System;
using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Adept: glyphs drawn with their feet.
    //
    // <Activate duration impactDamage maxDistance>DrawGlyph</Activate> (the Adept's quills, on the
    // item's <Cooldown>, which the server holds them to): for `duration` the Adept is Speedy and
    // leaves a line of light where they walk, its last `maxDistance` tiles. Crossing their own line
    // closes a loop of it into a glyph, which strikes every enemy inside for `impactDamage` and
    // slows it. Up to GlyphMax a cast, each GlyphStepPercent harder than the first; the last is the
    // Grand Glyph, which breaks their armor too and ends the line. A line whose time runs out with
    // no glyph closed is tied off instead: straight from the Adept back to its far end, for
    // GlyphKnotPercent of the damage. A loop takes at least GlyphMinLine of line and GlyphMinArea
    // tiles inside, so pacing on the spot closes nothing.
    //
    // The line is where the Adept's Moves put them (MoveHandler calls GlyphMove). Those come about
    // ten a second, so a line passing within GlyphReach of itself counts as crossed. A teleport or
    // another world breaks it.
    //
    // While drawing, the stat (StatDataType.Glyph, GlyphStat) goes to everyone: the Rust client
    // draws the line itself, from where it saw the Adept walk (particles/glyph.rs). A closed glyph
    // is a Relic look: LOOK_GLYPH (pos1 where the line crossed, Duration how much line it took, in
    // hundredths of a tile, pos2.x the radius of a circle of its area, ObjectType GlyphLookCode); a
    // line ending with nothing inside is LOOK_GLYPH_FADE.
    public partial class Player
    {
        public const int QuillSlotType = 138;
        public const int LOOK_GLYPH = 125, LOOK_GLYPH_FADE = 126;
        public const int GlyphMax = 3;
        public const int GlyphStepPercent = 30, GlyphKnotPercent = 60;
        public const float GlyphMinLine = 7, GlyphMinArea = 1.5f;
        public const float GlyphReach = 0.5f;
        // an enemy this close outside the line is caught too: they're wider than a point
        public const float GlyphEdge = 0.4f;
        public const int GlyphSlowMs = 1500, GlyphBreakMs = 3000;
        // further than this between two Moves is no walk (a late one at full speed is some 7 tiles)
        public const float GlyphLeap = 8;
        // the glyph flares this long before it strikes
        public const int GlyphStrikeMs = 120;

        // the quills' colours by tier; glyph.rs knows them too
        public static readonly uint[] QuillColors =
        {
            0xFFC8D8FF, 0xFF8FE0C8, 0xFFFFB870, 0xFF70C8FF, 0xFFC890FF,
            0xFFFF80B0, 0xFF70FFD0, 0xFFFFD860, 0xFFB8A0FF,
        };

        // The line of light as it's drawn: the points walked, oldest first, at most Reach long.
        public sealed class GlyphLine
        {
            public readonly List<(float X, float Y)> Points = new List<(float X, float Y)>();
            public readonly float Reach;

            public GlyphLine(float x, float y, float reach)
            {
                Reach = reach;
                Points.Add((x, y));
            }

            // On to (x, y): the loop this closes, or null. What's left of the line then starts
            // where it crossed.
            public List<(float X, float Y)> Walk(float x, float y)
            {
                if (Dist(Points[^1], (x, y)) < 0.05f)
                    return null;
                Points.Add((x, y));
                Trim();
                var (loop, at) = FindLoop();
                if (loop == null)
                    return null;
                Points.Clear();
                Points.Add(at);
                if (Dist(at, (x, y)) >= 0.05f)
                    Points.Add((x, y));
                return loop;
            }

            // tied off: the whole line and the straight way back, or null if too little is inside
            public List<(float X, float Y)> Knot() =>
                GlyphLength(Points) >= GlyphMinLine && GlyphArea(Points) >= GlyphMinArea ? new List<(float X, float Y)>(Points) : null;

            private void Trim()
            {
                var over = GlyphLength(Points) - Reach;
                while (over > 0 && Points.Count > 2)
                {
                    var step = Dist(Points[0], Points[1]);
                    if (step > over)
                    {
                        var t = over / step;
                        Points[0] = (Points[0].X + (Points[1].X - Points[0].X) * t, Points[0].Y + (Points[1].Y - Points[0].Y) * t);
                        return;
                    }
                    Points.RemoveAt(0);
                    over -= step;
                }
            }

            // the loop the newest step closes: of every earlier step it crosses or passes within
            // GlyphReach of, the one with the most inside
            private (List<(float X, float Y)> Loop, (float X, float Y) At) FindLoop()
            {
                var n = Points.Count;
                if (n < 4)
                    return (null, default);
                var (a, b) = (Points[n - 2], Points[n - 1]);
                List<(float X, float Y)> best = null;
                var bestArea = 0f;
                (float X, float Y) at = default;
                // how much line lies between an earlier step's end and the newest step's start
                var between = 0f;
                for (var i = n - 3; i >= 0; i--)
                {
                    var (c, d) = (Points[i], Points[i + 1]);
                    var step = Dist(c, d);
                    if (between + step + Dist(a, b) >= GlyphMinLine && Meets(a, b, c, d, out var p))
                    {
                        var loop = new List<(float X, float Y)> { p };
                        for (var k = i + 1; k < n - 1; k++)
                            loop.Add(Points[k]);
                        var area = GlyphArea(loop);
                        if (GlyphLength(loop, true) >= GlyphMinLine && area >= GlyphMinArea && area > bestArea)
                            (best, bestArea, at) = (loop, area, p);
                    }
                    between += step;
                }
                return (best, at);
            }

            // steps a-b and c-d cross, or come within GlyphReach: `p` where, on c-d
            private static bool Meets((float X, float Y) a, (float X, float Y) b, (float X, float Y) c, (float X, float Y) d, out (float X, float Y) p)
            {
                var (rx, ry, sx, sy) = (b.X - a.X, b.Y - a.Y, d.X - c.X, d.Y - c.Y);
                var cross = rx * sy - ry * sx;
                if (MathF.Abs(cross) > 1e-6f)
                {
                    var t = ((c.X - a.X) * sy - (c.Y - a.Y) * sx) / cross;
                    var u = ((c.X - a.X) * ry - (c.Y - a.Y) * rx) / cross;
                    if (t >= 0 && t <= 1 && u >= 0 && u <= 1)
                    {
                        p = (c.X + sx * u, c.Y + sy * u);
                        return true;
                    }
                }
                // not crossing: the nearest they come is at one of their ends
                p = Nearest(b, c, d);
                var near = Dist(b, p);
                foreach (var end in new[] { c, d })
                {
                    var off = Dist(end, Nearest(end, a, b));
                    if (off < near)
                        (near, p) = (off, end);
                }
                return near <= GlyphReach;
            }
        }

        private static float Dist((float X, float Y) a, (float X, float Y) b) =>
            MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        // the point of the step c-d nearest `p`
        private static (float X, float Y) Nearest((float X, float Y) p, (float X, float Y) c, (float X, float Y) d)
        {
            var (sx, sy) = (d.X - c.X, d.Y - c.Y);
            var len = sx * sx + sy * sy;
            var u = len < 1e-9f ? 0 : Math.Clamp(((p.X - c.X) * sx + (p.Y - c.Y) * sy) / len, 0, 1);
            return (c.X + sx * u, c.Y + sy * u);
        }

        public static float GlyphLength(List<(float X, float Y)> line, bool closed = false)
        {
            var len = 0f;
            for (var i = 1; i < line.Count; i++)
                len += Dist(line[i - 1], line[i]);
            return closed && line.Count > 1 ? len + Dist(line[^1], line[0]) : len;
        }

        // what's inside the loop, in square tiles; never more than the box round it, so small laps
        // walked over and over don't add up to a big one
        public static float GlyphArea(List<(float X, float Y)> loop)
        {
            var sum = 0f;
            var (x0, y0, x1, y1) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            for (var i = 0; i < loop.Count; i++)
            {
                var (a, b) = (loop[i], loop[(i + 1) % loop.Count]);
                sum += (a.X - loop[0].X) * (b.Y - loop[0].Y) - (b.X - loop[0].X) * (a.Y - loop[0].Y);
                (x0, y0, x1, y1) = (Math.Min(x0, a.X), Math.Min(y0, a.Y), Math.Max(x1, a.X), Math.Max(y1, a.Y));
            }
            return loop.Count < 3 ? 0 : Math.Min(MathF.Abs(sum) / 2, (x1 - x0) * (y1 - y0));
        }

        // inside the loop (however many times it goes round), or within GlyphEdge of it
        public static bool GlyphHolds(List<(float X, float Y)> loop, float x, float y)
        {
            var turns = 0;
            for (int i = 0, j = loop.Count - 1; i < loop.Count; j = i++)
            {
                var (a, b) = (loop[j], loop[i]);
                if (Dist((x, y), Nearest((x, y), a, b)) <= GlyphEdge)
                    return true;
                var side = (b.X - a.X) * (y - a.Y) - (x - a.X) * (b.Y - a.Y);
                if (a.Y <= y && b.Y > y && side > 0)
                    turns++;
                else if (a.Y > y && b.Y <= y && side < 0)
                    turns--;
            }
            return turns != 0;
        }

        // What the `closed`-th glyph of a cast does (1 to GlyphMax), in percent of the quill's
        // damage; 0 a line tied off.
        public static int GlyphPercent(int closed) =>
            closed <= 0 ? GlyphKnotPercent : 100 + GlyphStepPercent * (Math.Min(closed, GlyphMax) - 1);

        // The stat while drawing: 1 + 2 x the glyphs closed + 8 x the tier + 256 x how long the
        // line may be, in tiles.
        public static int GlyphStat(int closed, int tier, float reach) =>
            1 + 2 * Math.Clamp(closed, 0, GlyphMax) + 8 * Math.Clamp(tier, 0, 15) + 256 * (int)MathF.Round(reach);

        // The look's ObjectType: the tier + 16 x which glyph it was (0 a line tied off).
        public static ushort GlyphLookCode(int tier, int closed) =>
            (ushort)(Math.Clamp(tier, 0, 15) + 16 * Math.Clamp(closed, 0, GlyphMax));

        private sealed class Drawing
        {
            public World World;
            public GlyphLine Line;
            public int Damage, Tier, Closed;
            public uint Color;
            public long Until;
        }

        private Drawing _drawing;
        private StatTypeValue<int> _glyph;
        // the line being drawn (GlyphStat; 0 none)
        public int Glyph
        {
            get => _glyph.GetValue();
            private set => _glyph.SetValue(value);
        }

        private void AEDrawGlyph(Item item, ActivateEffect eff)
        {
            var world = World;
            if (world == null)
                return;
            // drawing already (the cooldown should never let it): nothing, the cast given back
            if (_drawing != null && _drawing.World == world)
            {
                Mana = Math.Min(Mana + item.MpCost, Stats[1]);
                return;
            }
            // an untiered quill looks as grand as the last tier
            var tier = item.Tier < 0 ? QuillColors.Length - 1 : Math.Clamp(item.Tier, 0, QuillColors.Length - 1);
            var ms = eff.DurationMS > 0 ? eff.DurationMS : 4000;
            var reach = eff.MaximumDistance > 0 ? eff.MaximumDistance : 16;
            _drawing = new Drawing
            {
                World = world,
                Line = new GlyphLine(X, Y, reach),
                Damage = AbilityDamage(eff.ImpactDamage),
                Tier = tier,
                Color = QuillColors[tier],
                Until = Now + ms,
            };
            ApplyConditionEffect(ConditionEffectIndex.Speedy, ms);
            Glyph = GlyphStat(0, tier, reach);
        }

        // the Adept's Move put them here
        public void GlyphMove()
        {
            var d = _drawing;
            if (d == null || d.World != World || Now >= d.Until)
                return;
            // moved, not walked there
            if (Dist(d.Line.Points[^1], (X, Y)) > GlyphLeap)
            {
                BreakGlyph();
                return;
            }
            var loop = d.Line.Walk(X, Y);
            if (loop == null)
                return;
            d.Closed++;
            CloseGlyph(d, loop, d.Closed);
            if (d.Closed >= GlyphMax)
                EndGlyph();
            else
                Glyph = GlyphStat(d.Closed, d.Tier, d.Line.Reach);
        }

        private void EndGlyph()
        {
            _drawing = null;
            Glyph = 0;
        }

        // Every tick: the line ends when its time is up, tied off if no glyph was closed.
        private void GlyphTick()
        {
            var d = _drawing;
            if (d == null)
                return;
            if (World != d.World || Dead)
            {
                EndGlyph();
                return;
            }
            if (Now < d.Until)
                return;
            var knot = d.Closed == 0 ? d.Line.Knot() : null;
            if (knot != null)
                CloseGlyph(d, knot, 0);
            else
                GlyphLook(d, LOOK_GLYPH_FADE, (X, Y), 0, 0, d.Closed);
            EndGlyph();
        }

        // a teleport: the line is broken where they left
        private void BreakGlyph()
        {
            var d = _drawing;
            if (d == null)
                return;
            if (d.World == World)
                GlyphLook(d, LOOK_GLYPH_FADE, (X, Y), 0, 0, d.Closed);
            EndGlyph();
        }

        // A glyph closed (`closed` which one of the cast, 0 a line tied off): everything in it struck.
        private void CloseGlyph(Drawing d, List<(float X, float Y)> loop, int closed)
        {
            // where it crossed is the loop's first point; a line tied off ends where the Adept is
            GlyphLook(d, LOOK_GLYPH, closed > 0 ? loop[0] : loop[^1], MathF.Sqrt(GlyphArea(loop) / MathF.PI), GlyphLength(loop, closed > 0), closed);
            var damage = d.Damage * GlyphPercent(closed) / 100;
            var (cx, cy, reach) = (0f, 0f, 0f);
            foreach (var p in loop)
                (cx, cy) = (cx + p.X / loop.Count, cy + p.Y / loop.Count);
            foreach (var p in loop)
                reach = Math.Max(reach, Dist((cx, cy), p));
            // who was inside as it closed is caught, wherever they've got to as it strikes
            foreach (var e in EnemiesNear(cx, cy, reach + GlyphEdge))
            {
                if (!GlyphHolds(loop, e.X, e.Y))
                    continue;
                var enemy = e;
                After(GlyphStrikeMs, (w, t) =>
                {
                    if (enemy.Dead || enemy.World == null)
                        return;
                    enemy.ApplyConditionEffect(ConditionEffectIndex.Slowed, GlyphSlowMs);
                    if (closed >= GlyphMax)
                        enemy.ApplyConditionEffect(ConditionEffectIndex.ArmorBroken, GlyphBreakMs);
                    RelicDamage(enemy, damage, ref t, false);
                });
            }
        }

        private void GlyphLook(Drawing d, int look, (float X, float Y) at, float radius, float line, int closed)
        {
            var pos = new Position(at.X, at.Y);
            d.World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = pos,
                Pos2 = new Position(radius, look),
                Color = new ARGB(d.Color),
                Duration = (int)MathF.Round(line * 100),
                ObjectType = GlyphLookCode(d.Tier, closed),
                SourceId = Id,
            }, ref pos);
        }
    }
}
