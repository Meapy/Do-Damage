using System.Linq;
using Shared;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.objects.containers
{
    internal class GiftChest : Container
    {
        public GiftChest(GameServer manager, ushort id) : base(manager, id)
        { }

        // Takes a gift that's leaving for the player off the record it's kept in, in the transaction
        // of the move. False: it isn't there, and nothing may move.
        public virtual bool Release(Player player, Item item, ITransaction transaction)
        {
            player.GameServer.Database.RemoveGift(player.Client.Account, item.ObjectType, transaction);
            return true;
        }

        public override void Tick(ref TickTime time)
        {
            // emptied in the vault, it takes the next gifts waiting for room rather than closing
            if (World is VaultWorld vault && Inventory != null && Inventory.All(i => i == null))
                Refill(vault);
            base.Tick(ref time);
        }

        protected virtual void Refill(VaultWorld vault) => vault.Refill(this);
    }

    // The reward chest in the vault's Hard Mode court: what the Hard Mode character visiting earned
    // itself (DbChar.HardGifts), which it alone takes out (HardModeRules). Otherwise a gift chest.
    internal class HardGiftChest : GiftChest
    {
        // open, with rewards in it, and closed (Containers.xml)
        public const ushort OpenType = 0x0745, ClosedType = 0x0746;

        public HardGiftChest(GameServer manager) : base(manager, OpenType)
        { }

        protected override void Refill(VaultWorld vault)
        {
            if (vault.Client?.Player is { } player)
                vault.ShowRewards(player);
        }

        public override bool Release(Player player, Item item, ITransaction transaction) =>
            player.GameServer.Database.RemoveHardGift(player.Client.Character, item.ObjectType, transaction);
    }
}
