using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Parasite Chambers, laid out anew each visit: Exalted Sanctum's ParasiteChambersMapGenerator
    // (AGPL-3.0, as this repository) over its rooms (rooms/ParasiteRooms.cs). From the spawn, five
    // rooms to the Nightmare Colony's, entered from its east or west; then three chains three rooms
    // deep, off the boss room, the way or another chain, each ending in a dead end or (a third of
    // the time) the treasure room with the Infested Chest. Rooms are turned and mirrored any of eight
    // ways and join door to door by halls of their own; doors left unused are walled up. Barrels
    // stand on every barrel slot. ParasiteWorld lights the colonies' rooms and works the boss's maws.
    public static class ParasiteLayout
    {
        public const int Width = 128, Height = 128;
        public const int WayRooms = 5, Chains = 3, ChainRooms = 3;
        public const double TreasureChance = 1.0 / 3;
        public const string Boss = "pD Boss", Portal = "Portal of Cowardice", Barrel = "pD Barrel", BarrelSlot = "pD Barrel Slot";
        public const string Blockade = "pD Blockade", InfestedChest = "pD Infested Chest";
        public const string WallGround = "pD Wall Blend";

        public sealed class Summary
        {
            public int Seed, Attempt, Rooms, Halls, Enemies, Barrels, Blockades, Treasures;
            public int SpawnX, SpawnY, BossX, BossY;
            public int[] BossBox;
            public string BossEntry;
            public readonly List<string> RoomNames = new List<string>();
            public readonly List<string> RoomKinds = new List<string>();
            public readonly List<(int x, int y)> RoomSpots = new List<(int, int)>();
            public readonly List<int> Way = new List<int>();
            public readonly List<int> DeadEnds = new List<int>();
            public readonly List<(int x, int y)> TreasureSpots = new List<(int, int)>();
            public readonly List<(int x, int y)> BarrelSpots = new List<(int, int)>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private sealed class MapDoor
        {
            public int X, Y, Width, Dx, Dy;
            public char Side;
            public bool Used;
            public int Along(int i) => Side == 'N' || Side == 'S' ? X + i : Y + i;
            public int Line => Side == 'N' || Side == 'S' ? Y : X;
        }

        private sealed class Room
        {
            public ParasiteRooms.Piece Piece;
            public ParasiteRooms.Copy Copy;
            public int Turn;
            public int X, Y, W, H;
            public readonly List<MapDoor> Doors = new List<MapDoor>();
            public string Kind;
        }

        private sealed class Link
        {
            public Room From, To;
            public MapDoor A, B;
            public ParasiteRooms.Hall Hall;
            public bool FlipAlong, FlipAcross;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Link> Links = new List<Link>();
            public readonly List<int[]> Boxes = new List<int[]>();
            public Room Spawn, BossRoom;
            public readonly List<Room> Way = new List<Room>();
            public readonly List<Room> Ends = new List<Room>();
        }

        // `treasure` forces the treasure room (true: on the first chain) or none (false)
        public static RoomLayouts.Grid Generate(int seed, out Summary summary, bool? treasure = null)
        {
            for (var attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var plan = Lay(random, treasure);
                if (plan == null)
                    continue;
                var grid = Paint(plan, random, out summary);
                summary.Seed = seed;
                summary.Attempt = attempt + 1;
                return grid;
            }
            throw new InvalidOperationException("The Parasite Chambers found no layout for seed " + seed + ".");
        }

        private static ParasiteRooms.Piece[] Of(ParasiteRooms.Kind kind) => Array.FindAll(ParasiteRooms.All, p => p.Kind == kind);

        private static Plan Lay(Random random, bool? forced)
        {
            var plan = new Plan();
            var spawnPiece = Pick(random, Of(ParasiteRooms.Kind.Spawn));
            var spawn = Make(spawnPiece, spawnPiece.Copies[random.Next(spawnPiece.Copies.Length)], random.Next(8));
            Shift(spawn, 32 + random.Next(Width / 2 - spawn.W), 32 + random.Next(Height / 2 - spawn.H));
            spawn.Kind = "Spawn";
            plan.Spawn = spawn;
            plan.Rooms.Add(spawn);

            Room boss = null;
            for (var tries = 0; boss == null; tries++)
            {
                if (tries == 40)
                    return null;
                Undo(plan, 0);
                plan.Way.Clear();
                var at = spawn;
                for (var i = 0; i < WayRooms && at != null; i++)
                {
                    at = Grow(plan, random, at, Of(ParasiteRooms.Kind.Room), 2, false);
                    if (at == null)
                        break;
                    at.Kind = "Way";
                    plan.Way.Add(at);
                }
                if (at != null)
                    boss = Grow(plan, random, at, Of(ParasiteRooms.Kind.Boss), 2, true);
            }
            boss.Kind = "Boss";
            plan.BossRoom = boss;

            var treasures = new bool[Chains];
            for (var c = 0; c < Chains; c++)
                treasures[c] = forced.HasValue ? forced.Value && c == 0 : random.NextDouble() < TreasureChance;

            var chainRooms = new List<Room>();
            for (var c = 0; c < Chains; c++)
            {
                var mark = plan.Links.Count;
                var laid = false;
                for (var tries = 0; tries < 40 && !laid; tries++)
                {
                    Undo(plan, mark);
                    var from = boss;
                    if (c > 0)
                    {
                        var can = new List<Room>(plan.Way);
                        can.AddRange(chainRooms);
                        can.RemoveAll(r => FreeDoors(r) == 0);
                        if (can.Count == 0)
                            return null;
                        from = can[random.Next(can.Count)];
                    }
                    var made = new List<Room>();
                    var last = from;
                    for (var k = 0; k < ChainRooms && last != null; k++)
                    {
                        var end = k == ChainRooms - 1;
                        var pieces = end && treasures[c] ? Of(ParasiteRooms.Kind.Treasure) : Of(ParasiteRooms.Kind.Room);
                        last = Grow(plan, random, last, pieces, end ? 1 : 2, false);
                        if (last == null)
                            break;
                        last.Kind = end && treasures[c] ? "Treasure" : end ? "End" : "Chain";
                        made.Add(last);
                    }
                    if (last == null)
                        continue;
                    plan.Ends.Add(made[ChainRooms - 1]);
                    chainRooms.AddRange(made.GetRange(0, ChainRooms - 1));
                    laid = true;
                }
                if (!laid)
                    return null;
            }
            return plan;
        }

        private static void Undo(Plan plan, int links)
        {
            while (plan.Links.Count > links)
            {
                var l = plan.Links[plan.Links.Count - 1];
                l.A.Used = false;
                l.B.Used = false;
                plan.Links.RemoveAt(plan.Links.Count - 1);
                plan.Rooms.RemoveAt(plan.Rooms.Count - 1);
                plan.Boxes.RemoveAt(plan.Boxes.Count - 1);
            }
        }

        private static int FreeDoors(Room r)
        {
            var n = 0;
            foreach (var d in r.Doors)
                if (!d.Used && !Blocked(r, d))
                    n++;
            return n;
        }

        private static bool Blocked(Room r, MapDoor d)
        {
            foreach (var u in r.Doors)
                if (u.Used && u != d && u.Side == d.Side && u.Line == d.Line &&
                    u.Along(0) <= d.Along(d.Width - 1) + 1 && d.Along(0) <= u.Along(u.Width - 1) + 1)
                    return true;
            return false;
        }

        private static T Pick<T>(Random random, T[] items) => items[random.Next(items.Length)];

        private static Room Grow(Plan plan, Random random, Room from, ParasiteRooms.Piece[] pieces, int needs, bool boss)
        {
            var doors = from.Doors.FindAll(d => !d.Used && !Blocked(from, d));
            if (boss)
                doors.RemoveAll(d => d.Side != 'W' && d.Side != 'E');
            for (var tries = 0; tries < 60 && doors.Count > 0; tries++)
            {
                var a = doors[random.Next(doors.Count)];
                var halls = Array.FindAll(ParasiteRooms.Halls, h => h.Width == a.Width && Fits(h, from.Kind, boss));
                if (halls.Length == 0)
                    continue;
                var hall = Pick(random, halls);
                var piece = Pick(random, pieces);
                if (piece.Doors.Length < needs)
                    continue;
                var copy = piece.Copies[random.Next(piece.Copies.Length)];
                var turn = boss ? 0 : random.Next(8);
                var room = Make(piece, copy, turn);
                var faces = room.Doors.FindAll(d => d.Dx == -a.Dx && d.Dy == -a.Dy && d.Width == a.Width);
                if (faces.Count == 0)
                    continue;
                var b = faces[random.Next(faces.Count)];
                var lineA = a.Line + (a.Side == 'N' || a.Side == 'W' ? -(hall.Length - 1) : hall.Length - 1);
                int dx, dy;
                if (a.Side == 'N' || a.Side == 'S')
                {
                    dx = a.X - b.X;
                    dy = lineA - b.Y;
                }
                else
                {
                    dx = lineA - b.X;
                    dy = a.Y - b.Y;
                }
                Shift(room, dx, dy);
                if (room.X < 1 || room.Y < 1 || room.X + room.W > Width - 1 || room.Y + room.H > Height - 1)
                    continue;
                var box = a.Side == 'N' || a.Side == 'S'
                    ? new[] { a.X - 1, Math.Min(a.Y, b.Y) + 1, a.X + a.Width, Math.Max(a.Y, b.Y) - 1 }
                    : new[] { Math.Min(a.X, b.X) + 1, a.Y - 1, Math.Max(a.X, b.X) - 1, a.Y + a.Width };
                if (!Free(plan, room, from, box))
                    continue;
                a.Used = true;
                b.Used = true;
                plan.Rooms.Add(room);
                plan.Boxes.Add(box);
                plan.Links.Add(new Link { From = from, To = room, A = a, B = b, Hall = hall, FlipAlong = random.Next(2) == 0, FlipAcross = random.Next(2) == 0 });
                return room;
            }
            return null;
        }

        private static bool Fits(ParasiteRooms.Hall h, string fromKind, bool boss)
        {
            var spawnHall = Array.IndexOf(h.Joins, ParasiteRooms.Kind.Spawn) >= 0;
            var bossHall = Array.IndexOf(h.Joins, ParasiteRooms.Kind.Boss) >= 0;
            if (fromKind == "Spawn")
                return spawnHall;
            if (boss || fromKind == "Boss")
                return bossHall;
            return !spawnHall && !bossHall;
        }

        private static bool Overlap(int[] a, int[] b, int gap) =>
            a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];

        private static bool Free(Plan plan, Room room, Room from, int[] hall)
        {
            var rb = new[] { room.X, room.Y, room.X + room.W - 1, room.Y + room.H - 1 };
            foreach (var r in plan.Rooms)
            {
                var ob = new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 };
                if (Overlap(rb, ob, r == from ? 0 : 1))
                    return false;
                if (hall[0] <= hall[2] && hall[1] <= hall[3] && Overlap(hall, ob, 0))
                    return false;
            }
            foreach (var h in plan.Boxes)
            {
                if (Overlap(rb, h, 0))
                    return false;
                if (hall[0] <= hall[2] && hall[1] <= hall[3] && Overlap(hall, h, 1))
                    return false;
            }
            return true;
        }

        private static Room Make(ParasiteRooms.Piece piece, ParasiteRooms.Copy copy, int turn)
        {
            var r = new Room { Piece = piece, Copy = copy, Turn = turn };
            r.W = (turn & 4) != 0 ? piece.Height : piece.Width;
            r.H = (turn & 4) != 0 ? piece.Width : piece.Height;
            foreach (var d in piece.Doors)
            {
                int x0, y0, x1, y1, dx, dy;
                if (d.Side == 'N' || d.Side == 'S')
                {
                    x0 = d.Along;
                    x1 = d.Along + d.Width - 1;
                    y0 = y1 = d.Line;
                    dx = 0;
                    dy = d.Side == 'N' ? -1 : 1;
                }
                else
                {
                    y0 = d.Along;
                    y1 = d.Along + d.Width - 1;
                    x0 = x1 = d.Line;
                    dy = 0;
                    dx = d.Side == 'W' ? -1 : 1;
                }
                TurnCell(piece, turn, x0, y0, out var ax, out var ay);
                TurnCell(piece, turn, x1, y1, out var bx, out var by);
                TurnVector(turn, ref dx, ref dy);
                var md = new MapDoor { X = Math.Min(ax, bx), Y = Math.Min(ay, by), Width = d.Width, Dx = dx, Dy = dy };
                md.Side = dy < 0 ? 'N' : dy > 0 ? 'S' : dx < 0 ? 'W' : 'E';
                r.Doors.Add(md);
            }
            return r;
        }

        private static void Shift(Room r, int dx, int dy)
        {
            r.X += dx;
            r.Y += dy;
            foreach (var d in r.Doors)
            {
                d.X += dx;
                d.Y += dy;
            }
        }

        private static void TurnCell(ParasiteRooms.Piece p, int turn, int x, int y, out int tx, out int ty)
        {
            if ((turn & 1) != 0)
                x = p.Width - 1 - x;
            if ((turn & 2) != 0)
                y = p.Height - 1 - y;
            if ((turn & 4) != 0)
                (x, y) = (y, x);
            tx = x;
            ty = y;
        }

        private static void TurnPoint(ParasiteRooms.Piece p, int turn, double x, double y, out double tx, out double ty)
        {
            if ((turn & 1) != 0)
                x = p.Width - x;
            if ((turn & 2) != 0)
                y = p.Height - y;
            if ((turn & 4) != 0)
                (x, y) = (y, x);
            tx = x;
            ty = y;
        }

        private static void TurnVector(int turn, ref int dx, ref int dy)
        {
            if ((turn & 1) != 0)
                dx = -dx;
            if ((turn & 2) != 0)
                dy = -dy;
            if ((turn & 4) != 0)
                (dx, dy) = (dy, dx);
        }

        private static string PickShare(Random random, KeyValuePair<string, double>[] shares)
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

        private static string Ground(char c) => ParasiteRooms.Grounds[ParasiteRooms.Alphabet.IndexOf(c)];
        private static string Obj(char c) => ParasiteRooms.Objects[ParasiteRooms.Alphabet.IndexOf(c)];

        private static RoomLayouts.Grid Paint(Plan plan, Random random, out Summary summary)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            var s = summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Links.Count };
            var placed = new List<(string name, double x, double y)>();
            foreach (var r in plan.Rooms)
            {
                var rows = r.Copy.Rows;
                for (var y = 0; y < r.Piece.Height; y++)
                    for (var x = 0; x < r.Piece.Width; x++)
                    {
                        string gr = Ground(rows[y][2 * x]), o = Obj(rows[y][2 * x + 1]);
                        if (gr == null && o == null)
                            continue;
                        TurnCell(r.Piece, r.Turn, x, y, out var mx, out var my);
                        if (gr != null)
                            g.Ground[r.X + mx, r.Y + my] = gr;
                        if (o != null)
                            g.Object[r.X + mx, r.Y + my] = o;
                    }
                foreach (var d in r.Doors)
                {
                    if (d.Used)
                        continue;
                    for (var k = 0; k < d.Width; k++)
                    {
                        int x = d.Side == 'N' || d.Side == 'S' ? d.X + k : d.X, y = d.Side == 'N' || d.Side == 'S' ? d.Y : d.Y + k;
                        if (g.Ground[x, y] != null && g.Ground[x, y] != WallGround && g.Object[x, y] == null)
                            continue;
                        g.Ground[x, y] = WallGround;
                        g.Object[x, y] = PickShare(random, ParasiteRooms.RingWalls);
                    }
                }
                s.RoomNames.Add(r.Copy.Name);
                s.RoomKinds.Add(r.Kind);
                s.RoomSpots.Add((r.X + r.W / 2, r.Y + r.H / 2));
                foreach (var t in r.Copy.Things)
                {
                    TurnPoint(r.Piece, r.Turn, t.X, t.Y, out var tx, out var ty);
                    placed.Add((t.Name, r.X + tx, r.Y + ty));
                    if (t.Name == Boss)
                        s.BossBox = new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 };
                }
            }
            foreach (var link in plan.Links)
            {
                var h = link.Hall;
                var a = link.A;
                var down = a.Side == 'N' || a.Side == 'S';
                var start = Math.Min(a.Line, link.B.Line);
                for (var al = 0; al < h.Length; al++)
                    for (var ac = 0; ac < h.Width + 2; ac++)
                    {
                        int sal = link.FlipAlong ? h.Length - 1 - al : al, sac = link.FlipAcross ? h.Width + 1 - ac : ac;
                        var row = h.Rows[sal];
                        string gr = Ground(row[2 * sac]), o = Obj(row[2 * sac + 1]);
                        int x = down ? a.X - 1 + ac : start + al, y = down ? start + al : a.Y - 1 + ac;
                        if (!g.In(x, y))
                            continue;
                        var lane = ac >= 1 && ac <= h.Width;
                        if (!lane && g.Object[x, y] != null)
                            continue;
                        if (gr == null && o == null)
                            continue;
                        if (gr != null)
                            g.Ground[x, y] = gr;
                        g.Object[x, y] = o;
                    }
                foreach (var t in h.Things)
                {
                    double al = link.FlipAlong ? h.Length - t.Y : t.Y, ac = link.FlipAcross ? h.Width + 2 - t.X : t.X;
                    double x = down ? a.X - 1 + ac : start + al, y = down ? start + al : a.Y - 1 + ac;
                    placed.Add((t.Name, x, y));
                }
            }
            // the wall round it all
            var add = new List<(int, int)>();
            for (var y = 1; y < Height - 1; y++)
                for (var x = 1; x < Width - 1; x++)
                {
                    if (g.Ground[x, y] != null)
                        continue;
                    var near = false;
                    for (var dy = -1; dy <= 1 && !near; dy++)
                        for (var dx = -1; dx <= 1 && !near; dx++)
                            near = g.Ground[x + dx, y + dy] != null && g.Ground[x + dx, y + dy] != WallGround;
                    if (near)
                        add.Add((x, y));
                }
            foreach (var (x, y) in add)
            {
                g.Ground[x, y] = WallGround;
                g.Object[x, y] = PickShare(random, ParasiteRooms.RingWalls);
            }
            foreach (var (name, fx, fy) in placed)
            {
                int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                if (!g.In(x, y))
                    continue;
                if (g.Ground[x, y] == null || g.Ground[x, y] == WallGround || g.Object[x, y] != null && !Decal(g.Object[x, y]))
                    continue;
                g.Object[x, y] = name;
                if (name == Portal)
                {
                    s.SpawnX = x;
                    s.SpawnY = y;
                }
                else if (name == Boss)
                {
                    s.BossX = x;
                    s.BossY = y;
                }
                else if (name == Blockade)
                    s.Blockades++;
                else
                {
                    if (name == InfestedChest)
                    {
                        s.TreasureSpots.Add((x, y));
                        s.Treasures++;
                    }
                    Count(s, name);
                }
            }
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (g.Ground[x, y] != BarrelSlot || g.Object[x, y] != null && !Decal(g.Object[x, y]))
                        continue;
                    g.Object[x, y] = Barrel;
                    s.Barrels++;
                    s.BarrelSpots.Add((x, y));
                }
            foreach (var r in plan.Way)
                s.Way.Add(plan.Rooms.IndexOf(r));
            s.Way.Insert(0, plan.Rooms.IndexOf(plan.Spawn));
            s.Way.Add(plan.Rooms.IndexOf(plan.BossRoom));
            foreach (var r in plan.Ends)
                s.DeadEnds.Add(plan.Rooms.IndexOf(r));
            s.BossEntry = plan.Links.Find(l => l.To == plan.BossRoom).B.Side.ToString();
            g.Spawn.Add((s.SpawnX, s.SpawnY));
            return g;
        }

        // floor marks a thing may stand on
        public static bool Decal(string name) =>
            name is "pD Goop Ground" or "pD Pool of Blood" or "pD Web" or "pD Web Maw" or "pD Pulsing Ground 1" or "pD Pulsing Ground 2";

        private static void Count(Summary s, string name)
        {
            s.EnemyCounts[name] = s.EnemyCounts.GetValueOrDefault(name) + 1;
            if (name.StartsWith("pD ") && name != "pD Weapon Rack" && name != "pD Book" && name != "pD Candelabra")
                s.Enemies++;
        }
    }
}
