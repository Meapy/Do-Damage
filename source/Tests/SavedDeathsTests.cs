using System.Linq;
using Shared.database.leaderboard;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Legends' Deaths Saved leaves admins out: their saves from before are taken off the list
    // when it's read, and out of its count.
    public class SavedDeathsTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public SavedDeathsTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        private void Save(int accountId, string name)
        {
            var id = DbSavedDeaths.NextId(_db);
            DbSavedDeaths.Insert(_db, new DbSavedDeath { Id = id, AccountId = accountId, Name = name });
        }

        [Fact]
        public void AdminsSavesLeaveTheListAndItsCount()
        {
            _db.HashSet("account.1", "admin", new byte[] { 1 });
            _db.HashSet("account.2", "rank", 6);
            _db.HashSet("account.3", "rank", 0);
            Save(3, "Player");
            Save(1, "FlaggedAdmin");
            Save(2, "Owner");
            Save(3, "PlayerAgain");
            Assert.Equal(4, DbSavedDeaths.Count(_db));

            var saves = DbSavedDeaths.Get(_db, DbSavedDeaths.Max);
            Assert.Equal(new[] { "PlayerAgain", "Player" }, saves.Select(s => s.Name));
            Assert.Equal(2, DbSavedDeaths.Count(_db));
            // gone from the list itself, so the next read finds only the players'
            Assert.Equal(2, _db.ListLength("deaths:saved"));
            Assert.Equal(2, DbSavedDeaths.Get(_db, DbSavedDeaths.Max).Length);
            Assert.Equal(2, DbSavedDeaths.Count(_db));
            Assert.Single(DbSavedDeaths.Get(_db, 1));
        }
    }
}
