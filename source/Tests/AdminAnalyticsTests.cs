using System;
using System.Linq;
using Shared.database;
using Shared.resources;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class AdminAnalyticsTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public AdminAnalyticsTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void CurrencyChangesAreGroupedByAccountDirectionAndSource()
        {
            var transaction = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Fame, 230, "dungeonReward");
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Fame, -45, "shop");
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Gold, -12, "shop");
            Assert.True(transaction.Execute());

            var today = DateTime.UtcNow.Date;
            var values = AdminAnalytics.ReadEconomy(_db, today, 17);
            Assert.Equal(230, values["fame.earned.dungeonreward"]);
            Assert.Equal(45, values["fame.spent.shop"]);
            Assert.Equal(12, values["gold.spent.shop"]);
            Assert.Empty(AdminAnalytics.ReadEconomy(_db, today, 18));
        }

        [Fact]
        public void DungeonPopularityCanBeReadPerPlayerAndAcrossTheServer()
        {
            var day = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            AdminAnalytics.CountDungeon(_db, 17, "The Nest", day);
            AdminAnalytics.CountDungeon(_db, 17, "The Nest", day);
            AdminAnalytics.CountDungeon(_db, 18, "The Shatters", day);
            AdminAnalytics.CountDungeon(_db, 18, "The Shatters", day.AddDays(1));
            AdminAnalytics.CountDungeon(_db, 18, "The Shatters", day.AddDays(1));

            Assert.Equal(("The Nest", 2L), AdminAnalytics.ReadDungeons(_db, day, 17).Single());
            Assert.Equal(new[] { ("The Shatters", 3L), ("The Nest", 2L) }, AdminAnalytics.ReadDungeons(_db, day, day.AddDays(6), 5));
            Assert.Equal(new[] { ("The Nest", 2L), ("The Shatters", 1L) }, AdminAnalytics.ReadDungeons(_db, day));
        }

        [Fact]
        public void GuildFameDoesNotPollutePlayerEconomy()
        {
            var transaction = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.GuildFame, 900, "guild");
            Assert.True(transaction.Execute());

            Assert.Empty(AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 17));
        }
    }
}
