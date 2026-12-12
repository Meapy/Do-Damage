using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace Shared.database.leaderboard
{
    // Hard Mode deaths worth telling Discord about (HardMode.DiscordFame base fame or more): the
    // world server adds one as the character falls, the account server hands them to the Discord
    // bot (DiscordController, discord/hardDeaths), which posts each once in #hall-of-iron.
    //   hardmode.deaths      list of HardModeDeath JSON, newest first, the last 50
    //   hardmode.deaths.id   the last id given
    public static class DbHardModeDeaths
    {
        public const string FeedKey = "hardmode.deaths";
        public const string IdKey = "hardmode.deaths.id";
        public const int FeedLength = 50;

        public static void Record(IDatabase db, HardModeDeath death)
        {
            try
            {
                death.Id = (int)db.StringIncrement(IdKey);
                db.ListLeftPush(FeedKey, JsonConvert.SerializeObject(death), flags: CommandFlags.FireAndForget);
                db.ListTrim(FeedKey, 0, FeedLength - 1, CommandFlags.FireAndForget);
            }
            catch (RedisException) { }
        }

        // The deaths newer than `after` (an id), oldest first.
        public static List<HardModeDeath> After(IDatabase db, int after) =>
            db.ListRange(FeedKey).Select(Parse).Where(e => e != null && e.Id > after).OrderBy(e => e.Id).ToList();

        // The newest id in the feed, 0 when it's empty.
        public static int Newest(IDatabase db) => Parse(db.ListGetByIndex(FeedKey, 0))?.Id ?? 0;

        private static HardModeDeath Parse(RedisValue v)
        {
            if (v.IsNullOrEmpty)
                return null;
            try { return JsonConvert.DeserializeObject<HardModeDeath>(v); }
            catch (JsonException) { return null; }
        }
    }

    public sealed class HardModeDeath
    {
        [JsonProperty("id")] public int Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("cls")] public string Class;
        [JsonProperty("level")] public int Level;
        // base fame, and how many of its 8 stats were maxed
        [JsonProperty("fame")] public int Fame;
        [JsonProperty("maxed")] public int Maxed;
        [JsonProperty("killer")] public string Killer;
        // the class's Hard Mode marks it had earned (0 to 5)
        [JsonProperty("marks")] public int Marks;
        [JsonProperty("time")] public int Time;
    }
}
