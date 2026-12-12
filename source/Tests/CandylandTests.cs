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
    // The Candyland Hunting Grounds, laid out anew each visit (CandylandLayout, run by
    // CandylandWorld): every layout builds from glades the game has, all nine glades are there and
    // joined, every monster spot (some are in the shallow ponds, as Exalted Sanctum has them), the
    // boss's and the butterflies can be walked to from the spawn,
    // where the Portal of Cowardice stands, and the layouts differ.
    public class CandylandTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private readonly ITestOutputHelper _out;

        public CandylandTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void LayoutsAreWhole()
        {
            var data = Res.Value.GameData;
            var shapes = new HashSet<string>();
            var fallbacks = 0;
            for (var seed = 0; seed < 40; seed++)
            {
                var grid = CandylandLayout.Generate(seed, out var s);
                if (s.Fallback)
                    fallbacks++;
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        var g = grid.Ground[x, y];
                        var o = grid.Object[x, y];
                        Assert.True(g != null && data.IdToTileType.ContainsKey(g), $"no ground {g}");
                        Assert.True(o == null || data.IdToObjectType.ContainsKey(o), $"no object {o}");
                    }
                Assert.Equal(9, s.Rooms.Count);
                Assert.Single(s.Rooms.Where(r => r.Kind == CandylandLayout.Kind.Spawn));
                Assert.Single(s.Rooms.Where(r => r.Kind == CandylandLayout.Kind.Boss));
                Assert.Equal(CandylandLayout.Cowardice, grid.Object[s.SpawnX, s.SpawnY]);

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(CandylandLayout.Width, tiles.GetLength(0));
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var reached = Flood(data, tiles, s.SpawnX, s.SpawnY);
                bool Near(int x, int y) => Enumerable.Range(-1, 3).Any(i => Enumerable.Range(-1, 3).Any(j => reached[x + i, y + j]));
                Assert.True(Near(s.BossX, s.BossY), $"seed {seed}: the boss's spot out of reach");
                foreach (var r in s.Rooms)
                {
                    Assert.True(r.Tiles.Any(t => reached[t.x, t.y]), $"seed {seed}: the {r.Prefab} glade out of reach");
                    foreach (var (x, y) in r.Spots)
                    {
                        Assert.True(reached[x, y], $"seed {seed}: a spot of the {r.Prefab} glade out of reach");
                    }
                    foreach (var (x, y) in r.Butterflies)
                        Assert.True(r.Inside((int)x, (int)y), $"seed {seed}: a butterfly off the {r.Prefab} glade");
                }
                Assert.Equal(16, s.Rooms.Sum(r => r.Kind == CandylandLayout.Kind.Plain ? r.Spots.Count : 0));
                shapes.Add(string.Join(" ", s.Rooms.Select(r => $"{r.Prefab}@{r.X},{r.Y}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in 40, {fallbacks} fixed");
            Assert.True(shapes.Count >= 35, $"only {shapes.Count} different layouts");
            Assert.True(fallbacks <= 2, $"{fallbacks} of 40 fell back to the fixed layout");
        }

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
