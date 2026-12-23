using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Shared.database.character.inventory;
using Shared.database.market;
using Shared.resources;
using Xunit;

namespace Tests
{
    // Shiny UTs (ShinyRolls): what can be one, that every roll is within its range, at most one of them a
    // flaw and the whole better than the plain item, that two alike are rare, and that the rolls outlive whatever the item goes through.
    public class ShinyTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static XmlData Data => Res.Value.GameData;
        private static Item Named(string id) => Data.Items[Data.IdToObjectType[id]];
        private static ShinyKind KindOf(Item i) => ShinyRolls.KindOf(Data, i);

        [Fact]
        public void OnlyUntieredGearCanBeShiny()
        {
            var byKind = Data.Items.Values.GroupBy(KindOf).ToDictionary(g => g.Key, g => g.Count());
            foreach (var kind in new[] { ShinyKind.Weapon, ShinyKind.Ability, ShinyKind.Armor, ShinyKind.Ring })
                Assert.True(byKind.GetValueOrDefault(kind) >= 30, $"{kind}: {byKind.GetValueOrDefault(kind)}");
            Assert.All(Data.Items.Values.Where(i => KindOf(i) != ShinyKind.None), i =>
            {
                Assert.True(i.Tier < 0, i.ObjectId);
                Assert.False(i.Consumable || i.Untradeable || i.Ascended || i.Realmforged, i.ObjectId);
            });
            Assert.Equal(ShinyKind.Weapon, KindOf(Named("Dirk of Cronus")));
            Assert.Equal(ShinyKind.None, KindOf(Named("Potion of Attack")));
            Assert.Equal(ShinyKind.None, KindOf(Named("Enthroned Sword")));
            Assert.Equal(ShinyKind.None, KindOf(null));
        }

        // Each roll is a gain or a flaw within its range, never two flaws among them, and whatever the
        // flaws the whole is better than the plain item
        [Fact]
        public void EveryShinyIsInRangeAndBetterAllInAll()
        {
            var random = new Random(2026);
            foreach (var item in Data.Items.Values)
            {
                var kind = KindOf(item);
                if (kind == ShinyKind.None)
                    continue;
                var many = kind is ShinyKind.Armor or ShinyKind.Ring;
                var power = kind == ShinyKind.Ability && ShinyRolls.HasPower(item);
                var own = item.ActivateOnEquips.Where(b => b.Value > 0).GroupBy(b => b.Key)
                    .ToDictionary(g => g.Key, g => (Min: g.Sum(b => ShinyRolls.OwnFlawRange(b.Value).Min), Max: g.Sum(b => ShinyRolls.OwnRange(b.Value).Max)));
                for (var n = 0; n < 300; n++)
                {
                    var d = ShinyRolls.Roll(kind, item, random, 1, "Finder");
                    var flaws = 0;
                    void Within(int place, (int Min, int Max) range, (int Min, int Max) flaw, bool rolled)
                    {
                        var v = d.ShinyOf(place);
                        if (!rolled)
                            Assert.Equal(0, v);
                        else if (v < 0)
                        {
                            Assert.InRange(v, flaw.Min, flaw.Max);
                            flaws++;
                        }
                        else
                            Assert.InRange(v, range.Min, range.Max);
                    }
                    Assert.True(d.IsShiny);
                    Assert.Equal(ShinyRolls.Length, d.Shiny.Length);
                    Within(ShinyRolls.Damage, ShinyRolls.DamageRange, ShinyRolls.DamageFlaw, kind == ShinyKind.Weapon);
                    Within(ShinyRolls.Rate, ShinyRolls.RateRange, ShinyRolls.RateFlaw, kind == ShinyKind.Weapon);
                    Within(ShinyRolls.Range, ShinyRolls.RangeRange, ShinyRolls.RangeFlaw, kind == ShinyKind.Weapon);
                    Within(ShinyRolls.Power, ShinyRolls.PowerRange, ShinyRolls.PowerFlaw, power);
                    Within(ShinyRolls.Mana, ShinyRolls.ManaRange, ShinyRolls.ManaFlaw, kind == ShinyKind.Ability && item.MpCost > 0);
                    Assert.InRange(flaws, 0, 1);
                    Assert.InRange(d.ShinyOf(ShinyRolls.Quality), 0, 1000);

                    // its stats: each known, once, none of them 0, and more gained than lost
                    var stats = Enumerable.Range(0, d.ShinyStats.Length / 2).ToDictionary(i => d.ShinyStats[i * 2], i => d.ShinyStats[i * 2 + 1]);
                    foreach (var (stat, by) in stats)
                    {
                        Assert.Contains(stat, ShinyRolls.Stats);
                        Assert.NotEqual(0, by);
                        var (least, most) = many && own.TryGetValue(stat, out var o) ? o : (0, 0);
                        Assert.InRange(by, least - (stat is 0 or 3 ? 34 : 3), most + (stat is 0 or 3 ? 145 : 14));
                    }
                    Assert.True(stats.Sum(s => s.Key is 0 or 3 ? s.Value / 10.0 : s.Value) > 0, item.ObjectId);
                    Assert.True(ShinyRolls.Better(kind, item, d.Shiny, stats), item.ObjectId);
                }
            }
        }

