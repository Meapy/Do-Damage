using System;
using Shared.database;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.commands.player
{
    // The answer to "How did you find Do Damage?", which the Rust client's card in the Nexus sends as
    // it's picked (foundus.rs), or "skip" as it's closed. Counted once an account; nothing is said back,
    // as the card thanks them itself.
    internal class FoundUsCommand : Command
    {
        public override string CommandName => "foundus";
        // the client's, not one to type
        public override bool ListAsCommand => false;

        protected override bool Process(Player player, TickTime time, string args)
        {
            FoundUsPoll.Answer(player.GameServer.Database.Conn, player.AccountId, args.Trim(), DateTime.UtcNow);
            return true;
        }
    }
}
