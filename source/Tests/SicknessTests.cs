using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // Sick: no healing. A potion that only heals is held back while it lasts rather than spent for
    // nothing (Player.OnlyHeals, Player.UseItem.cs), and in the Duat Kheperu's fans at Dawn, where
    // everyone is held in his circle of light, don't sicken (DuatRebirth.cs DawnFanShot).
    public class SicknessTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static Item Item(string id)
        {
            var data = Res.Value.GameData;
            return data.Items[data.IdToObjectType[id]];
        }

        [Theory]
        [InlineData("Health Potion")]
        [InlineData("Greater Health Potion")]
        [InlineData("Super Elixir of Health")]
        [InlineData("Elixir of Health 7")]
        [InlineData("Slice of Cake")]
        public void PotionsThatOnlyHealAreHeldBack(string id) => Assert.True(Player.OnlyHeals(Item(id)));

        [Theory]
        // mana, or more than a heal: still drunk while Sick, for what else they do
        [InlineData("Magic Potion")]
        [InlineData("Holy Water")]
        [InlineData("Coral Juice")]
        [InlineData("Oryx Stout")]
        // a stat potion
        [InlineData("Potion of Life")]
        public void OthersAreNot(string id) => Assert.False(Player.OnlyHeals(Item(id)));

        [Fact]
        public void KheperusFansAtDawnDontSicken()
        {
            var data = Res.Value.GameData;
            var shots = data.ObjectDescs[data.IdToObjectType["Kheperu, the Many-Formed"]].Projectiles;
            // the fans before Dawn sicken; Dawn's are the same flame without it
            Assert.Contains(shots[5].Effects, e => e.Effect == ConditionEffectIndex.Sick);
            Assert.DoesNotContain(shots[22].Effects, e => e.Effect == ConditionEffectIndex.Sick);
            Assert.Equal(shots[5].ObjectId, shots[22].ObjectId);
            Assert.Equal(shots[5].MinDamage, shots[22].MinDamage);
            Assert.Equal(shots[5].Speed, shots[22].Speed);
            Assert.Equal(shots[5].LifetimeMS, shots[22].LifetimeMS);
        }
    }
}
