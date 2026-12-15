using System;
using System.Collections.Generic;
using System.Text;
using Shared.terrain.rooms;
using Kind = Shared.terrain.rooms.TombRooms.Kind;
using Piece = Shared.terrain.rooms.TombRooms.Piece;

namespace Shared.terrain
{
    // The Tomb of the Ancients, laid out anew each visit: Exalted Sanctum's TombAncientsMapGenerator
    // (AGPL-3.0, as this repository) over its rooms (rooms/TombRooms.cs). Players arrive in the gods'
    // hall, beside the three statues; from it a trunk of rooms forks into four branches, each ending
    // in a sarcophagus room, with a fifth sarcophagus partway along one of them and, one visit in
    // two, the treasure room at the end of another. 24 rooms, joined by halls ten squares long and
    // two wide, walled in Tomb Wall. What stands in the rooms comes back as Things, for the world to
    // place (they stand between squares, as the rooms were drawn).
    public static class TombLayout
    {
        public const int Size = 256;
        public const int RoomCount = 24, Ends = 4, HallLength = 10, HallWidth = 2;
        public const double TreasureChance = 0.5;
        public const string Wall = "Tomb Wall", WallGround = "Black", HallGround = "Sandstone Tile";
        public const string Sarcophagus = "Active Sarcophagus", TreasureSarcophagus = "Inactive Sarcophagus", Anchor = "Tomb Boss Anchor";
        public const string Cowardice = "Tomb Portal of Cowardice";
        private static readonly string[] Priests = { "Beam Priest", "Beam Priestess" };
        private const int PriestsEach = 4;

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
        }

        public sealed class Summary
        {
            public int Attempts, Rooms, Halls, Sarcophagi, Treasures, SpawnX, SpawnY, BossX, BossY, Deepest;
            public int[] BossBox;
            public int[] TreasureSpot;
            public string Shape;
            public readonly List<string> RoomNames = new List<string>();
            public readonly List<int[]> RoomBoxes = new List<int[]>();
            public readonly List<int[]> SarcophagusSpots = new List<int[]>();
        }

        private sealed class Node
        {
            public Node Parent;
            public readonly List<Node> Kids = new List<Node>();
            public Kind Kind;
            public int Depth;
        }

        private sealed class Room
        {
            public Node Node;
            public Piece Piece;
            public int X, Y;
            public int W => Piece.Width;
            public int H => Piece.Height;
            public int[] Ring => new[] { X - 1, Y - 1, X + W, Y + H };
        }

        private sealed class Hall
        {
            public Room From, To;
            public int X0, Y0, X1, Y1;
            public int[] Box;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hall> Halls = new List<Hall>();
        }

        // `treasure`: force the treasure room in (true) or out (false); null, one visit in two
        public static RoomLayouts.Grid Generate(int seed, out Summary summary, out List<Thing> things, bool? treasure = null)
        {
            for (var attempt = 0; attempt < 4000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var boss = Shape(random, treasure);
                var plan = Lay(random, boss);
                if (plan == null)
                    continue;
                var grid = Paint(plan, random, out summary, out things);
                summary.Attempts = attempt + 1;
                summary.Shape = Write(boss);
                return grid;
            }
            throw new InvalidOperationException($"The Tomb of the Ancients found no layout for seed {seed}.");
        }

        private static Node Add(Node parent, Kind kind)
        {
            var n = new Node { Parent = parent, Kind = kind, Depth = parent == null ? 0 : parent.Depth + 1 };
            parent?.Kids.Add(n);
            return n;
        }

        private static Node Chain(Node from, int rooms)
        {
            for (var i = 0; i < rooms; i++)
                from = Add(from, Kind.Room);
            return from;
        }

