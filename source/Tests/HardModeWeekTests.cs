using System.Collections.Generic;
using Shared.database.leaderboard;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Hard Mode week (DbHardModeWeek): the ten Hard Mode characters that earned the most fame
    // are paid 100, 75, 75, 50, 50, 40, 30, 20, 10, 10 gold, once.
    public class HardModeWeekTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public HardModeWeekTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void TheTopTenArePaidByPlaceOnce()
        {
            const int week = 3000;
            // twelve characters; account 5's two count apart, and fame adds up
            for (var i = 1; i <= 12; i++)
                DbHardModeWeek.Add(_db, week, i, 1, i * 100);
            DbHardModeWeek.Add(_db, week, 5, 2, 50);
            DbHardModeWeek.Add(_db, week, 5, 2, 50);
            DbHardModeWeek.Add(_db, week + 1, 1, 1, 99999); // another week

            var paid = new List<(int, int)>();
            var winners = DbHardModeWeek.Pay(_db, week, (acc, fame) => { paid.Add((acc, fame)); return acc != 4; });

            Assert.Equal(new[] { 100, 75, 75, 50, 50, 40, 30, 20, 10, 10 }, DbHardModeWeek.Rewards);
            Assert.Equal(10, paid.Count);
            Assert.Equal((12, 100), paid[0]);
            Assert.Equal((11, 75), paid[1]);
            Assert.Equal((10, 75), paid[2]);
            Assert.Equal((3, 10), paid[9]);
            // an account that couldn't be paid isn't listed as a winner
            Assert.Equal(9, winners.Count);
            Assert.Equal(9, DbHardModeWeek.PaidWinners(_db, week).Count);
            Assert.Equal((12, 1, 1200L, 100), DbHardModeWeek.PaidWinners(_db, week)[0]);

            // once only
            Assert.Empty(DbHardModeWeek.Pay(_db, week, (_, _) => true));

            Assert.Equal((2L, 1100L), DbHardModeWeek.PlaceOf(_db, week, 11, 1));
            Assert.Null(DbHardModeWeek.PlaceOf(_db, week, 99, 1));
        }
    }
}
