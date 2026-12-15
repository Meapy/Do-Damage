using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.worlds.impl;
using Xunit;

namespace Tests
{
    // The Crawling Depths' map (Exalted Sanctum's, Dungeons/The Crawling Depths.jm) is built of
    // grounds and objects the game has, and everything CrawlingDepthsWorld places on it (eggs,
    // spiders, stones, webs, the web gate, the boss, her sacs and spokes, the Portal of Cowardice)
    // stands on open floor that can be walked to from the spawn.
    public class CrawlingDepthsTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        [Fact]
        public void MapAndSpotsAreWhole()
        {
            var data = Res.Value.GameData;
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "The Crawling Depths.jm");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            int w = root.GetProperty("width").GetInt32(), h = root.GetProperty("height").GetInt32();
            var dict = root.GetProperty("dict").EnumerateArray().ToList();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(root.GetProperty("data").GetString())), CompressionMode.Decompress);
            using var raw = new MemoryStream();
            z.CopyTo(raw);
            var bytes = raw.ToArray();

            var open = new bool[w, h];
            var spawn = new List<(int, int)>();
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = (y * w + x) * 2;
                    var e = dict[(bytes[i] << 8) | bytes[i + 1]];
                    var ok = false;
                    if (e.TryGetProperty("ground", out var g) && g.ValueKind == JsonValueKind.String)
                    {
                        Assert.True(data.IdToTileType.TryGetValue(g.GetString(), out var t), $"no ground {g.GetString()}");
                        ok = !data.Tiles[t].NoWalk;
                    }
                    if (e.TryGetProperty("objs", out var objs) && objs.ValueKind == JsonValueKind.Array)
                        foreach (var o in objs.EnumerateArray())
                        {
                            var id = o.GetProperty("id").GetString();
                            Assert.True(data.IdToObjectType.TryGetValue(id, out var t), $"no object {id}");
                            var d = data.ObjectDescs[t];
                            if (d.FullOccupy || d.OccupySquare || d.EnemyOccupySquare)
                                ok = false;
                        }
                    if (e.TryGetProperty("regions", out var regions) && regions.ValueKind == JsonValueKind.Array
                        && regions.EnumerateArray().Any(r => r.GetProperty("id").GetString() == "Spawn"))
                        spawn.Add((x, y));
                    open[x, y] = ok;
                }
            Assert.NotEmpty(spawn);

            var reach = new bool[w, h];
            var queue = new Queue<(int X, int Y)>(spawn);
            foreach (var (x, y) in spawn)
                reach[x, y] = true;
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && open[nx, ny] && !reach[nx, ny])
                    {
                        reach[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
            }

            void Check(string what, float x, float y)
            {
                int tx = (int)x, ty = (int)y;
                Assert.True(open[tx, ty], $"{what} at ({x}, {y}) isn't on open floor");
                Assert.True(reach[tx, ty], $"{what} at ({x}, {y}) can't be walked to from the spawn");
            }

            foreach (var e in CrawlingDepthsSpots.Eggs)
                Check("an egg", e[0], e[1]);
            for (var i = 0; i < CrawlingDepthsSpots.SpiderSpots.Length; i++)
                Check(CrawlingDepthsSpots.SpiderKinds[i], CrawlingDepthsSpots.SpiderSpots[i][0], CrawlingDepthsSpots.SpiderSpots[i][1]);
            foreach (var s in CrawlingDepthsSpots.Stones)
                Check("a stone", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Webs)
                Check("a web", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Skitters)
                Check("a skitter", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Gate)
                Check("the web gate", s[0], s[1]);
            foreach (var s in CrawlingDepthsWorld.SacSpots)
                Check("a giant egg sac", s[0], s[1]);
            foreach (var s in CrawlingDepthsWorld.SpokeSpots)
                Check("a spoke", s[0], s[1]);
            Check("the Son of Arachna", CrawlingDepthsWorld.BossX, CrawlingDepthsWorld.BossY);
            Check("the Portal of Cowardice", CrawlingDepthsWorld.CowardiceX, CrawlingDepthsWorld.CowardiceY);

            var names = new[] { "Crawling Depths Egg Sac", "Crawling Spider Stone", "Spider Web", "Crawling Skitter Spider", "Spider Web Wall",
                    CrawlingDepthsWorld.Boss, "Portal of Cowardice", "Realm Portal" }
                .Concat(CrawlingDepthsSpots.SpiderKinds).Concat(CrawlingDepthsWorld.Sacs)
                .Concat(Enumerable.Range(1, 9).Select(i => "Epic Arachna Web Spoke " + i))
                .Concat(new[] { "Grey", "Spotted", "Green", "Red", "Blue" }.Select(c => "Crawling Spider Broken Sac " + c))
                .Concat(new[] { "Crawling Goliath Spider", "Crawling Stalker Spider", "Crawling Creeper Spider" });
            foreach (var n in names)
                Assert.True(data.IdToObjectType.ContainsKey(n), $"no object {n}");
        }
    }
}
