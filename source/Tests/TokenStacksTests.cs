using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Shared.resources;
using Xunit;

namespace Tests
{
    // Counted tokens (TokenStacks, InvSwapHandler.JoinTokens): a Mystery ST Shard dropped onto
    // another joins into the shard of their sum, up to x15, which makes a Mystery ST Chest.
    public class TokenStacksTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static XmlData Data => Res.Value.GameData;
        private static Item Get(string id) => Data.Items[Data.IdToObjectType[id]];
        private static Item Shard(int n) => Get($"Mystery ST Shard x{n}");

        [Theory]
        [InlineData(3, 3, 6, 0)]
        [InlineData(1, 14, 15, 0)]
        [InlineData(10, 8, 15, 3)]
        [InlineData(14, 15, 15, 14)]
        [InlineData(12, 3, 15, 0)]
        public void ShardsJoinUpToFifteen(int onto, int dropped, int joined, int rest)
        {
            var stacks = TokenStacks.Of(Data);
            Assert.True(stacks.Join(Shard(onto), Shard(dropped), out var j, out var r));
            Assert.Equal(Shard(joined), j);
            Assert.Equal(rest == 0 ? null : Shard(rest), r);
        }

        [Fact]
        public void AFullShardOrAnotherKindSwapsInstead()
        {
            var stacks = TokenStacks.Of(Data);
            Assert.False(stacks.Join(Shard(15), Shard(3), out _, out _));
            Assert.False(stacks.Join(Shard(3), Get("Mystery ST Skin Shard x3"), out _, out _));
            Assert.False(stacks.Join(Shard(3), Get("Mystery ST Chest"), out _, out _));
            Assert.False(stacks.Join(null, Shard(3), out _, out _));
            // keys that count down as they're used aren't tokens
            Assert.False(stacks.IsToken(Get("Heroic Undead Lair Unlocker x 3")));
            Assert.Equal(15, stacks.Most(Shard(1)));
        }

        [Fact]
        public void EveryShardIsThereAndOnlyTheFullOneIsUsed()
        {
            for (var n = 1; n <= 15; n++)
            {
                var shard = Shard(n);
                Assert.Equal(n, shard.Quantity);
                Assert.Null(shard.SuccessorId);
                Assert.Equal(n == 15, shard.Consumable);
            }
            // the full shard turns into a Mystery ST Chest, which gives a set (ST) piece
            var exchange = Assert.Single(Shard(15).ActivateEffects);
            Assert.Equal(ActivateEffects.Exchange, exchange.Effect);
            Assert.Equal("Mystery ST Chest", exchange.Id);
            var chest = Get("Mystery ST Chest");
            Assert.Contains(chest.ActivateEffects, e => e.Effect == ActivateEffects.MysteryDyes);
            var st = new Regex(@"ST\d$");
            Assert.Contains(Data.Items.Values, i => st.IsMatch(i.ObjectId) && i.SlotType != 10);
        }

        [Fact]
        public void EveryKindRunsFromOneToItsMost()
        {
            // a kind with a gap would leave some joins swapping instead
            var stacks = TokenStacks.Of(Data);
            var kinds = Data.Items.Values.Where(stacks.IsToken).GroupBy(i => stacks.Most(i) + "|" + Regex.Replace(i.ObjectId, @"\s*x\s*\d+$", ""));
            foreach (var kind in kinds)
            {
                var most = stacks.Most(kind.First());
                var counts = kind.Select(i => i.Quantity).OrderBy(n => n).ToArray();
                Assert.True(counts.SequenceEqual(Enumerable.Range(1, most)), $"{kind.Key}: {string.Join(",", counts)}");
            }
        }
    }
}
