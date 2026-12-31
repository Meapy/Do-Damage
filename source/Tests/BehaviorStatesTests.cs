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

        // What an ability throws down (ObjectToss) does its work, and goes again, by its behaviour alone:
        // without one it stands there for as long as the world does, doing nothing. The Tome of the
        // Mushroom Tribes' Healing Mushroom did. These still have none: take one out as it gets its own.
        private static readonly HashSet<string> Unfinished = new HashSet<string>
        {
            // dropped: the Orb of Aether, the Perennial Cranium, Hanagasaku
            "Aether Trap", "Perennial Cranium Flower", "Hanagasaku Bud Bomb",
            // of items nothing drops
            "EH Trap Helper", "Mimicry Decoy", "ST Huntress Trap", "Painbow Bomb", "Slurp Spell Explosion",
            "Concertina Big Parrot", "AoO Beacon Of Blight", "AoOPoison Cluster 1", "AoOPoison Cluster 2", "AoOPoison Cluster 3",
        };

        [Fact]
        public void EveryThrownHelperHasABehaviour()
        {
            var data = Db.Value.GameServer.Resources.GameData;
            var found = data.Items.Values
                .SelectMany(i => i.ActivateEffects.Where(e => e.Effect == ActivateEffects.ObjectToss).Select(e => (i.ObjectId, Helper: e.Id ?? e.ObjectId)))
                .Where(t => !Unfinished.Contains(t.Helper))
                .Where(t => !data.IdToObjectType.TryGetValue(t.Helper, out var type) || !Db.Value.Definitions.ContainsKey(type))
                .Select(t => $"{t.ObjectId}: {t.Helper}")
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
