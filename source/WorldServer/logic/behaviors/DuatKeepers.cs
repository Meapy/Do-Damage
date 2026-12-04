using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Duat's five keepers (BehaviorDb.Duat.cs): each one is a trial of Kheperu's, run in its
    // "Trial" state on its own platform while DuatConductor keeps the clock. A keeper that has
    // been beaten goes to "Fall" (its trial passed); one whose trial is lost sets DuatRun.Failed.
    // Whatever a trial puts in the world, and any floor it changes, it gives to DuatRun (Things,
    // Painted), which clears them when the trial ends.

    internal abstract class KeeperTrial : Behavior
    {
        // ground marks that neither fill nor flash (Rust clients from this release; older ones
        // draw plain circles): a tint of colour, and a ring
        protected const int Tint = -2, Ring = -3;
        protected const uint Silver = 0xFFDCE6F2;

        protected static (string Name, float X, float Y, float R, int Floor) P(Entity host) =>
            DuatLayout.Platform(DuatRun.Of(host.World).Platform);

        protected static List<Player> On(Entity host, float margin = 1) =>
            DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatRun.Of(host.World).Platform, margin)).ToList();

        protected static void Mark(Entity host, float x, float y, double r, int ms, uint color, int style = 0) =>
            Strike.Mark(host, new Position(x, y), r, ms, color, style);

        // a steady ring with a wedge `part` (0 to 1) of the way round it filled from the top: how
        // far a mark has charged (pos2.y -4 less the part; clients before it draw a ring)
        protected static void ChargeMark(Entity host, float x, float y, double r, int ms, uint color, double part)
        {
            var at = new Position(x, y);
            host.World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark,
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position((float)r, -4 - (float)Math.Clamp(part, 0, 0.999)),
                Color = new ARGB(color),
                Duration = ms,
            }, ref at);
        }

        protected static Entity Make(Entity host, string id, float x, float y)
        {
            var e = host.World.CreateNewEntity(id, x, y, DuatLayout.Height(P(host).Floor));
            if (e != null)
                DuatRun.Of(host.World).Things.Add(e);
            return e;
        }

        protected static void Remove(Entity e)
        {
            if (e?.World != null)
                e.World.LeaveWorld(e);
        }

        // its trial is passed: the keeper falls (DuatConductor counts it passed when it's gone)
        protected static void Passed(Entity host) => DuatUtil.Switch(host, "Fall");

        // its trial is lost before the clock ran out (DuatConductor judges it)
        protected static void Lost(Entity host) => DuatRun.Of(host.World).Failed = true;

        protected static bool Hurtable(Player p) =>
            !p.HasConditionEffect(ConditionEffectIndex.Invincible) && !p.HasConditionEffect(ConditionEffectIndex.Stasis);

        protected static double Angle(float fx, float fy, float tx, float ty) => Math.Atan2(ty - fy, tx - fx);

        // a strike on the ground after a warning: the mark fills over `warnMs`, then whoever is within
        // `radius` takes `damage`
        protected static void Telegraph(Entity host, Position at, double radius, int warnMs, int damage, uint color,
            ConditionEffectIndex effect = 0, int effectMs = 0, Action<Position> also = null)
        {
            var world = host.World;
            Strike.Mark(host, at, radius, warnMs, color);
            world.StartNewTimer(warnMs, (w, t) =>
            {
                if (host.World != w)
                    return;
                Strike.Land(w, host, at, radius, damage, color, effect, effectMs);
                also?.Invoke(at);
            });
        }
    }

    // The Weigher of Stars (the Hall of Weighing): the weighing of the heart, over the Lake of
    // Fire. The hall flashes, paths of lapis are laid across it from its shore to the Weigher in
    // the middle, and the rest of its floor turns to fire, all but the shore inside its rim and
    // the middle. The feather of Ma'at appears on the shore at a path's head; whoever walks onto
    // it carries it (slowed, healing, and the Weigher's sickness can't take them) along a path to
    // the Weigher. Then the hall flashes again and new paths are laid (the old ones burn once the
    // fire comes back), and a heart appears; the same. Both weighed, it falls. Meanwhile four
    // stars on the shore fire at the players, two turning spirals and two aimed at whoever
    // carries, and stars fall where the carrier stands.
    internal class WeighingTrial : KeeperTrial
    {
        private const string Lake = "Duat Lake of Fire", PathTile = "Duat Lapis Band";
        private const int Paths = 3, WarnMs = 2500;
        // the shore inside the rim, the middle round the Weigher, half a path's width
        private const float Shore = 2.2f, Middle = 3.3f, PathHalf = 1.05f;
        private const int SpinMs = 200, AimMs = 1300, FallMs = 1900;
        private static readonly string[] Items = { "Feather of Ma'at", "Heart of the Weighed" };

        private class S
        {
            public readonly List<(float X, float Y)> Stars = new();
            public double Spin;
            public int SpinCool, AimCool = 600, FallCool = 2500, CarryCool;
            public Entity Item;
            public int Weighed, Carrier = -1, NextItem = -1;
            // until the fire comes (again), with the paths laid
            public int Warn = WarnMs;
            public HashSet<(int X, int Y)> Laid = new();
            public readonly List<(float X, float Y)> Heads = new();
            // the floor as it was, each square once
            public readonly HashSet<(int X, int Y)> Kept = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var p = P(host);
            var s = new S();
            for (var k = 0; k < 4; k++)
            {
                var a = Math.PI / 4 + k * Math.PI / 2;
                var (x, y) = (p.X + (float)Math.Cos(a) * (p.R - 1.5f), p.Y + (float)Math.Sin(a) * (p.R - 1.5f));
                s.Stars.Add((x, y));
                Make(host, "Star of the Weighing", x, y);
            }
            state = s;
            LayPaths(host, s);
            DuatUtil.Say(host.World, host, "The Weigher of Stars", "The scales hang over the Lake of Fire. Walk my paths, and bring me the feather of Ma'at. Then a heart.");
        }

        // The hall flashes and new paths are laid, winding in from the shore to the middle, the
        // fire coming (back) when the warning is over.
        private static void LayPaths(Entity host, S s)
        {
            var p = P(host);
            var lapis = Ground(host, PathTile);
            s.Laid = new HashSet<(int, int)>();
            s.Heads.Clear();
            var turn = Random.NextDouble() * Math.PI * 2;
            for (var k = 0; k < Paths; k++)
            {
                var a0 = turn + k * Math.PI * 2 / Paths + (Random.NextDouble() - 0.5) * 0.5;
                var (wave, phase) = (1.6 + Random.NextDouble() * 1.4, Random.NextDouble() * Math.PI * 2);
                var line = new List<(float X, float Y)>();
                for (var r = p.R - Shore + 0.6f; r >= Middle - 0.6f; r -= 0.25f)
                {
                    // it winds: the sideways swing fades as it nears the middle
                    var side = wave * Math.Sin(r * 0.62 + phase) * Math.Min(1, (r - Middle) / 3);
                    var a = a0 + side / r;
                    line.Add((p.X + (float)(Math.Cos(a) * r), p.Y + (float)(Math.Sin(a) * r)));
                }
                s.Heads.Add(line[0]);
                foreach (var (x, y) in Squares(p))
                    if (line.Any(q => (q.X - x - 0.5f) * (q.X - x - 0.5f) + (q.Y - y - 0.5f) * (q.Y - y - 0.5f) <= PathHalf * PathHalf))
                        s.Laid.Add((x, y));
            }
            foreach (var (x, y) in s.Laid)
                Paint(host, s, x, y, lapis);
            Floor.Refresh(host);
            s.Warn = WarnMs;
            Mark(host, p.X, p.Y, p.R - Shore, WarnMs, 0xFFE04A1A);
            DuatUtil.Flash(host, 0xFFE04A1A);
        }

        // the fire: everywhere but the shore, the middle and the paths
        private static void Flood(Entity host, S s)
        {
            var p = P(host);
            var fire = Ground(host, Lake);
            foreach (var (x, y) in Squares(p))
            {
                var (dx, dy) = (x + 0.5f - p.X, y + 0.5f - p.Y);
                var d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > Middle && !s.Laid.Contains((x, y)))
                    Paint(host, s, x, y, fire);
            }
            Floor.Refresh(host);
            DuatUtil.Blast(host.World, host, p.R - Shore, 0xFFE04A1A);
        }

        // the squares of the hall that can burn: inside the shore, walkable
        private static IEnumerable<(int X, int Y)> Squares((string Name, float X, float Y, float R, int Floor) p)
        {
            var reach = p.R - Shore;
            for (var y = (int)(p.Y - reach); y <= (int)(p.Y + reach); y++)
                for (var x = (int)(p.X - reach); x <= (int)(p.X + reach); x++)
                {
                    var (dx, dy) = (x + 0.5f - p.X, y + 0.5f - p.Y);
                    if (dx * dx + dy * dy < reach * reach)
                        yield return (x, y);
                }
        }

        private static ushort Ground(Entity host, string id) =>
            host.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        private static void Paint(Entity host, S s, int x, int y, ushort ground)
        {
            var map = host.World.Map;
            if (ground == 0 || !map.Contains(x, y))
                return;
            var tile = map[x, y];
            if (tile.TileId == 0xFF || tile.TileId == ground)
                return;
            if (s.Kept.Add((x, y)))
                DuatRun.Of(host.World).Painted.Add((x, y, tile.TileId));
            tile.TileId = ground;
            tile.UpdateCount++;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var players = On(host);
            var carrier = players.FirstOrDefault(pl => pl.Id == s.Carrier);

            if (s.Warn > 0 && (s.Warn -= dt) <= 0)
            {
                Flood(host, s);
                if (s.Item == null)
                    s.NextItem = 600;
            }

            // the feather, then the heart, on the shore at a path's head
            if (s.Item == null)
            {
                if (s.NextItem > 0 && (s.NextItem -= dt) <= 0)
                {
                    var (x, y) = s.Heads[Random.Next(s.Heads.Count)];
                    s.Item = Make(host, Items[s.Weighed], x, y);
                    s.Carrier = -1;
                    Mark(host, x, y, 1.4, 900, DuatUtil.Gold);
                    foreach (var pl in players)
                        pl.SendInfo(s.Weighed == 0 ? "The feather of Ma'at lies on the shore. Carry it along a path to the Weigher." : "A heart lies on the shore. Carry it along a path to the Weigher.");
                }
            }
            else
            {
                var item = s.Item;
                if (s.Carrier != -1 && carrier == null)
                {
                    // the carrier fell or left: it lies where they were
                    s.Carrier = -1;
                    foreach (var pl in players)
                        pl.SendInfo($"The {Items[s.Weighed]} has been dropped.");
                }
                if (s.Carrier == -1)
                {
                    var taker = players.Where(pl => pl.DistTo(item.X, item.Y) <= 1.1f).OrderBy(pl => pl.DistTo(item.X, item.Y)).FirstOrDefault();
                    if (taker != null)
                    {
                        s.Carrier = taker.Id;
                        carrier = taker;
                        foreach (var pl in players)
                            pl.SendInfo($"{taker.Name} carries the {Items[s.Weighed]}.");
                    }
                }
                if (carrier != null)
                {
                    item.Move(carrier.X, carrier.Y);
                    item.Z = carrier.Z;
                    if ((s.CarryCool -= dt) <= 0)
                    {
                        // heavy, but it heals, and the Weigher's sickness doesn't take its carrier
                        s.CarryCool = 400;
                        carrier.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Slowed, 700));
                        carrier.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Healing, 700));
                        carrier.RemoveCondition(ConditionEffectIndex.Sick);
                    }
                    if (carrier.DistTo(host) <= 2.2f)
                    {
                        Remove(item);
                        s.Item = null;
                        s.Carrier = -1;
                        s.Weighed++;
                        DuatUtil.Flash(host, DuatUtil.Gold);
                        DuatUtil.Blast(world, host, 3, DuatUtil.Gold);
                        if (s.Weighed >= Items.Length)
                        {
                            DuatUtil.Say(world, host, "The Weigher of Stars", "Feather and heart... the scales are level. Pass, then.");
                            Passed(host);
                            return;
                        }
                        DuatUtil.Say(world, host, "The Weigher of Stars", "The feather is weighed. Now a heart. The lake shifts: find the new paths.");
                        LayPaths(host, s);
                    }
                }
            }

            // the spirals, from the first and third stars, turning opposite ways
            if ((s.SpinCool -= dt) <= 0)
            {
                s.SpinCool = SpinMs;
                s.Spin += 0.2;
                var (ax, ay) = s.Stars[0];
                var (bx, by) = s.Stars[2];
                Strike.FireFrom(host, ax, ay, 0, s.Spin, 2, Math.PI);
                Strike.FireFrom(host, bx, by, 0, -s.Spin, 2, Math.PI);
            }
            // the aimed shots, from the second and fourth, at whoever carries (else the nearest)
            if ((s.AimCool -= dt) <= 0 && players.Count > 0)
            {
                s.AimCool = AimMs;
                foreach (var k in new[] { 1, 3 })
                {
                    var (x, y) = s.Stars[k];
                    var target = carrier ?? players.OrderBy(pl => pl.DistTo(x, y)).First();
                    Strike.FireFrom(host, x, y, 2, Angle(x, y, target.X, target.Y), 3, 0.2);
                }
            }
            // stars falling where the carrier stands (or anyone, when no one carries): small, as
            // the paths are narrow
            if ((s.FallCool -= dt) <= 0 && players.Count > 0)
            {
                s.FallCool = FallMs;
                var target = carrier ?? players[Random.Next(players.Count)];
                var at = new Position(target.X + (float)(Random.NextDouble() - 0.5) * 2f, target.Y + (float)(Random.NextDouble() - 0.5) * 2f);
                Telegraph(host, at, 1.2, 1300, 200, DuatUtil.Gold, also: a => Strike.Bolt(host, a, DuatUtil.Gold));
            }
        }
    }

    // The Starwright (the Forge of Stars): a new pattern at its anvil (rings that burst into sparks
    // and a turning double spiral; its hammer coming down on whoever it picks). The objective:
    // marks lit on the floor, one square each; stand on a mark until it's held (1.8 s in all, from
    // anyone, kept if you step off) and it's forged: it flashes, closes and turns to burning ash.
    // While a mark is held, a wedge fills round it. The next marks show faintly while you work, so
    // you can plan a way through the ash. Five rounds; with more players, more marks at once. All
    // forged, it falls.
    internal class ForgeTrial : KeeperTrial
    {
        private const int Rounds = 5, HoldMs = 1800;
        private const string AshTile = "Duat Forged Ash";

        private class Tile { public int X, Y, Charge; public bool Done; }

        private class S
        {
            public List<Tile> Lit = new();
            public List<Tile> Next = new();
            public int Round, MarkMs, ChargeMs, RingCool = 1200, SpiralCool, HammerCool = 2600;
            public double Spiral;
            public readonly HashSet<(int, int)> Forged = new();
        }

        // marks at once: one, two with four or more, three with seven or more
        private static int Count(int players) => players >= 7 ? 3 : players >= 4 ? 2 : 1;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S();
            var n = Count(On(host).Count);
            s.Lit = Pick(host, s, n, null);
            s.Next = Pick(host, s, n, s.Lit);
            state = s;
            DuatUtil.Say(host.World, host, "The Starwright", "Hold my marks while I strike. Every one you hold, I forge into the floor.");
        }

        // `k` squares for marks, well inside the platform, apart from each other, the forged ones
        // and `avoid`
        private static List<Tile> Pick(Entity host, S s, int k, List<Tile> avoid)
        {
            var p = P(host);
            var world = host.World;
            var chosen = new List<Tile>();
            var taken = (avoid ?? new List<Tile>()).Select(t => (t.X, t.Y)).ToList();
            for (var tries = 0; chosen.Count < k && tries < 400; tries++)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                var d = 3 + Random.NextDouble() * (p.R - 5);
                var (x, y) = ((int)(p.X + Math.Cos(a) * d), (int)(p.Y + Math.Sin(a) * d));
                if (s.Forged.Contains((x, y)) || !world.IsPassable(x + 0.5, y + 0.5))
                    continue;
                if (taken.Any(t => Math.Abs(t.X - x) + Math.Abs(t.Y - y) < 4))
                    continue;
                chosen.Add(new Tile { X = x, Y = y });
                taken.Add((x, y));
            }
            return chosen;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            var players = On(host);

            foreach (var t in s.Lit.Where(t => !t.Done))
            {
                if (!players.Any(pl => (int)pl.X == t.X && (int)pl.Y == t.Y && DuatLayout.FloorOf(pl.Z) == p.Floor))
                    continue;
                if (t.Charge == 0)
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.9, 1, DuatUtil.Gold);
                t.Charge += dt;
                if (t.Charge >= HoldMs)
                {
                    t.Done = true;
                    Forge(host, s, t);
                }
            }
            if (s.Lit.All(t => t.Done))
            {
                s.Round++;
                foreach (var pl in players)
                    pl.SendInfo($"Forged: {s.Round} of {Rounds}.");
                if (s.Round >= Rounds)
                {
                    DuatUtil.Say(world, host, "The Starwright", "Good work. Better than mine. Go on.");
                    Passed(host);
                    return;
                }
                s.Lit = s.Next;
                s.Next = s.Round + 1 < Rounds ? Pick(host, s, Count(players.Count), s.Lit) : new List<Tile>();
                s.MarkMs = 0;
            }

            if ((s.MarkMs -= dt) <= 0)
            {
                s.MarkMs = 500;
                foreach (var t in s.Lit.Where(t => !t.Done && t.Charge == 0))
                {
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.7, 550, DuatUtil.Gold, Ring);
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.55, 550, DuatUtil.Gold, Tint);
                }
                // the next marks, faint: plan the way to them
                foreach (var t in s.Next)
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.5, 550, 0xFF6A5A30, Ring);
            }
            // a mark begun: how far it has charged, often, so it fills as you watch
            if ((s.ChargeMs -= dt) <= 0)
            {
                s.ChargeMs = 200;
                foreach (var t in s.Lit.Where(t => !t.Done && t.Charge > 0))
                    ChargeMark(host, t.X + 0.5f, t.Y + 0.5f, 0.8, 220, DuatUtil.Gold, (double)t.Charge / HoldMs);
            }

            // the anvil's rings: twelve sparks out four tiles, each bursting into three
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = 2400;
                var b = Random.NextDouble() * Math.PI * 2;
                var (hx, hy) = (host.X, host.Y);
                Strike.FireFrom(host, hx, hy, 2, b, 12, Math.PI / 6);
                var legs = host.ObjectDesc.Projectiles.TryGetValue(2, out var leg) ? leg.Speed / 10 * leg.LifetimeMS / 1000 : 4f;
                world.StartNewTimer(700, (w, tt) =>
                {
                    if (host.World != w)
                        return;
                    for (var k = 0; k < 12; k++)
                    {
                        var a = b - Math.PI / 6 * 5.5 + k * Math.PI / 6;
                        Strike.FireFrom(host, hx + (float)Math.Cos(a) * legs, hy + (float)Math.Sin(a) * legs, 1, a, 3, 0.4);
                    }
                });
            }
            // the turning double spiral
            if ((s.SpiralCool -= dt) <= 0)
            {
                s.SpiralCool = 300;
                s.Spiral += 0.23;
                Strike.FireFrom(host, host.X, host.Y, 0, s.Spiral, 2, Math.PI);
            }
            // the hammer, on someone
            if ((s.HammerCool -= dt) <= 0 && players.Count > 0)
            {
                s.HammerCool = 3000;
                var target = players[Random.Next(players.Count)];
                Telegraph(host, new Position(target.X, target.Y), 1.6, 1200, 200, DuatUtil.Lime, ConditionEffectIndex.Silenced, 1500);
            }
        }

        // a held mark flashes, closes, and is forged into burning ash
        private static void Forge(Entity host, S s, Tile t)
        {
            var world = host.World;
            Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.8, 250, 0xFFFFFFFF);
            s.Forged.Add((t.X, t.Y));
            if (!host.GameServer.Resources.GameData.IdToTileType.TryGetValue(AshTile, out var ash))
                return;
            var map = world.Map;
            if (!map.Contains(t.X, t.Y))
                return;
            var tile = map[t.X, t.Y];
            DuatRun.Of(world).Painted.Add((t.X, t.Y, tile.TileId));
            tile.TileId = ash;
            tile.UpdateCount++;
            Floor.Refresh(host);
        }
    }

    // The Hour Keeper (the Orrery): kill it before its hours run out. Its hour: four loops of shots
    // pouring out of it, each shot turning a whole circle in its life and coming back into it
    // (TurnRate, tools/build_duat.py), the four streams turning round it clockwise as they pour: a
    // flower of four petals turning over the floor. Between the petals is safe, by it, halfway out
    // and past their tips, for whoever turns with them; and now and then a volley at someone. Its
    // shots stop a lifetime before the hour strikes, so the petals close back into it; it is still
    // for a second, untouchable, and time runs back: the next hour plays the last one backwards,
    // every shot coming back the way it went (the loops round the other way, the flower turning
    // back), then a new hour forwards, and so on.
    internal class HourTrial : KeeperTrial
    {
        // a volley of the loops every tick: 0.7 tiles apart, too close to slip between
        private const int HourMs = 14000, StrikeMs = 1000, LoopMs = 100, AimMs = 1500;
        // how fast the flower turns, radians a second: its petals narrow as it turns
        private const double FlowerTurn = 22 * Math.PI / 180;
        // its shots: a loop's turning clockwise, and back; an aimed one
        private const int Loop = 0, LoopBack = 1, Aimed = 2;

        private struct Shot { public int At, Index, Count; public float X, Y; public double A, Inc; }

        private class S
        {
            public bool Back, Striking;
            public int Ms, Hours, Next;
            public double Flower;
            public int LoopCool, AimCool = 900;
            public List<Shot> Record = new();
            public List<Shot> Replay = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Flower = Random.NextDouble() * Math.PI * 2 };
            DuatUtil.Say(host.World, host, "The Hour Keeper", "Turn with my hours, or be cut by them. And every hour I strike, time runs back.");
        }

        private static float Life(Entity host, int index) =>
            host.ObjectDesc.Projectiles.TryGetValue(index, out var d) ? d.LifetimeMS : 1000;

        private static float Range(Entity host, int index) =>
            host.ObjectDesc.Projectiles.TryGetValue(index, out var d) ? d.Speed / 10 * d.LifetimeMS / 1000 : 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            if (s.Striking)
            {
                if (s.Ms < StrikeMs)
                    return;
                s.Striking = false;
                s.Ms = 0;
                s.Back = !s.Back;
                if (s.Back)
                    s.Replay = Backwards(host, s.Record);
                else
                {
                    s.Record.Clear();
                    s.LoopCool = 0;
                    s.AimCool = 900;
                }
                s.Next = 0;
                return;
            }

            if (!s.Back)
                Forwards(host, s, dt);
            else
                while (s.Next < s.Replay.Count && s.Replay[s.Next].At <= s.Ms)
                {
                    var r = s.Replay[s.Next++];
                    Strike.FireFrom(host, r.X, r.Y, r.Index, r.A, r.Count, r.Inc);
                }

            if (s.Ms >= HourMs)
            {
                // the hour strikes
                s.Striking = true;
                s.Ms = 0;
                s.Hours++;
                host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, StrikeMs));
                DuatUtil.Flash(host, DuatUtil.Gold);
                DuatUtil.Blast(host.World, host, 4, DuatUtil.Gold);
                if (s.Hours <= 2)
                    DuatUtil.Say(host.World, host, "The Hour Keeper", s.Back ? "The hour strikes. Forwards again." : "The hour strikes. Time returns.");
            }
        }

        // The last hour backwards: each shot leaves where it ended when, played back, it would
        // have, the other way. A loop ends where it began, so it leaves the keeper turning the
        // other way round the same circle; an aimed shot flies back from where it ended.
        private static List<Shot> Backwards(Entity host, List<Shot> record) =>
            record.Select(r =>
            {
                var loop = r.Index is Loop or LoopBack;
                return new Shot
                {
                    At = Math.Max(0, HourMs - r.At - (int)Life(host, r.Index)),
                    X = loop ? r.X : r.X + (float)Math.Cos(r.A) * Range(host, r.Index),
                    Y = loop ? r.Y : r.Y + (float)Math.Sin(r.A) * Range(host, r.Index),
                    A = r.A + Math.PI,
                    Index = r.Index switch { Loop => LoopBack, LoopBack => Loop, _ => r.Index },
                    Count = r.Count,
                    Inc = r.Inc,
                };
            }).OrderBy(r => r.At).ToList();

        // an hour forwards: the four loops, their streams turning; a volley at someone now and
        // then; each shot remembered. It stops firing once its slowest shot could no longer be
        // gone by the hour.
        private static void Forwards(Entity host, S s, int dt)
        {
            var quietFrom = HourMs - (int)new[] { Loop, Aimed }.Max(i => Life(host, i));
            if (s.Ms >= quietFrom)
                return;
            void Fire(int index, double a, int count = 1, double inc = 0)
            {
                Strike.FireFrom(host, host.X, host.Y, index, a, count, inc);
                s.Record.Add(new Shot { At = s.Ms, X = host.X, Y = host.Y, A = a, Index = index, Count = count, Inc = inc });
            }
            s.Flower += FlowerTurn * dt / 1000;
            if ((s.LoopCool -= dt) <= 0)
            {
                s.LoopCool += LoopMs;
                Fire(Loop, s.Flower, 4, Math.PI / 2);
            }
            if ((s.AimCool -= dt) <= 0)
            {
                s.AimCool = AimMs;
                var players = On(host);
                if (players.Count > 0)
                {
                    var t = players[Random.Next(players.Count)];
                    var a = Angle(host.X, host.Y, t.X, t.Y);
                    Fire(Aimed, a - 0.22);
                    Fire(Aimed, a);
                    Fire(Aimed, a + 0.22);
                }
            }
        }
    }

    // The Mirror of the Ka (the Nebula Shoals): every body has its ka, its double. A glowing line
    // splits the platform; across it each player's reflection moves as they do, mirrored (they go
    // left, it goes right), wearing their look. They can't cross the line. A reflection and its
    // player share one health: whatever of the Mirror's lands on the reflection, a shot or a
    // strike, hurts its player (the server follows the Mirror's shots to see what they hit, as a
    // client tells it only of its own player's hits). The trial: break the Mirror before the clock
    // runs out, minding both sides at once. A pattern for each third of its health:
    // - shards: turning rings with a gap, and volleys at the reflections;
    // - the line turns a quarter, and glass rains on one side of it, then the other;
    // - the line turns every few seconds, and strikes fall on each player and their reflection
    //   at once, with the rings and volleys faster.
    internal class MirrorTrial : KeeperTrial
    {
        private const string ReflectionId = "Reflection of the Ka";
        // its shots: 0 a ring's shards, 1 a volley's
        private const int RingShot = 0, Volley = 1;
        // how near a shot must pass a reflection to hit it
        private const float HitR = 0.6f;

        private class Shot { public float X, Y, Speed; public double A; public int Born, Life, Damage; }

        private class S
        {
            public double Line = Math.PI / 2;
            public readonly Dictionary<int, DuatReflection> Reflections = new();
            public readonly Dictionary<int, int> Side = new();
            public readonly Dictionary<int, (float X, float Y)> Safe = new();
            public readonly List<Shot> Flying = new();
            public int Ms, Stage, MarkMs, RingCool = 1500, VolleyCool = 1200, RainCool = 1500, StrikeCool = 2500, TurnCool;
            public bool RainSide;
            public double RingA;
        }

        // (x, y) mirrored across the line through the platform's middle
        private static (float X, float Y) Mirror((string Name, float X, float Y, float R, int Floor) p, double line, float x, float y)
        {
            var (ux, uy) = ((float)Math.Cos(line), (float)Math.Sin(line));
            var (dx, dy) = (x - p.X, y - p.Y);
            var along = dx * ux + dy * uy;
            return (p.X + 2 * along * ux - dx, p.Y + 2 * along * uy - dy);
        }

        // how far (x, y) is from the line, signed by its side
        private static float Across((string Name, float X, float Y, float R, int Floor) p, double line, float x, float y) =>
            (x - p.X) * -(float)Math.Sin(line) + (y - p.Y) * (float)Math.Cos(line);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
            DuatUtil.Say(host.World, host, "The Mirror of the Ka", "Every body has its ka. Here is yours. What strikes it, strikes you. Break me, if you can bear it.");
        }

        // which third of its health it's in: 0 the first
        private static int StageOf(Entity host) =>
            host is Enemy e && e.MaxHealth > 0 ? Math.Clamp(2 - (int)(3.0 * e.Health / e.MaxHealth), 0, 2) : 0;

        // the line turns (everyone's side is wherever they stand now)
        private static void Turn(Entity host, S s, double to)
        {
            s.Line = to;
            s.Side.Clear();
            s.Safe.Clear();
            DuatUtil.Flash(host, Silver);
            s.MarkMs = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            var players = On(host, 0.5f);
            var run = DuatRun.Of(world);

            var stage = StageOf(host);
            if (stage > s.Stage)
            {
                s.Stage = stage;
                if (stage == 1)
                {
                    DuatUtil.Say(world, host, "The Mirror of the Ka", "The mirror turns. Mind the glass.");
                    Turn(host, s, s.Line + Math.PI / 2);
                }
                else
                {
                    DuatUtil.Say(world, host, "The Mirror of the Ka", "Which of you is the reflection now?");
                    s.TurnCool = 0;
                }
            }
            if (s.Stage == 2 && (s.TurnCool -= dt) <= 0)
            {
                s.TurnCool = 7000;
                Turn(host, s, Random.NextDouble() * Math.PI);
            }

            // each player's reflection, where it belongs
            foreach (var pl in players)
            {
                if (!s.Reflections.TryGetValue(pl.Id, out var r) || r.World != world)
                {
                    if (!host.GameServer.Resources.GameData.IdToObjectType.TryGetValue(ReflectionId, out var type))
                        continue;
                    r = new DuatReflection(pl, type);
                    var (mx0, my0) = Mirror(p, s.Line, pl.X, pl.Y);
                    r.Move(mx0, my0);
                    r.Z = pl.Z;
                    world.EnterWorld(r);
                    run.Things.Add(r);
                    s.Reflections[pl.Id] = r;
                }
                var (mx, my) = Mirror(p, s.Line, pl.X, pl.Y);
                r.Move(mx, my);
                r.Z = pl.Z;
            }
            foreach (var id in s.Reflections.Keys.ToList())
                if (players.All(pl => pl.Id != id))
                {
                    Remove(s.Reflections[id]);
                    s.Reflections.Remove(id);
                }

            // the line: no one crosses it
            foreach (var pl in players)
            {
                var across = Across(p, s.Line, pl.X, pl.Y);
                if (Math.Abs(across) < 0.35f)
                    continue;
                var side = Math.Sign(across);
                if (s.Side.TryGetValue(pl.Id, out var was) && was != side && s.Safe.TryGetValue(pl.Id, out var back))
                {
                    pl.TeleportPosition(time, back.X, back.Y, true, pl.Z);
                    pl.SendInfo("The mirror's line holds you on your side.");
                    continue;
                }
                s.Side[pl.Id] = side;
                s.Safe[pl.Id] = (pl.X, pl.Y);
            }

            HitReflections(host, s, dt);

            if ((s.MarkMs -= dt) <= 0)
            {
                s.MarkMs = 500;
                var (ux, uy) = ((float)Math.Cos(s.Line), (float)Math.Sin(s.Line));
                for (var t = -p.R + 0.8f; t <= p.R - 0.8f; t += 1.6f)
                    Mark(host, p.X + ux * t, p.Y + uy * t, 0.3, 550, Silver, Tint);
            }

            // its rings of shards, turning, with a gap (two in the last third)
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = s.Stage == 2 ? 1500 : 1900;
                s.RingA += 0.37;
                var gaps = s.Stage == 2 ? 2 : 1;
                for (var k = 0; k < 18; k++)
                {
                    var a = s.RingA + k * Math.PI / 9;
                    if (k % (18 / gaps) < 2)
                        continue;
                    Shoot(host, s, host.X, host.Y, RingShot, a);
                }
            }
            // a volley at someone's reflection: they have to move it out of the way
            if ((s.VolleyCool -= dt) <= 0 && s.Reflections.Count > 0)
            {
                s.VolleyCool = s.Stage == 2 ? 1000 : 1400;
                var r = s.Reflections.Values.ElementAt(Random.Next(s.Reflections.Count));
                Shoot(host, s, host.X, host.Y, Volley, Angle(host.X, host.Y, r.X, r.Y), 3, 0.18);
            }
            // glass raining on one side of the line, then the other
            if (s.Stage == 1 && (s.RainCool -= dt) <= 0)
            {
                s.RainCool = 800;
                s.RainSide = s.Ms / 4000 % 2 == 0;
                for (var i = 0; i < 3; i++)
                {
                    var a = Random.NextDouble() * Math.PI * 2;
                    var d = 1.5 + Math.Sqrt(Random.NextDouble()) * (p.R - 2.5);
                    var (x, y) = (p.X + (float)(Math.Cos(a) * d), p.Y + (float)(Math.Sin(a) * d));
                    if (Across(p, s.Line, x, y) > 0 != s.RainSide)
                        (x, y) = Mirror(p, s.Line, x, y);
                    Telegraph(host, new Position(x, y), 1.5, 1200, 220, Silver, also: hit => StrikeReflections(host, s, hit, 1.5, 220));
                }
            }
            // strikes on someone and their reflection at once
            if (s.Stage == 2 && (s.StrikeCool -= dt) <= 0 && players.Count > 0)
            {
                s.StrikeCool = 1500;
                var target = players[Random.Next(players.Count)];
                var a = new Position(target.X, target.Y);
                var (mx, my) = Mirror(p, s.Line, a.X, a.Y);
                foreach (var at in new[] { a, new Position(mx, my) })
                    Telegraph(host, at, 1.6, 1300, 230, Silver, also: hit => StrikeReflections(host, s, hit, 1.6, 230));
            }
        }

        // a shot of its own, followed so that it can hit the reflections
        private static void Shoot(Entity host, S s, float x, float y, int index, double angle, int count = 1, double inc = 0)
        {
            Strike.FireFrom(host, x, y, index, angle, count, inc);
            if (!host.ObjectDesc.Projectiles.TryGetValue(index, out var d))
                return;
            var scale = (host as Enemy)?.DamageScale ?? 1;
            for (var k = 0; k < count; k++)
                s.Flying.Add(new Shot
                {
                    X = x, Y = y, A = angle - inc * (count - 1) / 2 + k * inc, Speed = d.Speed / 10000f, Born = s.Ms, Life = (int)d.LifetimeMS,
                    Damage = (int)(Random.Next(d.MinDamage, d.MaxDamage + 1) * scale),
                });
        }

        // its shots that have reached a reflection since the last tick (each hits once)
        private static void HitReflections(Entity host, S s, int dt)
        {
            s.Flying.RemoveAll(f => s.Ms - f.Born > f.Life);
            if (s.Reflections.Count == 0)
                return;
            foreach (var f in s.Flying.ToList())
            {
                var (t0, t1) = (Math.Max(0, s.Ms - dt - f.Born), Math.Min(f.Life, s.Ms - f.Born));
                var (cx, cy) = ((float)Math.Cos(f.A), (float)Math.Sin(f.A));
                var (x0, y0, x1, y1) = (f.X + cx * f.Speed * t0, f.Y + cy * f.Speed * t0, f.X + cx * f.Speed * t1, f.Y + cy * f.Speed * t1);
                foreach (var r in s.Reflections.Values)
                {
                    if (r.World != host.World || r.Owner.World != host.World || !Hurtable(r.Owner))
                        continue;
                    if (SegmentDistance(r.X, r.Y, x0, y0, x1, y1) > HitR)
                        continue;
                    Wound(host, r, f.Damage);
                    s.Flying.Remove(f);
                    break;
                }
            }
        }

        // what lands on a reflection lands on its player
        private static void Wound(Entity host, DuatReflection r, int damage)
        {
            r.Owner.Damage(damage, host);
            DuatUtil.Flash(r, 0xFFFF5060);
        }

        private static float SegmentDistance(float px, float py, float x0, float y0, float x1, float y1)
        {
            var (dx, dy) = (x1 - x0, y1 - y0);
            var len = dx * dx + dy * dy;
            var t = len > 0 ? Math.Clamp(((px - x0) * dx + (py - y0) * dy) / len, 0, 1) : 0;
            var (qx, qy) = (x0 + dx * t - px, y0 + dy * t - py);
            return MathF.Sqrt(qx * qx + qy * qy);
        }

        private static void StrikeReflections(Entity host, S s, Position at, double radius, int damage)
        {
            var dmg = (int)(damage * ((host as Enemy)?.DamageScale ?? 1));
            foreach (var r in s.Reflections.Values)
            {
                if (r.World != host.World || r.Owner.World != host.World || !Hurtable(r.Owner))
                    continue;
                if ((r.X - at.X) * (r.X - at.X) + (r.Y - at.Y) * (r.Y - at.Y) <= radius * radius)
                    Wound(host, r, dmg);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                foreach (var r in s.Reflections.Values)
                    Remove(r);
        }
    }

    // The Warden of the Seal (the Broken Wall): Oryx's jailer, four of his wardstones round it. It
    // can't be hurt; it fights as a boss does, its patterns growing with every wardstone broken:
    // walls of shots with gaps, then its two hands (Oryx's gold and turquoise beams) sweeping
    // round it, then volleys at everyone, then strikes from above. The trial is its slam: every so
    // often it gathers itself (a warning), then marks two lines on the floor out from itself,
    // through the nearest player and the furthest (one, for one player); three seconds later the
    // slam runs down each line. A line that meets a wardstone stops there and breaks it, a hit
    // (shown as it is marked: the line ends at the stone); one that meets none runs to the edge, a
    // miss. Whoever is on a line where it runs is struck, so stand behind a wardstone, not in
    // front of it. Four hits and the seal is broken; a third miss and the trial is lost.
    internal class WardenTrial : KeeperTrial
    {
        private const float AnchorR = 8f, StoneR = 0.85f, LineHalf = 0.8f;
        private const int Need = 4, Misses = 3, SlamEvery = 9000, GatherMs = 2200, LineMs = 3000, SlamDamage = 450;
        private const double GoldTurn = 30 * Math.PI / 180, TurqTurn = -22 * Math.PI / 180;

        private class Anchor { public Entity E; public float X, Y; }

        private class Slam { public double A; public float Len; public Anchor Stone; }

        private enum Step { Fighting, Gathering, Marked }

        private class S
        {
            public readonly List<Anchor> Anchors = new();
            public int Hits, Missed;
            public Step Step;
            public int SlamCool = 7000, StepMs, WallCool = 2500, BeamCool, VolleyCool = 1600, FallCool = 2000;
            public double Gold, Turq;
            public readonly List<Slam> Slams = new();
            public bool Done;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S { Gold = Random.NextDouble() * Math.PI * 2 };
            s.Turq = s.Gold + Math.PI;
            for (var k = 0; k < 4; k++)
            {
                var a = Math.PI / 4 + k * Math.PI / 2;
                var (x, y) = (host.X + (float)Math.Cos(a) * AnchorR, host.Y + (float)Math.Sin(a) * AnchorR);
                var e = Make(host, "Oryx's Wardstone", x, y);
                if (e != null)
                    s.Anchors.Add(new Anchor { E = e, X = x, Y = y });
            }
            state = s;
            DuatUtil.Say(host.World, host, "The Warden of the Seal", "BOUND. AS HE BOUND HIM. MY SLAM WILL FIND YOU WHEREVER YOU STAND.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || s.Done)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var players = On(host);

            Slams(host, s, dt, players);
            if (s.Done)
                return;

            // the anchors: lit while someone stands behind one, out from it
            foreach (var a in s.Anchors)
                a.E.AltTextureIndex = players.Any(pl => Behind(host, pl, a)) ? 1 : 0;

            // walls of shots, with a gap to slip through (narrower as the stones go)
            if ((s.WallCool -= dt) <= 0)
            {
                s.WallCool = 3200 - 300 * s.Hits;
                var gap = Random.NextDouble() * Math.PI * 2;
                var half = 0.42 - 0.04 * s.Hits;
                for (var k = 0; k < 36; k++)
                {
                    var a = k * Math.PI / 18;
                    if (Math.Abs(Math.IEEERemainder(a - gap, Math.PI * 2)) < half)
                        continue;
                    Strike.FireFrom(host, host.X, host.Y, 2, a);
                }
            }
            // a stone down: its hands, sweeping round it (still while it slams)
            s.Gold += GoldTurn * dt / 1000;
            s.Turq += TurqTurn * dt / 1000;
            if (s.Hits >= 1 && s.Step == Step.Fighting && (s.BeamCool -= dt) <= 0)
            {
                // 70 ms apart at ten tiles a second: close enough to read as one beam
                s.BeamCool = 70;
                Strike.FireFrom(host, host.X, host.Y, 0, s.Gold);
                Strike.FireFrom(host, host.X, host.Y, 1, s.Turq);
            }
            // two down: volleys at everyone
            if (s.Hits >= 2 && (s.VolleyCool -= dt) <= 0)
            {
                s.VolleyCool = 1800;
                foreach (var pl in players)
                    Strike.FireFrom(host, host.X, host.Y, 3, Angle(host.X, host.Y, pl.X, pl.Y), 3, 0.2);
            }
            // three down: Oryx's strikes from above, on someone
            if (s.Hits >= 3 && (s.FallCool -= dt) <= 0 && players.Count > 0)
            {
                s.FallCool = 1700;
                var t = players[Random.Next(players.Count)];
                Telegraph(host, new Position(t.X, t.Y), 1.6, 1200, 220, DuatUtil.Gold, also: at => Strike.Bolt(host, at, DuatUtil.Gold));
            }
        }

        // whether `pl` stands behind wardstone `a`, as the Warden sees it: within a stone's width
        // of the line out from it through the stone, and further out
        private static bool Behind(Entity host, Entity pl, Anchor a)
        {
            var (dx, dy) = (pl.X - host.X, pl.Y - host.Y);
            var d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < AnchorR + 0.3f)
                return false;
            var (sx, sy) = (a.X - host.X, a.Y - host.Y);
            return MathF.Abs(dx * sy - dy * sx) / d <= StoneR;
        }

        private static void Slams(Entity host, S s, int dt, List<Player> players)
        {
            var world = host.World;
            var p = P(host);
            switch (s.Step)
            {
                case Step.Fighting:
                    if ((s.SlamCool -= dt) > 0 || players.Count == 0)
                        return;
                    s.Step = Step.Gathering;
                    s.StepMs = 0;
                    DuatUtil.Say(world, host, "The Warden of the Seal", s.Hits + s.Missed == 0 ? "THE SEAL GATHERS. HIDE BEHIND HIS STONES, IF YOU DARE." : "THE SEAL GATHERS.");
                    DuatUtil.Flash(host, DuatUtil.Gold);
                    Strike.Arrival(host, new Position(host.X, host.Y), GatherMs, DuatUtil.Gold, 2.2);
                    return;

                case Step.Gathering:
                    if ((s.StepMs += dt) < GatherMs || players.Count == 0)
                        return;
                    // its lines: through the nearest and the furthest
                    var near = players.OrderBy(pl => pl.DistTo(host)).First();
                    var far = players.OrderBy(pl => pl.DistTo(host)).Last();
                    s.Slams.Clear();
                    foreach (var t in near == far ? new[] { near } : new[] { near, far })
                    {
                        var a = Angle(host.X, host.Y, t.X, t.Y);
                        var slam = new Slam { A = a, Len = p.R - 0.5f };
                        // the first wardstone on it
                        foreach (var st in s.Anchors)
                        {
                            var (sx, sy) = (st.X - host.X, st.Y - host.Y);
                            var along = sx * (float)Math.Cos(a) + sy * (float)Math.Sin(a);
                            var off = MathF.Abs(-sx * (float)Math.Sin(a) + sy * (float)Math.Cos(a));
                            if (along > 0 && off <= StoneR && along < slam.Len)
                                (slam.Stone, slam.Len) = (st, along);
                        }
                        s.Slams.Add(slam);
                        for (var d = 1.6f; d <= slam.Len + 0.01f; d += 0.9f)
                            Mark(host, host.X + (float)Math.Cos(a) * d, host.Y + (float)Math.Sin(a) * d, 0.6, LineMs, DuatUtil.Gold);
                        if (slam.Stone != null)
                            Mark(host, slam.Stone.X, slam.Stone.Y, 1.1, LineMs, DuatUtil.Gold, Ring);
                    }
                    s.Step = Step.Marked;
                    s.StepMs = 0;
                    return;

                case Step.Marked:
                    if ((s.StepMs += dt) < LineMs)
                        return;
                    var broke = new HashSet<Anchor>();
                    var missed = 0;
                    var dmg = (int)(SlamDamage * ((host as Enemy)?.DamageScale ?? 1));
                    foreach (var slam in s.Slams)
                    {
                        var (ex, ey) = (host.X + (float)Math.Cos(slam.A) * slam.Len, host.Y + (float)Math.Sin(slam.A) * slam.Len);
                        Strike.Bolt(host, new Position(ex, ey), DuatUtil.Gold);
                        for (var d = 1.6f; d <= slam.Len + 0.01f; d += 1.8f)
                            Mark(host, host.X + (float)Math.Cos(slam.A) * d, host.Y + (float)Math.Sin(slam.A) * d, 0.9, 1, 0xFFFFFFFF);
                        foreach (var pl in DuatUtil.Living(world))
                        {
                            if (!Hurtable(pl) || DuatLayout.FloorOf(pl.Z) != p.Floor)
                                continue;
                            var (dx, dy) = (pl.X - host.X, pl.Y - host.Y);
                            var along = dx * (float)Math.Cos(slam.A) + dy * (float)Math.Sin(slam.A);
                            var off = MathF.Abs(-dx * (float)Math.Sin(slam.A) + dy * (float)Math.Cos(slam.A));
                            if (along > 0 && along <= slam.Len + 0.4f && off <= LineHalf)
                                pl.Damage(dmg, host);
                        }
                        if (slam.Stone != null)
                            broke.Add(slam.Stone);
                        else
                            missed++;
                    }
                    foreach (var st in broke)
                    {
                        s.Anchors.Remove(st);
                        DuatUtil.Blast(world, st.E, 2.5f, DuatUtil.Gold);
                        Remove(st.E);
                    }
                    s.Hits += broke.Count;
                    s.Missed += missed;
                    s.Step = Step.Fighting;
                    s.SlamCool = SlamEvery;
                    if (s.Hits >= Need)
                    {
                        s.Done = true;
                        DuatUtil.Say(world, host, "The Warden of the Seal", "THE SEAL... IS... BROKEN.");
                        Passed(host);
                        return;
                    }
                    if (s.Missed >= Misses)
                    {
                        s.Done = true;
                        DuatUtil.Say(world, host, "The Warden of the Seal", "THE SEAL HOLDS. YOU ARE HELD.");
                        Lost(host);
                        return;
                    }
                    var what = broke.Count > 0 && missed > 0 ? "A wardstone breaks, and a slam misses."
                        : broke.Count > 1 ? "Two wardstones break."
                        : broke.Count == 1 ? "A wardstone breaks."
                        : missed > 1 ? "Both slams miss." : "The slam misses.";
                    foreach (var pl in players)
                        pl.SendInfo($"{what} Broken: {s.Hits} of {Need}. Misses: {s.Missed} of {Misses}.");
                    if (broke.Count > 0)
                        DuatUtil.Say(world, host, "The Warden of the Seal", s.Hits == Need - 1 ? "ONE STONE LEFT. ONE." : "A STONE BREAKS. AND I GROW ANGRY.");
                    return;
            }
        }
    }

    // A keeper that is done (fallen, or leaving with its trial lost) goes: a flash, and it's gone.
    internal class KeeperGone : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            DuatUtil.Blast(host.World, host, 3, 0xFFFFFFFF);
            host.World.LeaveWorld(host);
        }
    }
}
