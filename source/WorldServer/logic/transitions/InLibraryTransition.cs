using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.logic.transitions
{
    // Goes at once to `inside` in the Cursed Library (CursedLibraryWorld) and to `outside` anywhere
    // else: Avalon and the Phantom fight the library's way in it and their older way where the Arena
    // brings them.
    internal class InLibraryTransition : Transition
    {
        public InLibraryTransition(string inside, string outside)
            : base(inside, outside)
        {
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            SelectedState = host.World is CursedLibraryWorld ? 0 : 1;
            return true;
        }
    }
}
