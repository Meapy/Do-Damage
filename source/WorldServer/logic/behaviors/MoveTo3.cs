using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    internal class MoveTo3 : CycleBehavior
    {
        private readonly float baseX;
        private readonly float baseY;
        private readonly bool instant;
        private readonly bool isMapPosition;
        private readonly float speed;
        private readonly int warnMs;
        private readonly uint warnColor;

        private sealed class Goal
        {
            public float X, Y;
            public int Warn;
        }

        public MoveTo3(float X, float Y, double speed = 2, bool isMapPosition = false, bool instant = false,
            int warnMs = 0, uint warnColor = 0xFFFFFFFF)
        {
            this.isMapPosition = isMapPosition;
            this.speed = (float)speed;
            this.instant = instant;
            this.warnMs = warnMs;
            this.warnColor = warnColor;

            baseX = X;
            baseY = Y;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var goal = isMapPosition ? new Goal { X = baseX, Y = baseY } : new Goal { X = baseX + host.X, Y = baseY + host.Y };
            state = goal;

            if (!instant)
                return;
            // a jump with a warning: where it will appear is marked on the ground first
            // (Strike.Arrival), and it goes there once the mark has filled
            if (warnMs > 0)
            {
                Strike.Arrival(host, new Position(goal.X, goal.Y), warnMs, warnColor);
                goal.Warn = warnMs;
                return;
            }
            host.Move(goal.X, goal.Y);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (instant)
            {
                if (state is Goal { Warn: > 0 } jump && (jump.Warn -= time.ElapsedMsDelta) <= 0)
                    host.Move(jump.X, jump.Y);
                return;
            }

            if (state is Goal goal)
            {
                if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                    return;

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
