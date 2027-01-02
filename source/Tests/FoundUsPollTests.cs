using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Shared.database;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class FoundUsPollTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private static readonly DateTime Now = DateTime.UtcNow;

        public FoundUsPollTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void AskedOnceADayUntilAnswered()
        {
            Assert.True(FoundUsPoll.ToAsk(_db, 7));
            Assert.False(FoundUsPoll.ToAsk(_db, 7));   // back in the Nexus the same day
            var wait = _db.KeyTimeToLive("poll.foundUs.asked.7");
            Assert.InRange(wait.Value, TimeSpan.FromHours(23), FoundUsPoll.AskAgainAfter);
            _db.KeyDelete("poll.foundUs.asked.7");     // the next day
            Assert.True(FoundUsPoll.ToAsk(_db, 7));

            Assert.True(FoundUsPoll.Answer(_db, 7, "youtube", Now));
            _db.KeyDelete("poll.foundUs.asked.7");
            Assert.False(FoundUsPoll.ToAsk(_db, 7));
            Assert.True(FoundUsPoll.ToAsk(_db, 8));    // somebody else
        }

        [Fact]
        public void ClosingTheCardIsForGood()
        {
            Assert.True(FoundUsPoll.Answer(_db, 7, FoundUsPoll.Skipped, Now));
            Assert.False(FoundUsPoll.ToAsk(_db, 7));
        }

        [Fact]
        public void TheFirstAnswerStaysAndOnlyRealOnesCount()
        {
            Assert.False(FoundUsPoll.Answer(_db, 7, "a pigeon", Now));
            Assert.False(FoundUsPoll.Answer(_db, 7, "", Now));
            Assert.True(FoundUsPoll.Answer(_db, 7, "reddit", Now));
            Assert.False(FoundUsPoll.Answer(_db, 7, "google", Now));

            var (answers, skipped) = FoundUsPoll.Read(_db, Now.AddDays(-7), Array.Empty<int>());
            Assert.Equal("reddit", Assert.Single(answers, answer => answer.Players > 0).Id);
            Assert.Equal(0, skipped);
        }

        [Fact]
        public void CountsEverAndInTheWindowWithoutAdmins()
        {
            FoundUsPoll.Answer(_db, 1, "youtube", Now);              // an admin
            FoundUsPoll.Answer(_db, 2, "youtube", Now.AddDays(-1));
            FoundUsPoll.Answer(_db, 3, "youtube", Now.AddDays(-20));
            FoundUsPoll.Answer(_db, 4, "friends", Now.AddDays(-20));
            FoundUsPoll.Answer(_db, 5, FoundUsPoll.Skipped, Now);

            var (answers, skipped) = FoundUsPoll.Read(_db, Now.AddDays(-7), new[] { 1 });
            Assert.Equal(FoundUsPoll.Options.Select(option => option.Id), answers.Select(answer => answer.Id));
            Assert.Equal(new FoundUsCount("youtube", "YouTube", 2, 1), answers.Single(answer => answer.Id == "youtube"));
            Assert.Equal(new FoundUsCount("friends", "Friends", 1, 0), answers.Single(answer => answer.Id == "friends"));
            Assert.Equal(3, answers.Sum(answer => answer.Players));
            Assert.Equal(1, skipped);
        }

        [Fact]
        public void WhoGaveAnAnswerIsListedTheLatestFirstWithoutAdmins()
        {
            FoundUsPoll.Answer(_db, 1, "youtube", Now);              // an admin
            FoundUsPoll.Answer(_db, 2, "youtube", Now.AddDays(-20));
            FoundUsPoll.Answer(_db, 3, "youtube", Now.AddDays(-1));
            FoundUsPoll.Answer(_db, 4, "friends", Now);
            FoundUsPoll.Answer(_db, 5, FoundUsPoll.Skipped, Now);

            var who = FoundUsPoll.Who(_db, "youtube", new[] { 1 });
            Assert.Equal(new[] { 3, 2 }, who.Select(entry => entry.AccountId));
            Assert.Equal(Now.AddDays(-1), who[0].At.Value, TimeSpan.FromSeconds(1));   // kept to the second
            Assert.Empty(FoundUsPoll.Who(_db, "reddit", Array.Empty<int>()));
        }

        // The client's card sends these ids: one the server doesn't know would be lost without a word.
        [Fact]
        public void TheClientsCardHasTheSameAnswers()
        {
            string source = null;
            for (var dir = AppContext.BaseDirectory; dir != null && source == null; dir = Path.GetDirectoryName(dir))
            {
                var file = Path.Combine(dir, "client-rs", "app", "src", "foundus.rs");
                if (File.Exists(file))
                    source = File.ReadAllText(file);
            }
            Assert.NotNull(source);
            var list = source.Substring(source.IndexOf("const OPTIONS", StringComparison.Ordinal));
            list = list.Substring(0, list.IndexOf("];", StringComparison.Ordinal));
            var ids = Regex.Matches(list, "\\(\"([a-z-]+)\", ").Select(match => match.Groups[1].Value);
            Assert.Equal(FoundUsPoll.Options.Select(option => option.Id), ids);
        }
    }
}
