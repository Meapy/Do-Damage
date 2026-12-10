using Shared.terrain.rooms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.terrain
{
    // Davy Jones' Locker, laid out anew each visit as Exalted Sanctum lays it out
    // (DavyJonesMapGenerator): the ship's halls, eight wide and striped dark to light, join some of
    // the points of a 4 by 4 grid in a tree (8 to 10 of them), with dead-end stubs; the rooms dock
    // onto the halls' walls, each by one door two cells wide: Davy's cabin, the start room (where
    // players arrive, the Purple Key in it) and 15 or 16 others. Every room's door is locked by a
    // colour: four rooms purple, four or five green, three to five red, the rest yellow, and Davy's
    // cabin yellow. Each colour's key lies in a room of the colour before it (the Green Key in a
    // purple room, and so on); picking a key up opens every door of its colour (BehaviorDb.DavyJones).
    // About one other room in seven holds a Sunken Treasure. The halls' walls are dressed with
    // panels, maps, crates and barrels, and the halls' monsters spread along them.
    public static class LockerLayout
    {
        public const int Width = 256, Height = 256, HallW = 8;
        public const string UnderWall = "Space", Wall = "GhostShip Wall", Column = "GhostShip Column";
        public const string Dark = "GhostGround Dark", Mid = "GhostGround Mid", Light = "GhostGround Light";
        public const string Boss = "Davy Jones", Treasure = "Sunken Treasure", Barrel = "GhostShip Barrel";
        private const double TreasureChance = 4.0 / 27;
        private const double HallEnemiesPerTile = 382.0 / 5788;
        private static readonly string[] Stripe = { Dark, Dark, Mid, Light, Light, Mid, Dark, Dark };
        public static readonly string[] KeyNames = { "Purple Key", "Green Key", "Red Key", "Yellow Key" };
        public static readonly string[] DoorNames = { "GhostShip PurpleDoor", "GhostShip GreenDoor", "GhostShip RedDoor", "GhostShip YellowDoor" };
        public const string Colours = "PGRY";
        private static readonly HashSet<string> Dressing = new HashSet<string>
        {
            "Ghost Ship Crate", Barrel, "GhostShip Stool", "GhostShip Weapons", "GhostShip Bones", "Ghost Small Candle", "Ghost Puddle"
        };

        private sealed class Room
        {
            public LockerPrefab Prefab;
            public int X, Y;
            public char Colour, Side;
            public string Kind;
            public int DoorX, DoorY;
            public bool HasKey;

            // the door's two cells, left one first
            public (int x, int y)[] DoorTiles()
            {
                var across = Side == 'S' || Side == 'N';
                var a = (DoorX, DoorY);
                var b = across ? (DoorX + 1, DoorY) : (DoorX, DoorY + 1);
                return Side == 'N' ? new[] { b, a } : new[] { a, b };
            }
        }

        private sealed class Seg
        {
            public bool Horizontal, Stub, StubUp, StubDown;
            public int X, Y, Len;
        }

        private sealed class Placed
        {
            public string Name;
            public float X, Y;
        }

        public static RoomLayouts.Grid Generate(int seed)
        {
            for (var attempt = 0; attempt <= 200; attempt++)
            {
                var g = TryGenerate(unchecked(seed + attempt * 7919));
                if (g != null)
                    return g;
            }
            return null;
        }

        private static RoomLayouts.Grid TryGenerate(int seed)
        {
            var random = new Random(seed);
            var g = new RoomLayouts.Grid(Width, Height);
            var ground = g.Ground;
            var objects = g.Object;
            var hall = new bool[Width, Height];
            var used = new bool[Width, Height];
            var rooms = new List<Room>();
            var placedObjects = new List<Placed>();

            // the halls: a tree over a 4 by 4 grid of points
            var nx = new int[4];
            var ny = new int[4];
            nx[0] = 34 + random.Next(6);
            ny[0] = 52 + random.Next(6);
            for (var i = 1; i < 4; i++)
            {
                nx[i] = nx[i - 1] + 40 + random.Next(11);
                ny[i] = ny[i - 1] + 34 + random.Next(9);
            }
            var inTree = new bool[4, 4];
            var segs = new List<Seg>();
            int ci = random.Next(4), cj = 1 + random.Next(2);
            inTree[ci, cj] = true;
            int want = 8 + random.Next(3), have = 1;
            var ways = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            while (have < want)
            {
                var options = new List<(int i, int j, int a, int b)>();
                for (var i = 0; i < 4; i++)
                    for (var j = 0; j < 4; j++)
                    {
                        if (!inTree[i, j])
                            continue;
                        foreach (var (dx, dy) in ways)
                        {
                            int a = i + dx, b = j + dy;
                            if (a < 0 || b < 0 || a > 3 || b > 3 || inTree[a, b])
                                continue;
                            options.Add((i, j, a, b));
                        }
                    }
                if (options.Count == 0)
                    break;
                var o = options[random.Next(options.Count)];
                inTree[o.a, o.b] = true;
                have++;
                int i0 = Math.Min(o.i, o.a), j0 = Math.Min(o.j, o.b), i1 = Math.Max(o.i, o.a), j1 = Math.Max(o.j, o.b);
                if (j0 == j1)
                    segs.Add(new Seg { Horizontal = true, X = nx[i0], Y = ny[j0], Len = nx[i1] - nx[i0] + HallW });
                else
                    segs.Add(new Seg { Horizontal = false, X = nx[i0], Y = ny[j0], Len = ny[j1] - ny[j0] + HallW });
            }
            for (var i = 0; i < 4; i++)
                for (var j = 0; j < 4; j++)
                {
                    if (!inTree[i, j])
                        continue;
                    var up = j > 0 && inTree[i, j - 1] && Linked(segs, nx[i], ny[j - 1], nx[i], ny[j]);
                    var down = j < 3 && inTree[i, j + 1] && Linked(segs, nx[i], ny[j], nx[i], ny[j + 1]);
                    if (!up && random.NextDouble() < 0.45)
                    {
                        var len = 12 + random.Next(10);
                        segs.Add(new Seg { Horizontal = false, X = nx[i], Y = ny[j] - len, Len = len + HallW, Stub = true, StubUp = true });
                    }
                    else if (!down && j >= 2 && random.NextDouble() < 0.35)
                    {
                        var len = 10 + random.Next(8);
                        segs.Add(new Seg { Horizontal = false, X = nx[i], Y = ny[j], Len = len + HallW, Stub = true, StubDown = true });
                    }
                }

            foreach (var s in segs)
                for (var a = 0; a < s.Len; a++)
                    for (var b = 0; b < HallW; b++)
                    {
                        int x = s.Horizontal ? s.X + a : s.X + b, y = s.Horizontal ? s.Y + b : s.Y + a;
                        if (x < 2 || y < 2 || x >= Width - 2 || y >= Height - 2)
                            return null;
                        if (!hall[x, y])
                            ground[x, y] = Stripe[b];
                        hall[x, y] = true;
                    }
            for (var x = 1; x < Width - 1; x++)
                for (var y = 1; y < Height - 1; y++)
                {
                    if (hall[x, y])
                    {
                        used[x, y] = true;
                        continue;
                    }
                    for (var dx = -1; dx <= 1 && !used[x, y]; dx++)
                        for (var dy = -1; dy <= 1; dy++)
                            if (hall[x + dx, y + dy])
                            {
                                used[x, y] = true;
                                ground[x, y] = UnderWall;
                                objects[x, y] = Wall;
                                break;
                            }
                }
            var hallTiles = 0;
            foreach (var h in hall)
                if (h)
                    hallTiles++;

            // where a room can dock: straight stretches of the halls' walls, by the side the room's door faces
            var south = new List<(int, int)>();
            var east = new List<(int, int)>();
            var west = new List<(int, int)>();
            var north = new List<(int, int)>();
            foreach (var s in segs)
            {
                if (s.Horizontal)
                {
                    for (var x = s.X + HallW + 3; x + 4 <= s.X + s.Len - HallW - 3; x++)
                        if (Straight(hall, x - 2, s.Y - 1, 6, true))
                            south.Add((x, s.Y - 1));
                }
                else if (s.StubUp)
                    south.Add((s.X + 3, s.Y - 1));
                else if (s.StubDown)
                    north.Add((s.X + 3, s.Y + s.Len));
                if (!s.Horizontal && !s.Stub)
                    for (var y = s.Y + HallW + 2; y + 3 <= s.Y + s.Len - HallW - 2; y++)
                    {
                        if (Straight(hall, s.X - 1, y - 1, 4, false))
                            east.Add((s.X - 1, y));
                        if (Straight(hall, s.X + HallW, y - 1, 4, false))
                            west.Add((s.X + HallW, y));
                    }
            }
            RoomLayouts.Shuffle(random, south);
            RoomLayouts.Shuffle(random, east);
            RoomLayouts.Shuffle(random, west);
            RoomLayouts.Shuffle(random, north);
            var slots = new Dictionary<char, List<(int, int)>> { ['S'] = south, ['E'] = east, ['W'] = west, ['N'] = north };

            var bossPrefabs = LockerRooms.Rooms.Where(p => p.Kind == "Boss").ToArray();
            var startPrefabs = LockerRooms.Rooms.Where(p => p.Kind == "Start").ToList();
            var roomPrefabs = LockerRooms.Rooms.Where(p => p.Kind == "Room").ToArray();
            if (!PlaceOne(bossPrefabs[random.Next(bossPrefabs.Length)], slots, used, rooms, "Boss", 'Y'))
                return null;
            RoomLayouts.Shuffle(random, startPrefabs);
            if (!startPrefabs.Any(sp => PlaceOne(sp, slots, used, rooms, "Start", 'P')))
                return null;
            var target = 15 + random.Next(2);
            var tries = 0;
            while (rooms.Count - 2 < target && tries++ < 400)
                PlaceOne(roomPrefabs[random.Next(roomPrefabs.Length)], slots, used, rooms, "Room", ' ');
            var count = rooms.Count - 2;
            if (count < 12)
                return null;

            var normal = rooms.Where(r => r.Kind == "Room").ToList();
            RoomLayouts.Shuffle(random, normal);
            int purple = 4, green = Math.Min(4 + random.Next(2), count - 4 - 3 - 2), red = Math.Min(3 + random.Next(3), count - 4 - green - 2);
            for (var k = 0; k < normal.Count; k++)
                normal[k].Colour = k < purple ? 'P' : k < purple + green ? 'G' : k < purple + green + red ? 'R' : 'Y';

            (float x, float y) bossSpot = default, spawnSpot = default;
            foreach (var r in rooms)
            {
                var p = r.Prefab;
                for (var y = 0; y < p.Height; y++)
                    for (var x = 0; x < p.Width; x++)
                    {
                        var cell = p.Cell(x, y);
                        if (cell == "|")
                            continue;
                        var parts = cell.Split('|');
                        ground[r.X + x, r.Y + y] = parts[0].Length > 0 ? parts[0] : Dark;
                        objects[r.X + x, r.Y + y] = parts[1].Length > 0 ? parts[1] : null;
                    }
                foreach (var (tx, ty) in r.DoorTiles())
                {
                    ground[tx, ty] = Dark;
                    objects[tx, ty] = null;
                }
                Open(r, ground, objects);
                foreach (var o in p.Objects)
                {
                    var at = o.IndexOf('@');
                    var pt = Prefab.Point(o.Substring(at + 1));
                    placedObjects.Add(new Placed { Name = o.Substring(0, at), X = r.X + pt.x, Y = r.Y + pt.y });
                }
                if (r.Kind == "Boss")
                {
                    var spot = Prefab.Point(p.Spot);
                    bossSpot = (r.X + spot.x, r.Y + spot.y);
                }
                if (r.Kind == "Start")
                {
                    var spot = Prefab.Point(p.Spot);
                    spawnSpot = (r.X + spot.x, r.Y + spot.y);
                }
            }

            // the keys: purple in the start room, each other in a room of the colour before it
            var start = rooms.First(r => r.Kind == "Start");
            placedObjects.Add(Key(start, 0, ground, objects));
            for (var k = 1; k < 4; k++)
            {
                var pool = normal.FindAll(r => r.Colour == Colours[k - 1] && !r.HasKey);
                if (pool.Count == 0)
                    return null;
                placedObjects.Add(Key(pool[random.Next(pool.Count)], k, ground, objects));
            }
            foreach (var r in normal)
            {
                if (r.HasKey || random.NextDouble() >= TreasureChance)
                    continue;
                var t = TreasureSpot(r, ground, objects);
                placedObjects.Add(new Placed { Name = Treasure, X = t.x, Y = t.y });
            }

            Dress(random, segs, hall, ground, objects, placedObjects);
            SpreadEnemies(random, hall, objects, start, hallTiles, placedObjects);

            // the doors, each in its room's colour (a key takes every door of its colour away)
            foreach (var r in rooms)
            {
                var c = Colours.IndexOf(r.Colour);
                var t = r.DoorTiles();
                objects[t[0].x, t[0].y] = DoorNames[c] + " Lf";
                objects[t[1].x, t[1].y] = DoorNames[c] + " Rt";
            }
            objects[(int)bossSpot.x, (int)bossSpot.y] = Boss;
            foreach (var o in placedObjects)
            {
                var spot = FreeCell((int)o.X, (int)o.Y, ground, objects);
                if (spot != null)
                    objects[spot.Value.x, spot.Value.y] = o.Name;
            }
            int sx = (int)spawnSpot.x, sy = (int)spawnSpot.y;
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                    if (Walkable(sx + dx, sy + dy, ground, objects))
                        g.Spawn.Add((sx + dx, sy + dy));
            if (g.Spawn.Count == 0)
                return null;
            return g;
        }

        private static bool Linked(List<Seg> segs, int x0, int y0, int x1, int y1) =>
            segs.Any(s => !s.Horizontal && !s.Stub && s.X == x0 && s.Y == y0 && s.Len == y1 - y0 + HallW);

        private static bool Straight(bool[,] hall, int x, int y, int n, bool horizontal)
        {
            for (var k = 0; k < n; k++)
            {
                int wx = horizontal ? x + k : x, wy = horizontal ? y : y + k;
                if (wx < 1 || wy < 1 || wx >= Width - 1 || wy >= Height - 1 || hall[wx, wy])
                    return false;
                var floorBelow = horizontal ? hall[wx, wy + 1] && !hall[wx, wy - 1] : hall[wx + 1, wy] != hall[wx - 1, wy];
                if (!floorBelow)
                    return false;
            }
            return true;
        }

        private static bool PlaceOne(LockerPrefab p, Dictionary<char, List<(int, int)>> slotsBySide, bool[,] used, List<Room> rooms, string kind, char colour)
        {
            var slots = slotsBySide[p.Side];
            for (var k = 0; k < slots.Count; k++)
            {
                var (sx, sy) = slots[k];
                int x, y, dx, dy;
                switch (p.Side)
                {
                    case 'S': x = sx - p.Door; y = sy - p.Height; dx = sx; dy = sy - 1; break;
                    case 'N': x = sx - p.Door; y = sy + 1; dx = sx; dy = sy + 1; break;
                    case 'E': x = sx - p.Width; y = sy - p.Door; dx = sx - 1; dy = sy; break;
                    default: x = sx + 1; y = sy - p.Door; dx = sx + 1; dy = sy; break;
                }
                if (!Fits(p, x, y, used))
                    continue;
                for (var a = x - 1; a <= x + p.Width; a++)
                    for (var b = y - 1; b <= y + p.Height; b++)
                        if (a >= 0 && b >= 0 && a < Width && b < Height)
                            used[a, b] = true;
                slots.RemoveAt(k);
                rooms.Add(new Room { Prefab = p, X = x, Y = y, Kind = kind, Colour = colour, Side = p.Side, DoorX = dx, DoorY = dy });
                return true;
            }
            return false;
        }

        private static bool Fits(LockerPrefab p, int x, int y, bool[,] used)
        {
            if (x < 2 || y < 2 || x + p.Width >= Width - 2 || y + p.Height >= Height - 2)
                return false;
            for (var a = x - 1; a <= x + p.Width; a++)
                for (var b = y - 1; b <= y + p.Height; b++)
                {
                    var doorEdge = p.Side == 'S' ? b == y + p.Height : p.Side == 'N' ? b == y - 1 : p.Side == 'E' ? a == x + p.Width : a == x - 1;
                    var inside = a >= x && a < x + p.Width && b >= y && b < y + p.Height;
                    if (used[a, b] && (inside || !doorEdge))
                        return false;
                }
            return true;
        }

        // the hall's wall opened in front of the door, columns either side
        private static void Open(Room r, string[,] ground, string[,] objects)
        {
            switch (r.Side)
            {
                case 'S':
                case 'N':
                {
                    var wy = r.Side == 'S' ? r.DoorY + 1 : r.DoorY - 1;
                    for (var x = r.DoorX - 1; x <= r.DoorX + 2; x++)
                    {
                        ground[x, wy] = Dark;
                        objects[x, wy] = null;
                    }
                    for (var x = r.DoorX - 2; x <= r.DoorX + 3; x += 5)
                        if (objects[x, wy] != null)
                            objects[x, wy] = Wall;
                    break;
                }
                default:
                {
                    var wx = r.Side == 'E' ? r.DoorX + 1 : r.DoorX - 1;
                    for (var y = r.DoorY; y <= r.DoorY + 1; y++)
                    {
                        ground[wx, y] = Dark;
                        objects[wx, y] = null;
                    }
                    foreach (var y in new[] { r.DoorY - 1, r.DoorY + 2 })
                        if (objects[wx, y] != null)
                            objects[wx, y] = Column;
                    break;
                }
            }
        }

        private static Placed Key(Room r, int key, string[,] ground, string[,] objects)
        {
            r.HasKey = true;
            var at = r.Prefab.Key != null ? Free(Offset(r, r.Prefab.Key), ground, objects) : FarSpot(r, ground, objects);
            return new Placed { Name = KeyNames[key], X = at.x, Y = at.y };
        }

        private static (float x, float y) Offset(Room r, string point)
        {
            var p = Prefab.Point(point);
            return (r.X + p.x, r.Y + p.y);
        }

        private static (float x, float y) TreasureSpot(Room r, string[,] ground, string[,] objects)
        {
            var p = r.Prefab;
            if (p.Treasure != null)
                return Free(Offset(r, p.Treasure), ground, objects);
            if (p.Key != null)
                return Free(Offset(r, p.Key), ground, objects);
            return FarSpot(r, ground, objects);
        }

        // across the room from its door
        private static (float x, float y) FarSpot(Room r, string[,] ground, string[,] objects)
        {
            var p = r.Prefab;
            return r.Side switch
            {
                'S' => Free((r.DoorX + 1, r.Y + 4.5f), ground, objects),
                'N' => Free((r.DoorX + 1, r.Y + p.Height - 4.5f), ground, objects),
                'E' => Free((r.X + 4.5f, r.DoorY + 1), ground, objects),
                _ => Free((r.X + p.Width - 4.5f, r.DoorY + 1), ground, objects)
            };
        }

        private static (float x, float y) Free((float x, float y) f, string[,] ground, string[,] objects)
        {
            var spot = FreeCell((int)f.x, (int)f.y, ground, objects);
            return spot == null ? f : (spot.Value.x + 0.5f, spot.Value.y + 0.5f);
        }

        private static bool Walkable(int x, int y, string[,] ground, string[,] objects) =>
            x >= 0 && y >= 0 && x < Width && y < Height && ground[x, y] != null && ground[x, y] != UnderWall && objects[x, y] == null;

        // the nearest empty floor, ring by ring out to 7 cells
        private static (int x, int y)? FreeCell(int cx, int cy, string[,] ground, string[,] objects)
        {
            for (var d = 0; d < 8; d++)
                for (var y = cy - d; y <= cy + d; y++)
                    for (var x = cx - d; x <= cx + d; x++)
                    {
                        if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != d)
                            continue;
                        if (Walkable(x, y, ground, objects))
                            return (x, y);
                    }
            return null;
        }

        // the halls' walls: runs of panels, maps and windows, with crates, barrels and the like
        // against them where the hall is quiet
        private static void Dress(Random random, List<Seg> segs, bool[,] hall, string[,] ground, string[,] objects, List<Placed> placed)
        {
            foreach (var s in segs)
                foreach (var side in s.Horizontal ? "NS" : "WE")
                {
                    var runs = side == 'N' ? LockerRooms.WallsN : side == 'S' ? LockerRooms.WallsS : side == 'W' ? LockerRooms.WallsW : LockerRooms.WallsE;
                    if (runs.Length < 3)
                        continue;
                    var n = runs.Length / 3;
                    string[] walls = null, deco = null, deco2 = null;
                    var offset = 0;
                    for (var a = 0; a < s.Len; a++)
                    {
                        if (walls == null || offset >= walls.Length)
                        {
                            var pick = random.Next(n);
                            walls = runs[3 * pick];
                            deco = runs[3 * pick + 1];
                            deco2 = runs[3 * pick + 2];
                            offset = random.Next(Math.Max(1, walls.Length / 2));
                        }
                        int fx, fy, wx, wy;
                        switch (side)
                        {
                            case 'N': fx = s.X + a; fy = s.Y; wx = fx; wy = fy - 1; break;
                            case 'S': fx = s.X + a; fy = s.Y + HallW - 1; wx = fx; wy = fy + 1; break;
                            case 'W': fx = s.X; fy = s.Y + a; wx = fx - 1; wy = fy; break;
                            default: fx = s.X + HallW - 1; fy = s.Y + a; wx = fx + 1; wy = fy; break;
                        }
                        string w = walls[offset], d = deco[offset], d2 = deco2[offset];
                        offset++;
                        var walled = !hall[wx, wy] && objects[wx, wy] != null;
                        if (objects[wx, wy] == Wall && !hall[wx, wy] && WallStraight(hall, wx, wy, side))
                            objects[wx, wy] = w;
                        if (!walled || d.Length == 0 || !Dressing.Contains(d) || !hall[fx, fy] || objects[fx, fy] != null || !QuietRow(hall, ground, fx, fy))
                            continue;
                        if (d == Barrel)
                            placed.Add(new Placed { Name = Barrel, X = fx + 0.5f, Y = fy + 0.5f });
                        else
                            objects[fx, fy] = d;
                        if (d != Barrel && d != "Ghost Ship Crate")
                            continue;
                        int bx = fx + (side == 'W' ? 1 : side == 'E' ? -1 : 0), by = fy + (side == 'N' ? 1 : side == 'S' ? -1 : 0);
                        if (hall[bx, by] && objects[bx, by] == null && (d2 == Barrel || d2 == "Ghost Ship Crate") && QuietRow(hall, ground, bx, by))
                        {
                            if (d2 == Barrel)
                                placed.Add(new Placed { Name = Barrel, X = bx + 0.5f, Y = by + 0.5f });
                            else
                                objects[bx, by] = d2;
                        }
                    }
                }
        }

        private static bool WallStraight(bool[,] hall, int wx, int wy, char side)
        {
            int ax = side == 'N' || side == 'S' ? 1 : 0, ay = 1 - ax;
            for (var k = -1; k <= 1; k++)
            {
                int x = wx + k * ax, y = wy + k * ay;
                int ix = side == 'W' ? x + 1 : side == 'E' ? x - 1 : x, iy = side == 'N' ? y + 1 : side == 'S' ? y - 1 : y;
                int ox = side == 'W' ? x - 1 : side == 'E' ? x + 1 : x, oy = side == 'N' ? y - 1 : side == 'S' ? y + 1 : y;
                if (hall[x, y] || !hall[ix, iy] || hall[ox, oy])
                    return false;
            }
            return true;
        }

        // nothing but hall and wall within two cells (no room's doorway)
        private static bool QuietRow(bool[,] hall, string[,] ground, int fx, int fy)
        {
            for (var dx = -2; dx <= 2; dx++)
                for (var dy = -2; dy <= 2; dy++)
                {
                    int x = fx + dx, y = fy + dy;
                    if (x < 0 || y < 0 || x >= Width || y >= Height)
                        return false;
                    if (!hall[x, y] && ground[x, y] != null && ground[x, y] != UnderWall)
                        return false;
                }
            return true;
        }

        // the halls' monsters, in groups of one to three, none within 14 cells of the start room's door
        private static void SpreadEnemies(Random random, bool[,] hall, string[,] objects, Room start, int hallTiles, List<Placed> placed)
        {
            var kinds = LockerRooms.HallEnemies;
            if (kinds.Length == 0)
                return;
            var spots = new List<(int x, int y)>();
            int sx = start.DoorX, sy = start.DoorY;
            for (var x = 0; x < Width; x++)
                for (var y = 0; y < Height; y++)
                    if (hall[x, y] && objects[x, y] == null && (x - sx) * (x - sx) + (y - sy) * (y - sy) > 14 * 14)
                        spots.Add((x, y));
            var count = (int)Math.Round(hallTiles * HallEnemiesPerTile);
            for (var n = 0; n < count && spots.Count > 0;)
            {
                var name = kinds[random.Next(kinds.Length)];
                var at = spots[random.Next(spots.Count)];
                var group = Math.Min(count - n, 1 + random.Next(3));
                for (var k = 0; k < group; k++, n++)
                    placed.Add(new Placed
                    {
                        Name = name,
                        X = at.x + 0.5f + (float)(random.NextDouble() * 2 - 1),
                        Y = at.y + 0.5f + (float)(random.NextDouble() * 2 - 1)
                    });
            }
        }
    }
}
