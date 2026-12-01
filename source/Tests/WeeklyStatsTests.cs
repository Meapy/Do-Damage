using Shared.database.leaderboard;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Tests
{
    public class WeeklyStatsTests : IClassFixture<MarketRedis>
    {
        private readonly MarketRedis _redis;

        public WeeklyStatsTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _redis = redis;
        }

        [Fact]
        public void WeeklyAndDailyTotalsIncludeUniqueActivePlayers()
        {
            var now = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);
            DbWeeklyStats.Add(
                _redis.Db,
                new Dictionary<string, long> { [DbWeeklyStats.Dungeons] = 3, [DbWeeklyStats.Kills] = 42 },
                new Dictionary<ushort, long> { [0x1234] = 42 },
                now);
            DbWeeklyStats.AddActiveAccounts(_redis.Db, now, new[] { 17, 18, 17 });
            DbWeeklyStats.AddActiveAccounts(_redis.Db, now.AddHours(1), new[] { 18, 19 });
            DbWeeklyStats.AddActiveAccounts(_redis.Db, now.AddDays(1), new[] { 18, 19 });

            var (counts, top) = DbWeeklyStats.Read(_redis.Db, 5, now);
            var days = DbWeeklyStats.ReadDays(_redis.Db, now);
            var today = days.Single(day => day.Date == now.Date);
            var tomorrow = days.Single(day => day.Date == now.Date.AddDays(1));

            Assert.Equal(3L, counts[DbWeeklyStats.ActivePlayers]);
            Assert.Equal(3L, today.Counts[DbWeeklyStats.ActivePlayers]);
            Assert.Equal(3L, today.Counts[DbWeeklyStats.Dungeons]);
            Assert.Equal(42L, today.Counts[DbWeeklyStats.Kills]);
            Assert.Equal(2L, tomorrow.Counts[DbWeeklyStats.ActivePlayers]);
            Assert.Equal(((ushort)0x1234, 42L), top.Single());
            Assert.Equal(7, days.Length);
        }
    }
}
