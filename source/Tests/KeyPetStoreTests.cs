using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.database;
using Shared.database.account;
using Shared.database.character.inventory;
using Shared.database.keypets;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Key & Pet Storage (Shared.database.keypets.KeyPetStore): items move between it and the
    // character whole or not at all, a pet keeps its food, and each half is upgraded by itself.
    public class KeyPetStoreTests : IClassFixture<MarketRedis>
    {
        private const ushort Pup = 0x1000, Key = 0x1001, Empty = 0xffff;

        private readonly IDatabase _db;
        private readonly KeyPetStore _store;

        public KeyPetStoreTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
            _store = new KeyPetStore(_db);
        }

        private static ushort[] Inv(params ushort[] items)
        {
            var inv = Enumerable.Repeat(Empty, 28).ToArray();
            items.CopyTo(inv, 4);
            return inv;
        }

        private MarketStore.Owner Player(params ushort[] items)
        {
            _db.StringSet("lock:1", "token");
            var (bytes, datas) = MarketStore.CharacterFields(Inv(items), new ItemData[28]);
            _db.HashSet("char.1.1", new[] { new HashEntry("items", bytes), new HashEntry("datas", datas) });
            return new MarketStore.Owner(1, "token", "char.1.1");
        }

        private ushort InSlot4() => BitConverter.ToUInt16((byte[])_db.HashGet("char.1.1", "items"), 8);

        [Fact]
        public void AStoredPetComesBackWithItsFood()
        {
            var me = Player(Pup);
            var fed = new ItemData { ObjectId = "Pup", PetXp = 1234, PetGrown = 1, PetTune = new[] { 1, -1, 0 } };
            var none = _store.Read(1, Pup);
            Assert.Empty(none.Datas);
            Assert.Equal(KeyPetStore.Result.Ok, _store.Move(me, none, new List<ItemData> { null, fed }, Inv(), new ItemData[28]));
            Assert.Equal(Empty, InSlot4());

            var kept = Assert.Single(_store.All(1));
            Assert.Equal((Pup, 2), (kept.Type, kept.Datas.Count));
            Assert.Null(kept.Datas[0]);
            Assert.Equal((1234, 1), (kept.Datas[1].PetXp, kept.Datas[1].PetGrown));
            Assert.Equal(new[] { 1, -1, 0 }, kept.Datas[1].PetTune);

            // the last copies out leave nothing behind
            Assert.Equal(KeyPetStore.Result.Ok, _store.Move(me, kept, new List<ItemData>(), Inv(Pup), new ItemData[28]));
            Assert.Equal(Pup, InSlot4());
            Assert.Empty(_store.All(1));
            Assert.False(_db.KeyExists(KeyPetStore.Key(1)));
        }

        [Fact]
        public void NothingMovesWhenTheStorageChangedOrTheAccountIsElsewhere()
        {
            var me = Player(Key);
            var one = new List<ItemData> { null };
            var before = _store.Read(1, Key);
            Assert.Equal(KeyPetStore.Result.Ok, _store.Move(me, before, one, Inv(Key), new ItemData[28]));
            // read before that move: taking the item twice from one reading is refused
            Assert.Equal(KeyPetStore.Result.Changed, _store.Move(me, before, one, Inv(), new ItemData[28]));
            Assert.Equal(Key, InSlot4());
            // the account is on another server now
            _db.StringSet("lock:1", "another");
            Assert.Equal(KeyPetStore.Result.NotOwner, _store.Move(me, _store.Read(1, Key), new List<ItemData>(), Inv(Key, Key), new ItemData[28]));
            Assert.Single(_store.Read(1, Key).Datas);
        }

        [Fact]
        public void EachHalfIsUpgradedByItself()
        {
            _db.HashSet("account.1", new[] { new HashEntry("fame", 6600), new HashEntry("credits", 150) });
            DbAccount Acc() => new DbAccount(_db, 1);
            Assert.Equal((1, 1), (Acc().StorageCapacity(KeyPetKind.Key), Acc().StorageCapacity(KeyPetKind.Pet)));
            for (var i = 0; i < 5; i++)
            {
                Assert.Equal(1000, Acc().StorageFamePrice(KeyPetKind.Key));
                Assert.Equal((KeyPetStore.Result.Ok, 5600 - 1000 * i), _store.Upgrade(1, KeyPetKind.Key, i, i, 1000, false));
            }
            // the sixth bought with fame costs twice as much; the pets' price hasn't moved
            Assert.Equal(2000, Acc().StorageFamePrice(KeyPetKind.Key));
            Assert.Equal(1000, Acc().StorageFamePrice(KeyPetKind.Pet));
            Assert.Equal((6, 1), (Acc().StorageCapacity(KeyPetKind.Key), Acc().StorageCapacity(KeyPetKind.Pet)));

            // gold doesn't count towards the fame price
            Assert.Equal((KeyPetStore.Result.Ok, 50), _store.Upgrade(1, KeyPetKind.Pet, 0, 0, UnlockPrices.StorageGold, true));
            Assert.Equal((2, 1000), (Acc().StorageCapacity(KeyPetKind.Pet), Acc().StorageFamePrice(KeyPetKind.Pet)));
            Assert.Equal(1600, Acc().Fame);
        }

        [Fact]
        public void AnUpgradeIsPaidOnceAndOnlyWhenThereIsEnough()
        {
            _db.HashSet("account.1", new[] { new HashEntry("fame", 1400), new HashEntry("credits", 99) });
            Assert.Equal((KeyPetStore.Result.Ok, 400), _store.Upgrade(1, KeyPetKind.Key, 0, 0, 1000, false));
            // a second press with the first one's reading
            Assert.Equal((KeyPetStore.Result.Changed, 400), _store.Upgrade(1, KeyPetKind.Key, 0, 0, 1000, false));
            Assert.Equal((KeyPetStore.Result.NotEnough, 400), _store.Upgrade(1, KeyPetKind.Key, 1, 1, 1000, false));
            Assert.Equal((KeyPetStore.Result.NotEnough, 99), _store.Upgrade(1, KeyPetKind.Pet, 0, 0, 100, true));
            Assert.Equal(2, new DbAccount(_db, 1).StorageCapacity(KeyPetKind.Key));
        }

        // Which items go in: the game's own data
        [Fact]
        public void KeysAndPetStonesGoInAndNothingElse()
        {
            var data = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData;
            KeyPetKind? Of(string id) => KeyPetStore.KindOf(data.Items[data.IdToObjectType[id]]);
            foreach (var key in new[] { "Elder Tomb Key", "Elder Lost Halls Key", "Ancient Ruins Key", "Shatters Enchanted Key" })
                Assert.Equal(KeyPetKind.Key, Of(key));
            // and what unlocks the way to a dungeon
            foreach (var unlock in new[] { "Vial of Pure Darkness", "Hash Cellar Incantation", "Doomed Cellar Incantation",
                "Oryx Sanctuary Key", "Wine Cellar Incantation", "Wine Cellar Key", "Sword Rune", "Shield Rune", "Helmet Rune" })
                Assert.Equal(KeyPetKind.Key, Of(unlock));
            foreach (var pet in new[] { "Grey Cat Generator", "Lil' Vesper Generator", "Lantern Wisp Generator", "Kitsune Spirit Generator" })
                Assert.Equal(KeyPetKind.Pet, Of(pet));
            // staff's permanent keys, piles of snowballs, summons, skins and potions
            foreach (var other in new[] { "GH1 Key", "icpk", "Snowball x 5", "Snowball x 1", "Purple Drake Egg", "Black Cat Skin Unlocker", "Potion of Life" })
                Assert.Null(Of(other));
            Assert.Null(KeyPetStore.KindOf(null));
            // every pet stone used up by its use has a place
            var kinds = data.Items.Values.GroupBy(KeyPetStore.KindOf).Where(g => g.Key != null).ToDictionary(g => g.Key, g => g.Count());
            Assert.True(kinds[KeyPetKind.Key] > 100 && kinds[KeyPetKind.Pet] > 150, $"{kinds[KeyPetKind.Key]} keys, {kinds[KeyPetKind.Pet]} pets");
        }
    }
}