        // the tree of rooms: the gods' hall, a trunk, a fork into one, two or three stems, four
        // branches ending in sarcophagi
        private static Node Shape(Random random, bool? forced)
        {
            var boss = Add(null, Kind.Boss);
            var trunk = 2 + random.Next(2);
            var fork = Chain(boss, trunk);
            var arms = random.Next(2) == 0 ? new[] { 1, 3 } : new[] { 2, 2 };
            if (random.Next(2) == 0)
                Array.Reverse(arms);
            var stems = 0;
            var starts = new List<Node>();
            foreach (var ends in arms)
            {
                if (ends == 1)
                {
                    starts.Add(fork);
                    continue;
                }
                var stem = 2 + random.Next(3);
                stems += stem;
                var split = Chain(fork, stem);
                for (var e = 0; e < ends; e++)
                    starts.Add(split);
            }
            var lengths = new int[Ends];
            for (var e = 0; e < Ends; e++)
                lengths[e] = 1;
            for (var left = RoomCount - 1 - trunk - stems - Ends; left > 0; left--)
                lengths[random.Next(Ends)]++;
            var branches = new List<List<Node>>();
            for (var e = 0; e < Ends; e++)
            {
                var run = new List<Node>();
                var at = starts[e];
                for (var i = 0; i < lengths[e]; i++)
                    run.Add(at = Add(at, Kind.Room));
                at.Kind = Kind.Sarcophagus;
                branches.Add(run);
            }
            var longer = branches.FindAll(b => b.Count >= 2);
            var mid = longer[random.Next(longer.Count)];
            mid[random.Next(mid.Count - 1)].Kind = Kind.Sarcophagus;
            if (forced ?? random.NextDouble() < TreasureChance)
            {
                var end = branches[random.Next(Ends)];
                end[end.Count - 1].Kind = Kind.Treasure;
            }
            return boss;
        }

        private static string Write(Node n)
        {
            var sb = new StringBuilder();
            while (true)
            {
                sb.Append(n.Kind.ToString()[0]);
                if (n.Kids.Count != 1)
                    break;
                n = n.Kids[0];
            }
            if (n.Kids.Count > 1)
            {
                sb.Append(" [");
                for (var i = 0; i < n.Kids.Count; i++)
                {
                    if (i > 0)
                        sb.Append(" | ");
                    sb.Append(Write(n.Kids[i]));
                }
                sb.Append(']');
            }
            return sb.ToString();
        }

        private static Plan Lay(Random random, Node boss)
        {
            var plan = new Plan();
            var pools = new Dictionary<Kind, List<Piece>>();
            foreach (Kind k in Enum.GetValues(typeof(Kind)))
                pools[k] = new List<Piece>();
            foreach (var p in TombRooms.All)
                pools[p.Kind].Add(p);
            var bp = pools[Kind.Boss][random.Next(pools[Kind.Boss].Count)];
            var bossRoom = new Room { Node = boss, Piece = bp, X = 1 + random.Next(Size - 1 - bp.Width), Y = 1 + random.Next(Size - 1 - bp.Height) };
            plan.Rooms.Add(bossRoom);
            var placed = new Dictionary<Node, Room> { { boss, bossRoom } };
            var queue = new Queue<Node>(boss.Kids);
            while (queue.Count > 0)
            {
                var n = queue.Dequeue();
                var room = Grow(plan, random, placed[n.Parent], n, pools[n.Kind]);
                if (room == null)
                    return null;
                placed[n] = room;
                pools[n.Kind].Remove(room.Piece);
                foreach (var k in n.Kids)
                    queue.Enqueue(k);
            }
            return plan;
        }

        private static readonly char[] SideList = { 'N', 'S', 'W', 'E' };

        private static bool Floor(char c) => TombRooms.Letters.IndexOf(c) >= 0;

        private static bool Open(Piece p, char side, int a)
        {
            var n = side == 'N' || side == 'S' ? p.Width : p.Height;
            if (a < 0 || a + 1 >= n)
                return false;
            for (var k = 0; k < HallWidth; k++)
            {
                var c = side == 'N' ? p.Rows[0][a + k] : side == 'S' ? p.Rows[p.Height - 1][a + k]
                    : side == 'W' ? p.Rows[a + k][0] : p.Rows[a + k][p.Width - 1];
                if (!Floor(c))
                    return false;
            }
            return true;
        }

