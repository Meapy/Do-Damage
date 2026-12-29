using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class StaffDirectoryTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private static readonly DateTime Now = DateTime.UtcNow;

        public StaffDirectoryTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        // as RedisObject stores them
        private void Account(int id, string name, int guild = 0, int rank = 0, int fame = 0, int gold = 0, double seenDaysAgo = 1, params string[] flags)
        {
            _db.HashSet($"account.{id}", new[]
            {
                new HashEntry("name", name), new HashEntry("guildId", guild), new HashEntry("guildRank", rank),
                new HashEntry("fame", fame), new HashEntry("credits", gold),
                new HashEntry("lastSeen", new DateTimeOffset(Now.AddDays(-seenDaysAgo)).ToUnixTimeSeconds()),
                new HashEntry("regTime", BitConverter.GetBytes(Now.AddDays(-id).ToBinary())),
                new HashEntry("banned", new byte[] { 0 })
            });
            foreach (var flag in flags)
                _db.HashSet($"account.{id}", flag, new byte[] { 1 });
            if ((int)_db.StringGet("nextAccId") < id)
                _db.StringSet("nextAccId", id);
        }

        private void Guild(int id, string name, params int[] members)
        {
            _db.HashSet($"guild.{id}", new[]
            {
                new HashEntry("name", name), new HashEntry("level", 2), new HashEntry("fame", 1500), new HashEntry("totalFame", 9000),
                new HashEntry("board", "Hello"), new HashEntry("members", members.SelectMany(BitConverter.GetBytes).ToArray())
            });
            if ((int)_db.StringGet("nextGuildId") < id)
                _db.StringSet("nextGuildId", id);
        }

        [Fact]
        public void GuildsHaveTheirMembersAndEmptyOnesAreLeftOut()
        {
            Account(1, "Ann", 1, 10);
            Account(2, "bob", 1, 40, seenDaysAgo: 30);
            Account(3, "Cat", 3, 40);
            Account(4, "Dan", 1, 0, seenDaysAgo: 30);
            _db.StringSet("lock:4", "token");
            Guild(1, "Knights", 2, 1, 3, 4, 99);   // Cat has moved on; 99 was deleted
            Guild(2, "Gone");
            Guild(3, "Cats", 3);

            var guilds = StaffDirectory.Guilds(_db, StaffDirectory.Accounts(_db));
            Assert.Equal(new[] { "Knights", "Cats" }, guilds.Select(guild => guild.Name));
            var knights = guilds[0];
            Assert.Equal((1, 2, 1500L, 9000L, "Hello"), (knights.Id, knights.Level, knights.Fame, knights.TotalFame, knights.Board));
            // the highest rank first
            Assert.Equal(new[] { "bob", "Ann", "Dan" }, knights.Members.Select(member => member.Name));
            Assert.Equal(new[] { "Dan" }, knights.Members.Where(member => member.Online).Select(member => member.Name));
            Assert.Equal(new[] { "Ann", "Dan" }, knights.Members.Where(member => member.PlayedSince(Now.AddDays(-14))).Select(member => member.Name));

            // one alone reads the same
            Assert.Equal(knights.Members, StaffDirectory.Guild(_db, 1).Members);
            Assert.Null(StaffDirectory.Guild(_db, 2));
            Assert.Null(StaffDirectory.Guild(_db, 77));
            Assert.Null(StaffDirectory.Guild(_db, -1));
        }

        [Fact]
        public void PlayersAreSearchedFilteredAndSorted()
        {
            Account(1, "Annabel", 1, fame: 50, gold: 5, seenDaysAgo: 3);
            Account(2, "Hannah", fame: 900, gold: 1, seenDaysAgo: 1);
            Account(3, "Bob", fame: 10, gold: 70, seenDaysAgo: 9);
            Account(4, "Guest4", flags: "guest");
            Account(5, "Boss", 1, fame: 7, seenDaysAgo: 5, flags: "admin");
            Account(7, "Cheat", seenDaysAgo: 8, flags: "banned");
            _db.HashSet("account.7", "banLiftTime", -1);
            Account(8, "Forgiven", seenDaysAgo: 7, flags: "banned");
            _db.HashSet("account.8", "banLiftTime", new DateTimeOffset(Now.AddDays(-1)).ToUnixTimeSeconds());
            _db.StringSet("lock:3", "token");

            var accounts = StaffDirectory.Accounts(_db);
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 7, 8 }, accounts.Select(account => account.Id));   // there is no 6
            Assert.Equal(Now.AddDays(-2), accounts[1].Joined);
            var living = new Dictionary<int, long> { [1] = 300, [3] = 400 };
            string[] Names(string query = null, string show = null, string sort = null, bool ascending = false) =>
                StaffDirectory.Search(accounts, query, show, sort, ascending, 1, living).Page.Select(account => account.Name).ToArray();

            Assert.Equal(new[] { "Bob", "Hannah", "Annabel", "Boss", "Forgiven", "Cheat" }, Names());
            Assert.Equal(new[] { "Hannah", "Annabel" }, Names(" ANNA "));
            Assert.Equal(new[] { "Bob" }, Names(show: "online"));
            Assert.Equal(new[] { "Cheat" }, Names(show: "banned"));
            Assert.Equal(new[] { "Boss" }, Names(show: "admins"));
            Assert.Equal(new[] { "Guest4" }, Names(show: "guests"));
            Assert.Equal(new[] { "Bob", "Cheat", "Forgiven", "Hannah" }, Names(show: "noguild", sort: "name", ascending: true));
            Assert.Equal(new[] { "Bob", "Annabel" }, Names(sort: "living").Take(2));
            Assert.Equal("Hannah", Names(sort: "fame")[0]);
            Assert.Equal("Bob", Names(sort: "gold")[0]);
            Assert.Equal("Annabel", Names(sort: "joined")[0]);
            Assert.Equal("Forgiven", Names(sort: "joined", ascending: true)[0]);
        }

        [Fact]
        public void PlayersShowTheirPass()
        {
            var data = Shared.pass.PassData.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "resources", "data", "pass.json"));
            var season = data.At(DateTime.UtcNow);
            var cost = data.TierCost(season.Def);
            string Pass(string key, int xp, bool gilded) =>
                new Shared.pass.PassState { Season = key, RescaledFor = key, FilledFor = key, Xp = xp, Gilded = gilded }.ToJson();
            Account(1, "Ann", 1);
            Account(2, "Bob");
            Account(3, "Cat");
            Account(4, "Guest4", flags: "guest");
            _db.HashSet("account.1", "pass", Pass(season.Key, 3 * cost + 5, true));
            // Gilded in a season that has ended: not now
            _db.HashSet("account.2", "pass", Pass("longago", 9 * cost, true));
            _db.HashSet("account.4", "pass", Pass(season.Key, cost, true));
            Guild(1, "Knights", 1);

            var accounts = StaffDirectory.Accounts(_db, data);
            Assert.Equal(new[] { (3, true), (0, false), (0, false), (0, false) }, accounts.Select(account => (account.PassTier, account.Gilded)));
            Assert.Equal("Ann", StaffDirectory.Search(accounts, null, "gilded", null, false, 1, null).Page.Single().Name);
            Assert.Equal("Ann", StaffDirectory.Search(accounts, null, null, "pass", false, 1, null).Page[0].Name);
            Assert.Equal(3, StaffDirectory.Guild(_db, 1, data).Members.Single().PassTier);
        }

        [Fact]
        public void PassGiftsWaitAndAreTakenOnce()
        {
            Assert.Equal((0, 0), Shared.pass.PassGifts.Take(_db, 7));
            Shared.pass.PassGifts.Add(_db, 7, 2, 0);
            Shared.pass.PassGifts.Add(_db, 7, 0, 150);
            Shared.pass.PassGifts.Add(_db, 7, 1, 50);
            Assert.True(Shared.pass.PassGifts.AnyAsync(_db, 7).Result);
            Assert.False(Shared.pass.PassGifts.AnyAsync(_db, 8).Result);
            Assert.Equal((3, 200), Shared.pass.PassGifts.Waiting(_db, 7));
            Assert.Equal((3, 200), Shared.pass.PassGifts.Take(_db, 7));
            Assert.Equal((0, 0), Shared.pass.PassGifts.Take(_db, 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => Shared.pass.PassGifts.Add(_db, 7, 0, -5));
        }

        [Fact]
        public void PlayersComeAPageAtATime()
        {
            for (var id = 1; id <= StaffDirectory.PageSize + 3; id++)
                Account(id, $"Player{id:000}");
            var accounts = StaffDirectory.Accounts(_db);
            (string First, int Count, int Total, int Number) Page(int page)
            {
                var (found, total, number) = StaffDirectory.Search(accounts, "player", null, "name", true, page, null);
                return (found[0].Name, found.Length, total, number);
            }
            Assert.Equal(("Player001", 50, 53, 1), Page(1));
            Assert.Equal(("Player051", 3, 53, 2), Page(2));
            // past the end, or before the start: the nearest there is
            Assert.Equal(("Player051", 3, 53, 2), Page(9));
            Assert.Equal(("Player001", 50, 53, 1), Page(0));
            Assert.Empty(StaffDirectory.Search(accounts, "nobody", null, null, false, 1, null).Page);
        }

        [Fact]
        public void AGuildsNumbersAreItsMembersAlone()
        {
            var today = Now.Date;
            _db.StringSet("nextAccId", 5);
            var transaction = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(transaction, 1, Shared.resources.CurrencyType.Fame, 100, "questReward");
            AdminAnalytics.RecordCurrency(transaction, 2, Shared.resources.CurrencyType.Fame, 30, "questReward");
            AdminAnalytics.RecordCurrency(transaction, 3, Shared.resources.CurrencyType.Fame, 7, "questReward");
            Assert.True(transaction.Execute());
            Assert.Equal(new[] { (1, 100L), (3, 7L) }, AdminAnalytics.ReadEconomyByAccount(_db, today, today, null, new[] { 1, 3 })
                .Select(entry => (entry.AccountId, entry.Amount)));
            Assert.Equal(new[] { 3 }, AdminAnalytics.ReadEconomyByAccount(_db, today, today, new[] { 1 }, new[] { 1, 3 }).Select(entry => entry.AccountId));

            AdminAnalytics.CountDungeon(_db, 1, "The Nest", today);
            AdminAnalytics.CountDungeon(_db, 1, "The Nest", today.AddDays(-2));
            AdminAnalytics.CountDungeon(_db, 1, "The Nest", today.AddDays(-9));
            AdminAnalytics.CountDungeon(_db, 2, "The Shatters", today);
            AdminAnalytics.CountDungeon(_db, 3, "The Shatters", today);
            var clears = AdminAnalytics.ReadDungeonsByAccount(_db, today.AddDays(-6), today, new[] { 1, 3 });
            Assert.Equal(2, clears.Count);
            Assert.Equal(2L, clears[(1, "The Nest")]);
            Assert.Equal(1L, clears[(3, "The Shatters")]);
        }
    }
}
