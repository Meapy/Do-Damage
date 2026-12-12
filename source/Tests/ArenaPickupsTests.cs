using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.worlds.impl;
using Xunit;

namespace Tests
{
    // The Arena's Season 3 pickups (ArenaPickups): their rules, and their objects as the server and
    // the Rust client (arenapowers.rs, which takes 0xC700 + the power as each one's type) find them.
    public class ArenaPickupsTests
    {
        private static readonly Lazy<XmlData> Data = new(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        [Fact]
        public void EveryPickupHasItsObject()
        {
            var data = Data.Value;
            foreach (var p in ArenaPickups.All)
            {
                Assert.True(data.IdToObjectType.TryGetValue(ArenaPickups.ObjectId(p), out var type), ArenaPickups.ObjectId(p));
                Assert.Equal(0xC700 + (int)p, type);
                Assert.False(string.IsNullOrEmpty(ArenaPickups.Hint(p)));
                Assert.Equal(p, ArenaPickups.Parse(ArenaPickups.Title(p)));
                Assert.True(ArenaPickups.Ms(p) >= 5000);
            }
            Assert.Equal(ArenaPower.Starfall, ArenaPickups.Parse("starfall"));
            Assert.Equal(ArenaPower.GamblersSkull, ArenaPickups.Parse("gambler"));
            Assert.Null(ArenaPickups.Parse("nothing"));
        }

        [Fact]
        public void BetterPickupsComeLater()
        {
            var rng = new Random(7);
            for (var i = 0; i < 2000; i++)
            {
                if (ArenaPickups.Rarity(ArenaPickups.Pick(5, ArenaStage.ProvingGround, rng)) != PickupRarity.Common)
                    Assert.Fail("a rare one before wave 11");
                var mid = ArenaPickups.Rarity(ArenaPickups.Pick(15, ArenaStage.Bloom, rng));
                if (mid is PickupRarity.Cursed or PickupRarity.Legendary)
                    Assert.Fail("a cursed or legendary one before wave 21");
            }
            var late = Enumerable.Range(0, 4000).Select(_ => ArenaPickups.Rarity(ArenaPickups.Pick(90, ArenaStage.Galaxy, rng))).ToList();
            var early = Enumerable.Range(0, 4000).Select(_ => ArenaPickups.Rarity(ArenaPickups.Pick(25, ArenaStage.Galaxy, rng))).ToList();
            Assert.Contains(PickupRarity.Legendary, early);
            Assert.Contains(PickupRarity.Cursed, early);
            Assert.True(late.Count(r => r == PickupRarity.Legendary) > early.Count(r => r == PickupRarity.Legendary));
            foreach (var wave in new[] { 1, 11, 21, 51, 200 })
            {
                var w = ArenaPickups.Weights(wave);
                Assert.Equal(100, w.Common + w.Rare + w.Cursed + w.Legendary);
            }
        }

        [Fact]
        public void StagesLeanToTheirPower()
        {
            var rng = new Random(3);
            var picks = Enumerable.Range(0, 3000).Select(_ => ArenaPickups.Pick(5, ArenaStage.MoltenCross, rng)).ToList();
            var ember = picks.Count(p => p == ArenaPower.EmberHeart);
            var frost = picks.Count(p => p == ArenaPower.FrostCrown);
            Assert.True(ember > 2 * frost, $"{ember} ember, {frost} frost");
            Assert.All(ArenaStages.All, s => Assert.NotEqual(ArenaPower.None, ArenaPickups.Leans(s)));
            Assert.Equal(PickupRarity.Legendary, ArenaPickups.Rarity(ArenaPickups.Pick(5, ArenaStage.Bloom, rng, PickupRarity.Legendary)));
        }

        [Fact]
        public void OnlyOneMajorPowerAndFewOnTheFloor()
        {
            Assert.All(ArenaPickups.All.Where(p => ArenaPickups.Rarity(p) == PickupRarity.Common), p => Assert.False(ArenaPickups.Major(p)));
            Assert.All(ArenaPickups.All.Where(p => ArenaPickups.Rarity(p) != PickupRarity.Common), p => Assert.True(ArenaPickups.Major(p)));
            Assert.Equal(2, ArenaPickups.MaxOnFloor(1));
            Assert.Equal(4, ArenaPickups.MaxOnFloor(4));
        }

        [Fact]
        public void ThePickupTwistsComeFromWaveEleven()
        {
            var seen = new System.Collections.Generic.HashSet<ArenaTwist>();
            for (var seed = 0; seed < 20; seed++)
            {
                var planner = new ArenaPlanner(new Random(seed));
                for (var wave = 1; wave <= 80; wave++)
                    seen.Add(planner.Round(wave).Twist);
            }
            Assert.Contains(ArenaTwist.Overflow, seen);
            Assert.Contains(ArenaTwist.Drought, seen);
            Assert.Equal("Overflow", WorldServer.core.worlds.impl.doomed.DoomedBattleArena.TwistName(ArenaTwist.Overflow));
            Assert.Equal("Drought", WorldServer.core.worlds.impl.doomed.DoomedBattleArena.TwistName(ArenaTwist.Drought));
        }

        [Fact]
        public void PickupsLieOnlyOnGoodGround()
        {
            var tiles = Data.Value.Tiles.Values;
            TileDesc Named(string id) => tiles.First(t => t.ObjectId == id);
            Assert.True(ArenaPickups.GoodGround(Named("Apex Marble")));
            foreach (var bad in new[] { "Crystal Lava", "Forge Lava", "Deep Tide", "LH Ice Tile", "Deep Pool" })
                Assert.False(ArenaPickups.GoodGround(Named(bad)), bad);
        }
    }
}
