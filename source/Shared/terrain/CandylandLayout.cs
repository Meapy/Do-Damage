using Shared.terrain.rooms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.terrain
{
    // The Candyland Hunting Grounds, laid out anew each visit as Exalted Sanctum's
    // CandylandMapGenerator does (AGPL-3.0, as this repository): glades of candy grass
    // (CandylandRooms) joined door to door. A side glade (Lobe, Big or End) off the spawn's south
    // door; from its east door a chain of the Pond, the Wafer and the Small glade, in an order of
    // their own, to the Hub; off the Hub the Boss glade, where the bosses come, and another side
    // glade, and a third beyond the Boss glade. Each glade may be turned and mirrored. Round them
    // a ring of peppermint trees and a forest of big ones. The world (CandylandWorld) fills the
    // glades' spots with monsters and calls the bosses to the Boss glade's.
    public static class CandylandLayout
    {
        public const int Width = 256, Height = 256;
        public const int Gap = 3;
        public const int Edge = 16;
        public const double TreeChance = 4501 / 7476.0;
        public const int TreeReach = 20;
        public const string Ring = "Candy Grass Dark", Forest = "Candy Grass Dark 2", Water = "Candy Water",
            RingTree = "Candy Peppermint Tree", ForestTree = "Candy Peppermint Tree Big", Cowardice = "Portal of Cowardice";
        // objects players walk over
        public static readonly string[] Flat = { "Candy Ground Flowers", "Candy Happy Flower 1", "Candy Happy Flower 2" };

        public enum Kind { Spawn, Plain, Boss }

        public sealed class Room
        {
            public Kind Kind;
            public string Prefab;
            public readonly List<(int x, int y)> Tiles = new List<(int, int)>();
            public readonly List<(int x, int y)> Spots = new List<(int, int)>();
            public readonly List<(float x, float y)> Butterflies = new List<(float, float)>();
            public readonly HashSet<(int, int)> Floor = new HashSet<(int, int)>();
            public int X, Y;
            public bool Pond, Wafer;

            public bool Inside(int x, int y) => Floor.Contains((x, y));
        }

        public sealed class Summary
        {
            public readonly List<Room> Rooms = new List<Room>();
            public int SpawnX, SpawnY, BossX, BossY;
            public int Attempt;
            public bool Fallback;
            // floor a monster may stand on: no water, nothing but flowers on it
            public bool[,] Open;
        }

        private sealed class Piece
        {
            public CandyPrefab P;
            public int Turn;
            public bool Mirror;

            public (int x, int y) Map(int x, int y)
            {
                int w = P.Width, h = P.Height;
                if (Mirror)
                    x = w - 1 - x;
                for (var i = 0; i < Turn; i++)
                {
                    int nx = h - 1 - y, ny = x;
                    x = nx;
                    y = ny;
                    (w, h) = (h, w);
                }
                return (x, y);
            }

            public string Side(string s)
            {
                if (Mirror && (s == "E" || s == "W"))
                    s = s == "E" ? "W" : "E";
                const string order = "NESW";
                return order[(order.IndexOf(s) + Turn) % 4].ToString();
            }
        }

        private sealed class Door
        {
            public string Side;
            public double X, Y;
        }

        private sealed class Placed
        {
            public Piece Piece;
            public int X0, Y0;
            public readonly List<Door> Doors = new List<Door>();
            public readonly HashSet<(int, int)> Floor = new HashSet<(int, int)>();
            public readonly HashSet<Door> Used = new HashSet<Door>();
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 60; attempt++)
            {
                var placed = Lay(new Random(seed + attempt * 7919), false);
                if (placed == null)
                    continue;
                summary = new Summary { Attempt = attempt };
                return Paint(new Random(seed), placed, summary);
            }
            // every glade where it was drawn: one fixed layout
            summary = new Summary { Fallback = true };
            return Paint(new Random(seed), Lay(new Random(seed), true), summary);
        }

        private static List<Placed> Lay(Random random, bool walk)
        {
            var placed = new List<Placed>();
            var spawn = Put(new Piece { P = CandylandRooms.Spawn }, CandylandRooms.Spawn.CaptureX, CandylandRooms.Spawn.CaptureY);
            placed.Add(spawn);
            if (walk)
            {
                foreach (var p in CandylandRooms.All)
                    if (p != CandylandRooms.Spawn)
                        placed.Add(Put(new Piece { P = p }, p.CaptureX, p.CaptureY));
                return placed;
            }
            var chain = Shuffle(random, new[] { CandylandRooms.Pond, CandylandRooms.Wafer, CandylandRooms.Small });
            var leaves = Shuffle(random, new[] { CandylandRooms.Lobe, CandylandRooms.Big, CandylandRooms.End });
            var at = spawn;
            var from = spawn.Doors.First(d => d.Side == "E");
            if (Attach(random, placed, spawn, spawn.Doors.First(d => d.Side == "S"), leaves[0]) == null)
                return null;
            foreach (var p in chain)
            {
                var next = Attach(random, placed, at, from, p);
                if (next == null)
                    return null;
                var free = next.Doors.Where(d => !next.Used.Contains(d)).ToList();
                if (free.Count == 0)
                    return null;
                from = free[random.Next(free.Count)];
                at = next;
            }
            var hub = Attach(random, placed, at, from, CandylandRooms.Hub);
            if (hub == null)
                return null;
            var open = Shuffle(random, hub.Doors.Where(d => !hub.Used.Contains(d)).ToArray());
            if (open.Length < 2)
                return null;
            var boss = Attach(random, placed, hub, open[0], CandylandRooms.Boss);
            if (boss == null || Attach(random, placed, hub, open[1], leaves[1]) == null)
                return null;
            var beyond = boss.Doors.Where(d => !boss.Used.Contains(d)).ToList();
            if (beyond.Count == 0 || Attach(random, placed, boss, beyond[0], leaves[2]) == null)
                return null;
            return placed;
        }

        private static T[] Shuffle<T>(Random random, T[] items)
        {
            var a = items.ToArray();
            for (var i = a.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (a[i], a[j]) = (a[j], a[i]);
            }
            return a;
        }

        private static Placed Put(Piece piece, int x0, int y0)
        {
            var pl = new Placed { Piece = piece, X0 = x0, Y0 = y0 };
            var p = piece.P;
            for (var y = 0; y < p.Height; y++)
                for (var x = 0; x < p.Width; x++)
                    if (p.Floor(x, y))
                    {
                        var (ox, oy) = piece.Map(x, y);
                        pl.Floor.Add((x0 + ox, y0 + oy));
                    }
            foreach (var d in p.Doors)
            {
                var f = d.Split(',');
                var (ax, ay) = piece.Map(int.Parse(f[1]), int.Parse(f[2]));
                var (bx, by) = piece.Map(int.Parse(f[3]), int.Parse(f[4]));
                pl.Doors.Add(new Door { Side = piece.Side(f[0]), X = x0 + (ax + bx) / 2.0, Y = y0 + (ay + by) / 2.0 });
            }
            return pl;
        }

        private static Placed Attach(Random random, List<Placed> placed, Placed at, Door open, CandyPrefab p)
        {
            var want = Opposite(open.Side);
            var options = new List<Placed>();
            for (var turn = 0; turn < 4; turn++)
                foreach (var mirror in new[] { false, true })
                {
                    var piece = new Piece { P = p, Turn = turn, Mirror = mirror };
                    var trial = Put(piece, 0, 0);
                    foreach (var d in trial.Doors.Where(d => d.Side == want))
                    {
                        int dx = open.Side == "E" ? 1 : open.Side == "W" ? -1 : 0, dy = open.Side == "S" ? 1 : open.Side == "N" ? -1 : 0;
                        int x0 = (int)Math.Round(open.X + dx - d.X), y0 = (int)Math.Round(open.Y + dy - d.Y);
                        var pl = Put(piece, x0, y0);
                        if (Fits(pl, placed, at, open))
                            options.Add(pl);
                    }
                }
            if (options.Count == 0)
                return null;
            var chosen = options[random.Next(options.Count)];
            at.Used.Add(open);
            chosen.Used.Add(chosen.Doors.OrderBy(d => Math.Abs(d.X - open.X) + Math.Abs(d.Y - open.Y)).First());
            placed.Add(chosen);
            return chosen;
        }

        private static string Opposite(string s) => s == "N" ? "S" : s == "S" ? "N" : s == "E" ? "W" : "E";

        // inside the map's edge, and a gap of trees from every other glade but where it joins
        private static bool Fits(Placed pl, List<Placed> placed, Placed at, Door open)
        {
            foreach (var (x, y) in pl.Floor)
            {
                if (x < Edge || y < Edge || x >= Width - Edge || y >= Height - Edge)
                    return false;
                var nearJoin = Math.Abs(x - open.X) <= Gap + 4 && Math.Abs(y - open.Y) <= Gap + 4;
                foreach (var o in placed)
                {
                    if (o == at && nearJoin)
                        continue;
                    for (var j = -Gap; j <= Gap; j++)
                        for (var i = -Gap; i <= Gap; i++)
                            if (o.Floor.Contains((x + i, y + j)))
                                return false;
                }
            }
            return true;
        }

        private static RoomLayouts.Grid Paint(Random random, List<Placed> placed, Summary s)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            var floor = new bool[Width, Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    g.Ground[x, y] = Forest;

            foreach (var pl in placed)
            {
                var p = pl.Piece.P;
                var room = new Room
                {
                    Prefab = p.Name,
                    Kind = p == CandylandRooms.Spawn ? Kind.Spawn : p == CandylandRooms.Boss ? Kind.Boss : Kind.Plain
                };
                for (var y = 0; y < p.Height; y++)
                    for (var x = 0; x < p.Width; x++)
                    {
                        if (!p.Floor(x, y))
                            continue;
                        var (ox, oy) = pl.Piece.Map(x, y);
                        int wx = pl.X0 + ox, wy = pl.Y0 + oy;
                        if (floor[wx, wy])
                            continue;
                        var cell = p.Cell(x, y).Split('|');
                        floor[wx, wy] = true;
                        g.Ground[wx, wy] = cell[0];
                        if (cell[1].Length > 0)
                            g.Object[wx, wy] = cell[1];
                        if (cell[0] == Water)
                            room.Pond = true;
                        if (cell[0] == "Candy Grahm Cracker")
                            room.Wafer = true;
                        room.Tiles.Add((wx, wy));
                        room.Floor.Add((wx, wy));
                    }
                foreach (var sp in p.Spots)
                {
                    var f = sp.Split(',');
                    var (ox, oy) = pl.Piece.Map(int.Parse(f[0]), int.Parse(f[1]));
                    room.Spots.Add((pl.X0 + ox, pl.Y0 + oy));
                }
                foreach (var b in p.Butterflies)
                {
                    var (bx, by) = Prefab.Point(b);
                    var (ox, oy) = pl.Piece.Map((int)bx, (int)by);
                    room.Butterflies.Add((pl.X0 + ox + 0.5f, pl.Y0 + oy + 0.5f));
                }
                if (p.SpotX >= 0)
                {
                    var (ox, oy) = pl.Piece.Map(p.SpotX, p.SpotY);
                    if (room.Kind == Kind.Spawn)
                        (s.SpawnX, s.SpawnY) = (pl.X0 + ox, pl.Y0 + oy);
                    else
                        (s.BossX, s.BossY) = (pl.X0 + ox, pl.Y0 + oy);
                }
                room.X = (int)Math.Round(room.Tiles.Average(t => t.x));
                room.Y = (int)Math.Round(room.Tiles.Average(t => t.y));
                s.Rooms.Add(room);
            }

            // the trees: a ring of peppermint round the glades, and a forest beyond
            var near = new int[Width, Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    near[x, y] = floor[x, y] ? 0 : int.MaxValue;
            Distances(near);
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (floor[x, y])
                        continue;
                    if (near[x, y] == 1)
                    {
                        g.Ground[x, y] = Ring;
                        g.Object[x, y] = RingTree;
                    }
                    else if (near[x, y] <= TreeReach && random.NextDouble() < TreeChance)
                        g.Object[x, y] = ForestTree;
                }

            s.Open = new bool[Width, Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    s.Open[x, y] = floor[x, y] && g.Ground[x, y] != Water && (g.Object[x, y] == null || Array.IndexOf(Flat, g.Object[x, y]) >= 0);
            g.Spawn.Add((s.SpawnX, s.SpawnY));
            // the way out until the Cupcake comes, which takes its place
            g.Object[s.SpawnX, s.SpawnY] = Cowardice;
            return g;
        }

        // each square's distance (in king's moves) to the nearest glade, in two sweeps
        private static void Distances(int[,] d)
        {
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    for (var j = -1; j <= 0; j++)
                        for (var i = -1; i <= 1; i++)
                        {
                            if (j == 0 && i >= 0)
                                continue;
                            int nx = x + i, ny = y + j;
                            if (nx >= 0 && ny >= 0 && nx < Width && d[nx, ny] != int.MaxValue)
                                d[x, y] = Math.Min(d[x, y], d[nx, ny] + 1);
                        }
            for (var y = Height - 1; y >= 0; y--)
                for (var x = Width - 1; x >= 0; x--)
                    for (var j = 0; j <= 1; j++)
                        for (var i = -1; i <= 1; i++)
                        {
                            if (j == 0 && i <= 0)
                                continue;
                            int nx = x + i, ny = y + j;
                            if (nx >= 0 && nx < Width && ny < Height && d[nx, ny] != int.MaxValue)
                                d[x, y] = Math.Min(d[x, y], d[nx, ny] + 1);
                        }
        }
    }
}
