using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.worlds;
using WorldServer.logic;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    // The Godlands' gods (RealmManager's Mountains; BehaviorDb.Mountain.cs and BehaviorDb.Godlands.cs).
    [Collection("BehaviorDb")]
    public class GodlandsTests
    {
        private static readonly Lazy<(XmlData Data, HashSet<ushort> Defined, BehaviorDb Db)> Game = new Lazy<(XmlData, HashSet<ushort>, BehaviorDb)>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res.GameData, db.Definitions.Keys.ToHashSet(), db);
        });

        private static Tuple<string, double>[] Gods()
        {
            var field = typeof(RealmManager).GetField("RegionMobs", BindingFlags.NonPublic | BindingFlags.Static);
            var table = (Dictionary<TerrainType, Tuple<int, Tuple<string, double>[]>>)field.GetValue(null);
            return table[TerrainType.Mountains].Item2;
        }

        // the chances are taken in turn against one roll: over 1 and the last are never picked
        [Fact]
        public void TheChancesAddUpToOne()
        {
            var sum = Gods().Sum(g => g.Item2);
            Assert.InRange(sum, 0.999, 1.000001);
        }

        // every god the Godlands spawn, and those they bring with them, is an enemy with a behaviour
        [Fact]
        public void EveryGodIsAnEnemyWithABehaviour()
        {
            var (data, defined, _) = Game.Value;
            var names = Gods().Select(g => g.Item1).Concat(new[] { "Huntress Artemis", "Loki Illusion", "Fenrir Pup" });
            var missing = new List<string>();
            foreach (var name in names)
            {
                if (!data.IdToObjectType.TryGetValue(name, out var type))
                    missing.Add(name + " (no object)");
                else if (!defined.Contains(type))
                    missing.Add(name + " (no behaviour)");
                else if (!data.ObjectDescs[type].Enemy)
                    missing.Add(name + " (not an enemy)");
            }
            if (missing.Count > 0)
                Assert.Fail(string.Join("; ", missing));
        }

        // the newer gods count as gods (god kills, the realm's quests), their helpers don't
        [Fact]
        public void TheNewerGodsAreGods()
        {
            var (data, _, _) = Game.Value;
            foreach (var name in new[] { "Trickster Loki", "Chronos", "Raijin", "Apollo", "Huntress Artemis", "Fenrir" })
                Assert.True(data.ObjectDescs[data.IdToObjectType[name]].God, name);
            foreach (var name in new[] { "Loki Illusion", "Fenrir Pup" })
                Assert.False(data.ObjectDescs[data.IdToObjectType[name]].God, name);
        }

        // the stat potions a kill brings somebody who helped, on average, before the loot boosts
        private static double Potions(string monster)
        {
            var (data, _, db) = Game.Value;
            var defs = new List<LootDef>();
            foreach (var drop in db.Definitions[data.IdToObjectType[monster]].Item2)
                drop.Populate(defs);
            return defs.Where(d => ServerEvents.IsStatPotion(d.Item)).Sum(d => d.Probabilty);
        }

        // a god's potion is a find: 2% from the small ones to 7.5% from the toughest
        [Fact]
        public void AGodSeldomDropsAPotion()
        {
            foreach (var god in Gods().Select(g => g.Item1).Concat(new[] { "Huntress Artemis", "Paper Bot", "Steel Bot", "Lucky Djinn", "Lucky Ent God" }))
                Assert.True(Potions(god) is >= 0.0199 and <= 0.0751, $"{god}: {Potions(god)}");
        }

        // a whole realm event brings about half a potion to one, however many bosses it takes to beat;
        // the Gilded Thief, all three of whose coffers must be caught, a little more
        [Fact]
        public void ARealmEventBringsAboutAPotionAtMost()
        {
            foreach (var line in RealmLines.All)
            {
                var potions = line.Bosses.Length > 1 ? line.Bosses.Sum(Potions) : Potions(line.Bosses[0]) * line.Kills;
                if (line.Event == "Gilded Thief")
                    potions += 3 * Math.Max(Potions("Gilded Coffer"), Potions("Gilded Mimic"));
                Assert.True(potions >= 0.45 && potions <= (line.Event == "Gilded Thief" ? 1.45 : 0.95), $"{line.Event}: {potions}");
            }
        }
    }
}
