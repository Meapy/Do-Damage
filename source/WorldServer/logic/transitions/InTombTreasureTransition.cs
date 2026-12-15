using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.logic.transitions
{
    // Goes at once to `treasure` for the treasure room's sarcophagus (TombWorld places it) and to
    // `other` for every other one: the guarded sarcophagi and the Elder Tomb's.
    internal class InTombTreasureTransition : Transition
    {
        public InTombTreasureTransition(string treasure, string other)
            : base(treasure, other)
        {
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            SelectedState = host.World is TombWorld w && w.IsTreasure(host) ? 0 : 1;
            return true;
        }
    }
}
