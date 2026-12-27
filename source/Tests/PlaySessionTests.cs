using System;
using Shared.database;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class PlaySessionTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private static readonly DateTime Start = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        private static long Unix(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeSeconds();

        public PlaySessionTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void AnotherWorldOrServerGoesOnWithTheSameSession()
        {
            Assert.Equal(Unix(Start), PlaySession.Begin(_db, 1, Start));
            Assert.Equal(Unix(Start), PlaySession.Begin(_db, 1, Start.AddMinutes(50)));
            Assert.Equal(Unix(Start.AddMinutes(50)), PlaySession.Begin(_db, 2, Start.AddMinutes(50)));
        }

        [Fact]
        public void ItRunsOutOnceTheyHaveBeenGoneAWhile()
        {
            PlaySession.Begin(_db, 1, Start);
            Assert.InRange(_db.KeyTimeToLive(PlaySession.Key(1)).Value, TimeSpan.FromSeconds(100), PlaySession.Kept);
            _db.KeyDelete(PlaySession.Key(1));
            Assert.Equal(Unix(Start.AddHours(3)), PlaySession.Begin(_db, 1, Start.AddHours(3)));
        }

        [Fact]
        public void StillBeingOnKeepsItWithoutStartingOne()
        {
            PlaySession.Begin(_db, 1, Start);
            _db.KeyExpire(PlaySession.Key(1), TimeSpan.FromSeconds(5));
            PlaySession.Renew(_db, new[] { 1, 2 });
            Assert.True(_db.KeyTimeToLive(PlaySession.Key(1)) > TimeSpan.FromSeconds(100));
            Assert.Equal(Unix(Start), PlaySession.Begin(_db, 1, Start.AddHours(1)));
            Assert.False(_db.KeyExists(PlaySession.Key(2)));
        }
    }
}
