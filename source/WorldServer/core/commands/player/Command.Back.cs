using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // /back, with the Gilded Realm Pass: into the last dungeon (or Arena, or other instance
        // from a portal) you left, while it's open, once a dungeon (Player.GoBack). It's apart
        // from /visit's and /summon's trips: it uses none, and they don't use it up.
        internal class Back : Command
        {
            public override string CommandName => "back";

            protected override bool Process(Player player, TickTime time, string args) => player.GoBack();
        }
    }
}
