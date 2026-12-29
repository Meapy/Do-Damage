using System;
using System.Collections.Generic;
using System.Linq;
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
    // The untiered quills (0x5835-0x5838) change how it's drawn, by attributes:
    //  - glyphs, step, more (the Plumed Serpent's, from Mixcoatl): a line of more glyphs, each
    //    adding `more` seconds to it and hitting `step` percent harder; the last is the Grand Glyph.
    //  - lineDamage (the Devil's Signature, from the Elder Abyss's Malphas): the ground walked burns
    //    for CinderMs, glyph or no glyph, hurting what stands on it every GlyphPulseMs.
    //  - pulseDamage, linger (Nevermore, from the Ghost of Skuld): a closed glyph stays `linger`
    //    seconds as a pool of ink, hurting and Slowing what's in it every GlyphPulseMs.
    //  - amount, range (the Last Archivist's, from Avalon): a closed glyph heals everyone within
    //    `range` of its middle, those standing in it twice as much.
    // The Quill of the Stolen Dawn (Resurrection.xml) has a RelicPower instead: GlyphStruck.
    //  - look: which of QuillColors and the client's looks it has.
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
        // the tiered quills'; an untiered one may say otherwise (ActivateEffect.Glyphs, StepPercent)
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
        // how often burning ground and ink hurt, how near burning ground an enemy is on it, and how
        // long the ground burns
        public const int GlyphPulseMs = 500, CinderMs = 3000;
        public const float CinderReach = 0.6f;

        // the quills' colours: T0 to T8, then the untiered ones' looks (9 the Plumed Serpent's, 10 the
        // Devil's Signature, 11 Nevermore, 12 the Last Archivist's, 13 the Stolen Dawn's); glyph.rs knows them too
        public static readonly uint[] QuillColors =
        {
            0xFFC8D8FF, 0xFF8FE0C8, 0xFFFFB870, 0xFF70C8FF, 0xFFC890FF,
            0xFFFF80B0, 0xFF70FFD0, 0xFFFFD860, 0xFFB8A0FF,
            0xFF38E070, 0xFFFF4A28, 0xFF8068E0, 0xFFFFF0C8,
            0xFFA0FFC8,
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

        // What the `closed`-th glyph of a cast does (from 1), in percent of the quill's damage; 0 a
        // line tied off.
        public static int GlyphPercent(int closed, int step = GlyphStepPercent) =>
            closed <= 0 ? GlyphKnotPercent : 100 + step * (closed - 1);

        // The stat while drawing, in bits: 0 set, 1-3 the glyphs closed, 4-7 the quill's look (its
        // tier), 8-15 how long the line may be in tiles, 16 whether the next is the Grand Glyph,
        // 17-24 the time left as it was sent, in tenths of a second.
        public static int GlyphStat(int closed, int look, float reach, bool grandNext, long left) =>
            1 | Math.Clamp(closed, 0, 7) << 1 | Math.Clamp(look, 0, 15) << 4 | Math.Clamp((int)MathF.Round(reach), 0, 255) << 8
            | (grandNext ? 1 << 16 : 0) | (int)Math.Clamp(left / 100, 0, 255) << 17;

        // The look's ObjectType: the quill's look + 16 x which glyph it was (0 a line tied off) + 128
        // for the Grand Glyph.
        public static ushort GlyphLookCode(int look, int closed, bool grand) =>
            (ushort)(Math.Clamp(look, 0, 15) | Math.Clamp(closed, 0, 7) << 4 | (grand ? 128 : 0));

        // ground an Adept's line set burning, from one Move to the next
        public readonly struct Cinder
        {
            public readonly (float X, float Y) A, B;
            public readonly long Until;

            public Cinder((float X, float Y) a, (float X, float Y) b, long until)
            {
                (A, B, Until) = (a, b, until);
            }

            public bool Burns(float x, float y) => Dist((x, y), Nearest((x, y), A, B)) <= CinderReach;
        }

        private sealed class Drawing
        {
            public World World;
            public GlyphLine Line;
            public int Damage, Look, Closed, Most, Step, More;
            public int LineDamage, PulseDamage, Linger, Heal;
            public float HealRange;
            public uint Color;
            public long Until;

            public int Stat => GlyphStat(Closed, Look, Line.Reach, Closed == Most - 1, Until - Now);
        }

        private Drawing _drawing;
        // the ground still burning behind a Devil's Signature, what it does and when it next does
        private readonly List<Cinder> _cinders = new List<Cinder>();
        private World _cinderWorld;
        private int _cinderDamage;
        private long _cinderNext;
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
            // (an untiered quill with no look of its own has the last tier's)
            var look = Math.Clamp(eff.Look >= 0 ? eff.Look : item.Tier >= 0 ? item.Tier : 8, 0, QuillColors.Length - 1);
            var ms = eff.DurationMS > 0 ? eff.DurationMS : 4000;
            var reach = eff.MaximumDistance > 0 ? eff.MaximumDistance : 16;
            _drawing = new Drawing
            {
                World = world,
                Line = new GlyphLine(X, Y, reach),
                Damage = AbilityDamage(eff.ImpactDamage),
                Look = look,
                Most = Math.Clamp(eff.Glyphs, 1, 7),
                Step = eff.StepPercent,
                More = eff.MoreMS,
                LineDamage = AbilityDamage(eff.LineDamage),
                PulseDamage = AbilityDamage(eff.PulseDamage),
                Linger = eff.LingerMS,
                Heal = eff.Amount,
                HealRange = eff.Range,
                Color = QuillColors[look],
                Until = Now + ms,
            };
            ApplyConditionEffect(ConditionEffectIndex.Speedy, ms);
            Glyph = _drawing.Stat;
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
            if (d.LineDamage > 0 && Dist(d.Line.Points[^1], (X, Y)) > 0.05f)
            {
                if (_cinderWorld != World)
                    _cinders.Clear();
                (_cinderWorld, _cinderDamage) = (World, d.LineDamage);
                _cinders.Add(new Cinder(d.Line.Points[^1], (X, Y), Now + CinderMs));
            }
            var loop = d.Line.Walk(X, Y);
            if (loop == null)
                return;
            d.Closed++;
            CloseGlyph(d, loop, d.Closed);
            if (d.Closed >= d.Most)
            {
                EndGlyph();
                return;
            }
            if (d.More > 0)
            {
                d.Until += d.More;
                ApplyConditionEffect(ConditionEffectIndex.Speedy, (int)(d.Until - Now));
            }
            Glyph = d.Stat;
        }

        private void EndGlyph()
        {
            _drawing = null;
            Glyph = 0;
        }

        // Every tick: the line ends when its time is up, tied off if no glyph was closed; and the
        // ground it set burning burns.
        private void GlyphTick(ref TickTime time)
        {
            CinderTick(ref time);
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

        private void CinderTick(ref TickTime time)
        {
            if (_cinders.Count == 0)
                return;
            if (World != _cinderWorld || Dead)
            {
                _cinders.Clear();
                return;
            }
            if (Now < _cinderNext)
                return;
            _cinderNext = Now + GlyphPulseMs;
            _cinders.RemoveAll(c => c.Until < Now);
            if (_cinders.Count == 0)
                return;
            var (cx, cy, reach) = (_cinders.Average(c => c.B.X), _cinders.Average(c => c.B.Y), 0f);
            foreach (var c in _cinders)
                reach = Math.Max(reach, Math.Max(Dist((cx, cy), c.A), Dist((cx, cy), c.B)));
            foreach (var e in EnemiesNear(cx, cy, reach + CinderReach))
                if (_cinders.Exists(c => c.Burns(e.X, e.Y)))
                    RelicDamage(e, _cinderDamage, ref time, false);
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

        // A glyph closed (`closed` which one of the cast, 0 a line tied off): everything in it struck, and
        // whatever else the quill's glyphs do.
        private void CloseGlyph(Drawing d, List<(float X, float Y)> loop, int closed)
        {
            // where it crossed is the loop's first point; a line tied off ends where the Adept is
            GlyphLook(d, LOOK_GLYPH, closed > 0 ? loop[0] : loop[^1], MathF.Sqrt(GlyphArea(loop) / MathF.PI), GlyphLength(loop, closed > 0), closed);
            var percent = GlyphPercent(closed, d.Step);
            var damage = d.Damage * percent / 100;
            var grand = closed >= d.Most;
            var (cx, cy, reach) = (0f, 0f, 0f);
            foreach (var p in loop)
                (cx, cy) = (cx + p.X / loop.Count, cy + p.Y / loop.Count);
            foreach (var p in loop)
                reach = Math.Max(reach, Dist((cx, cy), p));
            var struck = 0;
            // who was inside as it closed is caught, wherever they've got to as it strikes
            foreach (var e in EnemiesNear(cx, cy, reach + GlyphEdge))
            {
                if (!GlyphHolds(loop, e.X, e.Y))
                    continue;
                struck++;
                var enemy = e;
                After(GlyphStrikeMs, (w, t) =>
                {
                    if (enemy.Dead || enemy.World == null)
                        return;
                    enemy.ApplyConditionEffect(ConditionEffectIndex.Slowed, GlyphSlowMs);
                    if (grand)
                        enemy.ApplyConditionEffect(ConditionEffectIndex.ArmorBroken, GlyphBreakMs);
                    RelicDamage(enemy, damage, ref t, false);
                });
            }
            // the Quill of the Stolen Dawn takes light from each (Player.RelicPowers.cs)
            GlyphStruck(struck, grand);
            // a pool of ink left where it was
            if (d.PulseDamage > 0)
                for (var at = GlyphPulseMs; at <= d.Linger; at += GlyphPulseMs)
                    After(GlyphStrikeMs + at, (w, t) =>
                    {
                        foreach (var e in EnemiesNear(cx, cy, reach + GlyphEdge))
                            if (GlyphHolds(loop, e.X, e.Y))
                            {
                                e.ApplyConditionEffect(ConditionEffectIndex.Slowed, GlyphPulseMs + 300);
                                RelicDamage(e, d.PulseDamage * percent / 100, ref t, false);
                            }
                    });
            // everyone near healed, those in it twice as much (the Adept too: they've just
            // crossed its edge, which GlyphHolds counts as in)
            if (d.Heal > 0)
            {
                foreach (var p in d.World.Players.Values)
                    if (!p.Dead && p.DistTo(cx, cy) <= d.HealRange)
                        ActivateHealHp(p, d.Heal * percent / 100 * (GlyphHolds(loop, p.X, p.Y) ? 2 : 1), false, this);
                HealTurrets(cx, cy, d.HealRange, d.Heal * percent / 100);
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
                ObjectType = GlyphLookCode(d.Look, closed, closed >= d.Most),
                SourceId = Id,
            }, ref pos);
        }
    }
}
