using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // The Hidden Interregnum: its map, its fight's places (BehaviorDb.Interregnum.cs, InterregnumFights.cs)
    // and its objects (Interregnum.xml) agree.
    public class InterregnumTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() => new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static (string Ground, string Object, string Region)[,] Map()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "Hidden Interregnum.jm")));
            var r = doc.RootElement;
            int w = r.GetProperty("width").GetInt32(), h = r.GetProperty("height").GetInt32();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(r.GetProperty("data").GetString())), CompressionMode.Decompress);
            var raw = new MemoryStream();
            z.CopyTo(raw);
            var data = raw.ToArray();
            string Id(JsonElement e, string key) => e.TryGetProperty(key, out var list) && list.GetArrayLength() > 0 ? list[0].GetProperty("id").GetString() : null;
            var kinds = r.GetProperty("dict").EnumerateArray()
                .Select(e => (e.TryGetProperty("ground", out var g) ? g.GetString() : null, Id(e, "objs"), Id(e, "regions"))).ToArray();
            var map = new (string, string, string)[w, h];
            for (var i = 0; i < w * h; i++)
                map[i % w, i / w] = kinds[data[2 * i] << 8 | data[2 * i + 1]];
            return map;
        }

        private static bool Solid(string id) =>
            id != null && Res.Value.GameData.ObjectDescs[Res.Value.GameData.IdToObjectType[id]] is { } d && (d.OccupySquare || d.EnemyOccupySquare || d.FullOccupy);

        [Fact]
        public void TheRoomHoldsTheFight()
        {
            var map = Map();
            var data = Res.Value.GameData;
            var spawns = 0;
            foreach (var t in map)
            {
                Assert.True(t.Ground == null || data.IdToTileType.ContainsKey(t.Ground), t.Ground);
                Assert.True(t.Object == null || data.IdToObjectType.ContainsKey(t.Object), t.Object);
                if (t.Region != "Spawn")
                    continue;
                spawns++;
                Assert.False(Solid(t.Object));
            }
            Assert.True(spawns > 0);
            // nothing stands where they walk, circle and throw (the gates of Shadestep stand 14.4 tiles out)
            for (var x = 0; x < map.GetLength(0); x++)
                for (var y = 0; y < map.GetLength(1); y++)
                    if (Math.Sqrt(Math.Pow(x + 0.5 - InterregnumWorld.CentreX, 2) + Math.Pow(y + 0.5 - InterregnumWorld.CentreY, 2)) <= 13)
                        Assert.False(Solid(map[x, y].Object) || map[x, y].Ground == null, $"{x},{y}: {map[x, y]}");
            Assert.All(IzelLightning.Rings.SelectMany(r => Enumerable.Range(0, r.Length / 2).Select(i => Math.Sqrt(r[2 * i] * r[2 * i] + r[2 * i + 1] * r[2 * i + 1]))),
                d => Assert.True(d <= 13));
        }

        // every shot the fight fires is one its monster has (a missing one would just not be fired)
        [Fact]
        public void EveryoneHasTheirShots()
        {
            var want = new Dictionary<string, int[]>
            {
                ["Black Blade Ozuchi"] = new[] { 25, 35, 36, 37, 38, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50 },
                ["Izel the Grand Shaman"] = new[] { 1, 2, 5 },
                ["Pirate Queen Ramm"] = new[] { 1 },
                ["Nefret the Pharaoh"] = new[] { 1, 3 },
                ["The Wanderer"] = Enumerable.Range(40, 28).Concat(new[] { 0, 1, 2, 9, 21, 26, 28, 29, 30, 31, 32, 33, 73, 75 }).ToArray(),
                ["Interregnum Gate"] = new[] { 1 },
                ["Interregnum Blood Gate"] = new[] { 0 },
                ["Wanderer Gate"] = new[] { 0, 1, 2 },
                ["Wanderer Ring Gate"] = new[] { 1, 3 },
                ["Wanderer Shadow"] = Enumerable.Range(8, 11).Append(21).ToArray(),
            };
            var data = Res.Value.GameData;
            foreach (var (id, shots) in want)
            {
                var d = data.ObjectDescs[data.IdToObjectType[id]];
                Assert.Equal(shots.OrderBy(i => i), d.Projectiles.Keys.OrderBy(i => i));
            }
            Assert.Equal(new[] { "Black Blade Ozuchi", "Izel the Grand Shaman", "Nefret the Pharaoh", "Pirate Queen Ramm", InterregnumWorld.Boss },
                want.Keys.Where(id => data.ObjectDescs[data.IdToObjectType[id]].Quest).OrderBy(i => i));
        }
    }
}
