using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // The Beachzone (BeachzoneWorld): its map is built by tools/build_beachzone.py with the same
    // numbers the world keeps, in both versions.
    public class BeachzoneTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() => new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static (string Ground, string Object, string Region)[,] Map(string world)
        {
            var root = Path.Combine(AppContext.BaseDirectory, "resources", "worlds");
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, world == BeachzoneWorld.Name ? "Dungeons/Beachzone.jm" : "Doomed/Elder Beach Zone.jm")));
            var r = doc.RootElement;
            int w = r.GetProperty("width").GetInt32(), h = r.GetProperty("height").GetInt32();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(r.GetProperty("data").GetString())), CompressionMode.Decompress);
            var raw = new MemoryStream();
            z.CopyTo(raw);
            var data = raw.ToArray();
            string Id(JsonElement e, string key) => e.TryGetProperty(key, out var list) && list.GetArrayLength() > 0 ? list[0].GetProperty("id").GetString() : null;
            var kinds = r.GetProperty("dict").EnumerateArray().Select(e => (e.GetProperty("ground").GetString(), Id(e, "objs"), Id(e, "regions"))).ToArray();
            var map = new (string, string, string)[w, h];
            for (var i = 0; i < w * h; i++)
                map[i % w, i / w] = kinds[data[2 * i] << 8 | data[2 * i + 1]];
            return map;
        }

        [Theory]
        [InlineData(BeachzoneWorld.Name, "")]
        [InlineData(BeachzoneWorld.ElderName, "Elder ")]
        public void TheMapHoldsWhatTheWorldRuns(string world, string prefix)
        {
            var map = Map(world);
            var data = Res.Value.GameData;
            for (var x = BeachzoneWorld.FloorX; x < BeachzoneWorld.FloorX + BeachzoneWorld.FloorSize; x++)
                for (var y = BeachzoneWorld.FloorY; y < BeachzoneWorld.FloorY + BeachzoneWorld.FloorSize; y++)
                {
                    Assert.Equal(prefix + "Party Floor " + BeachzoneWorld.Colours[BeachzoneWorld.ColourAt(x + 0.5, y + 0.5)], map[x, y].Ground);
                    Assert.Null(map[x, y].Object);
                }
            for (var x = (int)BeachzoneWorld.CourtLeft; x < (int)BeachzoneWorld.CourtRight; x++)
                for (var y = (int)BeachzoneWorld.CourtTop; y < (int)BeachzoneWorld.CourtBottom; y++)
                    Assert.StartsWith(prefix + "Beach Court ", map[x, y].Ground);
            // the hosts, the god and the torches have somewhere to stand, and people to arrive
            var spots = new[] { BeachzoneWorld.GodSpot, BeachzoneWorld.PinchSpot, BeachzoneWorld.BarkeepSpot, BeachzoneWorld.KahunaSpot,
                (BeachzoneWorld.BarkeepSpot.X, BeachzoneWorld.BarkeepSpot.Y - 7) }.Concat(BeachzoneWorld.Torches);
            foreach (var (x, y) in spots)
            {
                var at = map[(int)x, (int)y];
                Assert.Null(at.Object);
                Assert.False(data.Tiles[data.IdToTileType[at.Ground]].NoWalk, at.Ground);
            }
            Assert.Equal(9, map.Cast<(string, string, string Region)>().Count(t => t.Region == "Spawn"));
            foreach (var t in map)
            {
                Assert.True(data.IdToTileType.ContainsKey(t.Ground), t.Ground);
                Assert.True(t.Object == null || data.IdToObjectType.ContainsKey(t.Object), t.Object);
            }
        }

        // wherever a crab stands on the court, a ball within it gets near enough to bowl it over; the
        // grass round the court is out of its reach, and no crab's place
        [Fact]
        public void TheBallReachesEveryCrab()
        {
            var court = Court.Beachzone;
            for (var x = court.Left - 6; x <= court.Right + 6; x += 0.25)
                for (var y = court.Top - 6; y <= court.Bottom + 6; y += 0.25)
                {
                    var (cx, cy) = court.Keep(x, y);
                    Assert.True(court.Holds(cx, cy));
                    var (bx, by) = court.Keep(cx, cy, Court.BallEdge);
                    Assert.True(Math.Sqrt((bx - cx) * (bx - cx) + (by - cy) * (by - cy)) < RollBall.Reach, $"{cx},{cy}");
                }
            Assert.True(court.Holds(BeachzoneWorld.PinchSpot.X, BeachzoneWorld.PinchSpot.Y));
            Assert.False(court.Holds(BeachzoneWorld.PinchSpot.X, BeachzoneWorld.PinchSpot.Y - 7));
            // room for a full party's nine, clear of Pinch
            var free = 0;
            for (var x = court.Left + 0.5; x < court.Right; x++)
                for (var y = court.Top + 0.5; y < court.Bottom; y++)
                {
                    double dx = x - BeachzoneWorld.PinchSpot.X, dy = y - BeachzoneWorld.PinchSpot.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    if (court.Holds(x, y) && d >= 3.5 && d <= 9)
                        free++;
                }
            Assert.True(free >= 40, $"{free} squares");
        }

        [Fact]
        public void EveryColourIsInEveryRowAndColumn()
        {
            for (var i = 0; i < 4; i++)
            {
                Assert.Equal(new[] { 0, 1, 2, 3 }, BeachzoneWorld.Blocks[i].OrderBy(c => c));
                Assert.Equal(new[] { 0, 1, 2, 3 }, BeachzoneWorld.Blocks.Select(r => r[i]).OrderBy(c => c));
            }
            Assert.Equal(-1, BeachzoneWorld.ColourAt(BeachzoneWorld.FloorX - 0.1, 50));
            Assert.Equal(-1, BeachzoneWorld.ColourAt(50, BeachzoneWorld.FloorY + BeachzoneWorld.FloorSize));
        }

        // from anywhere on the floor the next colour called is within what the quickest call allows a
        // slow character (4 tiles a second, less half a second to look)
        [Fact]
        public void AnyColourCanBeReachedInTime()
        {
            for (double x = 48.1; x < 64; x += 0.4)
                for (double y = 45.1; y < 61; y += 0.4)
                    for (var c = 0; c < 4; c++)
                    {
                        var nearest = double.MaxValue;
                        for (var bx = 0; bx < 4; bx++)
                            for (var by = 0; by < 4; by++)
                                if (BeachzoneWorld.Blocks[by][bx] == c)
                                {
                                    double left = 48 + bx * 4, top = 45 + by * 4;
                                    double dx = Math.Max(0, Math.Max(left - x, x - left - 4)), dy = Math.Max(0, Math.Max(top - y, y - top - 4));
                                    nearest = Math.Min(nearest, Math.Sqrt(dx * dx + dy * dy));
                                }
                        if (nearest > (2.0 - 0.5) * 4)
                            Assert.Fail($"{BeachzoneWorld.Colours[c]} is {nearest:0.0} tiles from {x:0.0},{y:0.0}");
                    }
        }

        // the conga stays on the floor, and the line never reaches its own head
        [Fact]
        public void TheCongaKeepsToTheFloor()
        {
            var home = new Position(BeachzoneWorld.GodSpot.X, BeachzoneWorld.GodSpot.Y);
            for (var t = 0.0; t < 17; t += 0.1)
            {
                var (x, y) = LeadTheConga.Path(home, t);
                Assert.NotEqual(-1, BeachzoneWorld.ColourAt(x, y));
            }
        }

        [Fact]
        public void TheElderPartyHasEveryGuest()
        {
            var data = Res.Value.GameData;
            foreach (var id in BeachzoneWorld.Helpers.SelectMany(h => h.Value.Append(h.Key)))
            {
                var regular = data.ObjectDescs[data.IdToObjectType[id]];
                var elder = data.ObjectDescs[data.IdToObjectType["Elder " + id]];
                Assert.Equal(regular.MaxHP * 2, elder.MaxHP);
                Assert.Equal(regular.Quest, elder.Quest);
                Assert.Equal(regular.Projectiles.Keys.OrderBy(k => k), elder.Projectiles.Keys.OrderBy(k => k));
                foreach (var (k, p) in regular.Projectiles)
                    Assert.True(elder.Projectiles[k].MinDamage > p.MinDamage, id);
            }
            Assert.All(BeachzoneWorld.Hosts.Append(BeachzoneWorld.God), id => Assert.True(data.ObjectDescs[data.IdToObjectType[id]].Quest, id));
        }
    }
}
