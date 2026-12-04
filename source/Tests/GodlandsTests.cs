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
using Xunit;

namespace Tests
{
    // The Godlands' gods (RealmManager's Mountains; BehaviorDb.Mountain.cs and BehaviorDb.Godlands.cs).
    [Collection("BehaviorDb")]
    public class GodlandsTests
    {
        private static readonly Lazy<(XmlData Data, HashSet<ushort> Defined)> Game = new Lazy<(XmlData, HashSet<ushort>)>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res.GameData, db.Definitions.Keys.ToHashSet());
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
            var (data, defined) = Game.Value;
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
            var (data, _) = Game.Value;
            foreach (var name in new[] { "Trickster Loki", "Chronos", "Raijin", "Apollo", "Huntress Artemis", "Fenrir" })
                Assert.True(data.ObjectDescs[data.IdToObjectType[name]].God, name);
            foreach (var name in new[] { "Loki Illusion", "Fenrir Pup" })
                Assert.False(data.ObjectDescs[data.IdToObjectType[name]].God, name);
        }
    }
}