        // No flaw may leave the item worse than the plain one: such a draw is drawn again
        [Theory]
        [InlineData("Dirk of Cronus", 40, 20, 0, 0, true)]
        [InlineData("Dirk of Cronus", -20, 60, 0, 0, true)]   // softer but faster
        [InlineData("Dirk of Cronus", -20, 30, 0, 0, false)]
        [InlineData("Dirk of Cronus", -40, 80, 0, 0, false)]  // behind against a high defense
        [InlineData("Snake Skin Shield", 0, 0, -50, 50, false)]
        [InlineData("Snake Skin Shield", 0, 0, -20, 100, true)]
        [InlineData("Snake Skin Shield", 0, 0, 60, -100, false)]
        public void WorseAllInAllIsDrawnAgain(string id, int damage, int rate, int power, int mana, bool better)
        {
            var item = Named(id);
            Assert.Equal(better, ShinyRolls.Better(KindOf(item), item, new[] { 1, damage, rate, 0, power, mana, 0 }, new Dictionary<int, int>()));
        }

        // Most Shinies are worse than the plain item at something, and some at nothing
        [Theory]
        [InlineData("Dirk of Cronus")]
        [InlineData("Snake Skin Shield")]
        [InlineData("Snake Skin Armor")]
        [InlineData("Spider's Eye Ring")]
        public void MostHaveSomethingWorse(string id)
        {
            var item = Named(id);
            var random = new Random(7);
            var worse = Enumerable.Range(0, 4000).Select(_ => ShinyRolls.Roll(KindOf(item), item, random, 1, ""))
                .Count(d => d.Shiny.Skip(1).Take(5).Any(v => v < 0) || d.ShinyStats.Where((_, i) => i % 2 == 1).Any(v => v < 0));
            Assert.InRange(worse / 4000.0, .5, .75);
        }

        // Of any two Shinies of the same item, fewer than 1 in 3,000 are alike
        [Fact]
        public void TwoAlikeAreRare()
        {
            const int rolls = 3000;
            foreach (var item in Data.Items.Values)
            {
                var kind = KindOf(item);
                if (kind == ShinyKind.None)
                    continue;
                var random = new Random(item.ObjectType);
                var alike = Enumerable.Range(0, rolls).Select(_ => ShinyRolls.Roll(kind, item, random, 1, ""))
                    .GroupBy(d => string.Join(",", d.Shiny.Take(ShinyRolls.Quality)) + "/" + string.Join(",", d.ShinyStats))
                    .Sum(g => (long)g.Count() * (g.Count() - 1) / 2);
                var pairs = (long)rolls * (rolls - 1) / 2;
                Assert.True(alike * 3000 <= pairs, $"{item.ObjectId}: {alike} of {pairs} pairs alike");
            }
        }

        // A Shiny is lost with its character; what else it carried may come back
        [Fact]
        public void ADeathNeverGivesAShinyBack()
        {
            var item = Named("Dirk of Cronus");
            var shiny = ShinyRolls.Roll(ShinyKind.Weapon, item, new Random(1), 1, "Finder");
            Assert.False(WorldServer.core.objects.Player.MayComeBack(item, shiny));
            Assert.True(WorldServer.core.objects.Player.MayComeBack(item, null));
            Assert.True(WorldServer.core.objects.Player.MayComeBack(item, new ItemData { ObjectId = item.ObjectId, Imprints = new[] { 1, 0, 0, 0 } }));
            Assert.False(WorldServer.core.objects.Player.MayComeBack(Named("Health Potion"), null));
        }

