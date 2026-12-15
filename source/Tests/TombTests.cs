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
    // The Tomb of the Ancients, laid out anew each visit (TombLayout, run by TombWorld): every
    // layout builds from tiles and objects the game has, with 24 rooms, five sarcophagi or four and the
    // treasure room, the three statues and the boss anchor in the gods' hall, where players arrive;
    // every sarcophagus, the treasure and the statues can be walked to from there; one layout in two
    // or so has the treasure room; and the layouts differ.
    public class TombTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public TombTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var treasures = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = TombLayout.Generate(seed, out var s, out var things);
                Dump(seed, grid, s, things);
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        var g = grid.Ground[x, y];
                        var o = grid.Object[x, y];
                        if (g != null && !data.IdToTileType.ContainsKey(g))
                            Assert.Fail($"no ground {g}");
                        if (o != null && !data.IdToObjectType.ContainsKey(o))
                            Assert.Fail($"no object {o}");
                    }
                foreach (var t in things)
                    if (!data.IdToObjectType.ContainsKey(t.Name))
                        Assert.Fail($"no object {t.Name}");
                Assert.Equal(TombLayout.RoomCount, s.Rooms);
                // the treasure room, when there, takes one branch's end
                Assert.InRange(s.Treasures, 0, 1);
                Assert.Equal(5 - s.Treasures, s.Sarcophagi);
                treasures += s.Treasures;
                foreach (var statue in new[] { "Tomb Support Statue", "Tomb Attacker Statue", "Tomb Defender Statue", TombLayout.Anchor, TombLayout.Cowardice })
                    Assert.Single(things.Where(t => t.Name == statue));

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                foreach (var t in things.Where(t => t.Name.Contains("Sarcophagus") || t.Name.EndsWith(" Statue") || t.Name == TombLayout.Anchor))
                    if (!Near(reached, (int)t.X, (int)t.Y))
                        Assert.Fail($"seed {seed}: {t.Name} at {t.X},{t.Y} out of reach");
                shapes.Add(string.Join(" ", s.RoomBoxes.Select(b => $"{b[0]},{b[1]}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {treasures} with the treasure room");
            Assert.Equal(40, shapes.Count);
            Assert.InRange(treasures, 8, 32);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, TombLayout.Summary s, List<TombLayout.Thing> things)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"tomb{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX, s.SpawnY },
                things = things.Select(t => new object[] { t.Name, t.X, t.Y })
            }));
        }

        private static bool Near(bool[,] reached, int x, int y) =>
            Enumerable.Range(-1, 3).Any(i => Enumerable.Range(-1, 3).Any(j => reached[x + i, y + j]));

        // the squares a player walks to from (x0, y0)
        private static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int x0, int y0)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Blocks(string id) => !string.IsNullOrEmpty(id) && data.IdToObjectType.TryGetValue(id, out var type)
                && data.ObjectDescs.TryGetValue(type, out var od)
                && (od.Class is "Wall" or "ConnectedWall" or "CaveWall" || od.FullOccupy || od.OccupySquare || od.EnemyOccupySquare);
            bool Walk(int x, int y) => tiles[x, y].TileId != 0xFF && !(data.Tiles.TryGetValue(tiles[x, y].TileId, out var td) && td.NoWalk)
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
