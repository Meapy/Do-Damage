using System.Linq;
using Shared;
using Shared.resources;
using Xunit;

namespace Tests
{
    // The Records' Death fame (FameStats.Expected): what a death would pay now, every bonus listed
    // met or not, summed as a death sums them; and the Oryx chains' bonuses.
    public class DeathFameTests
    {
        private static readonly ushort[] Nothing = { 0xffff, 0xffff, 0xffff, 0xffff };

        [Fact]
        public void EveryBonusIsListedMetOrNotAndTheyAddUp()
        {
            // a level 20 that never teleported, its first character, nothing worn, no best fame before
            var stats = new FameStats { Shots = 100, ShotsThatDamage = 60, PotionsDrunk = 3, SpecialAbilityUses = 5, MonsterKills = 10 };
            var (total, lines) = stats.Expected(new XmlData(), new CharacterModel { Id = 1, Level = 20 }, 1000, Nothing, null);

            var met = lines.Where(l => l.Met).Select(l => l.Name).ToArray();
            Assert.Equal(new[] { "Ancestor", "Boots on the Ground", "Friend of the Cubes", "Accurate", "Sharpshooter", "First Born" }.OrderBy(n => n), met.OrderBy(n => n));
            Assert.Contains(lines, l => l.Name == "Chain Breaker" && !l.Met && l.Amount == 0);
            Assert.Contains(lines, l => l.Name == "Well Equipped" && !l.Met);
            Assert.All(lines.Where(l => !l.Met), l => Assert.Equal(0, l.Amount));
            Assert.Equal(1000 + lines.Sum(l => l.Amount), total);
            // each on the fame and the bonuses before it: Ancestor 10% + 20, then a quarter of that
            Assert.Equal(120, lines.Single(l => l.Name == "Ancestor").Amount);
            Assert.Equal(280, lines.Single(l => l.Name == "Boots on the Ground").Amount);
        }

        [Fact]
        public void FirstBornNeedsToBeatTheBestFameBefore()
        {
            var stats = new FameStats { Teleports = 1, PotionsDrunk = 1, ShotsThatDamage = 1, Shots = 100 };
            var character = new CharacterModel { Id = 5, Level = 10 };
            Assert.True(stats.Expected(new XmlData(), character, 500, Nothing, 400).Lines.Single(l => l.Name == "First Born").Met);
            var (total, lines) = stats.Expected(new XmlData(), character, 500, Nothing, 900);
            Assert.False(lines.Single(l => l.Name == "First Born").Met);
            Assert.Equal(500, total);
        }

        [Fact]
        public void OryxChainsCountAndKeep()
        {
            var stats = new FameStats { Teleports = 1, PotionsDrunk = 1, ShotsThatDamage = 1, Shots = 100, ChainsCompleted = 1 };
            var lines = stats.Expected(new XmlData(), new CharacterModel { Id = 5, Level = 10 }, 1000, Nothing, 99999).Lines;
            Assert.Equal(100, lines.Single(l => l.Name == "Chain Breaker").Amount);
            Assert.False(lines.Single(l => l.Name == "Bane of the Mad God").Met);

            stats.ChainsCompleted = 5;
            var kept = FameStats.Read(stats.Write());
            Assert.Equal(5, kept.ChainsCompleted);
            Assert.True(kept.Expected(new XmlData(), new CharacterModel { Id = 5, Level = 10 }, 1000, Nothing, 99999).Lines.Single(l => l.Name == "Bane of the Mad God").Met);
            // a character from before the count starts at none
            Assert.Equal(0, FameStats.Read(new FameStats { MonsterKills = 3 }.Write().Take(25 * 5).ToArray()).ChainsCompleted);
        }
    }
}
