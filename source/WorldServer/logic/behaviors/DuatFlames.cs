using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // Kheperu's two flames let loose, Djet's (cyan) and Neheh's (lime): he brings them out of
    // himself and moves them, round and round the dais's middle, Djet's one way and Neheh's the
    // other, so they cross twice each time round. He moves them himself (as the Many Forms' forms)
    // because a monster's own movement doesn't work on the dais (its floor is a level above the
    // map's ground): flames that walked by themselves stayed where they came out, inside him.
    internal sealed class FlamePair
    {
        public const string DjetId = "Flame of Djet", NehehId = "Flame of Neheh";
        // their own shots (tools/build_duat.py): Djet's 0 a slow shard (it slows), 1 a shard
        // hanging (harmless, an arrow); Neheh's 0 a flame (it sickens, through armour), 1 a
        // shorter one
        public const int Shard = 0, Hanging = 1, Flame = 0, Spark = 1;
        // how fast they move out (or in) to the circle they're given, tiles a second
        private const float Speed = 4f;

        public Entity Djet, Neheh;
        private readonly double _base;
        private double _a;
        private float _r;

        private FlamePair(double angle) => _base = angle;

        /// <summary>Both flames out of `k`, where he stands.</summary>
        public static FlamePair Loose(Entity k)
        {
            var world = k.World;
            var pair = new FlamePair(Random.Shared.NextDouble() * Math.PI * 2);
            if (world == null)
                return pair;
            pair.Djet = world.CreateNewEntity(DjetId, k.X, k.Y, k.Z);
            pair.Neheh = world.CreateNewEntity(NehehId, k.X, k.Y, k.Z);
            pair._r = 0;
            DuatUtil.Flash(k, DuatUtil.Cyan);
            DuatUtil.Blast(world, k, 4, DuatUtil.Lime);
            return pair;
        }

        public bool Out => Djet?.World != null || Neheh?.World != null;

        /// <summary>Round (cx, cy) at `radius` (moving out or in to it), `turn` radians a second,
        /// Djet's clockwise and Neheh's the other way. True as they cross.</summary>
        public bool Circle(float cx, float cy, float radius, double turn, int dt)
        {
            var before = Math.Sin(_a);
            _a += turn * dt / 1000;
            var step = Speed * dt / 1000f;
            _r = _r < radius ? Math.Min(radius, _r + step) : Math.Max(radius, _r - step);
            Place(Djet, cx, cy, _base + _a);
            Place(Neheh, cx, cy, _base - _a);
            var after = Math.Sin(_a);
            return before != 0 && Math.Sign(before) != Math.Sign(after);
        }

        private void Place(Entity f, float cx, float cy, double a)
        {
            if (f?.World != null)
                f.Move(cx + (float)Math.Cos(a) * _r, cy + (float)Math.Sin(a) * _r);
        }

        /// <summary>Where they cross: a flash, and a ring of each's shots, `shots` round.</summary>
        public void Burst(World world, int shots)
        {
            var inc = Math.PI * 2 / shots;
            if (Djet?.World == world)
            {
                DuatUtil.Blast(world, Djet, 3, DuatUtil.Cyan);
                Strike.FireFrom(Djet, Djet.X, Djet.Y, Shard, 0, shots, inc);
            }
            if (Neheh?.World == world)
            {
                DuatUtil.Blast(world, Neheh, 3, DuatUtil.Lime);
                Strike.FireFrom(Neheh, Neheh.X, Neheh.Y, Spark, inc / 2, shots, inc);
            }
        }

        /// <summary>Back into `k`, and gone.</summary>
        public void Gone(Entity k)
        {
            foreach (var f in new[] { Djet, Neheh })
            {
                var world = f?.World;
                if (world == null)
                    continue;
                Strike.Glide(f, new Position(k.X, k.Y), 700, () =>
                {
                    if (f.World == world)
                        world.LeaveWorld(f);
                });
            }
            Djet = Neheh = null;
        }

        // the nearest of `players` to `from`, or null
        public static Player Nearest(Entity from, List<Player> players) =>
            players.OrderBy(p => (p.X - from.X) * (p.X - from.X) + (p.Y - from.Y) * (p.Y - from.Y)).FirstOrDefault();
    }

    // The Two Flames (one of his boss phases): his flames out of him, circling the dais's middle
    // Radius out, opposite ways. Djet's hangs shards round itself as it goes (harmless arrows
    // showing the way each will fly) and every PulseMs sets them all flying at once, and sends out
    // slow rings of shards; Neheh's turns a spiral of its flames round itself and throws fans at
    // the nearest. Where they cross, both burst into rings. From halfway to the round's mark they
    // go faster, their circle breathing in and out, Djet hanging three at a time and Neheh's spiral
    // four-armed. He fires on through it all (the behaviours beside it).
    internal class TwoFlames : Behavior
    {
        private const float Radius = 7f, Breathe = 2.5f;
        private const double Turn = 0.5, LateTurn = 0.8, BreatheTurn = 0.9;
        private const int OutMs = 1500;
        // Djet: shards hung every HangEvery, Hang at a time, between HangMin and HangMax from it
        // (put there again every RefreshMs, as they last 0.7 s), set flying every PulseMs; a ring
        // of RingShots every RingEvery
        private const int HangEvery = 1100, PulseMs = 4500, RefreshMs = 650, RingEvery = 2600, LateRingEvery = 2000, RingShots = 10;
        private const float HangMin = 1.5f, HangMax = 4.5f;
        // Neheh: a spiral of Arms every SpinEvery, turning SpinStep; a fan of FanShots at the
        // nearest every FanEvery
        private const int SpinEvery = 280, FanEvery = 1800, LateFanEvery = 1400, FanShots = 5, CrossShots = 12;
        private const double SpinStep = 17 * Math.PI / 180, FanInc = 11 * Math.PI / 180;

        private class S
        {
            public FlamePair Pair;
            public int Ms, HangCool = 600, PulseCool = PulseMs, RefreshCool, RingCool = 1800, SpinCool, FanCool = 1200;
            public double Spin;
            public bool Late;
            public readonly List<(float X, float Y, double A)> Hang = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = host.World == null ? null : new S { Pair = FlamePair.Loose(host) };

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                s.Pair?.Gone(host);
            state = null;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || host is not Enemy k)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            var until = DuatRun.Of(world).Until;
            if (!s.Late && until > 0 && k.Health <= k.MaxHealth * (until + DuatConductor.BossShare / 2))
            {
                s.Late = true;
                DuatUtil.Say(world, host, DuatUtil.Kheperu, "Burn brighter, my flames. Faster.");
            }
            var radius = s.Late ? Radius + Breathe * (float)Math.Sin(s.Ms / 1000.0 * BreatheTurn) : Radius;
            var crossed = s.Pair.Circle(DuatLayout.CentreX, DuatLayout.CentreY, radius, s.Late ? LateTurn : Turn, dt);
            // a moment for them to come out of him
            if (s.Ms < OutMs)
                return;
            var on = DuatUtil.Living(world).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
            if (s.Pair.Djet is { } djet && djet.World == world)
                Djet(world, djet, s, dt);
            if (s.Pair.Neheh is { } neheh && neheh.World == world)
                Neheh(neheh, s, on, dt);
            if (crossed)
                s.Pair.Burst(world, CrossShots);
        }

        private static void Djet(World world, Entity d, S s, int dt)
        {
            if ((s.HangCool -= dt) <= 0)
            {
                s.HangCool = HangEvery;
                var b = Random.NextDouble() * Math.PI * 2;
                var n = s.Late ? 3 : 2;
                for (var i = 0; i < n; i++)
                {
                    var a = b + i * Math.PI * 2 / n;
                    var r = HangMin + (float)Random.NextDouble() * (HangMax - HangMin);
                    var (x, y) = (d.X + (float)Math.Cos(a) * r, d.Y + (float)Math.Sin(a) * r);
                    s.Hang.Add((x, y, a));
                    Strike.FireFrom(d, x, y, FlamePair.Hanging, a);
                }
            }
            if ((s.RefreshCool -= dt) <= 0)
            {
                s.RefreshCool = RefreshMs;
                foreach (var (x, y, a) in s.Hang)
                    Strike.FireFrom(d, x, y, FlamePair.Hanging, a);
            }
            if ((s.PulseCool -= dt) <= 0)
            {
                s.PulseCool = PulseMs;
                foreach (var (x, y, a) in s.Hang)
                    Strike.FireFrom(d, x, y, FlamePair.Shard, a);
                s.Hang.Clear();
                DuatUtil.Blast(world, d, 6, DuatUtil.Lime);
            }
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = s.Late ? LateRingEvery : RingEvery;
                Strike.FireFrom(d, d.X, d.Y, FlamePair.Shard, s.Spin * 0.5, RingShots, Math.PI * 2 / RingShots);
            }
        }

        private static void Neheh(Entity n, S s, List<Player> on, int dt)
        {
            if ((s.SpinCool -= dt) <= 0)
            {
                s.SpinCool = SpinEvery;
                s.Spin += SpinStep;
                var arms = s.Late ? 4 : 3;
                Strike.FireFrom(n, n.X, n.Y, FlamePair.Flame, s.Spin, arms, Math.PI * 2 / arms);
            }
            if ((s.FanCool -= dt) <= 0 && FlamePair.Nearest(n, on) is { } t)
            {
                s.FanCool = s.Late ? LateFanEvery : FanEvery;
                Strike.FireFrom(n, n.X, n.Y, FlamePair.Spark, Math.Atan2(t.Y - n.Y, t.X - n.X), FanShots, FanInc);
            }
        }
    }
}
