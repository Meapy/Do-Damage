using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // The Elder dungeons' loot, read from the real behaviours (BehaviorDb, the Doomed Realms ones too).
    [Collection("BehaviorDb")]
    public class ElderDungeonsTests
    {
        private static readonly Lazy<Audit> Data = new Lazy<Audit>(() => new Audit());
        private readonly ITestOutputHelper _out;

        public ElderDungeonsTests(ITestOutputHelper output) => _out = output;

        // Each Elder dungeon's boss and its Potion of Max (every boss drops its loot itself).
        public static readonly TheoryData<string, string> MaxPotions = new TheoryData<string, string>
        {
            { "Elder Tomb Attacker", "Potion of Max Life" },
            { "Elder Tomb Defender", "Potion of Max Life" },
            { "Elder Tomb Support", "Potion of Max Life" },
            { "Elder Dreadstump the Pirate King", "Potion of Max Attack" },
            { "Elder Arachna the Spider Queen", "Potion of Max Defense" },
            { "Elder Stheno the Snake Queen", "Potion of Max Speed" },
            { "Elder Septavius the Ghost God", "Potion of Max Wisdom" },
            { "Elder Archdemon Malphas", "Potion of Max Vitality" },
            { "Elder Thessal the Mermaid Goddess", "Potion of Max Mana" },
            { "Elder Masked Party God", "Potion of Max Speed" },
            { "Elder Mixcoatl the Masked God", "Potion of Max Dexterity" },
            { "Elder Lord Ruthven", "Potion of Max Attack" },
            { "Elder Limon the Sprite God", "Potion of Max Dexterity" },
            { "Elder Davy Jones", "Potion of Max Wisdom" },
            { "Elder NM Blue Dragon God", "Potion of Max Wisdom" },
            { "Elder NM Red Dragon God", "Potion of Max Vitality" },
            { "Elder NM Black Dragon God", "Potion of Max Dexterity" },
            { "Elder NM Green Dragon God", "Potion of Max Speed" },
            { "Elder LOD Nikao the Azure Dragon", "Potion of Max Wisdom" },
            { "Elder LOD Pyyr the Crimson Dragon", "Potion of Max Vitality" },
            { "Elder LOD Feargus the Obsidian Dragon", "Potion of Max Dexterity" },
            { "Elder LOD Limoz the Veridian Dragon", "Potion of Max Speed" },
            { "Elder Ivory Wyvern", "Potion of Max Life" },
            { "Elder Ivory Wyvern", "Potion of Max Mana" },
            { "Elder lod Ivory Wyvern", "Potion of Max Life" },
            { "Elder lod Ivory Wyvern", "Potion of Max Mana" },
            { "Elder shtrs Bridge Sentinel", "Potion of Max Defense" },
            { "Elder shtrs Twilight Archmage", "Potion of Max Mana" },
            { "Elder shtrs The Forgotten King", "Potion of Max Life" },
            { "Elder LH Marble Colossus", "Potion of Max Defense" },
            { "Elder LH Malus 2", "Potion of Max Attack" },
            { "Elder LH Void Entity", "Potion of Max Life" },
            { "Elder Arena Ghost Bride", "Potion of Max Speed" },
            { "Elder Arena Grave Caretaker", "Potion of Max Wisdom" },
            { "Elder Ghost of Skuld", "Potion of Max Vitality" },
            { "Elder ic Esben the Unwilling", "Potion of Max Mana" },
            { "Elder Dr Terrible", "Potion of Max Wisdom" },
            { "Elder Horrific Creation", "Potion of Max Wisdom" },
            { "Elder Kaldrun, the Rime Warden", "Potion of Max Life" },
            { "Elder Ysolde, the Aurora Oracle", "Potion of Max Life" },
            { "Elder Hrimgar, the Frost Reaver", "Potion of Max Life" },
        };

        public static readonly TheoryData<string, string, double> DungeonKeys = new TheoryData<string, string, double>
        {
            { "Elder Dreadstump the Pirate King", "Elder Pirate Cave Key", 0.01 },
            { "Elder Active Sarcophagus", "Elder Tomb Key", 0.01 },
            { "Elder Arachna the Spider Queen", "Elder Spider Den Key", 0.01 },
            { "Elder Stheno the Snake Queen", "Elder Snake Pit Key", 0.1 },
            { "Elder Septavius the Ghost God", "Elder Undead Lair Key", 0.009 },
            { "Elder Limon the Sprite God", "Elder Sprite World Key", 0.1 },
            { "Elder Archdemon Malphas", "Elder Abyss Key", 0.01 },
            { "Elder NM Blue Dragon God", "Elder Draconis Key", 0.01 },
            { "Elder LOD Nikao the Azure Dragon", "Elder Draconis Key", 0.01 },
            { "Elder Ivory Wyvern", "Elder Ivory Wyvern Key", 0.01 },
            { "Elder Thessal the Mermaid Goddess", "Elder Ocean Trench Key", 0.01 },
            { "Elder Lord Ruthven", "Elder Manor Key", 0.01 },
            { "Elder Mixcoatl the Masked God", "Elder Jungle Key", 0.01 },
            { "Elder Davy Jones", "Elder Davy Key", 0.009 },
            { "Elder Masked Party God", "Elder Beach Key", 0.01 },
            { "Elder lod Ivory Wyvern", "Elder Ivory Wyvern Key", 0.01 },
            { "Elder shtrs The Forgotten King", "Elder Shatters Key", 0.02 },
            { "Elder LH Marble Colossus", "Elder Lost Halls Key", 0.01 },
            { "Elder LH Malus 2", "Elder Lost Halls Key", 0.01 },
            { "Elder LH Void Entity", "Elder Lost Halls Key", 0.02 },
            { "Elder Arena Ghost Bride", "Elder Cemetery Key", 0.01 },
            { "Elder Arena Grave Caretaker", "Elder Cemetery Key", 0.01 },
            { "Elder Ghost of Skuld", "Elder Cemetery Key", 0.02 },
            { "Elder ic Esben the Unwilling", "Elder Ice Cave Key", 0.01 },
            { "Elder Dr Terrible", "Elder Lab Key", 0.01 },
            { "Elder Horrific Creation", "Elder Lab Key", 0.01 },
            { "Elder Kaldrun, the Rime Warden", "Elder Ice Tomb Key", 0.01 },
        };

        // A rare drop: there, but not most kills (Doomed Realms gave some bosses one nearly every kill)
        [Theory]
        [MemberData(nameof(MaxPotions))]
        public void EveryElderBossDropsItsPotionOfMax(string boss, string potion)
        {
            Assert.True(Data.Value.Loot.TryGetValue(boss, out var drops), $"{boss} has no loot");
            var chances = drops.Where(d => d.Item == potion).Select(d => d.Probabilty).ToList();
            Assert.True(chances.Count > 0, $"{boss} doesn't drop a {potion}");
            Assert.All(chances, c => Assert.InRange(c, 0.005, 0.1));
        }

        [Theory]
        [MemberData(nameof(DungeonKeys))]
        public void EveryElderDungeonDropsItsOwnKeyAtItsRegularRate(string boss, string key, double chance)
        {
            Assert.True(Data.Value.Loot.TryGetValue(boss, out var drops), $"{boss} has no loot");
            Assert.Contains(chance, drops.Where(d => d.Item == key).Select(d => d.Probabilty));
        }

        // Every boss drops its loot itself, never a chest or balloon it leaves: so every boss that
        // leaves remains has loot of its own, and with it rolls the Necromantic Relic
        // (Loot.ExtraLootTables runs only for a monster with loot).
        [Fact]
        public void EveryBossThatLeavesRemainsHasItsOwnLoot()
        {
            var a = Data.Value;
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "data", "resurrection.json");
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            var bosses = doc.RootElement.GetProperty("bosses").EnumerateArray().Select(b => b.GetProperty("boss").GetString()).ToList();
            Assert.Contains("Elder NM Blue Dragon God", bosses);
            foreach (var boss in bosses)
                Assert.True(a.Loot.TryGetValue(boss, out var drops) && drops.Count > 0, $"{boss} has no loot of its own");
        }

        // The loot chests and balloons bosses once left are gone: nothing turns into one or spawns one.
        [Theory]
        [InlineData("lod Blue Loot Balloon")]
        [InlineData("lod Red Loot Balloon")]
        [InlineData("lod Green Loot Balloon")]
        [InlineData("lod Black Loot Balloon")]
        [InlineData("lod Ivory Loot")]
        [InlineData("shtrs Loot Balloon Bridge")]
        [InlineData("shtrs Loot Balloon Mage")]
        [InlineData("shtrs Loot Balloon King")]
        [InlineData("Coffin")]
        [InlineData("Puppet Loot Chest")]
        [InlineData("ic Loot Balloon")]
        [InlineData("md1 Loot Balloon Shaitan")]
        [InlineData("Ice Tomb Chest")]
        public void NoBossLeavesALootChest(string chest)
        {
            var a = Data.Value;
            var types = new[] { chest, "Elder " + chest }.Where(a.Data.IdToObjectType.ContainsKey).Select(id => a.Data.IdToObjectType[id]).ToHashSet();
            Assert.NotEmpty(types);
            foreach (var (owner, root) in a.States)
                foreach (var b in All(root).SelectMany(s => s.Behaviors))
                {
                    var name = b.GetType().Name;
                    var target = name is "TransformOnDeath" or "Transform" ? Field<ushort>(b, "target")
                        : name == "Spawn" ? Field<ushort>(b, "_children") : (ushort)0;
                    if (types.Contains(target))
                        Assert.Fail($"{a.Data.ObjectTypeToId[owner]} leaves a {a.Data.ObjectTypeToId[target]}");
                }
        }

        [Theory]
        [InlineData("Elder NM Blue Dragon God", "Elder Ivory Wyvern Key")]
        [InlineData("Elder lod Ivory Wyvern", "Elder Draconis Key")]
        [InlineData("Elder LOD Nikao the Azure Dragon", "Elder Ivory Wyvern Key")]
        [InlineData("Elder Ivory Wyvern", "Elder Draconis Key")]
        public void ElderDungeonLootDoesNotIncludeAnotherDungeonsKey(string boss, string key)
        {
            Assert.True(Data.Value.Loot.TryGetValue(boss, out var drops), $"{boss} has no loot");
            Assert.DoesNotContain(drops, d => d.Item == key);
        }

        // Players can teleport to each other in every Elder dungeon, as in the regular ones
        [Fact]
        public void EveryElderDungeonAllowsTeleport()
        {
            var worlds = Data.Value.Data.AllWorlds.Where(w => w.IdName.Contains("Elder")).ToList();
            Assert.True(worlds.Count >= 18, $"only {worlds.Count} Elder worlds");
            Assert.All(worlds, w => Assert.True(w.AllowTeleport, $"{w.IdName} disables teleport"));
        }

        // Every world allows teleporting except the hubs and the admin test maps
        [Fact]
        public void EveryDungeonAllowsTeleport()
        {
            var noTeleport = new[] { "Nexus", "Vault", "Daily Quest Room", "testadmin1", "oldnexus" };
            var worlds = Data.Value.Data.AllWorlds.Where(w => !noTeleport.Contains(w.IdName)).ToList();
            Assert.True(worlds.Count >= 50, $"only {worlds.Count} worlds");
            Assert.All(worlds, w => Assert.True(w.AllowTeleport, $"{w.IdName} disables teleport"));
        }

        // The Shatters runs on hidden objects that watch each other by name (switches, gates, bridge
        // closers, timers, chest spawners): each needs its Elder copy and that copy its behaviour,
        // or the Elder Shatters' gates open at once and its bosses leave no loot.
        [Fact]
        public void EveryShattersObjectHasItsElderVersion()
        {
            var a = Data.Value;
            var data = a.Data;
            // (the Avatar of the Forgotten King's own, in the realm, have no Elder version)
            var avatars = new[] { "shtrs Defense System", "shtrs shadowmans", "shtrs eyeswarmer", "shtrs Pillar 1", "shtrs Pillar 2", "shtrs Pillar 3", "shtrs Pillar 4" };
            var regular = data.ObjectDescs.Values.Where(d => (d.IdName.StartsWith("shtrs ") || d.IdName == "Tooky Shatters Master")
                && a.Defined.Contains(d.ObjectType) && !avatars.Contains(d.IdName)).ToList();
            Assert.True(regular.Count >= 60, $"only {regular.Count} Shatters objects with a behaviour");
            foreach (var d in regular)
            {
                Assert.True(data.IdToObjectType.TryGetValue("Elder " + d.IdName, out var elder), $"{d.IdName} has no Elder version");
                Assert.True(a.Defined.Contains(elder), $"Elder {d.IdName} has no behaviour");
            }
            foreach (var ground in new[] { "shtrs Bridge", "shtrs Pure Evil", "shtrs Shattered Floor", "shtrs Disaster Floor", "Dark Cobblestone", "Hot Lava" })
                Assert.True(data.IdToTileType.ContainsKey("Elder " + ground), $"no Elder {ground}");
            Assert.True(data.IdToTileType.ContainsKey("Elder shtrs Bridge Lit 1"));

            // the three bosses are quest monsters (the arrow, their health at the top of the screen),
            // and so is the Cursed Crown that turns into the King: without it no quest monster is
            // left once the Archmage falls, and the dungeon would count as cleared there
            foreach (var id in new[] { "shtrs Bridge Sentinel", "shtrs Twilight Archmage", "shtrs The Forgotten King", "shtrs The Cursed Crown" })
            {
                Assert.True(data.ObjectDescs[data.IdToObjectType[id]].Quest, $"{id} is no quest");
                Assert.True(data.ObjectDescs[data.IdToObjectType["Elder " + id]].Quest, $"Elder {id} is no quest");
                if (!id.EndsWith("Crown"))
                    Assert.True(data.ObjectDescs[data.IdToObjectType["Empowered Elder " + id]].Quest, $"Empowered Elder {id} is no quest");
            }

            var portal = data.Portals.Values.Single(p => p.IdName == "Elder Shatters Portal");
            Assert.Equal("The Elder Shatters", portal.DungeonName);
            Assert.Contains(data.AllWorlds, w => w.IdName == "The Elder Shatters");
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Shatters Key").ActivateEffects, e => e.Id == "Elder Shatters Portal");
        }

        // Raised by a Necromantic Relic, each Elder Shatters boss drops its Elder loot again and an
        // item of its own.
        [Theory]
        [InlineData("Elder shtrs Bridge Sentinel", "Potion of Max Defense", "Snare of the Bridge Sentinel", "Bracer of the Elder Guardian")]
        [InlineData("Elder shtrs Twilight Archmage", "Potion of Max Mana", "Twilight Cataclysm", "The Eclipsed Gemstone")]
        [InlineData("Elder shtrs The Forgotten King", "Potion of Max Life", "Shroud of the Forgotten King", "The Remembered Crown")]
        public void TheShattersEmpoweredBossesDropTheirElderLoot(string boss, string potion, string item, string ring)
        {
            var a = Data.Value;
            Assert.True(a.Data.IdToObjectType.ContainsKey(boss + " Remains"), $"{boss} leaves no remains");
            Assert.True(a.Loot.TryGetValue("Empowered " + boss, out var drops), $"Empowered {boss} has no loot");
            foreach (var id in new[] { potion, item, ring })
                Assert.Contains(drops, d => d.Item == id);
            Assert.Contains(drops, d => d.Item == null && d.Tier >= 13);
            foreach (var id in new[] { item, ring })
                Assert.False(string.IsNullOrEmpty(a.Data.Items.Values.Single(i => i.ObjectId == id).RelicPower), $"{id} has no power");
        }

        // Each Elder Shatters boss has a phase the regular one doesn't. The King's replaces his death
        // at a tenth of his health: the transition into it sits on his root state and fires every
        // tick from then on, so the phase must be one state without children (switching to the
        // state he is in does nothing; with children it would restart them every tick) that ends
        // in his death by itself.
        [Theory]
        [InlineData("shtrs Bridge Sentinel", "Judgement")]
        [InlineData("shtrs Twilight Archmage", "Eclipse")]
        [InlineData("shtrs The Forgotten King", "Remembered")]
        public void TheElderShattersBossesHaveTheirOwnPhase(string boss, string phase)
        {
            var a = Data.Value;
            State Root(string id) => a.States[a.Data.IdToObjectType[id]];
            static IEnumerable<State> All(State s) => new[] { s }.Concat(s.States.SelectMany(All));
            static IEnumerable<string> Targets(State s) => s.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name);

            var regular = Root(boss);
            var elder = Root("Elder " + boss);
            Assert.DoesNotContain(phase, All(regular).SelectMany(Targets));
            Assert.Contains(phase, All(elder).SelectMany(Targets));
            var state = All(elder).Single(s => s.Name == phase);
            Assert.Empty(state.States);
            Assert.NotEmpty(state.Transitions);     // it leads on: never a dead end

            if (phase == "Remembered")
            {
                Assert.Equal(new[] { "Death" }, Targets(regular));
                Assert.Equal(new[] { "Remembered" }, Targets(elder));
                Assert.Equal(new[] { "Suicide" }, Targets(state));
            }
        }

        // The Elder Lost Halls, and the Elder Cultist Hideout and Elder Void it leads to: every object
        // of the three whose behaviour the regular dungeons define has its Elder copy with a
        // behaviour (the Colossus room's controller, the pillar summoners, the rocks, the Void's
        // controller), or the Elder Colossus would never rise, or rise without its fight.
        [Fact]
        public void EveryLostHallsObjectHasItsElderVersion()
        {
            var a = Data.Value;
            var data = a.Data;
            // (the Lost Sentry is the realm's, where the Lost Halls' portal comes from)
            var regular = data.ObjectDescs.Values.Where(d => d.IdName.StartsWith("LH ") && a.Defined.Contains(d.ObjectType)
                && !d.IdName.StartsWith("LH Lost Sentry")).ToList();
            Assert.True(regular.Count >= 95, $"only {regular.Count} Lost Halls objects with a behaviour");
            foreach (var d in regular)
            {
                Assert.True(data.IdToObjectType.TryGetValue("Elder " + d.IdName, out var elder), $"{d.IdName} has no Elder version");
                Assert.True(a.Defined.Contains(elder), $"Elder {d.IdName} has no behaviour");
            }
            foreach (var ground in new[] { "LH Main Tile", "LH Hall Tile", "LH Cult Main Tile", "LH Void Platform" })
                Assert.True(data.IdToTileType.ContainsKey("Elder " + ground), $"no Elder {ground}");

            // the way in (a portal the three regular bosses leave half the time, and a key), and
            // the ways on from the Elder Colossus room
            foreach (var (portal, world) in new[] { ("Elder Lost Halls Portal", "Elder Lost Halls"), ("Elder LH Cult Portal", "Elder Cultist Hideout"),
                ("Elder LH Void Portal", "The Elder Void") })
            {
                Assert.Equal(world, data.Portals.Values.Single(p => p.IdName == portal).DungeonName);
                Assert.Contains(data.AllWorlds, w => w.IdName == world);
            }
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Lost Halls Key").ActivateEffects, e => e.Id == "Elder Lost Halls Portal");
            foreach (var boss in new[] { "LH Marble Colossus", "LH Malus 2", "LH Void Entity" })
            {
                bool Leads(string id) => All(a.States[data.IdToObjectType[id]]).SelectMany(s => s.Behaviors)
                    .Any(b => b.GetType().Name == "DropPortalOnDeath" && Field<ushort>(b, "_target") == data.IdToObjectType["Elder Lost Halls Portal"]
                        && Field<float>(b, "_probability") > 0);
                Assert.True(Leads(boss), $"{boss} doesn't lead to the Elder Lost Halls");
                Assert.False(Leads("Elder " + boss), $"Elder {boss} leads back into the Elder Lost Halls");
            }

            // the Elder controller raises the Elder Colossus or opens the Elder hideout, and leaves
            // the Elder Void's mark, which the Vial of Pure Darkness turns into the Elder Void's
            // portal (Player.UseItem.Items.cs, ChangeObjectTarget)
            var spawns = All(a.States[data.IdToObjectType["Elder LH Monster Spawner"]]).SelectMany(s => s.Behaviors)
                .Where(b => b.GetType().Name == "Spawn").Select(b => data.ObjectTypeToId[Field<ushort>(b, "_children")]).ToList();
            Assert.Equal(new[] { "Elder LH Cult Portal", "Elder LH Marble Colossus", "Elder LH Vial Effect" }, spawns.OrderBy(s => s));
            var vial = data.Items.Values.Single(i => i.ObjectId == "Vial of Pure Darkness").ActivateEffects.Single(e => e.Effect == ActivateEffects.ChangeObject);
            Assert.Equal("Lost Halls", vial.OnlyInArea);
            Assert.True(data.IdToObjectType.ContainsKey("Elder " + vial.TargetId) && data.IdToObjectType.ContainsKey("Elder " + vial.NewId));
        }

        // The Elder Ice Cave and the Elder Inner Sanctum: the way in and on, every spawner's Elder
        // copy with its behaviour, the Elder Esben's own phases, and his white bag.
        [Fact]
        public void TheElderIceCaveLeadsToTheElderEsben()
        {
            var a = Data.Value;
            var data = a.Data;
            foreach (var (portal, world) in new[] { ("Elder Ice Cave Portal", "Elder Ice Cave"), ("Elder Inner Sanctum Portal", "The Elder Inner Sanctum") })
            {
                Assert.Equal(world, data.Portals.Values.Single(p => p.IdName == portal).DungeonName);
                Assert.Contains(data.AllWorlds, w => w.IdName == world);
            }
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Ice Cave Key").ActivateEffects, e => e.Id == "Elder Ice Cave Portal");

            // the regular Esben leads there half the time, the Elder one not back again
            bool Leads(string id) => All(a.States[data.IdToObjectType[id]]).SelectMany(s => s.Behaviors)
                .Any(b => b.GetType().Name == "DropPortalOnDeath" && Field<ushort>(b, "_target") == data.IdToObjectType["Elder Ice Cave Portal"]
                    && Field<float>(b, "_probability") > 0);
            Assert.True(Leads("ic Esben the Unwilling"));
            Assert.False(Leads("Elder ic Esben the Unwilling"));

            // the spawners and helpers the fight orders about by name
            foreach (var id in new[] { "ic boss spawner live", "ic boss manager", "ic boss purifier generator", "ic boss purifier", "Big Yeti", "Snow Bat Mama", "Snow Bat" })
                Assert.True(a.Defined.Contains(data.IdToObjectType["Elder " + id]), $"Elder {id} has no behaviour");
            var opens = All(a.States[data.IdToObjectType["Elder ic boss spawner live"]]).SelectMany(s => s.Behaviors)
                .Where(b => b.GetType().Name == "Spawn").Select(b => data.ObjectTypeToId[Field<ushort>(b, "_children")]);
            Assert.Equal(new[] { "Elder Inner Sanctum Portal" }, opens);

            // his Elder phases: the Cornus Unbound at a tenth (reached from the fight's parent, so
            // it doesn't restart every tick) and the Risen cycle of his Empowered form
            static IEnumerable<string> Targets(State s) => s.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name);
            var regular = All(a.States[data.IdToObjectType["ic Esben the Unwilling"]]).ToList();
            var elder = All(a.States[data.IdToObjectType["Elder ic Esben the Unwilling"]]).ToList();
            foreach (var phase in new[] { "cornus", "risen1" })
            {
                Assert.DoesNotContain(phase, regular.SelectMany(Targets));
                Assert.Contains(phase, elder.SelectMany(Targets));
            }
            var fight = elder.Single(s => s.Name == "fight");
            Assert.Contains("cornus", Targets(fight));
            Assert.DoesNotContain(elder.Single(s => s.Name == "cornus"), All(fight));
            Assert.Equal("die", Targets(elder.Single(s => s.Name == "cornus2")).Single());

            // his white bag: a Summoner's scroll with its power, its summon and thrall fighting
            var scroll = data.Items.Values.Single(i => i.ObjectId == "Scroll of the Unwilling");
            Assert.Equal(128, scroll.SlotType);
            Assert.Equal("Unwilling", scroll.RelicPower);
            Assert.Equal(6, scroll.BagType);
            Assert.Contains(data.IdToObjectType["Unwilling Shade Summon"], a.Defined);
            Assert.Contains(data.IdToObjectType["Unwilling Thrall"], a.Defined);
            Assert.Contains(a.Loot["Elder ic Esben the Unwilling"], d => d.Item == "Scroll of the Unwilling");
            Assert.DoesNotContain(a.Loot["ic Esben the Unwilling"], d => d.Item == "Scroll of the Unwilling");
            Assert.Contains(a.Loot["Empowered Elder ic Esben the Unwilling"], d => d.Item == "Scroll of the Unwilling" && d.Probabilty >= 0.015);
        }

        // The Elder Ice Tomb: the way in (from the last of the regular Court to fall, so once a run),
        // each of the three's own phase and the Long Night, which the regular Court never enters, and
        // what each leaves when raised: an item for a class of its own.
        [Fact]
        public void TheElderIceTombHasItsOwnCourt()
        {
            var a = Data.Value;
            var data = a.Data;
            var portal = data.IdToObjectType["Elder Ice Tomb Portal"];
            Assert.Equal("Elder Ice Tomb", data.Portals[portal].DungeonName);
            Assert.Contains(data.AllWorlds, w => w.IdName == "Elder Ice Tomb");
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Ice Tomb Key").ActivateEffects, e => e.Id == "Elder Ice Tomb Portal");

            static IEnumerable<string> Targets(State s) => s.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name);
            var court = new[]
            {
                ("Kaldrun, the Rime Warden", "Siege", "Star of the Rime Warden", 25, "Avalanche"),
                ("Ysolde, the Aurora Oracle", "Dawn", "Quill of the Stolen Dawn", 138, "StolenLight"),
                ("Hrimgar, the Frost Reaver", "Great Hunt", "Lute of the Great Hunt", 28, "GreatHunt"),
            };
            var three = court.Select(c => data.IdToObjectType[c.Item1]).OrderBy(t => t).ToArray();
            foreach (var (boss, phase, item, slot, power) in court)
            {
                var regular = All(a.States[data.IdToObjectType[boss]]).ToList();
                var elder = All(a.States[data.IdToObjectType["Elder " + boss]]).ToList();
                var way = regular.SelectMany(s => s.Behaviors).Single(b => b.GetType().Name == "DropPortalOnDeath" && Field<ushort>(b, "_target") == portal);
                Assert.Equal(0.5f, Field<float>(way, "_probability"));
                Assert.Equal(three, Field<ushort[]>(way, "_lastOf").OrderBy(t => t));
                Assert.DoesNotContain(elder.SelectMany(s => s.Behaviors), b => b.GetType().Name == "DropPortalOnDeath"
                    && Field<ushort>(b, "_target") == portal && Field<float>(b, "_probability") > 0);

                Assert.DoesNotContain(phase, regular.SelectMany(Targets));
                Assert.Contains(phase, elder.SelectMany(Targets));
                // every state it can be sent to is one of its own
                var names = elder.Select(s => s.Name).ToHashSet();
                Assert.All(elder.SelectMany(Targets), t => Assert.Contains(t, names));

                var it = data.Items.Values.Single(i => i.ObjectId == item);
                Assert.Equal((slot, power, 6), (it.SlotType, it.RelicPower, it.BagType));
                Assert.Contains(a.Loot["Empowered Elder " + boss], d => d.Item == item && d.Probabilty >= 0.015);
                Assert.DoesNotContain(a.Loot["Elder " + boss], d => d.Item == item);
                Assert.Contains("Elder " + boss, WorldServer.core.resurrection.EmpoweredSignatures.Bosses);
            }
        }

        // Its keepers make a last stand the regular ones don't, and its braziers light the floor.
        [Fact]
        public void TheElderIceTombsKeepersAndBraziers()
        {
            var a = Data.Value;
            var data = a.Data;
            foreach (var (keeper, stand) in new[] { ("Rime Colossus", "Landslide"), ("Aurora Matron", "Last Light"), ("Frostfang Alpha", "Last Howl") })
            {
                Assert.DoesNotContain(All(a.States[data.IdToObjectType[keeper]]), s => s.Name == stand);
                var elder = All(a.States[data.IdToObjectType["Elder " + keeper]]).ToList();
                Assert.Contains(elder, s => s.Name == stand);
                Assert.Contains(elder.SelectMany(s => s.Transitions).SelectMany(t => t.TargetState), t => t.Name == stand);
            }
            // a shade with nobody left to mourn goes without a shot
            foreach (var boss in new[] { "Kaldrun", "Ysolde", "Hrimgar" })
            {
                var wake = a.States[data.IdToObjectType[$"Elder {boss}'s Shade"]].States[0];
                Assert.Equal("Wake", wake.Name);
                Assert.Equal(new[] { "Gone", "Rise" }, wake.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name));
                Assert.DoesNotContain(wake.Behaviors, b => b is Shoot);
            }
            var map = data.GetWorldData(data.GetWorld("Elder Ice Tomb").MapJM[0]);
            Assert.NotNull(map);
            foreach (var floor in new[] { "Elder Ice Tomb Floor", "Elder Glacier Floor", "Elder Tomb Mosaic", "Elder Bone Floor" })
                for (var n = 1; n <= 3; n++)
                    Assert.False(data.Tiles[data.IdToTileType[$"{floor} Lit {n}"]].NoWalk);
        }

        // The raised Court fires shots drawn for it, not the living one's; and what an Elder dungeon's
        // floors are drawn as (tools/elder/drawn/floors.py, tools/ice_tomb/elder_tiles.py) is a picture
        // laid over many squares, which a floor dropped from those lists quietly loses.
        [Fact]
        public void TheRaisedCourtsShotsAndTheElderFloorsPictures()
        {
            var data = Data.Value.Data;
            foreach (var boss in new[] { "Kaldrun, the Rime Warden", "Ysolde, the Aurora Oracle", "Hrimgar, the Frost Reaver" })
            {
                var living = data.ObjectDescs[data.IdToObjectType["Elder " + boss]].Projectiles.Values.Select(p => p.ObjectId).ToHashSet();
                var raised = data.ObjectDescs[data.IdToObjectType["Empowered Elder " + boss]].Projectiles.Values.Select(p => p.ObjectId).ToList();
                Assert.DoesNotContain(raised, living.Contains);
                Assert.Contains(raised, id => id.StartsWith("Raised "));
                Assert.All(raised, id => Assert.True(data.IdToObjectType.ContainsKey(id), id));
            }
            foreach (var (file, floors) in new[]
                     {
                         ("ElderGrounds.xml", new[] { "Lab Floor", "Lab Broken Floor", "Lab Grate Floor", "Lab Floor Power", "Lab Floor Lit 1" }),
                         ("ElderIceTombGrounds.xml", new[] { "Ice Tomb Floor", "Glacier Floor", "Tomb Mosaic", "Bone Floor", "Lake Ice", "Court Marble", "Ice Tomb Floor Lit 1" }),
                     })
            {
                var grounds = System.Xml.Linq.XElement.Load(Path.Combine(AppContext.BaseDirectory, "resources", "xml", "custom", file)).Elements("Ground")
                    .ToDictionary(g => (string)g.Attribute("id"));
                Assert.All(floors, f => Assert.NotNull(grounds["Elder " + f].Element("Mosaic")));
            }
        }

        // The Snow Bat's sonar spinners fly out and vanish (they stood still for 5 s, a carpet of
        // them round every bat)
        [Fact]
        public void SnowBatSpinnersMove()
        {
            var data = Data.Value.Data;
            foreach (var id in new[] { "Snow Bat", "Elder Snow Bat" })
            {
                var shot = data.ObjectDescs[data.IdToObjectType[id]].Projectiles[0];
                Assert.True(shot.Speed > 0, $"{id}'s spinner stands still");
                Assert.InRange(shot.LifetimeMS, 500, 2000);
            }
        }

        private static IEnumerable<State> All(State s) => new[] { s }.Concat(s.States.SelectMany(All));

        private static T Field<T>(object o, string name)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null)
                    return (T)Convert.ChangeType(f.GetValue(o), typeof(T));
            }
            throw new MissingFieldException(o.GetType().Name, name);
        }

        // The Elder Mad Lab: the way in, every one of the lab's monsters and hidden helpers in its Elder
        // copy with a behaviour, and the Tesla Coils no tougher (some ninety of them hold a door shut).
        [Fact]
        public void TheElderMadLabIsWhole()
        {
            var a = Data.Value;
            var data = a.Data;
            Assert.Equal("Elder Mad Lab", data.Portals.Values.Single(p => p.IdName == "Elder Mad Lab Portal").DungeonName);
            Assert.Contains(data.AllWorlds, w => w.IdName == "Elder Mad Lab");
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Lab Key").ActivateEffects, e => e.Id == "Elder Mad Lab Portal");
            foreach (var (id, chance) in new[] { ("Dr Terrible", 0.5f), ("Elder Dr Terrible", 0f) })
            {
                var drop = All(a.States[data.IdToObjectType[id]]).SelectMany(s => s.Behaviors)
                    .Single(b => b.GetType().Name == "DropPortalOnDeath" && Field<ushort>(b, "_target") == data.IdToObjectType["Elder Mad Lab Portal"]);
                Assert.Equal(chance, Field<float>(drop, "_probability"));
            }
            foreach (var id in new[] { "Dr Terrible", "Horrific Creation", "Tesla Coil", "Hexxer", "DeHexxer", "Red Gas Spawner UL", "Red Gas Spawner UR",
                "Red Gas Spawner LL", "Red Gas Spawner LR", "Monster Cage", "Dr Terrible Bubble", "Green Potion", "Turret Attack", "Mini Bot",
                "Dr Terrible Mini Bot", "Rampage Cyborg", "Dr Terrible Rampage Cyborg", "Escaped Experiment", "Dr Terrible Escaped Experiment",
                "Enforcer Bot 3000", "Crusher Abomination" })
            {
                Assert.True(data.IdToObjectType.TryGetValue("Elder " + id, out var elder), $"{id} has no Elder version");
                Assert.True(a.Defined.Contains(elder), $"Elder {id} has no behaviour");
            }
            // the Meltdown is the Elder Dr Terrible's alone, and floods with grounds the game has
            Assert.Contains(All(a.States[data.IdToObjectType["Elder Dr Terrible"]]), s => s.Name == "meltdown" && s.Behaviors.Any(b => b.GetType().Name == "GasFlood"));
            Assert.DoesNotContain(All(a.States[data.IdToObjectType["Dr Terrible"]]), s => s.Name == "meltdown");
            Assert.True(data.Tiles[data.IdToTileType["Lab Gas Flood"]].Damaging);
            Assert.False(data.Tiles[data.IdToTileType["Lab Gas Warning"]].Damaging);
            Assert.Contains("Elder Mad Lab", Shared.FameStats.ElderConquerorDungeons);
            // both can be raised, for an item of their own the Elder bosses don't drop
            foreach (var (boss, item, slot, power) in new[] { ("Elder Dr Terrible", "The Terrible Coil", 32, "LiveWire"),
                ("Elder Horrific Creation", "Hands of the Horrific Creation", 200, "Overcharged") })
            {
                var it = data.Items.Values.Single(i => i.ObjectId == item);
                Assert.Equal((slot, power, 6), (it.SlotType, it.RelicPower, it.BagType));
                Assert.Contains(a.Loot["Empowered " + boss], d => d.Item == item && d.Probabilty >= 0.015);
                Assert.DoesNotContain(a.Loot[boss], d => d.Item == item);
                Assert.Contains(boss, WorldServer.core.resurrection.EmpoweredSignatures.Bosses);
            }
            var coil = data.Items.Values.Single(i => i.ObjectId == "The Terrible Coil").ActivateEffects.Single();
            Assert.Equal("Terrible Coil Turret", coil.ObjectId);
            Assert.True(data.IdToObjectType.ContainsKey(coil.ObjectId));
            Assert.Equal("Elder Mad Lab", Shared.FameStats.TrackedDungeons[56]);
            Assert.Equal(data.ObjectDescs[data.IdToObjectType["Tesla Coil"]].MaxHP, data.ObjectDescs[data.IdToObjectType["Elder Tesla Coil"]].MaxHP);
            Assert.Equal(2 * data.ObjectDescs[data.IdToObjectType["Dr Terrible"]].MaxHP, data.ObjectDescs[data.IdToObjectType["Elder Dr Terrible"]].MaxHP);
        }

        // The Elder Lost Halls is laid out anew each visit, as the regular one: every layout builds
        // and its Colossus room (the Elder controller) is there.
        [Fact]
        public void ElderLostHallsLayoutsHoldTheColossusRoom()
        {
            var data = Data.Value.Data;
            var world = data.GetWorld("Elder Lost Halls");
            Assert.NotNull(world.RandomLayout);
            var map = world.MapJM[0];
            var source = data.GetWorldData(map);
            for (var seed = 0; seed < 20; seed++)
            {
                var layout = Shared.terrain.DungeonGenerator.Generate(data, map, source, world.RandomLayout, new Random(seed));
                Assert.True(layout != null, $"seed {seed}: no layout");
                var tiles = Shared.terrain.DungeonGenerator.Import(layout);
                var objs = tiles.Cast<Shared.terrain.TerrainTile>().Select(t => t.TileObj).Where(o => !string.IsNullOrEmpty(o)).ToList();
                Assert.Single(objs.Where(o => o == "Elder LH Monster Spawner"));
                Assert.Equal(4, objs.Count(o => o.StartsWith("Elder LH Marble Defender Activator")));
                Assert.Contains("Elder Brazier", objs);
                Assert.DoesNotContain(objs, o => data.IdToObjectType.TryGetValue(o, out var t) && data.ObjectDescs[t].Enemy && !o.StartsWith("Elder "));
                Assert.Contains(tiles.Cast<Shared.terrain.TerrainTile>(), t => t.Region == TileRegion.Spawn);
            }
        }

        // The Manor, the Locker and the Jungle are laid out anew each visit from their own rooms
        // (terrain/ManorLayout.cs, LockerLayout.cs, JungleLayout.cs). Every layout builds, names only objects and
        // grounds the game has, holds its boss once, and lets players reach every monster: in the
        // Manor without breaking a shelf, but for what the shelves wall in; in the Locker each key
        // with the keys before it (purple, in the start room, opens the purple doors, and so on;
        // barrels break),
        // and Davy Jones with all four; in the Jungle past its plants, which break. The Elder versions hold the Elder monsters and braziers.
        [Theory]
        [InlineData("Manor", false)]
        [InlineData("Manor", true)]
        [InlineData("Locker", false)]
        [InlineData("Locker", true)]
        [InlineData("Jungle", false)]
        [InlineData("Jungle", true)]
        public void GeneratedLayoutsAreWhole(string generator, bool elder)
        {
            var data = Data.Value.Data;
            var prefix = elder ? "Elder " : "";
            var dump = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            int treasures = 0, coffins = 0, sunken = 0, tribe = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = generator switch
                {
                    "Manor" => Shared.terrain.ManorLayout.Generate(seed),
                    "Locker" => Shared.terrain.LockerLayout.Generate(seed),
                    _ => Shared.terrain.JungleLayout.Generate(seed)
                };
                Assert.True(grid != null, $"seed {seed}: no layout");
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        var g = grid.Ground[x, y];
                        var o = grid.Object[x, y];
                        Assert.True(g == null || data.IdToTileType.ContainsKey(g), $"no ground {g}");
                        Assert.True(o == null || data.IdToObjectType.ContainsKey(o), $"no object {o}");
                    }
                var tiles = Shared.terrain.RoomLayouts.Tiles(data, generator, elder, seed);
                var objs = tiles.Cast<Shared.terrain.TerrainTile>().Select(t => t.TileObj).Where(o => !string.IsNullOrEmpty(o)).ToList();
                // BSK_LAYOUT_DUMP=<folder>: the first layouts as JSON (each square's ground, object
                // and region), to look at them without playing
                if (!string.IsNullOrEmpty(dump) && seed < 6)
                {
                    int w = tiles.GetLength(0), h = tiles.GetLength(1);
                    Directory.CreateDirectory(dump);
                    var ground = Enumerable.Range(0, h).Select(y => Enumerable.Range(0, w).Select(x =>
                        data.Tiles.TryGetValue(tiles[x, y].TileId, out var td) ? td.ObjectId : "").ToArray()).ToArray();
                    var objects = Enumerable.Range(0, h).Select(y => Enumerable.Range(0, w).Select(x => tiles[x, y].TileObj ?? "").ToArray()).ToArray();
                    var regions = Enumerable.Range(0, h).Select(y => Enumerable.Range(0, w).Select(x => tiles[x, y].Region.ToString()).ToArray()).ToArray();
                    File.WriteAllText(Path.Combine(dump, $"{prefix}{generator}-{seed}.json"),
                        System.Text.Json.JsonSerializer.Serialize(new { width = w, height = h, ground, objs = objects, regions }));
                }
                if (elder)
                    Assert.Contains("Elder Brazier", objs);
                if (generator == "Manor")
                {
                    Assert.Single(objs.Where(o => o == prefix + "Lord Ruthven"));
                    Assert.DoesNotContain(Unreached(data, tiles, _ => false), id => id == prefix + "Lord Ruthven");
                    Assert.Empty(Unreached(data, tiles, id => id.EndsWith("Bookshelf Destructible")));
                    if (objs.Contains(prefix + "Coffin"))
                        treasures++;
                    coffins += objs.Count(o => o == prefix + "Coffin Deux");
                }
                else if (generator == "Jungle")
                {
                    Assert.Single(objs.Where(o => o == prefix + "Mixcoatl the Masked God"));
                    Assert.Equal(4, objs.Count(o => o == prefix + "Boss Totem"));
                    Assert.Empty(Unreached(data, tiles, id => id.EndsWith("Jungle Plant Solid")));
                    tribe += objs.Count(o => o.StartsWith(prefix + "Mask ") || o.StartsWith(prefix + "Basilisk"));
                }
                else
                {
                    Assert.Single(objs.Where(o => o == prefix + "Davy Jones"));
                    Assert.Equal(8, objs.Count(o => o == prefix + "Ghost Lanturn Off"));
                    sunken += objs.Count(o => o == "Sunken Treasure" || o == "Elder Sunken Treasure");
                    var colours = new[] { "Purple", "Green", "Red", "Yellow" };
                    for (var k = 0; k <= 4; k++)
                    {
                        // the doors the keys before this one opened (and the barrels, which break)
                        var open = colours.Take(k).Select(c => $"GhostShip {c}Door").ToArray();
                        var cut = Unreached(data, tiles, id => open.Any(id.StartsWith) || id.EndsWith("GhostShip Barrel")).ToList();
                        var wanted = k < 4 ? prefix + colours[k] + " Key" : prefix + "Davy Jones";
                        Assert.Single(objs.Where(o => o == wanted));
                        Assert.True(!cut.Contains(wanted), $"seed {seed}: {wanted} out of reach with {k} keys");
                        if (k == 4)
                            Assert.Empty(cut);
                    }
                }
            }
            _out.WriteLine($"{prefix}{generator}: {treasures} treasure rooms, {coffins} Coffin Deux, {sunken} Sunken Treasures, {tribe} Mask men and Basilisks in 40 layouts");
            if (generator == "Manor")
                Assert.InRange(treasures, 4, 30);
            else if (generator == "Jungle")
                Assert.InRange(tribe, 40 * 25, 40 * 150);
            else
                Assert.True(sunken > 0, "no Sunken Treasure in 40 layouts");
        }

        // the monsters and keys a player can't walk up to from the spawn; objects `open` names are walked through
        private static IEnumerable<string> Unreached(Shared.resources.XmlData data, Shared.terrain.TerrainTile[,] tiles, Func<string, bool> open)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Blocks(string id) => !string.IsNullOrEmpty(id) && data.IdToObjectType.TryGetValue(id, out var type)
                && data.ObjectDescs.TryGetValue(type, out var od)
                && (od.Class is "Wall" or "ConnectedWall" or "CaveWall" || od.FullOccupy || od.OccupySquare || od.EnemyOccupySquare);
            bool Walk(int x, int y) => tiles[x, y].TileId != 0xFF && !(data.Tiles.TryGetValue(tiles[x, y].TileId, out var td) && td.NoWalk)
                && (!Blocks(tiles[x, y].TileObj) || open(tiles[x, y].TileObj));
            var seen = new bool[w, h];
            var queue = new Queue<(int x, int y)>();
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                    if (tiles[x, y].Region == TileRegion.Spawn)
                    {
                        seen[x, y] = true;
                        queue.Enqueue((x, y));
                    }
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (a, b) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (a >= 0 && b >= 0 && a < w && b < h && !seen[a, b] && Walk(a, b))
                    {
                        seen[a, b] = true;
                        queue.Enqueue((a, b));
                    }
            }
            for (var x = 1; x < w - 1; x++)
                for (var y = 1; y < h - 1; y++)
                {
                    var id = tiles[x, y].TileObj;
                    if (string.IsNullOrEmpty(id) || Blocks(id) || !data.IdToObjectType.TryGetValue(id, out var type)
                        || !data.ObjectDescs.TryGetValue(type, out var od) || !(od.Enemy || id.EndsWith(" Key")))
                        continue;
                    var near = false;
                    for (var i = -1; i <= 1 && !near; i++)
                        for (var j = -1; j <= 1 && !near; j++)
                            near = seen[x + i, y + j];
                    if (!near)
                        yield return id;
                }
        }

        // Raised by a Necromantic Relic, each of the three drops its Elder loot again and an item
        // of its own, and each of the six items has its power.
        [Theory]
        [InlineData("Elder LH Marble Colossus", "Potion of Max Defense", "Seal of the Risen Colossus", "Lodestone of the Halls")]
        [InlineData("Elder LH Malus 2", "Potion of Max Attack", "Skull of the Final Ritual", "Ring of the Blood Pact")]
        [InlineData("Elder LH Void Entity", "Potion of Max Life", "Bow of the Event Horizon", "The Hollow Sourcestone")]
        public void TheLostHallsBossesCanBeRaised(string boss, string potion, string item, string ring)
        {
            var a = Data.Value;
            Assert.True(a.Data.IdToObjectType.ContainsKey(boss + " Remains"), $"{boss} leaves no remains");
            Assert.True(a.Loot.TryGetValue("Empowered " + boss, out var drops), $"Empowered {boss} has no loot");
            foreach (var id in new[] { potion, item, ring })
                Assert.Contains(drops, d => d.Item == id);
            Assert.Contains(drops, d => d.Item == null && d.Tier >= 14);
            foreach (var id in new[] { item, ring })
                Assert.False(string.IsNullOrEmpty(a.Data.Items.Values.Single(i => i.ObjectId == id).RelicPower), $"{id} has no power");
            // the regular boss drops neither
            Assert.DoesNotContain(a.Loot[boss.Substring("Elder ".Length)], d => d.Item == ring || d.Item == potion || d.Item == "Elder Lost Halls Key");
        }

        // Each of the three has a phase the regular one doesn't, entered from a state the regular
        // one has too. The Colossus's and Malus' lead back into the fight (the Colossus's, burnt
        // below 5% there, on to its death: its helpers went only from there); the Void Entity's is its
        // last.
        [Theory]
        [InlineData("LH Marble Colossus", "Reckoning", "PR-D C-3")]
        [InlineData("LH Malus 2", "Pentagram", "Argus")]
        [InlineData("LH Void Entity", "Singularity", null)]
        public void TheElderLostHallsBossesHaveTheirOwnPhase(string boss, string phase, string next)
        {
            var a = Data.Value;
            static IEnumerable<string> Targets(State s) => s.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name);
            var regular = a.States[a.Data.IdToObjectType[boss]];
            var elder = a.States[a.Data.IdToObjectType["Elder " + boss]];
            // (the regular one holds the state too, with nothing leading to it)
            Assert.DoesNotContain(phase, All(regular).SelectMany(Targets));
            Assert.Contains(phase, All(elder).SelectMany(Targets));
            var state = All(elder).Single(s => s.Name == phase);
            Assert.Empty(state.States);
            Assert.Equal(next == null ? Array.Empty<string>() : next.Split(' '), Targets(state));
            // the Empowered form fights as the Elder one does
            Assert.Same(elder, a.States[a.Data.IdToObjectType["Empowered Elder " + boss]]);
        }

        // The Elder Cemetery: four worlds, as the Haunted Cemetery has, every monster and spawner
        // in its Elder version, each arena's portal leading on to the next Elder one, and the way
        // in from the regular Ghost of Skuld (half the time) and the key.
        [Fact]
        public void TheElderCemeteryIsComplete()
        {
            var a = Data.Value;
            var data = a.Data;
            foreach (var (portal, world) in new[] { ("Elder Haunted Cemetery Portal", "Elder Cemetery"),
                ("Elder Haunted Cemetery Gates Portal", "Elder Cemetery Gates"), ("Elder Haunted Cemetery Graves Portal", "Elder Cemetery Graves"),
                ("Elder Haunted Cemetery Final Rest Portal", "Elder Cemetery Final Battle") })
            {
                Assert.Equal(world, data.Portals.Values.Single(p => p.IdName == portal).DungeonName);
                var w = data.AllWorlds.Single(x => x.IdName == world);
                var map = data.GetWorldData(w.MapJM[0]);
                Assert.NotNull(map);
            }
            Assert.Contains(data.Items.Values.Single(i => i.ObjectId == "Elder Cemetery Key").ActivateEffects, e => e.Id == "Elder Haunted Cemetery Portal");

            // each arena's controller turns into the next Elder portal
            foreach (var (controller, next) in new[] { ("Area 1 Controller", "Elder Haunted Cemetery Gates Portal"),
                ("Area 2 Controller", "Elder Haunted Cemetery Graves Portal"), ("Area 3 Controller", "Elder Haunted Cemetery Final Rest Portal") })
            {
                var into = All(a.States[data.IdToObjectType["Elder " + controller]]).SelectMany(s => s.Behaviors)
                    .Where(b => b.GetType().Name == "TransformOnDeath").Select(b => data.ObjectTypeToId[Field<ushort>(b, "target")]);
                Assert.Equal(new[] { next }, into);
            }
            // the gates' spawners call Elder monsters into every arena
            foreach (var gate in new[] { "Arena South Gate Spawner", "Arena East Gate Spawner", "Arena West Gate Spawner", "Arena North Gate Spawner" })
            {
                var spawns = All(a.States[data.IdToObjectType["Elder " + gate]]).SelectMany(s => s.Behaviors)
                    .Where(b => b.GetType().Name == "Spawn").Select(b => data.ObjectTypeToId[Field<ushort>(b, "_children")]).ToList();
                Assert.NotEmpty(spawns);
                Assert.All(spawns, s => Assert.StartsWith("Elder ", s));
            }

            bool Leads(string id) => All(a.States[data.IdToObjectType[id]]).SelectMany(s => s.Behaviors)
                .Any(b => b.GetType().Name == "DropPortalOnDeath" && Field<ushort>(b, "_target") == data.IdToObjectType["Elder Haunted Cemetery Portal"]
                    && Field<float>(b, "_probability") > 0);
            Assert.True(Leads("Ghost of Skuld"), "the Ghost of Skuld doesn't lead to the Elder Cemetery");
            Assert.False(Leads("Elder Ghost of Skuld"), "the Elder Ghost of Skuld leads back into the Elder Cemetery");
        }

        // The first area's Werewolves, Zombie Hulks and ghosts, in both versions: their spawners stand on
        // the map, its controller sends them out with each wave and waits for them to die, and what has a
        // pet leaves its loot (a Spawn's monsters do only when told to).
        [Theory]
        [InlineData("", "Haunted Cemetery")]
        [InlineData("Elder ", "Elder Cemetery")]
        public void TheCemeterysWerewolvesCome(string elder, string world)
        {
            var a = Data.Value;
            var data = a.Data;
            State Root(string id) => a.States[data.IdToObjectType[elder + id]];
            var map = Shared.terrain.DungeonGenerator.Import(data.GetWorldData(data.AllWorlds.Single(w => w.IdName == world).MapJM[0]));
            var placed = map.Cast<Shared.terrain.TerrainTile>().Select(t => t.TileObj).ToHashSet();
            var controller = All(Root("Area 1 Controller")).ToList();
            var sent = new HashSet<string>();
            foreach (var spawner in new[] { "Arena Lf Spawner", "Arena Dn Spawner" })
            {
                Assert.Contains(elder + spawner, placed);
                for (var wave = 1; wave <= 5; wave++)
                    Assert.Contains(controller.SelectMany(s => s.Behaviors), b => b.GetType().Name == "OrderOnce"
                        && Field<ushort>(b, "_children") == data.IdToObjectType[elder + spawner] && Field<string>(b, "_targetStateName") == $"Stage {wave}");
                foreach (var spawn in All(Root(spawner)).Append(Root("Werewolf")).SelectMany(s => s.Behaviors).Where(b => b.GetType().Name == "Spawn"))
                {
                    var id = data.ObjectTypeToId[Field<ushort>(spawn, "_children")];
                    sent.Add(id);
                    Assert.StartsWith(elder, id);
                    if (a.Loot.ContainsKey(id))
                        Assert.False(Field<bool>(spawn, "_spawnedByBehav"), id + " leaves no loot");
                }
            }
            Assert.Equal(new[] { "Classic Ghost", "Mini Werewolf", "Werewolf", "Zombie Hulk" }.Select(m => elder + m), sent.OrderBy(m => m, StringComparer.Ordinal));
            foreach (var wave in new[] { "Check 1", "Check 2", "Check 3", "Check 4" })
            {
                var waits = controller.Single(s => s.Name == wave).Transitions.Single();
                var foes = (ushort[])waits.GetType().GetField("_targets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(waits);
                Assert.All(sent, id => Assert.Contains(data.IdToObjectType[id], foes));
            }
        }

        // The Toxic Sewers' Master Rat: in some layouts, never more than one, with floor all round him for
        // the turtles he throws in; what the wiki says to answer is right, with or without its stops.
        [Fact]
        public void TheMasterRatAsksHisRiddles()
        {
            var a = Data.Value;
            var data = a.Data;
            var world = data.AllWorlds.Single(w => w.IdName == "Toxic Sewers");
            var with = 0;
            const int seeds = 40;
            for (var seed = 0; seed < seeds; seed++)
            {
                var tiles = Shared.terrain.DungeonGenerator.Import(Shared.terrain.DungeonGenerator.Generate(data, world.MapJM[0], data.GetWorldData(world.MapJM[0]), world.RandomLayout, new Random(seed)));
                var rats = (from x in Enumerable.Range(0, tiles.GetLength(0)) from y in Enumerable.Range(0, tiles.GetLength(1))
                            where tiles[x, y].TileObj == "DS Master Rat" select (x, y)).ToList();
                Assert.True(rats.Count <= 1);
                foreach (var (x, y) in rats)
                {
                    with++;
                    for (var angle = 0; angle < 360; angle++)
                    {
                        var at = tiles[(int)(x + 0.5 + 3 * Math.Cos(angle * Math.PI / 180)), (int)(y + 0.5 + 3 * Math.Sin(angle * Math.PI / 180))];
                        Assert.True((data.IdToTileType["DS Floor Tile"] == at.TileId || data.IdToTileType["DS Sludge Tile"] == at.TileId) && !(at.TileObj ?? "").StartsWith("DS Wall") && at.TileObj != "DS Pillar", $"seed {seed}: a turtle lands in {at.TileObj}");
                    }
                }
            }
            _out.WriteLine($"the Master Rat is in {with} of {seeds} layouts");
            Assert.InRange(with, seeds / 3, seeds);

            foreach (var (state, answers) in new[] { ("First", "It's pizza time!|its pizza time"), ("Second", "Inside my shell.|inside my shell"),
                ("Third", "A ninja of course!|a ninja, of course"), ("Four", "Extra cheese, hold the anchovies.|extra cheese hold the anchovies"),
                ("Five", "Dr. Terrible, the mad scientist.|dr terrible") })
            {
                var said = All(a.States[data.IdToObjectType["DS Master Rat"]]).Single(s => s.Name == state).Transitions.Single(t => t.GetType().Name == "PlayerTextTransition");
                var regex = (System.Text.RegularExpressions.Regex)said.GetType().GetField("_regex", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(said);
                Assert.All(answers.Split('|'), t => Assert.Matches(regex, t));
            }
            Assert.Contains(a.Loot["DS Red Turtle"], d => d.Item == "Skunk Generator");
            Assert.Contains(a.Loot["DS Blue Turtle"], d => d.Item == "Turtle Generator");
        }

        // Raised by a Necromantic Relic, each of the three drops its Elder loot again and an item
        // of its own, for the classes that had none: the Ascendant's halo, the Father's censer and
        // the Assassin's poison, each with its power.
        [Theory]
        [InlineData("Elder Arena Ghost Bride", "Potion of Max Speed", "Halo of the Ghost Bride", 126, "Vow")]
        [InlineData("Elder Arena Grave Caretaker", "Potion of Max Wisdom", "The Gravekeeper's Censer", 132, "GraveFlames")]
        [InlineData("Elder Ghost of Skuld", "Potion of Max Vitality", "Pestilence of Skuld", 18, "Contagion")]
        public void TheElderCemeteryBossesCanBeRaised(string boss, string potion, string item, int slot, string power)
        {
            var a = Data.Value;
            Assert.True(a.Data.IdToObjectType.ContainsKey(boss + " Remains"), $"{boss} leaves no remains");
            Assert.True(a.Loot.TryGetValue("Empowered " + boss, out var drops), $"Empowered {boss} has no loot");
            foreach (var id in new[] { potion, item, "Elder Cemetery Key" })
                Assert.Contains(drops, d => d.Item == id);
            var it = a.Data.Items.Values.Single(i => i.ObjectId == item);
            Assert.Equal(slot, it.SlotType);
            Assert.Equal(power, it.RelicPower);
            Assert.Contains(boss, WorldServer.core.resurrection.EmpoweredSignatures.Bosses);
            // the regular boss drops neither
            Assert.DoesNotContain(a.Loot[boss.Substring("Elder ".Length)], d => d.Item == item || d.Item == potion || d.Item == "Elder Cemetery Key");
        }

        // Each of the three has a phase the regular one doesn't: the Bride's Last Waltz and the
        // Caretaker's Last Burial lead back into the fight; Skuld's Requiem is his last.
        [Theory]
        [InlineData("Arena Ghost Bride", "Waltz", "Dance")]
        [InlineData("Arena Grave Caretaker", "Burial", "Ini")]
        [InlineData("Ghost of Skuld", "requiem", "requiem2")]
        public void TheElderCemeteryBossesHaveTheirOwnPhase(string boss, string phase, string next)
        {
            var a = Data.Value;
            static IEnumerable<string> Targets(State s) => s.Transitions.SelectMany(t => t.TargetState).Select(t => t.Name);
            var regular = a.States[a.Data.IdToObjectType[boss]];
            var elder = a.States[a.Data.IdToObjectType["Elder " + boss]];
            Assert.DoesNotContain(phase, All(regular).SelectMany(Targets));
            Assert.Contains(phase, All(elder).SelectMany(Targets));
            var state = All(elder).Single(s => s.Name == phase);
            Assert.Equal(new[] { next }, Targets(state));
            Assert.Same(elder, a.States[a.Data.IdToObjectType["Empowered Elder " + boss]]);
        }

        // Skuld hops about unseen (AltTexture 11): whatever comes after a hop and shoots has to show him
        // again. The volley that ends each round of hops didn't, and he fought eight seconds of it invisible.
        [Theory]
        [InlineData("Ghost of Skuld")]
        [InlineData("Elder Ghost of Skuld")]
        public void SkuldIsSeenWheneverHeShoots(string boss)
        {
            var a = Data.Value;
            int? Look(State s) => s.Behaviors.OfType<SetAltTexture>().Select(b => (int?)Field<int>(b, "_indexMin")).FirstOrDefault();
            var states = All(a.States[a.Data.IdToObjectType[boss]]).Where(s => s.Name != null).ToDictionary(s => s.Name);
            var after = states.Values.Where(s => Look(s) == 11)
                .SelectMany(s => s.Transitions.SelectMany(t => t.TargetState)).Select(t => t.Name).Distinct().ToList();
            Assert.Contains("gotem", after);
            Assert.All(after.Where(n => states[n].Behaviors.Any(b => b is Shoot or RingAttack)), n => Assert.Equal(1, Look(states[n])));
        }

        // Not a check: every Elder monster's drops, for reading over (dotnet test --filter
        // ListElderLoot --logger "console;verbosity=detailed").
        [Fact]
        public void ListElderLoot()
        {
            foreach (var (monster, drops) in Data.Value.Loot.Where(m => m.Key.StartsWith("Elder ")).OrderBy(m => m.Key))
                _out.WriteLine($"{monster}: {string.Join("; ", drops.Select(d => d.Item != null ? $"{d.Item} {d.Probabilty} (t{d.Threshold})" : $"T{d.Tier} {d.ItemType} {d.Probabilty}"))}");
        }

        // Not a check: Elder monsters with no behaviour, and the Elder portals and keys.
        [Fact]
        public void ListElderAudit()
        {
            var a = Data.Value;
            var data = a.Data;
            foreach (var d in data.ObjectDescs.Values.Where(d => d.IdName.Contains("Elder") && d.Enemy && !a.Defined.Contains(d.ObjectType)).OrderBy(d => d.IdName))
                _out.WriteLine($"no behaviour: {d.IdName}");
            foreach (var p in data.Portals.Values.Where(p => p.IdName.Contains("Elder")).OrderBy(p => p.IdName))
                _out.WriteLine($"portal: {p.IdName} -> {p.DungeonName} {(data.AllWorlds.Any(w => w.IdName == p.DungeonName) ? "" : "MISSING WORLD")}");
            foreach (var i in data.Items.Values.Where(i => i.ObjectId.Contains("Elder") && i.ObjectId.Contains("Key")).OrderBy(i => i.ObjectId))
                _out.WriteLine($"key: {i.ObjectId}: {string.Join(", ", i.ActivateEffects.Select(e => $"{e.Effect} {e.Id} {e.ObjectId} {e.DungeonName}"))}");
            foreach (var w in data.AllWorlds.Where(w => w.IdName.Contains("Elder")).OrderBy(w => w.IdName))
                _out.WriteLine($"world: {w.IdName} teleport={w.AllowTeleport} maps={string.Join(",", w.MapJM)}");
        }

        // An Empowered realm event opens the Elder form of the dungeon it would open
        // (ElderPortals): each pair names two real portals, both to worlds that exist.
        [Fact]
        public void EmpoweredEventsOpenElderDungeons()
        {
            var data = Data.Value.Data;
            foreach (var (portal, elder) in WorldServer.core.worlds.ElderPortals.ElderOf)
            {
                Assert.True(data.IdToObjectType.TryGetValue(portal, out var type) && data.Portals.ContainsKey(type), $"no portal {portal}");
                Assert.True(data.IdToObjectType.TryGetValue(elder, out var elderType) && data.Portals.ContainsKey(elderType), $"no portal {elder}");
                Assert.Equal(elderType, WorldServer.core.worlds.ElderPortals.For(data, type));
                var dungeon = data.Portals[elderType].DungeonName;
                Assert.True(data.AllWorlds.Any(w => w.IdName == dungeon), $"{elder}: no world {dungeon}");
            }
            // every Elder dungeon's entrance has its regular one
            foreach (var p in data.Portals.Values.Where(p => p.IdName.StartsWith("Elder ") && p.DungeonName != null
                         && data.AllWorlds.Any(w => w.IdName == p.DungeonName) && !p.IdName.Contains("Gates") && !p.IdName.Contains("Graves")
                         && !p.IdName.Contains("Final Rest") && !p.IdName.Contains("LH ") && !p.IdName.Contains("shtrs ") && !p.IdName.Contains("Inner Sanctum")))
                Assert.Contains(p.IdName, WorldServer.core.worlds.ElderPortals.ElderOf.Values);
            // a dungeon with no Elder form keeps its portal
            var parasite = data.IdToObjectType["Parasite Chambers Portal"];
            Assert.Equal(parasite, WorldServer.core.worlds.ElderPortals.For(data, parasite));
        }

        private sealed class Audit
        {
            public readonly Dictionary<string, List<LootDef>> Loot = new Dictionary<string, List<LootDef>>();
            public readonly HashSet<ushort> Defined = new HashSet<ushort>();
            public readonly Dictionary<ushort, State> States = new Dictionary<ushort, State>();
            public XmlData Data;

            public Audit()
            {
                var resources = Path.Combine(AppContext.BaseDirectory, "resources");
                var res = new Resources(resources, true);
                var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
                typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
                var db = new BehaviorDb(server);
                db.Initialize();
                Data = res.GameData;
                Defined.UnionWith(db.Definitions.Keys);

                var field = typeof(MobDrops).GetField("LootDefs", BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (var (type, def) in db.Definitions)
                {
                    States[type] = def.Item1;
                    if (def.Item2 == null)
                        continue;
                    var defs = def.Item2.SelectMany(d => (IList<LootDef>)field.GetValue(d)).ToList();
                    Loot[res.GameData.ObjectTypeToId[type]] = defs;
                }
            }
        }
    }
}
