using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Runs from corner to corner of a square `half` tiles either side of `anchor` (the nearest
    // within 30 tiles: a room's centre marker or its boss), starting at the nearest corner and then
    // to one of the other three at random each time it gets there.
    // speed: 1 is 5 tiles a second, as Follow's and MoveTo's.
    // Ported from Exalted Sanctum (AGPL-3.0).
    internal class CornerHop : CycleBehavior
    {
        private readonly float speed, half;
        private readonly ushort anchor;

        private sealed class HopState
        {
            public int Corner = -1;
        }

        public CornerHop(double speed, double half, string anchor)
        {
            this.speed = (float)speed;
            this.half = (float)half;
            this.anchor = GetObjType(anchor);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new HopState();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not HopState s)
                state = s = new HopState();
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var a = host.GetNearestEntity(30, anchor);
            if (a == null)
                return;

            if (s.Corner < 0)
            {
                var best = double.MaxValue;
                for (var c = 0; c < 4; c++)
                {
                    var d = Dist(host, a, c);
                    if (d < best)
                        (best, s.Corner) = (d, c);
                }
            }

            float tx = CornerX(a, s.Corner), ty = CornerY(a, s.Corner);
            float dx = tx - host.X, dy = ty - host.Y, dist = MathF.Sqrt(dx * dx + dy * dy);
            var step = host.GetSpeed(speed) * time.BehaviourTickTime;
            if (dist <= step)
            {
                host.ValidateAndMove(tx, ty);
                s.Corner = (s.Corner + 1 + Random.Next(3)) % 4;
            }
            else
                host.ValidateAndMove(host.X + dx / dist * step, host.Y + dy / dist * step);
            Status = CycleStatus.InProgress;
        }

        private float CornerX(Entity a, int c) => a.X + (c == 1 || c == 2 ? half : -half);
        private float CornerY(Entity a, int c) => a.Y + (c >= 2 ? half : -half);

        private double Dist(Entity host, Entity a, int c)
        {
            double tx = CornerX(a, c), ty = CornerY(a, c);
            return (host.X - tx) * (host.X - tx) + (host.Y - ty) * (host.Y - ty);
        }
    }
}
