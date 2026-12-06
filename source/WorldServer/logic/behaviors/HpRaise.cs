using System;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // On entering its state, brings the monster's health up to `share` of its maximum if it is
    // lower: a phase that must start at, say, half health even when a burst of damage carried the
    // boss past it. It never lowers health.
    // Ported from Exalted Sanctum (AGPL-3.0).
    internal class HpRaise : Behavior
    {
        private readonly double share;

        public HpRaise(double share) => this.share = share;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host is not Character c || c.MaxHealth <= 0)
                return;
            var floor = (int)Math.Round(c.MaxHealth * share);
            if (c.Health < floor)
                c.Health = floor;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }
}
