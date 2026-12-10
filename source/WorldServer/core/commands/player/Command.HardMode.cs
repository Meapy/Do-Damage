using System.Linq;
using Shared;
using Shared.database.character;
using Shared.database.leaderboard;
using WorldServer.core.champions;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // /hardmode: the Hard Mode week (DbHardModeWeek): this week's ten most active Hard Mode
        // characters so far and what their places pay, last week's winners, and where this
        // character stands; with its vault space, if it's Hard Mode.
        internal class HardModeCommand : Command
        {
            public override string CommandName => "hardmode";

            protected override bool Process(Player player, TickTime time, string args)
            {
                var db = player.GameServer.Database;
                var week = ChampionCache.Week;
                player.SendInfo("Hard Mode week: the 10 Hard Mode characters that earn the most fame this week are paid gold when it ends (100, 75, 75, 50, 50, 40, 30, 20, 10, 10).");
                var top = DbHardModeWeek.Top(db.Conn, week);
                if (top.Count == 0)
                    player.SendInfo("   No Hard Mode character has earned fame this week yet.");
                for (var i = 0; i < top.Count; i++)
                    player.SendInfo($"   {i + 1}. {Describe(player, top[i].AccountId, top[i].CharId)}: {top[i].Fame:N0} fame (pays {DbHardModeWeek.Rewards[i]} gold)");

                var last = DbHardModeWeek.PaidWinners(db.Conn, week - 1);
                if (last.Count > 0)
                    player.SendInfo("Last week: " + string.Join(", ", last.Select((w, i) => $"{i + 1}. {Describe(player, w.AccountId, w.CharId)} (+{w.Reward} gold)")));

                if (player.IsHardMode)
                {
                    var place = DbHardModeWeek.PlaceOf(db.Conn, week, player.AccountId, player.Client.Character.CharId);
                    player.SendInfo(place is { } p
                        ? $"You: place {p.Place}, {p.Fame:N0} fame this week."
                        : "You: no fame earned this week yet.");
                    player.SendInfo($"Vault space: {HardModeRules.SealedCount(player)} of {Shared.resources.HardMode.VaultSpace} sealed (counted in your vault).");
                }
                return true;
            }

            // "Name's Wizard" for a character on the board
            private static string Describe(Player player, int accountId, int charId)
            {
                var db = player.GameServer.Database;
                var acc = db.GetAccount(accountId);
                if (acc == null || acc.IsNull)
                    return "?";
                var chr = new DbChar(acc, charId);
                var cls = player.GameServer.Resources.GameData.ObjectDescs.TryGetValue(chr.ObjectType, out var d) ? d.DisplayName : "character";
                return $"{acc.Name}'s {cls}{(chr.Dead ? " (fallen)" : "")}";
            }
        }
    }
}
