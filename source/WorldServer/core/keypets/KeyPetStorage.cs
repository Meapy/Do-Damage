using System.Collections.Generic;
using System.Linq;
using Shared.database;
using Shared.database.character.inventory;
using Shared.database.keypets;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.keypets
{
    // The Key & Pet Storage (the object of that class in the vault and the guild halls from level 3,
    // the Rust client's keypets.rs): an account's dungeon keys and pet stones, kept apart from its
    // vault. It holds 1 of each key and 1 of each pet; an upgrade of either half, for fame or gold
    // (Shared.database.UnlockPrices), holds 1 more of everything in that half. A stone keeps its
    // pet's food, sizes and tuning. Items are used from the inventory, not from here.
    //
    // Everything is read from Redis for each act and written back with the inventory in one script
    // (KeyPetStore), so nothing is doubled or lost if the server stops halfway.
    //
    // A Hard Mode character neither puts in nor takes out: what it stores in its vault is sealed to
    // it, and this would be a way round the seal. It may buy the upgrades.
    public static class KeyPetStorage
    {
        public const byte ActAsk = 0;
        // the item in inventory slot `at`
        public const byte ActStore = 1;
        // copy `at` of an item kept
        public const byte ActTake = 2;
        // all of the inventory's keys, or pets (`at`: KeyPetKind)
        public const byte ActStoreAll = 3;
        // one more of each key, or pet (`at`), at the price seen
        public const byte ActUpgradeFame = 4;
        public const byte ActUpgradeGold = 5;

        private const string Failed = "The storage didn't answer: nothing was changed. Try again.";

        // the slots items come from and go to: the 8 below the equipment, and the backpack's
        private static IEnumerable<int> Slots(Player player) => Enumerable.Range(4, player.HasBackpack ? 16 : 8);

        private static KeyPetStore Store(Player player) => new KeyPetStore(player.GameServer.Database.Conn);

        private static string Noun(KeyPetKind kind) => kind == KeyPetKind.Pet ? "pet" : "key";

        public static KeyPets Act(Player player, byte action, ushort item, int at, int price)
        {
            var (ok, message) = (true, "");
            try
            {
                if (action != ActAsk)
                    (ok, message) = Refusal(player, action) is { } why ? (false, why) : Do(player, action, item, at, price);
                return State(player, ok, message);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Key & Pet Storage: act {action} failed for <{player.Name} {player.AccountId}>: {e.Message}");
                return new KeyPets { Ok = false, Message = Failed, Items = System.Array.Empty<(ushort, string)>() };
            }
        }

        private static string Refusal(Player player, byte action)
        {
            // where one stands: the window is only opened there
            if (player.World is not VaultWorld && player.World is not GuildHallWorld)
                return "The Key & Pet Storage is in your vault.";
            if (player.TradeTarget != null)
                return "Finish your trade first.";
            if (player.IsHardMode && action is (ActStore or ActTake or ActStoreAll))
                return HardModeRules.NoKeyPets;
            return null;
        }

        private static (bool, string) Do(Player player, byte action, ushort item, int at, int price)
        {
            switch (action)
            {
                case ActStore:
                    return Put(player, at, item);
                case ActTake:
                    return Take(player, item, at);
                case ActStoreAll:
                    return PutAll(player, at == 1 ? KeyPetKind.Pet : KeyPetKind.Key);
                case ActUpgradeFame:
                case ActUpgradeGold:
                    return Upgrade(player, at == 1 ? KeyPetKind.Pet : KeyPetKind.Key, price, action == ActUpgradeGold);
                default:
                    return (false, "The storage can't do that.");
            }
        }

        // The storage as it is, for the window.
        private static KeyPets State(Player player, bool ok, string message)
        {
            var acc = player.Client.Account;
            (int, int, int) Half(KeyPetKind kind)
            {
                acc.ReloadStorage(kind);
                return (acc.StorageCapacity(kind), acc.StorageFamePrice(kind), UnlockPrices.StorageGold);
            }
            var items = player.GameServer.Resources.GameData.Items;
            return new KeyPets
            {
                Ok = ok,
                Message = message,
                Keys = Half(KeyPetKind.Key),
                Pets = Half(KeyPetKind.Pet),
                Items = Store(player).All(acc.AccountId).Where(c => items.ContainsKey(c.Type))
                    .SelectMany(c => c.Datas.Select(d => (c.Type, d?.GetData() ?? ""))).ToArray()
            };
        }

        // The character's items and data as its record will hold them, `slot` changed to this item.
        private static (ushort[] Items, ItemData[] Datas) With(Player player, int slot, Item item, ItemData data)
        {
            player.SaveToCharacter();
            var items = player.Inventory.GetItemTypes();
            var datas = player.Inventory.Data.GetDatas();
            items[slot] = item?.ObjectType ?? 0xffff;
            datas[slot] = data;
            return (items, datas);
        }

        private static void Set(Player player, int slot, Item item, ItemData data)
        {
            player.Inventory[slot] = item;
            player.Inventory.Data[slot] = data;
            player.SaveToCharacter();
        }

        private static string Describe(KeyPetStore.Result r) => r switch
        {
            KeyPetStore.Result.NotOwner => "Your character is busy elsewhere: try again in a moment.",
            KeyPetStore.Result.Changed => "Your storage changed meanwhile: look again.",
            _ => Failed
        };

        // One item in: whether it went, whether it was the lack of room that kept it out, and what to say.
        private static (bool Ok, bool Full, string Message) PutOne(Player player, int slot)
        {
            var item = player.Inventory[slot];
            if (KeyPetStore.KindOf(item) is not { } kind)
                return (false, false, "The storage takes only pets, dungeon keys, and what unlocks a dungeon: Vials, incantations and runes.");
            var acc = player.Client.Account;
            var store = Store(player);
            var was = store.Read(acc.AccountId, item.ObjectType);
            var holds = acc.StorageCapacity(kind);
            if (was.Datas.Count >= holds)
                return (false, true, $"Your storage holds {holds} of each {Noun(kind)}: upgrade it to put in another {item.DisplayName}.");
            var copies = was.Datas.Append(player.Inventory.Data[slot]).ToList();
            var (items, datas) = With(player, slot, null, null);
            var r = store.Move(MarketStore.Of(acc, player.Client.Character), was, copies, items, datas);
            if (r != KeyPetStore.Result.Ok)
                return (false, false, Describe(r));
            Set(player, slot, null, null);
            StaticLogger.Instance.Info($"Key & Pet Storage: <{player.Name} {acc.AccountId}> put in {item.ObjectId} ({copies.Count}/{holds})");
            return (true, false, $"{item.DisplayName} is in your storage.");
        }

        private static (bool, string) Put(Player player, int slot, ushort expected)
        {
            if (!Slots(player).Contains(slot) || player.Inventory[slot] is not { } item || item.ObjectType != expected)
                return (false, "Pick a key or a pet from your inventory.");
            player.Client.Account.ReloadStorage(KeyPetStore.KindOf(item) ?? KeyPetKind.Key);
            var (ok, _, message) = PutOne(player, slot);
            return (ok, message);
        }

        private static (bool, string) PutAll(Player player, KeyPetKind kind)
        {
            player.Client.Account.ReloadStorage(kind);
            var (put, full) = (0, 0);
            foreach (var slot in Slots(player).Where(s => KeyPetStore.KindOf(player.Inventory[s]) == kind).ToList())
            {
                var (ok, noRoom, message) = PutOne(player, slot);
                if (ok)
                    put++;
                else if (noRoom)
                    full++;
                else
                    return (false, message);
            }
            string Count(int n) => $"{n} {Noun(kind)}{(n == 1 ? "" : "s")}";
            if (put == 0)
                return (false, full == 0 ? $"You have no {Noun(kind)}s with you." : $"There's no room for the {Noun(kind)}s you have with you: upgrade the storage to hold more of each.");
            return (true, full == 0 ? $"Stored {Count(put)}." : $"Stored {Count(put)}: no room for {full} more.");
        }

        private static (bool, string) Take(Player player, ushort type, int copy)
        {
            if (!player.GameServer.Resources.GameData.Items.TryGetValue(type, out var item))
                return (false, "The storage doesn't have that.");
            var acc = player.Client.Account;
            var store = Store(player);
            var was = store.Read(acc.AccountId, type);
            if (copy < 0 || copy >= was.Datas.Count)
                return (false, $"You have no {item.DisplayName} in your storage.");
            var slot = Slots(player).Where(s => player.Inventory[s] == null).DefaultIfEmpty(-1).First();
            if (slot < 0)
                return (false, "Your inventory is full.");
            var data = was.Datas[copy];
            var copies = was.Datas.Where((_, i) => i != copy).ToList();
            var (items, datas) = With(player, slot, item, data);
            var r = store.Move(MarketStore.Of(acc, player.Client.Character), was, copies, items, datas);
            if (r != KeyPetStore.Result.Ok)
                return (false, Describe(r));
            Set(player, slot, item, data);
            StaticLogger.Instance.Info($"Key & Pet Storage: <{player.Name} {acc.AccountId}> took out {item.ObjectId} ({copies.Count} left)");
            return (true, $"{item.DisplayName} is in your inventory.");
        }

        private static (bool, string) Upgrade(Player player, KeyPetKind kind, int seen, bool gold)
        {
            var acc = player.Client.Account;
            acc.ReloadStorage(kind);
            var price = gold ? UnlockPrices.StorageGold : acc.StorageFamePrice(kind);
            var unit = gold ? "gold" : "fame";
            if (seen != price)
                return (false, $"Holding one more of each {Noun(kind)} costs {price:N0} {unit}: look again.");
            var (r, left) = Store(player).Upgrade(acc.AccountId, kind, acc.StorageLevel(kind), acc.StorageBoughtWithFame(kind), price, gold);
            if (r is KeyPetStore.Result.Ok or KeyPetStore.Result.NotEnough)
            {
                if (gold)
                {
                    acc.StoredCredits(left);
                    player.Credits = left;
                }
                else
                {
                    acc.StoredFame(left);
                    player.CurrentFame = left;
                }
            }
            if (r == KeyPetStore.Result.NotEnough)
                return (false, $"Holding one more of each {Noun(kind)} costs {price:N0} {unit}, and you have {left:N0}.");
            if (r != KeyPetStore.Result.Ok)
                return (false, Describe(r));
            acc.ReloadStorage(kind);
            StaticLogger.Instance.Info($"Key & Pet Storage: <{player.Name} {acc.AccountId}> holds {acc.StorageCapacity(kind)} of each {Noun(kind)} now, for {price} {unit}");
            return (true, $"Your storage holds {acc.StorageCapacity(kind)} of each {Noun(kind)} now.");
        }
    }
}
