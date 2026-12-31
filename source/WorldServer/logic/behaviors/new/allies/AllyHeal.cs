using System.Collections.Generic;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // An ally's heals: `times` of them, the first at once and the rest a cooldown apart, each `amount`
    // health to the `most` most hurt players within radius, credited to the player who summoned it and,
    // but for wisdom: false, raised by their Wisdom (Player.HealAround). Counted, not left to when the
    // ally goes, so a slow tick neither adds one nor loses one. The Tome of the Mushroom Tribes' Healing
    // Mushroom, the Perennial Cranium's flower.
    internal class AllyHeal : Behavior
    {
        private readonly float _radius;
        private readonly int _amount;
        private readonly int _most;
        private readonly int _times;
        private readonly bool _wisdom;
        private readonly bool _ring;
        private readonly Cooldown _coolDown;

        public AllyHeal(float radius, int amount, int most, int times, Cooldown coolDown, bool wisdom = true, bool ring = true)
        {
            _radius = radius;
            _amount = amount;
            _most = most;
            _times = times;
            _wisdom = wisdom;
            _ring = ring;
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
                host.World.Players.GetValueOrDefault(host.AllyOwnerId)?.HealAround(host, _radius, _amount, _most, _wisdom, _ring);
                cool = _coolDown.Next(Random);
                left--;
            }
            state = (cool, left);
        }
    }
}
