using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Stormspire, the Crucible's sixth floor (BehaviorDb.CrucibleUpper.cs): Tavrex's lightning is
    // aimed at the climbers, and it is theirs to aim. Each bolt follows a climber, then holds still and
    // strikes (BaitedBolts); one that strikes beside a storm rod charges it, and once three of the four
    // are charged they discharge into Tavrex: a share of his health, and his guard dropped. In Live
    // Wires the charged rods are joined by current (LiveWires), so the way to hurt him is also what
    // fills the floor; at the last there are no rods, and he is the rod himself.
    internal static class Stormspire
    {
        public const string RodId = "Storm Rod";
        public const uint Violet = 0xFF8A6CFF, Gold = 0xFFFFE45A;

        // drawn by the Rust client (particles/storm.rs), its look in pos2.y and the kind in objectType:
        // a bolt out of the sky, a rod charged, the rods' discharge into the champion (the target),
        // the Conductor planted for `ms` and its burst (Player.CruciblePowers.cs), and lightning from
        // the target to the spot
        public const int Look = 132;
        public const int SkyBolt = 0, Charged = 1, Overload = 2, Planted = 3, Burst = 4, Arc = 5;

        // rods charged before they discharge, how near a bolt must strike one, and what it does
        public const int Needed = 3;
        public const double RodReach = 3.2, Share = 0.03;
        public const int GuardDownMs = 8000;

        public static void Fx(World world, int kind, Position at, float radius, int target, int ms = 0, uint color = Violet) =>
            world?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = target, Pos1 = at, Pos2 = new Position(radius, Look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)kind, SourceId = target,
            }, ref at);

        public static List<Entity> Rods(Entity near) =>
            near.World == null ? new List<Entity>()
                : near.GetNearestEntitiesByName(45, RodId).Where(e => e.World == near.World).OrderBy(e => e.Id).ToList();

        public static bool Lit(Entity rod) => rod.AltTextureIndex == 1;

        public static int LitCount(Entity near) => Rods(near).Count(Lit);

        public static void Light(Entity rod)
        {
            rod.AltTextureIndex = 1;
            Fx(rod.World, Charged, new Position(rod.X, rod.Y), 1.5f, rod.Id, color: Gold);
        }

        // the charged rods let go into the champion; `keep` of them stay charged (Live Wires, where
        // there is always one current running). By `by`, whose bolt charged the last.
        public static void Discharge(Enemy champion, Player by, ref TickTime time, int keep)
        {
            var lit = Rods(champion).Where(Lit).ToList();
            foreach (var rod in lit)
                Link(champion.World, rod, champion);
            foreach (var rod in lit.Skip(keep))
                rod.AltTextureIndex = 0;
            Strike(champion, by, ref time, Share);
            if (champion.World is core.worlds.impl.crucible.CrucibleWorld crucible)
                crucible.Cue(champion, 69);
        }

        // lightning driven into the champion: a share of its health, its armour broken for a while
        public static void Strike(Enemy champion, Player by, ref TickTime time, double share, int guardMs = GuardDownMs)
        {
            if (champion.Dead || champion.World == null)
                return;
            Fx(champion.World, Overload, new Position(champion.X, champion.Y), 4, champion.Id, color: Gold);
            Crucible.ShakeNear(champion.World, new Position(champion.X, champion.Y), 24);
            var player = by?.World == champion.World ? by : null;
            champion.ForceConditionEffect(ConditionEffectIndex.ArmorBroken, guardMs);
            champion.DamageCounter?.DebuffedBy(player, guardMs);
            if (player != null)
                champion.Damage(player, ref time, (int)Math.Round(champion.MaxHealth * share), true);
        }

        // lightning from one to the other
        public static void Link(World world, Entity from, Entity to) =>
            Fx(world, Arc, new Position(to.X, to.Y), 1, from.Id, color: Gold);
    }

    // On the champion: every `everyMs`, `count` bolts, each on a climber of its own while there are
    // enough. A ring follows the climber for FollowMs, holds where it is, and LockMs later the bolt
    // strikes there: `damage` within `radius`, and half of it arcing on to whoever stands within
    // ArcReach of that, so a bolt is carried away from the others. `stray` more land at random spots
    // round the climbers (their marks standing still from the start).
    // One within Stormspire.RodReach of a dark rod charges it (`keep`: Stormspire.Discharge). With `grounded` he
    // is the rod: one that strikes within GroundReach of him goes into him.
    internal class BaitedBolts : Behavior
    {
        public const int FollowMs = 1100, LockMs = 1200;
        private const double Reach = 34, ArcReach = 3.5, GroundReach = 3;
        private const int FollowStyle = -10; // Strike.Mark's style for a mark that follows its target

        private readonly int _count, _everyMs, _damage, _firstMs, _stray, _keep;
        private readonly double _radius;
        private readonly bool _grounded;

        public BaitedBolts(int count, int everyMs, double radius = 2.2, int damage = 330, int firstMs = 1500, int stray = 0,
            int keep = 0, bool grounded = false)
        {
            _count = count;
            _everyMs = everyMs;
            _radius = radius;
            _damage = damage;
            _firstMs = firstMs;
            _stray = stray;
            _keep = keep;
            _grounded = grounded;
        }

        private sealed class Clock
        {
            public int Cool;
            public int Next; // whose turn it is, so the bolts go round the group
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Clock { Cool = _firstMs };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Clock c || host.World == null || host is not Enemy champion)
                return;
            c.Cool -= time.ElapsedMsDelta;
            if (c.Cool > 0)
                return;
            c.Cool = _everyMs;
            var climbers = host.World.Players.Values.Where(p => !p.Dead && p.DistTo(host) <= Reach).OrderBy(p => p.Id).ToList();
            if (climbers.Count == 0)
                return;
            for (var i = 0; i < Math.Min(_count, climbers.Count); i++)
                Follow(champion, climbers[c.Next++ % climbers.Count]);
            // alone, a second bolt (where two would fall) lands beside the first instead
            for (var i = 0; i < _stray + Math.Max(0, _count - climbers.Count); i++)
            {
                var near = climbers[Random.Next(climbers.Count)];
                var a = Random.NextDouble() * 2 * Math.PI;
                var d = 3.5 + Random.NextDouble() * 3.5;
                var at = new Position((float)(near.X + Math.Cos(a) * d), (float)(near.Y + Math.Sin(a) * d));
                if (behaviorsWalkable(host, at))
                    Lock(champion, near, at);
            }

            static bool behaviorsWalkable(Entity host, Position at) => behaviors.Strike.Walkable(host, at.X, at.Y);
        }

        private void Follow(Enemy champion, Player player)
        {
            var world = champion.World;
            var at = new Position(player.X, player.Y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark, TargetObjectId = player.Id, Pos1 = at,
                Pos2 = new Position((float)_radius, FollowStyle), Color = new ARGB(Stormspire.Gold), Duration = FollowMs,
            }, ref at);
            world.StartNewTimer(FollowMs, (w, t) =>
            {
                if (!champion.Dead && champion.World == w && player.World == w && !player.Dead)
                    Lock(champion, player, new Position(player.X, player.Y));
            });
        }

        private void Lock(Enemy champion, Player player, Position at)
        {
            behaviors.Strike.Mark(champion, at, _radius, LockMs, Stormspire.Violet);
            champion.World.StartNewTimer(LockMs, (w, t) => Lands(w, champion, player, at, ref t));
        }

        private void Lands(World world, Enemy champion, Player player, Position at, ref TickTime time)
        {
            if (champion.Dead || champion.World != world)
                return;
            Stormspire.Fx(world, Stormspire.SkyBolt, at, (float)_radius, champion.Id);
            behaviors.Strike.Land(world, champion, at, _radius, _damage, Stormspire.Violet);
            // arcing on to those beside it, from whoever it struck
            var struck = world.Players.Values.Where(p => !p.Dead && p.DistTo(at.X, at.Y) <= _radius).ToList();
            if (struck.Count > 0)
                foreach (var p in world.Players.Values.Where(p => !p.Dead && !struck.Contains(p) && p.DistTo(at.X, at.Y) <= _radius + ArcReach).ToList())
                {
                    Stormspire.Link(world, struck[0], p);
                    p.Damage((int)(_damage * champion.DamageScale / 2), champion);
                }
            if (_grounded)
            {
                if (champion.DistTo(at.X, at.Y) <= GroundReach)
                    Stormspire.Strike(champion, player, ref time, 0.015, 4000);
                return;
            }
            var rod = Stormspire.Rods(champion).Where(r => !Stormspire.Lit(r) && r.DistTo(at.X, at.Y) <= Stormspire.RodReach)
                .OrderBy(r => r.DistTo(at.X, at.Y)).FirstOrDefault();
            if (rod == null)
                return;
            Stormspire.Light(rod);
            // (untouchable, in the Blackout, he waits for the third himself: RodsLitTransition)
            if (Stormspire.LitCount(champion) >= Stormspire.Needed && !champion.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                Stormspire.Discharge(champion, player, ref time, _keep);
        }
    }

    // The champion struck by the rods as he comes out of the Blackout (credited to the nearest climber)
    internal class RodsDischarge : Behavior
    {
        private readonly int _keep;

        public RodsDischarge(int keep = 0) => _keep = keep;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy champion && host.World != null && Stormspire.LitCount(host) >= Stormspire.Needed)
                Stormspire.Discharge(champion, host.World.Players.Values.Where(p => !p.Dead).OrderBy(p => p.DistTo(host)).FirstOrDefault(), ref time, _keep);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Every rod dark again
    internal class RodsDark : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            foreach (var rod in Stormspire.Rods(host))
                rod.AltTextureIndex = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // On the Stormspire Heart: the rods go round the middle at `degPerSec`, and current runs from each
    // charged one to the spire, and between charged neighbours. A wire shows for WarnMs before it's
    // live. The rods keep going where they were when the state ends.
    internal class LiveWires : CrucibleFloor
    {
        private const int WarnMs = 1100;
        private readonly double _degPerSec, _inner, _halfWidth;

        public LiveWires(double degPerSec, double inner, double width = 1.5) : base(100)
        {
            _degPerSec = degPerSec;
            _inner = inner;
            _halfWidth = width / 2;
        }

        private sealed class Wires
        {
            public readonly Dictionary<int, int> LitAt = new(); // rod -> when (into this) it was charged
            public int Last;
        }

        protected internal override void Begin(Entity host, Run r) => r.Data = new Wires();

        protected internal override void Shape(Entity host, Run r)
        {
            var wires = (Wires)r.Data;
            var c = host.SpawnPoint.Value;
            var turn = _degPerSec * (r.Elapsed - wires.Last) / 1000.0 * Math.PI / 180;
            wires.Last = r.Elapsed;
            var rods = Stormspire.Rods(host);
            foreach (var rod in rods)
            {
                var (x, y) = (rod.X - c.X, rod.Y - c.Y);
                rod.Move((float)(c.X + x * Math.Cos(turn) - y * Math.Sin(turn)), (float)(c.Y + x * Math.Sin(turn) + y * Math.Cos(turn)));
                if (!Stormspire.Lit(rod))
                    wires.LitAt.Remove(rod.Id);
                else
                    wires.LitAt.TryAdd(rod.Id, r.Elapsed);
            }
            var (live, warn) = (Tile(host, "Live Wire"), Tile(host, "Crucible Warning"));
            var lit = rods.Where(Stormspire.Lit).Select(e => (E: e, X: e.X - c.X, Y: e.Y - c.Y, A: Math.Atan2(e.Y - c.Y, e.X - c.X), Age: r.Elapsed - wires.LitAt[e.Id])).OrderBy(e => e.A).ToList();
            foreach (var e in lit)
            {
                var d = Math.Sqrt(e.X * e.X + e.Y * e.Y);
                if (d > _inner)
                    Wire(r, e.X / d * _inner, e.Y / d * _inner, e.X, e.Y, e.Age < WarnMs ? warn : live);
            }
            // neighbours: a quarter of the way round from each other
            foreach (var a in lit)
                foreach (var b in lit)
                {
                    var off = (b.A - a.A + 4 * Math.PI) % (2 * Math.PI);
                    if (off > 0.1 && off < Math.PI / 2 + 0.3)
                        Wire(r, a.X, a.Y, b.X, b.Y, Math.Min(a.Age, b.Age) < WarnMs ? warn : live);
                }
        }

        private void Wire(Run r, double x0, double y0, double x1, double y1, ushort tile)
        {
            var (dx, dy) = (x1 - x0, y1 - y0);
            var ll = Math.Max(1e-6, dx * dx + dy * dy);
            for (var y = (int)Math.Floor(Math.Min(y0, y1)) - 1; y <= Math.Ceiling(Math.Max(y0, y1)) + 1; y++)
                for (var x = (int)Math.Floor(Math.Min(x0, x1)) - 1; x <= Math.Ceiling(Math.Max(x0, x1)) + 1; x++)
                {
                    var t = Math.Clamp(((x - x0) * dx + (y - y0) * dy) / ll, 0, 1);
                    var (ox, oy) = (x - x0 - t * dx, y - y0 - t * dy);
                    if (ox * ox + oy * oy <= _halfWidth * _halfWidth)
                        r.Want[(x, y)] = tile;
                }
        }
    }

    // On the Stormspire Heart in the Blackout: lightning lights the floor for ShownMs and shows where
    // the next sweep strikes, the dark takes it back, and DarkMs later it strikes for LiveMs. What was
    // shown is what to remember: bands across the floor, wedges of it, or rings, never the same kind
    // twice running, and always as much floor safe as not.
    internal class FlashSweeps : CrucibleFloor
    {
        public const int ShownMs = 850, DarkMs = 1000, LiveMs = 550, RestMs = 1100;
        public const int CycleMs = ShownMs + DarkMs + LiveMs + RestMs;
        private readonly double _reach;

        public FlashSweeps(double reach) : base(50) => _reach = reach;

        private sealed class Sweep
        {
            public List<(int Dx, int Dy, double R, double A)> Disc;
            public int Cycle = -1, Kind = -1;
            public double Turn, Shift;
        }

        // whether a square is struck: `kind` 0 bands 4.5 deep, 1 eight wedges, 2 rings 4 deep
        public static bool Struck(int kind, double dx, double dy, double turn, double shift)
        {
            double at = kind switch
            {
                0 => (dx * Math.Cos(turn) + dy * Math.Sin(turn)) / 4.5 + shift + 64,
                1 => (Math.Atan2(dy, dx) + turn + 4 * Math.PI) / (Math.PI / 4),
                _ => Math.Sqrt(dx * dx + dy * dy) / 4 + shift,
            };
            return (int)Math.Floor(at) % 2 == 0;
        }

        protected internal override void Begin(Entity host, Run r) => r.Data = new Sweep { Disc = Disc(0, _reach) };

        protected internal override void Shape(Entity host, Run r)
        {
            var s = (Sweep)r.Data;
            var cycle = r.Elapsed / CycleMs;
            if (cycle != s.Cycle)
            {
                s.Cycle = cycle;
                s.Kind = s.Kind < 0 ? 0 : (s.Kind + 1 + r.Rng.Next(2)) % 3;
                s.Turn = r.Rng.NextDouble() * 2 * Math.PI;
                s.Shift = r.Rng.Next(2);
            }
            var t = r.Elapsed % CycleMs;
            var tile = t < ShownMs ? Tile(host, "Storm Omen") : t < ShownMs + DarkMs ? (ushort)0 : t < ShownMs + DarkMs + LiveMs ? Tile(host, "Live Wire") : (ushort)0;
            if (tile == 0)
                return;
            foreach (var (dx, dy, _, _) in s.Disc)
                if (Struck(s.Kind, dx, dy, s.Turn, s.Shift))
                    r.Want[(dx, dy)] = tile;
        }
    }
}

namespace WorldServer.logic.transitions
{
    // once enough storm rods are charged to discharge (behaviors/Stormspire.cs)
    internal class RodsLitTransition : Transition
    {
        public RodsLitTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            behaviors.Stormspire.LitCount(host) >= behaviors.Stormspire.Needed;
    }
}
