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
    // The Parasite Chambers, laid out anew each visit (ParasiteLayout, run by ParasiteWorld): every
    // layout builds from grounds and objects the game has, with five rooms on the way to the
    // Nightmare Colony's and three chains of three; the Nightmare Colony and the spawn's Portal of
    // Cowardice once each, barrels on their slots, the Infested Chest wherever there is a treasure
    // room; the Nightmare Colony, the chests and every room can be walked to from the spawn once the
    // blockades are broken; and the layouts differ.
    public class ParasiteTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public ParasiteTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            int monsters = 0, treasures = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = ParasiteLayout.Generate(seed, out var s);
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
                Assert.Equal(ParasiteLayout.WayRooms + 2, s.Way.Count);
                Assert.Equal(ParasiteLayout.Chains, s.DeadEnds.Count);
                Assert.Equal(1, objects.GetValueOrDefault(ParasiteLayout.Boss));
                Assert.Equal(1, objects.GetValueOrDefault(ParasiteLayout.Portal));
                Assert.Equal(s.Treasures, objects.GetValueOrDefault(ParasiteLayout.InfestedChest));
                Assert.True(s.Barrels > 0, $"seed {seed}: no barrels");
                Assert.Contains(s.BossEntry, new[] { "E", "W" });
                monsters += s.Enemies;
                treasures += s.Treasures;

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                foreach (var (name, x, y) in new[] { ("the Nightmare Colony", s.BossX, s.BossY) }
                             .Concat(s.TreasureSpots.Select(p => ("the Infested Chest", p.x, p.y))))
                    if (!Near(reached, x, y, 2))
                        Assert.Fail($"seed {seed}: {name} at {x},{y} out of reach");
                foreach (var (x, y) in s.RoomSpots)
                    if (!Near(reached, x, y, 5))
                        Assert.Fail($"seed {seed}: the room round {x},{y} out of reach");
                shapes.Add(string.Join(" ", s.RoomSpots.Select(p => $"{p.x},{p.y}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {monsters} monsters, {treasures} treasure rooms");
            Assert.InRange(shapes.Count, 35, 40);
            Assert.InRange(treasures, 10, 70);
        }

        [Fact]
        public void TreasureCanBeForced()
        {
            ParasiteLayout.Generate(7, out var with, treasure: true);
            ParasiteLayout.Generate(7, out var without, treasure: false);
            Assert.Equal(1, with.Treasures);
            Assert.Equal(0, without.Treasures);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, ParasiteLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"parasite{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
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
