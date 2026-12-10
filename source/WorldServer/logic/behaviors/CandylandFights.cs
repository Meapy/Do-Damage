using System;
using Shared.resources;
using WorldServer.utils;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

// The Candyland Hunting Grounds' behaviours, from Exalted Sanctum's logic/behaviors/Candyland.cs
// (AGPL-3.0, as this repository). The world (CandylandWorld) does the rest.
namespace WorldServer.logic.behaviors
{
    // tells the Candyland a monster died: kin bring bosses, bosses bring the Cupcake
    internal class CandylandKill : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time) => (host.World as CandylandWorld)?.Killed(host);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a shot (or `count`, `gap` degrees apart) at the nearest player within `radius` every
    // `coolDown` ms, aimed off by a normal spread of `sigma` degrees: the Unicorns' wobbling horns
    internal class CandyWobble : Behavior
    {
        private readonly int index, count, coolDown;
        private readonly double radius, sigma, gap;

        public CandyWobble(int projectileIndex, double radius, double sigma, int coolDown, int count = 1, double gap = 0)
        {
            index = projectileIndex;
            this.radius = radius;
            this.sigma = sigma;
            this.coolDown = coolDown;
            this.count = count;
            this.gap = gap;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0 && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                var p = host.GetNearestEntity(radius, null);
                if (p != null)
                {
                    double u = 1 - Random.NextDouble(), v = Random.NextDouble();
                    var off = sigma * Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v);
                    var aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                    FightShots.Fire(host, index, aim + off, count, gap);
                    cool += coolDown;
                    if (cool <= 0)
                        cool = coolDown;
                }
                else
                    cool = 0;
            }
            state = cool;
        }
    }

    // `arms` arms of `count` shots round the host, the first at the nearest player, projectile
    // `idOn` on the arms and `idBetween` halfway between them: the Cupcake's
    internal class CandyArms : Behavior
    {
        private readonly int idOn, idBetween, arms, count, coolDown, first;
        private readonly double gap, radius;

        public CandyArms(int idOn, int idBetween, int arms, int count, double gap, double radius, int coolDown, int firstMs)
        {
            this.idOn = idOn;
            this.idBetween = idBetween;
            this.arms = arms;
            this.count = count;
            this.gap = gap;
            this.radius = radius;
            this.coolDown = coolDown;
            first = firstMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = first;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0 && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                var p = host.GetNearestEntity(radius, null);
                if (p != null)
                {
                    double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, step = 360.0 / arms;
                    for (var i = 0; i < arms; i++)
                    {
                        FightShots.Fire(host, idOn, aim + step * i, count, gap);
                        FightShots.Fire(host, idBetween, aim + step * i + step / 2, count, gap);
                    }
                    cool += coolDown;
                    if (cool <= 0)
                        cool = coolDown;
                }
                else
                    cool = 0;
            }
            state = cool;
        }
    }

    // keeps one `child` by it: when it's gone, another comes `minMs` to `maxMs` later (the Spoiled
    // Creampuff's Big Creampuff)
    internal class CandyKeepOne : Behavior
    {
        private readonly string child;
        private readonly int min, max;

        private sealed class Keep
        {
            public Entity Child;
            public int Left = -1;
        }

        public CandyKeepOne(string child, int minMs, int maxMs)
        {
            this.child = child;
            min = minMs;
            max = maxMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Keep();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Keep k || host.World == null)
                return;
            if (!FightShots.Gone(k.Child))
                return;
            k.Child = null;
            if (k.Left < 0)
                k.Left = min + Random.Next(max - min + 1);
            k.Left -= time.ElapsedMsDelta;
            if (k.Left > 0)
                return;
            k.Left = -1;
            k.Child = FightShots.Add(host, child, host.X, host.Y);
        }
    }
}

namespace WorldServer.logic.transitions
{
    // a called boss may fight once the Candyland says so (6.2 s after the call), or 6.2 s after it
    // came anywhere else
    internal class CandyArrival : Transition
    {
        public CandyArrival(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World is CandylandWorld world && world.FightAt(host) is var at && at >= 0)
                return world.Clock >= at;
            var left = (state as int? ?? CandylandWorld.CallToFightMs) - time.ElapsedMsDelta;
            state = left;
            return left <= 0;
        }
    }

    // after a random stretch of `minMs` to `maxMs` (in whole ticks of 200 ms)
    internal class CandyRun : Transition
    {
        private readonly int min, max;

        public CandyRun(int minMs, int maxMs, string targetState) : base(targetState)
        {
            min = minMs;
            max = maxMs;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            const int tick = CandylandWorld.TickMs;
            var left = state == null ? (min / tick + Random.Next((max - min) / tick + 1)) * tick : (int)state - time.ElapsedMsDelta;
            if (left <= 0)
            {
                state = null;
                return true;
            }
            state = left;
            return false;
        }
    }
}
