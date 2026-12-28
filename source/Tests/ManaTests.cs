using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // Mana never goes below none, and a held ninja star stops when it's out (Player.Effects.cs).
    public class ManaTests
    {
        private static Player Holding(int mana)
        {
            var player = (Player)RuntimeHelpers.GetUninitializedObject(typeof(Player));
            Set(typeof(Entity), "_conditionEffectManager", player, new ConditionEffectManager(player));
            Set(typeof(Player), "_mp", player, new StatTypeValue<int>(player, StatDataType.Mana, mana));
            Set(typeof(Player), "_ka", player, new List<KaClone>());
            player.ApplyPermanentConditionEffect(ConditionEffectIndex.NinjaSpeedy);
            return player;
        }

        private static void Set(System.Type type, string field, Player player, object value) =>
            type.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, value);

        [Theory]
        [InlineData(1, 0.1f)] // the last of it, on an ordinary tick
        [InlineData(1, 0.25f)] // a slow tick asks for more than is left
        [InlineData(0, 0.1f)] // none to begin with: Quiet took it, or the star was pressed without any
        public void AHeldStarStopsWhenManaRunsOut(int mana, float seconds)
        {
            var player = Holding(mana);
            player.DrainHeldStar(seconds);
            Assert.Equal(0, player.Mana);
            Assert.False(player.HasConditionEffect(ConditionEffectIndex.NinjaSpeedy));
        }

        [Fact]
        public void AHeldStarGoesOnWhileThereIsMana()
        {
            var player = Holding(5);
            player.DrainHeldStar(0.1f);
            Assert.Equal(4, player.Mana);
            Assert.True(player.HasConditionEffect(ConditionEffectIndex.NinjaSpeedy));
        }

        [Fact]
        public void NothingTakesManaBelowNone()
        {
            var player = Holding(30);
            player.Mana -= 100;
            Assert.Equal(0, player.Mana);
        }
    }
}
