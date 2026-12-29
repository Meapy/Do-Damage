using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core.objects.inventory;
using Xunit;

namespace Tests
{
    // Where a trade's items go (TradeRules): all of them somewhere, or the trade doesn't happen.
    public class TradeRulesTests
    {
        private const int Sword = 1, Ring = 9;

        private static Item Of(int slotType)
        {
            var item = (Item)RuntimeHelpers.GetUninitializedObject(typeof(Item));
            item.SlotType = slotType;
            return item;
        }

        // four equipment slots, then the inventory (`slots` in all, `taken` of the inventory full)
        private static (bool Fits, Item[] Got, ItemData[] Data) Place(List<(Item, ItemData)> gives, int slots, int taken, bool ringOn = true)
        {
            var types = new[] { Sword, 2, 3, Ring }.Concat(Enumerable.Repeat(0, 24)).ToArray();
            var got = new Item[28];
            var data = new ItemData[28];
            var held = Of(Sword);
            for (var i = 0; i < 4 + taken; i++)
                if (i != 3 || ringOn)
                    got[i] = held;
            var fits = TradeRules.Place(gives, types, slots, i => got[i] == null, (i, item, d) => (got[i], data[i]) = (item, d));
            return (fits, got, data);
        }

        [Fact]
        public void ItemsKeepTheirOwnData()
        {
            var gives = new List<(Item, ItemData)> { (Of(Sword), new ItemData { ObjectId = "a" }), (Of(Ring), new ItemData { ObjectId = "b" }) };
            var (fits, got, data) = Place(gives, 12, 6);
            Assert.True(fits);
            Assert.Same(gives[0].Item1, got[10]);
            Assert.Equal("a", data[10].ObjectId);
            Assert.Same(gives[1].Item1, got[11]);
            Assert.Equal("b", data[11].ObjectId);
        }

        [Fact]
        public void NoRoomForOneOfThemRefusesTheTrade()
        {
            var gives = new List<(Item, ItemData)> { (Of(Sword), null), (Of(Ring), null) };
            Assert.False(Place(gives, 12, 7).Fits);
            Assert.True(Place(gives, 20, 7).Fits); // a backpack
        }

        [Fact]
        public void AFreeEquipmentSlotTakesOnlyItsOwnKind()
        {
            Assert.True(Place(new List<(Item, ItemData)> { (Of(Ring), null) }, 12, 8, ringOn: false).Fits);
            Assert.False(Place(new List<(Item, ItemData)> { (Of(Sword), null) }, 12, 8, ringOn: false).Fits);
        }

        [Fact]
        public void NothingGivenFitsAnywhere() => Assert.True(Place(new List<(Item, ItemData)>(), 12, 8).Fits);
    }
}
