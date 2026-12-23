using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// The Machine's fight, from Exalted Sanctum (AGPL-3.0, as this repository), and The Glitch, which opens the
// way there; the states are BehaviorDb.TheMachine.cs's, the floor MachineWorld's. Volleys, timelines and steps
// are the Interregnum's (InterregnumFights.cs). Angles are degrees, 0 east and 90 south.
namespace WorldServer.logic.behaviors
{
    internal static class Machine
    {
        public static readonly Position Centre = new Position(MachineWorld.CentreX, MachineWorld.CentreY);

        public static MachineWorld World(Entity host) => host.World as MachineWorld;

        /// <summary>What a monster here remembers between its states.</summary>
        internal sealed class Memory
        {
            public int Loop = -1, Corner, Side = -1, Dir;
            public double Heading;
            public Position? Leap;
        }

        private static readonly ConditionalWeakTable<Entity, Memory> memories = new ConditionalWeakTable<Entity, Memory>();

        public static Memory Of(Entity host) => memories.GetOrCreateValue(host);

        public static void Size(Entity host, int size)
        {
            if (host.Size != size) host.Size = size;
        }

        public static double Heading(Entity host) => Of(host).Heading;

        public static void SetHeading(Entity host, double deg) => Of(host).Heading = deg;

        public static double TurnToward(double from, double to, double maxTurn)
        {
            double d = ((to - from) % 360 + 540) % 360 - 180;
            return from + Math.Max(-maxTurn, Math.Min(maxTurn, d));
        }

        /// <summary>The nearest player or decoy within 30.</summary>
        public static Entity Target(Entity host) => host.GetNearestEntity(30, null);

        public static Entity Server(Entity host, string id) => Interregnum.Alive(host, id).FirstOrDefault();

        /// <summary>Within 16 of the middle (the room's floor reaches 17).</summary>
        public static bool OnFloor(double x, double y) =>
            (x - Centre.X) * (x - Centre.X) + (y - Centre.Y) * (y - Centre.Y) < 16 * 16;

        public static IEnumerable<StaticObject> Things(Entity host, string id) =>
            host.World == null ? Enumerable.Empty<StaticObject>() : host.World.StaticObjects.Values.Where(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == id).ToList();

        /// <summary>The servers' line, Australia's upside down.</summary>
        public static void Taunt(Entity host)
        {
            var id = host.ObjectDesc.IdName;
            var line = "We are The Servers! We " + (id.StartsWith("EU") || id == "Australia" ? "labour" : "labor") + " for the universe!";
            Interregnum.Say(host, id == "Australia" ? new string(line.Reverse().ToArray()) : line);
        }
    }

    /// <summary>Chases what target gives, turning at most turnDeg every 200 ms, and stands once within stopAt; it starts delayMs in.</summary>
    internal class MachineSteer : Behavior
    {
        private readonly double speed, turnDeg, stopAt;
        private readonly Func<Entity, Entity> target;
        private readonly Func<Entity, double> turnOf;
        private readonly int delayMs;

        public MachineSteer(double tilesPerSecond, double turnDeg, Func<Entity, Entity> target, double stopAt = 0, int delayMs = 0,
            Func<Entity, double> turnOf = null)
        {
            speed = tilesPerSecond;
            this.turnDeg = turnDeg;
            this.target = target;
            this.stopAt = stopAt;
            this.delayMs = delayMs;
            this.turnOf = turnOf;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
            var t = target(host);
            if (t != null) Machine.SetHeading(host, Interregnum.AngleTo(host, t));
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.ElapsedMsDelta;
            state = ms;
            if (ms <= delayMs) return;
            var t = target(host);
            if (t == null) return;
            double h = Machine.Heading(host);
            h = Machine.TurnToward(h, Interregnum.AngleTo(host, t), (turnOf != null ? turnOf(host) : turnDeg) * time.ElapsedMsDelta / 200.0);
            Machine.SetHeading(host, h);
            if (stopAt > 0 && host.DistTo(t) <= stopAt) return;
            double step = Interregnum.Speed(host, speed) * time.ElapsedMsDelta / 1000.0;
            double nx = host.X + Math.Cos(h * Math.PI / 180) * step, ny = host.Y + Math.Sin(h * Math.PI / 180) * step;
            if (!Machine.OnFloor(nx, ny)) return;
            host.Move((float)nx, (float)ny);
        }
    }

