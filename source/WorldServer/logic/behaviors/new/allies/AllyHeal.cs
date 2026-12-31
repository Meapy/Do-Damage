using System.Collections.Generic;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // An ally's heals: `times` of them, the first at once and the rest a cooldown apart, each `amount`
    // health to the `most` most hurt players within radius, raised by the Wisdom of the player who
    // summoned it and credited to them (Player.HealAround). Counted, not left to when the ally goes, so
    // a slow tick neither adds one nor loses one. The Tome of the Mushroom Tribes' Healing Mushroom.
    internal class AllyHeal : Behavior
    {
        private readonly float _radius;
        private readonly int _amount;
        private readonly int _most;
        private readonly int _times;
        private readonly Cooldown _coolDown;

        public AllyHeal(float radius, int amount, int most, int times, Cooldown coolDown)
        {
            _radius = radius;
            _amount = amount;
            _most = most;
            _times = times;
            _coolDown = coolDown.Normalize(1000);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = (0, _times);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var (cool, left) = ((int, int))state;
            if (left <= 0)
                return;
            cool -= time.ElapsedMsDelta;
            if (cool <= 0)
            {
                host.World.Players.GetValueOrDefault(host.AllyOwnerId)?.HealAround(host, _radius, _amount, _most);
                cool = _coolDown.Next(Random);
                left--;
            }
            state = (cool, left);
        }
    }
}
