using Shared.resources;
using WorldServer.core;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The ring a trap lies in, `radius` tiles out, every half second: what a planted thing does reaches
    // that far. The Lifebringing Lotus.
    internal class AllyRing : Behavior
    {
        private readonly float _radius;
        private readonly uint _color;

        public AllyRing(float radius, uint color)
        {
            _radius = radius;
            _color = color;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                host.World.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Trap,
                    Color = new ARGB(_color),
                    TargetObjectId = host.Id,
                    Pos1 = new Position() { X = _radius }
                }, host);
                cool = 500;
            }
            state = cool;
        }
    }
}
