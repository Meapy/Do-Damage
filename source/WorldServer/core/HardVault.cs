using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.account;
using Shared.database.character;
using Shared.database.character.inventory;
using Shared.database.vault;

namespace WorldServer.core
{
    // The Hard Mode section of a vault: the chests (by number, DbAccount.HardVaults) that stand in
    // the court east of the garden (the map's `Hard Vault` region) and hold only what Hard Mode
    // characters put in. An empty chest moves between the sections (VaultWorld.MoveChest). The
    // section's first chest is given with it, the first time a Hard Mode character comes to the
    // vault (VaultWorld.OnPlayerEntered) or something it sealed is found in an ordinary chest, and
    // one always stays.
    public static class HardVault
    {
        // the chest that stands there (Containers.xml)
        public const ushort ChestType = 0x0513;
        public const int Slots = 8;
        private const ushort Empty = 0xffff;

        public sealed class Layout
        {
            // the section's chests, and how many chests the account has, any new ones last
            public List<int> Hard = new List<int>();
            public int Count;
            // the sealed items to take out of ordinary chests
            public List<(int Chest, int Slot, int ToChest, int ToSlot)> Moves = new List<(int, int, int, int)>();
        }

        // What the sections should be, from the chests as they are (each one's item types and data):
        // everything `locked` in an ordinary chest goes into the section, in its free slots, else in
        // an empty ordinary chest moved there, else in a new one.
        public static Layout Plan(IReadOnlyList<ushort[]> items, IReadOnlyList<ItemData[]> datas, IEnumerable<int> hard,
            Func<ItemData, bool> locked)
        {
            var plan = new Layout
            {
                Count = items.Count,
                Hard = hard.Where(c => c >= 0 && c < items.Count).Distinct().OrderBy(c => c).ToList()
            };
            var held = items.Select(c => Enumerable.Range(0, Slots).Select(s => s < c.Length && c[s] != Empty).ToArray()).ToList();
            var stray = new List<(int Chest, int Slot)>();
            for (var c = 0; c < items.Count; c++)
                if (!plan.Hard.Contains(c))
                    for (var s = 0; s < Slots; s++)
                        if (held[c][s] && datas[c] != null && s < datas[c].Length && datas[c][s]?.Sealed != null && locked(datas[c][s]))
                            stray.Add((c, s));

            void New()
            {
                held.Add(new bool[Slots]);
                plan.Hard.Add(plan.Count++);
            }

            if (plan.Hard.Count == 0 && stray.Count > 0)
                New();
            foreach (var (chest, slot) in stray)
            {
                var to = plan.Hard.FindIndex(h => held[h].Any(x => !x));
                if (to < 0)
                {
                    var empty = Enumerable.Range(0, held.Count).FirstOrDefault(c => !plan.Hard.Contains(c) && held[c].All(x => !x), -1);
                    if (empty >= 0)
                        plan.Hard.Add(empty);
                    else
                        New();
                    to = plan.Hard.Count - 1;
                }
                var toChest = plan.Hard[to];
                var toSlot = Array.IndexOf(held[toChest], false);
                held[toChest][toSlot] = true;
                held[chest][slot] = false;
                plan.Moves.Add((chest, slot, toChest, toSlot));
            }
            plan.Hard.Sort();
            return plan;
        }

        // Puts the account's vault in order as its owner comes in (VaultWorld.SetClient), all of it
        // written at once, and returns its chests.
        public static List<DbVaultSingle> Arrange(DbAccount acc)
        {
            acc.Reload("hardVaults");
            var chests = Enumerable.Range(0, acc.VaultCount).Select(i => new DbVaultSingle(acc, i)).ToList();
            var alive = new Dictionary<int, bool>();
            var plan = Plan(chests.Select(c => c.Items).ToList(), chests.Select(c => c.ItemDatas).ToList(),
                acc.HardVaults, d => Alive(acc, d.Sealed.Value, alive));
            for (var i = chests.Count; i < plan.Count; i++)
                chests.Add(new DbVaultSingle(acc, i));

            if (plan.Moves.Count > 0 || plan.Count != acc.VaultCount || !plan.Hard.SequenceEqual(acc.HardVaults))
            {
                var items = chests.Select(c => c.Items).ToList();
                var datas = chests.Select(c => c.ItemDatas.Concat(new ItemData[Math.Max(0, Slots - c.ItemDatas.Length)]).ToArray()).ToList();
                foreach (var (chest, slot, toChest, toSlot) in plan.Moves)
                {
                    (items[toChest][toSlot], items[chest][slot]) = (items[chest][slot], Empty);
                    (datas[toChest][toSlot], datas[chest][slot]) = (datas[chest][slot], null);
                }
                var trans = acc.Database.CreateTransaction();
                foreach (var c in plan.Moves.SelectMany(m => new[] { m.Chest, m.ToChest }).Distinct())
                {
                    chests[c].Items = items[c];
                    chests[c].ItemDatas = datas[c];
                    _ = chests[c].FlushAsync(trans);
                }
                acc.HardVaults = plan.Hard.ToArray();
                acc.VaultCount = plan.Count;
                _ = acc.FlushAsync(trans);
                trans.Execute();
            }

            // who sealed each item, as that character is now
            var labels = new Dictionary<int, int[]>();
            foreach (var chest in chests)
            {
                var datas = chest.ItemDatas;
                if (datas.All(d => d?.Sealed == null))
                    continue;
                foreach (var data in datas.Where(d => d?.Sealed != null))
                {
                    var charId = data.Sealed.Value;
                    if (!labels.TryGetValue(charId, out var label))
                        labels[charId] = label = Label(acc, charId, Alive(acc, charId, alive));
                    data.SealedBy = label ?? data.SealedBy;
                }
                chest.ItemDatas = datas;
            }
            return chests;
        }

        // ItemData.SealedBy for this character, or null when there's nothing left of it.
        private static int[] Label(DbAccount acc, int charId, bool alive)
        {
            var chr = new DbChar(acc, charId);
            return chr.IsNull ? null : new[] { chr.ObjectType, chr.Level, chr.Fame, alive ? 1 : 0 };
        }

        private static bool Alive(DbAccount acc, int charId, Dictionary<int, bool> known)
        {
            if (!known.TryGetValue(charId, out var alive))
                known[charId] = alive = acc.Database.SetContains("alive." + acc.AccountId, BitConverter.GetBytes(charId));
            return alive;
        }
    }
}
