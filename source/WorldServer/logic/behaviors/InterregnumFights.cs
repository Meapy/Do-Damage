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

// The Hidden Interregnum's fight, from Exalted Sanctum (AGPL-3.0, as this repository); its states are
// BehaviorDb.Interregnum.cs's, its stages InterregnumWorld's. Angles are degrees, 0 east and 90 south; a
// volley's angle is its first shot's, the rest follow `gap` degrees apart. Places are offsets from the
// middle of the room. Every blast is marked on the ground before it lands.
namespace WorldServer.logic.behaviors
{
    internal static class Interregnum
    {
        [ThreadStatic] private static Random rand;
        public static Random Rand => rand ??= new Random();

        public static InterregnumWorld World(Entity host) => host.World as InterregnumWorld;

        public static Position At(Entity host, double dx, double dy) =>
            new Position(InterregnumWorld.CentreX + (float)dx, InterregnumWorld.CentreY + (float)dy);

        public static Position Centre(Entity host) => At(host, 0, 0);

        /// <summary>The host's angle round the middle, degrees.</summary>
        public static double Polar(Entity host) =>
            Math.Atan2(host.Y - InterregnumWorld.CentreY, host.X - InterregnumWorld.CentreX) * 180 / Math.PI;

        public static double AngleTo(Entity from, Entity to) => Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI;

