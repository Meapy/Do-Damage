using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.worlds;
using WorldServer.core.worlds.realm2;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // A Realm 2's map (Realm2Generator): one continent in the sea, nothing of the old starry void,
    // and every bit of land a player can stand on reachable on foot from where they arrive. With
    // R2_PREVIEW set to a folder, each seed's map is written there as a picture (a .ppm, one pixel a
    // tile, coloured by ground) to look at.
    public class Realm2MapTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            GameFiles.Resources);

        private readonly ITestOutputHelper _out;

        public Realm2MapTests(ITestOutputHelper output) => _out = output;

        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        [InlineData(42)]
        [InlineData(1234)]
        [InlineData(99991)]
        public void OneContinentAllReachable(int seed)
        {
            var data = Res.Value.GameData;
            var (c, layout) = new Realm2Generator(data, seed).Generate();
            var abyss = data.IdToTileType["R2 Abyss"];

            int w = c.W, h = c.H, voidTiles = 0, land = 0, walkable = 0;
            var spawn = (-1, -1);
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                {
                    var t = c.Tiles[x, y];
                    if (t.TileId == abyss)
                        voidTiles++;
                    if (layout.AreaOf[x, y] >= 0)
                        land++;
                    if (Walk(data, t.TileId))
                        walkable++;
                    if (t.Region == TileRegion.Spawn)
                        spawn = (x, y);
                }
            if (voidTiles > 0)
                Assert.Fail($"seed {seed}: {voidTiles} tiles of the void");
            if (spawn.Item1 < 0)
                Assert.Fail($"seed {seed}: nowhere to arrive");

            // walk out from the spawn: everything walkable (bar the odd speck the scenery hems in)
            var seen = new bool[w, h];
            var queue = new Queue<(int, int)>();
            queue.Enqueue(spawn);
            seen[spawn.Item1, spawn.Item2] = true;
            var reached = 0;
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                reached++;
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && !seen[nx, ny] && Walk(data, c.Tiles[nx, ny].TileId))
                    {
                        seen[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
            }
            var areas = string.Join(", ", layout.Areas.Select(a => $"{a.Kind} {a.Tiles}"));
            _out.WriteLine($"seed {seed}: {w}x{h}, land {land}, walkable {walkable}, reached {reached}; {areas}; kept {layout.Untouched.Count}");
            if (reached < walkable * 0.98)
                Assert.Fail($"seed {seed}: only {reached} of {walkable} walkable tiles reachable from the spawn");
            if (layout.Untouched.Count < 2)
                Assert.Fail($"seed {seed}: {layout.Untouched.Count} stretches kept from event lands");

            var dir = Environment.GetEnvironmentVariable("R2_PREVIEW");
            if (!string.IsNullOrEmpty(dir))
            {
                Picture(data, c, Path.Combine(dir, $"realm2-{seed}.ppm"));
            }
        }

        // Every event's land is there from the start, whole: its arena, both its quests' lairs, the
        // Lost Lands' shrine, none over another, with Godlands left between them for the gods.
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(7)]
        [InlineData(42)]
        [InlineData(1234)]
        [InlineData(99991)]
        [InlineData(555001)]
        [InlineData(555002)]
        [InlineData(555003)]
        [InlineData(555004)]
        [InlineData(555005)]
        [InlineData(555006)]
        public void EveryLandIsThereFromTheStart(int seed)
        {
            var (_, layout) = new Realm2Generator(Res.Value.GameData, seed).Generate();
            var lands = layout.Areas.Where(a => a.Theme != null).ToList();
            Assert.Equal(Realm2Themes.Events.Select(t => t.Key).OrderBy(k => k), lands.Select(a => a.Kind).OrderBy(k => k));
            foreach (var land in lands)
            {
                Assert.True(land.Tiles > 4500, $"seed {seed}: {land.Kind} has only {land.Tiles} tiles");
                Assert.True(land.Theme.Quests.Length == land.Lairs.Count, $"seed {seed}: {land.Kind} has {land.Lairs.Count} lairs");
                Assert.Equal(land.Kind == "lost", land.Shrine != null);
                Assert.All(land.Lairs, l => Assert.Same(land, layout.AreaAt(l.X, l.Y)));
                for (var a = 0; a < 16; a++)
                    Assert.Same(land, layout.AreaAt((int)(land.Center.X + Math.Cos(a * Math.PI / 8) * 20), (int)(land.Center.Y + Math.Sin(a * Math.PI / 8) * 20)));
                Assert.Equal((land.Theme.Event, land.Center), land.Events.Single());
            }
            var apart = lands.SelectMany(a => lands.Where(b => b.Index < a.Index).Select(b => Realm2Canvas.Dist(a.Center, b.Center.X, b.Center.Y))).Min();
            _out.WriteLine($"seed {seed}: Godlands left {layout.Godlands.Tiles}, lands {lands.Min(l => l.Tiles)} to {lands.Max(l => l.Tiles)}, {apart:0} apart");
            Assert.True(apart > 84, $"seed {seed}: two lands only {apart:0} apart");

            // and the Godlands are still the Godlands: wide, all but the odd corner in one piece, with
            // nothing else in the belt beyond the midlands
            var (whole, belt) = (0, 0);
            var seen = new bool[layout.Width, layout.Height];
            for (var x0 = 0; x0 < layout.Width; x0++)
                for (var y0 = 0; y0 < layout.Height; y0++)
                {
                    if (layout.AreaAt(x0, y0) is { Theme: null, Kind: Realm2Themes.Godlands } && layout.Along(x0, y0) < 150 + 64)
                        belt++;
                    if (seen[x0, y0] || layout.AreaAt(x0, y0)?.Kind != Realm2Themes.Godlands)
                        continue;
                    var size = 0;
                    var queue = new Queue<(int X, int Y)>();
                    queue.Enqueue((x0, y0));
                    seen[x0, y0] = true;
                    while (queue.Count > 0)
                    {
                        var (x, y) = queue.Dequeue();
                        size++;
                        foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                            if (layout.AreaAt(nx, ny)?.Kind == Realm2Themes.Godlands && !seen[nx, ny])
                            {
                                seen[nx, ny] = true;
                                queue.Enqueue((nx, ny));
                            }
                    }
                    whole = Math.Max(whole, size);
                }
            _out.WriteLine($"seed {seed}: the Godlands' largest piece {whole}, the belt {belt}");
            Assert.True(whole > 90000, $"seed {seed}: only {whole} tiles of the Godlands in one piece");
            Assert.True(belt > 12000, $"seed {seed}: only {belt} tiles of the Godlands before the first land");
            Assert.All(lands, l => Assert.True(layout.Along(l.Center.X, l.Center.Y) > 150 + 64 + 40, $"seed {seed}: {l.Kind} stands in the Godlands' belt"));
        }

        private static bool Walk(XmlData data, ushort id) =>
            data.Tiles.TryGetValue(id, out var d) && !d.NoWalk && d.MaxDamage == 0;

        private static void Picture(XmlData data, Realm2Canvas c, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var f = File.Create(path);
            var head = System.Text.Encoding.ASCII.GetBytes($"P6 {c.W} {c.H} 255\n");
            f.Write(head);
            var px = new byte[c.W * c.H * 3];
            for (var y = 0; y < c.H; y++)
                for (var x = 0; x < c.W; x++)
                {
                    var t = c.Tiles[x, y];
                    var name = data.Tiles.TryGetValue(t.TileId, out var d) ? d.ObjectId : "";
                    var (r, g, b) = Colour(name);
                    if (t.TileObj != null)
                        (r, g, b) = ((byte)(r * 0.55), (byte)(g * 0.55), (byte)(b * 0.55));
                    var i = (y * c.W + x) * 3;
                    px[i] = r;
                    px[i + 1] = g;
                    px[i + 2] = b;
                }
            f.Write(px);
        }

        private static (byte, byte, byte) Colour(string name) => name switch
        {
            "R2 Abyss" => (8, 6, 20),
            "Dark Water" => (22, 52, 120),
            "Shallow Water" => (58, 110, 200),
            "Water" => (40, 90, 180),
            "R2 Pool Water" => (70, 150, 210),
            "Rock" => (128, 128, 128),
            "Snowy Rock" => (215, 220, 230),
            "Bright Grass" => (90, 170, 70),
            "Grass" => (60, 150, 50),
            "R2 Bridge" or "R2 Bridge Rail" => (150, 100, 50),
            _ => Hashed(name),
        };

        private static (byte, byte, byte) Hashed(string name)
        {
            var h = (uint)(name ?? "").Aggregate(17, (a, ch) => a * 31 + ch);
            return ((byte)(80 + h % 150), (byte)(80 + (h / 150) % 150), (byte)(40 + (h / 22500) % 120));
        }
    }
}
