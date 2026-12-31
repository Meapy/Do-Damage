using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.database.character;
using Shared.database.character.inventory;
using WorldServer.core.commands.doomed;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.net.handlers
{
    // The vault window (the Rust client): every item in the account's vault chests and gift
    // chests, so players needn't walk from chest to chest to find one. Nothing here moves an item. In their own vault
    // the chests' live contents are sent, with each chest's object id and where it stands: the
    // window moves items with ordinary InvSwaps, which InvSwapHandler allows from anywhere in the
    // vault for its owner's own chests (OwnVaultSwap). Elsewhere what Redis holds
    // (ForgeVault.Peek), which the vault keeps current by saving a chest on every change.
    public class VaultContentsHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.VAULT_CONTENTS_REQUEST;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            if (client.Player != null)
                Send(client.Player);
        }

        public static void Send(Player player)
        {
            var vault = ForgeVault.Peek(player);
            var count = vault?.ChestCount ?? 0;
            var chests = Enumerable.Repeat((-1, -1f, -1f, false), count).ToList();
            var items = new List<(ushort, byte, ushort, int[])>();
            var seals = new List<(ushort, byte, int[], bool)>();
            var shiny = new List<(ushort, byte, string)>();
            var live = player.World is VaultWorld v && v.AccountId == player.AccountId ? v.VaultChests : new List<Container>();
            for (var c = 0; c < live.Count && c < count; c++)
            {
                chests[c] = (live[c].Id, live[c].X, live[c].Y, false);
                var inv = live[c].Inventory;
                for (var s = 0; s < inv.Length && s < 8; s++)
                    if (inv[s] != null)
                    {
                        var data = s < inv.Data.Length ? inv.Data[s] : null;
                        items.Add(((ushort)c, (byte)s, inv[s].ObjectType, data?.Imprints));
                        if (data?.Sealed != null)
                            seals.Add(((ushort)c, (byte)s, data.SealedBy, HardModeRules.Own(player, data)));
                        if (data?.IsShiny == true)
                            shiny.Add(((ushort)c, (byte)s, data.GetData()));
                    }
            }
            foreach (var i in vault?.All().Where(i => i.Chest >= live.Count) ?? Enumerable.Empty<(int Chest, int Slot, ushort Type, ItemData Data)>())
            {
                items.Add(((ushort)i.Chest, (byte)i.Slot, i.Type, i.Data?.Imprints));
                if (i.Data?.Sealed != null)
                    seals.Add(((ushort)i.Chest, (byte)i.Slot, i.Data.SealedBy, HardModeRules.Own(player, i.Data)));
                if (i.Data?.IsShiny == true)
                    shiny.Add(((ushort)i.Chest, (byte)i.Slot, i.Data.GetData()));
            }

            // The gift chests after them: in the vault the ones still holding something (you can
            // only take from them, InvSwapHandler.ValidateEntities), then the gifts waiting for room
            // in them, which come out as gift chests are emptied (VaultWorld.Refill); elsewhere the
            // account's gifts. Gifts without a chest go eight to a chest with no object id.
            // A Hard Mode character's own rewards the same way, first of each kind and marked as its
            // section's (Hard).
            ushort[] waiting, waitingHard;
            var hardGifts = new HashSet<int>();
            if (player.World is VaultWorld own && own.AccountId == player.AccountId)
            {
                own.ShowRewards(player);
                var reward = own.RewardChest;
                if (reward?.World == own && reward.Inventory.Any(i => i != null))
                {
                    hardGifts.Add(chests.Count);
                    chests.Add((reward.Id, reward.X, reward.Y, true));
                    for (var s = 0; s < reward.Inventory.Length && s < 8; s++)
                        if (reward.Inventory[s] != null)
                            items.Add(((ushort)(chests.Count - 1), (byte)s, reward.Inventory[s].ObjectType, null));
                }
                waitingHard = own.WaitingRewards(player).ToArray();
                // a chest just emptied takes its next gifts now, not at the next tick
                foreach (var g in own.GiftChests.Where(g => g.World == own && g.Inventory.All(i => i == null)))
                    own.Refill(g);
                foreach (var g in own.GiftChests.Where(g => g.World == own && g.Inventory.Any(i => i != null)))
                {
                    var c = chests.Count;
                    chests.Add((g.Id, g.X, g.Y, true));
                    for (var s = 0; s < g.Inventory.Length && s < 8; s++)
                        if (g.Inventory[s] != null)
                            items.Add(((ushort)c, (byte)s, g.Inventory[s].ObjectType, null));
                }
                waiting = own.WaitingGifts().ToArray();
            }
            else
            {
                player.Client.Account.Reload("gifts");
                waiting = player.Client.Account.Gifts;
                waitingHard = Array.Empty<ushort>();
                if (player.IsHardMode)
                {
                    player.Client.Character.Reload(HardGifts.Field);
                    waitingHard = player.Client.Character.HardGifts;
                }
            }
            void Waiting(ushort[] gifts, bool own)
            {
                for (var i = 0; i < gifts.Length; i++)
                {
                    if (i % 8 == 0)
                    {
                        if (own)
                            hardGifts.Add(chests.Count);
                        chests.Add((-1, -1f, -1f, true));
                    }
                    items.Add(((ushort)(chests.Count - 1), (byte)(i % 8), gifts[i], null));
                }
            }
            Waiting(waitingHard, true);
            Waiting(waiting, false);
            var hard = player.Client.Account.HardVaults;
            player.Client.SendPacket(new VaultContents()
            {
                Chests = chests.ToArray(),
                Items = items.ToArray(),
                Hard = chests.Select((_, i) => i < count ? hard.Contains(i) : hardGifts.Contains(i)).ToArray(),
                Seals = seals.ToArray(),
                Shiny = shiny.ToArray()
            });
        }
    }

    // The vault window's button on an empty chest: to the Hard Mode section, or back
    // (VaultWorld.MoveChest). Answered by the vault as it is then.
    public class VaultChestMoveHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.VAULT_CHEST_MOVE;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var chest = rdr.ReadUInt16();
            var hard = rdr.ReadBoolean();
            var player = client.Player;
            if (player?.World is not VaultWorld vault)
                return;
            var error = vault.MoveChest(player, chest, hard);
            if (error != null)
                player.SendError(error);
            VaultContentsHandler.Send(player);
        }
    }
}
