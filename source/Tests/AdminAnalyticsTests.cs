using System;
using System.Linq;
using Shared.database;
using Shared.database.leaderboard;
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
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Fame, -70, "petFood");
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Gold, -12, "shop");
            Assert.True(transaction.Execute());

            var today = DateTime.UtcNow.Date;
            var values = AdminAnalytics.ReadEconomy(_db, today, 17);
            Assert.Equal(230, values["fame.earned.dungeonreward"]);
            Assert.Equal(45, values["fame.spent.shop"]);
            Assert.Equal(70, values["fame.spent.petfood"]);
            Assert.Equal(12, values["gold.spent.shop"]);
            Assert.Empty(AdminAnalytics.ReadEconomy(_db, today, 18));
            Assert.Equal((230L, 115L), AdminAnalytics.ReadCurrencyTotals(_db, today, today, CurrencyType.Fame));
            Assert.Equal((0L, 45L), AdminAnalytics.ReadCurrencyTotals(_db, today, today, CurrencyType.Fame, "shop"));
            Assert.Equal((0L, 70L), AdminAnalytics.ReadCurrencyTotals(_db, today, today, CurrencyType.Fame, "petFood"));
            var (weekly, _) = DbWeeklyStats.Read(_db, 5, DateTime.UtcNow);
            Assert.Equal(230L, weekly[DbWeeklyStats.FameEarned]);
            Assert.Equal(115L, weekly[DbWeeklyStats.FameSpent]);
            Assert.Equal(70L, weekly[DbWeeklyStats.PetFoodFameSpent]);
        }

        [Fact]
        public void TheBreakdownNamesWhoMovedMostAndOnWhat()
        {
            var today = DateTime.UtcNow.Date;
            _db.StringSet("nextAccId", 20);
            var transaction = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Fame, 500, AdminAnalytics.DeathSource);
            AdminAnalytics.RecordCurrency(transaction, 17, CurrencyType.Fame, 40, "questReward");
            AdminAnalytics.RecordCurrency(transaction, 18, CurrencyType.Fame, 900, "marketplace");
            AdminAnalytics.RecordCurrency(transaction, 18, CurrencyType.Fame, -60, "petFood");
            AdminAnalytics.RecordCurrency(transaction, 19, CurrencyType.Fame, 7, "questReward");
            AdminAnalytics.RecordCurrency(transaction, 20, CurrencyType.Fame, 5000, "questReward");
            Assert.True(transaction.Execute());

            // yesterday, before deaths had a source of their own
            foreach (var key in new[] { AdminAnalytics.EconomyKey(today.AddDays(-1)), AdminAnalytics.AccountEconomyKey(17, today.AddDays(-1)) })
                _db.HashSet(key, "fame.earned.other", 1000);

            var entries = AdminAnalytics.ReadEconomyByAccount(_db, today.AddDays(-6), today, new[] { 20 });
            var day = EconomyBreakdown.ByFlow(entries.Where(entry => entry.Day == today), 2, 1);
            var earned = day["fame.earned"];
            Assert.Equal((1447L, 3), (earned.Total, earned.Players));
            Assert.Equal(new[] { (18, 900L), (17, 540L) }, earned.Top.Select(player => (player.AccountId, player.Amount)));
            Assert.Equal(new[] { ("death", 500L) }, earned.Top[1].Sources);
            Assert.Equal(1, earned.Top[1].MoreSources);
            Assert.Equal((60L, 1), (day["fame.spent"].Total, day["fame.spent"].Players));

            var window = EconomyBreakdown.ByFlow(entries, 5, 5)["fame.earned"];
            Assert.Equal((17, 1540L), (window.Top[0].AccountId, window.Top[0].Amount));
            Assert.Equal(new[] { ("death", 1500L), ("questreward", 40L) }, window.Top[0].Sources);
            Assert.Equal(1500L, EconomyBreakdown.BySource(entries, 5)["fame.earned.death"].Total);
            // the totals say the same
            Assert.Equal(1000L, AdminAnalytics.ReadEconomy(_db, today.AddDays(-1))["fame.earned.death"]);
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

        [Fact]
        public void GoldItemSpendingIsGroupedByItemAndAccount()
        {
            var today = DateTime.UtcNow.Date;
            var transaction = _db.CreateTransaction();
            AdminAnalytics.RecordGoldItemSpend(transaction, 17, 0x0a01, 125);
            AdminAnalytics.RecordGoldItemSpend(transaction, 17, 0x0a01, 75);
            AdminAnalytics.RecordGoldSkinSpend(transaction, 17, 0x1234, 400);
            AdminAnalytics.RecordGoldItemSpend(transaction, 18, 0x0a01, 250);
            Assert.True(transaction.Execute());

            var all = AdminAnalytics.ReadGoldItemSpending(_db, today, today);
            Assert.Equal(("item", (ushort)0x0a01, 3L, 450L), all[0]);
            Assert.Equal(("skin", (ushort)0x1234, 1L, 400L), all[1]);
            var player = AdminAnalytics.ReadGoldItemSpending(_db, today, today, 17);
            Assert.Equal(("skin", (ushort)0x1234, 1L, 400L), player[0]);
            Assert.Equal(("item", (ushort)0x0a01, 2L, 200L), player[1]);
            Assert.Equal(("item", (ushort)0x0a01, 1L, 250L), AdminAnalytics.ReadGoldItemSpending(_db, today, today, 18).Single());
        }

        [Fact]
        public void AdminsFameAndGoldAreNotLoggedAndAreLeftOutOfTheTotals()
        {
            var today = DateTime.UtcNow.Date;
            _db.StringSet("nextAccId", 19);
            // 17 was an admin's gold logged before admins' gold stopped being logged
            var before = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(before, 17, CurrencyType.Gold, 500, "command");
            AdminAnalytics.RecordCurrency(before, 17, CurrencyType.Fame, 80, "dungeonReward");
            AdminAnalytics.RecordCurrency(before, 18, CurrencyType.Fame, 20, "dungeonReward");
            AdminAnalytics.RecordGoldItemSpend(before, 17, 0x0a01, 125);
            AdminAnalytics.RecordGoldItemSpend(before, 18, 0x0a01, 250);
            AdminAnalytics.RecordCurrency(before, 18, CurrencyType.Gold, -250, "shop");
            Assert.True(before.Execute());

            _db.HashSet("account.17", "admin", new byte[] { 1 });
            _db.HashSet("account.16", "rank", 6);
            _db.HashSet("account.18", new[] { new HashEntry("admin", new byte[] { 0 }), new HashEntry("rank", 3) });
            Assert.Equal(new[] { 16, 17 }, AdminAnalytics.AdminAccounts(_db));

            var after = _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(after, 17, CurrencyType.Gold, 900, "command");
            AdminAnalytics.RecordCurrency(after, 16, CurrencyType.Gold, -40, "shop");
            AdminAnalytics.RecordCurrency(after, 17, CurrencyType.Fame, 30, "dungeonReward");
            AdminAnalytics.RecordGoldItemSpend(after, 16, 0x0a01, 40);
            Assert.True(after.Execute());

            // what admins did since isn't logged
            Assert.Equal(500L, AdminAnalytics.ReadEconomy(_db, today, 17)["gold.earned.command"]);
            Assert.Equal(80L, AdminAnalytics.ReadEconomy(_db, today, 17)["fame.earned.dungeonreward"]);
            Assert.Equal(100L, AdminAnalytics.ReadEconomy(_db, today)["fame.earned.dungeonreward"]);
            Assert.Empty(AdminAnalytics.ReadEconomy(_db, today, 16));
            Assert.Equal(500L, AdminAnalytics.ReadEconomy(_db, today)["gold.earned.command"]);

            // and what was logged before is left out of the server's totals
            var admins = AdminAnalytics.AdminAccounts(_db);
            var totals = AdminAnalytics.ReadEconomy(_db, today, 0, admins);
            Assert.False(totals.ContainsKey("gold.earned.command"));
            Assert.Equal(250L, totals["gold.spent.shop"]);
            Assert.Equal(20L, totals["fame.earned.dungeonreward"]);
            Assert.Equal(("item", (ushort)0x0a01, 1L, 250L), AdminAnalytics.ReadGoldItemSpending(_db, today, today, 0, admins).Single());
        }
    }
}
