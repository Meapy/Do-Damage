using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shared.pass;
using Shared.utils;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>What the staff dashboard's lists show of an account. Its email, IP and notes aren't read.</summary>
    public sealed record StaffAccount(int Id, string Name, int GuildId, int GuildRank, long GuildFame, long Fame, long Gold,
        DateTime? LastSeen, DateTime? Joined, bool Guest, bool Banned, bool Admin, bool Online)
    {
        /// <summary>The Realm Pass in the season running now: the tier reached, the XP, and whether it's
        /// Gilded. Nothing for a guest, who has none, or read without the pass's data.</summary>
        public int PassTier { get; init; }
        public int PassXp { get; init; }
        public bool Gilded { get; init; }

        public bool PlayedSince(DateTime utc) => Online || LastSeen >= utc;
    }

    /// <summary>A guild with the accounts that are in it. Level is DbGuild.Level (0 for the first hall).</summary>
    public sealed record StaffGuild(int Id, string Name, int Level, long Fame, long TotalFame, string Board, StaffAccount[] Members);

    /// <summary>The accounts and guilds the staff dashboard lists, read in pipelined batches.</summary>
    public static class StaffDirectory
    {
        private const int Batch = 500;

        private static readonly RedisValue[] AccountFields =
        {
            "name", "guildId", "guildRank", "guildFame", "fame", "credits", "lastSeen", "regTime",
            "guest", "banned", "banLiftTime", "admin", "rank", "pass"
        };

        private static readonly RedisValue[] GuildFields = { "name", "level", "fame", "totalFame", "board", "members" };

        /// <summary>Every account, with how its Realm Pass stands when given the pass's data.</summary>
        public static List<StaffAccount> Accounts(IDatabase database, PassData pass = null) =>
            Accounts(database, Enumerable.Range(1, Math.Max(0, (int)database.StringGet("nextAccId"))), pass);

        /// <summary>These accounts, those there are.</summary>
        public static List<StaffAccount> Accounts(IDatabase database, IEnumerable<int> ids, PassData pass = null)
        {
            var now = DateTime.UtcNow;
            var accounts = new List<StaffAccount>();
            foreach (var some in ids.Where(id => id > 0).Distinct().Chunk(Batch))
            {
                var batch = database.CreateBatch();
                var reads = some.Select(id => (Id: id, Fields: batch.HashGetAsync($"account.{id}", AccountFields),
                    // as the player page tells who's online: a world server holds the account
                    Online: batch.KeyExistsAsync($"lock:{id}"))).ToArray();
                batch.Execute();
                foreach (var (id, fields, online) in reads)
                {
                    var f = fields.Result;
                    if (f.All(value => value.IsNull))
                        continue;
                    var name = f[0].ToString();
                    // an account that never played the pass has none to work out
                    var standing = pass == null || f[13].IsNullOrEmpty || Flag(f[8]) ? null : PassStanding.Of(pass, f[13], now);
                    accounts.Add(new StaffAccount(id, string.IsNullOrWhiteSpace(name) ? $"Account {id}" : name,
                        (int)Number(f[1]), (int)Number(f[2]), Number(f[3]), Number(f[4]), Number(f[5]),
                        Number(f[6]) > 0 ? DateTimeOffset.FromUnixTimeSeconds(Number(f[6])).UtcDateTime : null,
                        Joined(f[7]), Flag(f[8]), Flag(f[9]) && StillBanned(Number(f[10])),
                        AdminAnalytics.IsAdmin(f[11], f[12]), online.Result)
                    {
                        PassTier = standing?.Tier ?? 0,
                        PassXp = standing?.Xp ?? 0,
                        Gilded = standing?.Gilded == true
                    });
                }
            }
            return accounts;
        }

        /// <summary>
        /// Every guild somebody is in: its record stays when the last member leaves. A member is one the
        /// guild lists whose own account says the same.
        /// </summary>
        public static List<StaffGuild> Guilds(IDatabase database, IReadOnlyCollection<StaffAccount> accounts)
        {
            var byId = accounts.ToDictionary(account => account.Id);
            return Guilds(database, Enumerable.Range(1, Math.Max(0, (int)database.StringGet("nextGuildId"))),
                members => members.Where(byId.ContainsKey).Select(id => byId[id]));
        }

        /// <summary>One guild, or null when there's none with that id or everybody has left it.</summary>
        public static StaffGuild Guild(IDatabase database, int guildId, PassData pass = null) =>
            Guilds(database, new[] { guildId }, members => Accounts(database, members, pass)).FirstOrDefault();

        private static List<StaffGuild> Guilds(IDatabase database, IEnumerable<int> ids, Func<int[], IEnumerable<StaffAccount>> accounts)
        {
            var guilds = new List<StaffGuild>();
            foreach (var some in ids.Where(id => id > 0).Chunk(Batch))
            {
                var batch = database.CreateBatch();
                var reads = some.Select(id => (Id: id, Fields: batch.HashGetAsync($"guild.{id}", GuildFields))).ToArray();
                batch.Execute();
                foreach (var (id, fields) in reads)
                {
                    var f = fields.Result;
                    // RedisObject stores an int[] as its bytes, four to a number
                    var bytes = (byte[])f[5] ?? Array.Empty<byte>();
                    var listed = new int[bytes.Length / 4];
                    Buffer.BlockCopy(bytes, 0, listed, 0, listed.Length * 4);
                    var members = accounts(listed.Distinct().ToArray()).Where(account => account.GuildId == id)
                        .OrderByDescending(account => account.GuildRank).ThenBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                    if (members.Length > 0)
                        guilds.Add(new StaffGuild(id, f[0].ToString(), (int)Number(f[1]), Number(f[2]), Number(f[3]), f[4].ToString(), members));
                }
            }
            return guilds;
        }

        public const int PageSize = 50;

        /// <summary>
        /// The accounts whose name has `query` in it, sorted, a page of them (from 1) and how many there
        /// are. show: "online", "gilded", "noguild", "banned", "admins", "guests", or anything else for everyone;
        /// guests are left out of all but theirs. sort: "name", "living" (their living characters' fame, from
        /// `living`), "pass" (its XP), "fame", "gold", "joined", or anything else for last seen, where those online come first.
        /// </summary>
        public static (StaffAccount[] Page, int Total, int Number) Search(IEnumerable<StaffAccount> accounts, string query, string show,
            string sort, bool ascending, int page, IReadOnlyDictionary<int, long> living)
        {
            query = query?.Trim();
            var found = accounts.Where(account => account.Guest == (show == "guests"))
                .Where(account => string.IsNullOrEmpty(query) || account.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Where(account => show switch
                {
                    "online" => account.Online,
                    "gilded" => account.Gilded,
                    "noguild" => account.GuildId <= 0,
                    "banned" => account.Banned,
                    "admins" => account.Admin,
                    _ => true
                });

            IOrderedEnumerable<StaffAccount> By<T>(Func<StaffAccount, T> key, IComparer<T> comparer = null) =>
                ascending ? found.OrderBy(key, comparer) : found.OrderByDescending(key, comparer);
            var sorted = (sort switch
            {
                "name" => By(account => account.Name, StringComparer.OrdinalIgnoreCase),
                "living" => By(account => living != null && living.TryGetValue(account.Id, out var fame) ? fame : 0),
                "pass" => By(account => account.PassXp),
                "fame" => By(account => account.Fame),
                "gold" => By(account => account.Gold),
                "joined" => By(account => account.Joined ?? DateTime.MinValue),
                _ => By(account => account.Online ? DateTime.MaxValue : account.LastSeen ?? DateTime.MinValue)
            }).ThenBy(account => account.Name, StringComparer.OrdinalIgnoreCase).ThenBy(account => account.Id).ToArray();

            var pages = Math.Max(1, (sorted.Length + PageSize - 1) / PageSize);
            var number = Math.Clamp(page, 1, pages);
            return (sorted.Skip((number - 1) * PageSize).Take(PageSize).ToArray(), sorted.Length, number);
        }

        private static long Number(RedisValue value) =>
            long.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 0;

        private static bool Flag(RedisValue value)
        {
            byte[] bytes = value;
            return bytes != null && bytes.Length > 0 && bytes[0] != 0;
        }

        // as DbAccount lifts a ban when it's next loaded: one with a time that has passed is over
        private static bool StillBanned(long liftTime) =>
            liftTime <= -1 || DateTimeOffset.FromUnixTimeSeconds(liftTime).UtcDateTime > DateTime.UtcNow;

        private static DateTime? Joined(RedisValue value)
        {
            byte[] bytes = value;
            if (bytes == null || bytes.Length != 8)
                return null;
            try { return DateTime.FromBinary(BitConverter.ToInt64(bytes, 0)); }
            catch (ArgumentException) { return null; }
        }
    }
}
