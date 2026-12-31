using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core;
using WorldServer.logic;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // Checks over every monster's states, read from the real behaviours (BehaviorDb, the Doomed
    // Realms ones too).
    // BehaviorDb builds one at a time, so the classes that load it don't run side by side
    [Collection("BehaviorDb")]
    public class BehaviorStatesTests
    {
        private static readonly Lazy<BehaviorDb> Db = new Lazy<BehaviorDb>(Load);
        private readonly ITestOutputHelper _out;

        public BehaviorStatesTests(ITestOutputHelper output) => _out = output;

        private static BehaviorDb Load()
        {
            var res = GameFiles.Resources;
            // BehaviorDb reads the game data through its GameServer; nothing else is needed
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return db;
        }

        private static IEnumerable<State> AllStates(State state) => new[] { state }.Concat(state.States.SelectMany(AllStates));

        private static T Field<T>(object o, string name) =>
            (T)FieldOf(o.GetType(), name).GetValue(o);

        // GetField doesn't look at a base class's private fields
        private static FieldInfo FieldOf(Type t, string name) =>
            t == null ? null : t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) ?? FieldOf(t.BaseType, name);

        private IEnumerable<(string Monster, State State)> Monsters()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            foreach (var (type, def) in Db.Value.Definitions)
                foreach (var state in AllStates(def.Item1))
                    yield return (data.ObjectTypeToId.TryGetValue(type, out var id) ? id : $"0x{type:x4}", state);
        }

        // A state that sets an effect its parent state already holds takes it off when it's left
        // (ConditionEffectBehavior.OnStateExit), the parent's with it, so the parent's effect is
        // gone for good after the first visit. The Shatters' obelisk controller lost its
        // Invincible that way, got killed, and left the bridge obelisks invulnerable for ever.
        // The monsters below did it already and haven't been gone over; some may need it,
        // so fix them one at a time, by playing the fight, rather than in ConditionEffectBehavior.
        private static readonly HashSet<string> Known = new HashSet<string>
        {
            "Air Elemental", "Air Power", "chasingHorror", "Daichi the Fallen", "Earth Elemental",
            "Earth Power", "EH Blue Guardian Bee", "EH Event Hive Corpse", "EH Event Hive", "EH Hive Bomb",
            "EH Red Guardian Bee", "EH Yellow Guardian Bee", "Elder Tomb Fire Turret",
            "Elder Tomb Frost Turret", "Elder Tomb Thunder Turret", "Fire Elemental", "Fire Power",
            "LH Colossus Pillar", "Elder LH Colossus Pillar", "md1 Head of Shaitan", "shtrs Defense System",
            "Tomb Fire Turret", "Tomb Frost Turret", "Tomb Thunder Turret", "Water Elemental", "Water Power",
        };

        [Fact]
        public void NoStateSetsAnEffectItsParentHolds()
        {
            // ConditionEffectBehavior is internal to the world server
            static IEnumerable<Behavior> Effects(State s) => s.Behaviors.Where(b => b.GetType().Name == "ConditionEffectBehavior");
            static IEnumerable<ConditionEffectIndex> Held(State s) => Effects(s).Select(b => Field<ConditionEffectIndex>(b, "effect"));

            var found = new List<string>();
            foreach (var (monster, state) in Monsters().Where(m => !Known.Contains(m.Monster)))
                foreach (var b in Effects(state))
                {
                    if (Field<bool>(b, "perm"))
                        continue;
                    var effect = Field<ConditionEffectIndex>(b, "effect");
                    for (var p = state.Parent; p != null; p = p.Parent)
                        if (Held(p).Contains(effect))
                        {
                            found.Add($"{monster}: state '{state.Name}' sets {effect}, which '{p.Name}' holds");
                            break;
                        }
                }
            foreach (var f in found)
                _out.WriteLine(f);
            Assert.True(found.Count == 0, "States that take off their parent's effect when left:\n" + string.Join("\n", found));
        }

        // Oryx 4's shields only armour him: players can always hurt him once he's awake (he's
        // invulnerable only while nobody is near, "Dormant")
        [Fact]
        public void Oryx4IsNeverInvulnerableOnceAwake()
        {
            var found = Monsters()
                .Where(m => m.Monster == "Oryx the Mad God 4" && m.State.Name != "Dormant")
                .Where(m => m.State.Behaviors.Any(b => b.GetType().Name == "ConditionEffectBehavior"
                    && Field<ConditionEffectIndex>(b, "effect") == ConditionEffectIndex.Invulnerable))
                .Select(m => m.State.Name).ToList();
            Assert.True(found.Count == 0, "Oryx 4 invulnerable in: " + string.Join(", ", found));
            Assert.Contains(Monsters(), m => m.Monster == "Oryx the Mad God 4" && m.State.Name == "Pre Hadouken");
        }

        // Oryx 1's shields and warnings only armour him too: invulnerable only before the fight
        // ("Wait" for a player, the "Intro" taunt)
        [Fact]
        public void Oryx1IsNeverInvulnerableInTheFight()
        {
            var found = Monsters()
                .Where(m => m.Monster == "Oryx the Mad God 1" && m.State.Name != "Wait" && m.State.Name != "Intro")
                .Where(m => m.State.Behaviors.Any(b => b.GetType().Name == "ConditionEffectBehavior"
                    && Field<ConditionEffectIndex>(b, "effect") == ConditionEffectIndex.Invulnerable))
                .Select(m => m.State.Name).ToList();
            Assert.True(found.Count == 0, "Oryx 1 invulnerable in: " + string.Join(", ", found));
            Assert.Contains(Monsters(), m => m.Monster == "Oryx the Mad God 1" && m.State.Name == "Pre Hadouken");
        }

        // A behaviour's states share one list of names, the last of a name winning: Hrimgar's three
        // hunts were named alike, so the first one's leap went to the last one's, and he never
        // reached his Frenzy. The Frozen Court's names stay their own, and each has the Tomb of
        // the Ancients' turns: relics at 40% and 25%, a rage below 6%.
        [Fact]
        public void FrozenCourtStatesAreTheirOwn()
        {
            foreach (var boss in new[] { "Kaldrun, the Rime Warden", "Ysolde, the Aurora Oracle", "Hrimgar, the Frost Reaver",
                "Elder Kaldrun, the Rime Warden", "Elder Ysolde, the Aurora Oracle", "Elder Hrimgar, the Frost Reaver" })
            {
                var names = Monsters().Where(m => m.Monster == boss && m.State.Name != "").Select(m => m.State.Name).ToList();
                var twice = names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                Assert.True(twice.Count == 0, $"{boss}: states named alike: {string.Join(", ", twice)}");
                foreach (var turn in new[] { "Relics", "Relics 2", "Rage", "Last Rage", "Rage shield" })
                    Assert.Contains(turn, names);
            }
        }

        // The Secluded Thicket's fights run on states one monster puts another in: each is there, and
        // none shares its name with another of the same monster (the last would take its place).
        [Fact]
        public void ThicketOrdersNameStatesThatAreThere()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var bosses = new[] { "Tezcacoatl the Great Basilisk", "El Dorado", "Xolotl the Lightning God", "Bird Tribesman", "Insect Tribesman",
                "Demon Tribesman", "Lightning Totem", "Adult Basilisk", "Adult Basilisk 6" };
            List<string> Names(ushort type) => AllStates(Db.Value.Definitions[type].Item1).Where(s => s.Name != "").Select(s => s.Name).ToList();
            var orders = 0;
            foreach (var id in bosses)
            {
                var type = data.IdToObjectType[id];
                var names = Names(type);
                Assert.Equal(names.Count, names.Distinct().Count());
                foreach (var o in AllStates(Db.Value.Definitions[type].Item1).SelectMany(s => s.Behaviors).Where(b => b.GetType().Name == "Order"))
                {
                    orders++;
                    Assert.Contains(Field<string>(o, "_targetStateName"), Names(Field<ushort>(o, "_children")));
                }
            }
            Assert.True(orders > 40);
            Assert.Contains("struck", Names(data.IdToObjectType["Xolotl the Lightning God"]));
            foreach (var (id, state) in WorldServer.core.worlds.impl.ArenaRounds.Wakes)
                Assert.Contains(state, Names(data.IdToObjectType[id]));
        }

        // A monster ordered into a state it hasn't got just carries on (OrderBase.Send), so part of the
        // fight never comes: the Marble Colossus's rocks were told R-9-L and named theirs R-8-L.
        [Fact]
        public void EveryOrderNamesAStateThatIsThere()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var found = new List<string>();
            foreach (var (monster, state) in Monsters())
                foreach (var o in state.Behaviors.Where(b => b.GetType().BaseType?.Name == "OrderBase"))
                {
                    var type = Field<ushort>(o, "_children");
                    var name = Field<string>(o, "_targetStateName");
                    if (Db.Value.Definitions.TryGetValue(type, out var def) && AllStates(def.Item1).All(s => s.Name != name))
                        found.Add($"{monster}, {state.Name}: orders {data.ObjectTypeToId[type]} into {name}");
                }
            Assert.True(found.Count == 0, string.Join("\n", found));
        }

        // Of two states of one monster with the same name, transitions and orders reach only one.
        [Fact]
        public void NoMonsterHasTwoStatesOfOneName()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var found = new List<string>();
            foreach (var (type, def) in Db.Value.Definitions)
                foreach (var twice in AllStates(def.Item1).Where(s => s.Name != "").GroupBy(s => s.Name).Where(g => g.Count() > 1))
                    found.Add($"{(data.ObjectTypeToId.TryGetValue(type, out var id) ? id : type.ToString("x4"))}: {twice.Key}");
            Assert.True(found.Count == 0, string.Join("\n", found));
        }

        // What an item throws or puts down (ObjectToss, Pet), by its ability or a proc, does its work, and goes
        // again, by its behaviour alone: without one it does nothing (and stood there as long as the world
        // did, until Player.LeavesInTime). The Tome of the Mushroom Tribes' Healing Mushroom was one of many.
        // These are toys of old events that nothing gives: take one out as it gets its own.
        private static readonly HashSet<string> Toys = new HashSet<string>
        {
            "New Abilities", "Small Firecracker", "Large Firecracker", "Old Firecracker", "Sand Pail 1", "Sand Pail 2", "Sand Pail 3",
            "Sand Pail 4", "Sand Pail 5", "Ice Castle 1", "Ice Castle 2", "Ice Castle 3", "Ice Castle 4", "Ice Castle 5", "Wooden Box",
            "Fame", "Dragon Buddies", "Dasher's Reins", "Dancer's Reins", "Prancer's Reins", "Vixen's Reins", "Cupid's Reins",
            "Comet's Reins", "Donner's Reins", "Rudolph's Reins", "Veteran of 2017", "Paddy's Flying Hat", "Rainbow Clover",
            "Trick Orange Bag", "Exalt Trophy", "Gift", "Pet Rock Item", "Heart Item", "Snowflake Generator", "Snowflake Item",
        };

        private static IEnumerable<ActivateEffect> Procs(Item i) => i.OnPlayerHitActivateEffects.Concat(i.OnPlayerShootActivateEffects)
            .Concat(i.OnPlayerAbilityActivateEffects).Concat(i.OnPlayerPassiveActivateEffects).Concat(i.OnEnemyHitActivateEffects);

        [Fact]
        public void EveryHelperAnItemPutsDownHasABehaviour()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var found = data.Items.Values
                .Where(i => !Toys.Contains(i.ObjectId))
                .SelectMany(i => i.ActivateEffects.Concat(Procs(i))
                    .Where(e => e.Effect is ActivateEffects.ObjectToss or ActivateEffects.Pet)
                    .Select(e => (i.ObjectId, Helper: e.Id ?? e.ObjectId)))
                .Where(t => !data.IdToObjectType.TryGetValue(t.Helper, out var type) || !Db.Value.Definitions.ContainsKey(type))
                .Select(t => $"{t.ObjectId}: {t.Helper}")
                .ToList();
            Assert.True(found.Count == 0, string.Join("\n", found));
        }

        // What each deals to one enemy that stays in its reach, from its first tick to its last: its tooltip's
        // numbers. A pulse too many as it leaves, or one too few, shows here.
        [Theory]
        [InlineData("EH Trap Helper", 6 * 125, 6 * 125)]
        [InlineData("Painbow Bomb", 12 * 70, 12 * 130)]
        [InlineData("Slurp Spell Explosion", 2 * 650, 2 * 950)]
        [InlineData("Concertina Big Parrot", 3 * 450, 3 * 450)]
        [InlineData("Concertina Small Parrot", 3 * 450, 3 * 450)]
        [InlineData("AoO Beacon Of Blight", 1500, 1500)]
        [InlineData("AoOPoison Cluster 1", 550, 550)]
        [InlineData("AoOPoison Cluster 2", 550, 550)]
        [InlineData("AoOPoison Cluster 3", 550, 550)]
        [InlineData("AoO Skull Minion", 15 * 250, 15 * 250)]
        [InlineData("AoOTomeHelperTwo", 4 * 350, 4 * 350)]
        [InlineData("Genesis Spell Portal Rand", 10 * 125, 10 * 125)]
        [InlineData("Friendly Neighborhood Gemstone", 7 * 350, 7 * 350)]
        [InlineData("Magic Dove", 10 * 200, 10 * 200)]
        [InlineData("Energized Tree", 20 * 50, 20 * 50)]
        [InlineData("Weak Tree", 20 * 50, 20 * 50)]
        [InlineData("Exposed Tree", 20 * 50, 20 * 50)]
        [InlineData("Combined Tree", 20 * 50, 20 * 50)]
        [InlineData("Rock Candy Grenade", 350, 350)]
        [InlineData("Perennial Cranium Flower", 7 * 125, 7 * 125)]
        public void AHelperDealsWhatItsItemSays(string id, int least, int most)
        {
            const int tick = 100;
            var data = Db.Value.GameServer.Resources.GameData;
            var state = Db.Value.Definitions[data.IdToObjectType[id]].Item1;
            var decay = state.Behaviors.Single(b => b.GetType().Name == "Decay");
            // (it leaves on the tick after its time runs out, before or after what's listed round it)
            var last = Field<int>(decay, "time") / tick;
            int min = 0, max = 0;
            foreach (var b in state.Behaviors.Where(b => b.GetType().Name is "AllyAOE" or "AllyZap"))
            {
                var aoe = b.GetType().Name == "AllyAOE";
                Assert.True(state.Behaviors.ToList().IndexOf(b) < state.Behaviors.ToList().IndexOf(decay), $"{id}: Decay goes last");
                var first = aoe ? Field<int>(b, "_coolDownOffset") / tick : 0;
                var every = Field<Cooldown>(b, "_coolDown").CoolDown / tick + (aoe ? 1 : 0);
                var hits = last < first ? 0 : (last - first) / every + 1;
                min += hits * Field<int>(b, "_minDamage");
                max += hits * Field<int>(b, "_maxDamage");
            }
            Assert.Equal((least, most), (min, max));
        }

        // A proc's effect is one Player.OnOtherActivate knows: it warned in the log and did nothing for the
        // Alien Cores' decoy and poison, the Performer's Hat's rabbit and an Assassin's flask.
        [Fact]
        public void EveryProcIsOneTheServerDoes()
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "source", "WorldServer", "WorldServer.csproj")))
                dir = dir.Parent;
            var code = System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "source", "WorldServer", "core", "objects", "player", "Player.UseItem.cs"));
            var from = code.IndexOf("private void OnOtherActivate", StringComparison.Ordinal);
            code = code.Substring(from, code.IndexOf("private void Activate(", from, StringComparison.Ordinal) - from);
            var found = Db.Value.GameServer.Resources.GameData.Items.Values
                .SelectMany(i => Procs(i).Where(e => !code.Contains($"case ActivateEffects.{e.Effect}:")).Select(e => $"{i.ObjectId}: {e.Effect}"))
                .ToList();
            Assert.True(found.Count == 0, string.Join("\n", found));
        }

        // it heals as many times as its tooltip says, however the ticks fall, and no more
        [Fact]
        public void TheHealingMushroomHealsThreeTimes()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var state = Db.Value.Definitions[data.IdToObjectType["Healing Shroom"]].Item1;
            var heal = Assert.Single(state.Behaviors, b => b.GetType().Name == "AllyHeal");
            object Field(string name) => heal.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(heal);
            Assert.Equal(165, (int)Field("_amount") * (int)Field("_times"));
            Assert.Equal(10, Field("_most"));
            Assert.Equal(6.5f, Field("_radius"));
            Assert.Contains(state.Behaviors, b => b.GetType().Name == "Decay");
        }

        // One behaviour or transition is shared by every monster of its kind, in worlds that tick on
        // threads of their own: what it remembers belongs in the monster's state (StateStorage),
        // so its fields are set once, as it's made. Those below are looked up the first time they're
        // needed and are the same for every monster, or are set by a With...-like call as it's made.
        private static readonly HashSet<string> SetOnce = new HashSet<string>
        {
            "Transition.<TargetState>k__BackingField", "OrderBase._targetState", "ColonyPairs._types", "MwClearTiles._types",
            "DragonFlight.kinds", "OnGroundTransition._groundType", "CrucibleFloor._strikes", "CrucibleFloor._warns",
        };

        [Fact]
        public void BehavioursKeepNothingInFieldsOfTheirOwn()
        {
            var kinds = typeof(BehaviorDb).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && (t.IsSubclassOf(typeof(Behavior)) || t.IsSubclassOf(typeof(Transition))));
            var found = new List<string>();
            foreach (var kind in kinds)
                for (var t = kind; t != null && t != typeof(object); t = t.BaseType)
                    foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                        if (!f.IsInitOnly && !SetOnce.Contains($"{t.Name}.{f.Name}"))
                            found.Add($"{t.Name}.{f.Name}");
            foreach (var line in found.Distinct().OrderBy(l => l))
                _out.WriteLine(line);
            Assert.Empty(found);
        }

        // DoomedRuntime.Spawn's monsters have no Terrain, so the realm neither counts nor thins them
        // out (RealmManager.EnsurePopulation), and the limit in Reproduce is only for those standing
        // close by: a monster that wanders off and makes more of itself fills the realm. The Metal
        // Golems did, with four satellites each.
        [Fact]
        public void NoDoomedMonsterMakesMoreOfItself()
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var runtime = typeof(BehaviorDb).Assembly.GetType("WorldServer.logic.doomed.Behavior", true);

            IEnumerable<object> Nodes(object node) => new[] { node }.Concat(node.GetType().GetFields(fields)
                .Select(f => f.GetValue(node))
                .SelectMany(v => v is Array many ? many.Cast<object>() : new[] { v })
                .Where(runtime.IsInstanceOfType)
                .SelectMany(Nodes));

            var reproducing = 0;
            var found = new List<string>();
            var data = Db.Value.GameServer.Resources.GameData;
            foreach (var (monster, state) in Monsters())
                foreach (var b in state.Behaviors.Where(b => b.GetType().Name == "DoomedBehaves"))
                {
                    var def = b.GetType().GetField("_def", fields).GetValue(b);
                    var roots = (Array)def.GetType().GetField("Behaviors", fields).GetValue(def);
                    foreach (var node in roots.Cast<object>().SelectMany(Nodes).Where(n => n.GetType().Name == "Reproduce"))
                    {
                        reproducing++;
                        if (Field<ushort?>(node, "objType") == data.IdToObjectType[monster])
                            found.Add(monster);
                    }
                }
            Assert.True(reproducing > 0, "no Reproduce found: the walk through the behaviours is broken");
            Assert.True(found.Count == 0, string.Join(", ", found));
        }

        // a shot of a kind the monster hasn't got is never fired, and nobody is told
        [Fact]
        public void RealmTwosMonstersFireWhatTheyHave()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var wrong = new List<string>();
            // Realm 2's own and the realm events' (the Plague Doctor's, say, has no "R2 " in its id)
            bool Ours(string id) => id.StartsWith("R2 ")
                || data.IdToObjectType.TryGetValue(id, out var type) && data.ObjectDescs[type].Group is "Realm events";
            foreach (var (monster, state) in Monsters().Where(m => Ours(m.Monster)))
                foreach (var behavior in state.Behaviors)
                    foreach (var name in new[] { "projectileIndex", "_projectileIndex", "projectile", "_projectile" })
                        if (behavior.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(behavior) is int index
                            && !data.ObjectDescs[data.IdToObjectType[monster]].Projectiles.ContainsKey(index))
                            wrong.Add($"{monster}, {state.Name}: {behavior.GetType().Name} {index}");
            Assert.True(wrong.Count == 0, string.Join("\n", wrong.Distinct()));
        }
    }
}
