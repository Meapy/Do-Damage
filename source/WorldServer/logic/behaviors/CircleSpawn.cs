using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Circles the monster's spawn point at `radius` tiles, moving out or in to the ring first: a
    // boss pacing round its own room. speed: 1 is 5 tiles a second, as Follow's.
    internal class CircleSpawn : CycleBehavior
    {
        private readonly float speed, radius;
        private readonly int direction;

        public CircleSpawn(double speed, double radius, bool clockwise = true)
        {
            this.speed = (float)speed;
            this.radius = (float)radius;
            direction = clockwise ? 1 : -1;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed) || host.SpawnPoint == null)
                return;
            var home = host.SpawnPoint.Value;
            var step = host.GetSpeed(speed) * time.BehaviourTickTime;
            double dx = host.X - home.X, dy = host.Y - home.Y;
            var r = Math.Sqrt(dx * dx + dy * dy);
            var a = r < 0.01 ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(dy, dx);
            // the point a step further round the ring, at the ring's radius
            a += direction * step / Math.Max(radius, 1);
            var tx = home.X + Math.Cos(a) * radius;
            var ty = home.Y + Math.Sin(a) * radius;
            double mx = tx - host.X, my = ty - host.Y, m = Math.Sqrt(mx * mx + my * my);
            if (m <= step)
                host.ValidateAndMove((float)tx, (float)ty);
            else
                host.ValidateAndMove(host.X + (float)(mx / m * step), host.Y + (float)(my / m * step));
            Status = CycleStatus.InProgress;
        }
    }
}
