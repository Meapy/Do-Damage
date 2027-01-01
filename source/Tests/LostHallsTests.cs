using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using Shared.terrain;
using WorldServer.core;
using WorldServer.logic;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // The Lost Halls (LostHallsLayout, run by LostHallsWorld; BehaviorDb.LostHallsRooms.cs): the
    // layouts each visit makes, the regular ones and the Elder ones, and the monsters they place.
    [Collection("BehaviorDb")]
    public class LostHallsTests
    {
        internal static readonly Lazy<(Resources Res, BehaviorDb Db)> Data = new Lazy<(Resources, BehaviorDb)>(() =>
        {
            var res = GameFiles.Resources;
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res, db);
        });

        private readonly ITestOutputHelper _out;

        public LostHallsTests(ITestOutputHelper output) => _out = output;

        // Every layout builds from things the game has: the way out in the spawn's middle, a pillar at each
        // of its doors, the Defender, the Titan with his locked portal, five different flame pots, and the
        // middle of the Colossus's room, each once. Nothing past the spawn can be reached until the pillars
        // fall; then everything but the Colossus's room, and that once the Defender's walls are gone. The
        // Elder layouts hold no monster, ground or wall that has an Elder version in its regular one.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void LayoutsAreWhole(bool elder)
        {
            var (res, db) = Data.Value;
            var data = res.GameData;
            var own = elder ? "Elder " : "";
            var shapes = new HashSet<string>();
            int loops = 0, monsters = 0, sentries = 0, braziers = 0;
            const int layouts = 150;
            for (var seed = 0; seed < layouts; seed++)
            {
                var grid = LostHallsLayout.Generate(seed, out var s);
                if (elder)
                    LostHallsLayout.ToElder(data, grid, s);
                if (seed < 2)
                    Dump((elder ? "elderhalls" : "halls") + seed, grid);
                var objects = new Dictionary<string, int>();
                for (var x = 0; x < grid.W; x++)
                    for (var y = 0; y < grid.H; y++)
                    {
                        string g = grid.Ground[x, y], o = grid.Object[x, y];
                        if (g != null && !data.IdToTileType.ContainsKey(g))
                            Assert.Fail($"no ground {g}");
                        if (elder && g != null && !g.StartsWith("Elder ") && data.IdToTileType.ContainsKey("Elder " + g))
                            Assert.Fail($"seed {seed}: {g} at {x},{y} has an Elder version");
                        if (o == null)
                            continue;
                        if (!data.IdToObjectType.TryGetValue(o, out var type))
                            Assert.Fail($"no object {o}");
                        objects[o] = objects.GetValueOrDefault(o) + 1;
                        if (elder && !o.StartsWith("Elder ") && data.IdToObjectType.ContainsKey("Elder " + o))
                            Assert.Fail($"seed {seed}: {o} at {x},{y} has an Elder version");
                        if (data.ObjectDescs[type].Enemy && data.ObjectDescs[type].Class != "Wall" && !db.Definitions.ContainsKey(type))
                            Assert.Fail($"{o} has no behaviour");
                    }
                foreach (var one in new[] { LostHallsLayout.Defender, LostHallsLayout.Titan, LostHallsLayout.Middle })
                    Assert.Equal(1, objects.GetValueOrDefault(own + one));
                Assert.Equal(1, objects.GetValueOrDefault(LostHallsLayout.Entrance));
                Assert.Equal(1, objects.GetValueOrDefault(LostHallsLayout.CultLocked));
                // (the world brings him once the Defender has fallen)
                Assert.Equal(0, objects.GetValueOrDefault(own + LostHallsLayout.Colossus));
                Assert.Equal(5, s.FlamePots.Select(p => p.pot).Distinct().Count());
                Assert.Equal(5, s.FlamePots.Count);
                foreach (var (x, y, pot) in s.FlamePots)
                    Assert.Equal($"{own}LH Pot {pot}", grid.Object[x, y]);
                Assert.Equal(s.Spawn.Doors.Count, s.SpawnPillars.Count);
                foreach (var (x, y, _) in s.SpawnPillars)
                    Assert.Equal(own + LostHallsLayout.Pillar, grid.Object[x, y]);
                foreach (var (x, y) in s.SpawnWalls.Values.SelectMany(w => w).Concat(s.BossDoor))
                    Assert.Equal(own + LostHallsLayout.BossWall, grid.Object[x, y]);
                Assert.Equal(352, s.BossSeal.Count);
                braziers += objects.GetValueOrDefault("Elder Brazier");
                sentries += objects.GetValueOrDefault(own + LostHallsLayout.Sentry);
                monsters += s.Enemies;
                loops += s.Loop ? 1 : 0;

                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var spawnWalls = s.SpawnWalls.Values.SelectMany(w => w).ToHashSet();
                var shut = Flood(data, tiles, s.SpawnX, s.SpawnY, new HashSet<(int, int)>());
                var halls = Flood(data, tiles, s.SpawnX, s.SpawnY, spawnWalls);
                var all = Flood(data, tiles, s.SpawnX, s.SpawnY, spawnWalls.Concat(s.BossDoor).ToHashSet());
                Assert.InRange(shut.Cast<bool>().Count(q => q), 100, LostHallsLayout.Size * LostHallsLayout.Size);
                Assert.True(Near(halls, s.DefenderX, s.DefenderY), $"seed {seed}: the Defender is out of reach");
                Assert.True(Near(halls, s.TitanX, s.TitanY), $"seed {seed}: the Titan is out of reach");
                Assert.True(Near(halls, s.CultX, s.CultY), $"seed {seed}: the Titan's portal is out of reach");
                foreach (var (x, y, _) in s.FlamePots)
                    Assert.True(Near(halls, x, y), $"seed {seed}: the flame pot at {x},{y} is out of reach");
                foreach (var r in s.Rooms)
                    Assert.True(Near(halls, r.MidX, r.MidY, 3), $"seed {seed}: the {r.Kind} room at {r.MidX},{r.MidY} is out of reach");
                Assert.False(Near(halls, s.ColossusX, s.ColossusY, 10), $"seed {seed}: the Colossus's room is open before the Defender falls");
                Assert.True(Near(all, s.ColossusX, s.ColossusY), $"seed {seed}: the Colossus is out of reach");
                // the seal shuts the way in, and no square of it is in the Colossus's room
                foreach (var (x, y, _, _) in s.BossSeal)
                    Assert.True(Math.Sqrt(Math.Pow(x - s.ColossusX, 2) + Math.Pow(y - s.ColossusY, 2)) > 14, $"seed {seed}: the seal reaches {x},{y}");
                foreach (var (x, y, _, _) in s.BossSeal)
                    all[x, y] = false;
                var inside = Flood(data, tiles, s.ColossusX, s.ColossusY, s.BossDoor.ToHashSet(), s.BossSeal.Select(q => (q.x, q.y)).ToHashSet());
                Assert.False(Near(inside, s.DefenderX, s.DefenderY), $"seed {seed}: the sealed room is open");
                Assert.False(Near(inside, s.SpawnX, s.SpawnY), $"seed {seed}: the sealed room is open");
                shapes.Add(string.Join(" ", s.Rooms.Select(r => $"{r.CX},{r.CY}")));
            }
            _out.WriteLine($"{shapes.Count} different layouts in {layouts}, {loops} with a loop, {monsters / layouts} monsters each, {sentries} Sentries, {braziers / layouts} braziers each");
            Assert.InRange(shapes.Count, layouts - 5, layouts);
            Assert.InRange(loops, layouts / 5, layouts / 2);
            Assert.True(elder ? braziers > layouts * 20 : braziers == 0, $"{braziers} braziers");
        }

        internal static bool Near(bool[,] seen, int x, int y, int reach = 1)
        {
            for (var i = -reach; i <= reach; i++)
                for (var k = -reach; k <= reach; k++)
                    if (x + i >= 0 && y + k >= 0 && x + i < seen.GetLength(0) && y + k < seen.GetLength(1) && seen[x + i, y + k])
                        return true;
            return false;
        }

        internal static bool[,] Flood(XmlData data, TerrainTile[,] tiles, int sx, int sy, HashSet<(int, int)> open, HashSet<(int, int)> shut = null)
        {
            int w = tiles.GetLength(0), h = tiles.GetLength(1);
            bool Walkable(int x, int y)
            {
                if (shut != null && shut.Contains((x, y)))
                    return false;
                var t = tiles[x, y];
                if (t.TileId == 0xFF || (data.Tiles.TryGetValue(t.TileId, out var td) && td.NoWalk))
                    return false;
                if (open.Contains((x, y)) || string.IsNullOrEmpty(t.TileObj) || !data.IdToObjectType.TryGetValue(t.TileObj, out var type))
                    return true;
                var od = data.ObjectDescs[type];
                return !(od.Class is "Wall" or "ConnectedWall" or "CaveWall" || ((od.FullOccupy || od.OccupySquare) && !od.Enemy));
            }
            var seen = new bool[w, h];
            var queue = new Queue<(int x, int y)>();
            seen[sx, sy] = true;
            queue.Enqueue((sx, sy));
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && !seen[nx, ny] && Walkable(nx, ny))
                    {
                        seen[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
            }
            return seen;
        }

        // BSK_LAYOUT_DUMP=<folder>: the first layouts as JSON (tools/layout_jm.py makes the .jm's sample
        // of one, for the wiki)
        internal static void Dump(string name, RoomLayouts.Grid grid)
        {
            var folder = Environment.GetEnvironmentVariable("BSK_LAYOUT_DUMP");
            if (string.IsNullOrEmpty(folder))
                return;
            Directory.CreateDirectory(folder);
            var cells = new List<string[]>();
            for (var y = 0; y < grid.H; y++)
                for (var x = 0; x < grid.W; x++)
                    cells.Add(new[] { grid.Ground[x, y], grid.Object[x, y] });
            File.WriteAllText(Path.Combine(folder, name + ".json"), System.Text.Json.JsonSerializer.Serialize(
                new { w = grid.W, h = grid.H, cells, spawn = new[] { grid.Spawn[0].x, grid.Spawn[0].y } }));
        }

        // the fixed maps (samples of a layout, which the wiki reads) hold what the layouts do
        [Theory]
        [InlineData("Lost Halls", "")]
        [InlineData("Elder Lost Halls", "Elder ")]
        public void TheSampleMapsHoldTheBosses(string name, string own)
        {
            var data = Data.Value.Res.GameData;
            var world = data.GetWorld(name);
            Assert.Null(world.RandomLayout);
            var tiles = DungeonGenerator.Import(data.GetWorldData(world.MapJM[0])).Cast<TerrainTile>().ToList();
            Assert.Contains(tiles, t => t.Region == TileRegion.Spawn);
            foreach (var id in new[] { LostHallsLayout.Defender, LostHallsLayout.Titan, LostHallsLayout.Middle })
                Assert.Single(tiles, t => t.TileObj == own + id);
        }
    }
}
