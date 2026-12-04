using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.objects;
using WorldServer.logic;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    // The realm's signature lines (Shared/resources/RealmLines.cs): each event's core, UT and
    // Realmforged item in the real game data, the Realmforge's prices and tempering, what an item's
    // data keeps, and each event boss's drops.
    [Collection("BehaviorDb")]
    public class RealmLinesTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // every monster's drops, by its id (as ElderDungeonsTests reads them)
        private static readonly Lazy<Dictionary<string, List<LootDef>>> Drops = new Lazy<Dictionary<string, List<LootDef>>>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            var field = typeof(MobDrops).GetField("LootDefs", BindingFlags.NonPublic | BindingFlags.Instance);
            var drops = new Dictionary<string, List<LootDef>>();
            foreach (var (type, def) in db.Definitions)
                if (def.Item2 != null)
                    drops[res.GameData.ObjectTypeToId[type]] = def.Item2.SelectMany(d => (IList<LootDef>)field.GetValue(d)).ToList();
            return drops;
        });

        private static Item ItemOf(string id)
        {
            var data = Data.Value;
            Assert.True(data.IdToObjectType.TryGetValue(id, out var type), $"no item {id}");
            Assert.True(data.Items.TryGetValue(type, out var item), $"{id} isn't an item");
            return item;
        }

        // each line's core, UT and Realmforged item are in the game, the Realmforged one never traded
        // and the same kind of item as its UT; the new ones in their own block of type codes
        [Fact]
        public void EveryLineIsInTheGame()
        {
            Assert.Equal(15, RealmLines.All.Length);
            Assert.Equal(RealmLines.All.Length, RealmLines.All.Select(l => l.Core).Distinct().Count());
            foreach (var line in RealmLines.All)
            {
                var ut = ItemOf(line.Ut);
                var forged = ItemOf(line.Forged);
                var core = ItemOf(line.Core);
                Assert.True(forged.Realmforged && forged.Untradeable, line.Forged);
                Assert.False(ut.Realmforged || ut.Untradeable, line.Ut);
                Assert.Equal(ut.SlotType, forged.SlotType);
                Assert.Equal(2, line.Forms.Length);
                Assert.Equal(2, line.FormNames.Length);
                Assert.InRange(forged.ObjectType, 0x8E20, 0x8E3F);
                Assert.InRange(core.ObjectType, 0x8E00, 0x8E0F);
                // a weapon fires; an ability is used
                Assert.Equal(line.Weapon, forged.ActivateEffects.Length == 0);
                foreach (var boss in line.Bosses)
                    Assert.True(Data.Value.IdToObjectType.ContainsKey(boss), $"no monster {boss}");
            }
            Assert.InRange(ItemOf(RealmLines.Realmstone).ObjectType, 0x8E00, 0x8E0F);
            Assert.Equal("Realmstone", RealmLines.Materials[0]);
            Assert.Equal(RealmLines.All.Length + 1, RealmLines.Materials.Length);
            Assert.All(RealmLines.Materials, m => Assert.True(RealmLines.IsMaterial(m)));
        }

        // each event boss drops its line's UT (the Cube God and the statues already had theirs) and
        // its Realmforged item, a tenth as often, both past the materials' threshold
        [Fact]
        public void EveryEventDropsItsLine()
        {
            var drops = Drops.Value;
            foreach (var line in RealmLines.All)
            {
                double ut = 0, forged = 0;
                foreach (var boss in line.Bosses)
                {
                    Assert.True(drops.TryGetValue(boss, out var defs), $"{boss} drops nothing");
                    ut += defs.Where(d => d.Item == line.Ut).Sum(d => d.Probabilty);
                    var f = defs.Where(d => d.Item == line.Forged).ToList();
                    Assert.All(f, d => Assert.Equal(RealmLines.Threshold, d.Threshold));
                    forged += f.Sum(d => d.Probabilty);
                }
                Assert.True(forged > 0, $"{line.Event} drops no {line.Forged}");
                Assert.True(ut >= forged * 5, $"{line.Event}: its UT should be far commoner than its Realmforged item");
            }
        }

        // the forge's prices: tempering dearer each rank, ranks IV and V also an Oryx shard of the
        // item's kind, which the game has
        [Fact]
        public void TemperingCostsMoreEachRank()
        {
            for (var rank = 2; rank <= RealmLines.MaxTemper; rank++)
            {
                var (s0, c0, f0) = RealmLines.TemperCost(rank - 1);
                var (s1, c1, f1) = RealmLines.TemperCost(rank);
                Assert.True(s1 > s0 && c1 > c0 && f1 > f0, $"rank {rank}");
            }
            foreach (var line in RealmLines.All)
            {
                Assert.Null(RealmLines.TemperShard(3, line));
                foreach (var rank in new[] { 4, 5 })
                {
                    var shard = RealmLines.TemperShard(rank, line);
                    Assert.Contains(line.Weapon ? "Weapon" : "Ability", shard);
                    ItemOf(shard);
                }
            }
            Assert.Equal(3, RealmLines.AwakenedAt);
            Assert.False(RealmLines.Awakened(2));
            Assert.True(RealmLines.Awakened(3));
        }

        // what tempering and the Realm Bond do (the Rust client's bsk_data::realm does the same sums)
        [Fact]
        public void TemperAndBondNumbers()
        {
            Assert.Equal(new[] { 120, 110 }, RealmLines.WeaponDamagePercents(5, true));
            Assert.Equal(new[] { 108 }, RealmLines.WeaponDamagePercents(2, false));
            Assert.Empty(RealmLines.WeaponDamagePercents(0, false));
            Assert.Equal(new[] { 120 }, RealmLines.WeaponDamagePercents(9, false));
            Assert.Equal(110, RealmLines.AbilityPercent(5));
            Assert.Equal(97, RealmLines.MpCost(100, 3));
            Assert.Equal(0, RealmLines.MpCost(2, 5));
            Assert.Equal(125, RealmLines.Power(100, true));
            Assert.Equal(100, RealmLines.Power(100, false));
            Assert.Equal(new[] { 0, 1, 1, 2, 4 }, new[] { 24, 25, 99, 100, 5000 }.Select(RealmLines.Milestone));
        }

        // only the events' own bosses give materials (Realmforge.Materials): not the Lucky gods, the
        // Pentaract's living towers or its eye, nor the realm's other quest monsters
        [Fact]
        public void OnlyTheEventsBossesGiveMaterials()
        {
            foreach (var id in new[] { "Lucky Ent God", "Lucky Djinn", "Pentaract Tower", "Pentaract", "EH Event Hive", "Oryx the Mad God 1" })
                Assert.Null(RealmLines.OfBoss(id));
            Assert.All(RealmLines.All, l => Assert.All(l.Bosses, b => Assert.Same(l, RealmLines.OfBoss(b))));
        }

        // an event's materials: its kills together give its Realmstone and one core (Realm 2 the
        // same, twice that on its bounty day); the bounty goes round every line
        [Fact]
        public void AnEventGivesItsMaterials()
        {
            foreach (var line in RealmLines.All)
            {
                var (stone, cores) = RealmLines.PerKill(line, false);
                Assert.Equal(line.Realmstone, stone * line.Kills, 6);
                Assert.Equal(1.0, cores * line.Kills, 6);
                Assert.Equal(2.0, RealmLines.PerKill(line, true).Cores * line.Kills, 6);
            }
            var day = new DateTime(2026, 12, 3);
            var bounties = Enumerable.Range(0, RealmLines.All.Length).Select(d => RealmLines.Bounty(day.AddDays(d))).ToHashSet();
            Assert.Equal(RealmLines.All.Length, bounties.Count);
            Assert.Same(RealmLines.Bounty(day), RealmLines.Bounty(day.AddHours(23)));
            Assert.Same(RealmLines.OfItem("Realmforged Dirk of Cronus"), RealmLines.OfBoss("Cube God"));
            Assert.Same(RealmLines.OfItem("Dirk of Cronus"), RealmLines.OfCore("Cube Fragment"));
        }

        // a realm's close: a core per event helped with, an Infernal shard every 3, an Ascended every
        // 10; an event of several kills counts once
        [Fact]
        public void TheClosesCacheGrowsWithTheEvents()
        {
            Assert.Equal((0, 0, 0), RealmLines.CloseCache(0));
            Assert.Equal((1, 0, 0), RealmLines.CloseCache(1));
            Assert.Equal((3, 1, 0), RealmLines.CloseCache(3));
            Assert.Equal((10, 3, 1), RealmLines.CloseCache(10));
            Assert.Equal((25, 8, 2), RealmLines.CloseCache(25));
            foreach (var kind in new[] { "Weapon", "Ability", "Armor", "Accessory" })
            {
                ItemOf($"Infernal {kind} Shard");
                ItemOf($"Ascended {kind} Shard");
            }

            var kills = new List<string> { "Cube Fragment", "Cube Fragment", "Jade Sliver", "Jade Sliver" }
                .Concat(Enumerable.Repeat("Pentaract Iris", 7)).Concat(new[] { "Royal Honeycomb" }).ToList();
            var events = RealmLines.HelpedEvents(kills);
            // two Cube Gods, one statues event, one Pentaract (7 of 5 towers), one of three bees doesn't count
            Assert.Equal(2, events.Count(e => e == "Cube Fragment"));
            Assert.Equal(1, events.Count(e => e == "Jade Sliver"));
            Assert.Equal(1, events.Count(e => e == "Pentaract Iris"));
            Assert.DoesNotContain("Royal Honeycomb", events);
            Assert.Single(RealmLines.HelpedEvents(new[] { "Jade Sliver" }));
            Assert.Empty(RealmLines.HelpedEvents(new string[0]));
        }

        // a Realmforged item's data: what's not set stays out (an untouched item's data is as before),
        // and what is comes back as it went in
        [Fact]
        public void ItemDataKeepsFormTemperAndChronicle()
        {
            var bare = new ItemData { ObjectId = "Realmforged Dirk of Cronus" };
            var json = bare.GetData();
            Assert.DoesNotContain("Form", json);
            Assert.DoesNotContain("Temper", json);
            Assert.DoesNotContain("Chronicle", json);
            Assert.Equal((0, 0, 0), (bare.FormIndex, bare.TemperRank, bare.ChronicleOf(RealmLines.ChronicleEvents)));

            var full = new ItemData { ObjectId = "Realmforged Dirk of Cronus", Form = 1, Temper = 4, Forger = "Tester", Chronicle = new[] { 30, 2, 7 } };
            var back = ItemData.CreateData(full.GetData());
            Assert.Equal((1, 4, "Tester"), (back.FormIndex, back.TemperRank, back.Forger));
            Assert.Equal(7, back.ChronicleOf(RealmLines.ChronicleRealms));
            Assert.Equal(RealmLines.MaxTemper, new ItemData { Temper = 12 }.TemperRank);
        }

        // every Realmforged ability, in both forms at every rank, does what its ability does: what it
        // summons or builds is in the game, tempering never takes anything away, and the forms that
        // change its numbers change them as written
        [Fact]
        public void EveryFormCastsSomethingThatExists()
        {
            var data = Data.Value;
            foreach (var line in RealmLines.All.Where(l => !l.Weapon))
            {
                var item = data.Items[data.IdToObjectType[line.Forged]];
                for (var form = 0; form < 2; form++)
                {
                    var power = line.Forms[form];
                    var bare = Player.RealmEffectsOf(item, power, 0);
                    Assert.NotEmpty(bare);
                    for (var rank = 0; rank <= RealmLines.MaxTemper; rank++)
                    {
                        var effects = Player.RealmEffectsOf(item, power, rank);
                        Assert.Equal(bare.Count, effects.Count);
                        for (var i = 0; i < effects.Count; i++)
                        {
                            var e = effects[i];
                            Assert.True(e.TotalDamage >= bare[i].TotalDamage && e.ImpactDamage >= bare[i].ImpactDamage
                                && e.PulseHeal >= bare[i].PulseHeal, $"{line.Forged} {power} rank {rank}");
                            if (e.Effect == ActivateEffects.Summon)
                                Assert.True(data.IdToObjectType.ContainsKey(e.ObjectId + " Summon"), $"{power}: no {e.ObjectId} Summon");
                            if (e.Effect == ActivateEffects.BuildTower)
                                Assert.True(data.IdToObjectType.ContainsKey(e.ObjectId), $"{power}: no {e.ObjectId}");
                        }
                    }
                    if (power == "CrystalWall")
                        Assert.DoesNotContain(bare, e => e.Effect == ActivateEffects.StatBoostAura);
                    if (power == "Overclock")
                    {
                        var turret = Player.RealmEffectsOf(item, power, 0).Single(e => e.Effect == ActivateEffects.BuildTower);
                        Assert.Equal((10000, 1000, 1400), (turret.DurationMS, turret.TurretHp, turret.TotalDamage));
                    }
                }
            }
        }

        // a tempered ability's summons and turrets hit as much harder as its own shots do
        [Fact]
        public void SummonsHitAsTheirAbilityIsTempered()
        {
            var ally = (WorldServer.core.objects.Entity)RuntimeHelpers.GetUninitializedObject(typeof(WorldServer.core.objects.Entity));
            ally.AllyDamagePercent = 100;
            Assert.Equal(500, ally.AllyDamage(500));
            ally.AllyDamagePercent = RealmLines.AbilityPercent(RealmLines.MaxTemper);
            Assert.Equal(500 * RealmLines.AbilityPercent(RealmLines.MaxTemper) / 100, ally.AllyDamage(500));
            Assert.True(ally.AllyDamage(500) > 500);
        }
    }
}
