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
                if (args.Trim().StartsWith("dye", System.StringComparison.OrdinalIgnoreCase))
                    return Dye(player, args.Trim().Substring(3).Trim());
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

            // /hardmode dye [<metal> [clothing|accessory|both]]: the Hard Mode wardrobe. Any of the
            // account's characters wears a metal the account's marks have reached (HardMode.Metal).
            private static bool Dye(Player player, string args)
            {
                var classes = player.GameServer.Resources.GameData.Classes.Values.Count(c => !c.AdminOnly);
                var marks = player.GetHardModeStat(out _) >> 4;
                var have = Shared.resources.HardMode.Metal(marks, classes);
                var names = Shared.resources.HardMode.MetalNames;
                var parts = args.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                {
                    player.SendInfo(have == 0
                        ? "The Hard Mode wardrobe: earn a Hard Mode mark to dye your characters in iron."
                        : $"The Hard Mode wardrobe: {string.Join(", ", names.Take(have))} ({marks} marks). /hardmode dye <metal> [clothing|accessory|both]");
                    for (var m = have + 1; m <= names.Length; m++)
                        player.SendInfo($"   {names[m - 1]}: {Shared.resources.HardMode.MetalMarks(m, classes)} marks");
                    return true;
                }
                var metal = System.Array.FindIndex(names, n => n.Equals(parts[0], System.StringComparison.OrdinalIgnoreCase)) + 1;
                if (metal == 0)
                {
                    player.SendError($"No such metal: {string.Join(", ", names)}.");
                    return false;
                }
                if (metal > have)
                {
                    player.SendError($"{names[metal - 1]} needs {Shared.resources.HardMode.MetalMarks(metal, classes)} Hard Mode marks; you have {marks}.");
                    return false;
                }
                var part = parts.Length > 1 ? parts[1].ToLowerInvariant() : "both";
                if (part != "clothing" && part != "accessory" && part != "both")
                {
                    player.SendError("Dye the clothing, the accessory or both.");
                    return false;
                }
                var (body, light) = Shared.resources.HardMode.MetalDyes[metal - 1];
                if (part != "accessory")
                    player.Texture1 = Shared.resources.HardMode.SolidDye(body);
                if (part != "clothing")
                    player.Texture2 = Shared.resources.HardMode.SolidDye(light);
                player.SendInfo($"Dyed in {names[metal - 1].ToLowerInvariant()}.");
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
