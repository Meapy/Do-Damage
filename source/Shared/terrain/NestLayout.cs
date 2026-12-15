using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Nest, laid out anew each visit: Exalted Sanctum's TheNestMapGenerator (AGPL-3.0, as this
    // repository) over the game's own rooms (rooms/NestRooms.cs). From the spawn room, five rooms
    // north or south to the Killer Bee Queen's chamber, which is entered from its east; three
    // branches two rooms deep, one off the spawn and two off the way, one of them ending in the
    // Beekeeper's laboratory. Rooms join door to door by halls seven wide and eleven long; the two
    // out of the spawn are sealed by a row of breakable walls. Killer Bees and the like wait in the
    // halls. NestWorld opens the seals, the laboratory and the Queen's flood.
    public static class NestLayout
    {
        public const int Width = 256, Height = 256;
        public const int WayRooms = 5;
        public const string HallFloor = "EH Fake Floor", DarkFloor = "EH Left Dark Floor", Floor = "EH Floor";
        public const string SealFloor = "EH Secret Floor", Seal = "EH Destructible Wall", SealEnd = "EH Fake Wall";
        public const string Boss = "EH King Bee", Portal = "Portal of Cowardice", Keeper = "EH Beekeeper";
        public const string LabSeal = "EH Fake Destructible Wall", RingFloor = "EH Fake Partial Floor", LabFloor = "EH S Floor";
        private const int Branches = 3, BranchDepth = 2;
        public const int NeckColumns = 6, HardColumns = 14;

        public sealed class Summary
        {
            public int Rooms, Halls, Enemies, Attempt;
            public int SpawnX, SpawnY, BossX, BossY, KeeperX = -1, KeeperY = -1;
            public string WayOut;
            public readonly List<int> BranchDepths = new List<int>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly List<(int x, int y)> RoomSpots = new List<(int, int)>();
            public readonly List<(int x, int y)> LabSeals = new List<(int, int)>();
            public readonly List<(int x, int y)> SpawnSeals = new List<(int, int)>();
            public readonly List<List<(int x, int y)>> SealRows = new List<List<(int, int)>>(), SealEnds = new List<List<(int, int)>>();
            public readonly List<(int x, int y)> LabMouth = new List<(int, int)>();
            public readonly List<(int x, int y)> BossRing = new List<(int, int)>();
            public readonly List<(int x, int y)> Hives = new List<(int, int)>();
            public readonly List<string> HiveNames = new List<string>();
            public readonly List<(int x, int y)> Bridge = new List<(int, int)>();
            public int[] BossBox, LabBox;
            public int BridgeLane, Ways;
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public NestRooms.Piece Piece;
            public NestRooms.Copy Copy;
            public int X, Y;
            public readonly List<string> Open = new List<string>();
            public int FloorX0 => X + NestRooms.Margin;
            public int FloorY0 => Y + NestRooms.Margin;
            public int FloorX1 => X + Piece.Width - NestRooms.Margin - 1;
            public int FloorY1 => Y + Piece.Height - NestRooms.Margin - 1;
        }

        private sealed class Hall
        {
            public Room From, To;
            public char Side;
            public int Lane, Start, End;
            public bool Sealed;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hall> Halls = new List<Hall>();
            public Room Spawn, BossRoom, Lab;
            public readonly List<Room> Way = new List<Room>();
            public readonly List<int> Depths = new List<int>();
            public char WayOut;
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 500; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var plan = Lay(random);
                if (plan == null)
                    continue;
                var grid = Paint(plan, random, out summary);
                summary.Attempt = attempt;
                return grid;
            }
            throw new InvalidOperationException($"The Nest found no layout for seed {seed}.");
        }

        private static NestRooms.Piece[] Of(NestRooms.Kind kind) => Array.FindAll(NestRooms.All, p => p.Kind == kind);

        private static char Opposite(char side) => side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';

        private static int Offset(string slot) => int.Parse(slot.Substring(1));
        private static int FloorW(NestRooms.Piece p) => p.Width - 2 * NestRooms.Margin;
        private static int FloorH(NestRooms.Piece p) => p.Height - 2 * NestRooms.Margin;

        private static List<string> Free(Room r) => new List<string>(Array.FindAll(r.Piece.Doors, d => !r.Open.Contains(d)));

        private static Plan Lay(Random random)
        {
            var plan = new Plan();
            var spawnPiece = Of(NestRooms.Kind.Spawn)[0];
            var spawnCopy = spawnPiece.Copies[random.Next(spawnPiece.Copies.Length)];
            plan.Spawn = new Room { Piece = spawnPiece, Copy = spawnCopy, X = spawnCopy.CaptureX, Y = spawnCopy.CaptureY };
            plan.Rooms.Add(plan.Spawn);
            var plain = Of(NestRooms.Kind.Room);

            plan.WayOut = random.Next(2) == 0 ? 'N' : 'S';
            var exit = Array.Find(spawnPiece.Doors, d => d[0] == plan.WayOut);
            var at = plan.Spawn;
            for (var i = 0; i < WayRooms; i++)
            {
                var last = i == WayRooms - 1;
                Room next = null;
                for (var tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Array.FindAll(piece.Doors, d => d[0] == Opposite(exit[0]));
                    if (entries.Length == 0)
                        continue;
                    var entry = entries[random.Next(entries.Length)];
                    var onward = Array.FindAll(piece.Doors, d => d != entry && (!last || d[0] == 'W'));
                    if (onward.Length == 0)
                        continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null)
                    {
                        exit = onward[random.Next(onward.Length)];
                        plan.Way.Add(next);
                    }
                }
                if (next == null)
                    return null;
                at = next;
            }
            var bossPiece = Of(NestRooms.Kind.Boss)[0];
            plan.BossRoom = Attach(plan, at, exit, bossPiece, Array.Find(bossPiece.Doors, d => d[0] == 'E'), random);
            if (plan.BossRoom == null)
                return null;

            var labBranch = random.Next(Branches);
            var starts = new List<Room> { plan.Spawn };
            for (var b = 0; b < Branches; b++)
            {
                var from = b == 0 ? plan.Spawn : null;
                var door = b == 0 ? Free(plan.Spawn)[0] : null;
                if (b > 0)
                {
                    var candidates = plan.Way.FindAll(r => Free(r).Count > 0 && !starts.Contains(r));
                    if (candidates.Count == 0)
                        return null;
                    from = candidates[random.Next(candidates.Count)];
                    var free = Free(from);
                    door = free[random.Next(free.Count)];
                    starts.Add(from);
                }
                var depth = Branch(plan, from, door, BranchDepth, b == labBranch, random);
                if (depth < 0)
                    return null;
                plan.Depths.Add(depth);
            }
            return plan.Lab == null ? null : plan;
        }

        private static int Branch(Plan plan, Room from, string door, int depth, bool lab, Random random)
        {
            var at = from;
            var exit = door;
            var plain = Of(NestRooms.Kind.Room);
            for (var d = 0; d < depth; d++)
            {
                var end = d == depth - 1;
                var pool = end && lab ? Of(NestRooms.Kind.Secret) : plain;
                Room next = null;
                string onward = null;
                for (var tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = pool[random.Next(pool.Length)];
                    var entries = Array.FindAll(piece.Doors, x => x[0] == Opposite(exit[0]));
                    if (entries.Length == 0)
                        continue;
                    var entry = entries[random.Next(entries.Length)];
                    var others = Array.FindAll(piece.Doors, x => x != entry);
                    if (!end && others.Length == 0)
                        continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null && !end)
                        onward = others[random.Next(others.Length)];
                }
                if (next == null)
                    return d == 0 ? -1 : (lab ? -1 : d);
                if (end && lab)
                    plan.Lab = next;
                at = next;
                exit = onward;
            }
            return depth;
        }

        private static Room Attach(Plan plan, Room from, string exit, NestRooms.Piece piece, string entry, Random random)
        {
            var side = exit[0];
            var length = NestRooms.Hall + (from == plan.Spawn ? 1 : 0);
            var copy = piece.Copies[random.Next(piece.Copies.Length)];
            var room = new Room { Piece = piece, Copy = copy };
            int lane, start, end;
            if (side == 'N' || side == 'S')
            {
                lane = from.FloorX0 + Offset(exit);
                room.X = lane - Offset(entry) - NestRooms.Margin;
                if (side == 'N')
                {
                    end = from.FloorY0 - 1;
                    start = end - length + 1;
                    room.Y = start - 1 - FloorH(piece) + 1 - NestRooms.Margin;
                }
                else
                {
                    start = from.FloorY1 + 1;
                    end = start + length - 1;
                    room.Y = end + 1 - NestRooms.Margin;
                }
            }
            else
            {
                lane = from.FloorY0 + Offset(exit);
                room.Y = lane - Offset(entry) - NestRooms.Margin;
                if (side == 'W')
                {
                    end = from.FloorX0 - 1;
                    start = end - length + 1;
                    room.X = start - 1 - FloorW(piece) + 1 - NestRooms.Margin;
                }
                else
                {
                    start = from.FloorX1 + 1;
                    end = start + length - 1;
                    room.X = end + 1 - NestRooms.Margin;
                }
            }
            if (room.X < 2 || room.Y < 2 || room.X + piece.Width > Width - 2 || room.Y + piece.Height > Height - 2)
                return null;
            var hall = new Hall { From = from, To = room, Side = side, Lane = lane, Start = start, End = end, Sealed = from == plan.Spawn };
            int[] box = { room.X, room.Y, room.X + piece.Width - 1, room.Y + piece.Height - 1 };
            var hb = HallBox(hall);
            foreach (var r in plan.Rooms)
            {
                var other = new[] { r.X, r.Y, r.X + r.Piece.Width - 1, r.Y + r.Piece.Height - 1 };
                if (Touch(box, other, 1))
                    return null;
                if (r != from && Touch(hb, other, 1))
                    return null;
            }
            foreach (var h in plan.Halls)
            {
                var other = HallBox(h);
                if (Touch(box, other, 1) || Touch(hb, other, 1))
                    return null;
            }
            from.Open.Add(exit);
            room.Open.Add(entry);
            plan.Rooms.Add(room);
            plan.Halls.Add(hall);
            return room;
        }

        private static int[] HallBox(Hall h) =>
            h.Side == 'N' || h.Side == 'S'
                ? new[] { h.Lane - 1, h.Start, h.Lane + NestRooms.Lane, h.End }
                : new[] { h.Start, h.Lane - 1, h.End, h.Lane + NestRooms.Lane };

        private static bool Touch(int[] a, int[] b, int gap) =>
            a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];

        private static string Pick(Random random, KeyValuePair<string, double>[] shares)
        {
            var roll = random.NextDouble();
            foreach (var kv in shares)
            {
                if (roll < kv.Value)
                    return kv.Key;
                roll -= kv.Value;
            }
            return shares[0].Key;
        }

        private static RoomLayouts.Grid Paint(Plan plan, Random random, out Summary summary)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Halls.Count, WayOut = plan.WayOut.ToString(), Ways = plan.Way.Count };
            summary.BranchDepths.AddRange(plan.Depths);
            var s = summary;
            foreach (var r in plan.Rooms)
            {
                var rows = r.Copy.Rows;
                for (var y = 0; y < rows.Length; y++)
                    for (var x = 0; x < r.Piece.Width; x++)
                    {
                        var gr = NestRooms.Grounds[NestRooms.Alphabet.IndexOf(rows[y][2 * x])];
                        var o = NestRooms.Objects[NestRooms.Alphabet.IndexOf(rows[y][2 * x + 1])];
                        int mx = r.X + x, my = r.Y + y;
                        if (gr != null)
                            g.Ground[mx, my] = gr;
                        if (o != null && g.Object[mx, my] == null)
                            g.Object[mx, my] = o;
                        if (o == LabSeal)
                            s.LabSeals.Add((mx, my));
                        if (o == SealEnd && r == plan.Lab)
                            s.LabMouth.Add((mx, my));
                        if (o == RingFloor && r == plan.BossRoom)
                            s.BossRing.Add((mx, my));
                    }
                s.RoomNames.Add(r.Copy.Name);
                s.RoomSpots.Add(((r.FloorX0 + r.FloorX1) / 2, (r.FloorY0 + r.FloorY1) / 2));
                foreach (var t in r.Copy.Things)
                {
                    int x = r.X + (int)Math.Floor(t.X), y = r.Y + (int)Math.Floor(t.Y);
                    if (t.Name == Keeper)
                    {
                        s.KeeperX = x;
                        s.KeeperY = y;
                        continue;
                    }
                    if (t.Name.StartsWith("EH Queen ") && t.Name.EndsWith(" Hive"))
                    {
                        s.Hives.Add((x, y));
                        s.HiveNames.Add(t.Name);
                        continue;
                    }
                    if (g.Ground[x, y] == null || g.Object[x, y] != null)
                        continue;
                    g.Object[x, y] = t.Name;
                    if (t.Name == Portal)
                    {
                        s.SpawnX = x;
                        s.SpawnY = y;
                    }
                    else if (t.Name == Boss)
                    {
                        s.BossX = x;
                        s.BossY = y;
                        s.BossBox = new[] { r.FloorX0, r.FloorY0, r.FloorX1, r.FloorY1 };
                    }
                    else
                        Count(s, t.Name);
                }
                if (r == plan.Lab)
                {
                    int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                    for (var y = r.Y; y < r.Y + r.Piece.Height; y++)
                        for (var x = r.X; x < r.X + r.Piece.Width; x++)
                            if (g.Ground[x, y] == LabFloor)
                            {
                                x0 = Math.Min(x0, x);
                                y0 = Math.Min(y0, y);
                                x1 = Math.Max(x1, x);
                                y1 = Math.Max(y1, y);
                            }
                    s.LabBox = new[] { x0, y0, x1, y1 };
                }
            }
            foreach (var h in plan.Halls)
            {
                var down = h.Side == 'N' || h.Side == 'S';
                if (h.Sealed)
                {
                    s.SealRows.Add(new List<(int, int)>());
                    s.SealEnds.Add(new List<(int, int)>());
                }
                for (var a = h.Start; a <= h.End; a++)
                {
                    var seal = h.Sealed && (h.Side == 'N' ? a == h.End : h.Side == 'S' ? a == h.Start : h.Side == 'W' ? a == h.End : a == h.Start);
                    for (var l = -1; l <= NestRooms.Lane; l++)
                    {
                        int x = down ? h.Lane + l : a, y = down ? a : h.Lane + l;
                        if (l < 0 || l == NestRooms.Lane)
                        {
                            g.Ground[x, y] = null;
                            g.Object[x, y] = seal ? SealEnd : Pick(random, NestRooms.HallWalls);
                            if (seal)
                                s.SealEnds[^1].Add((x, y));
                            continue;
                        }
                        g.Ground[x, y] = seal ? SealFloor : random.NextDouble() < NestRooms.HallDark ? DarkFloor : HallFloor;
                        g.Object[x, y] = seal ? Seal : null;
                        if (seal)
                        {
                            s.SpawnSeals.Add((x, y));
                            s.SealRows[^1].Add((x, y));
                        }
                        else if (h.To == plan.BossRoom)
                            s.Bridge.Add((x, y));
                        else
                        {
                            var e = Placed(random);
                            if (e != null)
                            {
                                g.Object[x, y] = e;
                                Count(s, e);
                            }
                        }
                    }
                }
            }
            if (s.BossBox != null)
            {
                var hall = plan.Halls.Find(h => h.To == plan.BossRoom);
                for (var x = s.BossBox[2]; x > s.BossBox[2] - NeckColumns; x--)
                {
                    if (g.Ground[x, hall.Lane - 1] != null || g.Ground[x, hall.Lane + NestRooms.Lane] != null)
                        break;
                    for (var l = 0; l < NestRooms.Lane; l++)
                        s.Bridge.Add((x, hall.Lane + l));
                }
                s.Bridge.Sort((a, b) => b.x != a.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
                s.BridgeLane = hall.Lane;
            }
            // walls round everything
            var add = new List<(int, int)>();
            for (var y = 1; y < Height - 1; y++)
                for (var x = 1; x < Width - 1; x++)
                {
                    if (g.Ground[x, y] != null || g.Object[x, y] != null)
                        continue;
                    var near = false;
                    for (var dy = -1; dy <= 1 && !near; dy++)
                        for (var dx = -1; dx <= 1 && !near; dx++)
                            near = g.Ground[x + dx, y + dy] != null;
                    if (near)
                        add.Add((x, y));
                }
            foreach (var (x, y) in add)
                g.Object[x, y] = Pick(random, NestRooms.HallWalls);
            g.Spawn.Add((s.SpawnX - 2, s.SpawnY - 2));
            return g;
        }

        private static string Placed(Random random)
        {
            var roll = random.NextDouble();
            foreach (var kv in NestRooms.HallDensity)
            {
                if (roll < kv.Value)
                    return kv.Key;
                roll -= kv.Value;
            }
            return null;
        }

        private static void Count(Summary s, string name)
        {
            if (!name.StartsWith("EH ") || name.StartsWith("EH Chunk"))
                return;
            s.EnemyCounts.TryGetValue(name, out var n);
            s.EnemyCounts[name] = n + 1;
            s.Enemies++;
        }
    }
}
