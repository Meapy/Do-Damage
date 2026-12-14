using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // The Magic Woods, laid out anew each visit (MagicWoodsLayout, run by MagicWoodsWorld): every
    // layout builds from grounds and objects the game has, with 12 to 14 glades and four on the way
    // to the Fountain Spirit's; the Fountain Spirit and the spawn's Portal of Cowardice once each;
    // she and every glade can be walked to from the spawn; and the layouts differ.
    public class MagicWoodsTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public MagicWoodsTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var monsters = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = MagicWoodsLayout.Generate(seed, out var s);
                Dump(seed, grid, s);
                var objects = new Dictionary<string, int>();
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        var g = grid.Ground[x, y];
                        var o = grid.Object[x, y];
                        if (g != null && !data.IdToTileType.ContainsKey(g))
                            Assert.Fail($"no ground {g}");
                        if (o != null && !data.IdToObjectType.ContainsKey(o))
                            Assert.Fail($"no object {o}");
                        if (o != null)
                            objects[o] = objects.GetValueOrDefault(o) + 1;
                    }
                Assert.InRange(s.Rooms, MagicWoodsLayout.MinRooms, MagicWoodsLayout.MaxRooms);
                Assert.Equal(MagicWoodsLayout.Route + 1, s.RouteLength);
                Assert.Equal(1, objects.GetValueOrDefault(MagicWoodsLayout.Boss));
                Assert.Equal(1, objects.GetValueOrDefault("Portal of Cowardice"));
                Assert.True(s.Enemies > 20, $"seed {seed}: {s.Enemies} fairies");
                monsters += s.Enemies;

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                if (!Near(reached, s.BossX, s.BossY, 2))
                    Assert.Fail($"seed {seed}: the Fountain Spirit at {s.BossX},{s.BossY} out of reach");
                // every glade's fairies: none walled off from the spawn
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                        if (grid.Object[x, y] is string o && o.StartsWith("MW ") && data.ObjectDescs[data.IdToObjectType[o]].Enemy
                            && !Near(reached, x, y, 1))
                            Assert.Fail($"seed {seed}: {o} at {x},{y} out of reach");
                shapes.Add($"{s.SpawnX},{s.SpawnY} {s.BossX},{s.BossY} {s.Rooms}");
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {monsters} fairies");
            Assert.InRange(shapes.Count, 35, 40);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, MagicWoodsLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"woods{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX, s.SpawnY }
            }));
        }

        private static bool Near(bool[,] reached, int x, int y, int r = 1) =>
            Enumerable.Range(-r, 2 * r + 1).Any(i => Enumerable.Range(-r, 2 * r + 1).Any(j => reached[x + i, y + j]));

        // the squares a player walks to from (x0, y0); monsters, barrels and blockades give way
        private static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int x0, int y0)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Blocks(string id) => !string.IsNullOrEmpty(id)
                && data.IdToObjectType.TryGetValue(id, out var type)
                && data.ObjectDescs.TryGetValue(type, out var od)
                && !od.Enemy
                && (od.Class is "Wall" or "ConnectedWall" or "CaveWall" || od.FullOccupy || od.OccupySquare || od.EnemyOccupySquare);
            bool Walk(int x, int y) => tiles[x, y].TileId != 0xFF
                && !(data.Tiles.TryGetValue(tiles[x, y].TileId, out var td) && td.NoWalk)
                && !Blocks(tiles[x, y].TileObj);
            var seen = new bool[w, h];
            var queue = new Queue<(int, int)>();
            seen[x0, y0] = true;
            queue.Enqueue((x0, y0));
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
            return seen;
        }
    }
}