    /// <summary>Walks 1 to 3 tiles a random way, stands 1 to 3 s, and again, within leash of where it began, while active says so.</summary>
    internal class MachineWander : Behavior
    {
        private readonly double speed, leash;
        private readonly Func<Entity, int, bool> active;

        private class S { public float Ox, Oy, Tx, Ty; public int Wait, Ms; public bool Walking; }

        public MachineWander(double tilesPerSecond, double leash, Func<Entity, int, bool> active = null)
        {
            speed = tilesPerSecond;
            this.leash = leash;
            this.active = active;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Ox = host.X, Oy = host.Y, Wait = 200 };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (active != null && !active(host, s.Ms)) return;
            if (s.Walking)
            {
                if (Interregnum.StepTo(host, time, s.Tx, s.Ty, speed))
                {
                    s.Walking = false;
                    s.Wait = 1000 + Interregnum.Rand.Next(2001);
                }
                return;
            }
            s.Wait -= time.ElapsedMsDelta;
            if (s.Wait > 0) return;
            for (int tries = 0; tries < 8; tries++)
            {
                double a = Interregnum.Rand.NextDouble() * Math.PI * 2, d = 1 + Interregnum.Rand.Next(3);
                float tx = (float)(host.X + Math.Cos(a) * d), ty = (float)(host.Y + Math.Sin(a) * d);
                if (Math.Sqrt((tx - s.Ox) * (tx - s.Ox) + (ty - s.Oy) * (ty - s.Oy)) > leash || !Machine.OnFloor(tx, ty)) continue;
                s.Tx = tx;
                s.Ty = ty;
                s.Walking = true;
                return;
            }
            s.Wait = 500;
        }
    }

    /// <summary>Null shaking: a spot of a 3 x 3 grid 0.2 apart every tick, its middle stepping a tile toward the nearest player every 1.2 s.</summary>
    internal class MachineJitter : Behavior
    {
        private class S { public float Ax, Ay; public int Ms; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Ax = host.X, Ay = host.Y };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms >= 1200)
            {
                s.Ms -= 1200;
                var p = Machine.Target(host);
                if (p != null && host.DistTo(p) > 1)
                {
                    double a = Math.Atan2(p.Y - s.Ay, p.X - s.Ax);
                    float nx = (float)(s.Ax + Math.Cos(a)), ny = (float)(s.Ay + Math.Sin(a));
                    if (Machine.OnFloor(nx, ny)) { s.Ax = nx; s.Ay = ny; }
                }
            }
            host.Move(s.Ax + 0.2f * (Interregnum.Rand.Next(3) - 1), s.Ay + 0.2f * (Interregnum.Rand.Next(3) - 1));
        }
    }

    /// <summary>Round the middle of the room; dir -1 the other way.</summary>
    internal class MachineOrbit : Behavior
    {
        private readonly double radius, speed;
        private readonly int delayMs, dir;

        public MachineOrbit(double radius, double tilesPerSecond, int delayMs = 0, int dir = 1)
        {
            this.radius = radius;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
            this.dir = dir;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.ElapsedMsDelta;
            state = ms;
            if (ms <= delayMs) return;
            Interregnum.OrbitStep(host, time, Machine.Centre.X, Machine.Centre.Y, radius, speed, dir);
        }
    }

    /// <summary>Steps at its target while farther than near, hops about on the grid once within it; with chargeSpeed, charges where the target stood every chargeRestMs.</summary>
    internal class MachineHopper : Behavior
    {
        private readonly double chaseSpeed, near, chargeSpeed;
        private readonly int chargeRestMs, delayMs;

        private class S { public int Ms, Window, Rest; public bool Charging, Hopping; public float Tx, Ty; public double HopSpeed; }

        public MachineHopper(double chaseSpeed, double near, double chargeSpeed = 0, int chargeRestMs = 0, int delayMs = 200)
        {
            this.chaseSpeed = chaseSpeed;
            this.near = near;
            this.chargeSpeed = chargeSpeed;
            this.chargeRestMs = chargeRestMs;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S { Rest = chargeRestMs };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms <= delayMs) return;
            var p = Machine.Target(host);
            if (s.Charging)
            {
                if (Interregnum.StepTo(host, time, s.Tx, s.Ty, chargeSpeed)) { s.Charging = false; s.Rest = 0; s.Window = 0; }
                return;
            }
            if (chargeSpeed > 0 && p != null && s.Rest >= chargeRestMs)
            {
                s.Charging = true;
                s.Tx = p.X;
                s.Ty = p.Y;
                Interregnum.StepTo(host, time, s.Tx, s.Ty, chargeSpeed);
                return;
            }
            s.Rest += time.ElapsedMsDelta;
            s.Window -= time.ElapsedMsDelta;
            if (s.Window <= 0)
            {
                s.Window += 200;
                s.Hopping = p == null || host.DistTo(p) <= near;
                if (s.Hopping)
                {
                    for (int tries = 0; tries < 8; tries++)
                    {
                        int d = Interregnum.Rand.Next(8);
                        int dx = new[] { 1, 1, 0, -1, -1, -1, 0, 1 }[d], dy = new[] { 0, 1, 1, 1, 0, -1, -1, -1 }[d];
                        float tx = host.X + 0.6f * dx, ty = host.Y + 0.6f * dy;
                        if (!Machine.OnFloor(tx, ty)) continue;
                        s.Tx = tx;
                        s.Ty = ty;
                        s.HopSpeed = Math.Sqrt(dx * dx + dy * dy) * 0.6 * 5;
                        break;
                    }
                }
            }
            if (s.Hopping) Interregnum.StepTo(host, time, s.Tx, s.Ty, s.HopSpeed);
            else if (p != null && Machine.OnFloor(host.X + (p.X - host.X) * 0.1, host.Y + (p.Y - host.Y) * 0.1)) Interregnum.StepTo(host, time, p.X, p.Y, chaseSpeed);
        }
    }

    /// <summary>EUNorth2's petals round the middle: these spots, one every 200 ms, then the last 24 over and over, turned 98 degrees each time.</summary>
    internal class MachinePath : Behavior
    {
        private static readonly float[] Spots = { 0.00f, -7.00f, -1.51f, -6.83f, -2.97f, -7.23f, -4.47f, -7.44f, -5.97f, -7.36f, -7.42f, -6.94f, -8.70f, -6.13f, -9.65f, -4.97f,
            -10.15f, -3.55f, -10.15f, -2.02f, -9.65f, -0.59f, -8.74f, 0.61f, -7.52f, 1.53f, -6.12f, 2.09f, -4.63f, 2.32f, -3.12f, 2.23f,
            -1.74f, 1.88f, -1.03f, 1.59f, -0.63f, 1.36f, -0.37f, 1.35f, -0.03f, 1.58f, 0.59f, 1.94f, 1.58f, 2.22f, 2.90f, 2.18f,
            4.32f, 1.63f, 5.51f, 0.69f, 6.46f, -0.48f, 7.16f, -1.84f, 7.55f, -3.31f, 7.61f, -4.81f, 7.27f, -6.30f, 6.51f, -7.60f,
            5.34f, -8.58f, 3.93f, -9.10f, 2.40f, -9.11f, 0.96f, -8.62f, -0.26f, -7.73f, -1.20f, -6.53f, -1.80f, -5.14f, -2.08f, -3.67f,
            -2.05f, -2.16f, -1.80f, -0.93f, -1.56f, -0.27f, -1.41f, 0.09f, -1.49f, 0.35f, -1.80f, 0.71f, -2.23f, 1.36f, -2.56f, 2.42f,
            -2.54f, 3.81f, -2.01f, 5.23f, -1.13f, 6.46f, 0.00f, 7.47f, 1.32f, 8.23f, 2.76f, 8.69f, 4.25f, 8.81f, 5.75f, 8.51f,
            7.08f, 7.78f, 8.07f, 6.65f, 8.62f, 5.24f, 8.66f, 3.75f, 8.22f, 2.28f, 7.39f, 1.04f, 6.22f, 0.04f, 4.87f, -0.63f,
            3.40f, -0.99f, 1.89f, -1.04f, 0.80f, -0.89f, 0.19f, -0.72f, -0.14f, -0.64f, -0.39f, -0.79f, -0.76f, -1.17f, -1.45f, -1.67f,
            -2.53f, -2.06f, -3.99f, -2.09f, -5.42f, -1.62f, -6.68f, -0.80f, -7.74f, 0.25f, -8.58f, 1.50f, -9.13f, 2.91f, -9.33f, 4.40f,
            -9.11f, 5.91f, -8.44f, 7.25f, -7.36f, 8.30f, -5.96f, 8.91f, -4.43f, 9.02f, -2.98f, 8.65f, -1.69f, 7.88f, -0.64f, 6.78f,
            0.11f, 5.47f, 0.56f, 4.04f, 0.73f, 2.52f, 0.66f, 1.52f, 0.54f, 0.96f, 0.53f, 0.65f, 0.75f, 0.41f, 1.20f, 0.04f,
            1.77f, -0.68f, 2.22f, -1.81f, 2.29f, -3.31f, 1.85f, -4.77f, 1.08f, -6.07f, 0.05f, -7.19f, -1.17f, -8.08f, -2.55f, -8.68f,
            -4.03f, -8.93f, -5.53f, -8.74f, -6.91f, -8.08f, -7.97f, -6.98f, -8.58f, -5.60f, -8.71f, -4.09f, -8.36f, -2.62f, -7.61f, -1.29f,
            -6.54f, -0.22f, -5.26f, 0.57f, -3.84f, 1.08f, -2.36f, 1.30f, -1.54f, 1.30f, -1.04f, 1.22f, -0.77f, 1.27f, -0.54f, 1.56f,
            -0.15f, 2.08f };
        private const int LoopFrom = 96, LoopLength = 24;
        private const double LoopTurn = 98;

        public static int Count { get { return Spots.Length / 2; } }

        /// <summary>The path's spot i, from the middle.</summary>
        public static Position At(int i)
        {
            int n = Count;
            if (i < n) return new Position { X = Spots[2 * i], Y = Spots[2 * i + 1] };
            int j = LoopFrom + (i - n) % LoopLength, m = 1 + (i - n) / LoopLength;
            double a = LoopTurn * m * Math.PI / 180, x = Spots[2 * j], y = Spots[2 * j + 1];
            return new Position { X = (float)(x * Math.Cos(a) - y * Math.Sin(a)), Y = (float)(x * Math.Sin(a) + y * Math.Cos(a)) };
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.ElapsedMsDelta;
            state = ms;
            int i = ms / 200;
            Position a = At(i), b = At(i + 1);
            float f = ms % 200 / 200f;
            // a tick of 100 ms walks half the way to the next spot
            Interregnum.StepTo(host, time, Machine.Centre.X + a.X + (b.X - a.X) * f, Machine.Centre.Y + a.Y + (b.Y - a.Y) * f, 9);
        }
    }

    /// <summary>Australia whirling round the middle, in and out.</summary>
    internal class MachineSpin : Behavior
    {
        private readonly double mid, amp, degPerSec, speed;
        private readonly int periodMs, delayMs;

        private class S { public int Ms; public double Angle; public bool Started; }

        public MachineSpin(double mid, double amp, int periodMs, double degPerSec, double tilesPerSecond, int delayMs)
        {
            this.mid = mid;
            this.amp = amp;
            this.periodMs = periodMs;
            this.degPerSec = degPerSec;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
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
            if (s.Ms <= delayMs) return;
            if (!s.Started)
            {
                s.Started = true;
                s.Angle = Math.Atan2(host.Y - Machine.Centre.Y, host.X - Machine.Centre.X) * 180 / Math.PI;
            }
            s.Angle += degPerSec * time.ElapsedMsDelta / 1000.0;
            double r = mid + amp * Math.Sin(2 * Math.PI * (s.Ms - delayMs) / periodMs), a = s.Angle * Math.PI / 180;
            Interregnum.StepTo(host, time, (float)(Machine.Centre.X + r * Math.Cos(a)), (float)(Machine.Centre.Y + r * Math.Sin(a)), speed);
        }
    }

    /// <summary>Toward wherever `to` says each tick (given the ms since the state began).</summary>
    internal class MachineGoTo : Behavior
    {
        private readonly Func<Entity, int, Position?> to;
        private readonly double speed;

        public MachineGoTo(Func<Entity, int, Position?> to, double tilesPerSecond)
        {
            this.to = to;
            speed = tilesPerSecond;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.ElapsedMsDelta;
            state = ms;
            var p = to(host, ms);
            if (p.HasValue) Interregnum.StepTo(host, time, p.Value.X, p.Value.Y, speed);
        }
    }

    /// <summary>What comes out of a rift: 1 to 5 tiles off it, then a hop every 200 ms, each its own size, for ever.</summary>
    internal class MachineRiftWalk : Behavior
    {
        private static readonly float[] Hops = { 0.2f, 0.6f, 1.0f, 1.4f, 1.8f };

        private class S { public float Tx, Ty, Ox, Oy, Hop; public int Ms, Next; public bool Out; }

        private static int Dx(int dir) { return dir < 3 ? -1 : dir < 5 ? 0 : 1; }
        private static int Dy(int dir) { return new[] { -1, 0, 1, -1, 1, -1, 0, 1 }[dir]; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S { Hop = Hops[Interregnum.Rand.Next(Hops.Length)], Next = 200 };
            for (int tries = 0; tries < 8; tries++)
            {
                int dir = Interregnum.Rand.Next(8), d = 1 + Interregnum.Rand.Next(5);
                double len = Math.Sqrt(Dx(dir) * Dx(dir) + Dy(dir) * Dy(dir));
                s.Tx = (float)(host.X + Dx(dir) / len * d);
                s.Ty = (float)(host.Y + Dy(dir) / len * d);
                if (Machine.OnFloor(s.Tx, s.Ty)) break;
            }
            state = s;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms <= 200) return;
            if (!s.Out)
            {
                if (!Interregnum.StepTo(host, time, s.Tx, s.Ty, 5)) return;
                s.Out = true;
                s.Next = -1;
                s.Tx = host.X;
                s.Ty = host.Y;
                return;
            }
            if (s.Next < 0) s.Next = s.Ms;
            double speed = Math.Sqrt((s.Tx - s.Ox) * (s.Tx - s.Ox) + (s.Ty - s.Oy) * (s.Ty - s.Oy)) * 5;
            if (s.Ms < s.Next)
            {
                Interregnum.StepTo(host, time, s.Tx, s.Ty, speed);
                return;
            }
            s.Next += 200;
            s.Ox = s.Tx;
            s.Oy = s.Ty;
            for (int tries = 0; tries < 8; tries++)
            {
                int dir = Interregnum.Rand.Next(8);
                float tx = s.Ox + Dx(dir) * s.Hop, ty = s.Oy + Dy(dir) * s.Hop;
                if (!Machine.OnFloor(tx, ty)) continue;
                s.Tx = tx;
                s.Ty = ty;
                break;
            }
            Interregnum.StepTo(host, time, s.Tx, s.Ty, Math.Sqrt((s.Tx - s.Ox) * (s.Tx - s.Ox) + (s.Ty - s.Oy) * (s.Ty - s.Oy)) * 5);
        }
    }

    /// <summary>The Glitch's jumps: every periodMs it marks a spot 3 to 6 tiles from the nearest player, winks
    /// out and lands on it 0.9 s later in a ring of stars, then throws `spikes` boomerang spikes at them twice.</summary>
    internal class GlitchHop : Behavior
    {
        private const int Warn = 900, Leash = 13;
        private readonly int periodMs, stars, spikes;

        private sealed class S { public int Ms, Next; }

        public GlitchHop(int periodMs, int stars, int spikes)
        {
            this.periodMs = periodMs;
            this.stars = stars;
            this.spikes = spikes;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { Next = 400 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s) return;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms < s.Next) return;
            var p = host.GetNearestEntity(18, null);
            if (p == null) return;
            s.Next = s.Ms + periodMs;
            var at = Spot(host, p);
            Beach.Mark(host, at.X, at.Y, 1.6, Warn, 0xFFFF40E0);
            After(host, Warn - 300, t => Machine.Size(host, 30));
            After(host, Warn, t =>
            {
                host.Move(at.X, at.Y);
                Machine.Size(host, Glitch.FullSize);
                Interregnum.Volley(host, t, 1, stars, 360.0 / stars, Interregnum.Rand.NextDouble() * 360);
            });
            foreach (var ms in new[] { Warn + 350, Warn + 750 })
                After(host, ms, t =>
                {
                    var q = host.GetNearestEntity(18, null);
                    if (q != null) Interregnum.Volley(host, t, 0, spikes, 14, Interregnum.AngleTo(host, q) - 7 * (spikes - 1));
                });
        }

        private static Position Spot(Entity host, Entity p)
        {
            var home = host.SpawnPoint ?? new Position(host.X, host.Y);
            for (var tries = 0; tries < 24; tries++)
            {
                double a = Interregnum.Rand.NextDouble() * Math.PI * 2, d = 3 + Interregnum.Rand.NextDouble() * 3;
                float x = (float)(p.X + Math.Cos(a) * d), y = (float)(p.Y + Math.Sin(a) * d);
                if ((x - home.X) * (x - home.X) + (y - home.Y) * (y - home.Y) < Leash * Leash && host.World.IsPassable(x, y))
                    return new Position(x, y);
            }
            return home;
        }

        internal static void After(Entity host, int ms, Action<TickTime> act) =>
            host.World.StartNewTimer(ms, (w, t) =>
            {
                if (host.World == w && !host.Dead) act(t);
            });
    }

    /// <summary>Patches of nothing: every periodMs one under a player near and `more` round them, in rows once
    /// `rows` says so. A patch grows through its six pictures and then bursts.</summary>
    internal class GlitchPatches : Behavior
    {
        private const int Grow = 200, Pictures = 6;
        private const float Radius = 1.5f;
        private readonly int periodMs, more;
        private readonly bool rows;

        public GlitchPatches(int periodMs, int more, bool rows = false)
        {
            this.periodMs = periodMs;
            this.more = more;
            this.rows = rows;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = periodMs / 2;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var left = (state as int? ?? 0) - time.ElapsedMsDelta;
            state = left;
            if (left > 0) return;
            state = left + periodMs;
            var near = Beach.PlayersNear(host, 16).ToList();
            if (near.Count == 0) return;
            var p = near[Interregnum.Rand.Next(near.Count)];
            if (rows)
            {
                // a crack from The Glitch through them and on
                double a = Math.Atan2(p.Y - host.Y, p.X - host.X);
                for (var i = 1; i <= more + 1; i++)
                    Patch(host, host.X + Math.Cos(a) * i * 2.4, host.Y + Math.Sin(a) * i * 2.4);
                return;
            }
            Patch(host, p.X, p.Y);
            for (var i = 0; i < more; i++)
            {
                double a = Interregnum.Rand.NextDouble() * Math.PI * 2, d = 2.5 + Interregnum.Rand.NextDouble() * 3;
                Patch(host, p.X + Math.Cos(a) * d, p.Y + Math.Sin(a) * d);
            }
        }

        private static void Patch(Entity host, double x, double y)
        {
            var e = Interregnum.SpawnAt(host, "Glitch Spread", (float)x, (float)y);
            if (e == null) return;
            e.Look("SetAlt1");
            Machine.Size(e, 180);
            Beach.Mark(host, x, y, Radius, Grow * Pictures, 0xFFFF40E0);
            for (var i = 2; i <= Pictures; i++)
            {
                var n = i;
                host.World.StartNewTimer(Grow * (i - 1), (w, t) =>
                {
                    if (!e.Dead) e.Look("SetAlt" + n);
                });
            }
            host.World.StartNewTimer(Grow * Pictures, (w, t) =>
            {
                if (!host.Dead && host.World == w)
                    Interregnum.Blast(host, new Position((float)x, (float)y), Radius, 90, ConditionEffectIndex.Nothing, 0, 0xFF40E0);
                if (!e.Dead) w.LeaveWorld(e);
            });
        }
    }

    /// <summary>What The Glitch says and how it comes and goes.</summary>
    internal class Glitch : Behavior
    {
        public const string Id = "The Glitch";
        public const int FullSize = 160;

        internal static readonly string[] Lines =
        {
            "404: REALM NOT FOUND", "#REF!", "y0u ar3 n0t supp0sed t0 b3 h3re", "undefined is not a hero", "Segmentation fault (sword dumped)",
            "HAVE YOU TRIED TURNING ORYX OFF AND ON AGAIN?", "divide by zer0", "Task failed successfully.", "NaN / NaN HP"
        };

        internal static void Babble(Entity host) => Interregnum.Say(host, Lines[Interregnum.Rand.Next(Lines.Length)]);

        /// <summary>It leaves a corpse that throws its pictures about, harmless.</summary>
        public override void OnDeath(Entity host, ref TickTime time)
        {
            var e = Interregnum.SpawnAt(host, "Glitch Corpse", host.X, host.Y);
            if (e == null) return;
            for (var k = 0; k < 5; k++)
            {
                var n = k;
                host.World.StartNewTimer(200 + 300 * k, (w, t) =>
                {
                    if (!e.Dead) Interregnum.Volley(e, t, 2, 12, 30, 15 * n);
                });
            }
            host.World.StartNewTimer(6000, (w, t) =>
            {
                if (!e.Dead) w.LeaveWorld(e);
            });
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}
