using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using StackExchange.Redis;

namespace Shared.database
{
    public static class AdminAnalytics
    {
        public static readonly TimeSpan Retention = TimeSpan.FromDays(90);

        private static string Day(DateTime utc) => utc.ToUniversalTime().ToString("yyyyMMdd");

        public static string EconomyKey(DateTime utc) => $"admin.economy.{Day(utc)}";

        public static string AccountEconomyKey(int accountId, DateTime utc) => $"admin.economy.{accountId}.{Day(utc)}";

        public static string DungeonsKey(DateTime utc) => $"admin.dungeons.{Day(utc)}";

        public static string AccountDungeonsKey(int accountId, DateTime utc) => $"admin.dungeons.{accountId}.{Day(utc)}";

        public static void RecordCurrency(ITransaction transaction, int accountId, CurrencyType currency, int amount, string source)
        {
            if (amount == 0 || currency == CurrencyType.GuildFame)
                return;

            var kind = currency == CurrencyType.Gold ? "gold" : "fame";
            var direction = amount > 0 ? "earned" : "spent";
            var category = Category(source);
            var field = $"{kind}.{direction}.{category}";
            var today = DateTime.UtcNow;
            var keys = new[] { EconomyKey(today), AccountEconomyKey(accountId, today) };
            var value = Math.Abs((long)amount);

            foreach (var key in keys)
            {
                _ = transaction.HashIncrementAsync(key, field, value);
                _ = transaction.KeyExpireAsync(key, Retention);
            }
        }

        public static void CountDungeon(IDatabase database, int accountId, string dungeon, DateTime? utc = null)
        {
            if (string.IsNullOrWhiteSpace(dungeon))
                return;

            var today = utc ?? DateTime.UtcNow;
            var keys = new[] { DungeonsKey(today), AccountDungeonsKey(accountId, today) };
            foreach (var key in keys)
            {
                _ = database.SortedSetIncrementAsync(key, dungeon, 1, CommandFlags.FireAndForget);
                _ = database.KeyExpireAsync(key, Retention, CommandFlags.FireAndForget);
            }
        }

        public static Dictionary<string, long> ReadEconomy(IDatabase database, DateTime utc, int accountId = 0)
        {
            var key = accountId > 0 ? AccountEconomyKey(accountId, utc) : EconomyKey(utc);
            return database.HashGetAll(key)
                .Where(entry => long.TryParse(entry.Value, out _))
                .ToDictionary(entry => entry.Name.ToString(), entry => (long)entry.Value);
        }

        public static (string Name, long Clears)[] ReadDungeons(IDatabase database, DateTime utc, int accountId = 0, int count = 10)
        {
            var key = accountId > 0 ? AccountDungeonsKey(accountId, utc) : DungeonsKey(utc);
            return database.SortedSetRangeByRankWithScores(key, 0, Math.Max(0, count - 1), Order.Descending)
                .Select(entry => (entry.Element.ToString(), (long)entry.Score))
                .ToArray();
        }

        public static (string Name, long Clears)[] ReadDungeons(IDatabase database, DateTime start, DateTime end, int count)
        {
            start = start.ToUniversalTime().Date;
            end = end.ToUniversalTime().Date;
            if (start > end || count <= 0)
                return Array.Empty<(string Name, long Clears)>();

            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            for (var day = start; day <= end; day = day.AddDays(1))
            {
                foreach (var entry in database.SortedSetRangeByRankWithScores(DungeonsKey(day), 0, -1, Order.Descending))
                {
                    var name = entry.Element.ToString();
                    totals[name] = totals.TryGetValue(name, out var clears) ? clears + (long)entry.Score : (long)entry.Score;
                }
            }
            return totals.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key, StringComparer.Ordinal)
                .Take(count).Select(entry => (entry.Key, entry.Value)).ToArray();
        }

        private static string Category(string source)
        {
            if (string.IsNullOrWhiteSpace(source) || source.Length > 24)
                return "other";
            return source.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
                ? source.ToLowerInvariant()
                : "other";
        }
    }
}
