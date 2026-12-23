using System.Linq;
using StackExchange.Redis;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic.loot;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // The Shiny finds in chat: the ten best ever dropped, by quality, and how many dropped for you
        // (ShinyDrops.cs).
        internal class Shinies : Command
        {
            private const int Shown = 10;

            public override string CommandName => "shinies";

            protected override bool Process(Player player, TickTime time, string args)
            {
                var db = player.GameServer.Database.Conn;
                var items = player.GameServer.Resources.GameData.Items;
                try
                {
                    var best = db.SortedSetRangeByRankWithScores(ShinyDrops.BestKey, 0, Shown - 1, Order.Descending);
                    if (best.Length == 0)
                    {
                        player.SendInfo("Nobody has found a Shiny item yet.");
                        return true;
                    }
                    player.SendInfo("The best Shiny items found:");
                    var place = 0;
                    foreach (var e in best)
                    {
                        // "<type>:<number>:<finder>"
                        var parts = ((string)e.Element).Split(':', 3);
                        if (parts.Length == 3 && ushort.TryParse(parts[0], out var type) && items.TryGetValue(type, out var item))
                            player.SendSubtext($"   #{++place} Shiny {item.DisplayName} No. {parts[1]}, {(int)e.Score / 10}% quality, found by {parts[2]}");
                    }
                    var mine = (int)db.HashGet(ShinyDrops.FoundKey, player.AccountId);
                    player.SendInfo(mine == 0 ? "None have dropped for you yet." : mine == 1 ? "One has dropped for you." : $"{mine:N0} have dropped for you.");
                    return true;
                }
                catch (RedisException)
                {
                    player.SendError("The Shiny finds can't be read right now. Try again.");
                    return false;
                }
            }
        }
    }
}
