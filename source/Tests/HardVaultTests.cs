using System.Collections.Generic;
using System.Linq;
using Shared.database.character.inventory;
using WorldServer.core;
using Xunit;

namespace Tests
{
    // The vault's Hard Mode section (HardVault.Plan): what happens to the chests as the vault opens.
    public class HardVaultTests
    {
        private const ushort None = 0xffff;

        // A vault of chests, each a list of items: a positive number an ordinary one, a negative one
        // sealed by the character of that number.
        private static HardVault.Layout Plan(int[][] chests, int[] hard, params int[] alive)
        {
            var items = chests.Select(c => Enumerable.Range(0, 8).Select(s => s < c.Length && c[s] != 0 ? (ushort)1 : None).ToArray()).ToList();
            var datas = chests.Select(c => Enumerable.Range(0, 28).Select(s => s < c.Length && c[s] < 0 ? new ItemData { Sealed = -c[s] } : null).ToArray()).ToList();
            return HardVault.Plan(items, datas, hard, d => alive.Contains(d.Sealed.Value));
        }

        private static readonly int[] Full = { 1, 1, 1, 1, 1, 1, 1, 1 };

        [Fact]
        public void AnOrdinaryVaultIsLeftAlone()
        {
            var plan = Plan(new[] { new[] { 1, 0, 1 }, new int[0] }, new int[0]);
            Assert.Equal(2, plan.Count);
            Assert.Empty(plan.Hard);
            Assert.Empty(plan.Moves);
        }

        [Fact]
        public void SealedItemsGetASectionOfTheirOwn()
        {
            // 7 lives, 8 died: only what 7 sealed is moved, to a new chest, past the empty one
            var plan = Plan(new[] { new[] { 1, -7, -8, -7 }, new int[0] }, new int[0], 7);
            Assert.Equal(3, plan.Count);
            Assert.Equal(new[] { 2 }, plan.Hard);
            Assert.Equal(new[] { (0, 1, 2, 0), (0, 3, 2, 1) }, plan.Moves);
        }

        [Fact]
        public void APackedSectionTakesAnEmptyChestThenANewOne()
        {
            var plan = Plan(new[] { new[] { -7 }, Full, new int[0] }, new[] { 1 }, 7);
            Assert.Equal((3, (0, 0, 2, 0)), (plan.Count, plan.Moves.Single()));
            Assert.Equal(new[] { 1, 2 }, plan.Hard);

            plan = Plan(new[] { new[] { 1, -7 }, Full }, new[] { 1 }, 7);
            Assert.Equal((3, (0, 1, 2, 0)), (plan.Count, plan.Moves.Single()));
            Assert.Equal(new[] { 1, 2 }, plan.Hard);
        }

        [Fact]
        public void NothingIsLostOrPutOnAnother()
        {
            // two living characters with more than a chest between them, among ordinary items
            var chests = new[] { new[] { -7, -7, 1, -7, -9, -9, -9, -9 }, new[] { -9, 1, -7, -7, -9, -9, 0, -7 }, new[] { -7, 0, 1 } };
            var plan = Plan(chests, new[] { 2 }, 7, 9);
            Assert.Equal(chests.Take(2).Sum(c => c.Count(i => i < 0)), plan.Moves.Count);
            Assert.Equal(plan.Moves.Count, plan.Moves.Select(m => (m.ToChest, m.ToSlot)).Distinct().Count());
            Assert.All(plan.Moves, m => Assert.Contains(m.ToChest, plan.Hard));
            Assert.All(plan.Moves.Where(m => m.ToChest == 2), m => Assert.Equal(0, m.ToSlot < 3 ? chests[2][m.ToSlot] : 0));
            // run again on the result, there's nothing left to do
            var after = Enumerable.Range(0, plan.Count).Select(c => c < chests.Length ? chests[c].Concat(new int[8 - chests[c].Length]).ToArray() : new int[8]).ToArray();
            foreach (var (chest, slot, toChest, toSlot) in plan.Moves)
                (after[toChest][toSlot], after[chest][slot]) = (after[chest][slot], 0);
            var again = Plan(after, plan.Hard.ToArray(), 7, 9);
            Assert.Empty(again.Moves);
            Assert.Equal(plan.Hard, again.Hard);
            Assert.Equal(plan.Count, again.Count);
        }
    }
}