        private static char Opposite(char s) => s == 'N' ? 'S' : s == 'S' ? 'N' : s == 'W' ? 'E' : 'W';

        private static Room Grow(Plan plan, Random random, Room from, Node node, List<Piece> pool)
        {
            if (pool.Count == 0)
                return null;
            for (var tries = 0; tries < 80; tries++)
            {
                var piece = pool[random.Next(pool.Count)];
                var side = SideList[random.Next(4)];
                var down = side == 'N' || side == 'S';
                int a = random.Next((down ? from.W : from.H) - 1), b = random.Next((down ? piece.Width : piece.Height) - 1);
                if (!Open(from.Piece, side, a) || !Open(piece, Opposite(side), b))
                    continue;
                var room = new Room { Node = node, Piece = piece };
                var hall = new Hall { From = from, To = room };
                if (side == 'E')
                {
                    room.X = from.X + from.W + HallLength; room.Y = from.Y + a - b;
                    hall.X0 = from.X + from.W; hall.X1 = room.X - 1; hall.Y0 = from.Y + a; hall.Y1 = hall.Y0 + 1;
                }
                else if (side == 'W')
                {
                    room.X = from.X - HallLength - piece.Width; room.Y = from.Y + a - b;
                    hall.X0 = room.X + piece.Width; hall.X1 = from.X - 1; hall.Y0 = from.Y + a; hall.Y1 = hall.Y0 + 1;
                }
                else if (side == 'S')
                {
                    room.Y = from.Y + from.H + HallLength; room.X = from.X + a - b;
                    hall.Y0 = from.Y + from.H; hall.Y1 = room.Y - 1; hall.X0 = from.X + a; hall.X1 = hall.X0 + 1;
                }
                else
                {
                    room.Y = from.Y - HallLength - piece.Height; room.X = from.X + a - b;
                    hall.Y0 = room.Y + piece.Height; hall.Y1 = from.Y - 1; hall.X0 = from.X + a; hall.X1 = hall.X0 + 1;
                }
                hall.Box = down ? new[] { hall.X0 - 1, hall.Y0 + 1, hall.X1 + 1, hall.Y1 - 1 } : new[] { hall.X0 + 1, hall.Y0 - 1, hall.X1 - 1, hall.Y1 + 1 };
                var ring = room.Ring;
                if (ring[0] < 0 || ring[1] < 0 || ring[2] >= Size || ring[3] >= Size)
                    continue;
                if (!Free(plan, ring, hall.Box))
                    continue;
                plan.Rooms.Add(room);
                plan.Halls.Add(hall);
                return room;
            }
            return null;
        }

        private static bool Overlap(int[] a, int[] b) => a[0] <= b[2] && b[0] <= a[2] && a[1] <= b[3] && b[1] <= a[3];

        private static bool Free(Plan plan, int[] ring, int[] hall)
        {
            if (Overlap(ring, hall))
                return false;
            foreach (var r in plan.Rooms)
            {
                var o = r.Ring;
                if (Overlap(ring, o) || Overlap(hall, o))
                    return false;
            }
            foreach (var h in plan.Halls)
                if (Overlap(ring, h.Box) || Overlap(hall, h.Box))
                    return false;
            return true;
        }

