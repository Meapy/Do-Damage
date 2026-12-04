using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // The Vaelith: the Wings of Judgement, their guard, their lances and the blows they throw back (Player.Judgement.cs).
    public class VaelithTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // anyone may play the Vaelith now: a sword, wings, leather and a ring, starting with the
        // Fledgling Wings
        [Fact]
        public void TheVaelithIsAClassForEveryone()
        {
            var data = Data.Value;
            var vaelith = data.ObjectDescs[data.IdToObjectType["Vaelith"]] as PlayerDesc;
            Assert.NotNull(vaelith);
            Assert.False(vaelith.AdminOnly);
            Assert.Equal(new[] { 1, Player.WingsSlotType, 6, 9 }, vaelith.SlotTypes.Take(4));
            var start = data.Items[(ushort)vaelith.Equipment[1]];
            Assert.Equal("Fledgling Wings", start.ObjectId);
            Assert.Equal(ActivateEffects.Judgement, Assert.Single(start.ActivateEffects).Effect);
        }

        // the wings, T0 to T8, each a Judgement at least as strong as the one below, on a cooldown
        // longer than the wings stay folded, and Invulnerable only for the start of it
        [Fact]
        public void EveryTieredWingsIsAJudgement()
        {
            var data = Data.Value;
            var wings = data.Items.Values.Where(i => i.SlotType == Player.WingsSlotType && i.Tier >= 0 && i.Tier <= 8)
                .OrderBy(i => i.Tier).ToList();
            Assert.Equal(Enumerable.Range(0, 9), wings.Select(w => w.Tier));
            ActivateEffect before = null;
            foreach (var w in wings)
            {
                var eff = Assert.Single(w.ActivateEffects);
                Assert.Equal(ActivateEffects.Judgement, eff.Effect);
                Assert.True(eff.Radius > 0 && eff.MaximumDistance > 0 && eff.DurationMS >= 1500 && eff.DurationMS <= 3000, w.ObjectId);
                Assert.True(eff.InvulnMS >= 300 && eff.InvulnMS <= eff.DurationMS / 2, w.ObjectId);
                Assert.True(w.Cooldown * 1000 >= eff.DurationMS * 2, w.ObjectId);
                Assert.InRange(eff.Blades, 3, 6);
                Assert.InRange(eff.GuardPercent, 30, 60);
                Assert.InRange(eff.ReflectPercent, 100, 200);
                if (before != null)
                    Assert.True(eff.ImpactDamage > before.ImpactDamage && eff.LanceDamage > before.LanceDamage
                        && eff.GuardPercent > before.GuardPercent && eff.Blades >= before.Blades
                        && eff.ReflectPercent > before.ReflectPercent && eff.InvulnMS >= before.InvulnMS
                        && eff.Radius >= before.Radius && eff.DurationMS >= before.DurationMS, w.ObjectId);
                before = eff;
            }
            Assert.Equal(9, Player.WingColors.Length);
        }

        // folded wings take their share off a hit, rounded as a forcefield's is (the Rust client's
        // game.rs takes the same off the number it shows)
        [Fact]
        public void FoldedWingsTakeLess()
        {
            Assert.Equal(65, Player.GuardedDamage(100, 35));
            Assert.Equal(45, Player.GuardedDamage(100, 55));
            Assert.Equal(7, Player.GuardedDamage(15, 55));
            Assert.Equal(0, Player.GuardedDamage(0, 50));
            Assert.Equal(80, Player.GuardedDamage(80, 0));
        }

        // the wings keep every blow up to ReturnMax, then the hardest ones
        [Fact]
        public void TheWingsKeepTheHardestBlows()
        {
            var caught = new System.Collections.Generic.List<Player.Caught>();
            for (var i = 1; i <= Player.ReturnMax; i++)
                Player.CatchBlow(caught, new Player.Caught { SourceId = i, Damage = 10 * i });
            Assert.Equal(Player.ReturnMax, caught.Count);
            Player.CatchBlow(caught, new Player.Caught { SourceId = 99, Damage = 5 });
            Assert.DoesNotContain(caught, c => c.SourceId == 99);
            Player.CatchBlow(caught, new Player.Caught { SourceId = 77, Damage = 500 });
            Assert.Equal(Player.ReturnMax, caught.Count);
            Assert.Contains(caught, c => c.SourceId == 77);
            Assert.DoesNotContain(caught, c => c.Damage == 10);
            Player.CatchBlow(caught, new Player.Caught { SourceId = 5, Damage = 0 });
            Assert.Equal(Player.ReturnMax, caught.Count);
        }

        // a blow comes back as its share of its own damage, at most ReturnCap lances' worth
        [Fact]
        public void BlowsComeBackAsTheirShare()
        {
            Assert.Equal(100, Player.ReturnDamage(100, 100, 80));
            Assert.Equal(180, Player.ReturnDamage(100, 180, 280));
            Assert.Equal(Player.ReturnCap * 80, Player.ReturnDamage(1000, 150, 80));
            Assert.Equal(0, Player.ReturnDamage(0, 150, 80));
            Assert.Equal(0, Player.ReturnDamage(100, 0, 80));
        }

        // the stat: lances, tier and percent, each where the client reads it (judgement.rs)
        [Fact]
        public void TheStatCarriesTheWings()
        {
            var v = Player.WingsStat(9, 8, 55);
            Assert.Equal(9, v & 15);
            Assert.Equal(8, (v >> 4) & 15);
            Assert.Equal(55, v >> 8);
            Assert.True(Player.WingsStat(0, 0, 35) != 0);
        }

        // the lances fan centred on the aim, LanceFanDegrees apart
        [Fact]
        public void LancesFanTowardsTheAim()
        {
            var step = Player.LanceFanDegrees * MathF.PI / 180;
            var fan = Player.LanceHeadings(3, 1f, true);
            Assert.Equal(3, fan.Length);
            Assert.Equal(1f - step, fan[0], 4);
            Assert.Equal(1f, fan[1], 4);
            Assert.Equal(1f + step, fan[2], 4);
            var even = Player.LanceHeadings(4, 0f, true);
            Assert.Equal(0f, even[1] + even[2], 4);
            Assert.Empty(Player.LanceHeadings(0, 0f, true));
            Assert.Equal(Player.LanceMax, Player.LanceHeadings(30, 0f, true).Length);
            var back = Player.LanceHeadings(3, 0f, true, Player.ReturnFanDegrees);
            Assert.Equal(-Player.ReturnFanDegrees * MathF.PI / 180, back[0], 4);
        }

        // the look's ObjectType: the tier, 16 for each lance, 256 when fanned (judgement.rs reads it so)
        [Fact]
        public void TheLookCarriesTheLances()
        {
            Assert.Equal(5 + 16 * 4 + 256, Player.LanceLookCode(5, 4, true));
            Assert.Equal(8 + 16 * 9 + 256, Player.LanceLookCode(8, 9, true));
        }

        // a lance stops before what blocks it, and flies its whole reach otherwise
        [Fact]
        public void AWallStopsALance()
        {
            Assert.Equal(Player.LanceReach, Player.LanceLength(0, 0, 0, Player.LanceReach, (x, y) => false));
            Assert.Equal(2.75f, Player.LanceLength(0, 0, 0, Player.LanceReach, (x, y) => x >= 3f), 3);
            Assert.Equal(0f, Player.LanceLength(0, 0, 0, Player.LanceReach, (x, y) => true));
        }
    }
}
