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
    // The Puppet Master's Theatre, laid out anew each visit (TheatreLayout, run by TheatreWorld):
    // every layout builds from grounds and objects the game has, with the route of seven rooms and
    // the stage, 19 to 21 rooms in all, the Puppet Master and the spawn's Portal of Cowardice once
    // each, an Oryx Puppet in each treasure room (about one a visit); the Puppet Master, every Oryx Puppet and every
    // room's middle can be walked to from the spawn once the halls' breakable walls are broken; and
    // the layouts differ.
    public class TheatreTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public TheatreTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var treasures = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = TheatreLayout.Generate(seed, out var s);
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
                Assert.InRange(s.Rooms, 1 + TheatreLayout.Route + 1 + TheatreLayout.MinSide, 1 + TheatreLayout.Route + 1 + TheatreLayout.MaxSide);
                Assert.Equal(TheatreLayout.Route + 2, s.RouteRooms);
                Assert.Equal(1, objects.GetValueOrDefault(TheatreLayout.Boss));
                Assert.Equal(1, objects.GetValueOrDefault(TheatreLayout.Cowardice));
                Assert.Equal(s.Treasures, objects.GetValueOrDefault(TheatreLayout.Treasure));
                treasures += s.Treasures;

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                foreach (var (name, x, y) in new[] { ("the Puppet Master", s.BossX, s.BossY) }
                             .Concat(s.TreasureSpots.Select(p => ("an Oryx Puppet", p.x, p.y)))
                             .Concat(s.RoomSpots.Select(p => ("a room", p.x, p.y))))
                    if (!Near(reached, x, y))
                        Assert.Fail($"seed {seed}: {name} at {x},{y} out of reach");
                shapes.Add(string.Join(" ", s.RoomSpots.Select(p => $"{p.x},{p.y}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {treasures} treasure rooms");
            Assert.Equal(40, shapes.Count);
            Assert.InRange(treasures, 20, 80);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, TheatreLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"theatre{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX, s.SpawnY }
            }));
        }

        private static bool Near(bool[,] reached, int x, int y) =>
            Enumerable.Range(-1, 3).Any(i => Enumerable.Range(-1, 3).Any(j => reached[x + i, y + j]));

        // the squares a player walks to from (x0, y0), breaking the halls' walls on the way
        private static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int x0, int y0)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Blocks(string id) => !string.IsNullOrEmpty(id) && id != TheatreLayout.Breakable
                && data.IdToObjectType.TryGetValue(id, out var type)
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
