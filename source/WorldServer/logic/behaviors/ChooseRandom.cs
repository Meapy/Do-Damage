using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // After Exalted Sanctum's (AGPL-3.0, as this repository): one of `choices`, picked at random
    // each time the state is entered, ticks for the rest of it.
    internal class ChooseRandom : Behavior
    {
        private readonly Behavior[] _choices;

        public ChooseRandom(params Behavior[] choices) => _choices = choices;

        protected internal override void Resolve(State parent)
        {
            foreach (var c in _choices)
                c.Resolve(parent);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var pick = _choices[Random.Next(_choices.Length)];
            pick.OnStateEntry(host, time);
            state = pick;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is Behavior pick)
                pick.Tick(host, time);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Behavior pick)
                pick.OnStateExit(host, time);
        }
    }

    // After Exalted Sanctum's: every `coolDown`, while a player is within `sight`, one shot of
    // projectile `index` one of `directions` evenly spaced ways, picked at random.
    internal class ShootRandomDirection : Behavior
    {
        private readonly int _directions, _index;
        private readonly double _sight;
        private readonly Cooldown _coolDown;

        public ShootRandomDirection(int directions, int index, Cooldown coolDown, double sight = 20)
        {
            _directions = directions;
            _index = index;
            _coolDown = coolDown.Normalize();
            _sight = sight;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown.Next(Random);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                if (host.GetNearestEntity(_sight, null) != null)
                    FightShots.Fire(host, _index, Random.Next(_directions) * 360.0 / _directions);
                cool += _coolDown.Next(Random);
            }
            state = cool;
        }
    }
}
