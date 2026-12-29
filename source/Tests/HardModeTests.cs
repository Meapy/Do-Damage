using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Shared;
using Shared.database.character;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.market;
using WorldServer.core.objects;
using WorldServer.core.objects.inventory;
using Xunit;

namespace Tests
{
    // Hard Mode characters (docs/plans/hard-mode.md): the marks and the star's stages, the fame line, the
    // seal on vault items and the class stats that keep a class's best Hard Mode fame.
    public class HardModeTests
    {
        [Fact]
        public void MarksAreTenTimesTheClassQuests()
        {
            Assert.Equal(new[] { 200, 1500, 4000, 8000, 20000 }, HardMode.Marks);
            Assert.Equal(0, HardMode.MarksFor(199));
            Assert.Equal(1, HardMode.MarksFor(200));
            Assert.Equal(4, HardMode.MarksFor(19999));
            Assert.Equal(5, HardMode.MarksFor(20000));
            Assert.Equal(5, HardMode.MarksFor(1000000));
        }

        // One chest's worth of the vault, two while the pass is Gilded
        [Fact]
        public void AGildedPassDoublesTheVaultSpace()
        {
            Assert.Equal(HardVault.Slots, HardMode.VaultSpaceFor(false));
            Assert.Equal(2 * HardVault.Slots, HardMode.VaultSpaceFor(true));
        }

        // What drops more often for it: white bags twice, the Necromantic Relic 1.5 times, nothing else
        [Fact]
        public void WhiteBagsAndRelicsDropMoreOften()
        {
            Item Drop(string id, int bag) => new Item(0x8C00, System.Xml.Linq.XElement.Parse(
                $"<Object type=\"0x8C00\" id=\"{id}\"><Class>Equipment</Class><Item /><SlotType>10</SlotType><BagType>{bag}</BagType></Object>"));
            Assert.Equal(1.5, HardModeRules.DropRate(Drop("Necromantic Relic", 9)));
            Assert.Equal(2, HardModeRules.DropRate(Drop("A white bag's item", 6)));
            Assert.Equal(1, HardModeRules.DropRate(Drop("Another ethereal", 9)));
        }

        // The outline's metal, as client-rs stars.rs works it out (hard_metals): with 30 classes,
        // bronze at 15 marks, silver 45, gold 90, platinum only at all 150, moved up by a new class;
        // the wardrobe's dyes are solid colours.
        [Fact]
        public void TheMetalClimbsToPlatinumAtEveryMark()
        {
            Assert.Equal(0, HardMode.Metal(0, 30));
            Assert.Equal(1, HardMode.Metal(14, 30));
            Assert.Equal(2, HardMode.Metal(15, 30));
            Assert.Equal(3, HardMode.Metal(45, 30));
            Assert.Equal(4, HardMode.Metal(149, 30));
            Assert.Equal(5, HardMode.Metal(150, 30));
            Assert.Equal(4, HardMode.Metal(150, 31));
            Assert.Equal(150, HardMode.MetalMarks(5, 30));
            Assert.Equal(0x01D4A021, HardMode.SolidDye(HardMode.MetalDyes[3].Body));
            Assert.Equal(HardMode.MetalNames.Length, HardMode.MetalDyes.Length);
        }

        [Fact]
        public void TheStarChangesShapeByStage()
        {
            const int classes = 3;
            Assert.Equal((0, 0), HardMode.Account(new int[0], classes));
            Assert.Equal((0, 0), HardMode.Account(new[] { 150, 0 }, classes));
            // a mark anywhere: the rim
            Assert.Equal((1, 1), HardMode.Account(new[] { 200 }, classes));
            // a class at 20,000: the spikes
            Assert.Equal((5, 2), HardMode.Account(new[] { 20000 }, classes));
            // every class at 8,000: the crown, even with none at 20,000
            Assert.Equal((12, 3), HardMode.Account(new[] { 8000, 8000, 9000 }, classes));
            // every class at 20,000: the sheen
            Assert.Equal((15, 4), HardMode.Account(new[] { 20000, 25000, 20000 }, classes));
            // not every class yet: still the spikes
            Assert.Equal(2, HardMode.Account(new[] { 20000, 20000 }, classes).Stage);
        }

