using Shared;
using Shared.database;
using System.Text.RegularExpressions;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        internal class Mute : Command
        {
            private static readonly Regex CmdParams = new Regex(@"^(\w+)(?: +(\d+))?$", RegexOptions.IgnoreCase);

            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "mute";

            /// <summary>The name and the minutes (0: until it's lifted) of "/mute name [minutes]"; false for anything else.</summary>
            internal static bool Parse(string args, out string name, out int minutes)
            {
                minutes = 0;
                var match = CmdParams.Match(args?.Trim() ?? "");
                name = match.Groups[1].Value;
                return match.Success && (!match.Groups[2].Success ||
                    int.TryParse(match.Groups[2].Value, out minutes) && minutes > 0 && minutes <= Mutes.MaxMinutes);
            }

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (!Parse(args, out var name, out var minutes))
                {
                    player.SendError($"Usage: /mute <player name> <minutes>, up to {Mutes.MaxMinutes} (a year). Without the minutes it lasts until /unmute.");
                    return false;
                }

                var db = player.GameServer.Database;
                var id = db.ResolveId(name);
                var account = id == 0 ? null : db.GetAccount(id);
                if (Mutes.Refusal(account) is { } refusal)
                {
                    player.SendError(refusal);
                    return false;
                }

                player.GameServer.MuteNews.Mute(account.IP, minutes, player.Name);
                player.SendInfo($"{account.Name} is muted {Mutes.InWords(minutes)}.");
                StaticLogger.Instance.Info($"<{player.Name}> muted <{account.Name}> {Mutes.InWords(minutes)}");
                return true;
            }
        }
    }
}
