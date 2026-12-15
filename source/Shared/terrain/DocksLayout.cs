using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Deadwater Docks, laid out anew each visit: Exalted Sanctum's DeadwaterDocksMapGenerator
    // (AGPL-3.0, as this repository) over its rooms (rooms/DocksRooms.cs). A string of seven islands
    // and ships from the spawn island to the Pirate King's ship, then side rooms off any but the
    // last: the booty room, a wreck and more islands, 17 or 18 in all. They join by wooden walkways
    // three squares wide over the sea; round the land lies water, then deep water no one wades,
    // then cave wall. The Pirate King's ship keeps open sea round it, which it sinks into.
    public static class DocksLayout
    {
        public const int Width = 256, Height = 256;
        public const int Route = 7;
        public const int MinRooms = 17, MaxRooms = 18;
        public const int Deepest = 9;
        public const int Lane = 3;
        public const int Clearance = 2;
        public const double WaterTo = 4, DarkTo = 6, CaveTo = 7;
        public const int Edge = 8;
        public const int BannerStep = 10;
        public const string Water = "Docks Water", Dark = "Docks Dark Water", Clean = "Docks Water Clean";
        public const string CaveGround = "Composite", Cave = "Docks Cave Wall", Banner = "Docks Banner", VoidCell = "!";
        public const string Jon = "Jon Bilgewater the Pirate King", Booty = "Bilgewater's Booty";
        public const string Cowardice = "Portal of Cowardice", Cannon = "Docks Cannon";
        public const string Sand = "Docks Sand", DarkSand = "Docks Dark Sand";
        public const int CrabDistance = 25;

        public enum Kind { Spawn, Route, Boss, Booty, Wreck, Side }

        public sealed class Summary
        {
            public int Rooms, Walkways, RouteRooms, Deepest, Seed, Attempt;
            public int SpawnX, SpawnY, JonX = -1, JonY = -1, BootyX = -1, BootyY = -1;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly Dictionary<(int, int), double> CannonAngles = new Dictionary<(int, int), double>();
            // bare sand at least CrabDistance from the spawn, where the Calamity Crab may start
            public readonly List<(int x, int y)> CrabSand = new List<(int, int)>();
        }

        private sealed class Placed
        {
            public DocksRoom Room;
            public Kind Kind;
            public int X, Y;
            public int Depth;
            public readonly HashSet<char> Sides = new HashSet<char>();
            public int Degree;
            public int L0 => X + Room.LandX0;
            public int T0 => Y + Room.LandY0;
            public int L1 => X + Room.LandX1;
            public int T1 => Y + Room.LandY1;
        }

        private sealed class Walkway
        {
            public Placed A, B;
            public char Side;
            public int Start;
            public readonly List<int[]> Tiles = new List<int[]>();
        }

        private sealed class Layout
        {
            public readonly List<Placed> Rooms = new List<Placed>();
            public readonly List<Walkway> Walks = new List<Walkway>();
            public readonly int[,] Claim = new int[Width, Height];
        }

        private static readonly char[] Sides = { 'N', 'S', 'W', 'E' };

        private static char Opposite(char side) => side switch { 'N' => 'S', 'S' => 'N', 'W' => 'E', _ => 'W' };

        private static bool Land(string ground) =>
            ground.Length > 0 && ground != VoidCell && ground != Water && ground != Dark && ground != Clean;

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var layout = Build(random);
                if (layout == null)
                    continue;
                var grid = Paint(layout, out summary);
                summary.Seed = seed;
                summary.Attempt = attempt;
                return grid;
            }
            throw new InvalidOperationException("The Deadwater Docks found no layout for seed " + seed + ".");
        }

        private static T Pick<T>(IList<T> list, Random random) => list[random.Next(list.Count)];

        private static Layout Build(Random random)
        {
            var layout = new Layout();
            var spawn = new Placed { Room = Pick(DocksRooms.Spawns, random), Kind = Kind.Spawn };
            int sw = spawn.Room.LandX1 - spawn.Room.LandX0, sh = spawn.Room.LandY1 - spawn.Room.LandY0;
            spawn.X = Edge + random.Next(Width - 2 * Edge - sw) - spawn.Room.LandX0;
            spawn.Y = Edge + random.Next(Height - 2 * Edge - sh) - spawn.Room.LandY0;
            if (!Fits(layout, spawn))
                return null;
            Add(layout, spawn);

            var unused = new List<DocksRoom>(DocksRooms.Rooms);
            var parent = spawn;
            for (var i = 0; i < Route; i++)
            {
                Placed next = null;
                for (var tries = 0; tries < 30 && next == null; tries++)
                    next = Attach(layout, parent, Pick(unused, random), Kind.Route, random);
                if (next == null)
                    return null;
                unused.Remove(next.Room);
                parent = next;
            }
            Placed boss = null;
            for (var tries = 0; tries < 30 && boss == null; tries++)
                boss = Attach(layout, parent, Pick(DocksRooms.Bosses, random), Kind.Boss, random);
            if (boss == null)
                return null;

            var side = random.Next(MinRooms, MaxRooms + 1) - 2 - Route;
            var extra = new List<(DocksRoom room, Kind kind)>
            {
                (Pick(DocksRooms.Booties, random), Kind.Booty),
                (Pick(DocksRooms.Wrecks, random), Kind.Wreck)
            };
            for (var i = 2; i < side; i++)
            {
                var room = Pick(unused, random);
                unused.Remove(room);
                extra.Add((room, Kind.Side));
            }
            foreach (var (room, kind) in extra)
            {
                Placed placed = null;
                for (var tries = 0; tries < 60 && placed == null; tries++)
                {
                    var from = Pick(layout.Rooms, random);
                    if (from.Kind == Kind.Boss || from.Kind == Kind.Booty || from.Kind == Kind.Wreck || from.Depth >= Deepest)
                        continue;
                    placed = Attach(layout, from, room, kind, random);
                }
                if (placed == null)
                    return null;
            }
            return layout;
        }

        private static void Add(Layout layout, Placed room)
        {
            layout.Rooms.Add(room);
            var id = layout.Rooms.Count;
            for (var y = 0; y < room.Room.Height; y++)
                for (var x = 0; x < room.Room.Width; x++)
                    if (room.Room.Ground(x, y).Length > 0)
                        layout.Claim[room.X + x, room.Y + y] = id;
        }

        private static bool Fits(Layout layout, Placed room)
        {
            if (room.L0 < Edge || room.T0 < Edge || room.L1 >= Width - Edge || room.T1 >= Height - Edge)
                return false;
            if (room.X < 0 || room.Y < 0 || room.X + room.Room.Width > Width || room.Y + room.Room.Height > Height)
                return false;
            foreach (var other in layout.Rooms)
            {
                var gap = Math.Max(Math.Max(other.L0 - room.L1, room.L0 - other.L1), Math.Max(other.T0 - room.T1, room.T0 - other.T1)) - 1;
                if (gap < Clearance)
                    return false;
                if (other.Kind == Kind.Boss && NearVoid(other, room))
                    return false;
                if (room.Kind == Kind.Boss && NearVoid(room, other))
                    return false;
            }
            for (var y = 0; y < room.Room.Height; y++)
                for (var x = 0; x < room.Room.Width; x++)
                    if (room.Room.Ground(x, y).Length > 0 && layout.Claim[room.X + x, room.Y + y] != 0)
                        return false;
            for (var y = room.T0 - 1; y <= room.T1 + 1; y++)
                for (var x = room.L0 - 1; x <= room.L1 + 1; x++)
                    if (layout.Claim[x, y] == -1)
                        return false;
            return true;
        }

        private static bool NearVoid(Placed ship, Placed room)
        {
            var reach = (int)Math.Ceiling(CaveTo);
            for (var y = 0; y < ship.Room.Height; y++)
                for (var x = 0; x < ship.Room.Width; x++)
                {
                    if (ship.Room.Ground(x, y) != VoidCell)
                        continue;
                    int mx = ship.X + x, my = ship.Y + y;
                    if (mx >= room.L0 - reach && mx <= room.L1 + reach && my >= room.T0 - reach && my <= room.T1 + reach)
                        return true;
                }
            return false;
        }

        private static int Depth(DocksRoom room, char side, int line)
        {
            var across = side == 'W' || side == 'E';
            int lo = across ? room.LandX0 : room.LandY0, hi = across ? room.LandX1 : room.LandY1;
            for (var d = 0; d <= hi - lo; d++)
            {
                var t = side == 'E' || side == 'S' ? hi - d : lo + d;
                var g = across ? room.Ground(t, line) : room.Ground(line, t);
                if (Land(g))
                    return d;
            }
            return -1;
        }

        private static Placed Attach(Layout layout, Placed from, DocksRoom piece, Kind kind, Random random)
        {
            if (from.Degree >= 4)
                return null;
            var room = new Placed { Room = piece, Kind = kind, Depth = from.Depth + 1 };
            for (var tries = 0; tries < 8; tries++)
            {
                var side = Sides[random.Next(Sides.Length)];
                var back = Opposite(side);
                if (from.Sides.Contains(side))
                    continue;
                int[] mine = from.Room.Doors[side], theirs = piece.Doors[back];
                if (mine.Length == 0 || theirs.Length == 0)
                    continue;
                int sm = Middle(mine, random), st = theirs[random.Next(theirs.Length)];
                var across = side == 'W' || side == 'E';
                var lane = (across ? from.T0 : from.L0) + sm;
                var lengths = kind == Kind.Boss ? DocksRooms.BossWalkLengths : DocksRooms.WalkLengths;
                var length = lengths[random.Next(lengths.Length)];
                int deepMine = 0, deepTheirs = 0;
                for (var k = 0; k < Lane; k++)
                {
                    deepMine = Math.Max(deepMine, Depth(from.Room, side, (across ? from.Room.LandY0 : from.Room.LandX0) + sm + k));
                    deepTheirs = Math.Max(deepTheirs, Depth(piece, back, (across ? piece.LandY0 : piece.LandX0) + st + k));
                }
                var gap = Math.Max(1, length - deepMine - deepTheirs);
                if (across)
                {
                    room.Y = lane - st - piece.LandY0;
                    room.X = side == 'E' ? from.L1 + 1 + gap - piece.LandX0 : from.L0 - 1 - gap - piece.LandX1;
                }
                else
                {
                    room.X = lane - st - piece.LandX0;
                    room.Y = side == 'S' ? from.T1 + 1 + gap - piece.LandY0 : from.T0 - 1 - gap - piece.LandY1;
                }
                if (!Fits(layout, room))
                    continue;
                var walk = Lay(layout, from, room, side, lane);
                if (walk == null)
                    continue;
                Add(layout, room);
                layout.Walks.Add(walk);
                foreach (var t in walk.Tiles)
                    layout.Claim[t[0], t[1]] = -1;
                from.Sides.Add(side);
                room.Sides.Add(back);
                from.Degree++;
                room.Degree++;
                return room;
            }
            return null;
        }

        private static int Middle(int[] doors, Random random)
        {
            var sorted = new List<int>(doors);
            var mid = (doors[0] + doors[doors.Length - 1]) / 2;
            sorted.Sort((a, b) => Math.Abs(a - mid).CompareTo(Math.Abs(b - mid)));
            return sorted[random.Next(Math.Min(3, sorted.Count))];
        }

        private static Walkway Lay(Layout layout, Placed a, Placed b, char side, int start)
        {
            var walk = new Walkway { A = a, B = b, Side = side, Start = start };
            var across = side == 'W' || side == 'E';
            var step = side == 'E' || side == 'S' ? 1 : -1;
            for (var k = 0; k < Lane; k++)
            {
                var line = start + k;
                int ea = Outer(a, side, line), eb = Outer(b, Opposite(side), line);
                if (ea < 0 || eb < 0)
                    return null;
                for (var t = ea + step; t != eb; t += step)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (x < 0 || y < 0 || x >= Width || y >= Height)
                        return null;
                    if (layout.Claim[x, y] != 0)
                        return null;
                    walk.Tiles.Add(new[] { x, y, k });
                }
            }
            if (walk.Tiles.Count == 0)
                return null;
            foreach (var t in walk.Tiles)
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        int x = t[0] + dx, y = t[1] + dy;
                        if (x < 0 || y < 0 || x >= Width || y >= Height)
                            return null;
                        var c = layout.Claim[x, y];
                        if (c == -1)
                            return null;
                        if (c > 0)
                        {
                            var owner = layout.Rooms[c - 1];
                            if (owner != a && x >= owner.L0 && x <= owner.L1 && y >= owner.T0 && y <= owner.T1)
                                return null;
                        }
                    }
            foreach (var other in layout.Rooms)
            {
                if (other == a)
                    continue;
                foreach (var t in walk.Tiles)
                    if (t[0] >= other.L0 - 1 && t[0] <= other.L1 + 1 && t[1] >= other.T0 - 1 && t[1] <= other.T1 + 1)
                        return null;
            }
            return walk;
        }

        private static int Outer(Placed room, char side, int line)
        {
            var across = side == 'W' || side == 'E';
            var local = line - (across ? room.Y : room.X);
            if (local < 0 || local >= (across ? room.Room.Height : room.Room.Width))
                return -1;
            var d = Depth(room.Room, side, local);
            if (d < 0)
                return -1;
            return side switch
            {
                'E' => room.L1 - d,
                'W' => room.L0 + d,
                'S' => room.T1 - d,
                _ => room.T0 + d,
            };
        }

        private static RoomLayouts.Grid Paint(Layout layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var hollow = new bool[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Walkways = layout.Walks.Count };
            foreach (var room in layout.Rooms)
            {
                for (var y = 0; y < room.Room.Height; y++)
                    for (var x = 0; x < room.Room.Width; x++)
                    {
                        string g = room.Room.Ground(x, y), o = room.Room.Object(x, y);
                        int mx = room.X + x, my = room.Y + y;
                        if (g == VoidCell)
                        {
                            hollow[mx, my] = true;
                            continue;
                        }
                        if (g.Length == 0)
                            continue;
                        ground[mx, my] = g;
                        objects[mx, my] = o.Length > 0 ? o : null;
                    }
                foreach (var c in room.Room.Cannons)
                    summary.CannonAngles[(room.X + c[0], room.Y + c[1])] = c[2];
                summary.RoomSpots.Add(new[] { room.X + room.Room.SpotX, room.Y + room.Room.SpotY });
                summary.RoomNames.Add(room.Room.Name);
                summary.Deepest = Math.Max(summary.Deepest, room.Depth);
                if (room.Kind == Kind.Route)
                    summary.RouteRooms++;
            }
            foreach (var walk in layout.Walks)
            {
                var across = walk.Side == 'W' || walk.Side == 'E';
                var kind = across ? "Docks Horizontal Wood Hallway " : "Docks Vertical Wood Hallway ";
                foreach (var t in walk.Tiles)
                {
                    ground[t[0], t[1]] = kind + "LMR"[t[2]];
                    objects[t[0], t[1]] = null;
                }
                if (walk.B.Kind != Kind.Boss)
                    continue;
                var step = walk.Side == 'E' || walk.Side == 'S' ? 1 : -1;
                foreach (var k in new[] { 0, Lane - 1 })
                {
                    int line = walk.Start + k, at = Outer(walk.B, Opposite(walk.Side), line) - step;
                    foreach (var t in new[] { at, at - step * BannerStep })
                    {
                        int x = across ? t : line, y = across ? line : t;
                        if (ground[x, y] != null && ground[x, y].StartsWith(kind))
                            objects[x, y] = Banner;
                    }
                }
            }

            // the sea round the land: water, then deep water, then cave wall
            var distance = new double[Width, Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    distance[x, y] = double.MaxValue;
            var reach = (int)Math.Ceiling(CaveTo);
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (ground[x, y] == null || !Seeds(hollow, x, y))
                        continue;
                    for (var dy = -reach; dy <= reach; dy++)
                        for (var dx = -reach; dx <= reach; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || ground[nx, ny] != null || hollow[nx, ny])
                                continue;
                            var d = Math.Sqrt(dx * dx + dy * dy);
                            if (d < distance[nx, ny])
                                distance[nx, ny] = d;
                        }
                }
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (ground[x, y] != null || hollow[x, y])
                        continue;
                    var d = distance[x, y];
                    if (d <= WaterTo)
                        ground[x, y] = Water;
                    else if (d <= DarkTo)
                        ground[x, y] = Dark;
                    else if (d <= CaveTo)
                    {
                        ground[x, y] = CaveGround;
                        objects[x, y] = Cave;
                    }
                }
            var close = new List<(int, int)>();
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (ground[x, y] != null)
                        continue;
                    var open = false;
                    for (var dy = -1; dy <= 1 && !open; dy++)
                        for (var dx = -1; dx <= 1 && !open; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                                continue;
                            var g = ground[nx, ny];
                            open = g == Water || g == Dark || (g != null && g.StartsWith("Docks ") && g.Contains("Hallway"));
                        }
                    if (open)
                        close.Add((x, y));
                }
            foreach (var (x, y) in close)
            {
                ground[x, y] = CaveGround;
                objects[x, y] = Cave;
            }

            var grid = new RoomLayouts.Grid(Width, Height);
            int spawnX = -1, spawnY = -1;
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    grid.Ground[x, y] = ground[x, y];
                    grid.Object[x, y] = objects[x, y];
                    switch (objects[x, y])
                    {
                        case Cowardice: spawnX = x; spawnY = y; break;
                        case Jon: summary.JonX = x; summary.JonY = y; break;
                        case Booty: summary.BootyX = x; summary.BootyY = y; break;
                    }
                }
            summary.SpawnX = spawnX;
            summary.SpawnY = spawnY;
            grid.Spawn.Add((spawnX, spawnY));
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var g = grid.Ground[x, y];
                    if ((g == Sand || g == DarkSand) && grid.Object[x, y] == null &&
                        (x - spawnX) * (x - spawnX) + (y - spawnY) * (y - spawnY) >= CrabDistance * CrabDistance)
                        summary.CrabSand.Add((x, y));
                }
            return grid;
        }

        private static bool Seeds(bool[,] hollow, int x, int y)
        {
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && hollow[nx, ny])
                        return false;
                }
            return true;
        }
    }
}
