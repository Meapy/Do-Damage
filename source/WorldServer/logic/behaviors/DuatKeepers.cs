using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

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

    // The Weigher of Stars (the Hall of Weighing): the weighing of the heart. Four stars on the
    // platform's rim fire at the players, two turning spirals and two aimed at whoever carries;
    // stars fall where the carrier stands; and every so often the scales tip, a vast circle marked
    // on the floor before it lands. The objective: the feather of Ma'at appears at the rim; whoever
    // walks onto it carries it (slowed, healing, and the Weigher's sickness can't take them) to the
    // Weigher in the middle; then the heart, the same. Both weighed, it falls.
    internal class WeighingTrial : KeeperTrial
    {
        private const int MassiveEvery = 15000, MassiveWarnMs = 3500, MassiveDamage = 750;
        private const float MassiveR = 8.5f;
        private const int SpinMs = 170, AimMs = 1100, BeamMs = 1300;
        private static readonly string[] Items = { "Feather of Ma'at", "Heart of the Weighed" };

        private class S
        {
            public readonly List<(float X, float Y)> Stars = new();
            public double Spin;
            public int SpinCool, AimCool = 600, BeamCool = 2500, Massive = 9000, CarryCool;
            public Entity Item;
            public int Weighed;
            public int Carrier = -1;
            public int NextItem = 1500;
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
            DuatUtil.Say(host.World, host, "The Weigher of Stars", "Bring me the feather of Ma'at. Then bring me a heart, and we shall see what it weighs.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            var players = On(host);
            var carrier = players.FirstOrDefault(pl => pl.Id == s.Carrier);

            // the feather, then the heart
            if (s.Item == null)
            {
                if ((s.NextItem -= dt) <= 0)
                {
                    var a = Random.NextDouble() * Math.PI * 2;
                    var (x, y) = (p.X + (float)Math.Cos(a) * (p.R - 3), p.Y + (float)Math.Sin(a) * (p.R - 3));
                    s.Item = Make(host, Items[s.Weighed], x, y);
                    s.Carrier = -1;
                    Mark(host, x, y, 1.4, 900, DuatUtil.Gold);
                    foreach (var pl in players)
                        pl.SendInfo(s.Weighed == 0 ? "The feather of Ma'at has fallen at the rim. Carry it to the Weigher." : "A heart waits at the rim. Carry it to the Weigher.");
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
                        s.NextItem = 1500;
                        DuatUtil.Flash(host, DuatUtil.Gold);
                        DuatUtil.Blast(world, host, 3, DuatUtil.Gold);
                        if (s.Weighed >= Items.Length)
                        {
                            DuatUtil.Say(world, host, "The Weigher of Stars", "Feather and heart... the scales are level. Pass, then.");
                            Passed(host);
                            return;
                        }
                        DuatUtil.Say(world, host, "The Weigher of Stars", "The feather is weighed. Now a heart.");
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
            // stars falling where the carrier stands (or anyone, when no one carries)
            if ((s.BeamCool -= dt) <= 0 && players.Count > 0)
            {
                s.BeamCool = BeamMs;
                var target = carrier ?? players[Random.Next(players.Count)];
                var at = new Position(target.X + (float)(Random.NextDouble() - 0.5) * 2.4f, target.Y + (float)(Random.NextDouble() - 0.5) * 2.4f);
                Telegraph(host, at, 1.5, 1100, 220, DuatUtil.Gold, also: a => Strike.Bolt(host, a, DuatUtil.Gold));
            }
            // the scales tip: a vast circle, marked long before it lands
            if ((s.Massive -= dt) <= 0)
            {
                s.Massive = MassiveEvery;
                var a = Random.NextDouble() * Math.PI * 2;
                var at = new Position(p.X + (float)Math.Cos(a) * p.R * 0.45f, p.Y + (float)Math.Sin(a) * p.R * 0.45f);
                DuatUtil.Say(world, host, "The Weigher of Stars", "THE SCALES TIP.");
                DuatUtil.Flash(host, 0xFFE8B848);
                Telegraph(host, at, MassiveR, MassiveWarnMs, MassiveDamage, 0xFFE8B848);
            }
        }
    }

    // The Starwright (the Forge of Stars): a new pattern at its anvil (rings that burst into sparks
    // and a turning double spiral; its hammer coming down on whoever it picks). The objective:
    // marks lit on the floor, one square each; stand on a mark until it's held (3 s, from anyone)
    // and it's forged: it flashes, closes and turns to burning ash. The next marks show faintly
    // while you work, so you can plan a way through the ash. Five rounds; with more players, more
    // marks at once. All forged, it falls.
    internal class ForgeTrial : KeeperTrial
    {
        private const int Rounds = 5, HoldMs = 3000;
        private const string AshTile = "Duat Forged Ash";

        private class Tile { public int X, Y, Charge; public bool Done; }

        private class S
        {
            public List<Tile> Lit = new();
            public List<Tile> Next = new();
            public int Round, MarkMs, RingCool = 1200, SpiralCool, HammerCool = 2600;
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
                foreach (var t in s.Lit.Where(t => !t.Done))
                {
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.62, 550, DuatUtil.Gold, Ring);
                    if (t.Charge > 0)
                        Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.56 * t.Charge / HoldMs, 550, DuatUtil.Gold, Tint);
                }
                // the next marks, faint: plan the way to them
                foreach (var t in s.Next)
                    Mark(host, t.X + 0.5f, t.Y + 0.5f, 0.5, 550, 0xFF6A5A30, Ring);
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

    // The Hour Keeper (the Orrery): kill it before its hours run out. Its hour is ten seconds of a
    // pattern (two hands turning, rings, aimed volleys) that it remembers. When the hour strikes
    // it is still for a second, untouchable, and time runs back: the next hour plays the last one
    // backwards, every shot coming back from where it ended into the keeper, and hitting anyone in
    // the way. Then a new hour forwards, and so on. Its shots stop a little before each hour
    // strikes, so none is left in the air when time turns.
    internal class HourTrial : KeeperTrial
    {
        private const int HourMs = 10000, StrikeMs = 1000;

        private struct Shot { public int At; public float X, Y; public double A; public int Index; }

        private class S
        {
            public bool Back, Striking;
            public int Ms, Hours, Next;
            public double Hand;
            public int HandCool, RingCool = 1200, AimCool = 800;
            public List<Shot> Record = new();
            public List<Shot> Replay = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Hand = Random.NextDouble() * Math.PI * 2 };
            DuatUtil.Say(host.World, host, "The Hour Keeper", "Every hour I strike, time runs back. Mind what returns.");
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
                {
                    // the last hour backwards: each shot leaves where it ended when, played back, it
                    // would have, and flies back to where it was fired
                    s.Replay = s.Record.Select(r => new Shot
                    {
                        At = Math.Max(0, HourMs - r.At - (int)Life(host, r.Index)),
                        X = r.X + (float)Math.Cos(r.A) * Range(host, r.Index),
                        Y = r.Y + (float)Math.Sin(r.A) * Range(host, r.Index),
                        A = r.A + Math.PI,
                        Index = r.Index,
                    }).OrderBy(r => r.At).ToList();
                    s.Next = 0;
                }
                else
                    s.Record.Clear();
                return;
            }

            if (!s.Back)
                Forwards(host, s, dt);
            else
                while (s.Next < s.Replay.Count && s.Replay[s.Next].At <= s.Ms)
                {
                    var r = s.Replay[s.Next++];
                    Strike.FireFrom(host, r.X, r.Y, r.Index, r.A);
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

        // an hour forwards: the hands turning, a ring every two seconds, a volley at someone; each
        // shot remembered. It stops firing once its slowest shot could no longer be gone by the hour.
        private static void Forwards(Entity host, S s, int dt)
        {
            var quietFrom = HourMs - (int)new[] { 0, 1, 2 }.Max(i => Life(host, i));
            if (s.Ms >= quietFrom)
                return;
            void Fire(int index, double a)
            {
                Strike.FireFrom(host, host.X, host.Y, index, a);
                s.Record.Add(new Shot { At = s.Ms, X = host.X, Y = host.Y, A = a, Index = index });
            }
            if ((s.HandCool -= dt) <= 0)
            {
                s.HandCool = 200;
                s.Hand += 0.14;
                Fire(0, s.Hand);
                Fire(0, s.Hand + Math.PI);
            }
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = 2000;
                var b = Random.NextDouble() * Math.PI * 2;
                for (var k = 0; k < 16; k++)
                    Fire(1, b + k * Math.PI / 8);
            }
            if ((s.AimCool -= dt) <= 0)
            {
                s.AimCool = 1500;
                var players = On(host);
                if (players.Count > 0)
                {
                    var t = players[Random.Next(players.Count)];
                    var a = Angle(host.X, host.Y, t.X, t.Y);
                    Fire(2, a - 0.25);
                    Fire(2, a);
                    Fire(2, a + 0.25);
                }
            }
        }
    }

    // The Mirror of the Ka (the Nebula Shoals): every body has its ka, its double. A glowing line
    // splits the platform; across it each player's reflection moves as they do, mirrored (they go
    // left, it goes right), wearing their look. They can't cross the line. What lands on the
    // reflection hurts its player: they share one health. The objective: pairs of switches, one
    // each side, never in mirrored places: both must be pressed (by a player or a reflection)
    // within a moment of each other. Four pairs; after two the line turns a quarter, and what is
    // mirrored turns with it.
    internal class MirrorTrial : KeeperTrial
    {
        private const int Pairs = 4;
        private const string ReflectionId = "Reflection of the Ka";

        private class Switch { public float X, Y; public int Latch; }

        private class S
        {
            public double Line = Math.PI / 2;
            public readonly Dictionary<int, DuatReflection> Reflections = new();
            public readonly Dictionary<int, int> Side = new();
            public readonly Dictionary<int, (float X, float Y)> Safe = new();
            public Switch A, B;
            public int Done, MarkMs, RingCool = 1500, StrikeCool = 2500;
            public bool Turned;
            public double RingA;
        }

        // how long a switch stays pressed after a body leaves it: less time with more hands
        private static int LatchMs(int players) => players >= 3 ? 2000 : 3500;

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
            var s = new S();
            NewPair(host, s);
            state = s;
            DuatUtil.Say(host.World, host, "The Mirror of the Ka", "Every body has its ka. Here is yours. What strikes it, strikes you.");
        }

        // a switch each side of the line, never where the other's mirror image is, and near enough
        // that one player can press one and walk their reflection onto the other in time
        private static void NewPair(Entity host, S s)
        {
            var p = P(host);
            for (var tries = 0; tries < 300; tries++)
            {
                var a = Point(p);
                var b = Point(p);
                var (sa, sb) = (Across(p, s.Line, a.X, a.Y), Across(p, s.Line, b.X, b.Y));
                if (Math.Abs(sa) < 1.5f || Math.Abs(sb) < 1.5f || Math.Sign(sa) == Math.Sign(sb))
                    continue;
                var ma = Mirror(p, s.Line, a.X, a.Y);
                var mb = Mirror(p, s.Line, b.X, b.Y);
                if (Dist(ma, b) < 4 || Dist(a, mb) > 9)
                    continue;
                s.A = new Switch { X = a.X, Y = a.Y };
                s.B = new Switch { X = b.X, Y = b.Y };
                return;
            }
            // no luck: any two across from each other
            s.A = new Switch { X = p.X + 4, Y = p.Y + 3 };
            s.B = new Switch { X = p.X - 4, Y = p.Y + 6 };

            static (float X, float Y) Point((string Name, float X, float Y, float R, int Floor) p)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                var d = 2.5 + Random.NextDouble() * (p.R - 5);
                return (p.X + (float)(Math.Cos(a) * d), p.Y + (float)(Math.Sin(a) * d));
            }
        }

        private static float Dist((float X, float Y) a, (float X, float Y) b) =>
            MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            var players = On(host, 0.5f);
            var run = DuatRun.Of(world);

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

            // the switches: pressed by any body, player or reflection
            var latch = LatchMs(players.Count);
            var bodies = players.Select(pl => (pl.X, pl.Y)).Concat(s.Reflections.Values.Select(r => (r.X, r.Y))).ToList();
            foreach (var sw in new[] { s.A, s.B })
            {
                if (bodies.Any(b => Dist(b, (sw.X, sw.Y)) <= 0.8f))
                    sw.Latch = latch;
                else
                    sw.Latch -= dt;
            }
            if (s.A.Latch > 0 && s.B.Latch > 0)
            {
                s.Done++;
                foreach (var sw in new[] { s.A, s.B })
                    Mark(host, sw.X, sw.Y, 1.2, 300, 0xFFFFFFFF);
                foreach (var pl in players)
                    pl.SendInfo($"Switches: {s.Done} of {Pairs}.");
                if (s.Done >= Pairs)
                {
                    DuatUtil.Say(world, host, "The Mirror of the Ka", "You know your ka now. Go, and take it with you.");
                    Passed(host);
                    return;
                }
                if (s.Done == Pairs / 2 && !s.Turned)
                {
                    // the line turns a quarter: sides are where everyone stands now
                    s.Turned = true;
                    s.Line += Math.PI / 2;
                    s.Side.Clear();
                    s.Safe.Clear();
                    DuatUtil.Say(world, host, "The Mirror of the Ka", "The mirror turns.");
                    DuatUtil.Flash(host, Silver);
                }
                NewPair(host, s);
                s.MarkMs = 0;
            }

            if ((s.MarkMs -= dt) <= 0)
            {
                s.MarkMs = 500;
                var (ux, uy) = ((float)Math.Cos(s.Line), (float)Math.Sin(s.Line));
                for (var t = -p.R + 0.8f; t <= p.R - 0.8f; t += 1.6f)
                    Mark(host, p.X + ux * t, p.Y + uy * t, 0.3, 550, Silver, Tint);
                foreach (var sw in new[] { s.A, s.B })
                {
                    Mark(host, sw.X, sw.Y, 0.75, 550, DuatUtil.Gold, Ring);
                    if (sw.Latch > 0)
                        Mark(host, sw.X, sw.Y, 0.7 * sw.Latch / latch, 550, DuatUtil.Gold, Tint);
                }
            }

            // a light ring of shards from it
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = 1800;
                s.RingA += 0.3;
                Strike.Fire(host, 0, s.RingA, 10, Math.PI / 5);
            }
            // strikes on someone and their reflection at once: what lands on the reflection hurts
            // its player too
            if ((s.StrikeCool -= dt) <= 0 && players.Count > 0)
            {
                s.StrikeCool = 1700;
                var target = players[Random.Next(players.Count)];
                var a = new Position(target.X, target.Y);
                var (mx, my) = Mirror(p, s.Line, a.X, a.Y);
                foreach (var at in new[] { a, new Position(mx, my) })
                    Telegraph(host, at, 1.6, 1300, 230, Silver, also: hit => HitReflections(host, s, hit, 1.6, 230));
            }
        }

        private static void HitReflections(Entity host, S s, Position at, double radius, int damage)
        {
            var dmg = (int)(damage * ((host as Enemy)?.DamageScale ?? 1));
            foreach (var r in s.Reflections.Values)
            {
                if (r.World != host.World || r.Owner.World != host.World || !Hurtable(r.Owner))
                    continue;
                if ((r.X - at.X) * (r.X - at.X) + (r.Y - at.Y) * (r.Y - at.Y) <= radius * radius)
                    r.Owner.Damage(dmg, host);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                foreach (var r in s.Reflections.Values)
                    Remove(r);
        }
    }

    // The Warden of the Seal (the Broken Wall): it chains you as Oryx chained Kheperu. Everyone on
    // its platform is held within a circle round it that slowly shrinks. Two beams sweep round it
    // like a clock's hands, Oryx's gold and turquoise, and walls of shots go out with gaps in them.
    // The objective: break the chain at its anchors, four wardstones round the edge. Stand by a
    // wardstone as a beam comes round, and step aside at the last moment: the beam burns that link
    // (no one near, it passes harmlessly) and the circle grows again. Three links (four with five or
    // more players) and it falls; the circle closing all the way is the trial lost.
    internal class ChainTrial : KeeperTrial
    {
        private const float StartR = 9.5f, MinR = 2.5f, Grow = 3f, MaxR = 11.5f, AnchorR = 8f, BaitR = 2.2f;
        private const double ShrinkPerS = 0.09;
        private const double GoldTurn = 32 * Math.PI / 180, TurqTurn = -24 * Math.PI / 180;

        private class Anchor { public Entity E; public double A; public float X, Y; }

        private class S
        {
            public float R = StartR;
            public readonly List<Anchor> Anchors = new();
            public int Broken, Need, BeamCool, WallCool = 2500, MarkMs;
            public double Gold, Turq;
            public bool Lost;
            public readonly Dictionary<int, int> Pulled = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S { Gold = Random.NextDouble() * Math.PI * 2 };
            s.Turq = s.Gold + Math.PI;
            s.Need = On(host).Count >= 5 ? 4 : 3;
            for (var k = 0; k < 4; k++)
            {
                var a = Math.PI / 4 + k * Math.PI / 2;
                var (x, y) = (host.X + (float)Math.Cos(a) * AnchorR, host.Y + (float)Math.Sin(a) * AnchorR);
                var e = Make(host, "Oryx's Wardstone", x, y);
                if (e != null)
                    s.Anchors.Add(new Anchor { E = e, A = a, X = x, Y = y });
            }
            state = s;
            DuatUtil.Say(host.World, host, "The Warden of the Seal", "BOUND. AS HE BOUND HIM.");
        }

        // whether a hand that turned from a0 to a1 passed over angle `at`
        private static bool Crosses(double a0, double a1, double at)
        {
            var d = Math.IEEERemainder(at - a0, Math.PI * 2);
            var step = a1 - a0;
            return step >= 0 ? d >= 0 && d <= step : d <= 0 && d >= step;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || s.Lost)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var players = On(host, 2);

            s.R -= (float)(ShrinkPerS * dt / 1000);
            if (s.R <= MinR)
            {
                s.Lost = true;
                DuatUtil.Say(world, host, "The Warden of the Seal", "THE CHAIN IS TIGHT. YOU ARE HELD.");
                Lost(host);
                return;
            }

            // the chain: anyone further than the circle is pulled back in
            foreach (var pl in players)
            {
                s.Pulled[pl.Id] = s.Pulled.GetValueOrDefault(pl.Id) - dt;
                var d = pl.DistTo(host);
                if (d <= s.R + 0.3f || s.Pulled[pl.Id] > 0)
                    continue;
                s.Pulled[pl.Id] = 250;
                var k = (s.R - 0.6f) / Math.Max(0.01f, d);
                pl.TeleportPosition(time, host.X + (pl.X - host.X) * k, host.Y + (pl.Y - host.Y) * k, true, pl.Z);
            }

            // the hands
            var (g0, t0) = (s.Gold, s.Turq);
            s.Gold += GoldTurn * dt / 1000;
            s.Turq += TurqTurn * dt / 1000;
            if ((s.BeamCool -= dt) <= 0)
            {
                // 70 ms apart at ten tiles a second: close enough to read as one beam
                s.BeamCool = 70;
                Strike.FireFrom(host, host.X, host.Y, 0, s.Gold);
                Strike.FireFrom(host, host.X, host.Y, 1, s.Turq);
            }

            // the anchors: lit while someone stands by one; a hand passing over a lit one burns it
            foreach (var a in s.Anchors.ToList())
            {
                var near = players.Any(pl => pl.DistTo(a.X, a.Y) <= BaitR);
                a.E.AltTextureIndex = near ? 1 : 0;
                if (!near || !(Crosses(g0, s.Gold, a.A) || Crosses(t0, s.Turq, a.A)))
                    continue;
                s.Anchors.Remove(a);
                s.Broken++;
                s.R = Math.Min(MaxR, s.R + Grow);
                DuatUtil.Blast(world, a.E, 2.5f, DuatUtil.Gold);
                Remove(a.E);
                foreach (var pl in players)
                    pl.SendInfo($"A link of the chain burns: {s.Broken} of {s.Need}.");
                if (s.Broken >= s.Need)
                {
                    DuatUtil.Say(world, host, "The Warden of the Seal", "THE CHAIN... IS... BROKEN.");
                    Passed(host);
                    return;
                }
                DuatUtil.Say(world, host, "The Warden of the Seal", "A LINK BURNS.");
            }

            // walls of shots, with a gap to slip through
            if ((s.WallCool -= dt) <= 0)
            {
                s.WallCool = 3200;
                var gap = Random.NextDouble() * Math.PI * 2;
                for (var k = 0; k < 36; k++)
                {
                    var a = k * Math.PI / 18;
                    if (Math.Abs(Math.IEEERemainder(a - gap, Math.PI * 2)) < 0.4)
                        continue;
                    Strike.FireFrom(host, host.X, host.Y, 2, a);
                }
            }

            if ((s.MarkMs -= dt) <= 0)
            {
                s.MarkMs = 500;
                Mark(host, host.X, host.Y, s.R, 550, DuatUtil.Gold, Ring);
                foreach (var pl in players)
                    for (var t = 1; t <= 4; t++)
                    {
                        var k = t / 5f;
                        Mark(host, host.X + (pl.X - host.X) * k, host.Y + (pl.Y - host.Y) * k, 0.18, 550, 0xFFB07E1C, Tint);
                    }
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
