using WorldServer.core.worlds;
using Xunit;

namespace Tests
{
    // Dungeons kept from players: the Black Between, open through the Mysterious One, and the Duat,
    // open through his Rift once he falls (admins only until 2.7.3), aren't held back; the
    // special-event chambers stay sealed as before.
    public class SealedDungeonsTests
    {
        [Fact]
        public void TheDuatIsOpen()
        {
            Assert.Null(SealedDungeons.WhyAdminsOnly("The Duat"));
            Assert.Null(SealedDungeons.WhyAdminsOnly("the duat"));
            // nor refused at its portal (UsePortalHandler)
            Assert.Null(SealedDungeons.WhyDungeon("The Duat"));
            Assert.Null(SealedDungeons.WhyPortal("The Duat Portal"));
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
