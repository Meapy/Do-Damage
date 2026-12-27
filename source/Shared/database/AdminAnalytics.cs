using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shared.resources;
using StackExchange.Redis;

namespace Shared.database
{
    public static class AdminAnalytics
    {
        public static readonly TimeSpan Retention = TimeSpan.FromDays(90);

        /// <summary>The source of the fame a character's death pays out.</summary>
        public const string DeathSource = "death";

        private static string Day(DateTime utc) => utc.ToUniversalTime().ToString("yyyyMMdd");

        public static string EconomyKey(DateTime utc) => $"admin.economy.{Day(utc)}";

        public static string AccountEconomyKey(int accountId, DateTime utc) => $"admin.economy.{accountId}.{Day(utc)}";

        public static string GoldItemSpendKey(DateTime utc) => $"admin.economy.items.{Day(utc)}";

        public static string AccountGoldItemSpendKey(int accountId, DateTime utc) => $"admin.economy.items.{accountId}.{Day(utc)}";

        public static string DungeonsKey(DateTime utc) => $"admin.dungeons.{Day(utc)}";

        public static string AccountDungeonsKey(int accountId, DateTime utc) => $"admin.dungeons.{accountId}.{Day(utc)}";

        public static void RecordCurrency(ITransaction transaction, int accountId, CurrencyType currency, int amount, string source)
        {
            if (amount == 0 || currency == CurrencyType.GuildFame)
                return;

            // admins' fame and gold (handed out with commands, test purchases) would skew the dashboard: not logged
            if (IsAdmin(ReadDatabase(transaction), accountId))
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

        public static void RecordGoldItemSpend(ITransaction transaction, int accountId, ushort itemType, int amount) =>
            RecordGoldItemSpend(transaction, accountId, "item", itemType, amount);

        public static void RecordGoldSkinSpend(ITransaction transaction, int accountId, ushort skinType, int amount) =>
            RecordGoldItemSpend(transaction, accountId, "skin", skinType, amount);

        private static void RecordGoldItemSpend(ITransaction transaction, int accountId, string kind, ushort type, int amount)
        {
            if (accountId <= 0 || type == 0 || amount <= 0 || IsAdmin(ReadDatabase(transaction), accountId))
                return;

            var now = DateTime.UtcNow;
            var field = $"{kind}:{type.ToString(CultureInfo.InvariantCulture)}";
            foreach (var key in new[] { GoldItemSpendKey(now), AccountGoldItemSpendKey(accountId, now) })
            {
                _ = transaction.HashIncrementAsync(key, $"{field}:gold", amount);
                _ = transaction.HashIncrementAsync(key, $"{field}:count", 1);
                _ = transaction.KeyExpireAsync(key, Retention);
            }
        }

        /// <summary>Whether the account is an admin (the admin flag or the Admin rank), as DbAccount.IsAdmin says.</summary>
        public static bool IsAdmin(IDatabase database, int accountId)
        {
            if (accountId <= 0)
                return false;
            var values = database.HashGet($"account.{accountId}", new RedisValue[] { "admin", "rank" });
            return IsAdmin(values[0], values[1]);
        }

        /// <summary>Whether an account's "admin" and "rank" fields make it an admin.</summary>
        public static bool IsAdmin(RedisValue admin, RedisValue rank)
        {
            byte[] flag = admin;
            return flag != null && flag.Length > 0 && flag[0] != 0 ||
                int.TryParse(rank, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= (int)RankingType.Admin;
        }

        /// <summary>The admins among these accounts, read in one batch.</summary>
        public static HashSet<int> AdminsAmong(IDatabase database, IEnumerable<int> accountIds)
        {
            var batch = database.CreateBatch();
            var reads = accountIds.Where(id => id > 0).Distinct()
                .Select(id => (Id: id, Values: batch.HashGetAsync($"account.{id}", new RedisValue[] { "admin", "rank" })))
                .ToList();
            batch.Execute();
            return reads.Where(read => IsAdmin(read.Values.Result[0], read.Values.Result[1])).Select(read => read.Id).ToHashSet();
        }

        /// <summary>Every admin account's id, read in one batch.</summary>
        public static int[] AdminAccounts(IDatabase database)
        {
            var last = (int)database.StringGet("nextAccId");
            var batch = database.CreateBatch();
            var reads = new List<(int Id, System.Threading.Tasks.Task<RedisValue[]> Values)>();
            for (var id = 1; id <= last; id++)
                reads.Add((id, batch.HashGetAsync($"account.{id}", new RedisValue[] { "admin", "rank" })));
            batch.Execute();
            return reads.Where(read => IsAdmin(read.Values.Result[0], read.Values.Result[1])).Select(read => read.Id).ToArray();
        }

        // The database a transaction writes to, for the reads that decide what goes into it.
        private static IDatabase ReadDatabase(ITransaction transaction) =>
            transaction.Multiplexer.GetDatabase(transaction is IDatabase database ? database.Database : -1);

        public static (string Kind, ushort Type, long Purchases, long GoldSpent)[] ReadGoldItemSpending(
            IDatabase database, DateTime start, DateTime end, int accountId = 0, IReadOnlyCollection<int> leaveOut = null)
        {
            start = start.ToUniversalTime().Date;
            end = end.ToUniversalTime().Date;
            if (start > end)
                return Array.Empty<(string Kind, ushort Type, long Purchases, long GoldSpent)>();

            var totals = new Dictionary<(string Kind, ushort Type), (long Purchases, long GoldSpent)>();
            for (var day = start; day <= end; day = day.AddDays(1))
            {
                var key = accountId > 0 ? AccountGoldItemSpendKey(accountId, day) : GoldItemSpendKey(day);
                var entries = database.HashGetAll(key).Select(entry => (entry.Name, entry.Value, Sign: 1L));
                // what the left-out accounts logged before admins' gold stopped being logged
                if (accountId <= 0 && leaveOut != null)
                    foreach (var id in leaveOut)
                        entries = entries.Concat(database.HashGetAll(AccountGoldItemSpendKey(id, day)).Select(entry => (entry.Name, entry.Value, Sign: -1L)));
                foreach (var entry in entries.ToArray())
                {
                    var parts = entry.Name.ToString().Split(':');
                    if (parts.Length != 3 || !ushort.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var type) ||
                        !long.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < 0)
                        continue;

                    var id = (parts[0], type);
                    totals.TryGetValue(id, out var current);
                    value *= entry.Sign;
                    if (parts[2] == "gold")
                        totals[id] = (current.Purchases, current.GoldSpent + value);
                    else if (parts[2] == "count")
                        totals[id] = (current.Purchases + value, current.GoldSpent);
                }
            }

            return totals.Where(entry => entry.Value.Purchases > 0 || entry.Value.GoldSpent > 0).Select(entry => (entry.Key.Kind, entry.Key.Type, entry.Value.Purchases, entry.Value.GoldSpent))
                .OrderByDescending(entry => entry.GoldSpent)
                .ThenBy(entry => entry.Kind, StringComparer.Ordinal)
                .ThenBy(entry => entry.Type)
                .ToArray();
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

        /// <summary>
        /// The day's economy fields. leaveOut: accounts whose fame and gold are taken out of the
        /// server's totals (admins, for what was logged before admins stopped being logged).
        /// </summary>
        public static Dictionary<string, long> ReadEconomy(IDatabase database, DateTime utc, int accountId = 0, IReadOnlyCollection<int> leaveOut = null)
        {
            var key = accountId > 0 ? AccountEconomyKey(accountId, utc) : EconomyKey(utc);
            var fields = Fields(database.HashGetAll(key));
            if (accountId > 0 || leaveOut == null)
                return fields;

            foreach (var id in leaveOut)
                foreach (var (name, value) in Fields(database.HashGetAll(AccountEconomyKey(id, utc))))
                    if (fields.TryGetValue(name, out var total))
                        fields[name] = total - value;
            return fields.Where(entry => entry.Value > 0).ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        // An economy hash's amounts. Deaths' fame was logged without a source before 2.7.10, the
        // only fame earned that was: it's read as deaths'. Those days are gone 90 days after.
        private static Dictionary<string, long> Fields(HashEntry[] entries)
        {
            var fields = new Dictionary<string, long>();
            foreach (var entry in entries)
            {
                if (!long.TryParse(entry.Value, out var value))
                    continue;
                var name = entry.Name.ToString();
                if (name == "fame.earned.other")
                    name = "fame.earned." + DeathSource;
                fields[name] = fields.TryGetValue(name, out var had) ? had + value : value;
            }
            return fields;
        }

        /// <summary>
        /// Who earned and spent what, from each account's own records of the days from start to end.
        /// leaveOut: accounts not read (admins). only: the accounts to read, for every one there is.
        /// </summary>
        public static List<EconomyEntry> ReadEconomyByAccount(IDatabase database, DateTime start, DateTime end,
            IReadOnlyCollection<int> leaveOut = null, IReadOnlyCollection<int> only = null)
        {
            var skip = leaveOut?.ToHashSet() ?? new HashSet<int>();
            var ids = (only ?? Enumerable.Range(1, Math.Max(0, (int)database.StringGet("nextAccId")))).Where(id => !skip.Contains(id)).ToArray();
            var entries = new List<EconomyEntry>();
            end = end.ToUniversalTime().Date;
            for (var day = start.ToUniversalTime().Date; day <= end; day = day.AddDays(1))
            {
                if (!database.KeyExists(EconomyKey(day)))
                    continue;
                // a day at a time, in one batch
                var batch = database.CreateBatch();
                var reads = ids.Select(id => (Id: id, Values: batch.HashGetAllAsync(AccountEconomyKey(id, day)))).ToArray();
                batch.Execute();
                foreach (var (id, values) in reads)
                    foreach (var (name, amount) in Fields(values.Result))
                    {
                        var parts = name.Split('.');
                        if (parts.Length == 3 && amount > 0)
                            entries.Add(new EconomyEntry(day, id, $"{parts[0]}.{parts[1]}", parts[2], amount));
                    }
            }
            return entries;
        }

        public static (long Earned, long Spent) ReadCurrencyTotals(IDatabase database, DateTime start, DateTime end, CurrencyType currency, string source = null)
        {
            if (currency == CurrencyType.GuildFame)
                return (0, 0);

            start = start.ToUniversalTime().Date;
            end = end.ToUniversalTime().Date;
            if (start > end)
                return (0, 0);

            var kind = currency == CurrencyType.Gold ? "gold" : "fame";
            var category = string.IsNullOrWhiteSpace(source) ? null : Category(source);
            long earned = 0, spent = 0;
            for (var day = start; day <= end; day = day.AddDays(1))
            {
                foreach (var (field, value) in ReadEconomy(database, day))
                {
                    if (category != null && !field.EndsWith("." + category, StringComparison.Ordinal))
                        continue;
                    if (field.StartsWith(kind + ".earned.", StringComparison.Ordinal))
                        earned += value;
                    else if (field.StartsWith(kind + ".spent.", StringComparison.Ordinal))
                        spent += value;
                }
            }
            return (earned, spent);
        }

        public static (string Name, long Clears)[] ReadDungeons(IDatabase database, DateTime utc, int accountId = 0, int count = 10)
        {
            var key = accountId > 0 ? AccountDungeonsKey(accountId, utc) : DungeonsKey(utc);
            return database.SortedSetRangeByRankWithScores(key, 0, Math.Max(0, count - 1), Order.Descending)
                .Select(entry => (entry.Element.ToString(), (long)entry.Score))
                .ToArray();
        }

        /// <summary>How often each of these accounts cleared each dungeon, over the days from start to end.</summary>
        public static Dictionary<(int AccountId, string Dungeon), long> ReadDungeonsByAccount(IDatabase database, DateTime start, DateTime end, IReadOnlyCollection<int> accounts)
        {
            var clears = new Dictionary<(int AccountId, string Dungeon), long>();
            end = end.ToUniversalTime().Date;
            for (var day = start.ToUniversalTime().Date; day <= end; day = day.AddDays(1))
            {
                if (!database.KeyExists(DungeonsKey(day)))
                    continue;
                var batch = database.CreateBatch();
                var reads = accounts.Select(id => (Id: id, Values: batch.SortedSetRangeByRankWithScoresAsync(AccountDungeonsKey(id, day)))).ToArray();
                batch.Execute();
                foreach (var (id, values) in reads)
                    foreach (var entry in values.Result)
                    {
                        var key = (id, entry.Element.ToString());
                        clears[key] = clears.TryGetValue(key, out var had) ? had + (long)entry.Score : (long)entry.Score;
                    }
            }
            return clears;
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
