using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // Belladonna's Garden: the map (tools/build_garden.py) and her fight (BelladonnaFights.cs) agree.
    public class BelladonnaTests
    {
        private const string Bella = "vlntns Botany Bella";
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() => new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static (string Ground, string Object, string Region)[,] Map()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "Belladonna's Garden.jm")));
            var r = doc.RootElement;
            int w = r.GetProperty("width").GetInt32(), h = r.GetProperty("height").GetInt32();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(r.GetProperty("data").GetString())), CompressionMode.Decompress);
            var raw = new MemoryStream();
            z.CopyTo(raw);
            var data = raw.ToArray();
            string Id(JsonElement e, string key) => e.TryGetProperty(key, out var list) && list.GetArrayLength() > 0 ? list[0].GetProperty("id").GetString() : null;
            var kinds = r.GetProperty("dict").EnumerateArray().Select(e => (e.GetProperty("ground").GetString(), Id(e, "objs"), Id(e, "regions"))).ToArray();
            var map = new (string, string, string)[w, h];
            for (var i = 0; i < w * h; i++)
                map[i % w, i / w] = kinds[data[2 * i] << 8 | data[2 * i + 1]];
            return map;
        }

        [Fact]
        public void TheGroveHoldsTheFight()
        {
            var map = Map();
            var data = Res.Value.GameData;
            int w = map.GetLength(0), h = map.GetLength(1), hx = -1, hy = -1, hers = 0, spawns = 0;
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                {
                    var t = map[x, y];
                    Assert.True(data.IdToTileType.ContainsKey(t.Ground), t.Ground);
                    Assert.True(t.Object == null || data.IdToObjectType.ContainsKey(t.Object), t.Object);
                    if (t.Object == Bella)
                        (hx, hy, hers) = (x, y, hers + 1);
                    if (t.Region == "Spawn")
                    {
                        spawns++;
                        Assert.Null(t.Object);
                    }
                }
            Assert.Equal(1, hers);
            Assert.Equal(9, spawns);
            // the clearing is clear: where she roams and lunges, where flowers grow and buds take root
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                    if (Math.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy)) <= Garden.Radius && (x, y) != (hx, hy))
                        Assert.Null(map[x, y].Object);
            foreach (var sx in new[] { -1, 1 })
                foreach (var sy in new[] { -1, 1 })
                    Assert.Equal("Garden Soil", map[(int)Math.Floor(hx + 0.5 + sx * Garden.Bed), (int)Math.Floor(hy + 0.5 + sy * Garden.Bed)].Ground);
            Assert.True(Math.Sqrt(2) * Garden.Bed < Garden.Radius);
        }

        // one can walk from where people arrive to her, and nowhere out of the garden
        [Fact]
        public void TheHedgeIsWhole()
        {
            var map = Map();
            int w = map.GetLength(0), h = map.GetLength(1);
            var seen = new bool[w, h];
            var queue = new System.Collections.Generic.Queue<(int X, int Y)>();
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                    if (map[x, y].Region == "Spawn")
                    {
                        seen[x, y] = true;
                        queue.Enqueue((x, y));
                    }
            var reached = false;
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                Assert.False(x == 0 || y == 0 || x == w - 1 || y == h - 1, $"out at {x},{y}");
                reached |= map[x, y].Object == Bella;
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                        if (!seen[x + dx, y + dy] && map[x + dx, y + dy].Object is null or Bella)
                        {
                            if (seen[x + dx, y + dy])
                                continue;
                            seen[x + dx, y + dy] = true;
                            queue.Enqueue((x + dx, y + dy));
                        }
            }
            Assert.True(reached);
        }

        [Fact]
        public void EverythingSheGrowsCanFight()
        {
            var data = Res.Value.GameData;
            ObjectDesc Of(string id) => data.ObjectDescs[data.IdToObjectType[id]];
            Assert.True(Of(Bella).Quest);
            Assert.All(Enumerable.Range(0, 15), i => Assert.True(Of(Bella).Projectiles.ContainsKey(i), "her shot " + i));
            Assert.All(new[] { 0, 1 }, i => Assert.True(Of(Garden.Seed).Projectiles.ContainsKey(i)));
            Assert.All(Garden.Buds, b => Assert.Equal(3, Of(b).Projectiles.Count));
            // six shots at once for whoever stands on one: it must not kill outright
            Assert.All(Garden.Flowers, f => Assert.InRange(Of(f.Name).Projectiles[0].MaxDamage * 6, 1, 450));
        }
    }
}
