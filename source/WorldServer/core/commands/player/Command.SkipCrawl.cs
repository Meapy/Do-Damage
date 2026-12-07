using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic.behaviors;

namespace WorldServer.core.commands.player
{
    // The Duat's opening crawl is over for us: played out or skipped (the Rust client sends this
    // as it ends, crawl.rs); the Duat Heart sends us on to the others (DuatConductor). Anywhere
    // else, nothing.
    internal class SkipCrawlCommand : Command
    {
        public override string CommandName => "skipcrawl";
        // the client's, not one to type
        public override bool ListAsCommand => false;

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.World?.IdName == "The Duat")
                DuatRun.Of(player.World).CrawlDone.Add(player.Id);
            return true;
        }
    }
}
