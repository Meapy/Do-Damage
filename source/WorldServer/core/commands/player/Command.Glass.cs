using WorldServer.core.objects;
using WorldServer.core.spectate;
using WorldServer.core.worlds;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // The Scrying Glass in the Nexus shows players out adventuring (core/spectate): /glass off
        // keeps you off it, a Gilded Realm Pass perk (SpectatorHub.HidesFromGlass), /glass on puts
        // you back, /glass says which it is.
        internal class GlassCommand : Command
        {
            public override string CommandName => "glass";

            protected override bool Process(Player player, TickTime time, string args)
            {
                var acc = player.Client.Account;
                var gilded = player.Pass?.IsGilded == true;
                switch (args.Trim().ToLowerInvariant())
                {
                    case "off":
                        if (!gilded)
                        {
                            player.SendError("Hiding from the Scrying Glass is a Gilded Realm Pass perk: gild your pass (Y) to use /glass off.");
                            return false;
                        }
                        acc.HideFromGlass = true;
                        acc.FlushAsync();
                        player.SendInfo("The Scrying Glass in the Nexus won't show you while your pass is Gilded. Type /glass on to be shown again.");
                        return true;
                    case "on":
                        acc.HideFromGlass = false;
                        acc.FlushAsync();
                        player.SendInfo("The Scrying Glass in the Nexus may show you again while you're out adventuring.");
                        return true;
                    case "":
                        player.SendInfo(SpectatorHub.HidesFromGlass(player)
                            ? "The Scrying Glass in the Nexus doesn't show you (/glass on to be shown)."
                            : gilded
                                ? "The Scrying Glass in the Nexus may show you while you're out adventuring (/glass off to hide)."
                                : "The Scrying Glass in the Nexus may show you while you're out adventuring (a Gilded Realm Pass can hide you with /glass off).");
                        return true;
                    default:
                        player.SendError("Usage: /glass [on|off]");
                        return false;
                }
            }
        }
    }
}
