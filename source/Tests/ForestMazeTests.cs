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
    // The Forest Maze, laid out anew each visit (ForestMazeLayout, run by ForestMazeWorld): every
    // layout builds from grounds and objects the game has, 17 to 21 rooms with five between the spawn's
    // and Mama Megamoth's; one Mama with six Mini Megamoths by her, and every monster reached from the
    // spawn; and the layouts differ. The passages and the canopy are roofs the client draws over whoever
    // is under them.
    public class ForestMazeTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public ForestMazeTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = ForestMazeLayout.Generate(seed, out var s);
                Dump(seed, grid, s);
                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                var objects = new Dictionary<string, int>();
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        var g = grid.Ground[x, y];
                        var o = grid.Object[x, y];
                        if (g != null && !data.IdToTileType.ContainsKey(g))
                            Assert.Fail($"no ground {g}");
                        if (o == null)
                            continue;
                        if (!data.IdToObjectType.TryGetValue(o, out var type))
                            Assert.Fail($"no object {o}");
                        objects[o] = objects.GetValueOrDefault(o) + 1;
                        if (data.ObjectDescs[type].Enemy && !Near(reached, x, y))
                            Assert.Fail($"seed {seed}: {o} at {x},{y} out of reach");
                    }
                Assert.InRange(s.Rooms, ForestMazeLayout.MinRooms, ForestMazeLayout.MaxRooms);
                Assert.Equal(ForestMazeLayout.RouteRooms, s.Route);
                Assert.Equal(1, objects.GetValueOrDefault(ForestMazeLayout.Boss));
                Assert.Equal(1, objects.GetValueOrDefault(ForestMazeLayout.Cowardice));
                var attendants = 0;
                for (var x = s.BossX - 11; x <= s.BossX + 11; x++)
                    for (var y = s.BossY - 11; y <= s.BossY + 11; y++)
                        if (grid.Object[x, y] == "Mini Megamoth")
                            attendants++;
                Assert.Equal(6, attendants);
                Assert.True(s.Enemies > 60, $"seed {seed}: {s.Enemies} monsters");
                shapes.Add($"{s.SpawnX},{s.SpawnY} {s.BossX},{s.BossY} {s.Rooms} {s.Enemies}");
                _out.WriteLine($"{seed}: {s.Rooms} rooms, {s.Enemies} monsters");
            }
            Assert.InRange(shapes.Count, 35, 40);
        }

        [Fact]
        public void PassagesAreCovered()
        {
            var data = Res.Value.GameData;
            foreach (var root in new[] { "source/Shared/resources/xml/prod/EmbeddedData_GroundCXML.xml", "client/src/kabam/rotmg/assets/prod/xmls/Ground.xml" })
            {
                var grounds = System.Xml.Linq.XElement.Load(Path.Combine(Root(), root)).Elements("Ground")
                    .Where(g => ((string)g.Attribute("id")).StartsWith("Forrest Floor") && g.Element("Top") != null).ToList();
                Assert.Equal(14, grounds.Count);
                Assert.All(grounds, g => Assert.NotNull(g.Element("Roof")));
            }
            Assert.True(data.IdToObjectType.ContainsKey("Bramble Bow") && data.IdToObjectType.ContainsKey("Cocoon Quiver"));
        }

        private static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SETUP-LOCAL.md")))
                dir = dir.Parent;
            return dir.FullName;
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, ForestMazeLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"forest{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX, s.SpawnY }
            }));
        }

        private static bool Near(bool[,] reached, int x, int y, int r = 1) =>
            Enumerable.Range(-r, 2 * r + 1).Any(i => Enumerable.Range(-r, 2 * r + 1).Any(j => reached[x + i, y + j]));

        // the squares a player walks to from (x0, y0); monsters, barrels and blockades give way
        private static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int x0, int y0, params string[] open)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Blocks(string id) => !string.IsNullOrEmpty(id) && System.Array.IndexOf(open, id) < 0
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
