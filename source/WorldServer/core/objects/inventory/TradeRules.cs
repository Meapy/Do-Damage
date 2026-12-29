using System.Collections.Generic;
using Shared.database.character.inventory;
using Shared.resources;

namespace WorldServer.core.objects.inventory
{
    public static class TradeRules
    {
        /// <summary>
        /// Puts what one side gives into the other's free slots: equipment slots of an item's own
        /// kind first, then any other slot. False if something has nowhere to go, and then the
        /// trade must not be saved. `slots` is how many slots a trade reaches (Player.TradeSlots).
        /// </summary>
        public static bool Place(List<(Item item, ItemData data)> gives, int[] slotTypes, int slots,
            InventoryTransaction items, InventoryDataTransaction datas) =>
            Place(gives, slotTypes, slots, i => items[i] == null, (i, item, data) =>
            {
                items[i] = item;
                datas[i] = data;
            });

        internal static bool Place(List<(Item item, ItemData data)> gives, int[] slotTypes, int slots,
            System.Func<int, bool> free, System.Action<int, Item, ItemData> put)
        {
            var left = gives.FindAll(g => g.item != null);
            for (var i = 0; i < slots && left.Count > 0; i++)
            {
                if (!free(i))
                    continue;
                var at = left.FindIndex(g => slotTypes[i] == 0 || slotTypes[i] == g.item.SlotType);
                if (at < 0)
                    continue;
                put(i, left[at].item, left[at].data);
                left.RemoveAt(at);
            }
            return left.Count == 0;
        }
    }
}
