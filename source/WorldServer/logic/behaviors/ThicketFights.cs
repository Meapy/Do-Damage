using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// The Secluded Thicket's behaviours, from Exalted Sanctum's logic/behaviors/SecludedThicket.cs
// (AGPL-3.0, as this repository). The states they run in are BehaviorDb.SecludedThicket.cs; the
// doors, the masks and the floors are SecludedThicketWorld's.
namespace WorldServer.logic.behaviors
{
    internal static class ThicketFights
    {
        // puts `e` into its state `name`, unless it's in it already
        public static bool Force(Entity e, string name)
        {
            if (FightShots.Gone(e) || e.CurrentState == null || !e.GameServer.BehaviorDb.Definitions.TryGetValue(e.ObjectType, out var def))
                return false;
            var target = FindState(def.Item1, name);
            if (target == null || e.CurrentState.Is(target))
                return false;
            e.SwitchTo(target);
            return true;
        }

        private static State FindState(State state, string name) =>
            state.Name == name ? state : state.States.Select(s => FindState(s, name)).FirstOrDefault(s => s != null);

        public static bool In(Entity e, string prefix)
        {
            for (var s = e?.CurrentState; s != null; s = s.Parent)
                if (s.Name.StartsWith(prefix))
                    return true;
            return false;
        }

        public static Entity Find(World w, string name) =>
            w?.Enemies.Values.FirstOrDefault(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == name);

        // an explosion: what stands in it is hurt, and held by `effect` for `effectMs`
        public static void Blast(World w, Entity by, Position at, double radius, int damage, uint color, ConditionEffectIndex effect, int effectMs)
        {
            w.BroadcastIfVisible(new AoeMessage(at, (float)radius, damage, 0, 0, by.ObjectType, new ARGB(color)), ref at);
            w.AOE(at, (float)radius, true, p =>
            {
                (p as IPlayer).Damage(damage, by);
                if (effectMs > 0 && !p.HasConditionEffect(ConditionEffectIndex.Invincible) && !p.HasConditionEffect(ConditionEffectIndex.Stasis))
                    p.ApplyConditionEffect(new ConditionEffect(effect, effectMs));
            });
            Turret.HurtAround(w, at.X, at.Y, (float)radius, damage, by, effect, effectMs);
        }
    }

    // One burst of shots in a Volleys: `AfterMs` after the one before it, `Count` of projectile
    // `Id`, `Gap` degrees apart, the first at `First` degrees, or all centred on the nearest player
    // when that's null.
    internal readonly record struct Volley(int AfterMs, int Id, int Count, double Gap, double? First);

    // Bursts of shots one after another, over and over: `loopMs` from the last to the first again,
    // the fixed ones turned `loopTurn` degrees further each time round. Nobody within 20 tiles:
    // those aimed wait for the next.
    internal class Volleys : Behavior
    {
        private readonly Volley[] _volleys;
        private readonly int _firstMs, _loopMs;
        private readonly double _loopTurn;
        private readonly bool _loop;

        public Volleys(Volley[] volleys, int firstMs = 0, int loopMs = 0, double loopTurn = 0, bool loop = true)
        {
            _volleys = volleys;
            _firstMs = firstMs;
            _loopMs = loopMs;
            _loopTurn = loopTurn;
            _loop = loop;
        }

        private sealed class Progress { public int Cool, Next, Laps; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Progress { Cool = _firstMs };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress p)
                state = p = new Progress { Cool = _firstMs };
            p.Cool -= time.ElapsedMsDelta;
            // (a lap takes some time, so one late tick fires few of them)
            for (var fired = 0; p.Cool <= 0 && p.Next < _volleys.Length && fired <= _volleys.Length; fired++)
            {
                Fire(host, _volleys[p.Next], p.Laps * _loopTurn);
                p.Next++;
                if (p.Next < _volleys.Length)
                    p.Cool += _volleys[p.Next].AfterMs;
                else if (_loop)
                {
                    p.Next = 0;
                    p.Laps++;
                    p.Cool += _loopMs + _volleys[0].AfterMs;
                }
            }
        }

