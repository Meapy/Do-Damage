using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.realm2;
using Xunit;

namespace Tests
{
    // Realm 2's camps (Realm2Camps): every monster and piece of scenery they name is in the game's
    // data, a fresh realm has room for all of them in their own lands, and each can be walked into.
    public class Realm2CampTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        [Fact]
        public void EveryCampIsInTheData()
        {
            var data = Res.Value.GameData;
            foreach (var camp in Realm2Camps.All.Concat(Realm2Camps.Waystones))
            {
                Assert.True(data.ObjectDescs[data.IdToObjectType[camp.Boss]].Quest, $"{camp.Boss} isn't a quest");
                foreach (var (id, _, _) in camp.Followers)
                    Assert.True(data.IdToObjectType.ContainsKey(id), $"{camp.Key}: no {id}");
                var c = Realm2Camps.Draw(data, camp, new IntPoint(50, 50), 7);
                for (var x = 0; x < c.W; x++)
                    for (var y = 0; y < c.H; y++)
                        if (c.Tiles[x, y].TileObj is string obj)
                            Assert.True(data.IdToObjectType.ContainsKey(obj), $"{camp.Key}: no {obj}");
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        [InlineData(42)]
        [InlineData(1234)]
        [InlineData(99991)]
        public void AFreshRealmHasRoomForThemAll(int seed)
        {
            var data = Res.Value.GameData;
            var (c, layout) = new Realm2Generator(data, seed).Generate();
            var random = new Random(seed);
            var taken = new List<IntPoint>();
            bool Dry(int x, int y) => data.Tiles.TryGetValue(c.Tiles[x, y].TileId, out var t) && !t.NoWalk && t.MaxDamage == 0 && !t.Sink;
            // the sealed waystones first, far from each other, as RealmManager does
            foreach (var way in Realm2Camps.Waystones)
            {
                var ways = taken.ToList();
                var at = Realm2Camps.Site(layout, way, Dry, taken, random, (x, y) => ways.All(w => Realm2Canvas.Dist(w, x, y) > Realm2Camps.WaystonesApart));
                Assert.True(at != null, $"seed {seed}: nowhere for {way.Key}");
                Assert.Equal(Realm2Themes.Godlands, layout.AreaAt(at.Value.X, at.Value.Y).Kind);
                taken.Add(at.Value);
            }
            foreach (var camp in Realm2Camps.Fresh(random))
            {
                var at = Realm2Camps.Site(layout, camp, Dry, taken, random);
                Assert.True(at != null, $"seed {seed}: nowhere for {camp.Key}");
                Assert.Contains(layout.AreaAt(at.Value.X, at.Value.Y).Kind, camp.On);
                taken.Add(at.Value);
            }
            Assert.Equal(Realm2Camps.Wanted + Realm2Camps.Waystones.Length, taken.Count);
        }

        // from just outside to the boss, round the scenery
        [Fact]
        public void EachCanBeWalkedInto()
        {
            var data = Res.Value.GameData;
            foreach (var camp in Realm2Camps.All.Concat(Realm2Camps.Waystones))
                for (var seed = 1; seed <= 5; seed++)
                {
                    var c = Realm2Camps.Draw(data, camp, new IntPoint(50, 50), seed);
                    bool Open(int x, int y) => x >= 0 && y >= 0 && x < c.W && y < c.H
                        && !(c.Tiles[x, y].TileObj is string o && data.ObjectDescs[data.IdToObjectType[o]].EnemyOccupySquare);
                    var seen = new HashSet<(int, int)> { (0, 0) };
                    var queue = new Queue<(int, int)>(seen);
                    while (queue.Count > 0)
                    {
                        var (x, y) = queue.Dequeue();
                        foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                            if (Open(n.Item1, n.Item2) && seen.Add(n))
                                queue.Enqueue(n);
                    }
                    Assert.True(seen.Contains((c.W / 2, c.H / 2)), $"{camp.Key}, seed {seed}: its heart is walled in");
                    foreach (var (id, x, y) in camp.Followers)
                        Assert.True(seen.Contains(((int)(c.W / 2 + 0.5 + x), (int)(c.H / 2 + 0.5 + y))), $"{camp.Key}, seed {seed}: {id} stands in the scenery");
                }
        }

        // a deploy's hand-over keeps them; a snapshot from before there were any has none to read
        [Fact]
        public void ASnapshotKeepsThem()
        {
            var s = new RealmSnapshot { Camps = new List<RealmSnapshotCamp> { new RealmSnapshotCamp { Key = "dragon", X = 3, Y = 4, Seed = 5, Found = true } }, Opened = new List<string> { "marshal" }, Waystones = new List<RealmSnapshotPoint> { new RealmSnapshotPoint { X = 1, Y = 2, Name = "The Marshal's Waystone" } } };
            var back = Newtonsoft.Json.JsonConvert.DeserializeObject<RealmSnapshot>(Newtonsoft.Json.JsonConvert.SerializeObject(s));
            Assert.Equal(("dragon", 3, 4, 5, true), (back.Camps[0].Key, back.Camps[0].X, back.Camps[0].Y, back.Camps[0].Seed, back.Camps[0].Found));
            Assert.Equal(("marshal", "The Marshal's Waystone"), (back.Opened[0], back.Waystones[0].Name));
            Assert.Same(Realm2Camps.Waystones[0], Realm2Camps.Of(back.Opened[0]));
            Assert.Null(Newtonsoft.Json.JsonConvert.DeserializeObject<RealmSnapshot>("{\"Key\":\"a\"}").Camps);
        }
    }
}
