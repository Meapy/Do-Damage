using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.worlds.impl;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // The Lair of Draconis (DraconisWorld): its fights are tables (DraconisFights.cs), so a shot, a
    // minion or a soul misnamed there would only show in the one kill order that uses it.
    [Collection("BehaviorDb")]
    public class DraconisTests
    {
        private static readonly Lazy<(XmlData Data, BehaviorDb Db)> Game = new Lazy<(XmlData, BehaviorDb)>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res.GameData, db);
        });

        private static IEnumerable<(string Id, object Part)> Parts()
        {
            var (data, db) = Game.Value;
            foreach (var (type, def) in db.Definitions)
            {
                var id = data.ObjectTypeToId[type];
                if (!id.StartsWith("LOD ", StringComparison.Ordinal) && !id.StartsWith("Elder LOD ", StringComparison.Ordinal) && id != DraconisWorld.ElderWyvern)
                    continue;
                var found = new List<object>();
                Walk(def.Item1, found, new HashSet<object>(ReferenceEqualityComparer.Instance));
                foreach (var part in found)
                    yield return (id, part);
            }
        }

        // every field of the behaviours and their tables; not what the order's conditions close over
        private static void Walk(object node, List<object> found, HashSet<object> seen)
        {
            if (node == null || node is string || node is Delegate || node.GetType().IsPrimitive || node.GetType().IsEnum || !seen.Add(node))
                return;
            if (node is LodVolley or LodSpawnStep)
                found.Add(node);
            if (node is State s)
            {
                foreach (var b in s.Behaviors) Walk(b, found, seen);
                foreach (var c in s.States) Walk(c, found, seen);
                return;
            }
            if (node is IEnumerable list)
            {
                foreach (var x in list) Walk(x, found, seen);
                return;
            }
            if (node.GetType().Namespace?.StartsWith("WorldServer", StringComparison.Ordinal) != true)
                return;
            for (var t = node.GetType(); t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    Walk(f.GetValue(node), found, seen);
        }

        [Fact]
        public void EveryVolleyFiresAShotItsMonsterHas()
        {
            var data = Game.Value.Data;
            var volleys = Parts().Where(p => p.Part is LodVolley).ToList();
            Assert.True(volleys.Count > 100, "The fights' tables weren't read: " + volleys.Count);
            var missing = volleys.Where(p => !data.ObjectDescs[data.IdToObjectType[p.Id]].Projectiles.ContainsKey(((LodVolley)p.Part).Id))
                .Select(p => p.Id + " shot " + ((LodVolley)p.Part).Id).Distinct().ToList();
            Assert.True(missing.Count == 0, string.Join(", ", missing));
        }

        [Fact]
        public void EveryMinionExists()
        {
            var missing = Parts().Select(p => p.Part).OfType<LodSpawnStep>().Where(s => !Game.Value.Data.IdToObjectType.ContainsKey(s.Name))
                .Select(s => s.Name).Distinct().ToList();
            Assert.True(missing.Count == 0, string.Join(", ", missing));
        }

        // The Elder lair is the same hall, its monsters the Elder copies (DraconisWorld.Id): each with a
        // behaviour, twice the health and the remains a Necromantic Relic raises.
        [Fact]
        public void TheElderLairHasEveryBossAsAnElder()
        {
            var (data, db) = Game.Value;
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "data", "resurrection.json"));
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var fallen = doc.RootElement.GetProperty("bosses").EnumerateArray()
                .Where(b => b.TryGetProperty("fallen", out _)).Select(b => b.GetProperty("fallen").GetString()).ToHashSet();
            var bosses = DraconisWorld.Dragons.Select(d => (d.Dragon, Elder: "Elder " + d.Dragon)).Append((DraconisWorld.Wyvern, DraconisWorld.ElderWyvern));
            foreach (var (regular, elder) in bosses)
            {
                var (a, b) = (data.ObjectDescs[data.IdToObjectType[regular]], data.ObjectDescs[data.IdToObjectType[elder]]);
                Assert.Equal(2 * a.MaxHP, b.MaxHP);
                Assert.Equal(a.Projectiles.Count, b.Projectiles.Count);
                Assert.NotNull(db.Definitions[data.IdToObjectType[elder]].Item2);
                Assert.Contains(elder, fallen);
            }
            // every monster of the lair with an Elder copy has that copy's behaviour too
            foreach (var type in db.Definitions.Keys.ToList())
            {
                var id = data.ObjectTypeToId[type];
                if (id.StartsWith("LOD ", StringComparison.Ordinal) && data.IdToObjectType.TryGetValue("Elder " + id, out var copy)
                    && id != DraconisWorld.Wyvern)
                    Assert.True(db.Definitions.ContainsKey(copy), "Elder " + id + " has no behaviour");
            }
        }

        [Fact]
        public void EachDragonHasItsThingsAndLoot()
        {
            var (data, db) = Game.Value;
            foreach (var d in DraconisWorld.Dragons)
            {
                foreach (var id in new[] { d.Dragon, d.Teleporter, d.DeathStatue, d.IvoryStatue, d.IvorySupport, d.IvorySoul }
                             .Concat(Enumerable.Range(1, 4).Select(d.Soul)))
                    Assert.True(data.IdToObjectType.ContainsKey(id), id);
                // a portal's panel is the way through them
                Assert.Equal("Portal", data.ObjectDescs[data.IdToObjectType[d.Teleporter]].Class);
                Assert.Equal("Portal", data.ObjectDescs[data.IdToObjectType[d.DeathStatue]].Class);
                // a soul carries its dragon's loot, so it must be an Enemy
                Assert.True(data.ObjectDescs[data.IdToObjectType[d.Soul(1)]].Enemy);
                Assert.NotNull(db.Definitions[data.IdToObjectType[d.Dragon]].Item2);
            }
        }
    }
}
