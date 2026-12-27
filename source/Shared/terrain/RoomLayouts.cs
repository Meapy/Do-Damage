using NLog;
using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.terrain
{
    // Dungeons laid out room by room from their own rooms (<RandomLayout generator="Manor">), as
    // Exalted Sanctum builds them, rather than cut from a hand-made map (DungeonGenerator): the
    // Manor of the Immortals (ManorLayout), Davy Jones' Locker (LockerLayout) and the Forbidden
    // Jungle (JungleLayout). With elder="1" every ground, wall and monster with an Elder version takes
    // it, and braziers light the rooms, as tools/make_elder.py does for the Elder dungeons' maps.
    public static class RoomLayouts
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // a layout being drawn: each square's ground and object by name (null for none), and the spawn
        public sealed class Grid
        {
            public readonly int W, H;
            public readonly string[,] Ground, Object;
            public readonly List<(int x, int y)> Spawn = new List<(int, int)>();

            public Grid(int w, int h)
            {
                W = w;
                H = h;
                Ground = new string[w, h];
                Object = new string[w, h];
            }

            public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        }

        public static bool Known(string generator) => generator is "Manor" or "Locker" or "Jungle";

        // a new map for the world, in the converted maps' format, or null to use the fixed map
        public static byte[] Generate(XmlData data, RandomLayoutDesc desc, Random rand)
        {
            try
            {
                var tiles = Tiles(data, desc.Generator, desc.Elder, rand.Next());
                return tiles == null ? null : WorldMapExporter.Export(tiles);
            }
            catch (Exception e)
            {
                Log.Error(e, "Generated layout '{0}' failed; using the fixed map.", desc.Generator);
                return null;
            }
        }

        public static TerrainTile[,] Tiles(XmlData data, string generator, bool elder, int seed)
        {
            var grid = generator switch
            {
                "Manor" => ManorLayout.Generate(seed),
                "Locker" => LockerLayout.Generate(seed),
                "Jungle" => JungleLayout.Generate(seed),
                _ => null
            };
            if (grid == null)
            {
                Log.Warn("Generated layout '{0}': no layout from seed {1}.", generator, seed);
                return null;
            }
            if (elder)
                ToElder(data, grid);
            return ToTiles(data, grid);
        }

        // the squares in use, with a margin of empty ones round them (or, with crop false, the
        // whole grid, so its squares keep their places: the Candyland's world needs them)
        public static TerrainTile[,] ToTiles(XmlData data, Grid g, bool crop = true) => ToTiles(data, g, out _, out _, crop);

        // the same, saying where the grid's (0, 0) went: a square (x, y) of the grid is (x - dx, y - dy)
        public static TerrainTile[,] ToTiles(XmlData data, Grid g, out int dx, out int dy, bool crop = true)
        {
            int x0 = g.W, y0 = g.H, x1 = -1, y1 = -1;
            for (var x = 0; x < g.W; x++)
                for (var y = 0; y < g.H; y++)
                    if (g.Ground[x, y] != null || g.Object[x, y] != null)
                    {
                        x0 = Math.Min(x0, x);
                        y0 = Math.Min(y0, y);
                        x1 = Math.Max(x1, x);
                        y1 = Math.Max(y1, y);
                    }
            var margin = 4;
            if (!crop)
                (x0, y0, x1, y1, margin) = (0, 0, g.W - 1, g.H - 1, 0);
            var w = x1 - x0 + 1 + 2 * margin;
            var h = y1 - y0 + 1 + 2 * margin;
            dx = x0 - margin;
            dy = y0 - margin;
            var spawn = new HashSet<(int, int)>(g.Spawn);
            var missing = new HashSet<string>();
            var tiles = new TerrainTile[w, h];
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                {
                    int gx = x + x0 - margin, gy = y + y0 - margin;
                    var tile = new TerrainTile { TileId = 0xff, TileObj = "", Name = "", Terrain = TerrainType.None, Region = TileRegion.None };
                    if (g.In(gx, gy))
                    {
                        var ground = g.Ground[gx, gy];
                        if (ground != null)
                        {
                            if (data.IdToTileType.TryGetValue(ground, out var type))
                                tile.TileId = type;
                            else
                                missing.Add(ground);
                        }
                        var obj = g.Object[gx, gy];
                        if (obj != null)
                        {
                            if (data.IdToObjectType.ContainsKey(obj))
                                tile.TileObj = obj;
                            else
                                missing.Add(obj);
                        }
                        if (spawn.Contains((gx, gy)))
                            tile.Region = TileRegion.Spawn;
                    }
                    tiles[x, y] = tile;
                }
            if (missing.Count > 0)
                Log.Warn("Generated layout: no XML for {0}.", string.Join(", ", missing));
            return tiles;
        }

        // ---- the Elder versions -----------------------------------------------------------------

        private const string Brazier = "Elder Brazier";
        private const int BrazierSpacing = 9;
        private static readonly double[] LightReach = { 10, 8.5, 7, 5.5, 4, 2.5 };

        // lamp: what lights the rooms, where a brazier would be out of place; dark: grounds no lamp stands
        // in (the Mad Lab's vats; make_elder.py gives those no lit copies either)
        public static void ToElder(XmlData data, Grid g, string lamp = Brazier, Func<string, bool> dark = null)
        {
            for (var x = 0; x < g.W; x++)
                for (var y = 0; y < g.H; y++)
                {
                    var ground = g.Ground[x, y];
                    if (ground != null && data.IdToTileType.ContainsKey("Elder " + ground))
                        g.Ground[x, y] = "Elder " + ground;
                    var obj = g.Object[x, y];
                    if (obj != null && data.IdToObjectType.ContainsKey("Elder " + obj))
                        g.Object[x, y] = "Elder " + obj;
                }
            if (data.IdToObjectType.ContainsKey(lamp))
                PlaceBraziers(data, g, lamp, dark);
        }

        private static bool IsWall(XmlData data, string obj) =>
            obj != null && data.IdToObjectType.TryGetValue(obj, out var type) && data.ObjectDescs.TryGetValue(type, out var od)
            && od.Class is "Wall" or "ConnectedWall" or "CaveWall" || JungleLayout.IsThicket(obj);

        // a brazier by the walls of every room (in its corners first, then along its walls), lighting
        // the floor round it (tools/make_elder.py, place_braziers)
        private static void PlaceBraziers(XmlData data, Grid g, string lamp, Func<string, bool> dark)
        {
            var spawn = new HashSet<(int, int)>(g.Spawn);
            bool Wall(int x, int y) => g.In(x, y) && IsWall(data, g.Object[x, y]);
            bool WallRun(int x, int y) => Wall(x, y) && (Wall(x + 1, y) || Wall(x - 1, y) || Wall(x, y + 1) || Wall(x, y - 1));
            bool Floor(int x, int y) => g.In(x, y) && g.Ground[x, y] != null && g.Ground[x, y] != "Space" && g.Object[x, y] == null
                && !spawn.Contains((x, y)) && !(data.IdToTileType.TryGetValue(g.Ground[x, y], out var t) && data.Tiles.TryGetValue(t, out var td) && td.NoWalk);

            var cands = new List<(int rank, int y, int x)>();
            for (var y = 0; y < g.H; y++)
                for (var x = 0; x < g.W; x++)
                {
                    if (!Floor(x, y) || JungleLayout.IsForest(g.Ground[x, y]) || (dark != null && dark(g.Ground[x, y])))
                        continue;
                    bool n = WallRun(x, y - 1), s = WallRun(x, y + 1), e = WallRun(x + 1, y), w = WallRun(x - 1, y);
                    var sides = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);
                    if (sides == 0 || (n && s) || (e && w))
                        continue;
                    var around = 0;
                    for (var i = -1; i <= 1; i++)
                        for (var k = -1; k <= 1; k++)
                            if (Floor(x + i, y + k))
                                around++;
                    if (around < 4)
                        continue;
                    cands.Add((sides == 2 ? 0 : 1, y, x));
                }
            var placed = new List<(int x, int y)>();
            foreach (var (_, y, x) in cands.OrderBy(c => c.rank).ThenBy(c => c.y).ThenBy(c => c.x))
                if (placed.All(p => Math.Max(Math.Abs(x - p.x), Math.Abs(y - p.y)) >= BrazierSpacing))
                    placed.Add((x, y));
            foreach (var (x, y) in placed)
                g.Object[x, y] = lamp;

            bool Clear(int x, int y) => g.In(x, y) && g.Ground[x, y] != null && g.Ground[x, y] != "Space" && !IsWall(data, g.Object[x, y]);
            bool Sees(int ax, int ay, int bx, int by)
            {
                var n = Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay));
                for (var k = 1; k < n; k++)
                    if (!Clear((int)Math.Round(ax + (bx - ax) * (double)k / n, MidpointRounding.ToEven),
                            (int)Math.Round(ay + (by - ay) * (double)k / n, MidpointRounding.ToEven)))
                        return false;
                return true;
            }
            var light = new Dictionary<(int, int), int>();
            var reach = (int)Math.Ceiling(LightReach.Max());
            foreach (var (bx, by) in placed)
                for (var y = by - reach; y <= by + reach; y++)
                    for (var x = bx - reach; x <= bx + reach; x++)
                    {
                        if (!g.In(x, y) || g.Ground[x, y] == null)
                            continue;
                        var d = Math.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by));
                        var level = LightReach.Count(r => d <= r);
                        if (level == 0 || (light.TryGetValue((x, y), out var had) && had >= level)
                            || !data.IdToTileType.ContainsKey(g.Ground[x, y] + " Lit 1") || IsWall(data, g.Object[x, y]) || !Sees(bx, by, x, y))
                            continue;
                        light[(x, y)] = level;
                    }
            foreach (var ((x, y), level) in light)
                g.Ground[x, y] = g.Ground[x, y] + " Lit " + level;
        }

        // ---- shared by the generators -----------------------------------------------------------

        public static void Shuffle<T>(Random random, IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