        [Fact]
        public void TheStatCarriesTheCharacterStageAndMarks()
        {
            var v = HardMode.StatValue(true, 2, 23);
            Assert.Equal(1, v & 1);
            Assert.Equal(2, (v >> 1) & 7);
            Assert.Equal(23, v >> 4);
            Assert.Equal(0, HardMode.StatValue(false, 0, 0));
        }

        [Fact]
        public void FameIsHalfAgainLastOfAll()
        {
            Assert.Equal(500, FameStats.HardModeBonus(1000));
            Assert.Equal(0, FameStats.HardModeBonus(1));
        }

        [Fact]
        public void TheSealIsSavedAndTakenOff()
        {
            var data = new ItemData { Stack = 3, MaxStack = 10, Sealed = 7 };
            var back = ItemData.CreateData(data.GetData());
            Assert.Equal(7, back.Sealed);

            var unsealed = HardModeRules.Unseal(back);
            Assert.Null(unsealed.Sealed);
            Assert.Equal(3, unsealed.Stack);
            // the original is left as it was (data may be shared)
            Assert.Equal(7, back.Sealed);

            // a seal and nothing else: no data at all once it's off
            Assert.Null(HardModeRules.Unseal(new ItemData { Sealed = 7 }));
            // nothing sealed: the same data back
            var plain = new ItemData { Stack = 1 };
            Assert.Same(plain, HardModeRules.Unseal(plain));
            Assert.Null(HardModeRules.Unseal(null));
            // an unsealed item's data says nothing of a seal
            Assert.DoesNotContain("Sealed", plain.GetData());
        }

        // The only items it buys; the XP Boosters beside them on the Specials' stalls are refused
        [Fact]
        public void ItBuysOnlyBackpacksAndLootDropPotions()
        {
            Assert.True(HardModeRules.MayBuyItem("Backpack"));
            Assert.True(HardModeRules.MayBuyItem("Loot Drop Potion"));
            Assert.False(HardModeRules.MayBuyItem("XP Booster"));
            Assert.False(HardModeRules.MayBuyItem("Health Potion"));
        }

        // The Broker keeps half of its sales in either currency; everyone else's tax is as it was
        [Fact]
        public void ItsSalesAreTaxedAtHalf()
        {
            var hard = new Shared.database.market.DbMarketData { Tax = Marketplace.HardModeTaxPercent, HardChar = 7, Currency = CurrencyType.Gold };
            Assert.Equal(50, Marketplace.Tax(hard));
            Assert.Equal(5, Marketplace.Tax(new Shared.database.market.DbMarketData { Currency = CurrencyType.Fame }));
            Assert.Equal(10, Marketplace.Tax(new Shared.database.market.DbMarketData { Currency = CurrencyType.Gold }));
            Assert.Equal(101, Marketplace.Net(201, 50));
            Assert.Equal(5_000_000, Marketplace.Net(Marketplace.MaxPrice, 50));
        }

        // The potion stacks are slots 254 and 255, past the inventory's 28: a swap with one is
        // allowed, not an exception (2.7.3 threw on every potion dragged onto or out of them).
        [Theory]
        [InlineData(4, 254)]
        [InlineData(4, 255)]
        [InlineData(254, 5)]
        [InlineData(255, 5)]
        public void ThePotionStacksAreNotInventorySlots(int from, int to)
        {
            var player = (Player)RuntimeHelpers.GetUninitializedObject(typeof(Player));
            typeof(Player).GetProperty(nameof(Player.Inventory)).SetValue(player, new Inventory(null));
            Assert.Null(HardModeRules.CheckSwap(player, player, player, from, to, out var seal));
            Assert.False(seal);
        }

        [Fact]
        public void ClassStatsKeepTheBestHardModeFame()
        {
            var entry = JsonConvert.DeserializeObject<DbClassStatsEntry>("{\"BestFame\":40,\"BestLevel\":20}");
            Assert.Equal(0, entry.HardBest);
            entry.HardBest = 4500;
            var back = JsonConvert.DeserializeObject<DbClassStatsEntry>(JsonConvert.SerializeObject(entry));
            Assert.Equal(4500, back.HardBest);
        }
    }
}
