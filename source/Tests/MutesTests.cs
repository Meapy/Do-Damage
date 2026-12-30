using System;
using System.Threading.Tasks;
using Shared.database;
using Shared.database.account;
using StackExchange.Redis;
using WorldServer.core.commands;
using Xunit;

namespace Tests
{
    public class MutesTests : IClassFixture<MarketRedis>
    {
        private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        private readonly IDatabase _db;

        public MutesTests(MarketRedis redis)
        {
            _db = redis.Db;
            _db.KeyDelete("mutes:10.0.0.1");
        }

        [Fact]
        public void AMuteLastsAsLongAsItWasGiven()
        {
            Assert.Null(Mutes.Until(_db, "10.0.0.1", Now));
            Assert.Equal(Now.AddMinutes(10), Mutes.Set(_db, "10.0.0.1", 10, Now));
            Assert.InRange((Mutes.Until(_db, "10.0.0.1", Now).Value - Now).TotalMinutes, 9.5, 10);
            Assert.Null(Mutes.Until(_db, "10.0.0.2", Now));
            // given again without an end, it has none
            Assert.Equal(Mutes.Forever, Mutes.Set(_db, "10.0.0.1", 0, Now));
            Assert.Equal(Mutes.Forever, Mutes.Until(_db, "10.0.0.1", Now));
        }

        [Fact]
        public void ALiftedMuteIsGone()
        {
            Mutes.Set(_db, "10.0.0.1", 0, Now);
            Assert.True(Mutes.Lift(_db, "10.0.0.1"));
            Assert.Null(Mutes.Until(_db, "10.0.0.1", Now));
            Assert.False(Mutes.Lift(_db, "10.0.0.1"));
            Assert.False(Mutes.Lift(_db, null));
        }

        [Fact]
        public async Task AdminsByTheFlagOrTheRankCantBeMutedAndPlayersCan()
        {
            async Task<string> Refusal(int id, bool admin, int rank, string ip)
            {
                await new DbAccount(_db, id) { Name = "P" + id, Admin = admin, Rank = rank, IP = ip }.FlushAsync();
                return Mutes.Refusal(new DbAccount(_db, id));
            }
            Assert.Equal("Admins can't be muted.", await Refusal(901, true, 0, "10.0.0.1"));
            Assert.Equal("Admins can't be muted.", await Refusal(902, false, 6, "10.0.0.1"));
            Assert.Null(await Refusal(903, false, 0, "10.0.0.1"));
            Assert.NotNull(await Refusal(904, false, 0, null));
            Assert.NotNull(Mutes.Refusal(null));
        }

        [Theory]
        [InlineData("Bram", true, 0)]
        [InlineData(" Bram  15 ", true, 15)]
        [InlineData("Bram 525600", true, 525600)]
        [InlineData("Bram 0", false, 0)]
        [InlineData("Bram 525601", false, 0)]
        [InlineData("Bram 99999999999", false, 0)]
        [InlineData("Bram soon", false, 0)]
        [InlineData("", false, 0)]
        [InlineData(null, false, 0)]
        public void TheCommandTakesANameAndMinutes(string args, bool good, int minutes)
        {
            Assert.Equal(good, Command.Mute.Parse(args, out var name, out var parsed));
            if (good)
                Assert.Equal(("Bram", minutes), (name, parsed));
        }

        [Theory]
        [InlineData(0, "You have been muted by Tester.")]
        [InlineData(1, "You have been muted by Tester for 1 min.")]
        [InlineData(60, "You have been muted by Tester for 60 min.")]
        [InlineData(90, "You have been muted by Tester for 90 min.")]
        [InlineData(120, "You have been muted by Tester for 2 hours.")]
        [InlineData(1440, "You have been muted by Tester for 24 hours.")]
        [InlineData(10080, "You have been muted by Tester for 7 days.")]
        public void ThePlayerIsToldInALineTheClientCanTranslate(int minutes, string line) => Assert.Equal(line, WorldServer.core.MuteNews.Told("Tester", minutes));

        [Theory]
        [InlineData(0, "until it's lifted")]
        [InlineData(1, "for 1 minute")]
        [InlineData(90, "for 90 minutes")]
        [InlineData(60, "for 1 hour")]
        [InlineData(10080, "for 7 days")]
        public void HowLongIsSaidInWords(int minutes, string words) => Assert.Equal(words, Mutes.InWords(minutes));
    }
}
