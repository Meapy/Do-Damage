using System;
using System.Text;
using Shared.database.character.inventory;
using Shared.quests;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.objects;
using WorldServer.utils;

namespace WorldServer.logic.loot
{
    // Shiny drops (Shared/resources/ShinyRolls.cs): each untiered item a monster drops for a player may
    // come out Shiny. Only loot does: what the forge, the shops, quests and boxes give is always plain.
    public static class ShinyDrops
    {
        // Redis: how many Shinies of each item have ever been found, by its type
        public const string CountKey = "shiny:count";
        // the best found, by quality: "<type>:<number>:<finder>", the top BestKept (/shinies)
        public const string BestKey = "shiny:best";
        public const int BestKept = 50;
        // how many each account has found (/shinies)
        public const string FoundKey = "shiny:found";

        // The data of an item dropping for this player: its rolls when it comes out Shiny, else null.
        public static ItemData Roll(Player player, Item item)
        {
            var server = player?.GameServer;
            if (server == null || item == null || item.Tier >= 0)
                return null;
            var settings = server.Configuration.serverSettings;
            if (Random.Shared.NextDouble() >= ShinyRolls.Chance(settings.shinyChance, settings.events, DateTime.UtcNow))
                return null;
            var kind = ShinyRolls.KindOf(server.Resources.GameData, item);
            if (kind == ShinyKind.None)
                return null;
            var number = 0;
            try
            {
                number = (int)server.Database.Conn.HashIncrement(CountKey, (int)item.ObjectType);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Shiny: {item.ObjectId} wasn't counted: {e.Message}");
            }
            var data = ShinyRolls.Roll(kind, item, Random.Shared, number, player.Name);
            Record(player, item, data);
            player.Quests?.Event(new QuestEvent(QuestEvents.Shiny) { Name = item.ObjectId });
            StaticLogger.Instance.Info($"Shiny: <{player.Name} {player.AccountId}> found {item.ObjectId} No. {number}: {data.GetData()}");
            return data;
        }

        // Counts a find for its finder and among the best; a hidden admin's isn't shown to anyone
        private static void Record(Player player, Item item, ItemData data)
        {
            var db = player.GameServer.Database.Conn;
            db.HashIncrement(FoundKey, player.AccountId, 1, CommandFlags.FireAndForget);
            if (player.Client?.Account?.Hidden == true || data.ShinyNo <= 0)
                return;
            db.SortedSetAdd(BestKey, $"{item.ObjectType}:{data.ShinyNo}:{player.Name}", data.ShinyOf(ShinyRolls.Quality), CommandFlags.FireAndForget);
            db.SortedSetRemoveRangeByRank(BestKey, 0, -BestKept - 1, CommandFlags.FireAndForget);
        }

        // An item's name as players read it: "Shiny Dirk of Cronus"
        public static string Name(Item item, ItemData data) => (data?.IsShiny == true ? "Shiny " : "") + (item.DisplayId ?? item.ObjectId);

        // Tells everyone what a player found, as a white bag's item is told. share: the part of the
        // damage they did, or null to leave it out.
        public static void Announce(Player player, Item item, ItemData data, double? share, bool assisted = false)
        {
            var msg = new StringBuilder($" {player.Client.Account.Name} has obtained: [{Name(item, data)}]");
            if (data?.IsShiny == true)
            {
                msg.Append($" ({data.ShinyOf(ShinyRolls.Quality) / 10}% quality");
                if (data.ShinyNo > 0)
                    msg.Append($", No. {data.ShinyNo}");
                msg.Append(')');
            }
            if (share is double s)
                msg.Append($", by doing {Math.Round(100.0 * s, 0)}% damage{(assisted ? " and assists" : "")}");
            msg.Append('!');
            player.GameServer.ChatManager.AnnounceLoot(msg.ToString());
            player.Quests?.Event(new QuestEvent(QuestEvents.WhiteBag) { Name = item.ObjectId });
            player.WhiteBagFor(item);
        }
    }
}
