using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // The Blademaster: the four arts their feet choose, the chain and Thousand Cuts
    // (Player.BladeArts.cs), and the jackets they come from.
    public class BladeArtsTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        private static PlayerDesc Blademaster => (PlayerDesc)Data.Value.ObjectDescs[Data.Value.IdToObjectType["Blademaster"]];

        private static Item[] Jackets => Data.Value.Items.Values.Where(i => i.SlotType == Player.JacketSlotType).ToArray();

        [Fact]
        public void TheBlademasterStartsInAJacket()
        {
            Assert.Equal(new[] { 36, Player.JacketSlotType, 6, 9 }, Blademaster.SlotTypes.Take(4));
            Assert.Equal("Leather Jacket", Data.Value.Items[(ushort)Blademaster.Equipment[1]].ObjectId);
        }

        // every jacket, tiered or not: its arts first (the rest waits on what they set off), quick
        // and cheap enough to chain
        [Fact]
        public void EveryJacketCutsFirst()
        {
            Assert.Equal(13, Jackets.Length);
            foreach (var j in Jackets)
            {
                var eff = j.ActivateEffects[0];
                Assert.True(eff.Effect == ActivateEffects.BladeArts, j.ObjectId);
                Assert.Single(j.ActivateEffects, e => e.Effect == ActivateEffects.BladeArts);
                Assert.True(eff.ImpactDamage > 0 && eff.TotalDamage > eff.ImpactDamage && eff.Radius > 0 && eff.MaximumDistance > 0, j.ObjectId);
                Assert.InRange(j.Cooldown, 0.3f, 1f);
                Assert.True(j.Cooldown * 1000 * Player.ChainLinks < Player.ChainMs, j.ObjectId);
                Assert.InRange(j.MpCost, 15, 40);
            }
        }

        [Fact]
        public void EachTierCutsDeeper()
        {
            var tiers = Jackets.Where(j => j.Tier >= 0).OrderBy(j => j.Tier).ToArray();
            Assert.Equal(Enumerable.Range(0, 9), tiers.Select(j => j.Tier));
            for (var i = 1; i < tiers.Length; i++)
            {
                var (a, b) = (tiers[i - 1].ActivateEffects[0], tiers[i].ActivateEffects[0]);
                Assert.True(b.ImpactDamage > a.ImpactDamage && b.TotalDamage > a.TotalDamage
                    && b.MaximumDistance >= a.MaximumDistance && b.Radius >= a.Radius, tiers[i].ObjectId);
            }
        }

        [Fact]
        public void OnlyTheJacketOfBalanceCarries()
        {
            var j = Assert.Single(Jackets, i => i.ActivateEffects[0].Carry);
            Assert.Equal("Jacket of Balance", j.ObjectId);
            Assert.DoesNotContain(j.ActivateEffects, e => e.Effect == ActivateEffects.Teleport);
        }

        // aiming east: which way the feet go says which art
        [Theory]
        [InlineData(1, 0, Player.GALE)]
        [InlineData(0.7f, 0.7f, Player.GALE)]
        [InlineData(0, 1, Player.WHIRL)]
        [InlineData(0, -1, Player.WHIRL)]
        [InlineData(0.3f, 1, Player.WHIRL)]
        [InlineData(-1, 0, Player.PARTING)]
        [InlineData(-0.7f, -0.7f, Player.PARTING)]
        [InlineData(0, 0, Player.STILL)]
        public void TheFeetChooseTheArt(float mx, float my, int art) => Assert.Equal(art, Player.ArtOf(mx, my, 5, 0));

        [Fact]
        public void ThreeDifferentArtsSetOffThousandCuts()
        {
            for (var a = 0; a < Player.ARTS; a++)
                for (var b = 0; b < Player.ARTS; b++)
                    for (var c = 0; c < Player.ARTS; c++)
                    {
                        var (chain, storm) = Player.ChainStep(0, a);
                        Assert.False(storm);
                        (chain, storm) = Player.ChainStep(chain, b);
                        Assert.False(storm);
                        (chain, storm) = Player.ChainStep(chain, c);
                        Assert.Equal(a != b && b != c && a != c, storm);
                        if (storm)
                            Assert.Equal(0, chain);
                    }
        }

        // one already in the chain starts it again, from that art
        [Fact]
        public void ARepeatStartsTheChainAgain()
        {
            var (chain, _) = Player.ChainStep(Player.ChainStep(0, Player.GALE).Chain, Player.WHIRL);
            Assert.Equal(0b0011, chain);
            Assert.Equal((0b0001, false), Player.ChainStep(chain, Player.GALE));
        }

        [Theory]
        [InlineData(850)]
        [InlineData(157)]
        public void ThousandCutsDoTheirWholeDamage(int damage)
        {
            var cuts = Enumerable.Range(0, Player.StormCuts + 1).Select(i => Player.StormCut(i, damage)).ToArray();
            Assert.Equal(damage, cuts.Sum(c => c.Damage));
            Assert.True(cuts[^1].Damage > cuts[0].Damage);
            for (var i = 1; i < cuts.Length; i++)
                Assert.True(cuts[i].Ms > cuts[i - 1].Ms);
        }

        // as the Rust client reads them (particles/blades.rs has the same numbers in its tests)
        [Fact]
        public void TheStatAndTheLook()
        {
            Assert.Equal(0, Player.BladesStat(0, 8, 4000));
            Assert.Equal(1 | 0b0101 << 1 | 8 << 5 | 40 << 9, Player.BladesStat(0b0101, 8, 4000));
            Assert.Equal(8 | 2 << 4 | 3 << 6, Player.ArtLookCode(8, Player.PARTING, 3));
        }
    }
}
