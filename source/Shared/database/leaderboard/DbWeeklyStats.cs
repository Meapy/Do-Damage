using Shared.quests;
using Shared.database;
using Shared.resources;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.database.leaderboard
{
    /// The server's week, for the Herald in the Nexus and the admin dashboard: shared activity counts,
    /// distinct active players, and the monsters killed most. Fame totals come from the economy
    /// analytics. A week runs as the weekly quests' do (QuestPeriods, Monday 00:00 UTC). Weekly and
    /// daily counts, unique players and kills are retained briefly; the world servers add them in
    /// batches (WorldServer's WeeklyStats), so several add safely.
    public static class DbWeeklyStats
    {
        // the counts, in the order the Herald shows them
        public const string Dungeons = "dungeons";
        public const string ChainsCompleted = "chainsCompleted";
        public const string ChainsFailed = "chainsFailed";
        public const string Deaths = "deaths";
        public const string Kills = "kills";
        public const string Events = "events";
        public const string RealmsClosed = "realmsClosed";
        public const string Potions = "potions";
        public const string Forged = "forged";
        public const string ActivePlayers = "activePlayers";
        public const string FameEarned = "fameEarned";
        public const string FameSpent = "fameSpent";
        public const string CharactersCreated = "charactersCreated";
        public const string CharactersLevel20 = "charactersLevel20";
        public const string PetsGrown = "petsGrown";
        public const string PetLevels = "petLevels";
        public const string PetFoodXp = "petFoodXp";
        public const string PetFoodFameSpent = "petFoodFameSpent";
        // the realm as the place to grind (RealmLines.cs): players credited with a realm event's
        // kill (each past its damage threshold), Realmforged items forged and ranks tempered
        public const string EventCredits = "eventCredits";
        public const string Realmforged = "realmforged";
        public const string Tempered = "tempered";
        public static readonly string[] All =
        {
            Dungeons, ChainsCompleted, ChainsFailed, Deaths, Kills, Events, RealmsClosed, Potions, Forged, ActivePlayers,
            FameEarned, FameSpent, CharactersCreated, CharactersLevel20, PetsGrown, PetLevels, PetFoodXp, PetFoodFameSpent,
            EventCredits, Realmforged, Tempered
        };

        private static readonly TimeSpan Keep = TimeSpan.FromDays(35);

        public static DateTime WeekStart(DateTime utc) => QuestPeriods.NextReset(QuestPeriod.Weekly, utc).AddDays(-7);

        private static string Suffix(DateTime utc) => WeekStart(utc).ToString("yyyyMMdd");
        private static string CountsKey(DateTime utc) => $"weeklyStats:{Suffix(utc)}";
        private static string KillsKey(DateTime utc) => $"weeklyKills:{Suffix(utc)}";
        private static string PlayersKey(DateTime utc) => $"weeklyPlayers:{Suffix(utc)}";
        private static string DailyKey(DateTime utc) => $"weeklyDaily:{utc:yyyyMMdd}";
        private static string DailyPlayersKey(DateTime utc) => $"weeklyDailyPlayers:{utc:yyyyMMdd}";

        /// Adds counts and kills (by monster type) to this week's and today's totals.
        public static void Add(IDatabase db, IReadOnlyDictionary<string, long> counts, IReadOnlyDictionary<ushort, long> kills, DateTime? utc = null)
        {
            var now = (utc ?? DateTime.UtcNow).ToUniversalTime();
            var batch = db.CreateBatch();
            var tasks = new List<System.Threading.Tasks.Task>();
            var counted = CountsKey(now);
            foreach (var (stat, n) in counts)
                tasks.Add(batch.HashIncrementAsync(counted, stat, n));
            var killed = KillsKey(now);
            foreach (var (type, n) in kills)
                tasks.Add(batch.SortedSetIncrementAsync(killed, type.ToString(), n));
            var daily = DailyKey(now);
            foreach (var (stat, n) in counts)
                tasks.Add(batch.HashIncrementAsync(daily, stat, n));
            tasks.Add(batch.KeyExpireAsync(counted, Keep));
            tasks.Add(batch.KeyExpireAsync(killed, Keep));
            tasks.Add(batch.KeyExpireAsync(daily, Keep));
            batch.Execute();
            System.Threading.Tasks.Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(10));
        }

        /// Adds newly active accounts to the week's and the given UTC day's distinct-player sets.
        public static void AddActiveAccounts(IDatabase db, DateTime utc, IReadOnlyCollection<int> activeAccounts)
        {
            if (activeAccounts.Count == 0)
                return;
            var now = utc.ToUniversalTime();
            var players = activeAccounts.Distinct().Select(id => (RedisValue)id).ToArray();
            var batch = db.CreateBatch();
            var tasks = new List<System.Threading.Tasks.Task>
            {
                batch.SetAddAsync(PlayersKey(now), players),
                batch.SetAddAsync(DailyPlayersKey(now), players),
                batch.KeyExpireAsync(PlayersKey(now), Keep),
                batch.KeyExpireAsync(DailyPlayersKey(now), Keep)
            };
            batch.Execute();
            System.Threading.Tasks.Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(10));
        }

        /// This week's counts (0 for those nothing added to yet), and the most killed monster types
        /// with their kills, most first.
        public static (Dictionary<string, long> Counts, (ushort Type, long Kills)[] Top) Read(IDatabase db, int top, DateTime? utc = null)
        {
            var now = (utc ?? DateTime.UtcNow).ToUniversalTime();
            var counts = All.ToDictionary(s => s, _ => 0L);
            foreach (var e in db.HashGetAll(CountsKey(now)))
                if (long.TryParse(e.Value, out var n))
                    counts[e.Name] = n;
            counts[ActivePlayers] = db.SetLength(PlayersKey(now));
            var fame = AdminAnalytics.ReadCurrencyTotals(db, WeekStart(now), now, CurrencyType.Fame);
            var petFoodFame = AdminAnalytics.ReadCurrencyTotals(db, WeekStart(now), now, CurrencyType.Fame, "petFood");
            counts[FameEarned] = fame.Earned;
            counts[FameSpent] = fame.Spent;
            counts[PetFoodFameSpent] = petFoodFame.Spent;
            var kills = db.SortedSetRangeByRankWithScores(KillsKey(now), 0, top - 1, Order.Descending)
                .Select(e => (ushort.TryParse(e.Element, out var t) ? t : (ushort)0, (long)e.Score))
                .Where(e => e.Item1 != 0)
                .ToArray();
            return (counts, kills);
        }

        /// Each UTC day in this week, including days that have not begun yet.
        public static (DateTime Date, Dictionary<string, long> Counts)[] ReadDays(IDatabase db, DateTime? utc = null)
        {
            var start = WeekStart((utc ?? DateTime.UtcNow).ToUniversalTime());
            return Enumerable.Range(0, 7).Select(offset =>
            {
                var date = start.AddDays(offset);
                var counts = All.ToDictionary(s => s, _ => 0L);
                foreach (var entry in db.HashGetAll(DailyKey(date)))
                    if (long.TryParse(entry.Value, out var n))
                        counts[entry.Name] = n;
                counts[ActivePlayers] = db.SetLength(DailyPlayersKey(date));
                return (date, counts);
            }).ToArray();
        }
    }
}
