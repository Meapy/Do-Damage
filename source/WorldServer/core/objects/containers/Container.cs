using Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core;
using WorldServer.core.miscfile;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds;
using WorldServer.core.net.stats;
using WorldServer.utils;

namespace WorldServer.core.objects.containers
{
    public class Container : StaticObject, IContainer
    {
        private const int BagSize = 8;

        public Container(GameServer manager, ushort objType, int? life, bool dying, RInventory dbLink = null) : base(manager, objType, life, false, dying, false) => Initialize(dbLink);

        public Container(GameServer manager, ushort id) : base(manager, id, null, false, false, false) => Initialize(null);

        public int[] BagOwners { get; set; }
        // a bag tied to one Hard Mode character (its id; 0 for none): only it takes from it, and it
        // takes from no other (HardModeRules)
        public int BagChar { get; set; }
        public RInventory DbLink { get; private set; }
        public Inventory Inventory { get; private set; }
        public int[] SlotTypes { get; private set; }

        public override void Tick(ref TickTime time)
        {
            if (Inventory == null)
                return;

            if (ObjectType == 0x504 || ObjectType == HardVault.ChestType || KeepsWhenEmpty)    //Vault chest, or one that stays (ArenaChest)
                return;

            var hasItem = false;

            foreach (var i in Inventory)
                if (i != null)
                {
                    hasItem = true;
                    break;
                }

            if (!hasItem)
                Expunge();

            base.Tick(ref time);
        }

        // whether it stays when emptied (loot bags go)
        protected virtual bool KeepsWhenEmpty => false;

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            if (Inventory == null)
                return;

            stats[StatDataType.Inventory0] = Inventory[0]?.ObjectType ?? -1;
            stats[StatDataType.Inventory1] = Inventory[1]?.ObjectType ?? -1;
            stats[StatDataType.Inventory2] = Inventory[2]?.ObjectType ?? -1;
            stats[StatDataType.Inventory3] = Inventory[3]?.ObjectType ?? -1;
            stats[StatDataType.Inventory4] = Inventory[4]?.ObjectType ?? -1;
            stats[StatDataType.Inventory5] = Inventory[5]?.ObjectType ?? -1;
            stats[StatDataType.Inventory6] = Inventory[6]?.ObjectType ?? -1;
            stats[StatDataType.Inventory7] = Inventory[7]?.ObjectType ?? -1;
            stats[StatDataType.InventoryData0] = Inventory.Data[0]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData1] = Inventory.Data[1]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData2] = Inventory.Data[2]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData3] = Inventory.Data[3]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData4] = Inventory.Data[4]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData5] = Inventory.Data[5]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData6] = Inventory.Data[6]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData7] = Inventory.Data[7]?.GetData() ?? "{}";
            stats[StatDataType.OwnerAccountId] = BagOwners.Length == 1 ? BagOwners[0] : -1;

            base.ExportStats(stats, isOtherPlayer);
        }

        // Backs a container placed by a map with stored items: loads them, then saves every change
        // (wait: before the change goes on, so Redis always has it; the guild vault's chests).
        public void LinkToDb(RInventory dbLink, bool wait = false)
        {
            DbLink = dbLink;
            Inventory.SetItems(Inventory.ConvertTypeToItemArray(dbLink.Items));
            Inventory.SetDataItems(dbLink.ItemDatas);
            Inventory.InventoryChanged += (sender, e) =>
            {
                if (_reloading)
                    return;
                DbLink.Items = Inventory.GetItemTypes();
                DbLink.ItemDatas = Inventory.Data.GetDatas();
                var saved = DbLink.FlushAsync();
                if (wait)
                    saved.Wait();
            };
        }

        private bool _reloading;

        // Takes the items its record holds now (read again by the caller), without saving them back.
        public void ReloadFromDb()
        {
            _reloading = true;
            try
            {
                Inventory.SetDataItems(DbLink.ItemDatas);
                Inventory.SetItems(Inventory.ConvertTypeToItemArray(DbLink.Items));
            }
            finally
            {
                _reloading = false;
            }
            for (var i = 0; i < BagSize; i++)
                this.ForceUpdate(i);
        }

        private void Initialize(RInventory dbLink)
        {
            Inventory = new Inventory(this);
            BagOwners = new int[0];
            DbLink = dbLink;

            var objectDesc = GameServer.Resources.GameData.ObjectDescs[ObjectType];
            SlotTypes = Utils.ResizeArray(objectDesc.SlotTypes, BagSize);

            if (objectDesc.Equipment != null)
            {
                var inv = objectDesc.Equipment.Select(_ => _ == -1 ? null : GameServer.Resources.GameData.Items[(ushort)_]).ToArray();
                Array.Resize(ref inv, BagSize);
                Inventory.SetItems(inv);
            }
        }
    }
}
