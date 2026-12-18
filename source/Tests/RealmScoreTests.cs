using System;
using System.Linq;
using WorldServer.core.worlds;
using Xunit;

namespace Tests
{
    // Realm 2's bar (RealmManager.Score.cs): the hunting helps, but never in place of the events; and
    // Oryx's words (OryxLines).
    public class RealmScoreTests
    {
        [Theory]
        [InlineData(13, 8)]
        [InlineData(16, 11)]
        [InlineData(25, 20)]
        public void HuntingStandsInForFiveEventsAtMost(int needed, int least)
        {
            const int all = 1_000_000;
            Assert.True(RealmManager.Progress(least, all, needed) >= needed);
            Assert.True(RealmManager.Progress(least - 1, all, needed) < needed);
            Assert.True(least >= RealmManager.LeastEvents);
            Assert.Equal(needed, RealmManager.Progress(needed, 0, needed));
        }

        [Fact]
        public void EachKillCountsForWhatItsWorth()
        {
            Assert.Equal(1, RealmManager.Progress(0, 5 * RealmManager.CampWorth, 13), 6);
            Assert.Equal(1, RealmManager.Progress(0, 4 * RealmManager.GuardianWorth, 13), 6);
            Assert.Equal(3.06, RealmManager.Progress(3, RealmManager.QuestWorth, 13), 6);
        }

        [Fact]
        public void OryxHasWordsForEveryEvent()
        {
            var random = new Random(1);
            foreach (var evt in RealmManager.EventNames)
            {
                Assert.True(OryxLines.All.TryGetValue(evt, out var lines), $"no lines for {evt}");
                Assert.NotNull(OryxLines.Pick(lines.Stands, null, random));
                Assert.DoesNotContain("{", OryxLines.Pick(lines.Falls, "Shoop", random));
                Assert.All(lines.Comes.Concat(lines.Stands), l => Assert.DoesNotContain("{KILLER}", l));
            }
            // no killer to name: a line without one, or none
            Assert.Null(OryxLines.Pick(new[] { "{KILLER}!" }, null, random));
        }
    }
}
