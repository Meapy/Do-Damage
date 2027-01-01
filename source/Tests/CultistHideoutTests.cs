using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // The Cultist Hideout (CultLayout, run by CultistHideoutWorld; BehaviorDb.Cult.cs): the layouts each
    // visit makes, the regular ones and the Elder ones.
    [Collection("BehaviorDb")]
    public class CultistHideoutTests
    {
        private readonly ITestOutputHelper _out;

        public CultistHideoutTests(ITestOutputHelper output) => _out = output;

        // Every layout builds from things the game has; the star's room, both dead ends and the graves can be
        // reached from the spawn, and the room only from the south; Malus, his four and the circles stand on
        // floor; the dead ends begin with a beam. The Elder ones hold nothing that has an Elder version in its
        // regular one.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void LayoutsAreWhole(bool elder)
        {
            var (res, db) = LostHallsTests.Data.Value;
            var data = res.GameData;
            var own = elder ? "Elder " : "";
            var shapes = new HashSet<string>();
            int lore = 0, cultists = 0, least = int.MaxValue;
            const int layouts = 200;
            for (var seed = 0; seed < layouts; seed++)
            {
                var grid = CultLayout.Generate(seed, out var s);
                if (elder)
                    RoomLayouts.ToElder(data, grid);
                var tiles = RoomLayouts.ToTiles(data, grid, crop: false);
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
                        if (elder && !o.StartsWith("Elder ") && data.IdToObjectType.ContainsKey("Elder " + o))
                            Assert.Fail($"seed {seed}: {o} at {x},{y} has an Elder version");
                        if (data.ObjectDescs[type].Enemy && data.ObjectDescs[type].Class != "Wall" && !db.Definitions.ContainsKey(type))
                            Assert.Fail($"{o} has no behaviour");
                    }
                Assert.Equal(CultLayout.Entrance, grid.Object[s.SpawnX, s.SpawnY]);
                Assert.Equal(TileRegion.Spawn, tiles[s.SpawnX, s.SpawnY].Region);
                var none = new HashSet<(int, int)>();
                var all = LostHallsTests.Flood(data, tiles, s.SpawnX, s.SpawnY, none);
                foreach (var (id, x, y) in CultLayout.People)
                {
                    Assert.True(data.IdToObjectType.ContainsKey(id), $"no {id}");
                    Assert.True(LostHallsTests.Near(all, s.BossX + x, s.BossY + y), $"seed {seed}: {id} is out of reach");
                    Assert.NotNull(grid.Ground[s.BossX + x, s.BossY + y]);
                }
                // (the corridor into the room, its seven lanes)
                var south = Enumerable.Range(s.BossX - 3, 7).Select(x => (x, s.BossY + 21)).ToHashSet();
                var shut = LostHallsTests.Flood(data, tiles, s.SpawnX, s.SpawnY, none, south);
                Assert.False(LostHallsTests.Near(shut, s.BossX, s.BossY, 15), $"seed {seed}: another way into the star's room");
                Assert.Equal(2, s.DeadEnds.Count);
                foreach (var (x, y) in s.DeadEnds)
                    Assert.True(LostHallsTests.Near(all, x, y), $"seed {seed}: the dead end at {x},{y} is out of reach");
                if (s.Lore)
                {
                    lore++;
                    Assert.True(LostHallsTests.Near(all, s.LoreX, s.LoreY), $"seed {seed}: the graves are out of reach");
                }
                Assert.InRange(s.Enemies, 20, 120);
                least = System.Math.Min(least, s.Enemies);
                cultists += s.Enemies;
                shapes.Add(s.Way + s.BossX + "," + s.BossY);
                // (the sample for the wiki, and the map should a layout ever fail, holds the room's people too)
                if (seed < 2)
                {
                    foreach (var (id, x, y) in CultLayout.People)
                        grid.Object[s.BossX + x, s.BossY + y] = data.IdToObjectType.ContainsKey(own + id) ? own + id : id;
                    LostHallsTests.Dump((elder ? "elderhideout" : "hideout") + seed, grid);
                }
            }
            _out.WriteLine($"{shapes.Count} different layouts in {layouts}, {lore} with graves, {cultists / layouts} cultists each, {least} at least");
            Assert.InRange(shapes.Count, layouts - 5, layouts);
            Assert.InRange(lore, layouts / 4, layouts * 3 / 4);
        }

        // the fixed maps (samples of a layout, which the wiki reads) hold who the world brings
        [Theory]
        [InlineData("Cultist Hideout", "")]
        [InlineData("Elder Cultist Hideout", "Elder ")]
        public void TheSampleMapsHoldTheCult(string name, string own)
        {
            var data = LostHallsTests.Data.Value.Res.GameData;
            var tiles = DungeonGenerator.Import(data.GetWorldData(data.GetWorld(name).MapJM[0])).Cast<TerrainTile>().ToList();
            Assert.Contains(tiles, t => t.Region == TileRegion.Spawn);
            foreach (var (id, _, _) in CultLayout.People.Where(p => p.id != CultLayout.Circle))
                Assert.Single(tiles, t => t.TileObj == own + id);
        }
    }
}
