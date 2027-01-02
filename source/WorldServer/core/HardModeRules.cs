using System;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds.impl;

namespace WorldServer.core
{
    // What a Hard Mode character may not do, and why (docs/plans/hard-mode.md; what it gains is
    // Shared.resources.HardMode). Self-found: nothing from another player, nothing out of any vault,
    // no public bag; its own loot bags and the bags it drops are tied to it (Container.BagChar).
    // Anything it puts in its vault is sealed to it (ItemData.Sealed) until it dies: it can take it
    // back out, and nobody else can. The quest and community goal rewards it earned itself wait in a
    // reward chest of its own there (HardGiftChest).
    // On the Marketplace it sells and doesn't buy, and the Broker keeps Marketplace.HardModeTaxPercent.
    public static class HardModeRules
    {
        public const string NoTrade = "Hard Mode: this character can't trade.";
        public const string TheyNoTrade = "Hard Mode characters can't trade.";
        public const string NoMarket = "Hard Mode: this character can sell on the Marketplace, not buy.";
        public const string NotListedByIt = "Hard Mode: this character collects only what it listed itself.";
        public const string ListedByHard = "Listed by a Hard Mode character: only that character can collect it while it lives.";
        public const string NoShop = "Hard Mode: the only items this character can buy are Backpacks and Loot Drop Potions.";
        public const string OneLootBoost = "Hard Mode: only one loot boost at a time. Use this when the one running ends.";
        public const string NoForge = "Hard Mode: this character forges and imprints only with what it carries.";
        public const string NoTake = "Hard Mode: this character takes out of the vault only what it put in and the rewards it earned itself.";
        public const string TakeFirst = "Hard Mode: take it out of the vault before using it.";
        public const string NoBag = "Hard Mode: this character uses only the bags it found or dropped.";
        public const string NoStorage = "Hard Mode: this character can put things in, not take them out.";
        public const string NoKeyPets = "Hard Mode: this character can't use the Key & Pet Storage.";
        public const string Sealed = "Sealed by a Hard Mode character: it's freed when that character dies.";
        public const string OwnChest = "Hard Mode: this character's items go in the Hard Mode chests, in the court east of your vault.";
        public const string NotHardChest = "Hard Mode chests hold only what your Hard Mode characters put in them.";
        public const string NotYours = "That bag belongs to a Hard Mode character.";
        public const string NoRevive = "Hard Mode: nothing saves this character from death.";
        public const string DiesHere = "Hard Mode: you aren't sent home if you fall here. A death in this fight is final.";

        // The fights that send the defeated back to the Nexus (World.DefeatToNexus) but kill a Hard
        // Mode character for good: the Crucible and the Battle Arena. Staff's Admin Arena (an event)
        // still sends it home.
        public static bool DiesIn(worlds.World world) =>
            world.DefeatToNexus && (world is worlds.impl.crucible.CrucibleWorld || world is worlds.impl.doomed.DoomedBattleArena);

        // What a Hard Mode character may buy: vault chests, the guild's upgrades, and of items only
        // BuyableItems (the Bazaar's; a player's market stall is the Marketplace's)
        private static readonly string[] BuyableItems = { "Backpack", "Loot Drop Potion" };

        public static bool MayBuyItem(string objectId) => Array.IndexOf(BuyableItems, objectId) >= 0;

        public static bool MayBuy(objects.vendors.SellableObject sold, Shared.resources.XmlData data) =>
            sold is objects.vendors.ClosedVaultChest || sold is objects.vendors.GuildMerchant
            || sold is objects.vendors.NexusMerchant m && data.Items.TryGetValue((ushort)m.Type, out var item) && MayBuyItem(item.ObjectId);

        // What a Hard Mode character's own chance of an item is multiplied by, before the boosts
        // (Loots): more for a white bag's item and for the Necromantic Relic (an ethereal bag's)
        public static double DropRate(Shared.resources.Item item) =>
            item.BagType == 6 ? Shared.resources.HardMode.WhiteBagMultiplier
            : item.ObjectId == resurrection.BossResurrection.RelicId ? Shared.resources.HardMode.RelicMultiplier
            : 1;

        // The items this character may have sealed at once: twice as many while its pass is Gilded.
        // Once that season ends, what's over stays its own, and nothing more goes in until there's room.
        public static int VaultSpace(Player player) => Shared.resources.HardMode.VaultSpaceFor(player.Pass?.IsGilded == true);

        private static string VaultFull(int space) => $"Hard Mode: this character's vault space is full ({space} items).";