        [Fact]
        public void TheChanceIsTheSettingTimesTheEvent()
        {
            var now = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);
            Assert.Equal(0, ShinyRolls.Chance(0, null, now));
            Assert.Equal(.025, ShinyRolls.Chance(.025, Array.Empty<ServerEvent>(), now));
            var events = JsonConvert.DeserializeObject<ServerEvent[]>(
                "[{\"name\":\"Shiny weekend\",\"start\":\"2027-01-02T00:00:00Z\",\"end\":\"2027-01-04T00:00:00Z\",\"shinyChance\":2}]");
            Assert.Equal(.05, ShinyRolls.Chance(.025, events, now), 6);
            Assert.Equal(.025, ShinyRolls.Chance(.025, events, now.AddDays(5)), 6);
            Assert.Equal(1, ShinyRolls.Chance(.9, events, now));
        }

        [Fact]
        public void TheRollsAreKeptWithEverythingElse()
        {
            var item = Named("Dirk of Cronus");
            var before = ItemData.CreateData("{\"ObjectId\":\"Dirk of Cronus\",\"Corruption\":[2,0,-1,3],\"Tomorrow\":{\"a\":[1,2]}}");
            var d = ShinyRolls.Roll(ShinyKind.Weapon, item, new Random(3), 14, "Finder", before);
            var back = ItemData.CreateData(d.GetData());
            Assert.Equal(d.Shiny, back.Shiny);
            Assert.Equal(d.ShinyStats, back.ShinyStats);
            Assert.Equal(14, back.ShinyNo);
            Assert.Equal("Finder", back.ShinyBy);
            Assert.Equal(new[] { 2, 0, -1, 3 }, back.Corruption);
            // what a newer server wrote is kept
            Assert.Contains("\"Tomorrow\":{\"a\":[1,2]}", back.GetData());
            // the one it was rolled on isn't touched, and a plain item's data has none of it
            Assert.False(before.IsShiny);
            Assert.DoesNotContain("Shiny", new ItemData { ObjectId = "x" }.GetData());
            Assert.True(back.HasOwn);
            Assert.False(new ItemData { ObjectId = "x", Stack = 3 }.HasOwn);
        }

        // The same sums as the client's (bsk_data::shiny, the_same_sums_as_the_server): change both
        [Theory]
        [InlineData(100, 1000, 40, 20, 104, 1020)]
        [InlineData(77, 433, 83, 57, 83, 457)]
        [InlineData(1999, 7999, 120, 80, 2238, 8638)]
        [InlineData(1, 1, 119, 79, 1, 1)]
        [InlineData(77, 433, -37, -57, 74, 408)]
        [InlineData(1999, 7999, -10, -80, 1979, 7359)]
        public void AShinyShot(int roll, int life, int damage, int range, int hits, int lives)
        {
            var shot = ImprintShot.None.Shined(damage, 50, range);
            Assert.Equal(hits, shot.Damage(roll));
            var desc = new ProjectileDesc(System.Xml.Linq.XElement.Parse(
                $"<Projectile id=\"0\"><ObjectId>Arrow</ObjectId><Speed>100</Speed><MinDamage>1</MinDamage><MaxDamage>1</MaxDamage><LifetimeMS>{life}</LifetimeMS></Projectile>"));
            Assert.Equal(lives, shot.Lifetime(desc));
            Assert.Equal(1.05f, shot.RateMult, 4);
        }

        [Theory]
        [InlineData(100, 50, 95)]
        [InlineData(85, 123, 75)]
        [InlineData(1, 150, 1)]
        [InlineData(85, -73, 91)]
        [InlineData(0, 150, 0)]
        public void AShinyAbilitysMana(int cost, int mana, int left) => Assert.Equal(left, ShinyRolls.MpCost(cost, mana));

        // Power raises what an ability does, not how long, how far or how many
        [Fact]
        public void PowerRaisesWhatAnAbilityDoes()
        {
            var powered = Data.Items.Values.Where(i => KindOf(i) == ShinyKind.Ability).SelectMany(i => i.ActivateEffects).Where(e => e.Powered).ToList();
            Assert.NotEmpty(powered);
            foreach (var e in powered)
            {
                Assert.True(e.ScaledTenths(950).TotalDamage <= e.TotalDamage);
                var up = e.ScaledTenths(1160);
                Assert.True(up.TotalDamage >= e.TotalDamage && up.Amount >= e.Amount);
                Assert.Equal(e.DurationMS, up.DurationMS);
                Assert.Equal(e.Range, up.Range);
                Assert.Equal(e.Radius, up.Radius);
            }
        }
    }
}
