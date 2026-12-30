using System;
using System.Linq;
using System.Threading.Tasks;
using Shared.database;
using Xunit;

namespace Tests
{
    public class ChatLogTests : IClassFixture<MarketRedis>
    {
        private readonly StackExchange.Redis.IDatabase _db;

        public ChatLogTests(MarketRedis redis)
        {
            _db = redis.Db;
            _db.KeyDelete(ChatLog.QueueKey);
        }

        private static ChatLine Say(string text, string channel = ChatLog.All) =>
            new() { Channel = channel, From = 7, Name = "Ann", World = "Nexus", Server = "Europe 2", Text = text };

        [Fact]
        public void LinesAreTakenOnceInTheOrderTheyWereSaid()
        {
            ChatLog.Add(_db, Say("one"));
            ChatLog.Add(_db, Say("뭐해 <b>\"two\"</b>"));
            _db.Ping();
            var lines = ChatLog.Take(_db);
            Assert.Equal(new[] { "one", "뭐해 <b>\"two\"</b>" }, lines.Select(line => line.Text));
            Assert.True(Math.Abs(lines[0].At - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) < 60000);
            Assert.Equal(("Ann", 7, "Nexus", "Europe 2"), (lines[0].Name, lines[0].From, lines[0].World, lines[0].Server));
            Assert.Empty(ChatLog.Take(_db));
        }

        [Fact]
        public async Task TwoTakersNeverGetTheSameLine()
        {
            for (var i = 0; i < 500; i++)
                ChatLog.Add(_db, Say(i.ToString()));
            _db.Ping();
            var taken = await Task.WhenAll(new[] { 0, 1, 2, 3 }.Select(_ => Task.Run(() => ChatLog.Take(_db))));
            var all = taken.SelectMany(lines => lines).Select(line => int.Parse(line.Text)).OrderBy(n => n).ToArray();
            Assert.Equal(Enumerable.Range(0, 500), all);
        }

        [Fact]
        public void AQueueNobodyTakesKeepsTheNewest()
        {
            for (var i = 0; i < ChatLog.MaxQueued + 20; i++)
                ChatLog.Add(_db, Say(i.ToString()));
            _db.Ping();
            var lines = ChatLog.Take(_db);
            Assert.Equal(ChatLog.MaxQueued, lines.Count);
            Assert.Equal("20", lines[0].Text);
        }

        [Fact]
        public void ABrokenLineIsSkipped()
        {
            _db.ListRightPush(ChatLog.QueueKey, "{not json");
            ChatLog.Add(_db, Say("fine"));
            _db.Ping();
            Assert.Equal("fine", Assert.Single(ChatLog.Take(_db)).Text);
        }

        [Fact]
        public void OnlyThePlayerWrittenToMayAnswerAndNotForGood()
        {
            Assert.False(ChatLog.MayAnswer(_db, 1, 2));
            ChatLog.LetAnswer(_db, 1, 2);
            Assert.True(ChatLog.MayAnswer(_db, 1, 2));
            Assert.False(ChatLog.MayAnswer(_db, 2, 1));
            Assert.False(ChatLog.MayAnswer(_db, 1, 3));
            Assert.InRange(_db.KeyTimeToLive("chat.answer.1.2").Value.TotalHours, 23, 24);
        }
    }
}
