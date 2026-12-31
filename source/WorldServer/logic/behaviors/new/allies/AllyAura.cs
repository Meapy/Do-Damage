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
    // An ally's hold on the enemies round it: at once and then every cooldown, each within radius gets a
    // condition for durationMs (what's immune to it stays free). A color draws the ring it reaches to.
    // The Orb of Aether's rift. (ConditionAura is the same for players.)
    internal class AllyAura : Behavior
    {
        private readonly float _radius;
        private readonly ConditionEffectIndex _effect;
        private readonly int _duration;
        private readonly Cooldown _coolDown;
        private readonly uint _color;

        public AllyAura(float radius, ConditionEffectIndex effect, int durationMs, Cooldown coolDown, uint color = 0)
        {
            _radius = radius;
            _effect = effect;
            _duration = durationMs;
            _coolDown = coolDown.Normalize(500);
            _color = color;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                host.World.AOE(host.Position, _radius, false, e =>
                {
                    if (AllyTargets.Hostile(e))
                        e.ApplyConditionEffect(_effect, _duration);
                });
                if (_color != 0)
                    host.World.BroadcastIfVisible(new ShowEffect()
                    {
                        EffectType = EffectType.AreaBlast,
                        TargetObjectId = host.Id,
                        Color = new ARGB(_color),
                        Pos1 = new Position() { X = _radius }
                    }, host);
                cool = _coolDown.Next(Random);
            }
            state = cool;
        }
    }
}
