using WorldServer.core.worlds;
using Xunit;

namespace Tests
{
    // Dungeons kept from players: the Duat is still being tested, so only admins go in (its portal
    // refuses everyone else, as do /visit, /summon, /back and party joins into it); the Black
    // Between, open through the Mysterious One, isn't held back; the special-event chambers stay
    // sealed as before.
    public class SealedDungeonsTests
    {
        [Fact]
        public void TheDuatIsForAdminsOnly()
        {
            Assert.NotNull(SealedDungeons.WhyAdminsOnly("The Duat"));
            Assert.NotNull(SealedDungeons.WhyAdminsOnly("the duat"));
            // its portal's dungeon is refused at the portal too (UsePortalHandler)
            Assert.NotNull(SealedDungeons.WhyDungeon("The Duat"));
        }

        [Fact]
        public void OpenDungeonsAreNotHeldBack()
        {
            Assert.Null(SealedDungeons.WhyAdminsOnly("The Black Between"));
            Assert.Null(SealedDungeons.WhyDungeon("The Black Between"));
            Assert.Null(SealedDungeons.WhyAdminsOnly(null));
            Assert.Null(SealedDungeons.WhyDungeon(null));
        }

        [Fact]
        public void EventChambersStaySealed()
        {
            Assert.NotNull(SealedDungeons.WhyDungeon("Chicken Chamber"));
            Assert.Null(SealedDungeons.WhyAdminsOnly("Chicken Chamber"));
            Assert.NotNull(SealedDungeons.WhyItem("Christmas Key"));
        }
    }
}
