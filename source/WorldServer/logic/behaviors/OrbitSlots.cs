using System;
using Shared.resources;
using System.Collections.Generic;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Minions of one kind sharing a ring round `target` (the nearest within `acquireRange`; with no
    // target, the monster that spawned them, so they follow an Empowered form as well): each
    // takes the first free of `slots` places, evenly spaced, and the ring turns as one, so they stay
    // spread out however many there are, where Orbit lets them bunch up. The ring keeps up with its
    // centre at `speed`, opens or closes to `radius` and turns at that speed along its rim. A minion
    // keeps its slot until it dies; one past the last slot shares the last.
    // speed: 1 is 5 tiles a second, as Follow's and MoveTo's.
    // Ported from Exalted Sanctum (AGPL-3.0), where Malphas's protectors circle him this way.
    internal class OrbitSlots : CycleBehavior
    {
        private const string SlotKey = "OrbitSlots.slot";
        private const double RadialShare = 0.6;

        private readonly float speed, radius, acquireRange;
        private readonly int slots;
        private readonly ushort? target;
        private readonly bool reverse;
        private readonly string ringKey;

        // one per centre and kind of minion, kept in the centre's StateStorage: when it last moved,
        // its turn, its middle and its radius
        private sealed class Ring
        {
            public long Tick;
            public double Angle, X, Y, Radius;
        }

        public OrbitSlots(double speed, double radius, int slots, string target = null, double acquireRange = 40, bool reverse = false)
        {
            this.speed = (float)speed;
            this.radius = (float)radius;
            this.slots = Math.Max(1, slots);
            this.acquireRange = (float)acquireRange;
            this.target = target != null ? GetObjType(target) : null;
            this.reverse = reverse;
            ringKey = "OrbitSlots.ring:" + (target ?? "parent");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var centre = target != null ? host.GetNearestEntity(acquireRange, target.Value) : Parent(host);
            if (centre == null)
                return;

            var slot = Slot(host, centre);
            var ring = RingOf(host, centre, time);
            var angle = ring.Angle + (reverse ? -1 : 1) * 2 * Math.PI * slot / slots;
            var x = (float)(ring.X + Math.Cos(angle) * ring.Radius);
            var y = (float)(ring.Y + Math.Sin(angle) * ring.Radius);
            if (x != host.X || y != host.Y)
                host.ValidateAndMove(x, y);
            Status = CycleStatus.InProgress;
        }

        private static Entity Parent(Entity host) =>
            host is Enemy e && e.ParentEntity is Enemy p && !p.Dead && p.World == host.World ? p : null;

        private int Slot(Entity host, Entity centre)
        {
            if (host.StateStorage.TryGetValue(SlotKey, out var held))
                return (int)held % slots;
            var taken = new HashSet<int>();
            foreach (var e in host.World.Enemies.Values)
            {
                if (e == host || e.ObjectType != host.ObjectType || e.Dead || !e.StateStorage.TryGetValue(SlotKey, out held))
                    continue;
                float dx = e.X - centre.X, dy = e.Y - centre.Y;
                if (dx * dx + dy * dy <= acquireRange * acquireRange)
                    taken.Add((int)held);
            }
            var slot = 0;
            while (slot < slots - 1 && taken.Contains(slot))
                slot++;
            host.StateStorage[SlotKey] = slot;
            return slot;
        }

        private Ring RingOf(Entity host, Entity centre, TickTime time)
        {
            if (!centre.StateStorage.TryGetValue(ringKey, out var o) || o is not Ring ring)
            {
                double dx = host.X - centre.X, dy = host.Y - centre.Y;
                ring = new Ring
                {
                    Tick = time.TickCount,
                    Angle = dx == 0 && dy == 0 ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(dy, dx),
                    X = centre.X,
                    Y = centre.Y,
                    Radius = Math.Sqrt(dx * dx + dy * dy),
                };
                centre.StateStorage[ringKey] = ring;
                return ring;
            }
            // the first of the minions to tick moves the ring for them all
            if (ring.Tick == time.TickCount)
                return ring;
            ring.Tick = time.TickCount;
            double step = host.GetSpeed(speed) * time.BehaviourTickTime;
            ring.Angle += (reverse ? -1 : 1) * step / radius;
            double mx = centre.X - ring.X, my = centre.Y - ring.Y, m = Math.Sqrt(mx * mx + my * my);
            if (m <= step)
                (ring.X, ring.Y) = (centre.X, centre.Y);
            else
                (ring.X, ring.Y) = (ring.X + mx / m * step, ring.Y + my / m * step);
            var open = RadialShare * step;
            ring.Radius = ring.Radius < radius ? Math.Min(radius, ring.Radius + open) : Math.Max(radius, ring.Radius - open);
            return ring;
        }
    }
}
