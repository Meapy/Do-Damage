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
    // The Cursed Library, laid out anew each visit (LibraryLayout, run by CursedLibraryWorld): every
    // layout builds from tiles and objects the game has; it holds one spawn room, one maze, Avalon's
    // room seven rooms on and four switch rooms; Avalon and every switch can be walked to from the
    // spawn, where the Portal of Cowardice stands; the Realm Eye's place can't, until the secret wall
    // goes; and the layouts differ.
    public class CursedLibraryTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public CursedLibraryTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var attempts = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = LibraryLayout.Generate(seed, out var s);
                attempts += s.Attempt;
                Dump(seed, grid, s);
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
                Assert.Single(s.Rooms.Where(r => r.Kind == LibraryLayout.Kind.Spawn));
                Assert.Single(s.Rooms.Where(r => r.Kind == LibraryLayout.Kind.Maze));
                var boss = Assert.Single(s.Rooms.Where(r => r.Kind == LibraryLayout.Kind.Boss));
                Assert.Equal(LibraryLayout.Route, boss.Distance);
                Assert.Equal(LibraryLayout.Branches, s.Rooms.Count(r => r.Kind == LibraryLayout.Kind.Switch));
                Assert.InRange(s.Rooms.Count, LibraryLayout.MinRooms, LibraryLayout.MaxRooms);
                Assert.Equal(LibraryLayout.Cowardice, grid.Object[s.SpawnX, s.SpawnY]);
                Assert.Equal(LibraryLayout.Boss, grid.Object[s.BossX, s.BossY]);
                Assert.Equal(LibraryLayout.SecretWall, grid.Object[s.SecretX, s.SecretY]);
                Assert.True(s.Switches.Count >= LibraryLayout.Branches, $"seed {seed}: {s.Switches.Count} switches");

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                if (!Near(reached, s.BossX, s.BossY))
                    Assert.Fail($"seed {seed}: Avalon out of reach");
                foreach (var (x, y) in s.Switches)
                    if (!Near(reached, x, y))
                        Assert.Fail($"seed {seed}: a switch at {x},{y} out of reach");
                if (reached[s.EyeX, s.EyeY])
                    Assert.Fail($"seed {seed}: the Realm Eye's place is open before the wall goes");
                tiles[s.SecretX, s.SecretY].TileObj = "";
                if (!Flood(data, tiles, s.SpawnX, s.SpawnY)[s.EyeX, s.EyeY])
                    Assert.Fail($"seed {seed}: the Realm Eye's place out of reach once the wall goes");
                shapes.Add(string.Join(" ", s.Rooms.Select(r => $"{r.Prefab}@{r.X},{r.Y}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {attempts} attempts thrown away");
            Assert.Equal(40, shapes.Count);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/library_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, LibraryLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"library{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX, s.SpawnY }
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
