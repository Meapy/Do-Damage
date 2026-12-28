using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    // A Potion of Max drops half as often for a character whose stat is maxed (Loot.MaxPotionRate).
    public class MaxPotionTests
    {
        [Fact]
        public void HalfAsOftenOnceTheStatIsMaxed()
        {
            foreach (var (potion, stat) in Loot.MaxPotionStats)
            {
                Assert.Equal(0.5, Loot.MaxPotionRate(potion, i => i == stat));
                Assert.Equal(1, Loot.MaxPotionRate(potion, i => i != stat));
            }
        }

        [Fact]
        public void LifeManaAndTheRestDropAsEver()
        {
            foreach (var item in new[] { "Potion of Max Life", "Potion of Max Mana", "Potion of Maxy", "Potion of Attack", null })
                Assert.Equal(1, Loot.MaxPotionRate(item, _ => true));
        }

        // each is an item, and the stat it's listed with is the one it raises
        [Fact]
        public void EachPotionHasItsOwnStat()
        {
            var data = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData;
            Assert.Equal(6, Loot.MaxPotionStats.Count);
            foreach (var (potion, stat) in Loot.MaxPotionStats)
            {
                var effect = data.Items[data.IdToObjectType[potion]].ActivateEffects.Single();
                Assert.Equal(stat, StatsManager.GetStatIndex((StatDataType)effect.Stats));
            }
        }
    }
}
