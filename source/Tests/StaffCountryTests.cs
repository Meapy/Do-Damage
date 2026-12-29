using System;
using Shared.database;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class StaffCountryTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private static readonly DateTime Now = DateTime.UtcNow;

        public StaffCountryTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        private void Account(int id, string country, double seenDaysAgo)
        {
            _db.HashSet($"account.{id}", "lastSeen", new DateTimeOffset(Now.AddDays(-seenDaysAgo)).ToUnixTimeSeconds());
            if (country != null)
                _db.HashSet($"account.{id}", "lastSignInCountry", country);
            _db.StringSet("nextAccId", id);
        }

        [Fact]
        public void CountriesOfThoseWhoPlayedTheMostFirstAndUnknownLast()
        {
            Account(1, "IE", 1);
            Account(2, "DE", 2);
            Account(3, "DE", 3);
            Account(4, "US", 20);   // too long ago
            Account(5, "FR", 20);   // the same, but in the game now
            Account(6, null, 1);    // from before countries were kept
            Account(7, "", 1);      // an address nobody knows
            Account(8, "", 1);
            Account(9, "DE", 1);    // an admin
            _db.StringSet("nextAccId", 11);   // 10 and 11 were deleted

            Assert.Equal(new[]
            {
                new StaffCountry("DE", 2, 1), new StaffCountry("FR", 1, 1), new StaffCountry("IE", 1, 0), new StaffCountry(null, 3, 0)
            }, StaffCountry.Since(_db, Now.AddDays(-7), new[] { 3, 5, 9 }, new[] { 9 }));

            Assert.Contains(new StaffCountry("US", 1, 0), StaffCountry.Since(_db, Now.AddDays(-30), Array.Empty<int>(), new[] { 9 }));
        }

        [Fact]
        public void NobodyIsFromNowhere() =>
            Assert.Empty(StaffCountry.Since(_db, Now.AddDays(-7), Array.Empty<int>(), Array.Empty<int>()));
    }
}
