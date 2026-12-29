using System;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // After Exalted Sanctum's (AGPL-3.0, as this repository): every `coolDown`, heals each hurt
    // monster within `range` by `amount`
    // (or as often by `orAmount`, when given), but not itself or its own kind.
    internal class HealOthers : Behavior
    {
        private readonly double _range;
        private readonly int _amount, _orAmount;
        private readonly Cooldown _coolDown;

        public HealOthers(double range, int amount, Cooldown coolDown, int orAmount = 0)
        {
            _range = range;
            _amount = amount;
            _orAmount = orAmount;
            _coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown.Next(Random);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool += _coolDown.Next(Random);
                if (host.World != null && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
                    foreach (var e in host.World.Enemies.Values)
                    {
                        if (e == host || e.Dead || e.ObjectType == host.ObjectType || e.Health >= e.MaxHealth || e.MaxHealth <= 0 || e.DistTo(host) >= _range)
                            continue;
                        var healed = Math.Min(_orAmount > 0 && Random.Next(2) == 0 ? _orAmount : _amount, e.MaxHealth - e.Health);
                        e.Health += healed;
                        host.World.BroadcastIfVisible(new ShowEffect
                        {
                            EffectType = EffectType.Trail,
                            TargetObjectId = host.Id,
                            Pos1 = new Position(e.X, e.Y),
                            Color = new ARGB(0xffffffff)
                        }, host);
                        host.World.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Potion, TargetObjectId = e.Id, Color = new ARGB(0xffffffff) }, e);
                        host.World.BroadcastIfVisible(new Notification { ObjectId = e.Id, Message = "+" + healed, Color = new ARGB(0xff00ff00) }, e);
                    }
            }
            state = cool;
        }
    }
}