        private static RoomLayouts.Grid Paint(Plan plan, Random random, out Summary summary, out List<Thing> things)
        {
            var g = new RoomLayouts.Grid(Size, Size);
            var s = summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Halls.Count };
            things = new List<Thing>();
            // a sarcophagus room drawn with fewer than its eight priests takes them from a whole one
            var whole = new List<Piece>();
            foreach (var p in TombRooms.All)
                if (p.Kind == Kind.Sarcophagus && PriestCount(p) == Priests.Length * PriestsEach)
                    whole.Add(p);
            foreach (var r in plan.Rooms)
            {
                for (var y = 0; y < r.H; y++)
                    for (var x = 0; x < r.W; x++)
                    {
                        var c = r.Piece.Rows[y][x];
                        var k = TombRooms.Letters.IndexOf(c);
                        if (k >= 0)
                            g.Ground[r.X + x, r.Y + y] = TombRooms.Grounds[k];
                        else if (c == '#')
                        {
                            g.Ground[r.X + x, r.Y + y] = WallGround;
                            g.Object[r.X + x, r.Y + y] = Wall;
                        }
                    }
                s.RoomNames.Add(r.Piece.Name);
                s.RoomBoxes.Add(new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 });
                s.Deepest = Math.Max(s.Deepest, r.Node.Depth);
                var mine = new List<TombRooms.Thing>(r.Piece.Things);
                if (r.Piece.Kind == Kind.Sarcophagus && PriestCount(r.Piece) < Priests.Length * PriestsEach)
                {
                    var mid = Find(r.Piece, Sarcophagus);
                    var src = whole[random.Next(whole.Count)];
                    var srcMid = Find(src, Sarcophagus);
                    mine.RemoveAll(t => Array.IndexOf(Priests, t.Name) >= 0);
                    foreach (var t in src.Things)
                        if (Array.IndexOf(Priests, t.Name) >= 0)
                            mine.Add(new TombRooms.Thing { Name = t.Name, X = mid.X + t.X - srcMid.X, Y = mid.Y + t.Y - srcMid.Y });
                }
                foreach (var t in mine)
                {
                    double x = r.X + t.X, y = r.Y + t.Y;
                    things.Add(new Thing { Name = t.Name, X = x, Y = y });
                    if (t.Name == Sarcophagus)
                    {
                        s.Sarcophagi++;
                        s.SarcophagusSpots.Add(new[] { (int)x, (int)y });
                    }
                    else if (t.Name == TreasureSarcophagus)
                    {
                        s.Treasures++;
                        s.TreasureSpot = new[] { (int)x, (int)y };
                    }
                    else if (t.Name == Anchor)
                    {
                        s.BossX = (int)x;
                        s.BossY = (int)y;
                    }
                }
                if (r.Piece.Kind == Kind.Boss)
                {
                    s.BossBox = new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 };
                    s.SpawnX = r.X + r.Piece.SpawnX;
                    s.SpawnY = r.Y + r.Piece.SpawnY;
                }
            }
            foreach (var h in plan.Halls)
                for (var y = h.Y0; y <= h.Y1; y++)
                    for (var x = h.X0; x <= h.X1; x++)
                    {
                        g.Ground[x, y] = HallGround;
                        g.Object[x, y] = null;
                    }
            // walls round every open square
            var add = new List<(int, int)>();
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    if (g.Ground[x, y] != null)
                        continue;
                    var near = false;
                    for (var dy = -1; dy <= 1 && !near; dy++)
                        for (var dx = -1; dx <= 1 && !near; dx++)
                            if (g.In(x + dx, y + dy))
                                near = g.Ground[x + dx, y + dy] != null && g.Object[x + dx, y + dy] == null;
                    if (near)
                        add.Add((x, y));
                }
            foreach (var (x, y) in add)
            {
                g.Ground[x, y] = WallGround;
                g.Object[x, y] = Wall;
            }
            g.Spawn.Add((s.SpawnX, s.SpawnY));
            return g;
        }

        private static int PriestCount(Piece p)
        {
            var n = 0;
            foreach (var t in p.Things)
                if (Array.IndexOf(Priests, t.Name) >= 0)
                    n++;
            return n;
        }

        private static TombRooms.Thing Find(Piece p, string name)
        {
            foreach (var t in p.Things)
                if (t.Name == name)
                    return t;
            return null;
        }
    }
}
