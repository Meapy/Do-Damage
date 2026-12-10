using Shared.terrain.rooms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.terrain
{
    // The Manor of the Immortals, laid out anew each visit as Exalted Sanctum lays it out
    // (ManorMapGenerator): from the spawn, a route of 8 or 9 rooms heading north to Lord Ruthven's
    // hall, joined by straight corridors four wide; three side branches (3, 2 and 4 rooms deep) off
    // the route's 2nd-4th, 4th-6th and last rooms; a third of the time a fork off a branch, and a
    // third of the time the treasure room, behind four bookshelves that break in a branch room's
    // north wall, the Coffin and its keepers inside. Rooms are picked by how often they turn up, each
    // with one of its monster sets; the closets of breakable shelves some rooms have hold a
    // Nosferatu, or one time in six a smaller coffin (Coffin Deux).
    public static class ManorLayout
    {
        public const int Width = 512, Height = 512, Lane = 4, Margin = 3;
        public const string HallFloor = "Gothic Floor Slabs 2", DoorFloor = "Gothic Big Tile", HallWall = "Gothic Bricks",
            DoorPillar = "Gothic Pillar", Secret = "Gothic Bookshelf Destructible", UnderWall = "Space";
        public const string CoffinDeux = "Coffin Deux", Nosferatu = "Nosferatu";
        private const int MinRoute = 8, MaxRoute = 9;
        private static readonly int[] BranchDepth = { 3, 2, 4 };

        private enum Kind { Spawn, Plain, Treasure, Boss }

        private sealed class Room
        {
            public RoomPrefab Prefab;
            public Kind Kind;
            public int X, Y;
            public int W => Prefab.Width;
            public int H => Prefab.Height;
            public int SpotX => X + Prefab.SpotX;
            public int SpotY => Y + Prefab.SpotY;

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                return x < 0 || y < 0 || x >= W || y >= H ? "|" : Prefab.Cell(x, y);
            }

            // floor a corridor can open onto
            public bool Floor(int mx, int my)
            {
                var c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && c[0] != UnderWall && c[0] != "Black Water" && !c[1].EndsWith(" Wall");
            }

            public bool Overlaps(int x, int y, int w, int h, int gap) =>
                X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
        }

        private struct Door
        {
            public char Side;
            public int Lane;
        }

        private sealed class Hallway
        {
            public Room From, To;
            public int DX, DY, Start;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hallway> Hallways = new List<Hallway>();
            public readonly Dictionary<Room, List<Door>> Used = new Dictionary<Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();
            public readonly List<Room> Route = new List<Room>();
            public readonly List<List<Room>> Branches = new List<List<Room>>();
            public Room Spawn, Boss, Treasure, TreasureHost;
            public Door TreasureDoor;
            public bool Fork;

            public List<Door> Free(Room r)
            {
                Used.TryGetValue(r, out var used);
                return DoorsOf(r).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && u.Lane == d.Lane));
            }

            public void Use(Room r, Door d)
            {
                if (!Used.ContainsKey(r))
                    Used[r] = new List<Door>();
                Used[r].Add(d);
            }
        }

        public static RoomLayouts.Grid Generate(int seed)
        {
            for (var attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var plan = BuildLayout(random);
                if (plan != null)
                    return Paint(plan, random);
            }
            return null;
        }

        private static char Opposite(char side) => side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';

        private static List<Door> DoorsOf(Room r) =>
            r.Prefab.Doors.Select(slot => new Door
            {
                Side = slot[0],
                Lane = (slot[0] == 'N' || slot[0] == 'S' ? r.X : r.Y) + int.Parse(slot.Substring(1))
            }).ToList();

        private static bool Inside(int x, int y, int w, int h) =>
            x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;

        private static Room Attach(Plan pl, Room from, RoomPrefab prefab, Kind kind, string sides, Random random)
        {
            var doors = pl.Free(from).FindAll(d => sides == null || sides.IndexOf(d.Side) >= 0);
            for (var tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                var fd = doors[random.Next(doors.Count)];
                var room = new Room { Prefab = prefab, Kind = kind };
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0)
                    continue;
                var td = mine[random.Next(mine.Count)];
                var gap = ManorRooms.HallGaps[random.Next(ManorRooms.HallGaps.Length)];
                var across = fd.Side == 'W' || fd.Side == 'E';
                if (across)
                    room.Y = fd.Lane - td.Lane;
                else
                    room.X = fd.Lane - td.Lane;
                if (fd.Side == 'N') room.Y = from.Y - gap - room.H;
                else if (fd.Side == 'S') room.Y = from.Y + from.H + gap;
                else if (fd.Side == 'W') room.X = from.X - gap - room.W;
                else room.X = from.X + from.W + gap;
                if (!Inside(room.X, room.Y, room.W, room.H))
                    continue;
                if (pl.Rooms.Any(other => other.Overlaps(room.X, room.Y, room.W, room.H, 1)))
                    continue;
                int hx, hy, hw, hh;
                if (across)
                {
                    hx = fd.Side == 'E' ? from.X + from.W : room.X + room.W;
                    hw = (fd.Side == 'E' ? room.X : from.X) - hx;
                    hy = fd.Lane - 1;
                    hh = Lane + 2;
                }
                else
                {
                    hy = fd.Side == 'S' ? from.Y + from.H : room.Y + room.H;
                    hh = (fd.Side == 'S' ? room.Y : from.Y) - hy;
                    hx = fd.Lane - 1;
                    hw = Lane + 2;
                }
                if (pl.Rooms.Any(other => other != from && other.Overlaps(hx, hy, hw, hh, 0)))
                    continue;
                if (pl.HallBoxes.Any(b => (b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1)
                                          || room.Overlaps(b[0], b[1], b[2], b[3], 0)))
                    continue;
                var placed = new Door { Side = td.Side, Lane = td.Lane + (across ? room.Y : room.X) };
                pl.Rooms.Add(room);
                pl.Hallways.Add(new Hallway
                {
                    From = from, To = room, Start = fd.Lane,
                    DX = fd.Side == 'E' ? 1 : fd.Side == 'W' ? -1 : 0,
                    DY = fd.Side == 'S' ? 1 : fd.Side == 'N' ? -1 : 0
                });
                pl.HallBoxes.Add(new[] { hx, hy, hw, hh });
                pl.Use(from, fd);
                pl.Use(room, placed);
                return room;
            }
            return null;
        }

        // a room with at least `doors` doors, by how often each turns up
        private static RoomPrefab Pick(Random random, int doors, RoomPrefab not)
        {
            var some = ManorRooms.Rooms.Where(p => p != not && p.Doors.Length >= doors).ToList();
            var roll = random.Next(some.Sum(p => p.Seen));
            foreach (var p in some)
            {
                roll -= p.Seen;
                if (roll < 0)
                    return p;
            }
            return some[^1];
        }

        private static Room AttachPlain(Plan pl, Room from, int doors, string sides, Random random)
        {
            for (var tries = 0; tries < 16; tries++)
            {
                var room = Attach(pl, from, Pick(random, doors, from.Prefab), Kind.Plain, sides, random);
                if (room != null)
                    return room;
            }
            return null;
        }

        private static Plan BuildLayout(Random random)
        {
            var pl = new Plan();
            var spawnRoll = random.Next(ManorRooms.Spawn1.Seen + ManorRooms.Spawn2.Seen);
            var spawn = new Room { Prefab = spawnRoll < ManorRooms.Spawn1.Seen ? ManorRooms.Spawn1 : ManorRooms.Spawn2, Kind = Kind.Spawn };
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height - 12 - spawn.H;
            if (!Inside(spawn.X, spawn.Y, spawn.W, spawn.H))
                return null;
            pl.Spawn = spawn;
            pl.Rooms.Add(spawn);

            var count = random.Next(MinRoute, MaxRoute + 1);
            int[] at = { 2 + random.Next(3), 4 + random.Next(3), count - 1 + random.Next(2) };
            at[2] = Math.Min(at[2], count);
            var parent = spawn;
            for (var i = 1; i <= count; i++)
            {
                var need = 2 + at.Count(a => a == i);
                var next = AttachPlain(pl, parent, need, i == 1 ? "N" : "NEW", random);
                if (next == null)
                    return null;
                pl.Route.Add(next);
                parent = next;
            }
            var boss = Attach(pl, parent, ManorRooms.Boss1, Kind.Boss, "N", random);
            if (boss == null)
                return null;
            pl.Boss = boss;

            for (var b = 0; b < BranchDepth.Length; b++)
            {
                var chain = new List<Room>();
                var from = pl.Route[at[b] - 1];
                for (var d = 0; d < BranchDepth[b]; d++)
                {
                    var next = AttachPlain(pl, from, d == BranchDepth[b] - 1 ? 1 : 2, null, random);
                    if (next == null)
                        return null;
                    chain.Add(next);
                    from = next;
                }
                pl.Branches.Add(chain);
            }
            if (random.Next(3) == 0)
            {
                var hosts = pl.Branches.SelectMany(c => c.Take(c.Count - 1)).ToList();
                for (var tries = 0; tries < 12 && !pl.Fork; tries++)
                    pl.Fork = AttachPlain(pl, hosts[random.Next(hosts.Count)], 1, null, random) != null;
                if (!pl.Fork)
                    return null;
            }
            if (random.Next(3) == 0)
            {
                var hosts = pl.Branches.SelectMany(c => c).ToList();
                for (var tries = 0; tries < 24 && pl.Treasure == null; tries++)
                {
                    var host = hosts[random.Next(hosts.Count)];
                    var before = pl.Used.TryGetValue(host, out var u) ? u.Count : 0;
                    var t = Attach(pl, host, ManorRooms.Treasure1, Kind.Treasure, "N", random);
                    if (t == null)
                        continue;
                    pl.Treasure = t;
                    pl.TreasureHost = host;
                    pl.TreasureDoor = pl.Used[host][before];
                }
                if (pl.Treasure == null)
                    return null;
            }
            return pl;
        }

        private static RoomLayouts.Grid Paint(Plan pl, Random random)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            var ground = g.Ground;
            var objects = g.Object;
            foreach (var room in pl.Rooms)
                for (var y = room.Y; y < room.Y + room.H; y++)
                    for (var x = room.X; x < room.X + room.W; x++)
                    {
                        var c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0)
                            continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            foreach (var h in pl.Hallways)
                Carve(g, h);

            if (pl.Treasure != null)
            {
                // the treasure room's own doorway row stays as drawn, and its way in is walled
                // with shelves that break, between two arches
                var t = pl.Treasure;
                for (var x = t.X; x < t.X + t.W; x++)
                {
                    var c = t.Cell(x, t.Y + t.H - 1).Split('|');
                    ground[x, t.Y + t.H - 1] = c[0].Length > 0 ? c[0] : null;
                    objects[x, t.Y + t.H - 1] = c[1].Length > 0 ? c[1] : null;
                }
                var host = pl.TreasureHost;
                for (var k = 0; k < Lane; k++)
                {
                    int x = pl.TreasureDoor.Lane + k, y = host.Y;
                    ground[x, y] = DoorFloor;
                    objects[x, y] = Secret;
                }
                objects[pl.TreasureDoor.Lane - 1, host.Y] = "Gothic Arch";
                objects[pl.TreasureDoor.Lane + Lane, host.Y] = "Gothic Arch";
            }

            foreach (var room in pl.Rooms)
            {
                // closets of breakable shelves: a Nosferatu, or now and then a Coffin Deux
                for (var y = room.Y + 1; y < room.Y + room.H - 2; y++)
                    for (var x = room.X + 1; x < room.X + room.W - 2; x++)
                        if (objects[x, y - 1] == Secret && objects[x - 1, y] == Secret && objects[x, y] == null && objects[x + 1, y - 1] == Secret
                            && objects[x - 1, y + 1] == Secret && room.Kind != Kind.Treasure)
                            objects[x, y] = random.Next(6) == 0 ? CoffinDeux : Nosferatu;
                if (room.Kind != Kind.Plain || room.Prefab.Enemies.Length == 0)
                    continue;
                foreach (var e in room.Prefab.Enemies[random.Next(room.Prefab.Enemies.Length)].Split(';'))
                {
                    int at = e.IndexOf('@'), comma = e.IndexOf(',', at);
                    var name = e.Substring(0, at);
                    int ex = room.X + int.Parse(e.Substring(at + 1, comma - at - 1)), ey = room.Y + int.Parse(e.Substring(comma + 1));
                    var spot = FreeFloor(room, objects, ex, ey);
                    if (spot != null)
                        objects[spot.Value.x, spot.Value.y] = name;
                }
            }

            // players arrive on the spawn room's spot and the floor round it
            var s = pl.Spawn;
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                {
                    int x = s.SpotX + dx, y = s.SpotY + dy;
                    if (s.Floor(x, y) && objects[x, y] == null)
                        g.Spawn.Add((x, y));
                }
            return g;
        }

        private static (int x, int y)? FreeFloor(Room room, string[,] objects, int x, int y)
        {
            for (var r = 0; r < 4; r++)
                for (var dy = -r; dy <= r; dy++)
                    for (var dx = -r; dx <= r; dx++)
                    {
                        int px = x + dx, py = y + dy;
                        if (px < room.X || py < room.Y || px >= room.X + room.W || py >= room.Y + room.H)
                            continue;
                        if (room.Floor(px, py) && objects[px, py] == null)
                            return (px, py);
                    }
            return null;
        }

        // a corridor: its lanes floored up to each room's floor, its sides walled, pillars at its mouths
        private static void Carve(RoomLayouts.Grid g, Hallway h)
        {
            var across = h.DX != 0;
            var step = h.DX + h.DY;
            Room from = h.From, to = h.To;
            int ea = Edge(from, across, h.Start, step), eb = Edge(to, across, h.Start, -step);
            for (var k = -1; k <= Lane; k++)
            {
                var line = h.Start + k;
                var side = k < 0 || k == Lane;
                int first = Math.Min(ea, eb), last = Math.Max(ea, eb);
                if (!side)
                {
                    int a = LaneEdge(from, across, line, step), b = LaneEdge(to, across, line, -step);
                    first = Math.Min(a, b) + 1;
                    last = Math.Max(a, b) - 1;
                }
                for (var t = first; t <= last; t++)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (!side)
                    {
                        g.Ground[x, y] = g.Ground[x, y] != null ? DoorFloor : HallFloor;
                        g.Object[x, y] = null;
                    }
                    else if (g.Ground[x, y] == null)
                    {
                        g.Ground[x, y] = UnderWall;
                        g.Object[x, y] = HallWall;
                    }
                    else if ((t == ea + step || t == eb - step) && IsWall(g.Object[x, y]))
                        g.Object[x, y] = DoorPillar;
                }
            }
        }

        public static bool IsWall(string o) =>
            o != null && (o.StartsWith("Gothic Arch") || o.StartsWith("Gothic Bricks") || o.StartsWith("Gothic Pillar") ||
                          o.StartsWith("Gothic Window 1") || o.StartsWith("Gothic Portrait") || o.StartsWith("Gothic Bookshelf") ||
                          o.StartsWith("Gothic Landscape"));

        private static int LaneEdge(Room room, bool across, int line, int step)
        {
            int lo = across ? room.X : room.Y, hi = lo + (across ? room.W : room.H) - 1;
            if (step > 0)
            {
                for (var t = hi; t >= lo; t--)
                    if (across ? room.Floor(t, line) : room.Floor(line, t))
                        return t;
            }
            else
            {
                for (var t = lo; t <= hi; t++)
                    if (across ? room.Floor(t, line) : room.Floor(line, t))
                        return t;
            }
            return step > 0 ? lo : hi;
        }

        private static int Edge(Room room, bool across, int start, int step)
        {
            var best = step > 0 ? int.MaxValue : int.MinValue;
            for (var k = 0; k < Lane; k++)
            {
                var e = LaneEdge(room, across, start + k, step);
                best = step > 0 ? Math.Min(best, e) : Math.Max(best, e);
            }
            return best;
        }
    }
}