        // the items sealed to this character in its vault's chests
        public static int SealedCount(Player player)
        {
            if (player.World is not VaultWorld v)
                return 0;
            var id = player.Client.Character.CharId;
            var n = 0;
            foreach (var chest in v.VaultChests)
                for (var i = 0; i < chest.Inventory.Length; i++)
                    if (chest.Inventory[i] != null && chest.Inventory.Data[i]?.Sealed == id)
                        n++;
            return n;
        }

        // a bag only this character may touch, or no such tie (0)
        public static int BagCharFor(Player player) => player.IsHardMode ? player.Client.Character.CharId : 0;

        // the account's own vault chests in its vault (VaultWorld), the only storage a Hard Mode
        // character puts things in
        public static bool IsOwnVaultChest(Player player, Entity e) =>
            e is Container c && player.World is VaultWorld v && v.AccountId == player.AccountId && v.VaultChests.Contains(c);

        // one of those in the vault's Hard Mode section
        public static bool IsHardChest(Entity e) => e is Container c && c.ObjectType == HardVault.ChestType;

        // the reward chest of the very character playing (its BagChar)
        public static bool IsOwnRewardChest(Player player, Entity e) =>
            player.IsHardMode && e is HardGiftChest c && c.BagChar == player.Client.Character.CharId;

        // any storage: vault chests (own or the Nexus's), gift chests, the special chest, the guild
        // vault; not a loot bag, nor the player
        public static bool IsStorage(Entity e) =>
            e is Container c && (c.DbLink != null || c is GiftChest || c is SpecialChest || c.ObjectType == 0x504);

        // May this player take from this container (or use what's in it)? A bag tied to a Hard Mode
        // character is that character's alone; a Hard Mode character takes only from its own bags.
        // putting: a swap, where a Hard Mode character may reach its own vault chests to put things
        // in and take its own back (CheckSwap refuses the rest), and its reward chest to empty it.
        public static bool MayOpen(Player player, Entity e, out string why, bool putting = false)
        {
            why = null;
            if (e == player || e is not Container c)
                return true;
            if (c.BagChar != 0 && c.BagChar != player.Client.Character.CharId)
            {
                why = NotYours;
                return false;
            }
            if (!player.IsHardMode)
                return true;
            if (putting && (IsOwnVaultChest(player, c) || IsOwnRewardChest(player, c)))
                return true;
            if (IsStorage(c))
            {
                why = NoTake;
                return false;
            }
            if (c.BagChar != player.Client.Character.CharId)
            {
                why = NoBag;
                return false;
            }
            return true;
        }

        // May this player use the item in this slot of this container (UseItem)? As taking it.
        public static bool MayUseFrom(Player player, Entity e, int slot, out string why)
        {
            if (e == player)
            {
                why = null;
                return true;
            }
            if (!MayOpen(player, e, out why))
            {
                if (IsOwnRewardChest(player, e) || IsOwnVaultChest(player, e) && Own(player, DataIn(((IContainer)e).Inventory, slot)))
                    why = TakeFirst;
                return false;
            }
            if (IsStorage(e) && e is IContainer store && slot >= 0 && slot < store.Inventory.Length &&
                SealHolds(player, store.Inventory.Data[slot]))
            {
                why = Sealed;
                return false;
            }
            return true;
        }

        // Sealed by the very character playing, which may take it back.
        public static bool Own(Player player, ItemData data) =>
            player.IsHardMode && data?.Sealed == player.Client.Character.CharId;

        // Sealed by a living character other than the one playing.
        private static bool Held(Player player, ItemData data) => !Own(player, data) && SealHolds(player, data);

        // Two things in storage that mustn't become one stack: sealed by different characters, so
        // that what a dead one left can't be taken out as a living one's own.
        public static bool SealsDiffer(Entity from, Entity to, ItemData a, ItemData b) =>
            IsStorage(from) && IsStorage(to) && a?.Sealed != b?.Sealed;

        // Can the item in this slot of storage leave it? Not while the Hard Mode character that
        // sealed it lives.
        public static bool SealHolds(Player player, ItemData data)
        {
            return data?.Sealed is int charId && Lives(player, charId);
        }

        // Whether this character of the player's account is alive.
        private static bool Lives(Player player, int charId)
        {
            var acc = player.Client?.Account;
            if (acc == null)
                return true;
            return player.GameServer.Database.Conn.SetContains("alive." + acc.AccountId, BitConverter.GetBytes(charId));
        }