        public static void Volley(Entity host, TickTime time, int id, int count, double gap, double first, Position? from = null, bool turning = false)
        {
            if (host.World == null || host.Dead || !host.ObjectDesc.Projectiles.TryGetValue(id, out var desc)) return;
            EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, Rand), from ?? new Position(host.X, host.Y),
                (float)(first * Math.PI / 180), (float)(gap * Math.PI / 180), EnemyShot.Shots(host, count));
        }

        public static void VolleyHere(Entity host, TickTime time, int id, int count, double gap, double first, bool turning = false) =>
            Volley(host, time, id, count, gap, first);

        public static Entity RandomPlayer(Entity host)
        {
            var all = Beach.PlayersNear(host, 30).Where(p => !p.HasConditionEffect(ConditionEffectIndex.Invisible)).ToList();
            return all.Count == 0 ? null : all[Rand.Next(all.Count)];
        }

        public static Entity NearestPlayer(Entity host) => host.GetNearestEntity(30, null);

        public static void Say(Entity host, string text) => FightShots.Say(host, text);

        public static void Style(Entity host, string style) => host.Look(style);

        public static void Flash(Entity host, float period, int cycles) => FightShots.Flash(host, 0xFFFFFF, period, cycles);

        /// <summary>A ball thrown from the host, its landing marked.</summary>
        public static void Throw(Entity host, Position at, double radius, uint rgb, int flightMs)
        {
            Arc(host, at, null, rgb, flightMs);
            Beach.Mark(host, at.X, at.Y, radius, flightMs, 0xFF000000 | rgb);
        }

        /// <summary>The object's picture thrown from the host, its landing marked.</summary>
        public static void ThrowObject(Entity host, Position at, double radius, string id, uint rgb, int flightMs)
        {
            Arc(host, at, id, rgb, flightMs);
            Beach.Mark(host, at.X, at.Y, radius, flightMs, 0xFF000000 | rgb);
        }

        private static void Arc(Entity host, Position at, string id, uint rgb, int ms) =>
            host.World?.Broadcast(new ShowEffect
            {
                EffectType = id != null ? EffectType.BeachBall : EffectType.Throw, TargetObjectId = host.Id,
                Pos1 = at, Pos2 = new Position(host.X, host.Y), Color = new ARGB(0xFF000000 | rgb),
                Duration = id != null ? ms : Math.Max(1, (int)Math.Round(ms / 1000.0)),
                ObjectType = id != null ? host.GameServer.Resources.GameData.IdToObjectType[id] : (ushort)0
            });

        /// <summary>A blast on everyone within radius.</summary>
        public static void Blast(Entity host, Position at, float radius, int damage, ConditionEffectIndex effect, int effectMs, uint rgb, bool pierce = false)
        {
            var world = host.World;
            if (world == null) return;
            damage = Beach.Damage(host, damage);
            world.BroadcastIfVisible(new AoeMessage(at, radius, damage, 0, 0, host.ObjectType, new ARGB(0xFF000000 | rgb)), ref at);
            world.AOE(at, radius, true, p =>
            {
                if (damage > 0)
                {
                    if (p is Player player) player.Damage(damage, host, pierce);
                    else (p as IPlayer)?.Damage(damage, host);
                }
                if (effect != ConditionEffectIndex.Nothing && !p.HasConditionEffect(ConditionEffectIndex.Invincible) && !p.HasConditionEffect(ConditionEffectIndex.Stasis))
                    p.ApplyConditionEffect(new ConditionEffect(effect, effectMs));
            });
            if (damage > 0) Turret.HurtAround(world, at.X, at.Y, radius, damage, host, effect, effectMs);
        }

        /// <summary>The Wanderer's ring round himself: no damage, Quiet for 1.5 s, every second through his attacks.</summary>
        public static void QuietRing(Entity host) =>
            Blast(host, new Position(host.X, host.Y), 1.2f, 0, ConditionEffectIndex.Quiet, 1500, 0xFF3030);

        public static Entity SpawnAt(Entity host, string id, float x, float y, string state = null)
        {
            if (host.World == null) return null;
            var e = FightShots.Add(host, id, x, y);
            if (state != null) Switch(e, state);
            return e;
        }

        public static Entity Spawn(Entity host, string id, double dx, double dy, string state = null)
        {
            var at = At(host, dx, dy);
            return SpawnAt(host, id, at.X, at.Y, state);
        }

        /// <summary>One of the four, hidden until the picture of its coming (id's last word and " Arrives") has played.</summary>
        public static Entity Arrive(Entity host, string id, string picture, int ms, float x, float y)
        {
            var e = SpawnAt(host, id, x, y);
            if (e == null) return null;
            e.Look("SetAlt1");
            Play(host, picture + " Arrives", ms, x, y);
            host.World.StartNewTimer(ms, (w, t) =>
            {
                if (!e.Dead && e.World == w) e.Look("");
            });
            return e;
        }

        /// <summary>It goes: hidden, the picture of its going where it stood.</summary>
        public static void Depart(Entity e, string picture, int ms)
        {
            e.Look("SetAlt1");
            Play(e, picture + " Leaves", ms, e.X, e.Y);
        }

        public static Entity Play(Entity host, string id, int ms, float x, float y)
        {
            var fx = SpawnAt(host, id, x, y);
            if (fx != null && ms > 0)
                host.World.StartNewTimer(ms, (w, t) =>
                {
                    if (!fx.Dead && fx.World == w) w.LeaveWorld(fx);
                });
            return fx;
        }

        public static IEnumerable<Entity> Alive(Entity host, string id) =>
            host.World == null ? Enumerable.Empty<Entity>() : host.World.Enemies.Values.Where(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == id).ToList();

        /// <summary>A part begins at its mark exactly, whatever one last burst did past it.</summary>
        public static void SetShare(Entity host, double share)
        {
            if (host is Enemy e) e.Health = Math.Max(1, (int)Math.Round(e.MaxHealth * share));
        }

        public static double HpShare(Entity host) => host is Enemy e && e.MaxHealth > 0 ? (double)e.Health / e.MaxHealth : 1;

        /// <summary>At the last point of health, which no hit takes (HpFloor, LastPoint): the fight says when it's over.</summary>
        public static bool Spent(Entity host) => host is Enemy e && e.Health <= 1;

        /// <summary>Izel's lightning stops with her part.</summary>
        public static bool Quelled(Entity host) => World(host) is { } w && w.Fight >= InterregnumWorld.Stage.RammNefret;

        /// <summary>One step toward (tx, ty), half as fast while Slowed. True once there.</summary>
        public static bool StepTo(Entity host, TickTime time, float tx, float ty, double tilesPerSecond)
        {
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = Speed(host, tilesPerSecond) * time.ElapsedMsDelta / 1000.0;
            if (d <= step || d < 1e-4)
            {
                if (d > 0) host.Move(tx, ty);
                return true;
            }
            host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            return false;
        }

        public static double Speed(Entity host, double tilesPerSecond) =>
            host.HasConditionEffect(ConditionEffectIndex.Paralyzed) || host.HasConditionEffect(ConditionEffectIndex.Stasis) ? 0
                : host.HasConditionEffect(ConditionEffectIndex.Slowed) ? tilesPerSecond / 2 : tilesPerSecond;

        /// <summary>One step round a circle about (cx, cy); one off its radius slides onto it. dir 1 is clockwise on the screen.
        /// The direction moved, degrees.</summary>
        public static double OrbitStep(Entity host, TickTime time, double cx, double cy, double radius, double tilesPerSecond, int dir)
        {
            double step = Speed(host, tilesPerSecond) * time.ElapsedMsDelta / 1000.0;
            if (step <= 0) return double.NaN;
            double ang = Math.Atan2(host.Y - cy, host.X - cx) + dir * step / radius;
            double vx = cx + radius * Math.Cos(ang) - host.X, vy = cy + radius * Math.Sin(ang) - host.Y, d = Math.Sqrt(vx * vx + vy * vy);
            if (d > step) { vx = vx / d * step; vy = vy / d * step; }
            host.Move((float)(host.X + vx), (float)(host.Y + vy));
            return Math.Atan2(vy, vx) * 180 / Math.PI;
        }

        public static void SetCond(Entity host, ConditionEffectIndex effect, bool on) => host.SetCondition(effect, on);

        /// <summary>A helper into the state of the attack it serves.</summary>
        public static void Switch(Entity e, string name)
        {
            if (e.GameServer.BehaviorDb.Definitions.TryGetValue(e.ObjectType, out var def) && Find(def.Item1, name) is { } s)
                e.SwitchTo(s);
        }

        private static State Find(State s, string name) =>
            s.Name == name ? s : s.States.Select(i => Find(i, name)).FirstOrDefault(i => i != null);
    }

    /// <summary>No hit takes the last point of health.</summary>
    internal class LastPoint : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy e) e.HpFloor = 1;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    /// <summary>A whirl drawn over the hidden host while the state lasts (Ramm's).</summary>
    internal class Whirl : Behavior
    {
        private readonly string picture;
        private readonly int fromMs;

        private sealed class S { public int Ms; public Entity Fx; }

        public Whirl(string picture, int fromMs)
        {
            this.picture = picture;
            this.fromMs = fromMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms < fromMs) return;
            if (s.Fx == null)
            {
                host.Look("SetAlt1");
                s.Fx = Interregnum.Play(host, picture, 0, host.X, host.Y);
            }
            else if (s.Fx.X != host.X || s.Fx.Y != host.Y)
                s.Fx.Move(host.X, host.Y);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S { Fx: { } fx } && !fx.Dead) host.World?.LeaveWorld(fx);
            host.Look("");
            state = null;
        }
    }

    /// <summary>A step of a timeline: at ms from the state's entry, do.</summary>
    internal class IntStep
    {
        public readonly int Ms;
        public readonly Action<Entity, TickTime> Do;

        public IntStep(int ms, Action<Entity, TickTime> act)
        {
            Ms = ms;
            Do = act;
        }

        public static IEnumerable<IntStep> At(int ms, Action<Entity, TickTime> act)
        {
            yield return new IntStep(ms, act);
        }

        /// <summary>count steps from first, period ms apart; act gets the step's number.</summary>
        public static IEnumerable<IntStep> Every(int first, int period, int count, Action<Entity, TickTime, int> act)
        {
            for (int k = 0; k < count; k++)
            {
                int n = k;
                yield return new IntStep(first + period * k, (h, t) => act(h, t, n));
            }
        }
    }

    /// <summary>Things done at set times after the state is entered , once or over and over every
    /// loopMs.</summary>
    internal class IntTimeline : Behavior
    {
        private readonly IntStep[] steps;
        private readonly int loopMs;

        private class S { public int Ms; public int Next; }

        public IntTimeline(int loopMs, params IEnumerable<IntStep>[] parts)
        {
            this.loopMs = loopMs;
            steps = parts.SelectMany(p => p).OrderBy(s => s.Ms).ToArray();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S();
            state = s;
            Run(host, time, s);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            Run(host, time, s);
            if (loopMs > 0 && s.Ms >= loopMs)
            {
                s.Ms -= loopMs;
                s.Next = 0;
                Run(host, time, s);
            }
        }

        private void Run(Entity host, TickTime time, S s)
        {
            while (s.Next < steps.Length && steps[s.Next].Ms <= s.Ms && host.World != null)
                steps[s.Next++].Do(host, time);
        }
    }

    /// <summary>act every periodMs from firstMs for as long as the state lasts, with the step's number (a slow group never sees a pattern
    /// stop: Nefret's skulls, Ozuchi's spikes, the finale's rings).</summary>
    internal class IntEvery : Behavior
    {
        private readonly int firstMs, periodMs;
        private readonly Action<Entity, TickTime, int> act;

        private class S { public int Ms, Done; }

        public IntEvery(int firstMs, int periodMs, Action<Entity, TickTime, int> act)
        {
            this.firstMs = firstMs;
            this.periodMs = periodMs;
            this.act = act;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S();
            state = s;
            Run(host, time, s);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            Run(host, time, s);
        }

        private void Run(Entity host, TickTime time, S s)
        {
            while (s.Ms >= firstMs + periodMs * s.Done && host.World != null)
                act(host, time, s.Done++);
        }
    }

    /// <summary>The condition on while test is true, off when it is not (the mercs' Invulnerable until another one's turn ends).</summary>
    internal class IntGuard : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly Func<Entity, bool> test;

        public IntGuard(ConditionEffectIndex effect, Func<Entity, bool> test)
        {
            this.effect = effect;
            this.test = test;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            bool on = test(host);
            if (state is bool && (bool)state == on) return;
            state = on;
            Interregnum.SetCond(host, effect, on);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is bool && (bool)state) Interregnum.SetCond(host, effect, false);
            state = null;
        }
    }

    /// <summary>To targetState when the fight has reached stage.</summary>
    internal class IntStageTransition : Transition
    {
        private readonly InterregnumWorld.Stage stage;

        public IntStageTransition(InterregnumWorld.Stage stage, string targetState) : base(targetState)
        {
            this.stage = stage;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var w = Interregnum.World(host);
            return w != null && w.Fight >= stage;
        }
    }

    /// <summary>To targetState when test is true.</summary>
    internal class IntWhen : Transition
    {
        private readonly Func<Entity, bool> test;

        public IntWhen(Func<Entity, bool> test, string targetState) : base(targetState) => this.test = test;

        protected override bool TickCore(Entity host, TickTime time, ref object state) => host.World != null && test(host);
    }

    /// <summary>Walks to an offset from the middle at tilesPerSecond from delayMs, then stands.</summary>
    internal class IntMoveTo : Behavior
    {
        private readonly float dx, dy;
        private readonly double speed;
        private readonly int delayMs;

        public IntMoveTo(double dx, double dy, double tilesPerSecond, int delayMs = 0)
        {
            this.dx = (float)dx;
            this.dy = (float)dy;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = state is int ? (int)state : 0;
            if (ms < 0) return;
            ms += time.ElapsedMsDelta;
            state = ms;
            if (ms <= delayMs) return;
            var to = Interregnum.At(host, dx, dy);
            if (Interregnum.StepTo(host, time, to.X, to.Y, speed)) state = -1;
        }
    }

    /// <summary>Round the middle at a fixed radius from delayMs (Nefret 6 tiles at 5 a second, the portals of the Sword Flurry 12.5 at 4,
    /// the finale portals 3, 6, 9 and 12 at 4). around: a centre other than the middle, as an offset from the host's first spot.</summary>
    internal class IntOrbit : Behavior
    {
        private readonly double radius, speed;
        private readonly int dir, delayMs;
        private readonly Position? around;

        private class S { public int Ms; public float Cx, Cy; }

        public IntOrbit(double radius, double tilesPerSecond, int dir, int delayMs = 0, Position? around = null)
        {
            this.radius = radius;
            speed = tilesPerSecond;
            this.dir = dir;
            this.delayMs = delayMs;
            this.around = around;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var c = around.HasValue ? new Position { X = host.X + around.Value.X, Y = host.Y + around.Value.Y } : Interregnum.Centre(host);
            state = new S { Cx = c.X, Cy = c.Y };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms <= delayMs) return;
            Interregnum.OrbitStep(host, time, s.Cx, s.Cy, radius, speed, dir);
        }
    }

    /// <summary>The four-way spin while Ramm and Nefret fight (Ozuchi, Izel and Ramm's and Nefret's spawners alike): from swordMs, every
    /// 0.2 s a cross of four id shots at its angle round the middle + 50 + 5 a volley; from moveMs, 2.8 s round the middle clockwise at 5
    /// tiles a second then 2.2 s still, the radius from 12 to 8 and back by turns.</summary>
    internal class IntRotationSpin : Behavior
    {
        private readonly int id, swordMs, moveMs;

        private class S { public int Ms, Volleys; }

        public IntRotationSpin(int id, int swordMs, int moveMs)
        {
            this.id = id;
            this.swordMs = swordMs;
            this.moveMs = moveMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms > moveMs)
            {
                int into = (s.Ms - moveMs) % 5000;
                if (into <= 2800)
                {
                    int cycle = (s.Ms - moveMs) / 5000;
                    var c = Interregnum.Centre(host);
                    Interregnum.OrbitStep(host, time, c.X, c.Y, cycle % 2 == 0 ? 8 : 12, 5, 1);
                }
            }
            if (s.Ms >= swordMs && (s.Ms - swordMs) / 200 >= s.Volleys)
            {
                Interregnum.VolleyHere(host, time, id, 4, 90, Interregnum.Polar(host) + 50 + 5 * s.Volleys, turning: true);
                s.Volleys++;
            }
        }
    }

    /// <summary>Izel's part: 2.5 tiles round the middle the other way at 5 a second, and every 0.2 s two crosses of White Morningstars,
    /// one along the way she faces and one 45 degrees short of it.</summary>
    internal class IzelCircle : Behavior
    {
        private class S { public int Ms, Start = -1, Volleys; public double Facing; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            // her first volley comes 0.2 s before her first step
            if (s.Ms > 200)
            {
                var c = Interregnum.Centre(host);
                double dir = Interregnum.OrbitStep(host, time, c.X, c.Y, 2.5, 5, -1);
                if (!double.IsNaN(dir)) s.Facing = dir;
            }
            // every 0.2 s whatever the tick
            if (s.Start < 0) s.Start = s.Ms;
            if (s.Ms - s.Start < 200 * s.Volleys) return;
            s.Volleys = (s.Ms - s.Start) / 200 + 1;
            Interregnum.VolleyHere(host, time, 2, 2, 180, s.Facing);
            Interregnum.VolleyHere(host, time, 2, 2, 180, s.Facing - 45);
        }
    }

    /// <summary>Izel's lightning: every 1.6 s a ring of marks, six rings from 12 tiles out to 2, over and over (each mark strikes 1.2 s later).</summary>
    internal class IzelLightning : Behavior
    {
        // its six rings, offsets from the middle on the 2-tile grid (24, 28, 24, 20, 16 and 8 marks)
        private const int WarnMs = 1200;
        internal static readonly int[][] Rings =
        {
            new[] { -12,-2, -12,0, -12,2, -10,6, -8,8, -6,10, -2,12, 0,12, 2,12, 6,10, 8,8, 10,6, 12,-2, 12,0, 12,2, 10,-6, 8,-8, 2,-12,
                    6,-10, 0,-12, -10,-6, -8,-8, -6,-10, -2,-12 },
            new[] { -10,-4, -10,-2, -10,0, -10,2, -10,4, -8,-6, -8,6, -6,-8, -6,8, -4,-10, -4,10, -2,-10, -2,10, 0,10, 2,10, 4,10, 6,8,
                    8,6, 10,2, 10,4, 10,0, 10,-2, 10,-4, 8,-6, 4,-10, 0,-10, 2,-10, 6,-8 },
            new[] { -8,-4, -8,-2, -8,0, -8,2, -8,4, -6,6, -4,8, -2,8, 0,8, 2,8, 4,8, 6,6, 8,-4, 8,-2, 8,0, 8,2, 8,4, 6,-6, 4,-8, 2,-8,
                    0,-8, -4,-8, -6,-6, -2,-8 },
            new[] { -6,-4, -6,-2, -6,0, -6,2, -6,4, -4,-6, -4,6, -2,-6, -2,6, 0,-6, 0,6, 2,-6, 2,6, 4,-6, 4,6, 6,-4, 6,-2, 6,0, 6,2, 6,4 },
            new[] { -4,-4, -4,-2, -4,0, -4,2, -4,4, -2,-4, -2,4, 0,-4, 0,4, 2,-4, 2,4, 4,-4, 4,-2, 4,0, 4,2, 4,4 },
            new[] { -2,-2, -2,0, -2,2, 0,-2, 0,2, 2,-2, 2,0, 2,2 }
        };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            Ring(host, 0);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms / 1600;
            ms += time.ElapsedMsDelta;
            state = ms;
            if (ms / 1600 > before) Ring(host, ms / 1600);
        }

        // a yellow mark, then the bolt: 150, Slowed
        private static void Strike(Entity host, Position at)
        {
            Beach.Mark(host, at.X, at.Y, 1.1, WarnMs, 0xFFFFE04A);
            host.World.StartNewTimer(WarnMs, (w, t) =>
            {
                if (host.World == w && !host.Dead && !Interregnum.Quelled(host))
                    Interregnum.Blast(host, at, 1.1f, 150, ConditionEffectIndex.Slowed, 2500, 0xFFFF00, true);
            });
        }

        private static void Ring(Entity host, int n)
        {
            var ring = Rings[n % Rings.Length];
            for (int i = 0; i < ring.Length; i += 2)
                Strike(host, Interregnum.At(host, ring[i], ring[i + 1]));
        }
    }

    /// <summary>Ramm's bombs: every 1.8 s a throw (1.4 s in the air) that lands as a blast of 150 over 2.5 tiles. Each wave is a cross thrown 2.5, 7.5 and 12.5 tiles out on three throws running; a new wave starts every other throw,
    /// turned 30 degrees on, so an even throw carries the new wave's 2.5 and the last one's 12.5.</summary>
    internal class RammBombs : Behavior
    {
        private static readonly double[] Out = { 2.5, 7.5, 12.5 };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            Throw(host, 0);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms / 1800;
            ms += time.ElapsedMsDelta;
            state = ms;
            if (ms / 1800 > before) Throw(host, ms / 1800);
        }

        private static void Throw(Entity host, int k)
        {
            for (int w = k / 2; w >= Math.Max(0, k / 2 - 1); w--)
            {
                int step = k - 2 * w;
                if (step > 2) continue;
                double r = Out[step], base0 = 30 * w;
                foreach (var off in new[] { 0.0, 180, 90, 270 })
                {
                    double a = (base0 + off) * Math.PI / 180;
                    var c = Interregnum.Centre(host);
                    var at = new Position { X = c.X + (float)(r * Math.Cos(a)), Y = c.Y + (float)(r * Math.Sin(a)) };
                    Interregnum.Throw(host, at, 2.5, 0xFF3030, 1400);
                    host.World.StartNewTimer(1400, (w, t) =>
                    {
                        if (host.World == w && !host.Dead)
                            Interregnum.Blast(host, at, 2.5f, 150, ConditionEffectIndex.Nothing, 0, 0xFF3030);
                    });
                }
            }
        }
    }

    /// <summary>The finale's walk between the anchors (Izel, Ramm and Nefret): from its outer anchor in to its own inner one and on to the
    /// next inner (A to B to C to A), 4 tiles a second; 4.0 s there, out to that next outer anchor, 3.8 s there, and on round.</summary>
    internal class IntAnchorWalk : Behavior
    {
        private static readonly Position[] Outer = { new Position { X = 0, Y = -8 }, new Position { X = -5, Y = 6 }, new Position { X = 5, Y = 6 } };
        private static readonly Position[] Inner = { new Position { X = 0, Y = -2 }, new Position { X = -2, Y = 2 }, new Position { X = 2, Y = 2 } };
        private readonly int first, delayMs;

        private class S { public int Slot, Leg, Wait; }

        /// <param name="first">0 A, 1 B, 2 C: the anchor it starts on.</param>
        public IntAnchorWalk(int first, int delayMs)
        {
            this.first = first;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Slot = first, Wait = delayMs };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            if (s.Wait > 0) { s.Wait -= time.ElapsedMsDelta; return; }
            int next = (s.Slot + 1) % 3;
            Position to;
            switch (s.Leg)
            {
                case 0: to = Inner[s.Slot]; break;    // in to its own inner anchor
                case 1: to = Inner[next]; break;      // across to the next inner one
                default: to = Outer[next]; break;     // out to the next outer one
            }
            var at = Interregnum.At(host, to.X, to.Y);
            if (!Interregnum.StepTo(host, time, at.X, at.Y, 4)) return;
            switch (s.Leg)
            {
                case 0: s.Leg = 1; break;
                case 1: s.Leg = 2; s.Wait = 4000; break;
                default: s.Leg = 0; s.Slot = next; s.Wait = 3800; break;
            }
        }
    }

    /// <summary>The Wanderer's charge in Ram Through: every second a player picked anew and run at, 6 tiles a second; 0.4 s into each leg
    /// three daggers four times over along one angle and a ring of ten (neither aimed).</summary>
    internal class WandererCharge : Behavior
    {
        private class S { public int Ms; public Entity Target; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Target = Interregnum.RandomPlayer(host) };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.Ms;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms / 1000 > before / 1000) s.Target = Interregnum.RandomPlayer(host);
            if (s.Target != null && s.Target.World == host.World) Interregnum.StepTo(host, time, s.Target.X, s.Target.Y, 6);
            if ((s.Ms - 400) / 1000 > (before - 400) / 1000 && s.Ms >= 400)
            {
                double a = Interregnum.Rand.NextDouble() * 360;
                for (int i = 0; i < 4; i++)
                    foreach (var id in new[] { 21, 30, 31 }) Interregnum.VolleyHere(host, time, id, 1, 0, a);
                Interregnum.VolleyHere(host, time, 32, 10, 36, Interregnum.Rand.NextDouble() * 360);
            }
        }
    }

    /// <summary>The Wanderer's walk in Shadestep: after the nearest player at 4 tiles a second.</summary>
    internal class WandererStalk : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var p = Interregnum.NearestPlayer(host);
            if (p != null && p.DistTo(host) > 1) Interregnum.StepTo(host, time, p.X, p.Y, 4);
        }
    }

    /// <summary>A Ram Through shadow: 0.4 s after it comes out of its portal, seven daggers at a player picked at random, then a dash along that line at 6 tiles a second until it fades at 2.8 s.</summary>
    internal class ShadowDash : Behavior
    {
        private class S { public int Ms; public double Angle = double.NaN; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms >= 400 && double.IsNaN(s.Angle))
            {
                var p = Interregnum.RandomPlayer(host);
                s.Angle = p != null ? Interregnum.AngleTo(host, p) : Interregnum.Polar(host) + 180;
                for (int i = 0; i < 7; i++) Interregnum.Volley(host, time, 21, 1, 0, s.Angle);
            }
            if (!double.IsNaN(s.Angle))
            {
                double step = 6 * time.ElapsedMsDelta / 1000.0, a = s.Angle * Math.PI / 180;
                host.Move((float)(host.X + step * Math.Cos(a)), (float)(host.Y + step * Math.Sin(a)));
            }
            if (s.Ms >= 2810 && host.World != null) host.World.LeaveWorld(host);
        }
    }

    /// <summary>A Shadestep shadow: 0.2 s after it comes, a fan of eleven swords (its ids 8 to 18) from a half circle 0.5 tiles round it,
    /// from 70 degrees one side of the way to the middle to 70 the other, 14 apart; gone at lifeMs.</summary>
    internal class ShadowFan : Behavior
    {
        private readonly int lifeMs;

        public ShadowFan(int lifeMs)
        {
            this.lifeMs = lifeMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms;
            ms += time.ElapsedMsDelta;
            state = ms;
            if (before < 200 && ms >= 200)
            {
                double inward = Interregnum.Polar(host) + 180;
                for (int i = 0; i < 11; i++)
                {
                    double o = (inward + 90 - 18 * i) * Math.PI / 180;
                    Interregnum.Volley(host, time, 8 + i, 1, 0, inward + 70 - 14 * i,
                        new Position { X = host.X + (float)(0.5 * Math.Cos(o)), Y = host.Y + (float)(0.5 * Math.Sin(o)) });
                }
            }
            if (ms >= lifeMs && host.World != null) host.World.LeaveWorld(host);
        }
    }

    /// <summary>A landed Wanderer sword: four blasts of 150 (2.25 tiles) a second apart from 0.6 s on, each marked, gone at 4 s.</summary>
    internal class WandererSwordLanded : Behavior
    {
        private const double Radius = 2.25;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            Beach.Mark(host, host.X, host.Y, Radius, 600, 0xFFFF5050);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int before = state as int? ?? 0, ms = before + time.ElapsedMsDelta;
            state = ms;
            for (int k = 0; k < 4; k++)
            {
                int at = 600 + 1000 * k;
                if (before >= at || ms < at) continue;
                Interregnum.Blast(host, new Position(host.X, host.Y), (float)Radius, 150, ConditionEffectIndex.Nothing, 0, 0xFF5050);
                if (k < 3) Beach.Mark(host, host.X, host.Y, Radius, 1000, 0xFFFF5050);
            }
            if (ms >= 4010) host.World?.LeaveWorld(host);
        }
    }

    /// <summary>The finale's ring portals: from firstMs, every 2.8 s a white pulse (0.2 s x 2) and 0.4 s later a cross of Wanderer Portal
    /// Arrows at start + 45 a volley; the innermost ring also one arrow at the middle.</summary>
    internal class FinaleRingShots : Behavior
    {
        private readonly int firstMs;
        private readonly double start;
        private readonly bool atMiddle;

        private class S { public int Ms, Volleys; }

        public FinaleRingShots(int firstMs, double start, bool atMiddle)
        {
            this.firstMs = firstMs;
            this.start = start;
            this.atMiddle = atMiddle;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.Ms;
            s.Ms += time.ElapsedMsDelta;
            int flash = firstMs - 400 + 2800 * s.Volleys, shot = firstMs + 2800 * s.Volleys;
            if (before < flash && s.Ms >= flash) Interregnum.Flash(host, 0.2f, 2);
            if (s.Ms >= shot)
            {
                Interregnum.VolleyHere(host, time, 1, 4, 90, start + 45 * s.Volleys, turning: true);
                if (atMiddle) Interregnum.VolleyHere(host, time, 3, 1, 0, Interregnum.Polar(host) + 180);
                s.Volleys++;
            }
        }
    }

    /// <summary>The Sword Flurry portals' arrows: every 1.2 s two volleys, each pair even round the way to the middle (180 from its angle
    /// round the middle), by turns of four: 2 x 18 from 171 and 2 x 115 from 122.5; 2 x 54 from 153 and 2 x 90 from 135; 1 at 180 and
    /// 2 x 135 from 112.5; 2 x 36 from 162 and 2 x 78 from 141.</summary>
    internal class PortalArrows : Behavior
    {
        private static readonly double[][] Turns =
        {
            new double[] { 2, 18, 171, 2, 115, 122.5 }, new double[] { 2, 54, 153, 2, 90, 135 },
            new double[] { 1, 0, 180, 2, 135, 112.5 }, new double[] { 2, 36, 162, 2, 78, 141 }
        };
        private readonly int firstMs, lastMs;

        private class S { public int Ms, Volleys; }

        public PortalArrows(int firstMs, int lastMs)
        {
            this.firstMs = firstMs;
            this.lastMs = lastMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            int at = firstMs + 1200 * s.Volleys;
            if (s.Ms < at || at > lastMs) return;
            var t = Turns[s.Volleys % 4];
            double polar = Interregnum.Polar(host);
            Interregnum.VolleyHere(host, time, 1, (int)t[0], t[1], polar + t[2]);
            Interregnum.VolleyHere(host, time, 1, (int)t[3], t[4], polar + t[5]);
            s.Volleys++;
        }
    }
}
