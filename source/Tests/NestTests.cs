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
    // The Nest, laid out anew each visit (NestLayout, run by NestWorld): every layout builds from
    // grounds and objects the game has, with five rooms on the way to the Queen's chamber and three
    // branches, one ending in the Beekeeper's laboratory; the Queen and the spawn's Portal of
    // Cowardice once each, her three hives' places, the two sealed halls out of the spawn, the way
    // into her room and the ring round her pool for NestWorld's flood; the Queen, her hives, the
    // Beekeeper's place and every room's middle can be walked to from the spawn once the seals and
    // the laboratory's blocks are broken; and the layouts differ.
    public class NestTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public NestTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var monsters = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = NestLayout.Generate(seed, out var s);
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
                Assert.Equal(NestLayout.WayRooms, s.Ways);
                Assert.Equal(3, s.BranchDepths.Count);
                Assert.Equal(1, objects.GetValueOrDefault(NestLayout.Boss));
                Assert.Equal(1, objects.GetValueOrDefault(NestLayout.Portal));
                Assert.Equal(0, objects.GetValueOrDefault(NestLayout.Keeper));
                Assert.True(s.KeeperX >= 0, $"seed {seed}: no laboratory");
                Assert.NotEmpty(s.LabMouth);
                Assert.NotNull(s.LabBox);
                Assert.Equal(3, s.Hives.Count);
                Assert.Equal(2, s.SealRows.Count);
                Assert.All(s.SealRows, row => Assert.Equal(7, row.Count));
                Assert.NotEmpty(s.Bridge);
                Assert.NotEmpty(s.BossRing);
                Assert.NotNull(s.BossBox);
                monsters += s.Enemies;

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX - 2, s.SpawnY - 2].Region);
                var reached = Flood(data, tiles, s.SpawnX - 2, s.SpawnY - 2);
                foreach (var (name, x, y) in new[] { ("the Queen", s.BossX, s.BossY), ("the Beekeeper", s.KeeperX, s.KeeperY) }
                             .Concat(s.Hives.Select(p => ("a hive", p.x, p.y))))
                    if (!Near(reached, x, y))
                        Assert.Fail($"seed {seed}: {name} at {x},{y} out of reach");
                // some rooms have a pillar or a pool in the middle
                foreach (var (x, y) in s.RoomSpots)
                    if (!Near(reached, x, y, 5))
                        Assert.Fail($"seed {seed}: the room round {x},{y} out of reach");
                // the seals hold until broken
                var sealed_ = Flood(data, tiles, s.SpawnX - 2, s.SpawnY - 2, breakSeals: false);
                Assert.False(Near(sealed_, s.BossX, s.BossY), $"seed {seed}: the Queen reached through the seals");
                shapes.Add(string.Join(" ", s.RoomSpots.Select(p => $"{p.x},{p.y}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {monsters} monsters in the halls and rooms");
            Assert.InRange(shapes.Count, 30, 40);
        }

        // BSK_LAYOUT_DUMP=<folder>: the first six layouts as JSON (tools/layout_jm.py makes the
        // .jm's sample of one, for the wiki)
        private static void Dump(int seed, RoomLayouts.Grid grid, NestLayout.Summary s)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder) || seed >= 6)
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, $"nest{seed}.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                w = grid.W, h = grid.H, cells, spawn = new[] { s.SpawnX - 2, s.SpawnY - 2 }
            }));
        }

        private static bool Near(bool[,] reached, int x, int y, int r = 1) =>
            Enumerable.Range(-r, 2 * r + 1).Any(i => Enumerable.Range(-r, 2 * r + 1).Any(j => reached[x + i, y + j]));

        // the squares a player walks to from (x0, y0), breaking the seals and the laboratory's
        // blocks on the way (the walls at a seal's ends go with it, and its floor turns to hall
        // floor; the laboratory's mouth opens as a player comes up to it)
        private static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int x0, int y0, bool breakSeals = true)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            var opened = new HashSet<string> { NestLayout.LabSeal };
            if (breakSeals)
            {
                opened.Add(NestLayout.Seal);
                opened.Add(NestLayout.SealEnd);
            }
            bool Blocks(string id) => !string.IsNullOrEmpty(id) && !opened.Contains(id)
                && data.IdToObjectType.TryGetValue(id, out var type)
                && data.ObjectDescs.TryGetValue(type, out var od)
                && (od.Class is "Wall" or "ConnectedWall" or "CaveWall" || od.FullOccupy || od.OccupySquare || od.EnemyOccupySquare);
            // a seal's floor can't be walked until its wall falls and NestWorld makes it hall floor
            var sealFloor = data.IdToTileType[NestLayout.SealFloor];
            bool Walk(int x, int y) => tiles[x, y].TileId != 0xFF
                && (breakSeals && tiles[x, y].TileId == sealFloor || !(data.Tiles.TryGetValue(tiles[x, y].TileId, out var td) && td.NoWalk))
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