        // Why this player can't have back an unsold item from the Marketplace, or null. hardChar: the
        // Hard Mode character that listed it (0: another). As the vault's seal: it's that character's
        // alone until it dies, and a Hard Mode character gets nothing any other listed.
        public static string MarketHolds(Player player, int hardChar)
        {
            if (player.IsHardMode)
                return hardChar == player.Client.Character.CharId ? null : NotListedByIt;
            return hardChar != 0 && Lives(player, hardChar) ? ListedByHard : null;
        }

        // The item in a slot a swap names, or null for one outside the inventory: the health and
        // magic potion stacks are slots 254 and 255 (Player.PotionStacks).
        public static Item ItemIn(Inventory inventory, int slot) =>
            slot >= 0 && slot < inventory.Length ? inventory[slot] : null;

        private static ItemData DataIn(Inventory inventory, int slot) =>
            slot >= 0 && slot < inventory.Data.Length ? inventory.Data[slot] : null;

        // An item swap (InvSwapHandler) between from and to. Returns why it's refused, or null.
        // Sets seal when the item going into a vault chest is to be sealed to the player.
        public static string CheckSwap(Player player, Entity from, Entity to, int slotFrom, int slotTo, out bool sealInto)
        {
            sealInto = false;
            var conFrom = (IContainer)from;
            var conTo = (IContainer)to;
            var itemFrom = ItemIn(conFrom.Inventory, slotFrom);
            var itemTo = ItemIn(conTo.Inventory, slotTo);

            var dataFrom = itemFrom == null ? null : DataIn(conFrom.Inventory, slotFrom);
            var dataTo = itemTo == null ? null : DataIn(conTo.Inventory, slotTo);

            if (!MayOpen(player, from, out var why, true) || !MayOpen(player, to, out why, true))
                return why;

            // a sealed item leaving storage for anywhere but storage, unless it's this character's own
            if (IsStorage(from) && !IsStorage(to) && Held(player, dataFrom))
                return Sealed;
            if (IsStorage(to) && !IsStorage(from) && Held(player, dataTo))
                return Sealed;

            // between the vault's sections: what a living character sealed stays in the Hard Mode
            // chests, and only a Hard Mode character's things go into them
            var hardFrom = IsHardChest(from);
            var hardTo = IsHardChest(to);
            if (hardFrom != hardTo)
            {
                if (hardFrom && Held(player, dataFrom) || hardTo && Held(player, dataTo))
                    return player.IsHardMode ? NoTake : Sealed;
                var (other, into) = hardTo ? (from, itemFrom) : (to, itemTo);
                if (into != null && !(player.IsHardMode && other == player))
                    return NotHardChest;
            }

            if (!player.IsHardMode)
                return null;

            var ownFrom = IsOwnVaultChest(player, from);
            var ownTo = IsOwnVaultChest(player, to);
            if (ownFrom && ownTo)
                return hardFrom == hardTo ? null // moving things round a section
                    : Own(player, hardFrom ? dataFrom : dataTo) ? OwnChest : NoTake;
            if (ownTo && !hardTo && itemFrom != null || ownFrom && !hardFrom && itemTo != null)
                return OwnChest;
            // out of the vault: only what this character put in
            if (ownFrom && itemFrom != null && !Own(player, dataFrom) || ownTo && itemTo != null && !Own(player, dataTo))
                return NoTake;
            if (ownTo && itemFrom != null)
                sealInto = true;
            else if (ownFrom && itemTo != null)
                sealInto = true;
            // so many items sealed at once (changing one of its own for another takes no more room)
            var space = VaultSpace(player);
            if (sealInto && (itemFrom == null || itemTo == null) && SealedCount(player) >= space)
                return VaultFull(space);
            return null;
        }

        // The data an item has once sealed to the player (a copy: data may be shared).
        public static ItemData Seal(Player player, ItemData data)
        {
            var sealedData = data == null ? new ItemData() : ItemData.CreateData(data.GetData());
            sealedData.Sealed = player.Client.Character.CharId;
            sealedData.SealedBy = new[] { (int)player.ObjectType, player.Level, player.Fame, 1 };
            return sealedData;
        }

        // The data an item has once it has left storage: no seal (an empty one is none at all).
        public static ItemData Unseal(ItemData data)
        {
            if (data?.Sealed == null)
                return data;
            var copy = ItemData.CreateData(data.GetData());
            copy.Sealed = null;
            copy.SealedBy = null;
            return copy.GetData() == new ItemData().GetData() ? null : copy;
        }
    }
}
