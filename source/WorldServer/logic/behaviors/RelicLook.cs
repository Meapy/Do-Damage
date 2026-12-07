using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // Shows one of the Rust client's looks (ShowEffect 41, `relic::look` there) on the host as
    // its state starts: `radius` tiles round it, taking `ms`, shaking the screen with it if
    // `shake`; `detail` goes in its ObjectType, meaning what the look says (for 109 and 110,
    // Kheperu's end, how wide the host's sprite is in pixels). Older clients draw nothing for the
    // look, so pair it with what they do draw (a Flash).
    internal class RelicLook : Behavior
    {
        private readonly int _look;
        private readonly float _radius;
        private readonly int _ms;
        private readonly uint _color;
        private readonly bool _shake;
        private readonly ushort _detail;

        public RelicLook(int look, double radius, int ms, uint color = 0xFFFFFFFF, ushort detail = 0, bool shake = false)
        {
            _shake = shake;
            _detail = detail;
            _look = look;
            _radius = (float)radius;
            _ms = ms;
            _color = color;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var at = new Position(host.X, host.Y);
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(_radius, _look),
                Color = new ARGB(_color),
                Duration = _ms,
                ObjectType = _detail,
                SourceId = host.Id,
            }, ref at);
            if (_shake)
                host.World?.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}