        private static void Fire(Entity host, Volley v, double turn)
        {
            if (v.First is double first)
                FightShots.Fire(host, v.Id, first + turn + v.Gap * (v.Count - 1) / 2, v.Count, v.Gap, Random);
            else
                FightShots.AtNearest(host, v.Id, 20, v.Count, v.Gap, Random);
        }
    }

    // Bombs: every `coolDown`, one at the nearest player between `minRange` and `range` away (at each
    // of them with `all`), or one on each of `offsets` from the host. A filling circle marks where it
    // lands, `flightMs` later.
    internal class ThicketBomb : Behavior
    {
        private readonly double _radius, _range, _minRange;
        private readonly int _damage, _flightMs, _effectMs, _firstMs;
        private readonly uint _color;
        private readonly ConditionEffectIndex _effect;
        private readonly (float X, float Y)[] _offsets;
        private readonly bool _all;
        private readonly Cooldown _coolDown;

        public ThicketBomb(double radius, int damage, uint color, int flightMs, Cooldown coolDown, double range = 12, double minRange = 0,
            bool all = false, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, (float X, float Y)[] offsets = null,
            int firstMs = 0)
        {
            _radius = radius;
            _damage = damage;
            _color = color;
            _flightMs = flightMs;
            _coolDown = coolDown.Normalize();
            _range = range;
            _minRange = minRange;
            _all = all;
            _effect = effect;
            _effectMs = effectMs;
            _offsets = offsets;
            _firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _firstMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _firstMs) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                foreach (var at in Targets(host))
                    Throw(host, at);
                cool += _coolDown.Next(Random);
            }
            state = cool;
        }

        private List<Position> Targets(Entity host)
        {
            if (_offsets != null)
                return _offsets.Select(o => new Position(host.X + o.X, host.Y + o.Y)).ToList();
            var near = host.GetNearestEntities(_range, null).Where(p => p.DistTo(host) >= _minRange).OrderBy(p => p.DistTo(host));
            return (_all ? near : near.Take(1)).Select(p => new Position(p.X, p.Y)).ToList();
        }

        private void Throw(Entity host, Position at)
        {
            // the client's arc lasts 1.5 s or whole seconds (BombPattern): only where that's near the flight
            var arc = Math.Abs(_flightMs - 1500) <= 100 ? 0 : _flightMs == 1000 ? 1 : -1;
            if (arc >= 0)
                host.World.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(_color),
                    TargetObjectId = host.Id,
                    Pos1 = at,
                    Pos2 = new Position(host.X, host.Y),
                    Duration = arc,
                }, host);
            var spot = at;
            host.World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark,
                Color = new ARGB(_color),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position((float)_radius, 0),
                Duration = _flightMs,
            }, ref spot);
            host.World.StartNewTimer(_flightMs, (w, t) => ThicketFights.Blast(w, host, at, _radius, _damage, _color, _effect, _effectMs));
        }
    }

    // A Lightning Target. It comes after a player, travels out and waits, or circles Xolotl (or where
    // it came in) until somebody is near, then stops beside one, flashes for a second and the
    // lightning strikes where it stands: 300 damage and 1.8 s Petrified within 2.5 tiles. A strike
    // within 1.5 tiles of Xolotl while he catches his breath (his "huff" states) is the end of him.
    internal class LightningCrosshair : Behavior
    {
        internal enum Mode { Chase, Travel, Circle }

        private const double StopRange = 1.6, StrikeRadius = 2.5, KillRadius = 1.5;
        private const int StrikeDamage = 300, PetrifyMs = 1800, FlashMs = 1000;
        private const uint Yellow = 0xffffff00;

        private readonly Mode _mode;
        private readonly double _speed, _distance, _radius, _trigger, _turn;
        private readonly double? _angle;
        private readonly int _waitMs;
        private readonly bool _roundXolotl;

        // speed in tiles a second; trigger: how near a player sets it off; turn: degrees a second;
        // angle: the way it travels (null: any)
        public LightningCrosshair(Mode mode, double speed, double? angle = null, double distance = 0, double radius = 0, double trigger = 2.8,
            double turn = 0, bool roundXolotl = false, int waitMs = 0)
        {
            _mode = mode;
            _speed = speed;
            _angle = angle * Math.PI / 180;
            _distance = distance;
            _radius = radius;
            _trigger = trigger;
            _turn = turn * Math.PI / 180;
            _roundXolotl = roundXolotl;
            _waitMs = waitMs;
        }

        private enum Step { Moving, Waiting, Flashing, Struck }

        private sealed class Run
        {
            public Step Step;
            public int Ms, Age;
            public double Done, Around, Angle;
            public bool Chasing;
            public float X, Y;
            public Entity Xolotl;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Run
        {
            X = host.X, Y = host.Y, Chasing = _mode == Mode.Chase,
            Angle = _angle ?? Random.NextDouble() * 2 * Math.PI,
            Around = Random.NextDouble() * 2 * Math.PI,
        };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Run r || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            r.Age += dt;
            switch (r.Step)
            {
                case Step.Moving:
                    Move(host, r, dt);
                    break;
                case Step.Waiting:
                    if (r.Age >= _waitMs || host.GetNearestEntity(_trigger, null) != null)
                        Stop(host, r);
                    break;
                case Step.Flashing:
                    if ((r.Ms -= dt) <= 0)
                        Strike(host, r);
                    break;
                default:
                    if ((r.Ms -= dt) <= 0)
                        host.World.LeaveWorld(host);
                    break;
            }
        }

        private void Move(Entity host, Run r, int dt)
        {
            var step = _speed * dt / 1000.0;
            if (r.Chasing)
            {
                var p = host.GetNearestEntity(30, null);
                if (p == null)
                    return;
                if (p.DistTo(host) <= StopRange)
                    Stop(host, r);
                else
                    Toward(host, p.X, p.Y, step);
            }
            else if (_mode == Mode.Travel)
            {
                var go = Math.Min(step, _distance - r.Done);
                host.ValidateAndMove(host.X + (float)(go * Math.Cos(r.Angle)), host.Y + (float)(go * Math.Sin(r.Angle)));
                r.Done += go;
                if (r.Done < _distance - 1e-6)
                    return;
                if (_waitMs > 0)
                    r.Step = Step.Waiting;
                else
                    Stop(host, r);
            }
            else
            {
                if (_roundXolotl && FightShots.Gone(r.Xolotl))
                    r.Xolotl = ThicketFights.Find(host.World, SecludedThicketWorld.Xolotl);
                r.Around += _turn * dt / 1000.0;
                Toward(host, (r.Xolotl?.X ?? r.X) + _radius * Math.Cos(r.Around), (r.Xolotl?.Y ?? r.Y) + _radius * Math.Sin(r.Around), step);
                if (host.GetNearestEntity(_trigger, null) != null)
                    r.Chasing = true;
            }
        }

        private static void Toward(Entity host, double x, double y, double step)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4)
                return;
            var go = Math.Min(step, d);
            host.ValidateAndMove(host.X + (float)(dx / d * go), host.Y + (float)(dy / d * go));
        }

        private static void Stop(Entity host, Run r)
        {
            r.Step = Step.Flashing;
            r.Ms = FlashMs;
            FightShots.Flash(host, Yellow, 0.2f, 5);
            var at = new Position(host.X, host.Y);
            host.World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark,
                Color = new ARGB(Yellow),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position((float)StrikeRadius, 0),
                Duration = FlashMs,
            }, ref at);
        }

        private static void Strike(Entity host, Run r)
        {
            r.Step = Step.Struck;
            r.Ms = 200;
            var strike = FightShots.Add(host, "Lightning Strike", host.X, host.Y);
            ThicketFights.Blast(host.World, strike, new Position(host.X, host.Y), StrikeRadius, StrikeDamage, Yellow,
                ConditionEffectIndex.Petrify, PetrifyMs);
            var xolotl = ThicketFights.Find(host.World, SecludedThicketWorld.Xolotl);
            if (xolotl != null && xolotl.DistTo(host) <= KillRadius && ThicketFights.In(xolotl, "huff"))
                ThicketFights.Force(xolotl, "struck");
        }
    }

    // a Lightning Target of `kind` every `everyMs` while none is out (none of the host's own, with
    // `near`); no kind: four at once, along the axes and the diagonals in turn
    internal class LightningTargets : Behavior
    {
        private static readonly string[][] Fours =
        {
            new[] { "Lightning Target N", "Lightning Target E", "Lightning Target S", "Lightning Target W" },
            new[] { "Lightning Target NE", "Lightning Target NW", "Lightning Target SE", "Lightning Target SW" }
        };

        private readonly string _kind;
        private readonly int _everyMs, _firstMs;
        private readonly bool _near;

        public LightningTargets(string kind, int everyMs, int firstMs = 0, bool near = false)
        {
            _kind = kind;
            _everyMs = everyMs;
            _firstMs = firstMs;
            _near = near;
        }

        private sealed class Beat { public int Cool, Count; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Beat { Cool = _firstMs };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Beat b || (b.Cool -= time.ElapsedMsDelta) > 0)
                return;
            b.Cool += _everyMs;
            if (_kind == null)
            {
                foreach (var n in Fours[b.Count++ % 2])
                    FightShots.Add(host, n, host.X, host.Y);
                return;
            }
            if (!host.World.Enemies.Values.Any(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == _kind && (!_near || e.DistTo(host) < 7)))
                FightShots.Add(host, _kind, host.X, host.Y);
        }
    }

    // the host's looks (its XML's AltTextures), `stepMs` each, round and round while the state lasts
    internal class Looks : Behavior
    {
        private readonly int[] _looks;
        private readonly int _stepMs;

        public Looks(int stepMs, params int[] looks)
        {
            _stepMs = stepMs;
            _looks = looks;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            host.AltTextureIndex = _looks[0];
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            var look = _looks[ms / _stepMs % _looks.Length];
            if (host.AltTextureIndex != look)
                host.AltTextureIndex = look;
        }
    }

    // the host's sizes, `stepMs` each, staying at the last
    internal class Grow : Behavior
    {
        private readonly int[] _sizes;
        private readonly int _stepMs;

        public Grow(int stepMs, params int[] sizes)
        {
            _stepMs = stepMs;
            _sizes = sizes;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            host.Size = _sizes[0];
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            var size = _sizes[Math.Min(_sizes.Length - 1, ms / _stepMs)];
            if (host.Size != size)
                host.Size = size;
        }
    }

    // on entering its state, health back up to this share of the whole if it has fallen past it: a
    // phase can't be skipped by one great hit
    internal class HoldHealth : Behavior
    {
        private readonly double _share;

        public HoldHealth(double share) => _share = share;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy e && e.Health > 0 && e.Health < (int)(e.MaxHealth * _share))
                e.Health = (int)(e.MaxHealth * _share);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // one of each of `names` where the host stands, on entering the state
    internal class BringIn : Behavior
    {
        private readonly string[] _names;

        public BringIn(params string[] names) => _names = names;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            foreach (var n in _names)
                FightShots.Add(host, n, host.X, host.Y);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a `child` where the host stands every `everyMs`
    internal class BringEvery : Behavior
    {
        private readonly string _child;
        private readonly int _everyMs;

        public BringEvery(string child, int everyMs)
        {
            _child = child;
            _everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                FightShots.Add(host, _child, host.X, host.Y);
                cool += _everyMs;
            }
            state = cool;
        }
    }

    // throws a `child` at the nearest player every `everyMs`: seen in the air as itself, there `flightMs` later
    internal class ThrowIn : Behavior
    {
        private readonly string _child;
        private readonly int _everyMs, _flightMs;

        public ThrowIn(string child, int flightMs, int everyMs)
        {
            _child = child;
            _flightMs = flightMs;
            _everyMs = everyMs;
        }

        public static void Show(Entity host, string what, Position at, int flightMs) => host.World.BroadcastIfVisible(new ShowEffect
        {
            EffectType = EffectType.BeachBall,
            TargetObjectId = host.Id,
            Color = new ARGB(0xffffffff),
            Pos1 = at,
            Pos2 = new Position(host.X, host.Y),
            Duration = flightMs,
            ObjectType = host.GameServer.Resources.GameData.IdToObjectType[what],
        }, host);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                var p = host.GetNearestEntity(20, null);
                if (p != null)
                {
                    var at = new Position(p.X, p.Y);
                    Show(host, _child, at, _flightMs);
                    host.World.StartNewTimer(_flightMs, (w, t) =>
                    {
                        if (!FightShots.Gone(host))
                            w.CreateNewEntity(_child, at.X, at.Y);
                    });
                }
                cool += _everyMs;
            }
            state = cool;
        }
    }

    // the Insect Tribesman's way round `centre`: now close, now far, once every `periodMs`
    internal class BreathingOrbit : Behavior
    {
        private readonly string _centre;
        private readonly double _near, _far, _speed, _maxTurn;
        private readonly int _periodMs;

        public BreathingOrbit(string centre, double near, double far, int periodMs, double tilesPerSecond, double maxDegreesPerSecond)
        {
            _centre = centre;
            _near = near;
            _far = far;
            _periodMs = periodMs;
            _speed = tilesPerSecond;
            _maxTurn = maxDegreesPerSecond * Math.PI / 180;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            var c = ThicketFights.Find(host.World, _centre);
            if (c == null || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var r = _near + (_far - _near) * (0.5 + 0.5 * Math.Cos(2 * Math.PI * ms / _periodMs));
            var a = Math.Atan2(host.Y - c.Y, host.X - c.X) - Math.Min(_maxTurn, _speed / Math.Max(r, 0.5)) * time.DeltaTime;
            host.ValidateAndMove(c.X + (float)(r * Math.Cos(a)), c.Y + (float)(r * Math.Sin(a)));
        }
    }

    // to a spot (dx, dy) from where the nearest `boss` first stood: the Adult Basilisks' corners of
    // Tezcacoatl's web
    internal class ToBossSpot : Behavior
    {
        private readonly string _boss;
        private readonly float _dx, _dy;
        private readonly double _speed;

        public ToBossSpot(string boss, float dx, float dy, double tilesPerSecond)
        {
            _boss = boss;
            _dx = dx;
            _dy = dy;
            _speed = tilesPerSecond;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = ThicketFights.Find(host.World, _boss)?.SpawnPoint is Position p ? new Position(p.X + _dx, p.Y + _dy) : null;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            // (the Arena won't have monsters out of its ring: there it stays where it is)
            if (state is not Position to || !host.World.MonsterMayStand(to.X, to.Y))
                return;
            double dx = to.X - host.X, dy = to.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01)
                return;
            var go = Math.Min(d, _speed * time.DeltaTime);
            host.ValidateAndMove(host.X + (float)(dx / d * go), host.Y + (float)(dy / d * go));
        }
    }

    // El Dorado marks half his floor (or three quarters) red, three times over, behind lines of shots
    // along its edges; then gold sweeps it four times
    internal class DoradoMark : Behavior
    {
        private const int Spikes = 1, Gold = 2, LineEveryMs = 200, LinesMs = 4600;
        private static readonly int[] FloorAt = { 200, 800, 1400, 2000, 2600, 4600 };
        private static readonly int[] GoldAt = { 2400, 3000, 3600, 4200 };

        private const int L = SecludedThicketWorld.FloorLeft, R = SecludedThicketWorld.FloorRight, T = SecludedThicketWorld.FloorTop,
            B = SecludedThicketWorld.FloorBottom, CX = SecludedThicketWorld.MiddleX, CY = SecludedThicketWorld.MiddleY;

        private readonly bool _threeQuarters, _either;

        // either: half or three quarters, as it falls
        public DoradoMark(bool threeQuarters, bool either = false)
        {
            _threeQuarters = threeQuarters;
            _either = either;
        }

        // half: Side 0 the north, 1 the east, 2 the south, 3 the west is marked; three quarters: the
        // north west, north east, south east or south west is left
        private sealed class Mark
        {
            public int Ms, Lines, Sweeps, Floor;
            public bool Quarter;
            public int Side;
            public bool West => Side is 0 or 3;
            public bool North => Side <= 1;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var m = new Mark { Quarter = _either ? Random.Next(2) == 1 : _threeQuarters, Side = Random.Next(4) };
            state = m;
            (host.World as SecludedThicketWorld)?.DemonMasks(Safe(m));
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is not Mark m || host.World is not SecludedThicketWorld thicket)
                return;
            foreach (var (x0, y0, x1, y1) in Marked(m))
                thicket.MarkFloor(x0, y0, x1, y1, false);
            thicket.DemonMasks(null);
        }

        private static (int, int, int, int)[] Marked(Mark m) => m.Quarter
            ? new[] { m.North ? (L, CY, R, B) : (L, T, R, CY), m.West ? (CX, T, R, B) : (L, T, CX, B) }
            : new[] { m.Side switch { 0 => (L, T, R, CY), 1 => (CX, T, R, B), 2 => (L, CY, R, B), _ => (L, T, CX, B) } };

        private static (int, int, int, int) Safe(Mark m) => m.Quarter
            ? (m.West ? L : CX + 1, m.North ? T : CY + 1, m.West ? CX - 1 : R, m.North ? CY - 1 : B)
            : m.Side switch { 0 => (L, CY + 1, R, B), 1 => (L, T, CX - 1, B), 2 => (L, T, R, CY - 1), _ => (CX + 1, T, R, B) };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Mark m || host.World is not SecludedThicketWorld thicket)
                return;
            m.Ms += time.ElapsedMsDelta;
            for (; m.Lines * LineEveryMs <= m.Ms && m.Lines * LineEveryMs < LinesMs; m.Lines++)
                Line(host, m);
            for (; m.Floor < FloorAt.Length && FloorAt[m.Floor] <= m.Ms; m.Floor++)
                foreach (var (x0, y0, x1, y1) in Marked(m))
                    thicket.MarkFloor(x0, y0, x1, y1, m.Floor is 0 or 2 or 4);
            for (; m.Sweeps < GoldAt.Length && GoldAt[m.Sweeps] <= m.Ms; m.Sweeps++)
                Sweep(host, m);
        }

        private static void Line(Entity host, Mark m)
        {
            if (!m.Quarter)
            {
                var along = m.Side is 0 or 2 ? 180 : 270;
                Shot(host, Spikes, CX, CY, along);
                Shot(host, Spikes, CX, CY, along + 180);
                return;
            }
            Shot(host, Spikes, CX, CY, m.North ? 270 : 90);
            Shot(host, Spikes, CX, CY, m.West ? 180 : 0);
        }

        private static void Sweep(Entity host, Mark m)
        {
            if (m.Quarter || m.Side is 1 or 3)
            {
                var east = m.Quarter ? m.West : m.Side == 1;
                for (var y = T; y <= B; y++)
                    Shot(host, Gold, CX, y, east ? 0 : 180);
            }
            if (m.Quarter || m.Side is 0 or 2)
            {
                var south = m.Quarter ? m.North : m.Side == 2;
                for (var x = L; x <= R; x++)
                    Shot(host, Gold, x, CY, south ? 90 : 270);
            }
        }

        private static void Shot(Entity host, int id, int x, int y, double angle)
        {
            if (host.ObjectDesc.Projectiles.TryGetValue(id, out var desc))
                EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, Random), new Position(x + 0.5f, y + 0.5f), (float)(angle * Math.PI / 180));
        }
    }

    // El Dorado's next tribesman, his mask thrown down first
    internal class DoradoSummon : Behavior
    {
        private const int FlightMs = 1600;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World is not SecludedThicketWorld thicket || thicket.NextTribe() is not string tribe)
                return;
            var at = new Position(host.X, host.Y + 2);
            ThrowIn.Show(host, tribe + " Mask", at, FlightMs);
            thicket.StartNewTimer(FlightMs, (w, t) =>
            {
                if (thicket.DoradoDead)
                    return;
                thicket.TribesmanCame();
                w.CreateNewEntity(tribe + " Tribesman", at.X, at.Y);
            });
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // what the thicket itself does at a moment of the fights, on entering the state
    internal class ThicketMoment : Behavior
    {
        internal enum Moment { DoradoWakes, XolotlWakes, XolotlChants, TheStorm }

        private readonly Moment _moment;

        public ThicketMoment(Moment moment) => _moment = moment;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World is not SecludedThicketWorld thicket)
                return;
            switch (_moment)
            {
                case Moment.DoradoWakes:
                    thicket.DoradoWoke();
                    break;
                case Moment.XolotlWakes:
                    thicket.StartNewTimer(20500, (w, t) => thicket.Flood(1, 15));
                    thicket.StartNewTimer(22500, (w, t) => thicket.Flood(1));
                    break;
                case Moment.XolotlChants:
                    thicket.XolotlChant();
                    break;
                case Moment.TheStorm:
                    thicket.StartNewTimer(1800, (w, t) => thicket.Flood(2));
                    break;
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // its death is told to the thicket (doors, masks); a Lightning Totem leaves its rubble
    internal class ThicketDeath : Behavior
    {
        // (where it stands now is its spawn point: that's taken the first time it's asked for, which
        // may be after it has walked off)
        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => _ = host.SpawnPoint;

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.ObjectDesc.IdName == "Lightning Totem")
                host.World.CreateNewEntity("Lightning Totem Rubble", host.X, host.Y);
            (host.World as SecludedThicketWorld)?.Died(host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a taunt, now and then, while somebody keeps further away than `range`
    internal class TauntCowards : Behavior
    {
        private readonly double _range;
        private readonly string[] _lines;

        public TauntCowards(double range, params string[] lines)
        {
            _range = range;
            _lines = lines;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0 && host.World.Players.Values.Any(p => p.DistTo(host) >= _range && p.DistTo(host) < 25))
            {
                FightShots.Say(host, _lines[Random.Next(_lines.Length)]);
                cool = 12000;
            }
            state = Math.Max(cool, 0);
        }
    }
}
