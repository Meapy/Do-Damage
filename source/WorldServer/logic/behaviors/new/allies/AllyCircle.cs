using System;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // An ally circling the spot where it appeared, `radius` tiles out at `degreesPerSecond`, starting
    // at its SavedAngle (ObjectToss spreads several round the circle) or startDegrees; at no speed it
    // stands there. The Trap of the Vile Spirit's ghost ships, the Tyrant's Toxin's cluster bombs.
    internal class AllyCircle : Behavior
    {
        private readonly float _radius;
        private readonly float _speed;
        private readonly float _start;

        public AllyCircle(double radius, double degreesPerSecond, double startDegrees = 0)
        {
            _radius = (float)radius;
            _speed = (float)(degreesPerSecond * Math.PI / 180);
            _start = (float)(startDegrees * Math.PI / 180);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = null;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var centre = host.SpawnPoint.Value;
            var angle = state as float? ?? host.SavedAngle ?? _start;
            angle += _speed * time.ElapsedMsDelta / 1000f;
            state = angle;
            host.Move(centre.X + MathF.Cos(angle) * _radius, centre.Y + MathF.Sin(angle) * _radius);
        }
    }
}
