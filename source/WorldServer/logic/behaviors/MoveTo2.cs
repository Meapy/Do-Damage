using System;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    public class MoveTo2 : Behavior
    {
        private readonly float baseX;
        private readonly float baseY;
        private readonly bool instant;
        private readonly bool isMapPosition;
        private readonly float speed;

        private sealed class Goal
        {
            public float X, Y;
        }

        public MoveTo2(float X, float Y, double speed = 2, bool isMapPosition = false, bool instant = false)
        {
            this.isMapPosition = isMapPosition;
            this.speed = (float)speed;
            this.instant = instant;

            baseX = X;
            baseY = Y;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var goal = isMapPosition ? new Goal { X = baseX, Y = baseY } : new Goal { X = baseX + host.X, Y = baseY + host.Y };
            state = goal;

            if (instant)
                host.Move(goal.X, goal.Y);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (instant)
                return;

            if (state is Goal goal)
            {
                var spd = host.GetSpeed(speed) * time.BehaviourTickTime;

                if (Math.Abs(goal.X - host.X) > 0.5 || Math.Abs(goal.Y - host.Y) > 0.5)
                {
                    var vect = new Vector2(goal.X, goal.Y) - new Vector2(host.X, host.Y);
                    vect.Normalize();
                    vect *= spd;

                    host.Move(host.X + vect.X, host.Y + vect.Y);
                }
            }
        }
    }
}
