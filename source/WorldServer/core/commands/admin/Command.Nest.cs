using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing The Nest (NestWorld), admins only, inside it: `/nest` shows the layout's spots,
        // `/nest lab` opens the Beekeeper's laboratory (he comes out) and goes to it, `/nest seals`
        // breaks the walls sealing the halls out of the spawn.
        internal class NestTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "nest";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not NestWorld nest || nest.Layout == null)
                {
                    player.SendError("Only in The Nest.");
                    return false;
                }
                var s = nest.Layout;
                switch (args.Trim().ToLowerInvariant())
                {
                    case "lab":
                        nest.OpenLab();
                        player.TeleportPosition(time, s.KeeperX + 0.5f, s.KeeperY + 4.5f, true);
                        return true;
                    case "seals":
                        nest.BreakSeals();
                        player.SendInfo("The seals out of the spawn are broken.");
                        return true;
                    default:
                        player.SendInfo($"The Nest: the Queen at {s.BossX},{s.BossY}, the Beekeeper's place at {s.KeeperX},{s.KeeperY}, " +
                                        $"the spawn at {s.SpawnX},{s.SpawnY}; laboratory {(nest.LabOpen ? "open" : "shut")}, " +
                                        $"{(nest.Flooded ? "flooded" : "not flooded")}. /nest lab | seals");
                        return true;
                }
            }
        }
    }
}
