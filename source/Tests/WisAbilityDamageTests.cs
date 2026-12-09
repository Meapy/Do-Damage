using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // Wisdom in ability damage (Player.WisDamage.cs); the Rust client works out the same
    // (bsk_data::wisdom), for the ability shots it fires and the tooltips.
    public class WisAbilityDamageTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // every class gets the same at its own maximum, whatever the maximum is
        [Theory]
        [InlineData(0, 60, false, 1.0)]
        [InlineData(60, 60, false, 1.30)]
        [InlineData(40, 40, false, 1.30)]
        [InlineData(85, 85, false, 1.30)]
        [InlineData(30, 60, false, 1.15)]
        [InlineData(60, 60, true, 1.15)]
        // past the maximum (gear, overcap): up to a quarter more, then no further
        [InlineData(75, 60, false, 1.375)]
        [InlineData(200, 60, false, 1.375)]
        [InlineData(200, 60, true, 1.1875)]
        public void ScalesWithTheClassMaximum(int wis, int max, bool half, double expected) =>
            Assert.Equal(expected, Player.WisAbilityMult(wis, max, half), 9);

        // every class has a Wisdom maximum to measure against
        [Fact]
        public void EveryClassHasAWisdomMaximum()
        {
            foreach (var c in Data.Value.Classes.Values)
                Assert.True(c.Stats[7].MaxValue > 0, $"{c.ObjectType:x} has no Wisdom maximum");
        }
    }
}
