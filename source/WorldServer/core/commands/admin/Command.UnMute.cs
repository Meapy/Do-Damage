using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        internal class Unmute : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "unmute";

            protected override bool Process(Player player, TickTime time, string name)
            {
                name = name?.Trim();
                if (string.IsNullOrEmpty(name))
                {
                    player.SendError("Usage: /unmute <player name>");
                    return false;
                }

                var db = player.GameServer.Database;
                var id = db.ResolveId(name);
                var account = id == 0 ? null : db.GetAccount(id);
                if (account == null)
                {
                    player.SendError("Account not found!");
                    return false;
                }

                if (!player.GameServer.MuteNews.Unmute(account.IP, player.Name))
                {
                    player.SendInfo($"{account.Name} wasn't muted.");
                    return true;
                }
                player.SendInfo($"{account.Name} is no longer muted.");
                StaticLogger.Instance.Info($"<{player.Name}> unmuted <{account.Name}>");
                return true;
            }
        }
    }
}
