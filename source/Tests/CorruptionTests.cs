using System;
using System.IO;
using System.Linq;
using Shared.resources;
using Xunit;

namespace Tests
{
    // The Cosmic Anvil's roll (Corruption.Roll): each value goes up 1 time in 2 (0.6 from the red),
    // and on an account whose anvil an Essence Stabilizer made stable, 2 in 3 (3 in 4 from the red);
    // always by 1 to 3, and kept between -6 and +6.
    public class CorruptionTests
    {
        // how often a value at `from` goes up, over many rolls
        private static double UpShare(int from, bool stable)
        {
            var random = new Random(1234);
            var before = new[] { from, from, from, from };
            int up = 0, all = 0;
            for (var n = 0; n < 20000; n++)
                foreach (var v in Corruption.Roll(before, random, stable))
                {
                    Assert.InRange(Math.Abs(v - from), 1, Corruption.Step);
                    up += v > from ? 1 : 0;
                    all++;
                }
            return (double)up / all;
        }

        [Fact]
        public void AStableAnvilGoesUpTwoTimesInThree()
        {
            Assert.InRange(UpShare(0, false), 0.48, 0.52);
            Assert.InRange(UpShare(0, true), 0.645, 0.69);
            Assert.InRange(UpShare(-3, false), 0.58, 0.62);
            Assert.InRange(UpShare(-3, true), 0.73, 0.77);
        }

        [Fact]
        public void ValuesStayInBounds()
        {
            var random = new Random(7);
            for (var n = 0; n < 2000; n++)
                foreach (var stable in new[] { false, true })
                    Assert.All(Corruption.Roll(new[] { 6, -6, 5, -5 }, random, stable), v => Assert.InRange(v, Corruption.Min, Corruption.Max));
        }

        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static Item ItemNamed(string id) => Res.Value.GameData.Items[Res.Value.GameData.IdToObjectType[id]];

        // Untiered gear takes corruption at Christmas (December, as the Nexus is snowed in, or
        // serverSettings.mapEvent "Christmas"), Realmforged items among it; never tiered gear
        [Fact]
        public void UntieredGearOnlyAtChristmas()
        {
            Assert.False(Corruption.UntieredSeason("", new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc)));
            Assert.True(Corruption.UntieredSeason("", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.True(Corruption.UntieredSeason("", new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc)));
            Assert.False(Corruption.UntieredSeason("", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.False(Corruption.UntieredSeason(MapEvents.None, new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc)));
            Assert.True(Corruption.UntieredSeason(MapEvents.Christmas, new DateTime(2026, 6, 6, 0, 0, 0, DateTimeKind.Utc)));

            var doku = ItemNamed("Doku No Ken");
            Assert.True(Corruption.UntieredGear(doku));
            var items = Res.Value.GameData.Items.Values;
            Assert.False(Corruption.UntieredGear(items.First(i => i.Tier >= 0 && i.SlotType == doku.SlotType)));
            Assert.False(Corruption.UntieredGear(items.First(i => i.Ascended)));
            Assert.True(Corruption.UntieredGear(items.First(i => i.Realmforged)));
        }

        // a corrupted untiered weapon's shots change as an Enthroned one's do; its imprints (it has none) don't count
        [Fact]
        public void ACorruptedUntieredWeaponShootsCorrupted()
        {
            var doku = ItemNamed("Doku No Ken");
            var plain = ImprintShot.Of(new[] { 1, 0, 0, 0 }, doku, null);
            Assert.Equal(100, plain.Damage(100));
            Assert.Equal(100, plain.RangePercent);
            var shot = ImprintShot.Of(new[] { 1, 0, 0, 0 }, doku, new[] { 5, -3, 2, 0 });
            Assert.Equal(105, shot.Damage(100));
            Assert.Equal(97, shot.RangePercent);
            Assert.Equal(1.04f, shot.RateMult, 3);
        }

        // a corrupted Realmforged weapon: its corruption on top of its temper and the Realm Bond
        [Fact]
        public void ACorruptedRealmforgedWeaponShootsCorrupted()
        {
            var weapon = Res.Value.GameData.Items.Values.First(i => i.Realmforged && i.Projectiles != null && i.Projectiles.Length > 0);
            var realm = ImprintShot.Realm(weapon, 0, false);
            var shot = realm.Corrupted(new[] { 5, -3, 2, 0 });
            Assert.Equal(realm.Damage(1000) * 105 / 100, shot.Damage(1000));
            Assert.Equal(97, shot.RangePercent);
            Assert.Equal(realm.RateMult * 1.04f, shot.RateMult, 3);
            Assert.Equal(realm.Damage(1000), realm.Corrupted(null).Damage(1000));
        }
    }
}
