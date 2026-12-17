using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.database.character.inventory;
using Shared.logger;
using Shared.resources;
using WorldServer.core.miscfile;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;
using static WorldServer.core.commands.Command;
using System.Reflection.Metadata;
using WorldServer.core.worlds;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.net.datas;
using WorldServer.logic;

namespace WorldServer.core.net.handlers
{
    public class InvSwapHandler : IMessageHandler
    {
        private const ushort SOULBOUND_LOOT_BAG_TYPE = 0x0503;
        private static readonly string[] StackableItems = new string[] { "Magic Dust", "Glowing Shard", "Frozen Coin" };

        public override MessageId MessageId => MessageId.INVSWAP;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime tickTime)
        {
            var time = rdr.ReadInt32();
            var position = Position.Read(rdr);
            var slotObj1 = ObjectSlot.Read(rdr);
            var slotObj2 = ObjectSlot.Read(rdr);

            Handle(client.Player, client.Player.World.GetEntity(slotObj1.ObjectId), client.Player.World.GetEntity(slotObj2.ObjectId), slotObj1.SlotId, slotObj2.SlotId);
        }

        private void Handle(Player player, Entity from, Entity to, int slotFrom, int slotTo)
        {
            if (player == null || player.Client == null || player.World == null)
                return;

            if (player.World is DailyQuestWorld)
            {
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.SendInfo("You cannot swap inventory items inside the Marketplace!");
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            if (!ValidateEntities(player, from, to) || player.TradeTarget != null)
            {
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            var conFrom = (IContainer)from;
            var conTo = (IContainer)to;

            // Hard Mode: its own bags only, nothing out of storage but what it put there, and a sealed
            // item stays in it for everyone else while its character lives (HardModeRules)
            var hardWhy = HardModeRules.CheckSwap(player, from, to, slotFrom, slotTo, out var sealInto);
            if (hardWhy != null)
            {
                player.SendError(hardWhy);
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // the Nexus's shared vault chests: guests put items in but don't take them out
            var nexusFrom = NexusWorld.IsVaultChest(from);
            var nexusTo = NexusWorld.IsVaultChest(to);
            if (nexusFrom != nexusTo && !NexusWorld.MayTakeFromVault(player) &&
                (nexusFrom ? conFrom.Inventory[slotFrom] : conTo.Inventory[slotTo]) != null)
            {
                player.SendError(NexusWorld.GUEST_VAULT_REFUSAL);
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // taking one out of a potion stack: into an empty inventory or backpack slot
            if (from == player)
                foreach (var stack in player.PotionStacks)
                    if (stack.Slot == slotFrom)
                    {
                        var last = player.HasBackpack ? InventoryConstants.SWAP_FIRST : 12;
                        if (to != player || slotTo < 4 || slotTo >= last || player.Inventory[slotTo] != null || stack.Count <= 0)
                        {
                            to.ForceUpdate(slotTo);
                            player.Client.SendPacket(new InvResult() { Result = 1 });
                            return;
                        }
                        var popTrans = player.Inventory.CreateTransaction();
                        popTrans[slotTo] = stack.Item;
                        if (Inventory.Execute(popTrans))
                            stack.Count--;
                        player.Client.SendPacket(new InvResult() { Result = 0 });
                        return;
                    }

            // check if stacking operation
            if (to == player)
            {
                foreach (var stack in player.PotionStacks)
                    if (stack.Slot == slotTo)
                    {
                        var stackTrans = conFrom.Inventory.CreateTransaction();
                        var item = stack.Push(stackTrans[slotFrom]);

                        if (item == null) // success
                        {
                            if (from is GiftChest && stackTrans[slotFrom] != null)
                            {
                                var trans = player.GameServer.Database.Conn.CreateTransaction();
                                player.GameServer.Database.RemoveGift(player.Client.Account, stackTrans[slotFrom].ObjectType, trans);
                                trans.Execute();
                            }
                            stackTrans[slotFrom] = null;
                            Inventory.Execute(stackTrans);
                            player.Client.SendPacket(new InvResult() { Result = 0 });
                            return;
                        }

                        // full, or not its potion: the stack isn't an inventory slot to swap with
                        from.ForceUpdate(slotFrom);
                        player.InvokeStatChange(stack == player.HealthPotionStack ? StatDataType.HealthStackCount : StatDataType.MagicStackCount, stack.Count);
                        player.Client.SendPacket(new InvResult() { Result = 1 });
                        return;
                    }
            }

            // not stacking operation, continue on with normal swap

            // validate slot types
            if (!ValidateSlotSwap(conFrom, conTo, slotFrom, slotTo))
            {
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // the Arena Chest: no soulbound items (ValidateItemSwap refuses them too; this says why)
            if (to is ArenaChest && !ArenaChest.CanHold(conFrom.Inventory[slotFrom], conFrom.Inventory.Data[slotFrom]) ||
                from is ArenaChest && !ArenaChest.CanHold(conTo.Inventory[slotTo], conTo.Inventory.Data[slotTo]))
            {
                player.SendError(ArenaChest.Refusal);
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // the guild vault: Initiates put items in but don't take them out, and a chest another
            // world server changed takes its new items first (GuildHallWorld)
            var vaultFrom = GuildHallWorld.IsVaultChest(from) ? (Container)from : null;
            var vaultTo = GuildHallWorld.IsVaultChest(to) ? (Container)to : null;
            if (vaultFrom != null || vaultTo != null)
            {
                var hall = (GuildHallWorld)player.World;
                var takes = vaultFrom != null && vaultTo == null && conFrom.Inventory[slotFrom] != null
                    || vaultTo != null && vaultFrom == null && conTo.Inventory[slotTo] != null;
                string why = null;
                if (!hall.MayPut(player))
                    why = "Only the guild's members can use its vault.";
                else if (takes && !hall.MayTake(player))
                    why = "Initiates can put items into the guild vault, not take them out. Ask an officer to promote you.";
                else if ((vaultFrom != null && !hall.Fresh(vaultFrom)) | (vaultTo != null && !hall.Fresh(vaultTo)))
                    why = "The vault had just changed. Try again.";
                if (why != null)
                {
                    player.SendError(why);
                    from.ForceUpdate(slotFrom);
                    to.ForceUpdate(slotTo);
                    player.Client.SendPacket(new InvResult() { Result = 1 });
                    return;
                }
            }

            // setup swap
            var queue = new Queue<Action>();
            var conFromTrans = conFrom.Inventory.CreateTransaction();
            var conToTrans = conTo.Inventory.CreateTransaction();
            var itemFrom = conFromTrans[slotFrom];
            var itemTo = conToTrans[slotTo];
            conToTrans[slotTo] = itemFrom;
            conFromTrans[slotFrom] = itemTo;

            if (!ValidateItemSwap(player, conFrom, itemTo, slotTo))
            {
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            if (!ValidateItemSwap(player, conTo, itemFrom, slotFrom))
            {
                from.ForceUpdate(slotFrom);
                to.ForceUpdate(slotTo);
                player.Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // a counted token dropped onto another of its kind (Mystery ST Shards): they join
            if (vaultFrom == null && vaultTo == null && !sealInto && JoinTokens(player, from, to, slotFrom, slotTo))
                return;

            var conDataFromTrans = conFrom.Inventory.CreateDataTransaction();
            var conDataToTrans = conTo.Inventory.CreateDataTransaction();
            var dataFrom = conDataFromTrans[slotFrom];
            var dataTo = conDataToTrans[slotTo];

            conDataToTrans[slotTo] = dataFrom;
            conDataFromTrans[slotFrom] = dataTo;

            if (ValidateStackable(dataTo, dataFrom, slotTo, slotFrom) && !HardModeRules.SealsDiffer(from, to, dataFrom, dataTo))
            {
                if (IsSameKindOfItem(itemTo, itemFrom, StackableItems))
                {
                    var rest = dataTo.Stack + dataFrom.Stack;
                    if (rest > dataTo.MaxStack)
                    {
                        dataTo.Stack = dataTo.MaxStack;

                        conDataToTrans[slotTo] = dataTo;
                        conToTrans[slotTo] = itemTo;

                        dataFrom.Stack = rest - dataFrom.MaxStack;
                        conDataFromTrans[slotFrom] = dataFrom;
                        conFromTrans[slotFrom] = itemFrom;
                    }
                    else
                    {
                        dataTo.Stack += dataFrom.Stack;
                        conDataToTrans[slotTo] = dataTo;
                        conToTrans[slotTo] = itemTo;

                        dataFrom = null;
                        itemFrom = null;
                        conDataFromTrans[slotFrom] = null;
                        conFromTrans[slotFrom] = null;
                    }
                    to?.InvokeStatChange((StatDataType)((int)StatDataType.InventoryData0 + slotTo), dataTo?.GetData() ?? "{}");
                    from?.InvokeStatChange((StatDataType)((int)StatDataType.InventoryData0 + slotFrom), dataFrom?.GetData() ?? "{}");
                }
            }

            // Hard Mode: what it puts in its vault is sealed to it; what leaves storage has no seal
            var storageFrom = HardModeRules.IsStorage(from);
            var storageTo = HardModeRules.IsStorage(to);
            // (a slot left empty, its stack joined to the other's, has nothing to seal)
            if (sealInto && (HardModeRules.IsOwnVaultChest(player, to) ? conToTrans[slotTo] : conFromTrans[slotFrom]) != null)
            {
                if (HardModeRules.IsOwnVaultChest(player, to))
                    conDataToTrans[slotTo] = HardModeRules.Seal(player, conDataToTrans[slotTo]);
                else
                    conDataFromTrans[slotFrom] = HardModeRules.Seal(player, conDataFromTrans[slotFrom]);
            }
            if (storageFrom && !storageTo)
                conDataToTrans[slotTo] = HardModeRules.Unseal(conDataToTrans[slotTo]);
            if (storageTo && !storageFrom)
                conDataFromTrans[slotFrom] = HardModeRules.Unseal(conDataFromTrans[slotFrom]);

            if (!Inventory.DatExecute(conDataFromTrans, conDataToTrans))
            {
                if (!Inventory.DatRevert(conDataFromTrans, conDataToTrans))
                    Log.Warn($"Failed to Revert Data Changes. {player.Name} has an extra data [ {dataFrom.GetData()} or {dataTo.GetData()} ]");
            }

            if (Inventory.Execute(conFromTrans, conToTrans))
            {
                var db = player.GameServer.Database;
                var trans = db.Conn.CreateTransaction();

                if (from is GiftChest && itemFrom != null) db.RemoveGift(player.Client.Account, itemFrom.ObjectType, trans);
                if (to is GiftChest && itemTo != null) db.RemoveGift(player.Client.Account, itemTo.ObjectType, trans);

                if (trans.Execute())
                {
                    while (queue.Count > 0)
                        queue.Dequeue()();

                    // what went in and out of the guild vault, unless it moved inside it
                    if ((vaultFrom == null) != (vaultTo == null))
                    {
                        var hall = (GuildHallWorld)player.World;
                        var intoVault = vaultTo != null;
                        hall.Log(player, true, intoVault ? itemFrom : itemTo);
                        hall.Log(player, false, intoVault ? itemTo : itemFrom);
                    }

                    player.Client.SendPacket(new InvResult() { Result = 0 });
                    return;
                }

                // if execute failed, undo inventory changes
                if (!Inventory.Revert(conFromTrans, conToTrans))
                    Log.Warn($"Failed to revert changes. {player.Name} has an extra {itemFrom?.ObjectId} or {itemTo?.ObjectId}");
            }

            from.ForceUpdate(slotFrom);
            to.ForceUpdate(slotTo);

            player.Client.SendPacket(new InvResult() { Result = 1 });
        }


        // Joins a counted token (Shared/resources/TokenStacks.cs: "Mystery ST Shard x3") dropped onto
        // another of its kind into the item of their sum, up to the kind's biggest ("x15"); what's
        // over stays in the slot it came from. False when they don't join, for a plain swap. Gift
        // chests keep their items in Redis and the guild vault logs swaps, so neither joins.
        private static bool JoinTokens(Player player, Entity from, Entity to, int slotFrom, int slotTo)
        {
            if (from is GiftChest || to is GiftChest || from is SpecialChest || to is SpecialChest)
                return false;
            if (from == to && slotFrom == slotTo)
                return false;

            var conFrom = (IContainer)from;
            var conTo = (IContainer)to;
            var dropped = conFrom.Inventory[slotFrom];
            var onto = conTo.Inventory[slotTo];
            if (!TokenStacks.Of(player.GameServer.Resources.GameData).Join(onto, dropped, out var joined, out var rest))
                return false;

            // within the vault the joined token keeps its Hard Mode seal, and two characters' don't join
            var sealFrom = slotFrom < conFrom.Inventory.Data.Length ? conFrom.Inventory.Data[slotFrom] : null;
            var sealTo = slotTo < conTo.Inventory.Data.Length ? conTo.Inventory.Data[slotTo] : null;
            if (HardModeRules.SealsDiffer(from, to, sealFrom, sealTo))
                return false;
            var keepSeal = HardModeRules.IsStorage(from) && HardModeRules.IsStorage(to) && sealTo?.Sealed != null;

            var fromTrans = conFrom.Inventory.CreateTransaction();
            var toTrans = from == to ? fromTrans : conTo.Inventory.CreateTransaction();
            fromTrans[slotFrom] = rest;
            toTrans[slotTo] = joined;
            var done = from == to ? Inventory.Execute(fromTrans) : Inventory.Execute(fromTrans, toTrans);
            if (done)
            {
                // a token carries nothing of its own but that seal
                if (slotFrom < conFrom.Inventory.Data.Length)
                    conFrom.Inventory.Data[slotFrom] = keepSeal && rest != null ? sealFrom : null;
                if (slotTo < conTo.Inventory.Data.Length)
                    conTo.Inventory.Data[slotTo] = keepSeal ? sealTo : null;
            }

            // the client guessed a swap: put both slots right
            from.ForceUpdate(slotFrom);
            to.ForceUpdate(slotTo);
            player.Client.SendPacket(new InvResult() { Result = done ? 0 : 1 });
            return true;
        }

        private bool ValidateStackable(ItemData itemA, ItemData itemB, int slotA, int slotB) =>
            itemA != null && itemB != null
            && slotA != slotB
            && itemA.Stack > 0 && itemA.MaxStack > 0
            && itemA.Stack < itemA.MaxStack
            && itemB.Stack > 0 && itemB.MaxStack > 0
            && itemB.Stack < itemB.MaxStack;

        private bool IsSameKindOfItem(Item itemA, Item itemB, string[] objsId)
        {
            if (itemA == null || itemB == null)
                return false;

            var itemAObjId = itemA.ObjectId;
            var itemBObjId = itemB.ObjectId;
            foreach (var obj in objsId)
            {
                if (itemAObjId.Contains(obj) && itemBObjId.Contains(obj))
                    return true;
            }
            return false;
        }

        private bool ValidateItemSwap(Player player, IContainer container, Item item, int slot)
        {
            if (container == player)
            {
                if (slot >= InventoryConstants.SWAP_END)
                    if (item != null)
                    {
                        var count = -1;
                        for (var i = 20; i < 28; i++)
                            if (player.Inventory[i] != null && player.Inventory[i].ObjectType == item.ObjectType)
                                count++;
                        if (count > 1)
                            return false;
                    }
            }
            // Oryx 5's own gear (Item.Ascended) only into a loot bag its owner alone sees, as it drops
            if (item != null && item.Ascended && container is Container bag && bag.DbLink == null && !IsSoleContainerOwner(player, container))
                return false;
            return container == player || item == null || !item.Untradeable || IsSoleContainerOwner(player, container);
        }

        private bool IsSoleContainerOwner(Player player, IContainer con)
        {
            int[] owners = null;
            var container = con as Container;
            if (container != null)
                owners = container.BagOwners;
            return owners != null && owners.Length == 1 && owners.Contains(player.AccountId);
        }

        private bool ValidateEntities(Player player, Entity from, Entity to)
        {
            // returns false if bad input
            if (from == null || to == null)
                return false;

            if (from as IContainer == null || to as IContainer == null)
                return false;

            if (from is Player && from != player || to is Player && to != player)
                return false;

            if (from is Container && (from as Container).BagOwners.Length > 0 && !(from as Container).BagOwners.Contains(player.AccountId))
                return false;

            if (to is Container && (to as Container).BagOwners.Length > 0 && !(to as Container).BagOwners.Contains(player.AccountId))
                return false;

            if (from is GiftChest && to != player || to is GiftChest && from != player)
                return false;

            if (from is SpecialChest && to != player || to is SpecialChest && from != player)
                return false;

            if (OwnVaultSwap(player, from, to))
                return true;

            var aPos = new Vector2(from.X, from.Y);
            var bPos = new Vector2(to.X, to.Y);
            if (Vector2.DistanceSquared(aPos, bPos) > 1)
                return false;
            return true;
        }

        // The vault window (VaultContentsHandler): in their own vault, a player can move items
        // between their inventory and their vault chests, or between the chests, and take gifts out
        // of its gift chests (ValidateEntities still allows a gift chest only with the player),
        // from anywhere in it. Only the chests the vault made for its owner count; never another
        // account's vault.
        private static bool OwnVaultSwap(Player player, Entity from, Entity to)
        {
            if (player.World is not VaultWorld v || v.AccountId != player.AccountId)
                return false;
            bool ok(Entity e) => e == player || e is Container c && (v.VaultChests.Contains(c) || v.GiftChests.Contains(c));
            return ok(from) && ok(to);
        }

        private bool ValidateSlotSwap(IContainer conA, IContainer conB, int slotA, int slotB)
        {
            if ((conA is Player pA && pA.Client.Account.Admin) || (conB is Player pB && pB.Client.Account.Admin))
                return true;

            // Zaktualizowano na docelowe ID postaci 0x5719
            if ((conA is Player playerA && playerA.ObjectType == 0x5719) || (conB is Player playerB && playerB.ObjectType == 0x5719))
                return true;

            return slotA < SlotLimit(conA) && slotB < SlotLimit(conB) &&
                   conB.AuditItem(conA.Inventory[slotA], slotB) && conA.AuditItem(conB.Inventory[slotB], slotA);
        }

        // a player's slots go up to the swap-out row; a container's are all below 20
        private static int SlotLimit(IContainer con) => con is Player ? InventoryConstants.SWAP_END : InventoryConstants.SWAP_FIRST;

        public static void HandleUnavailableInventoryAction(Player player, Item item, int slotId, Random random, IContainer container)
        {
            var bag = new Container(player.GameServer, SOULBOUND_LOOT_BAG_TYPE, 60000, true)
            {
                BagOwners = new[] { player.AccountId },
                BagChar = HardModeRules.BagCharFor(player)
            };
            bag.Inventory[0] = container.Inventory[slotId];
            bag.Inventory.Data[0] = container.Inventory.Data[slotId];
            bag.Move(player.X + (float)((random.NextDouble() * 2 - 1) * 0.5), player.Y + (float)((random.NextDouble() * 2 - 1) * 0.5));
            bag.Size = 75;
            bag.Z = player.Z;
            player.World.EnterWorld(bag);
        }
    }
}