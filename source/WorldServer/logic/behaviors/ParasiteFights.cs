using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Parasite Chambers as Exalted Sanctum fights them (AGPL-3.0, as this repository; its
    // logic/behaviors/ParasiteChambers.cs and InfestedAttacks.cs): barrels players roll into the
    // shielded colonies and the Nightmare Colony, colonies that light their room when they die,
    // obstacles that burst when walked up to, and the Nightmare Colony's phases. Speeds here are in
    // our units (BehaviorDb's EsWalk).
    internal static class Chambers
    {
        public const string LightTop = "pD Creepasite Light Top", MawOpen = "pD Wall Maw", MawShut = "pD Wall Maw Close";
        public static readonly string[] Colonies = { "pD Blob Colony", "pD Pterasite Colony", "pD Swarm Colony" };

        public static void SetGround(World w, int x, int y, string ground)
        {
            if (w?.Map == null || !w.Map.Contains(x, y))
                return;
            if (w.GameServer.Resources.GameData.IdToTileType.TryGetValue(ground, out var type) && w.Map[x, y].TileId != type)
                TombCourt.Court.SetGround(w, w.Map[x, y], type);
        }

        // the wall object on (x, y) from `from` to `to`, if it is `from`
        public static void SwapObject(World w, int x, int y, string from, string to)
        {
            if (w?.Map == null || !w.Map.Contains(x, y))
                return;
            var data = w.GameServer.Resources.GameData;
            if (!data.IdToObjectType.TryGetValue(from, out var f) || !data.IdToObjectType.TryGetValue(to, out var t) || w.Map[x, y].ObjType != f)
                return;
            TombCourt.Court.Place(w, w.Map[x, y], t, null);
        }

        public static void Light(World w, int x0, int y0, int x1, int y1)
        {
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++)
                    SetGround(w, x, y, LightTop);
        }

        public static int ColoniesAlive(World w) =>
            w == null ? 0 : w.Enemies.Values.Count(e => !FightShots.Gone(e) && Array.IndexOf(Colonies, e.ObjectDesc.IdName) >= 0);

        public static void Log(Entity host, string text) => (host.World as ParasiteWorld)?.Log(text);

        // an object that goes after `ms`
        public static void Leave(World w, string name, double x, double y, int ms)
        {
            var mark = NestFire.Make(w, name, x, y);
            if (mark != null)
                w.StartNewTimer(ms, (world, t) =>
                {
                    if (mark.World != null)
                        world.LeaveWorld(mark);
                });
        }
    }

    // a barrel: walked into, it rolls away from the player up to `range` tiles at `speed` tiles a
    // second and bursts where it stops or hits a monster, for 900 to 1,100 damage (the roller's)
    // within 3.5 tiles; that takes away any monster's shield until its next phase and breaks its
    // armour for 3 s (and, with `breaksPlayers`, players' too). A new one stands in its place after
    // `respawnMs`, whatever became of it: without barrels a shield can't be broken. It has no health,
    // so it's Invincible from the moment it's made (Stand), not from its first tick: a trap lying
    // there, or a summon's zap, went off in between and it was gone for good.
    internal class RollingBarrel : Behavior
    {
        private const float TouchRange = 1.1f, Blast = 3.5f;
        private const int MinDamage = 900, MaxDamage = 1100, BreakMs = 3000;
        private readonly float _range, _speed;
        private readonly int _respawnMs, _readyMs, _flashMs, _boomMs;
        private readonly string _boom;
        private readonly bool _breaksPlayers, _lateBlast;

        private sealed class Roll
        {
            public float Dx, Dy, Rolled;
            public bool Rolling, Flashed, Stopped;
            public int Ms;
            public Player By;
        }

        public RollingBarrel(float speed = 9.4f, float range = 7.5f, int respawnMs = 5000, int readyMs = 0, int flashMs = -1,
            string boom = "pD Barrel Explosion", int boomMs = 1000, bool breaksPlayers = false, bool lateBlast = false)
        {
            _speed = speed;
            _range = range;
            _respawnMs = respawnMs;
            _readyMs = readyMs;
            _flashMs = flashMs;
            _boom = boom;
            _boomMs = boomMs;
            _breaksPlayers = breaksPlayers;
            _lateBlast = lateBlast;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Roll();

        // killed rather than burst: it comes back all the same
        public override void OnDeath(Entity host, ref TickTime time) => StandAgain(host);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Roll r || host.World == null)
                return;
            r.Ms += time.ElapsedMsDelta;
            if (_flashMs >= 0 && !r.Flashed && r.Ms >= _flashMs)
            {
                r.Flashed = true;
                NestFire.Flash(host, 0x00ff00, 0.2, 1);
            }
            if (r.Stopped)
            {
                Explode(host, r, time);
                return;
            }
            if (!r.Rolling)
            {
                if (r.Ms < _readyMs)
                    return;
                var p = host.World.Players.Values.Where(pl => pl.DistTo(host) < TouchRange).OrderBy(pl => pl.DistTo(host)).FirstOrDefault();
                if (p == null)
                    return;
                float dx = host.X - p.X, dy = host.Y - p.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.01f)
                {
                    var a = Random.NextDouble() * Math.PI * 2;
                    dx = (float)Math.Cos(a);
                    dy = (float)Math.Sin(a);
                    len = 1;
                }
                r.Dx = dx / len;
                r.Dy = dy / len;
                r.Rolling = true;
                r.By = p;
                r.Rolled = 0;
                return;
            }
            var step = Math.Min(_speed * time.ElapsedMsDelta / 1000f, _range - r.Rolled);
            float hit = -1;
            foreach (var e in host.World.Enemies.Values)
            {
                if (!Hittable(host, e))
                    continue;
                var at = SweepHit(host.X, host.Y, r.Dx, r.Dy, step, e.X, e.Y, 1.0f);
                if (at >= 0 && (hit < 0 || at < hit))
                    hit = at;
            }
            if (hit >= 0)
            {
                if (hit > 0.01f)
                    host.ValidateAndMove(host.X + r.Dx * hit, host.Y + r.Dy * hit);
                Stop(host, r, time);
                return;
            }
            float nx = host.X + r.Dx * step, ny = host.Y + r.Dy * step;
            host.ValidateAndMove(nx, ny);
            if (Math.Abs(host.X - nx) > 0.01f || Math.Abs(host.Y - ny) > 0.01f)
            {
                Stop(host, r, time);
                return;
            }
            r.Rolled += step;
            if (r.Rolled >= _range - 0.01f)
                Stop(host, r, time);
        }

        // how far along the roll it first comes within `reach` of (ex, ey), or -1
        private static float SweepHit(float x, float y, float dx, float dy, float len, float ex, float ey, float reach)
        {
            float fx = ex - x, fy = ey - y;
            var along = fx * dx + fy * dy;
            var across2 = fx * fx + fy * fy - along * along;
            if (across2 > reach * reach)
                return -1;
            var at = along - (float)Math.Sqrt(reach * reach - across2);
            if (at < 0)
                at = fx * fx + fy * fy <= reach * reach ? 0 : -1;
            return at >= 0 && at <= len ? at : -1;
        }

        private static bool IsBarrel(Entity e) => e.ObjectDesc.IdName.StartsWith("pD Barrel");

        private static bool Hittable(Entity host, Entity e) => e != host && !FightShots.Gone(e) && !IsBarrel(e) && !e.ObjectDesc.Invincible;

        private void Stop(Entity host, Roll r, TickTime time)
        {
            if (_lateBlast)
                r.Stopped = true;
            else
                Explode(host, r, time);
        }

        private void Explode(Entity host, Roll r, TickTime time)
        {
            var world = host.World;
            float x = host.X, y = host.Y;
            Chambers.Leave(world, _boom, x, y, _boomMs);
            if (_breaksPlayers)
            {
                var at = new Position(x, y);
                world.BroadcastIfVisible(new AoeMessage(at, Blast, 0, ConditionEffectIndex.ArmorBroken, BreakMs / 1000f, host.ObjectType, new ARGB(0xffffffff)), ref at);
                world.AOE(at, Blast, true, p =>
                {
                    if (!p.HasConditionEffect(ConditionEffectIndex.Invincible) && !p.HasConditionEffect(ConditionEffectIndex.Stasis))
                        p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.ArmorBroken, BreakMs));
                });
            }
            var damage = MinDamage + Random.Next(MaxDamage - MinDamage + 1);
            foreach (var e in world.Enemies.Values.Where(e => Hittable(host, e) && e.DistTo(x, y) < Blast).ToList())
            {
                e.RemoveCondition(ConditionEffectIndex.Invulnerable);
                if (r.By != null && r.By.World == world)
                    e.Damage(r.By, ref time, damage, true);
                if (e.World != null)
                    e.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.ArmorBroken, BreakMs));
            }
            StandAgain(host);
            world.LeaveWorld(host);
        }

        private void StandAgain(Entity host)
        {
            var name = host.ObjectDesc.IdName;
            if (host.SpawnPoint is { } at)
                host.World?.StartNewTimer(_respawnMs, (w, t) => Stand(w, name, at.X, at.Y));
        }

        private static void Stand(World w, string name, double x, double y)
        {
            var barrel = NestFire.Make(w, name, x, y);
            if (barrel != null)
                NestFire.On(barrel, ConditionEffectIndex.Invincible, true);
        }
    }

    // every `coolDownMs`, with a player within `range`, one of each child beside it while fewer than
    // `cap` of that kind are within `capRange`
    internal class ColonyPairs : Behavior
    {
        private readonly string[] _children;
        private readonly int _coolDown, _cap;
        private readonly double _range, _capRange;
        private ushort[] _types;

        public ColonyPairs(int coolDown, int cap, double capRange, double range, params string[] children)
        {
            _coolDown = coolDown;
            _cap = cap;
            _capRange = capRange;
            _range = range;
            _children = children;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.GetNearestEntity(_range, null) == null)
                return;
            var cool = (state as int? ?? _coolDown) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                _types ??= _children.Select(c => host.GameServer.Resources.GameData.IdToObjectType[c]).ToArray();
                foreach (var type in _types)
                    if (host.CountEntity(_capRange, type) < _cap)
                        Summon.At(host, type, host.X, host.Y);
                cool += _coolDown;
            }
            state = cool;
        }
    }

    // every `coolDownMs`, with a player within `range`, leaves a `child` where it is
    internal class DropObject : Behavior
    {
        private readonly string _child;
        private readonly double _range;
        private readonly int _coolDown;

        public DropObject(string child, double range, int coolDown)
        {
            _child = child;
            _range = range;
            _coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                if (host.GetNearestEntity(_range, null) != null && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
                    NestFire.Make(host.World, _child, host.X, host.Y);
                cool += _coolDown;
            }
            state = cool;
        }
    }

    // chases the nearest player within `acquireRange` on a line that passes `radius` to one side of
    // them (a side chosen per target); beyond that, up to `farRange`, straight at `farSpeed`
    internal class TangentChase : CycleBehavior
    {
        private readonly float _speed, _acquireRange, _radius, _farSpeed, _farRange;

        private sealed class Chase
        {
            public int Target = -1, Side = 1;
        }

        public TangentChase(double speed, double acquireRange, double radius, double farSpeed = 0, double farRange = 0)
        {
            _speed = (float)speed;
            _acquireRange = (float)acquireRange;
            _radius = (float)radius;
            _farSpeed = (float)farSpeed;
            _farRange = (float)Math.Max(farRange, acquireRange);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as Chase ?? new Chase();
            state = s;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var player = host.GetNearestEntity(_farSpeed > 0 ? _farRange : _acquireRange, null);
            if (player == null)
            {
                s.Target = -1;
                return;
            }
            if (player.Id != s.Target)
            {
                s.Target = player.Id;
                s.Side = Random.Next(2) == 0 ? -1 : 1;
            }
            double dx = player.X - host.X, dy = player.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01)
                return;
            var far = d > _acquireRange;
            var off = far ? 0 : d > _radius ? Math.Asin(_radius / d) : Math.PI / 2;
            var angle = Math.Atan2(dy, dx) + s.Side * off;
            var step = host.GetSpeed(far ? _farSpeed : _speed) * time.BehaviourTickTime;
            host.ValidateAndMove(host.X + (float)Math.Cos(angle) * step, host.Y + (float)Math.Sin(angle) * step);
            Status = CycleStatus.InProgress;
        }
    }

    // round a circle `radius` across that it starts on, wherever it stands when the state starts
    internal class CircleInPlace : CycleBehavior
    {
        private readonly float _speed, _radius;

        private sealed class Loop
        {
            public float X, Y;
            public double Angle;
        }

        public CircleInPlace(double speed, double radius)
        {
            _speed = (float)speed;
            _radius = (float)radius;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var start = Random.NextDouble() * Math.PI * 2;
            state = new Loop
            {
                X = host.X - (float)(Math.Cos(start) * _radius),
                Y = host.Y - (float)(Math.Sin(start) * _radius),
                Angle = start,
            };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = (Loop)state;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var step = host.GetSpeed(_speed) * time.BehaviourTickTime;
            s.Angle += step / _radius;
            host.ValidateAndMove(s.X + (float)(Math.Cos(s.Angle) * _radius), s.Y + (float)(Math.Sin(s.Angle) * _radius));
            Status = CycleStatus.InProgress;
        }
    }

    // on entering the state: a blast of `damage` within `radius` round it, leaving `leave` there for
    // `leaveMs`
    internal class BlastLeaving : Behavior
    {
        private readonly double _radius;
        private readonly int _damage, _leaveMs;
        private readonly string _leave;

        public BlastLeaving(double radius, int damage, string leave, int leaveMs)
        {
            _radius = radius;
            _damage = damage;
            _leave = leave;
            _leaveMs = leaveMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), _radius, _damage, 0xffff4040, ConditionEffectIndex.Nothing, 0);
            Chambers.Leave(host.World, _leave, host.X, host.Y, _leaveMs);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a colony lights the floor round it when it dies
    internal class ColonyLights : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            int x = (int)host.X, y = (int)host.Y;
            Chambers.Light(host.World, x - 2, y - 2, x + 2, y + 2);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // an obstacle bursts when a player comes within 3 tiles (or it is broken), and goes
    internal class ObstacleFuse : Behavior
    {
        private const double Reach = 3;
        private const int FuseMs = 200;
        private const string Burst = "ObstacleFuse";

        public override void OnDeath(Entity host, ref TickTime time) => Fire(host);

        private static void Fire(Entity host)
        {
            if (host.World == null || host.StateStorage.ContainsKey(Burst))
                return;
            host.StateStorage[Burst] = true;
            NestFire.Make(host.World, "pD Obstacle Explosion", host.X, host.Y);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            if (state == null)
            {
                if (NestFire.Nearest(host, Reach) == null)
                    return;
                Fire(host);
                state = 0;
                return;
            }
            var ms = (int)state + time.ElapsedMsDelta;
            state = ms;
            if (ms >= FuseMs && host is Enemy e && e.World != null)
                e.Death(ref time);
        }
    }

    // once: `count` of projectile `index` `gap` apart round one of `centres` at random
    internal class RingOnce : Behavior
    {
        private readonly int _index, _count;
        private readonly double _gap;
        private readonly double[] _centres;

        public RingOnce(int index, int count, double gap, params double[] centres)
        {
            _index = index;
            _count = count;
            _gap = gap;
            _centres = centres;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null || host.World == null)
                return;
            state = true;
            NestFire.Fan(host, _index, _centres[Random.Next(_centres.Length)], _count, _gap);
        }
    }

    // The Nightmare Colony, part of the north wall of its room. Asleep and shielded, flashing, until
    // a barrel bursts on it. Its phases end at 90, 75, 65, 50, 40, 25 and 15% of its health, and it
    // can't be taken past one (a big hit stops at it, HpFloor):
    // - spreads: fans of seven from it, and from the second on slow fans of six; shielded again at
    //   the start of each, until the next barrel, flashing as it does asleep;
    // - streams (at 90% and 15%): the maws beside it pour rays that sweep, and bombs fall in threes
    //   on a player; a second's shield to start;
    // - walls (at 65% and 40%): the maws open and rows of shots march down from the wall.
    // From the first streams its Support below it throws quieting bombs and wheels of five, faster
    // the fewer colonies are left. At its death the maws shut, its spot lights up and a Realm Portal
    // opens below it.
    internal class NightmareColonyFight : Behavior
    {
        internal enum Phase { Asleep, Spreads1, Streams1, Spreads2a, Walls1, Spreads2b, Walls2, Spreads2c, Streams2 }

        private static readonly double[] Ends = { 0, 0.90, 0.75, 0.65, 0.50, 0.40, 0.25, 0.15, 0 };
        private const int WallShot = 0, MawShot2 = 1, MawShot3 = 2, SlowShot = 3, BossShot = 4;
        private const int Wheel = 3;
        internal const double SupportDy = 7, PortalDy = 6;

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms, PhaseMs, InvulnerableUntil = -1, FlashNext, SupportNext = -1, SupportVolleys;
            public bool Held;
            public Entity Support;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
        }

        private const string Key = "NightmareColonyFight";

        internal static Fight Of(Entity host) => host.StateStorage.TryGetValue(Key, out var st) ? st as Fight : null;

        public override void OnDeath(Entity host, ref TickTime time) => Died(host);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var f = new Fight();
            state = f;
            host.StateStorage[Key] = f;
            Hold(host, f);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy boss || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.Held && !host.HasConditionEffect(ConditionEffectIndex.Invulnerable))
            {
                f.Held = false;
                Chambers.Log(host, "the Nightmare Colony takes a barrel in " + f.Phase);
                if (f.Phase == Phase.Asleep)
                    Wake(host, f);
            }
            if (f.InvulnerableUntil >= 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = -1;
                if (!f.Held)
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            // the Arena has no barrels: there it wakes by itself, and is shielded only a moment between phases
            if (f.Phase == Phase.Asleep && !Barrels(host) && f.Ms >= 1000)
            {
                f.Held = false;
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                Wake(host, f);
            }
            // it wants a barrel: a flash, asleep and from a second into each later shield
            if (f.Held && (f.Phase == Phase.Asleep || f.PhaseMs >= 1000) && f.Ms >= f.FlashNext)
            {
                f.FlashNext = f.Ms + 800;
                NestFire.Flash(host, 0x2b47fe, 0.8, 1);
            }
            boss.HpFloor = Floor(boss, f.Phase);
            if (f.Phase == Phase.Asleep)
                return;
            if (boss.HpFloor > 0 && boss.Health <= boss.HpFloor)
            {
                Next(host, f);
                boss.HpFloor = Floor(boss, f.Phase);
            }
            SupportTick(host, f);
            for (var i = 0; i < f.Rhythms.Count; i++)
                f.Rhythms[i].Run(f.PhaseMs);
        }

        // where the phase ends (asleep, where its first one will)
        private static int Floor(Enemy boss, Phase phase) =>
            (int)Math.Ceiling(boss.MaxHealth * Ends[(int)(phase == Phase.Asleep ? Phase.Spreads1 : phase)]);

        private static bool Barrels(Entity host) => host.World is ParasiteWorld;

        private static void Hold(Entity host, Fight f)
        {
            f.Held = true;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static void Brief(Entity host, Fight f)
        {
            f.InvulnerableUntil = f.Ms + 1000;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            Maws(host, false);
            Chambers.Log(host, $"the Nightmare Colony: {phase} at {NestFire.Share(host) * 100:0.0}%");
        }

        private static void Wake(Entity host, Fight f)
        {
            f.Support = NestFire.Make(host.World, "pD Boss Support", host.X, host.Y + SupportDy);
            Enter(host, f, Phase.Spreads1);
            Spreads(host, f, 400, false);
        }

        private static void Next(Entity host, Fight f)
        {
            var next = f.Phase + 1;
            Enter(host, f, next);
            switch (next)
            {
                case Phase.Streams1:
                case Phase.Streams2:
                    Brief(host, f);
                    Streams(host, f, next == Phase.Streams1 ? 2620 : 1000);
                    if (f.SupportNext < 0)
                        f.SupportNext = f.Ms;
                    break;
                case Phase.Walls1:
                case Phase.Walls2:
                    Brief(host, f);
                    Walls(host, f);
                    break;
                default:
                    if (Barrels(host))
                        Hold(host, f);
                    else
                        Brief(host, f);
                    Spreads(host, f, 800, true);
                    break;
            }
        }

        private static readonly double[] SpreadFirsts = { 0, 352.5, 0, 7.5 };

        private static void Spreads(Entity host, Fight f, int start, bool second)
        {
            f.Rhythms.Add(new NestRhythm(start, 800, n =>
            {
                var slot = n % 5;
                if (slot < 4)
                    NestFire.Fan(host, BossShot, SpreadFirsts[slot] + 90, 7, 30);
            }));
            if (second)
                f.Rhythms.Add(new NestRhythm(start, 1400, n => NestFire.Fan(host, SlowShot, 15 + 75, 6, 30)));
        }

        private static readonly double[][] StreamOpening =
        {
            new double[] { 0, 180 }, new double[] { 10, 170 }, new double[] { 20, 160 }, new double[] { 30, 150 },
            new double[] { 0, 40, 140, 180 }, new double[] { 10, 50, 130, 170 }, new double[] { 20, 60, 120, 160 },
            new double[] { 25, 65, 115, 155 }, new double[] { 30, 70, 110, 150 }, new double[] { 27.5, 67.5, 107.5, 147.5 },
        };

        private static readonly double[] StreamPhases = BuildPhases();
        private const int StreamPhaseStart = 13;

        private static double[] BuildPhases()
        {
            var l = new List<double>();
            for (double p = 90; p >= -30; p -= 5)
                l.Add(p);
            l.AddRange(new[] { -32.5, -35, -35, -32.5 });
            for (double p = -30; p <= 90; p += 5)
                l.Add(p);
            l.AddRange(new[] { 92.5, 95, 95, 92.5 });
            return l.ToArray();
        }

        internal static IEnumerable<double> StreamAngles(int step)
        {
            if (step < StreamOpening.Length)
                return StreamOpening[step];
            var a = StreamPhases[(StreamPhaseStart + step - StreamOpening.Length) % StreamPhases.Length];
            while (a - 40 >= -5)
                a -= 40;
            while (a < -5)
                a += 40;
            var angles = new List<double>();
            for (; a <= 185; a += 40)
                angles.Add(a);
            return angles;
        }

        private const double BombReach = 20;

        private static void Streams(Entity host, Fight f, int bombEvery)
        {
            f.Rhythms.Add(new NestRhythm(1000, 200, n =>
            {
                foreach (var a in StreamAngles(n))
                {
                    NestFire.Fan(host, MawShot2, a, 1, 0);
                    NestFire.Fan(host, MawShot3, a, 2, 0);
                }
            }));
            f.Rhythms.Add(new NestRhythm(800, bombEvery, n =>
            {
                var players = host.World.Players.Values.Where(p => p.DistTo(host) < BombReach).ToList();
                if (players.Count == 0)
                    return;
                var p0 = players[Random.Next(players.Count)];
                var d = p0.DistTo(host);
                var a = Math.Atan2(p0.Y - host.Y, p0.X - host.X);
                foreach (var off in new[] { -36.9, 0, 36.9 })
                {
                    var b = a + off * Math.PI / 180;
                    NestFire.Bomb(host, host.X + d * Math.Cos(b), host.Y + d * Math.Sin(b), 0xffff0000, 2, 100, ConditionEffectIndex.Nothing, 0);
                }
            }));
        }

        private static readonly string[] WallOpening = { "...XXX...", "..XX.XX..", ".XX.X.XX.", "...XXX...", "..XXXXX.." };
        private static readonly string[] WallRound = { "X..XXX..X", "XX..X..XX", "XXX...XXX", "XX..X..XX", "X..XXX..X", "..XXXXX.." };

        internal static string WallRow(int n) => n < WallOpening.Length ? WallOpening[n] : WallRound[(n - WallOpening.Length) % WallRound.Length];

        private static void Walls(Entity host, Fight f)
        {
            f.Rhythms.Add(new NestRhythm(1000, 0, n => Maws(host, true)));
            f.Rhythms.Add(new NestRhythm(1400, 600, n =>
            {
                var row = WallRow(n);
                var y = host.Y - 0.4;
                for (var k = -4; k <= 4; k++)
                    if (row[k + 4] == 'X')
                        FungalFire.From(host, WallShot, host.X + k, y, 90);
                if (n < 2)
                    return;
                FungalFire.From(host, WallShot, host.X - 5, y, 90 + 13.2, 5, 6.6);
                FungalFire.From(host, WallShot, host.X + 5, y, 63.4 + 13.2, 5, 6.6);
            }));
        }

        private static void Maws(Entity host, bool open)
        {
            int x = (int)host.X, y = (int)host.Y - 1;
            for (var k = -5; k <= 5; k++)
            {
                if (k == 0)
                    continue;
                if (open)
                    Chambers.SwapObject(host.World, x + k, y, Chambers.MawShut, Chambers.MawOpen);
                else
                    Chambers.SwapObject(host.World, x + k, y, Chambers.MawOpen, Chambers.MawShut);
            }
        }

        private const int SupportBeat = 13000;
        private const double SupportReach = 20;

        internal static int SupportMs(World w) => SupportBeat / Math.Max(1, Chambers.ColoniesAlive(w));

        private static void SupportTick(Entity host, Fight f)
        {
            var s = f.Support;
            if (f.SupportNext < 0 || s == null || s.World == null || f.Ms < f.SupportNext)
                return;
            f.SupportNext += SupportMs(host.World);
            NestFire.Fan(s, Wheel, (f.SupportVolleys++ % 2 == 0 ? 306 : 270) + 144, 5, 72);
            var p = s.GetNearestEntity(SupportReach, null);
            if (p != null)
                NestFire.Bomb(s, p.X, p.Y, 0xff6084e0, 3, 10, ConditionEffectIndex.Quiet, 4000);
        }

        private static void Died(Entity host)
        {
            var w = host.World;
            if (w == null)
                return;
            var f = Of(host);
            int x = (int)host.X, y = (int)host.Y;
            Maws(host, false);
            if (Barrels(host))
                Chambers.Light(w, x - 2, y - 1, x + 2, y + 2);
            if (!w.IdName.Contains("Arena"))
                NestFire.Make(w, "Realm Portal", host.X, host.Y + PortalDy);
            Chambers.Log(host, "the Nightmare Colony dies");
            var support = f?.Support;
            if (support != null)
                w.StartNewTimer(600, (world, t) =>
                {
                    if (support.World != null)
                        world.LeaveWorld(support);
                });
        }
    }
}
