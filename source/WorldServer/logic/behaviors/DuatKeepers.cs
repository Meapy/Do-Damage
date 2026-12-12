using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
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
    // Whatever a trial puts in the world, and any floor it changes, it gives to its arena
    // (KeeperArena: DuatRun's Things and Painted in a run), cleared when the trial ends.

    // Where a keeper holds its trial, and what the trial has put there. In a run: the platform
    // DuatConductor brought it to (DuatRun.KeeperId), its things and floor DuatRun's, cleared when
    // the trial ends. Anywhere else (spawned by hand, to try a trial): round where it stood, at
    // its platform's size; its trial starts as someone comes near (KeeperAlone), a lost one just
    // ends it, and what it left goes with it (KeeperGone).
    internal class KeeperArena
    {
        private static readonly ConditionalWeakTable<Entity, KeeperArena> Arenas = new();

        public string Name;
        public float X, Y, R;
        public int Floor;
        public bool Alone;
        public List<Entity> Things;
        public List<(int X, int Y, ushort Ground)> Painted;
        public HashSet<(int X, int Y)> Kept;

        public static KeeperArena Of(Entity host) => Arenas.GetValue(host, h =>
        {
            var run = DuatRun.Of(h.World);
            if (run.KeeperId == h.Id && run.Platform != null)
            {
                var p = DuatLayout.Platform(run.Platform);
                return new KeeperArena
                {
                    Name = p.Name, X = p.X, Y = p.Y, R = p.R, Floor = p.Floor,
                    Things = run.Things, Painted = run.Painted, Kept = run.Kept,
                };
            }
            var own = DuatLayout.Keepers.FirstOrDefault(k => k.Keeper == h.ObjectDesc.IdName).Platform;
            return new KeeperArena
            {
                Name = "", X = h.X, Y = h.Y, R = own != null ? DuatLayout.Platform(own).R : 14,
                Floor = DuatLayout.FloorOf(h.Z), Alone = true,
                Things = new List<Entity>(), Painted = new List<(int, int, ushort)>(), Kept = new HashSet<(int, int)>(),
            };
        });

        public List<Player> Players(World world, float margin = 1) =>
            DuatUtil.Living(world).Where(p =>
            {
                var (dx, dy) = (p.X - X, p.Y - Y);
                return DuatLayout.FloorOf(p.Z) == Floor && dx * dx + dy * dy <= (R + margin) * (R + margin);
            }).ToList();

        // a keeper tried on its own: what its trial left goes with it
        public void Clear(World world)
        {
            foreach (var e in Things)
                if (e?.World == world)
                    world.LeaveWorld(e);
            Things.Clear();
            DuatRun.Restore(world, Painted);
            Kept.Clear();
        }
    }

    // A keeper spawned by hand, no run having brought it: a moment after someone comes near, its
    // trial starts round where it stands (to try one anywhere: /spawn on a test server)
    internal class KeeperAlone : Behavior
    {
        private const int StartMs = 1500;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = null;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            var a = KeeperArena.Of(host);
            if (!a.Alone)
                return;
            if (state is not int ms)
            {
                if (a.Players(host.World).Count == 0)
                    return;
                Strike.Arrival(host, new Position(host.X, host.Y), StartMs, DuatUtil.Gold, 2.5);
                state = StartMs;
                return;
            }
            if ((ms -= time.ElapsedMsDelta) > 0)
            {
                state = ms;
                return;
            }
            state = null;
            DuatUtil.Switch(host, "Trial");
        }
    }

    internal abstract class KeeperTrial : Behavior
    {
        // ground marks that neither fill nor flash (Rust clients from this release; older ones
        // draw plain circles): a tint of colour, and a ring
        protected const int Tint = -2, Ring = -3;
        protected const uint Silver = 0xFFDCE6F2;

        protected static (string Name, float X, float Y, float R, int Floor) P(Entity host)
        {
            var a = KeeperArena.Of(host);
            return (a.Name, a.X, a.Y, a.R, a.Floor);
        }

        protected static List<Player> On(Entity host, float margin = 1) => KeeperArena.Of(host).Players(host.World, margin);

        // a keeper tried on its own and killed outright (the Hour Keeper, the Mirror): what its
        // trial left goes with it (in a run, DuatConductor clears it)
        public override void OnDeath(Entity host, ref TickTime time)
        {
            var a = KeeperArena.Of(host);
            if (a.Alone && host.World != null)
                a.Clear(host.World);
        }

        protected static ushort Ground(Entity host, string id) =>
            host.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        // a square of the arena's floor turned to `ground` (what it was kept, once, to come back
        // when the trial ends); not void, nor ground no one walks on, nor under a solid object.
        // Floor.Refresh(host) once all are painted.
        protected static void Paint(Entity host, int x, int y, ushort ground)
        {
            var map = host.World.Map;
            if (ground == 0 || !map.Contains(x, y))
                return;
            var tile = map[x, y];
            if (tile.TileId == 0xFF || tile.TileId == ground)
                return;
            var data = host.GameServer.Resources.GameData;
            if (!data.Tiles.TryGetValue(tile.TileId, out var desc) || desc.NoWalk || tile.ObjType != 0 && tile.ObjDesc?.FullOccupy == true)
                return;
            var a = KeeperArena.Of(host);
            if (a.Kept.Add((x, y)))
                a.Painted.Add((x, y, tile.TileId));
            if (desc.MaxDamage > 0)
                host.World.GroundPaintedOver(x, y, tile.TileId);
            tile.TileId = ground;
            tile.UpdateCount++;
        }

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
                KeeperArena.Of(host).Things.Add(e);
            return e;
        }

        protected static void Remove(Entity e)
        {
            if (e?.World != null)
                e.World.LeaveWorld(e);
        }

        // its trial is passed: the keeper falls (DuatConductor counts it passed when it's gone)
        protected static void Passed(Entity host) => DuatUtil.Switch(host, "Fall");

        // its trial is lost before the clock ran out (DuatConductor judges it); tried on its own,
        // it just leaves
        protected static void Lost(Entity host)
        {
            if (KeeperArena.Of(host).Alone)
                DuatUtil.Switch(host, "Leave");
            else
                DuatRun.Of(host.World).Failed = true;
        }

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
    // Fire. Paths of gold are laid across the hall from its shore to the Weigher in the middle,
    // and every square of its floor that is to burn flashes, glowing, then turns to fire: all but
    // the shore inside its rim, the middle and the paths. The feather of Ma'at appears on the
    // shore at a path's head; whoever walks onto it carries it (slowed, healing, and the Weigher's
    // sickness can't take them) along a path to the Weigher. Out of reach until then, it opens to
    // their blows once the feather is weighed (the Judgement: until it's down to the first of
    // JudgedTo); then new paths are laid (the old ones flash, and burn), and a heart appears; the
    // same, and a second Judgement, down to the second. Then it falls. Meanwhile, two
    // patterns in turn, nine seconds each, made to be dodged along a narrow path, by waiting or
    // pressing on, rather than by stepping aside:
    // - the Rings of the Weighing: slow rings out from the Weigher, three gaps in each, turning
    //   (held while someone carries the feather or the heart: they have to walk into him);
    // - the Stars' Crossfire: the four stars on the shore sweep streams across the lake;
    // through both, two of the stars fire at whoever carries, and stars fall where they stand;
    // and every few seconds Ammit, the devourer of the unworthy, bites: two jaws of fangs marked
    // either side of the carrier, closing from the sides (step on along the path, or back).
    internal class WeighingTrial : KeeperTrial
    {
        // the paths gold, so they stand out from the lapis scales laid in the floor (which burn)
        private const string Lake = "Duat Lake of Fire", PathTile = "Duat Gold Band", Warning = "Duat Lake Warning";
        // until the fire comes (again), the squares to burn flashing, glowing longer than not
        private const int Paths = 3, WarnMs = 2600, GlowMs = 450, DarkMs = 200;
        // the shore inside the rim, the middle round the Weigher, half a path's width
        private const float Shore = 2.2f, Middle = 3.3f, PathHalf = 1.05f;
        private const int AimMs = 1300, FallMs = 1900, PatternMs = 9000, RingMs = 1500, CrossMs = 170, BiteEvery = 8000, BiteWarnMs = 900;
        // its shots (from the Weigher and its stars): 2 aimed at the carrier, 3 a ring's, 4 the
        // crossfire's, 5 a fang
        private const int AimShot = 2, RingShot = 3, CrossShot = 4, Fang = 5;
        private static readonly string[] Items = { "Feather of Ma'at", "Heart of the Weighed" };
        // the Judgements: after the feather, and after the heart, it can be struck until it's down
        // to these (fractions of its health), glowing gold every JudgeGlowMs meanwhile
        private static readonly double[] JudgedTo = { 0.65, 0.3 };
        private const int JudgeGlowMs = 1200;

        private class S
        {
            public readonly List<(float X, float Y)> Stars = new();
            public double RingA, Sweep;
            public int Ms, RingCool = 800, CrossCool, AimCool = 600, FallCool = 2500, BiteCool = 5000, CarryCool;
            public Entity Item;
            public int Weighed, Carrier = -1, NextItem = -1;
            // 0, or which Judgement it's in (1 after the feather, 2 after the heart)
            public int Judging, JudgeGlow;
            public int Warn, FlashCool;
            public bool Lit;
            public HashSet<(int X, int Y)> Laid = new();
            public readonly List<(float X, float Y)> Heads = new();
            // the squares about to burn, and what each is until it does
            public readonly Dictionary<(int X, int Y), ushort> Burning = new();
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
            host.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, -1);
            LayPaths(host, s);
            DuatUtil.Say(host.World, host, "The Weigher of Stars", "The scales hang over the Lake of Fire. Walk my paths, and bring me the feather of Ma'at. Then a heart.");
        }

        // a Judgement begins: it can be struck
        private static void Judge(Entity host, S s)
        {
            s.Judging = s.Weighed;
            s.JudgeGlow = 0;
            host.RemoveCondition(ConditionEffectIndex.Invulnerable);
            DuatUtil.Blast(host.World, host, 6, DuatUtil.Gold);
            DuatUtil.Say(host.World, host, "The Weigher of Stars", s.Weighed == 1
                ? "The feather is weighed. Now I weigh you. Strike me, and let the scales feel it."
                : "The heart is weighed. One weighing left: the hands that carried it. Strike.");
        }

        // and ends: out of reach again; the heart comes, or the scales are level
        private static void Judged(Entity host, S s)
        {
            s.Judging = 0;
            host.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, -1);
            DuatUtil.Flash(host, 0xFFFFFFFF);
            if (s.Weighed >= Items.Length)
            {
                DuatUtil.Say(host.World, host, "The Weigher of Stars", "Feather and heart and hands... the scales are level. Pass, then.");
                Passed(host);
                return;
            }
            DuatUtil.Say(host.World, host, "The Weigher of Stars", "Enough. Now a heart. The lake shifts: find the new paths.");
            LayPaths(host, s);
        }

        // New paths are laid, winding in from the shore to the middle, and the squares that are
        // to burn start flashing (the fire comes when the warning is over).
        private static void LayPaths(Entity host, S s)
        {
            var p = P(host);
            var (path, fire) = (Ground(host, PathTile), Ground(host, Lake));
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
                Paint(host, x, y, path);
            // what is to burn and isn't burning yet: the floor the first time, the old paths after
            s.Burning.Clear();
            var map = host.World.Map;
            foreach (var (x, y) in Squares(p))
                if (Burns(p, x, y) && !s.Laid.Contains((x, y)) && map[x, y].TileId != fire && map[x, y].TileId != 0xFF)
                    s.Burning[(x, y)] = map[x, y].TileId;
            Floor.Refresh(host);
            s.Warn = WarnMs;
            s.FlashCool = 0;
            s.Lit = false;
            DuatUtil.Flash(host, 0xFFE04A1A);
        }

        private static bool Burns((string Name, float X, float Y, float R, int Floor) p, int x, int y)
        {
            var (dx, dy) = (x + 0.5f - p.X, y + 0.5f - p.Y);
            return dx * dx + dy * dy > Middle * Middle;
        }

        // the squares to burn, glowing or not
        private static void Flash(Entity host, S s)
        {
            s.Lit = !s.Lit;
            var warning = Ground(host, Warning);
            foreach (var ((x, y), was) in s.Burning)
                Paint(host, x, y, s.Lit ? warning : was);
            Floor.Refresh(host);
        }

        // the fire: everywhere but the shore, the middle and the paths
        private static void Flood(Entity host, S s)
        {
            var p = P(host);
            var fire = Ground(host, Lake);
            foreach (var (x, y) in Squares(p))
                if (Burns(p, x, y) && !s.Laid.Contains((x, y)))
                    Paint(host, x, y, fire);
            s.Burning.Clear();
            Floor.Refresh(host);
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

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var players = On(host);
            var carrier = players.FirstOrDefault(pl => pl.Id == s.Carrier);

            // a Judgement: struck down to its mark, it ends
            if (s.Judging > 0 && host is Enemy weigher)
            {
                if (weigher.Health <= weigher.MaxHealth * JudgedTo[s.Judging - 1])
                {
                    Judged(host, s);
                    if (s.Weighed >= Items.Length)
                        return;
                }
                else if ((s.JudgeGlow -= dt) <= 0)
                {
                    s.JudgeGlow = JudgeGlowMs;
                    DuatUtil.Flash(host, DuatUtil.Gold);
                }
            }

            if (s.Warn > 0)
            {
                if ((s.Warn -= dt) <= 0)
                {
                    Flood(host, s);
                    if (s.Item == null)
                        s.NextItem = 600;
                }
                else if ((s.FlashCool -= dt) <= 0)
                {
                    Flash(host, s);
                    s.FlashCool = s.Lit ? GlowMs : DarkMs;
                }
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
                        Judge(host, s);
                    }
                }
            }

            s.Ms += dt;
            var p = P(host);
            if (s.Ms / PatternMs % 2 == 0)
            {
                // the Rings of the Weighing: twenty-four, three gaps of two, turning; held while
                // someone carries the feather or the heart, as they have to walk into him
                if (carrier == null && (s.RingCool -= dt) <= 0)
                {
                    s.RingCool = RingMs;
                    s.RingA += 0.3;
                    for (var k = 0; k < 24; k++)
                        if (k % 8 >= 2)
                            Strike.FireFrom(host, host.X, host.Y, RingShot, s.RingA + k * Math.PI / 12);
                }
            }
            else if ((s.CrossCool -= dt) <= 0)
            {
                // the Stars' Crossfire: each star's stream sweeping forty degrees either side of
                // the middle, each a quarter of a sweep after the last
                s.CrossCool = CrossMs;
                s.Sweep += CrossMs / 4000.0 * Math.PI * 2;
                for (var k = 0; k < s.Stars.Count; k++)
                {
                    var (x, y) = s.Stars[k];
                    Strike.FireFrom(host, x, y, CrossShot, Angle(x, y, p.X, p.Y) + Math.Sin(s.Sweep + k * Math.PI / 2) * 40 * Math.PI / 180);
                }
            }
            // through both: the aimed shots, from the second and fourth stars, at whoever carries
            // (else the nearest)
            if ((s.AimCool -= dt) <= 0 && players.Count > 0)
            {
                s.AimCool = AimMs;
                foreach (var k in new[] { 1, 3 })
                {
                    var (x, y) = s.Stars[k];
                    var target = carrier ?? players.OrderBy(pl => pl.DistTo(x, y)).First();
                    Strike.FireFrom(host, x, y, AimShot, Angle(x, y, target.X, target.Y), 3, 0.2);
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
            // Ammit's bite
            if ((s.BiteCool -= dt) <= 0 && players.Count > 0)
            {
                s.BiteCool = BiteEvery;
                Bite(host, carrier ?? players[Random.Next(players.Count)]);
            }
        }

        // Ammit bites at `target`: five fangs marked on each side of them (as they face the
        // Weigher), three tiles off, which a moment later fly in at where they stood and on
        private static void Bite(Entity host, Player target)
        {
            var (tx, ty) = (target.X, target.Y);
            var ahead = Angle(tx, ty, host.X, host.Y);
            var fangs = new List<(float X, float Y)>();
            foreach (var side in new[] { 1, -1 })
                for (var k = 0; k < 5; k++)
                {
                    var a = ahead + side * (50 + k * 20) * Math.PI / 180;
                    fangs.Add((tx + (float)Math.Cos(a) * 3.2f, ty + (float)Math.Sin(a) * 3.2f));
                }
            foreach (var (x, y) in fangs)
                Mark(host, x, y, 0.45, BiteWarnMs, 0xFF3CC8A0);
            DuatUtil.Flash(host, 0xFF3CC8A0);
            host.World.StartNewTimer(BiteWarnMs, (w, t) =>
            {
                if (host.World != w)
                    return;
                foreach (var (x, y) in fangs)
                    Strike.FireFrom(host, x, y, Fang, Angle(x, y, tx, ty));
            });
        }
    }

    // The Starwright (the Forge of Stars), the smith. Two patterns in turn, nine seconds each:
    // - the Forge Bloom: rings of sparks that fly out four tiles and burst, each into three;
    // - the Bellows: a fan of fire sweeping back and forth across the forge, as a bellows breathes;
    // through both, the embers of his anvil: a double spiral whose sparks curve as they fly; and
    // every few seconds his hammer: he raises it (a warning at his feet, and the floor in a cone
    // out from him at someone glows red-hot), brings it down (the ground shakes) and four waves of
    // sparks roll out along the cone, each wave's sparks between the last one's: get out of the
    // cone, or between the sparks. The objective, his castings (as Kheperu's Two Lights): four
    // times, three pools of star-metal are poured across the forge, cyan, gold and white, and he
    // glows the colour of the one he'll keep, naming it in a word. He holds his fire (all but his
    // embers) while everyone chooses; then the rest of the forge glows red-hot, and a moment later
    // all of it but his pool bursts: whoever isn't standing in it takes CastDamage, through
    // armour, and the casting is spoilt. Three castings kept and it falls; a second spoilt and the
    // trial is lost.
    internal class ForgeTrial : KeeperTrial
    {
        private const int Castings = 4, Keep = 3, FirstCast = 6000, CastEvery = 13000;
        // a casting: the pools come, he glows his colour every GlowMs; red-hot from HotAt; it
        // bursts at BurstAt, and the floor is put back AfterMs later
        private const int HotAt = 2200, BurstAt = 3800, AfterMs = 700, GlowMs = 400, CastDamage = 200;
        // the pools: this big, this far out from him, at least this far round from each other
        private const float PoolR = 2.6f, PoolFrom = 7.5f;
        private const double PoolApart = 95 * Math.PI / 180;
        private const string HotTile = "Duat Forge Hot";
        // the star-metals: the ground of a pool, his glow, and the word he names it with
        private static readonly (string Tile, uint Color, string Word)[] Metals =
        {
            ("Duat Forge Cyan", 0xFF3EC8F0, "Cold as the far stars."),
            ("Duat Forge Gold", 0xFFF2C14E, "Bright as the sun's crown."),
            ("Duat Forge White", 0xFFF4F8FF, "White as a star's heart."),
        };

        // its shots: 0 the embers (they curve), 1 a bloom's sparks, 2 a bloom's ring, 3 the
        // bellows' fire, 4 the hammer's waves
        private const int Ember = 0, Burst = 1, Bloom = 2, Bellows = 3, Wave = 4;
        private const int PatternMs = 9000, HammerEvery = 6500, RaiseMs = 1300;
        // the hammer's cone: as wide as its waves (eighty degrees), as far as they roll; the hot
        // floor stays this long after the slam
        private const double ConeHalf = 42 * Math.PI / 180;
        private const float ConeReach = 14.5f;
        private const int ConeAfterMs = 500;

        private class Pool { public float X, Y; public int Metal; public readonly HashSet<(int X, int Y)> Squares = new(); }

        private class S
        {
            public int Ms, BloomCool = 1200, SpiralCool, BellowsCool, HammerCool = 4000;
            public double Spiral, Breath;
            // the castings: when the next comes, how far into one (-1: none), how many kept and spoilt
            public int CastCool = FirstCast, CastMs = -1, Cast, Kept, Spoilt, GlowCool;
            public bool Hot;
            public int Right;
            public readonly List<Pool> Pools = new();
            // what a casting painted, and what each square was, to put back after it
            public readonly List<(int X, int Y, ushort Was)> Painted = new();
            public readonly HashSet<(int X, int Y)> PaintedAt = new();
            // until when (Ms) the hammer's cone may still be on the floor
            public int HammerBusy;
            public bool Done;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
            DuatUtil.Say(host.World, host, "The Starwright", "I pour four castings. Stand in the metal I keep, and I keep you too. Three, and you may pass.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || s.Done)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var players = On(host);
            s.Ms += dt;

            Casting(host, s, dt, players);
            if (s.Done)
                return;
            // he holds his fire (but his embers) from the pools' coming until the forge goes red-hot
            var hold = s.CastMs >= 0 && s.CastMs < HotAt;

            if (!hold && s.Ms / PatternMs % 2 == 0)
            {
                // the Forge Bloom: twelve sparks out four tiles, each bursting into three
                if ((s.BloomCool -= dt) <= 0)
                {
                    s.BloomCool = 1700;
                    var b = Random.NextDouble() * Math.PI * 2;
                    var (hx, hy) = (host.X, host.Y);
                    Strike.FireFrom(host, hx, hy, Bloom, b, 12, Math.PI / 6);
                    var legs = host.ObjectDesc.Projectiles.TryGetValue(Bloom, out var leg) ? leg.Speed / 10 * leg.LifetimeMS / 1000 : 4f;
                    world.StartNewTimer(700, (w, tt) =>
                    {
                        if (host.World != w)
                            return;
                        for (var k = 0; k < 12; k++)
                        {
                            var a = b - Math.PI / 6 * 5.5 + k * Math.PI / 6;
                            Strike.FireFrom(host, hx + (float)Math.Cos(a) * legs, hy + (float)Math.Sin(a) * legs, Burst, a, 3, 0.4);
                        }
                    });
                }
            }
            else if (!hold && (s.BellowsCool -= dt) <= 0 && players.Count > 0)
            {
                // the Bellows: a fan of five swinging seventy degrees either side of the middle of
                // them all, over three seconds
                s.BellowsCool = 150;
                s.Breath += 150 / 3000.0 * Math.PI * 2;
                var (mx, my) = (players.Average(pl => pl.X), players.Average(pl => pl.Y));
                var mid = Math.Abs(mx - host.X) + Math.Abs(my - host.Y) < 1 ? 0 : Angle(host.X, host.Y, (float)mx, (float)my);
                Strike.FireFrom(host, host.X, host.Y, Bellows, mid + Math.Sin(s.Breath) * 70 * Math.PI / 180, 5, 0.12);
            }
            // the embers of his anvil, through both: a double spiral, its sparks curving
            if ((s.SpiralCool -= dt) <= 0)
            {
                s.SpiralCool = 260;
                s.Spiral += 0.21;
                Strike.FireFrom(host, host.X, host.Y, Ember, s.Spiral, 2, Math.PI);
            }
            // the hammer: raised, its cone glowing on the floor, then down along it (never while a
            // casting is on the floor, nor so near the next that its cone would still be there)
            if ((s.HammerCool -= dt) <= 0 && players.Count > 0)
            {
                if (s.CastMs >= 0 || s.Cast < Castings && s.CastCool < RaiseMs + ConeAfterMs + 600)
                {
                    s.HammerCool = 1000;
                    return;
                }
                s.HammerCool = HammerEvery;
                s.HammerBusy = s.Ms + RaiseMs + ConeAfterMs + 200;
                var target = players[Random.Next(players.Count)];
                var a = Angle(host.X, host.Y, target.X, target.Y);
                DuatUtil.Flash(host, DuatUtil.Lime);
                Strike.Arrival(host, new Position(host.X, host.Y), RaiseMs, DuatUtil.Lime, 2.2);
                var cone = Cone(host, a);
                world.StartNewTimer(RaiseMs, (w, tt) =>
                {
                    if (host.World != w || host.CurrentState?.Name != "Trial")
                        return;
                    Slam(host, a);
                    w.StartNewTimer(ConeAfterMs, (w2, t2) =>
                    {
                        if (host.World != w2 || host.CurrentState?.Name != "Trial")
                            return;
                        foreach (var (x, y, was) in cone)
                            if (w2.Map[x, y].TileId == Ground(host, HotTile))
                                Paint(host, x, y, was);
                        Floor.Refresh(host);
                    });
                });
            }
        }

        // His castings: one every CastEvery (none while his hammer's cone is on the floor): the
        // pools, his glow, the forge red-hot, the burst, the floor put back; three kept, it falls;
        // two spoilt, the trial is lost.
        private static void Casting(Entity host, S s, int dt, List<Player> players)
        {
            var world = host.World;
            if (s.CastMs < 0)
            {
                if (s.Cast >= Castings || (s.CastCool -= dt) > 0 || s.Ms < s.HammerBusy || players.Count == 0)
                    return;
                Pour(host, s);
                return;
            }
            s.CastMs += dt;
            var metal = Metals[s.Pools[s.Right].Metal];
            if ((s.GlowCool -= dt) <= 0 && s.CastMs < BurstAt)
            {
                s.GlowCool = GlowMs;
                DuatUtil.Flash(host, metal.Color);
            }
            // the rest of the forge goes red-hot
            if (!s.Hot && s.CastMs >= HotAt)
            {
                s.Hot = true;
                var hot = Ground(host, HotTile);
                var inPools = s.Pools.SelectMany(pl => pl.Squares).ToHashSet();
                foreach (var (x, y) in Squares(host))
                    if (!inPools.Contains((x, y)))
                        PaintKept(host, s, x, y, hot);
                Floor.Refresh(host);
            }
            if (s.CastMs >= BurstAt && s.CastMs - dt < BurstAt)
                Ignite(host, s, players);
            if (s.Done)
                return;
            if (s.CastMs >= BurstAt + AfterMs)
            {
                foreach (var (x, y, was) in s.Painted)
                    Paint(host, x, y, was);
                s.Painted.Clear();
                s.PaintedAt.Clear();
                s.Pools.Clear();
                Floor.Refresh(host);
                s.CastMs = -1;
                s.CastCool = CastEvery - BurstAt - AfterMs;
            }
        }

        // three pools across the forge, apart from each other, a metal each; he keeps one
        private static void Pour(Entity host, S s)
        {
            var p = P(host);
            s.CastMs = 0;
            s.Hot = false;
            s.GlowCool = 0;
            s.Cast++;
            var metals = Enumerable.Range(0, Metals.Length).OrderBy(_ => Random.Next()).ToList();
            var angles = new List<double>();
            for (var tries = 0; angles.Count < metals.Count && tries < 200; tries++)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                if (angles.All(o => Math.Abs(Math.IEEERemainder(a - o, Math.PI * 2)) >= PoolApart))
                    angles.Add(a);
            }
            // (were the tries to run out, evenly round instead)
            if (angles.Count < metals.Count)
            {
                var a0 = Random.NextDouble() * Math.PI * 2;
                angles = metals.Select((_, k) => a0 + k * Math.PI * 2 / metals.Count).ToList();
            }
            for (var k = 0; k < metals.Count; k++)
            {
                var from = Math.Min(PoolFrom, p.R - PoolR - 2);
                var pool = new Pool { X = host.X + (float)Math.Cos(angles[k]) * from, Y = host.Y + (float)Math.Sin(angles[k]) * from, Metal = metals[k] };
                var ground = Ground(host, Metals[pool.Metal].Tile);
                for (var y = (int)(pool.Y - PoolR); y <= (int)(pool.Y + PoolR); y++)
                    for (var x = (int)(pool.X - PoolR); x <= (int)(pool.X + PoolR); x++)
                        if ((x + 0.5f - pool.X) * (x + 0.5f - pool.X) + (y + 0.5f - pool.Y) * (y + 0.5f - pool.Y) <= PoolR * PoolR)
                        {
                            PaintKept(host, s, x, y, ground);
                            pool.Squares.Add((x, y));
                        }
                s.Pools.Add(pool);
            }
            Floor.Refresh(host);
            s.Right = Random.Next(s.Pools.Count);
            var metal = Metals[s.Pools[s.Right].Metal];
            DuatUtil.Blast(host.World, host, 3, metal.Color);
            DuatUtil.Say(host.World, host, "The Starwright", metal.Word);
            foreach (var pl in On(host))
                pl.SendInfo($"Casting {s.Cast} of {Castings}: stand in the pool of the colour he glows.");
        }

        // all the forge but his pool bursts: whoever isn't in it is burnt, and the casting spoilt
        private static void Ignite(Entity host, S s, List<Player> players)
        {
            var world = host.World;
            var right = s.Pools[s.Right];
            var color = Metals[right.Metal].Color;
            world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
            var p = P(host);
            for (var k = 0; k < 26; k++)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                var d = Math.Sqrt(Random.NextDouble()) * (p.R - 1);
                var (x, y) = (p.X + (float)(Math.Cos(a) * d), p.Y + (float)(Math.Sin(a) * d));
                if ((x - right.X) * (x - right.X) + (y - right.Y) * (y - right.Y) < (PoolR + 1) * (PoolR + 1))
                    continue;
                Blast(world, host, x, y, 2.2f, 0xFFFF6A1A);
            }
            foreach (var pool in s.Pools)
                Blast(world, host, pool.X, pool.Y, pool == right ? PoolR : PoolR + 1, Metals[pool.Metal].Color);
            var burnt = 0;
            foreach (var pl in players)
            {
                var (dx, dy) = (pl.X - right.X, pl.Y - right.Y);
                if (dx * dx + dy * dy <= (PoolR + 0.3f) * (PoolR + 0.3f))
                    continue;
                burnt++;
                DuatUtil.Hurt(pl, (int)(CastDamage * ((host as Enemy)?.DamageScale ?? 1)), host, pierce: true);
            }
            if (burnt == 0 && players.Count > 0)
                s.Kept++;
            else
                s.Spoilt++;
            var tally = $"Castings kept: {s.Kept} of {Keep}. Spoilt: {s.Spoilt} of {Castings - Keep + 1}.";
            foreach (var pl in On(host))
                pl.SendInfo((burnt == 0 ? "The casting holds. " : "The casting is spoilt. ") + tally);
            if (s.Kept >= Keep)
            {
                s.Done = true;
                DuatUtil.Say(world, host, "The Starwright", "Good work. Better than mine. Go on.");
                Passed(host);
            }
            else if (s.Spoilt > Castings - Keep)
            {
                s.Done = true;
                DuatUtil.Say(world, host, "The Starwright", "Spoilt. All of it. Useless.");
                Lost(host);
            }
            else
                DuatUtil.Say(world, host, "The Starwright", burnt == 0 ? "It holds." : "Spoilt. Again.");
        }

        private static void Blast(World world, Entity host, float x, float y, float r, uint color)
        {
            var at = new Position(x, y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.BlastWave,
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(r, 0),
                Color = new ARGB(color),
            }, ref at);
        }

        // a square painted for a casting, and what it was (once), to put back after
        private static void PaintKept(Entity host, S s, int x, int y, ushort ground)
        {
            var map = host.World.Map;
            if (!map.Contains(x, y))
                return;
            var was = map[x, y].TileId;
            Paint(host, x, y, ground);
            if (map[x, y].TileId == ground && was != ground && s.PaintedAt.Add((x, y)))
                s.Painted.Add((x, y, was));
        }

        // the forge's squares, out to its rim
        private static IEnumerable<(int X, int Y)> Squares(Entity host)
        {
            var p = P(host);
            for (var y = (int)(p.Y - p.R); y <= (int)(p.Y + p.R); y++)
                for (var x = (int)(p.X - p.R); x <= (int)(p.X + p.R); x++)
                    if ((x + 0.5f - p.X) * (x + 0.5f - p.X) + (y + 0.5f - p.Y) * (y + 0.5f - p.Y) <= p.R * p.R)
                        yield return (x, y);
        }

        // the floor in the hammer's cone glows red-hot: the squares changed, and what each was
        private static List<(int X, int Y, ushort Was)> Cone(Entity host, double a)
        {
            var hot = Ground(host, HotTile);
            var map = host.World.Map;
            var cone = new List<(int, int, ushort)>();
            for (var y = (int)(host.Y - ConeReach); y <= (int)(host.Y + ConeReach); y++)
                for (var x = (int)(host.X - ConeReach); x <= (int)(host.X + ConeReach); x++)
                {
                    var (dx, dy) = (x + 0.5f - host.X, y + 0.5f - host.Y);
                    var d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 1.2f || d > ConeReach || !map.Contains(x, y))
                        continue;
                    if (Math.Abs(Math.IEEERemainder(Math.Atan2(dy, dx) - a, Math.PI * 2)) > ConeHalf)
                        continue;
                    var was = map[x, y].TileId;
                    if (was == 0xFF || was == hot)
                        continue;
                    Paint(host, x, y, hot);
                    if (map[x, y].TileId == hot)
                        cone.Add((x, y, was));
                }
            Floor.Refresh(host);
            return cone;
        }

        // the hammer comes down: the ground shakes, and four waves of eleven sparks roll out at
        // `a`, eighty degrees wide, each between the last one's
        private static void Slam(Entity host, double a)
        {
            host.World.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
            DuatUtil.Blast(host.World, host, 3, DuatUtil.Lime);
            const double inc = 80 * Math.PI / 180 / 10;
            for (var k = 0; k < 4; k++)
            {
                var off = k % 2 == 0 ? 0 : inc / 2;
                host.World.StartNewTimer(k * 160, (w, tt) =>
                {
                    if (host.World == w)
                        Strike.FireFrom(host, host.X, host.Y, Wave, a + off, 11, inc);
                });
            }
        }
    }

    // The Hour Keeper (the Orrery): kill it before its hours run out. Its hours come in turn, two
    // kinds, each played forwards and then backwards, an hour striking each time it's brought
    // down another fifth of its health (Marks), and below the last its last hour:
    // - the Hour of the Flower: four loops of shots pouring out of it, each shot turning a whole
    //   circle in its life and coming back into it (TurnRate, tools/build_duat.py), the four
    //   streams turning round it clockwise as they pour: a flower of four petals ten tiles across
    //   turning over the floor, the Orrery only a little wider (tools/build_duat.py ORRERY_R).
    //   Safe: between the petals, halfway out, and past their tips, for whoever turns with them;
    // - the Hour of the Hands: a clock's hands of shots turning round it, the minute hand (two
    //   streams of needles, opposite) quick and the hour hand (a thick one) slow, so the minute
    //   hand comes round past the hour hand, and every second a tick, a ring of twelve slow
    //   sparks, one for each hour; keep between the hands, and cross the minute hand where its
    //   needles part.
    // Through both, four arms of shots run straight out from it to the arena's corners, the cross
    // turning slowly, with gaps to slip through, and now and then a volley at someone; in the
    // first two hours a pendulum too, a fan swinging to and fro across the players. Brought down
    // to the next mark, it stops firing and can't be hurt until its last shot is gone, so it's
    // empty when the hour strikes. Then it is still for a second and time runs back: the next
    // hour is the last one's kind run backwards (the flower's loops curling and turning the other
    // way round, or the hands running back), while rings close in on it from the arena's rim, as
    // the Gravity Well's do; then a new hour of the other kind forwards. Its last hour, from a fifth of its health until
    // it falls: the flower and the minute hand at once, and the rings closing in. Every eight to
    // twelve seconds between its strikes it flashes silver, and a moment later everything turning
    // round it (the flower, the hands, the cross) turns back the other way (Swap): turn with it. All
    // the while the floor warns: spots flash orange, then red, and go black, and whoever stands on one
    // then is paralysed for a second (in its last hour, more of them, more often).
    internal class HourTrial : KeeperTrial
    {
        // a volley of the loops every tick (0.7 tiles apart, too close to slip between), of the
        // arms every 0.35 s (two tiles apart), at someone every 2.4 s
        private const int StrikeMs = 1000, LoopMs = 100, ArmMs = 350, AimMs = 2400;
        // now and then everything turning round it turns back: every SwapMin to SwapMax, warned
        // SwapWarnMs before
        private const int SwapMin = 8000, SwapMax = 12000, SwapWarnMs = 800;
        // the hours strike as it's brought down to these (fractions of its health); below the
        // last comes its last hour, until it falls
        private static readonly double[] Marks = { 0.8, 0.6, 0.4, 0.2 };
        // the hands' streams, the ticks
        private const int MinuteMs = 120, HourHandMs = 170, TickMs = 1000;
        // the pendulum (its first hours, both kinds): a fan of three every PendulumMs, swinging
        // either side of the way to the players and back over SwingMs
        private const int PendulumMs = 300, SwingMs = 2400, PendulumHours = 4;
        private const double Swing = 60 * Math.PI / 180;
        // the rings closing in as an hour runs back: RingShots from the rim, every RingMs, each
        // ring turned half a step from the last
        private const int RingMs = 1100, RingShots = 24;
        // its last hour: the minute hand's needles further apart, rings closing in less often, and
        // the floor warning in more places, more often
        private const int LastMinuteMs = 170, LastRingMs = 1700, LastSpotsMs = 3000, LastSpotCount = 7;
        // the floor's warnings: every SpotsMs a few spots (a cross of five squares) flash orange,
        // then red and orange in turn, and go black at BlackAt (whoever is on one then is
        // paralysed for ParalyzeMs); black until ClearAt, then the floor comes back
        private const int SpotsMs = 4500, SpotCount = 5, RedAt = 900, FlashMs = 350, BlackAt = 2700, ClearAt = 4200, ParalyzeMs = 1000;
        private const string WarnTile = "Duat Hour Warn", RedTile = "Duat Hour Red", BlackTile = "Duat Hour Dark";
        private static readonly (int X, int Y)[] Cross = { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) };
        // how fast the flower, the hands and the cross turn, radians a second: the flower
        // clockwise, the cross the other way; both hands clockwise (all of them the other way
        // round while it has turned them back, Swap)
        private const double FlowerTurn = 22 * Math.PI / 180, ArmTurn = -16 * Math.PI / 180;
        private const double MinuteTurn = 48 * Math.PI / 180, HourTurn = 14 * Math.PI / 180;
        // its shots: a loop's turning clockwise, and back; an aimed one; an arm's; the minute
        // hand's; the hour hand's; a tick's; the pendulum's; a closing ring's (from the rim to it)
        private const int Loop = 0, LoopBack = 1, Aimed = 2, Arm = 5, Minute = 6, HourHand = 7, Ticking = 8, Pendulum = 9, Closing = 10;
        private static readonly int[] FlowerShots = { Loop, Arm, Aimed, Pendulum }, HandShots = { Minute, HourHand, Ticking, Arm, Aimed, Pendulum },
            FlowerBackShots = { LoopBack, Closing, Arm, Aimed }, HandBackShots = { Minute, HourHand, Ticking, Closing, Arm, Aimed };

        private class Spot { public int Ms, Shown = -1; public readonly List<(int X, int Y, ushort Was)> Squares = new(); }

        private class S
        {
            public bool Back, Striking, Hands, Winding, Last;
            // Ms: into the hour (or its winding down, or its strike)
            public int Ms, Hours, WindFor;
            public double Flower, Cross, MinuteA, HourA, TickA, Axis, RingA;
            public int LoopCool, ArmCool = 600, AimCool = 900, MinuteCool, HourHandCool, TickCool, PendulumCool, SwingT, RingCool, SpotCool = 2000;
            // which way round everything turns (-1: turned back, Swap), when it next turns back,
            // and how long until it does once warned (-1: not warned)
            public int Dir = 1, SwapCool, SwapWarn = -1;
            public readonly List<Spot> Spots = new();
            public readonly HashSet<(int X, int Y)> Taken = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var f = Random.NextDouble() * Math.PI * 2;
            state = new S { Flower = f, Cross = f + Math.PI / 4, MinuteA = f, HourA = f + Math.PI * 0.6, Axis = f, SwapCool = Random.Next(SwapMin, SwapMax + 1) };
            DuatUtil.Say(host.World, host, "The Hour Keeper", "Turn with my hours, or be cut by them. Every hour you take from me strikes, and time runs back.");
        }

        private static float Life(Entity host, int index) =>
            host.ObjectDesc.Projectiles.TryGetValue(index, out var d) ? d.LifetimeMS : 1000;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            Spots(host, s, dt);
            if (s.Striking)
            {
                if (s.Ms < StrikeMs)
                    return;
                s.Striking = false;
                s.Ms = 0;
                if (s.Hours >= Marks.Length)
                {
                    // its last hour, until it falls
                    s.Last = true;
                    s.Back = false;
                    Reset(host, s);
                    s.RingCool = LastRingMs / 2;
                    DuatUtil.Flash(host, 0xFFE0303A);
                    DuatUtil.Say(host.World, host, "The Hour Keeper", "My last hour. Every hand of it at once.");
                    return;
                }
                s.Back = !s.Back;
                if (s.Back)
                {
                    // the same hour run back: its patterns from where they stopped, the other way
                    Cools(s);
                    s.RingCool = 0;
                }
                else
                {
                    // a new hour, of the other kind
                    s.Hands = !s.Hands;
                    Reset(host, s);
                    DuatUtil.Say(host.World, host, "The Hour Keeper", s.Hands ? "The hour of the hands." : "The hour of the flower.");
                }
                return;
            }

            // brought down to its next mark, the hour winds down: no new shots, out of reach,
            // until the last of them is gone (so it's empty when it strikes); then it strikes
            if (!s.Winding && !s.Last && host is Enemy keeper && keeper.Health <= keeper.MaxHealth * Marks[s.Hours])
            {
                s.Winding = true;
                var shots = s.Back ? s.Hands ? HandBackShots : FlowerBackShots : s.Hands ? HandShots : FlowerShots;
                s.WindFor = (int)shots.Max(i => Life(host, i));
                s.Ms = 0;
            }
            if (s.Winding)
            {
                Quiet(host);
                if (s.Ms >= s.WindFor)
                {
                    s.Winding = false;
                    Strikes(host, s);
                }
                return;
            }

            Swap(host, s, dt);
            if (s.Last)
                Last(host, s, dt);
            else if (!s.Back)
                Forwards(host, s, dt);
            else
                Backwards(host, s, dt);
        }

        // the hour strikes: still for a second, out of reach (and what it had turned back turns
        // the right way round again)
        private static void Strikes(Entity host, S s)
        {
            s.Striking = true;
            s.Ms = 0;
            s.Hours++;
            s.Dir = 1;
            s.SwapWarn = -1;
            s.SwapCool = Random.Next(SwapMin, SwapMax + 1);
            host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, StrikeMs));
            DuatUtil.Flash(host, DuatUtil.Gold);
            DuatUtil.Blast(host.World, host, 4, DuatUtil.Gold);
            if (s.Hours <= 2)
                DuatUtil.Say(host.World, host, "The Hour Keeper", s.Back ? "The hour strikes. Forwards again." : "The hour strikes. Time returns.");
        }

        // a new hour forwards: every pattern from its start
        private static void Reset(Entity host, S s)
        {
            Cools(s);
            s.Axis = Towards(host, s.Axis);
        }

        private static void Cools(S s)
        {
            s.LoopCool = s.MinuteCool = s.HourHandCool = s.TickCool = s.PendulumCool = s.SwingT = 0;
            s.ArmCool = 600;
            s.AimCool = 900;
        }

        // no new shots until the hour strikes: it can't be hurt meanwhile (renewed every tick, so
        // it lasts until the strike's own)
        private static void Quiet(Entity host) =>
            host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 400));

        // Now and then, between its strikes, everything turning round it turns back the other way:
        // first it flashes silver, so whoever turns with it can turn too.
        private static void Swap(Entity host, S s, int dt)
        {
            if (s.SwapWarn >= 0)
            {
                if ((s.SwapWarn -= dt) < 0)
                    s.Dir = -s.Dir;
                return;
            }
            if ((s.SwapCool -= dt) > 0)
                return;
            s.SwapCool = Random.Next(SwapMin, SwapMax + 1);
            s.SwapWarn = SwapWarnMs;
            DuatUtil.Flash(host, Silver);
            DuatUtil.Blast(host.World, host, 3, Silver);
        }

        // An hour backwards: the last hour's kind run the other way. The flower's loops curl the
        // other way round as they pour (each its forward twin's mirror image) and the streams turn
        // back; or the hands run back, the ticks with them. Rings close in from the rim meanwhile,
        // and the cross and the volleys go on.
        private static void Backwards(Entity host, S s, int dt)
        {
            void Fire(int index, double a, int count = 1, double inc = 0) => Strike.FireFrom(host, host.X, host.Y, index, a, count, inc);
            if (!s.Hands)
            {
                s.Flower -= s.Dir * FlowerTurn * dt / 1000;
                if ((s.LoopCool -= dt) <= 0)
                {
                    s.LoopCool += LoopMs;
                    Fire(LoopBack, s.Flower, 4, Math.PI / 2);
                }
            }
            else
            {
                s.MinuteA -= s.Dir * MinuteTurn * dt / 1000;
                s.HourA -= s.Dir * HourTurn * dt / 1000;
                if ((s.MinuteCool -= dt) <= 0)
                {
                    s.MinuteCool += MinuteMs;
                    Fire(Minute, s.MinuteA, 2, Math.PI);
                }
                if ((s.HourHandCool -= dt) <= 0)
                {
                    s.HourHandCool += HourHandMs;
                    Fire(HourHand, s.HourA);
                }
                if ((s.TickCool -= dt) <= 0)
                {
                    s.TickCool += TickMs;
                    s.TickA -= s.Dir * Math.PI / 24;
                    Fire(Ticking, s.TickA, 12, Math.PI / 6);
                }
            }
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool += RingMs;
                Closes(host, s);
            }
            Through(host, s, dt, Fire);
        }

        // a ring closing in on it from the arena's rim, turned half a step from the last
        private static void Closes(Entity host, S s)
        {
            s.RingA += Math.PI / RingShots;
            var reach = P(host).R - 1.5f;
            for (var k = 0; k < RingShots; k++)
            {
                var a = s.RingA + k * Math.PI * 2 / RingShots;
                Strike.FireFrom(host, host.X + (float)Math.Cos(a) * reach, host.Y + (float)Math.Sin(a) * reach, Closing, a + Math.PI);
            }
        }

        // the way to the players (their middle), or `was` with none on the platform
        private static double Towards(Entity host, double was)
        {
            var players = On(host);
            if (players.Count == 0)
                return was;
            return Angle(host.X, host.Y, players.Average(p => p.X), players.Average(p => p.Y));
        }

        // an hour forwards, its kind's patterns; through both the cross and a volley at someone
        // now and then (and in the first hours the pendulum)
        private static void Forwards(Entity host, S s, int dt)
        {
            void Fire(int index, double a, int count = 1, double inc = 0) => Strike.FireFrom(host, host.X, host.Y, index, a, count, inc);
            if (!s.Hands)
            {
                s.Flower += s.Dir * FlowerTurn * dt / 1000;
                if ((s.LoopCool -= dt) <= 0)
                {
                    s.LoopCool += LoopMs;
                    Fire(Loop, s.Flower, 4, Math.PI / 2);
                }
            }
            else
            {
                s.MinuteA += s.Dir * MinuteTurn * dt / 1000;
                s.HourA += s.Dir * HourTurn * dt / 1000;
                if ((s.MinuteCool -= dt) <= 0)
                {
                    s.MinuteCool += MinuteMs;
                    Fire(Minute, s.MinuteA, 2, Math.PI);
                }
                if ((s.HourHandCool -= dt) <= 0)
                {
                    s.HourHandCool += HourHandMs;
                    Fire(HourHand, s.HourA);
                }
                if ((s.TickCool -= dt) <= 0)
                {
                    s.TickCool += TickMs;
                    s.TickA += s.Dir * Math.PI / 24;
                    Fire(Ticking, s.TickA, 12, Math.PI / 6);
                }
            }
            if (s.Hours < PendulumHours)
            {
                s.SwingT += dt;
                if (s.SwingT >= SwingMs)
                {
                    s.SwingT -= SwingMs;
                    s.Axis = Towards(host, s.Axis);
                }
                if ((s.PendulumCool -= dt) <= 0)
                {
                    s.PendulumCool += PendulumMs;
                    Fire(Pendulum, s.Axis + Swing * Math.Sin(2 * Math.PI * s.SwingT / SwingMs), 3, 0.16);
                }
            }
            Through(host, s, dt, Fire);
        }

        // through every hour: the cross of arms turning, and now and then a volley at someone
        private static void Through(Entity host, S s, int dt, Action<int, double, int, double> fire)
        {
            s.Cross += s.Dir * ArmTurn * dt / 1000;
            if ((s.ArmCool -= dt) <= 0)
            {
                s.ArmCool += ArmMs;
                fire(Arm, s.Cross, 4, Math.PI / 2);
            }
            if ((s.AimCool -= dt) <= 0)
            {
                s.AimCool = AimMs;
                var players = On(host);
                if (players.Count > 0)
                {
                    var t = players[Random.Next(players.Count)];
                    fire(Aimed, Angle(host.X, host.Y, t.X, t.Y), 3, 0.22);
                }
            }
        }

        // its last hour: the flower and the minute hand at once, the minute hand slower and its
        // needles further apart, rings closing in from the rim, volleys at someone, and the floor
        // warning in more places (Spots)
        private static void Last(Entity host, S s, int dt)
        {
            void Fire(int index, double a, int count = 1, double inc = 0) => Strike.FireFrom(host, host.X, host.Y, index, a, count, inc);
            s.Flower += s.Dir * FlowerTurn * dt / 1000;
            s.MinuteA += s.Dir * MinuteTurn * 0.75 * dt / 1000;
            if ((s.LoopCool -= dt) <= 0)
            {
                s.LoopCool += LoopMs;
                Fire(Loop, s.Flower, 4, Math.PI / 2);
            }
            if ((s.MinuteCool -= dt) <= 0)
            {
                s.MinuteCool += LastMinuteMs;
                Fire(Minute, s.MinuteA, 2, Math.PI);
            }
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool += LastRingMs;
                Closes(host, s);
            }
            if ((s.AimCool -= dt) <= 0)
            {
                s.AimCool = AimMs;
                var players = On(host);
                if (players.Count > 0)
                {
                    var t = players[Random.Next(players.Count)];
                    Fire(Aimed, Angle(host.X, host.Y, t.X, t.Y), 3, 0.22);
                }
            }
        }

        // the floor's warnings: new spots now and then, each going orange, red and orange in
        // turn, black (paralysing whoever is on it), and back as it was
        private static void Spots(Entity host, S s, int dt)
        {
            var changed = false;
            if ((s.SpotCool -= dt) <= 0)
            {
                s.SpotCool = s.Last ? LastSpotsMs : SpotsMs;
                var p = P(host);
                var map = host.World.Map;
                for (var i = 0; i < (s.Last ? LastSpotCount : SpotCount); i++)
                {
                    // anywhere on the platform but right by the keeper and on its rim
                    var a = Random.NextDouble() * Math.PI * 2;
                    var d = 3 + Random.NextDouble() * (p.R - 5.5);
                    var (cx, cy) = ((int)Math.Floor(p.X + Math.Cos(a) * d), (int)Math.Floor(p.Y + Math.Sin(a) * d));
                    var spot = new Spot();
                    foreach (var (dx, dy) in Cross)
                    {
                        var (x, y) = (cx + dx, cy + dy);
                        if (!map.Contains(x, y) || s.Taken.Contains((x, y)) || map[x, y].TileId == 0xFF)
                            continue;
                        spot.Squares.Add((x, y, map[x, y].TileId));
                        s.Taken.Add((x, y));
                    }
                    if (spot.Squares.Count > 0)
                        s.Spots.Add(spot);
                }
            }
            foreach (var spot in s.Spots)
            {
                spot.Ms += dt;
                var shown = spot.Ms >= ClearAt ? 4 : spot.Ms >= BlackAt ? 3 : spot.Ms < RedAt ? 0 : (spot.Ms - RedAt) / FlashMs % 2 == 0 ? 1 : 2;
                if (shown == spot.Shown)
                    continue;
                spot.Shown = shown;
                changed = true;
                var ground = shown switch { 1 => Ground(host, RedTile), 3 => Ground(host, BlackTile), _ => Ground(host, WarnTile) };
                foreach (var (x, y, was) in spot.Squares)
                    Paint(host, x, y, shown == 4 ? was : ground);
                if (shown != 3)
                    continue;
                // black: whoever stands on it can't move for a second
                foreach (var pl in On(host))
                {
                    var (px, py) = ((int)Math.Floor(pl.X), (int)Math.Floor(pl.Y));
                    if (!pl.HasConditionEffect(ConditionEffectIndex.Stasis) && spot.Squares.Any(q => q.X == px && q.Y == py))
                        pl.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Paralyzed, ParalyzeMs));
                }
            }
            foreach (var spot in s.Spots.Where(sp => sp.Shown == 4).ToList())
            {
                foreach (var (x, y, _) in spot.Squares)
                    s.Taken.Remove((x, y));
                s.Spots.Remove(spot);
            }
            if (changed)
                Floor.Refresh(host);
        }
    }

    // The Mirror of the Ka (the Nebula Shoals): every body has its ka, its double. A glowing line
    // splits the platform through the Mirror; all the players fight from one side of it (the side
    // most of them stand on when it begins: anyone on the other is set across, and no one crosses
    // back), and across it each player's reflection moves as they do, mirrored (they go left, it
    // goes right), wearing their look. A reflection and its player share one health: whatever of
    // the Mirror's lands on the reflection, a shot or a strike, hurts its player, the hit shown
    // on both (the server follows the Mirror's shots to see what they hit, as a client tells it
    // only of its own player's hits). The trial: break the Mirror before the clock runs out,
    // minding both sides at once. Three patterns in turn, nine seconds each:
    // - the Kaleidoscope: two spirals of shards and their mirror images, a butterfly opening
    //   over both sides; mirrored as it is, whoever dodges their own shard has their reflection
    //   dodge its twin;
    // - the Shatter: rings of shards with a gap, and rings of glass that fly out and come back;
    // - the Ka Alone: it can't be hurt, and nothing comes at the players' side; all of it goes
    //   at the reflections' side, more than ever (two sprays sweeping across each other, fans
    //   with a gap, quicker volleys, glass raining there only): dodge with your ka alone;
    // through all, volleys at the reflections (move to move them out of the way); and as it
    // breaks, more: from two thirds of its health, glass raining anywhere on the platform, both
    // sides at once (not mirrored: a spot clear for you may not be for your reflection); from a
    // third, faster, and strikes falling on someone and, apart, on someone's reflection.
    internal class MirrorTrial : KeeperTrial
    {
        private const string ReflectionId = "Reflection of the Ka";
        // its shots: 0 a ring's shards, 1 a volley's, 2 the kaleidoscope's, 3 the glass that comes
        // back (Boomerang)
        private const int RingShot = 0, Volley = 1, Kaleido = 2, Glass = 3;
        private const int PatternMs = 9000;
        // the Ka Alone: its sprays sweep this far either side of straight across the reflections'
        // side, over SweepMs; its fans this wide, with a gap of FanGap shots
        private const double SweepHalf = 68 * Math.PI / 180, FanHalf = 75 * Math.PI / 180;
        private const int SweepMs = 2600, SprayMs = 110, FanMs = 1100, FanShots = 15, FanGap = 3;
        // how near a shot must pass a reflection to hit it
        private const float HitR = 0.6f;
        // the line runs north to south through the middle; the two sides are west and east
        private const double Line = Math.PI / 2;
        // how long someone it has just set back on their side is left to arrive
        private const int MovedMs = 800;

        private class Shot { public float X, Y, Speed; public double A; public int Born, Life, Damage; public bool Back; }

        private class S
        {
            // the players' side: 1 east, -1 west (0 until someone is there)
            public int Side;
            public readonly Dictionary<int, DuatReflection> Reflections = new();
            public readonly Dictionary<int, (float X, float Y)> Safe = new();
            public readonly Dictionary<int, int> Moved = new();
            public readonly List<Shot> Flying = new();
            public int Ms, Stage, MarkMs, RingCool = 1500, GlassCool = 900, KaleidoCool, VolleyCool = 1200, RainCool = 1500, StrikeCool = 2500;
            public double RingA, Spin;
            // the Ka Alone: how far into it, when its next spray and fan come, and how often it's begun
            public int KaMs = -1, SprayCool, FanCool, KaTimes;
        }

        // (x, y) mirrored across the line through the platform's middle
        private static (float X, float Y) Mirror((string Name, float X, float Y, float R, int Floor) p, float x, float y)
        {
            var (ux, uy) = ((float)Math.Cos(Line), (float)Math.Sin(Line));
            var (dx, dy) = (x - p.X, y - p.Y);
            var along = dx * ux + dy * uy;
            return (p.X + 2 * along * ux - dx, p.Y + 2 * along * uy - dy);
        }

        // how far (x, y) is from the line, signed by its side (east positive)
        private static float Across((string Name, float X, float Y, float R, int Floor) p, float x, float y) =>
            -((x - p.X) * -(float)Math.Sin(Line) + (y - p.Y) * (float)Math.Cos(Line));

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
            DuatUtil.Say(host.World, host, "The Mirror of the Ka", "Every body has its ka. Here is yours. What strikes it, strikes you. Break me, if you can bear it.");
        }

        // which third of its health it's in: 0 the first
        private static int StageOf(Entity host) =>
            host is Enemy e && e.MaxHealth > 0 ? Math.Clamp(2 - (int)(3.0 * e.Health / e.MaxHealth), 0, 2) : 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var world = host.World;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            var players = On(host, 0.5f);

            var stage = StageOf(host);
            if (stage > s.Stage)
            {
                s.Stage = stage;
                DuatUtil.Say(world, host, "The Mirror of the Ka", stage == 1 ? "Mind the glass. It falls on both sides of me." : "Strike one of you, and I strike you both.");
            }

            Sides(host, s, time, p, players);

            // each player's reflection, where it belongs
            foreach (var pl in players)
            {
                var (mx, my) = Mirror(p, pl.X, pl.Y);
                if (!s.Reflections.TryGetValue(pl.Id, out var r) || r.World != world)
                {
                    if (!host.GameServer.Resources.GameData.IdToObjectType.TryGetValue(ReflectionId, out var type))
                        continue;
                    r = new DuatReflection(pl, type);
                    r.Move(mx, my);
                    r.Z = pl.Z;
                    world.EnterWorld(r);
                    KeeperArena.Of(host).Things.Add(r);
                    s.Reflections[pl.Id] = r;
                }
                r.Move(mx, my);
                r.Z = pl.Z;
            }
            foreach (var id in s.Reflections.Keys.ToList())
                if (players.All(pl => pl.Id != id))
                {
                    Remove(s.Reflections[id]);
                    s.Reflections.Remove(id);
                }

            HitReflections(host, s, dt);

            if ((s.MarkMs -= dt) <= 0)
            {
                s.MarkMs = 500;
                var (ux, uy) = ((float)Math.Cos(Line), (float)Math.Sin(Line));
                for (var t = -p.R + 0.8f; t <= p.R - 0.8f; t += 1.6f)
                    Mark(host, p.X + ux * t, p.Y + uy * t, 0.3, 550, Silver, Tint);
            }

            var fast = s.Stage == 2;
            var pattern = s.Ms / PatternMs % 3;
            var alone = pattern == 2 && s.Side != 0;
            if (!alone)
                s.KaMs = -1;
            if (alone)
                KaAlone(host, s, dt);
            else if (pattern == 0)
            {
                // the Kaleidoscope: a spiral both ways round, and its mirror image across the line
                if ((s.KaleidoCool -= dt) <= 0)
                {
                    s.KaleidoCool = fast ? 130 : 170;
                    s.Spin += 0.19;
                    foreach (var a in new[] { s.Spin, s.Spin + Math.PI })
                    {
                        Shoot(host, s, host.X, host.Y, Kaleido, a);
                        Shoot(host, s, host.X, host.Y, Kaleido, Math.PI - a);
                    }
                }
            }
            else
            {
                // the Shatter: rings of shards turning, with a gap (two when it's nearly broken)...
                if ((s.RingCool -= dt) <= 0)
                {
                    s.RingCool = fast ? 1500 : 1900;
                    s.RingA += 0.37;
                    var gaps = fast ? 2 : 1;
                    for (var k = 0; k < 18; k++)
                    {
                        var a = s.RingA + k * Math.PI / 9;
                        if (k % (18 / gaps) < 2)
                            continue;
                        Shoot(host, s, host.X, host.Y, RingShot, a);
                    }
                }
                // ...and between them rings of glass that fly out and come back
                if ((s.GlassCool -= dt) <= 0)
                {
                    s.GlassCool = fast ? 1500 : 1900;
                    Shoot(host, s, host.X, host.Y, Glass, s.RingA + Math.PI / 14, 14, Math.PI / 7);
                }
            }
            // a volley at someone's reflection: they have to move it out of the way
            if ((s.VolleyCool -= dt) <= 0 && s.Reflections.Count > 0)
            {
                s.VolleyCool = alone ? 800 : fast ? 1000 : 1400;
                var r = s.Reflections.Values.ElementAt(Random.Next(s.Reflections.Count));
                Shoot(host, s, host.X, host.Y, Volley, Angle(host.X, host.Y, r.X, r.Y), 3, 0.18);
            }
            // glass raining anywhere on the platform, both sides at once (in the Ka Alone, on the
            // reflections' side only, and from the start)
            if ((s.Stage >= 1 || alone) && (s.RainCool -= dt) <= 0)
            {
                s.RainCool = alone ? 650 : s.Stage == 2 ? 600 : 800;
                for (var i = 0; i < 4; i++)
                {
                    var a = Random.NextDouble() * Math.PI * 2;
                    var d = 1.5 + Math.Sqrt(Random.NextDouble()) * (p.R - 2.5);
                    var (x, y) = (p.X + (float)(Math.Cos(a) * d), p.Y + (float)(Math.Sin(a) * d));
                    if (alone && Across(p, x, y) * s.Side > -0.8f)
                        (x, y) = Mirror(p, x, y);
                    if (alone && Across(p, x, y) * s.Side > -0.8f)
                        continue;
                    Telegraph(host, new Position(x, y), 1.5, 1200, 165, Silver, also: hit => StrikeReflections(host, s, hit, 1.5, 165));
                }
            }
            // strikes near someone, and near someone's reflection, each on its own
            if (s.Stage == 2 && !alone && (s.StrikeCool -= dt) <= 0 && players.Count > 0)
            {
                s.StrikeCool = 1500;
                var target = players[Random.Next(players.Count)];
                var spots = new List<Position> { Near(target.X, target.Y) };
                if (s.Reflections.Count > 0)
                {
                    var r = s.Reflections.Values.ElementAt(Random.Next(s.Reflections.Count));
                    spots.Add(Near(r.X, r.Y));
                }
                foreach (var at in spots)
                    Telegraph(host, at, 1.6, 1300, 173, Silver, also: hit => StrikeReflections(host, s, hit, 1.6, 173));
            }
        }

        // The Ka Alone: out of reach, and firing only across the line at the reflections: two sprays
        // sweeping across each other over their side, and fans with a gap. Nothing it fires here
        // turns back towards the players' side (all of it flies away from the line).
        private static void KaAlone(Entity host, S s, int dt)
        {
            var world = host.World;
            host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 400));
            // straight across the line, away from the players: west when they're east
            var away = s.Side > 0 ? Math.PI : 0;
            if (s.KaMs < 0)
            {
                s.KaMs = 0;
                s.SprayCool = 600;
                s.FanCool = 900;
                DuatUtil.Flash(host, Silver);
                DuatUtil.Blast(world, host, 3, Silver);
                DuatUtil.Say(world, host, "The Mirror of the Ka", s.KaTimes++ == 0
                    ? "You cannot touch me now. Only your ka stands before me: keep it whole."
                    : "Your ka, alone, again.");
                foreach (var pl in On(host, 0.5f))
                    pl.SendInfo("The Mirror can't be hurt: nothing comes at you, everything at your reflection. Move to keep your ka out of the way.");
            }
            s.KaMs += dt;
            // two sprays, one sweeping each way, crossing over the middle of their side
            if ((s.SprayCool -= dt) <= 0)
            {
                s.SprayCool += SprayMs;
                var sweep = SweepHalf * Math.Sin(2 * Math.PI * s.KaMs / SweepMs);
                Shoot(host, s, host.X, host.Y, Kaleido, away + sweep);
                Shoot(host, s, host.X, host.Y, Kaleido, away - sweep);
            }
            // fans across their whole side, a gap somewhere in each
            if ((s.FanCool -= dt) <= 0)
            {
                s.FanCool += FanMs;
                var gap = Random.Next(1, FanShots - FanGap);
                var inc = FanHalf * 2 / (FanShots - 1);
                for (var k = 0; k < FanShots; k++)
                    if (k < gap || k >= gap + FanGap)
                        Shoot(host, s, host.X, host.Y, RingShot, away - FanHalf + k * inc);
            }
        }

        // somewhere within two and a half tiles of (x, y)
        private static Position Near(float x, float y)
        {
            var a = Random.NextDouble() * Math.PI * 2;
            var d = Math.Sqrt(Random.NextDouble()) * 2.5;
            return new Position(x + (float)(Math.Cos(a) * d), y + (float)(Math.Sin(a) * d));
        }

        // Everyone fights from one side: the side most of them stand on when it begins. Someone on
        // the other side goes back to where they last stood on theirs, or, just come, across to
        // where their reflection would be (and it to where they were).
        private static void Sides(Entity host, S s, TickTime time, (string Name, float X, float Y, float R, int Floor) p, List<Player> players)
        {
            if (s.Side == 0 && players.Count > 0)
                s.Side = players.Count(pl => Across(p, pl.X, pl.Y) >= 0) * 2 >= players.Count ? 1 : -1;
            foreach (var id in s.Moved.Keys.ToList())
                if ((s.Moved[id] -= time.ElapsedMsDelta) <= 0)
                    s.Moved.Remove(id);
            foreach (var pl in players)
            {
                if (s.Moved.ContainsKey(pl.Id))
                    continue;
                var across = Across(p, pl.X, pl.Y) * s.Side;
                if (across > 0.35f)
                    s.Safe[pl.Id] = (pl.X, pl.Y);
                if (across >= -0.35f)
                    continue;
                var had = s.Safe.TryGetValue(pl.Id, out var back);
                var (x, y) = had ? back : Mirror(p, pl.X, pl.Y);
                pl.TeleportPosition(time, x, y, true, pl.Z);
                pl.SendInfo(had ? "The mirror's line holds you on your side." : "The Mirror sets you on its near side. Your ka stands on the far one.");
                s.Safe[pl.Id] = (x, y);
                s.Moved[pl.Id] = MovedMs;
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
                    Damage = (int)(Random.Next(d.MinDamage, d.MaxDamage + 1) * scale), Back = d.Boomerang,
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
                var (d0, d1) = (Out(f, t0), Out(f, t1));
                var (x0, y0, x1, y1) = (f.X + cx * d0, f.Y + cy * d0, f.X + cx * d1, f.Y + cy * d1);
                foreach (var r in s.Reflections.Values)
                {
                    if (r.World != host.World || r.Owner.World != host.World)
                        continue;
                    if (SegmentDistance(r.X, r.Y, x0, y0, x1, y1) > HitR)
                        continue;
                    Wound(host, r, f.Damage);
                    s.Flying.Remove(f);
                    break;
                }
            }
        }

        // What lands on a reflection lands on its player (unless nothing can hurt them: god mode,
        // stasis): the reflection flashes, and the hit shows over it for everyone, and over its
        // player for them too (Player.Damage tells only the others: a client shows its own hits as
        // its shots strike, and of the server's hits on it sees only its health go down).
        private static void Wound(Entity host, DuatReflection r, int damage)
        {
            var owner = r.Owner;
            var shown = damage;
            if (Hurtable(owner))
            {
                var before = owner.Health;
                owner.Damage(damage, host);
                shown = Math.Max(0, before - owner.Health);
                owner.Client?.SendPacket(new DamageMessage { TargetId = owner.Id, DamageAmount = shown, Kill = owner.Health <= 0, ObjectId = host.Id });
            }
            DuatUtil.Flash(r, 0xFFFF5060);
            host.World.BroadcastIfVisible(new DamageMessage { TargetId = r.Id, DamageAmount = shown, ObjectId = host.Id }, r);
        }

        // how far out a shot is `t` ms after it was fired: glass that comes back turns at halfway
        // (as the client's Boomerang does)
        private static float Out(Shot f, int t)
        {
            var d = f.Speed * t;
            var half = f.Speed * f.Life / 2;
            return f.Back && d > half ? 2 * half - d : d;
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
                if (r.World != host.World || r.Owner.World != host.World)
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

    // The Warden of the Seal (the Broken Wall): Oryx's jailer, four of his wardstones circling it.
    // It can't be hurt. It fights as a boss does, two patterns in turn, ten seconds each, its
    // hands sweeping through both: two beams of Oryx's gold, opposite, and two of his turquoise,
    // turning towards each other until there's only a narrow wedge between a gold and a turquoise
    // beam, then pausing and turning back, so the wedges they leave open and close by turns:
    // - the Walls: rings of light all round it but for a gap to slip through;
    // - the Chains: six chains of light (shots swaying side to side) turning slowly round it;
    // harder with every slam that strikes (volleys at everyone, then strikes from above, then
    // each wall doubled and the chains faster). The trial is its slam: every few seconds it
    // gathers itself (a warning; its stones stop) and chooses one player (someone else each time,
    // where there's more than one), who flashes its gold as it does, and is told: get behind a
    // stone. Then it marks a line on the floor out from itself through them; three seconds later
    // its staff comes down (the ground shakes) and a great wave of the seal's light runs down the
    // line. A line whose wave touches a wardstone anywhere across its width stops there and
    // breaks it (shown as it is marked: the line ends at the stone): a strike. One that meets none
    // runs to the edge: a miss. Whoever the wave runs through is struck, so stand behind a stone,
    // not in front of it; and the stones move on between slams, faster each time, turning back
    // the other way after each, so stay with one. All four stones broken and the seal is broken;
    // a third miss and the trial is lost.
    internal class WardenTrial : KeeperTrial
    {
        // a stone's width, and how near the middle of a slam's line it may be and still be touched
        // by its wave (the wave's three shots 0.55 either side, each striking half a tile round)
        private const float AnchorR = 8f, StoneR = 0.85f, WaveReach = StoneR + 0.55f + 0.5f;
        private const int Need = 4, Misses = 3, FirstSlam = 6000, SlamEvery = 7000, GatherMs = 2600, LineMs = 3000, PatternMs = 10000;
        // how often the one it has chosen flashes its gold while it gathers
        private const int ChosenFlashMs = 600;
        // its shots: 0 and 1 its hands; 2 a wall's light; 3 a volley's; 4 a chain's link; 5 the
        // slam's wave, as far as a wardstone; 6 the slam's wave, to the edge
        private const int WallShot = 2, VolleyShot = 3, ChainShot = 4, SlamShort = 5, SlamLong = 6;
        // the slam's wave: three of its shots side by side, so it strikes as wide as it looks
        private static readonly float[] WaveSide = { -0.55f, 0, 0.55f };
        // its hands: each colour's pair turning this fast (gold clockwise, turquoise the other way
        // at first), until a gold and a turquoise beam are only HandGap apart; then they wait
        // HandPauseMs and turn back
        private const double HandTurn = 20 * Math.PI / 180, HandGap = 24 * Math.PI / 180;
        private const int HandPauseMs = 400;
        // how fast its stones circle, radians a second, and how much faster each strike
        private const double OrbitTurn = 14 * Math.PI / 180, OrbitMore = 4 * Math.PI / 180;

        private class Anchor { public Entity E; public float X, Y; public double A; }

        private class Slam { public double A; public float Len; public Anchor Stone; }

        private enum Step { Fighting, Gathering, Marked }

        private class S
        {
            public readonly List<Anchor> Anchors = new();
            public int Hits, Missed;
            public Step Step;
            public int SlamCool = FirstSlam, StepMs, WallCool = 2000, ChainCool, BeamCool, VolleyCool = 1600, FallCool = 2000, Ms;
            public double Gold, Turq, Chains;
            public int Orbit = 1, Hands = 1, HandPause;
            public readonly List<Slam> Slams = new();
            public bool Done;
            // the one its next slam is for, and the one its last was
            public Player Chosen, Last;
            public int ChosenFlash;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S { Gold = Random.NextDouble() * Math.PI * 2 };
            s.Turq = s.Gold + Math.PI / 2;
            for (var k = 0; k < 4; k++)
            {
                var a = Math.PI / 4 + k * Math.PI / 2;
                var (x, y) = (host.X + (float)Math.Cos(a) * AnchorR, host.Y + (float)Math.Sin(a) * AnchorR);
                var e = Make(host, "Oryx's Wardstone", x, y);
                if (e != null)
                    s.Anchors.Add(new Anchor { E = e, X = x, Y = y, A = a });
            }
            state = s;
            DuatUtil.Say(host.World, host, "The Warden of the Seal", "BOUND. AS HE BOUND HIM. MY SLAM WILL FIND YOU WHEREVER YOU STAND.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || s.Done)
                return;
            var dt = time.ElapsedMsDelta;
            var players = On(host);

            Slams(host, s, dt, players);
            if (s.Done)
                return;

            // the stones circle it while it fights, and stand still while it slams
            if (s.Step == Step.Fighting)
            {
                var turn = s.Orbit * (OrbitTurn + OrbitMore * s.Hits) * dt / 1000;
                foreach (var a in s.Anchors)
                {
                    a.A += turn;
                    (a.X, a.Y) = (host.X + (float)Math.Cos(a.A) * AnchorR, host.Y + (float)Math.Sin(a.A) * AnchorR);
                    a.E.Move(a.X, a.Y);
                }
            }
            // lit while someone stands behind one, out from it
            foreach (var a in s.Anchors)
                a.E.AltTextureIndex = players.Any(pl => Behind(host, pl, a)) ? 1 : 0;

            s.Ms += dt;
            var chains = s.Ms / PatternMs % 2 == 1;
            if (!chains)
            {
                // the Walls: all round it but for a gap to slip through (narrower, and sooner, as
                // it's struck; after three strikes a second wall follows each)
                if ((s.WallCool -= dt) <= 0)
                {
                    s.WallCool = 2600 - 250 * s.Hits;
                    Wall(host, s.Hits);
                    if (s.Hits >= 3)
                        host.World.StartNewTimer(450, (w, t) =>
                        {
                            if (host.World == w && !s.Done)
                                Wall(host, s.Hits);
                        });
                }
            }
            else
            {
                // the Chains: six of them, swaying, turning slowly round it (faster after three
                // strikes)
                s.Chains += (s.Hits >= 3 ? 26 : 16) * Math.PI / 180 * dt / 1000;
                if ((s.ChainCool -= dt) <= 0)
                {
                    s.ChainCool = 190;
                    Strike.FireFrom(host, host.X, host.Y, ChainShot, s.Chains, 6, Math.PI / 3);
                }
            }
            // its hands, sweeping towards each other and back (still while a slam is marked, so
            // the lines show)
            Hands(s, dt);
            if (s.Step != Step.Marked && (s.BeamCool -= dt) <= 0)
            {
                // 70 ms apart at ten tiles a second: close enough to read as one beam
                s.BeamCool = 70;
                Strike.FireFrom(host, host.X, host.Y, 0, s.Gold, 2, Math.PI);
                Strike.FireFrom(host, host.X, host.Y, 1, s.Turq, 2, Math.PI);
            }
            // one strike: volleys at everyone
            if (s.Hits >= 1 && (s.VolleyCool -= dt) <= 0)
            {
                s.VolleyCool = 1600;
                foreach (var pl in players)
                    Strike.FireFrom(host, host.X, host.Y, VolleyShot, Angle(host.X, host.Y, pl.X, pl.Y), 3, 0.2);
            }
            // two: Oryx's strikes from above, on someone
            if (s.Hits >= 2 && (s.FallCool -= dt) <= 0 && players.Count > 0)
            {
                s.FallCool = 1700;
                var t = players[Random.Next(players.Count)];
                Telegraph(host, new Position(t.X, t.Y), 1.6, 1200, 220, DuatUtil.Gold, also: at => Strike.Bolt(host, at, DuatUtil.Gold));
            }
        }

        // The hands: gold one way, turquoise the other, until one of the wedges between them is
        // down to HandGap; then a pause, and back the other way until the other wedge is.
        private static void Hands(S s, int dt)
        {
            if (s.HandPause > 0)
            {
                s.HandPause -= dt;
                return;
            }
            var turn = s.Hands * HandTurn * dt / 1000;
            s.Gold += turn;
            s.Turq -= turn;
            // the wedge from a gold beam round to the next turquoise one (the other is pi less it)
            var wedge = ((s.Turq - s.Gold) % Math.PI + Math.PI) % Math.PI;
            if (s.Hands > 0 && wedge <= HandGap || s.Hands < 0 && wedge >= Math.PI - HandGap)
            {
                s.Hands = -s.Hands;
                s.HandPause = HandPauseMs;
            }
        }

        // the ground shakes for everyone who can see it
        private static void Quake(Entity host) =>
            host.World.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);

        // a wall of shots all round it but for a gap
        private static void Wall(Entity host, int hits)
        {
            var gap = Random.NextDouble() * Math.PI * 2;
            var half = 0.42 - 0.04 * hits;
            for (var k = 0; k < 36; k++)
            {
                var a = k * Math.PI / 18;
                if (Math.Abs(Math.IEEERemainder(a - gap, Math.PI * 2)) < half)
                    continue;
                Strike.FireFrom(host, host.X, host.Y, WallShot, a);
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
                    // the one it slams at: someone else than last time, where it can
                    var others = players.Where(pl => pl != s.Last).ToList();
                    s.Chosen = (others.Count > 0 ? others : players)[Random.Next(others.Count > 0 ? others.Count : players.Count)];
                    s.ChosenFlash = 0;
                    DuatUtil.Say(world, host, "The Warden of the Seal", s.Hits + s.Missed == 0
                        ? $"THE SEAL GATHERS FOR YOU, {s.Chosen.Name.ToUpperInvariant()}. HIDE BEHIND HIS STONES, IF YOU DARE."
                        : $"THE SEAL GATHERS. {s.Chosen.Name.ToUpperInvariant()}.");
                    s.Chosen.SendInfo("The Warden's slam is for you: get behind a wardstone, out from it, before it marks its line.");
                    DuatUtil.Flash(host, DuatUtil.Gold);
                    Strike.Arrival(host, new Position(host.X, host.Y), GatherMs, DuatUtil.Gold, 2.2);
                    return;

                case Step.Gathering:
                    // the one it has chosen flashes its gold, as it does, with a word over them
                    if (s.Chosen != null && (s.ChosenFlash -= dt) <= 0)
                    {
                        s.ChosenFlash = ChosenFlashMs;
                        DuatUtil.Flash(s.Chosen, DuatUtil.Gold);
                        if (s.StepMs == 0)
                            world.BroadcastIfVisible(new Notification { ObjectId = s.Chosen.Id, Message = "Behind a stone!", Color = new ARGB(DuatUtil.Gold) }, s.Chosen);
                    }
                    if ((s.StepMs += dt) < GatherMs || players.Count == 0)
                        return;
                    // its line: through the one it chose (or, if they've gone, whoever is nearest)
                    var target = s.Chosen != null && players.Contains(s.Chosen) ? s.Chosen : players.OrderBy(pl => pl.DistTo(host)).First();
                    s.Last = target;
                    s.Chosen = null;
                    s.Slams.Clear();
                    foreach (var t in new[] { target })
                    {
                        var a = Angle(host.X, host.Y, t.X, t.Y);
                        var slam = new Slam { A = a, Len = p.R - 0.5f };
                        // the first wardstone its wave touches
                        foreach (var st in s.Anchors)
                        {
                            var (sx, sy) = (st.X - host.X, st.Y - host.Y);
                            var along = sx * (float)Math.Cos(a) + sy * (float)Math.Sin(a);
                            var off = MathF.Abs(-sx * (float)Math.Sin(a) + sy * (float)Math.Cos(a));
                            if (along > 0 && off <= WaveReach && along < slam.Len)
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
                    // its staff comes down: the ground shakes, and the wave runs down the line,
                    // to the stone it meets (which breaks) or to the edge (its shots, which
                    // strike whoever they run through): a strike or a miss
                    Quake(host);
                    DuatUtil.Blast(world, host, 4, DuatUtil.Gold);
                    var broken = new List<Anchor>();
                    var missed = 0;
                    foreach (var slam in s.Slams)
                    {
                        var (c, sn) = ((float)Math.Cos(slam.A), (float)Math.Sin(slam.A));
                        foreach (var side in WaveSide)
                            Strike.FireFrom(host, host.X - sn * side, host.Y + c * side, slam.Stone != null ? SlamShort : SlamLong, slam.A);
                        if (slam.Stone == null)
                            missed++;
                        else if (!broken.Contains(slam.Stone))
                            broken.Add(slam.Stone);
                    }
                    foreach (var st in broken)
                    {
                        // it breaks as the wave reaches it
                        s.Anchors.Remove(st);
                        var stone = st.E;
                        world.StartNewTimer(450, (w, t) =>
                        {
                            if (stone.World != w)
                                return;
                            DuatUtil.Blast(w, stone, 2.5f, DuatUtil.Gold);
                            Remove(stone);
                        });
                    }
                    var struck = broken.Count > 0;
                    s.Hits += broken.Count;
                    s.Missed += missed;
                    s.Step = Step.Fighting;
                    s.SlamCool = SlamEvery;
                    s.Orbit = -s.Orbit;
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
                    var what = struck ? "A stone breaks." : "The slam misses.";
                    foreach (var pl in players)
                        pl.SendInfo($"{what} Struck: {s.Hits} of {Need}. Misses: {s.Missed} of {Misses}.");
                    if (struck)
                        DuatUtil.Say(world, host, "The Warden of the Seal", s.Hits == Need - 1 ? "ONE STONE LEFT. ONE." : "THE SEAL CRACKS. AND I GROW ANGRY.");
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
            var arena = KeeperArena.Of(host);
            if (arena.Alone)
                arena.Clear(host.World);
            host.World.LeaveWorld(host);
        }
    }
}
