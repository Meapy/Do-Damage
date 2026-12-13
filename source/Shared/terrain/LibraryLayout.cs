using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Cursed Library, laid out anew each visit: Exalted Sanctum's CursedLibraryMapGenerator
    // (AGPL-3.0, as this repository) over its rooms (rooms/LibraryRooms.cs). From the spawn a hub,
    // then a run of rooms to Avalon's, one of them a maze; four branches off the run, each ending in
    // a room with a corrupted switch. Rooms join door to door by halls five squares wide between
    // bookshelves, each room mirrored at random. The spawn room's secret wall, behind which the
    // Realm Eye waits, is left in place for CursedLibraryWorld to open.
    public static class LibraryLayout
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 3, Lane = 5, Route = 7, Branches = 4, MinRooms = 14, MaxRooms = 18;
        public const string Hall = "Library Slabs Very Dark", DoorGround = "Library Tile Dark", Shelf = "Library Bookshelf", UnderWall = "Space";
        public const string Switch = "Library Switch Corrupted", SecretWall = "Library Corrupt Flame Wall";
        public const string Boss = "Library Avalon the Archivist", Cowardice = "Portal of Cowardice";

        public enum Kind { Spawn, Hub, Plain, Maze, Switch, Boss }

        public sealed class RoomInfo
        {
            public Kind Kind;
            public string Prefab;
            public int X, Y, W, H, Distance, Degree;
        }

        public sealed class Summary
        {
            public int SpawnX, SpawnY, BossX, BossY, SecretX, SecretY, EyeX, EyeY;
            public int Attempt;
            public readonly List<(int x, int y)> Switches = new List<(int, int)>();
            public readonly List<RoomInfo> Rooms = new List<RoomInfo>();
        }

        private sealed class Door
        {
            public char Side;
            public int X, Y;
        }

        private sealed class Room
        {
            public LibraryPrefab Prefab;
            public Kind Kind;
            public int X, Y, Distance;
            public bool MirrorX, MirrorY;
            public readonly List<int> Used = new List<int>();
            public int W => Prefab.Width;
            public int H => Prefab.Height;

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return Prefab.Cell(x, y);
            }

            // a door as it lies once the room is mirrored: its side, and its first square
            public Door Local(int i)
            {
                var d = Prefab.Doors[i];
                char side = d.Side;
                int x = d.X, y = d.Y;
                var along = side == 'N' || side == 'S';
                if (MirrorX)
                {
                    side = side == 'E' ? 'W' : side == 'W' ? 'E' : side;
                    x = along ? W - 1 - (x + Lane - 1) : W - 1 - x;
                }
                if (MirrorY)
                {
                    side = side == 'N' ? 'S' : side == 'S' ? 'N' : side;
                    y = along ? H - 1 - y : H - 1 - (y + Lane - 1);
                }
                return new Door { Side = side, X = x, Y = y };
            }

            public Door OnMap(int i)
            {
                var d = Local(i);
                return new Door { Side = d.Side, X = X + d.X, Y = Y + d.Y };
            }

            public int SpotX => X + (MirrorX ? W - 1 - Prefab.SpotX : Prefab.SpotX);
            public int SpotY => Y + (MirrorY ? H - 1 - Prefab.SpotY : Prefab.SpotY);

            public bool Overlaps(int x, int y, int w, int h, int gap) =>
                X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
        }

        private sealed class Hallway
        {
            public Room From, To;
            public Door Door;
            public int Length;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hallway> Halls = new List<Hallway>();
            public Room Spawn, Boss, Maze;
        }

        private static readonly LibraryPrefab[] Hubs = Array.FindAll(LibraryRooms.Rooms, p => p.Distance == 1);
        private static readonly LibraryPrefab[] SwitchRooms = Array.FindAll(LibraryRooms.Rooms, p => p.Switches > 0 && p.Distance != 1);
        private static readonly LibraryPrefab[] Through = Array.FindAll(LibraryRooms.Rooms, p => p.Switches == 0 && p.Distance != 1 && p.Doors.Length >= 2);

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 600; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var layout = Build(random);
                if (layout == null)
                    continue;
                var grid = Paint(layout, out summary);
                summary.Attempt = attempt;
                return grid;
            }
            throw new InvalidOperationException($"The Cursed Library found no layout for seed {seed}.");
        }

        private static Layout Build(Random random)
        {
            var layout = new Layout();
            var spawnPrefab = LibraryRooms.Spawns[random.Next(LibraryRooms.Spawns.Length)];
            var spawn = new Room { Prefab = spawnPrefab, Kind = Kind.Spawn };
            spawn.X = Margin + 30 + random.Next(Width - 2 * Margin - 60 - spawn.W);
            spawn.Y = Margin + 30 + random.Next(Height - 2 * Margin - 60 - spawn.H);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<LibraryPrefab>(Through);
            var hub = Attach(layout, spawn, 0, Hubs[random.Next(Hubs.Length)], Kind.Hub, random);
            if (hub == null)
                return null;

            var mazeAt = 2 + random.Next(Route - 2);
            var prev = hub;
            for (var distance = 2; distance < Route; distance++)
            {
                var next = distance == mazeAt
                    ? AttachAny(layout, prev, new[] { LibraryRooms.Mazes[random.Next(LibraryRooms.Mazes.Length)] }, Kind.Maze, random, null)
                    : AttachAny(layout, prev, unused.ToArray(), Kind.Plain, random, unused);
                if (next == null)
                    return null;
                if (next.Kind == Kind.Maze)
                    layout.Maze = next;
                prev = next;
            }
            var boss = AttachAny(layout, prev, LibraryRooms.Bosses, Kind.Boss, random, null);
            if (boss == null)
                return null;
            layout.Boss = boss;

            // the rooms between the run and the switch rooms, shared among the branches
            var between = random.Next(MinRooms, MaxRooms + 1) - (Route + 1) - Branches;
            var counts = new int[Branches];
            for (var i = 0; i < between; i++)
            {
                var b = random.Next(Branches);
                if (counts[b] < 3)
                    counts[b]++;
                else
                    i--;
            }
            var switchesLeft = new List<LibraryPrefab>(SwitchRooms);
            for (var b = 0; b < Branches; b++)
            {
                Room root;
                if (b == 0 && layout.Maze != null)
                    root = layout.Maze;
                else
                {
                    var roots = layout.Rooms.FindAll(r => (r.Kind == Kind.Hub || r.Kind == Kind.Plain || r.Kind == Kind.Maze) &&
                                                          r.Distance < Route && FreeDoors(r).Count > 0);
                    if (roots.Count == 0)
                        return null;
                    root = roots[random.Next(roots.Count)];
                }
                var at = root;
                for (var k = 0; k < counts[b]; k++)
                {
                    at = AttachAny(layout, at, unused.ToArray(), Kind.Plain, random, unused);
                    if (at == null)
                        return null;
                }
                if (switchesLeft.Count == 0)
                    switchesLeft.AddRange(SwitchRooms);
                if (AttachAny(layout, at, switchesLeft.ToArray(), Kind.Switch, random, switchesLeft) == null)
                    return null;
            }
            // no dead ends but the switch rooms
            foreach (var r in layout.Rooms)
                if (r.Kind == Kind.Plain && r.Used.Count < 2)
                    return null;
            return layout;
        }

        private static List<int> FreeDoors(Room room)
        {
            var free = new List<int>();
            for (var i = 0; i < room.Prefab.Doors.Length; i++)
                if (!room.Used.Contains(i))
                    free.Add(i);
            return free;
        }

        private static Room AttachAny(Layout layout, Room from, LibraryPrefab[] prefabs, Kind kind, Random random, List<LibraryPrefab> unused)
        {
            if (prefabs.Length == 0)
            {
                if (unused == null)
                    return null;
                unused.AddRange(kind == Kind.Switch ? SwitchRooms : Through);
                prefabs = unused.ToArray();
            }
            var doors = FreeDoors(from);
            for (var tries = 0; tries < 24 && doors.Count > 0; tries++)
            {
                var door = doors[random.Next(doors.Count)];
                var prefab = prefabs[random.Next(prefabs.Length)];
                var room = Attach(layout, from, door, prefab, kind, random);
                if (room == null)
                    continue;
                unused?.Remove(prefab);
                return room;
            }
            return null;
        }

        private static char Opposite(char side) => side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'E' ? 'W' : 'E';

        private static Room Attach(Layout layout, Room from, int fromDoor, LibraryPrefab prefab, Kind kind, Random random)
        {
            var d = from.OnMap(fromDoor);
            var want = Opposite(d.Side);
            for (var tries = 0; tries < 8; tries++)
            {
                var room = new Room
                {
                    Prefab = prefab, Kind = kind, Distance = from.Distance + 1,
                    MirrorX = random.Next(2) == 0, MirrorY = random.Next(2) == 0
                };
                var options = new List<int>();
                for (var i = 0; i < prefab.Doors.Length; i++)
                    if (room.Local(i).Side == want)
                        options.Add(i);
                if (options.Count == 0)
                    continue;
                var mine = options[random.Next(options.Count)];
                var c = room.Local(mine);
                var len = LibraryRooms.HallLengths[random.Next(LibraryRooms.HallLengths.Length)];
                int hx, hy, hw, hh;
                switch (d.Side)
                {
                    case 'N':
                        room.X = d.X - c.X; room.Y = d.Y - len - 1 - c.Y;
                        hx = d.X - 1; hy = d.Y - len; hw = Lane + 2; hh = len;
                        break;
                    case 'S':
                        room.X = d.X - c.X; room.Y = d.Y + len + 1 - c.Y;
                        hx = d.X - 1; hy = d.Y + 1; hw = Lane + 2; hh = len;
                        break;
                    case 'E':
                        room.X = d.X + len + 1 - c.X; room.Y = d.Y - c.Y;
                        hx = d.X + 1; hy = d.Y - 1; hw = len; hh = Lane + 2;
                        break;
                    default:
                        room.X = d.X - len - 1 - c.X; room.Y = d.Y - c.Y;
                        hx = d.X - len; hy = d.Y - 1; hw = len; hh = Lane + 2;
                        break;
                }
                if (!Inside(room.X, room.Y, room.W, room.H))
                    continue;
                var clash = false;
                foreach (var other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1) || other.Overlaps(hx, hy, hw, hh, 0))
                    {
                        clash = true;
                        break;
                    }
                if (!clash)
                    foreach (var h in layout.Halls)
                    {
                        var (ox, oy, ow, oh) = HallBox(h);
                        if (ox - 1 < hx + hw && hx < ox + ow + 1 && oy - 1 < hy + hh && hy < oy + oh + 1 || room.Overlaps(ox, oy, ow, oh, 1))
                        {
                            clash = true;
                            break;
                        }
                    }
                if (clash)
                    continue;
                from.Used.Add(fromDoor);
                room.Used.Add(mine);
                layout.Rooms.Add(room);
                layout.Halls.Add(new Hallway { From = from, To = room, Door = d, Length = len });
                return room;
            }
            return null;
        }

        private static (int x, int y, int w, int h) HallBox(Hallway h)
        {
            var d = h.Door;
            return d.Side switch
            {
                'N' => (d.X - 1, d.Y - h.Length, Lane + 2, h.Length),
                'S' => (d.X - 1, d.Y + 1, Lane + 2, h.Length),
                'E' => (d.X + 1, d.Y - 1, h.Length, Lane + 2),
                _ => (d.X - h.Length, d.Y - 1, h.Length, Lane + 2),
            };
        }

        private static bool Inside(int x, int y, int w, int h) => x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;

        private static RoomLayouts.Grid Paint(Layout layout, out Summary summary)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            summary = new Summary();
            foreach (var room in layout.Rooms)
                for (var y = room.Y; y < room.Y + room.H; y++)
                    for (var x = room.X; x < room.X + room.W; x++)
                    {
                        var c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0)
                            continue;
                        g.Ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        g.Object[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            foreach (var room in layout.Rooms)
                foreach (var i in room.Used)
                {
                    var d = room.OnMap(i);
                    var along = d.Side == 'N' || d.Side == 'S';
                    for (var k = 0; k < Lane; k++)
                    {
                        int x = d.X + (along ? k : 0), y = d.Y + (along ? 0 : k);
                        g.Ground[x, y] = DoorGround;
                        g.Object[x, y] = null;
                    }
                }
            foreach (var h in layout.Halls)
            {
                var (hx, hy, hw, hh) = HallBox(h);
                var along = h.Door.Side == 'N' || h.Door.Side == 'S';
                for (var y = hy; y < hy + hh; y++)
                    for (var x = hx; x < hx + hw; x++)
                    {
                        var side = along ? x == hx || x == hx + hw - 1 : y == hy || y == hy + hh - 1;
                        g.Ground[x, y] = side ? UnderWall : Hall;
                        g.Object[x, y] = side ? Shelf : null;
                    }
            }

            var bp = layout.Boss;
            g.Object[bp.SpotX, bp.SpotY] = null;
            int bossX = bp.X + (bp.W - 1) / 2, bossY = bp.Y + (bp.H - 1) / 2;
            g.Object[bossX, bossY] = Boss;

            // the spawn rooms aren't mirrored: the secret wall and the eye's place as drawn
            var s = layout.Spawn;
            summary.SecretX = s.X + s.Prefab.SecretX;
            summary.SecretY = s.Y + s.Prefab.SecretY;
            g.Ground[summary.SecretX, summary.SecretY] = Hall;
            g.Object[summary.SecretX, summary.SecretY] = SecretWall;
            summary.EyeX = s.X + s.Prefab.EyeX;
            summary.EyeY = s.Y + s.Prefab.EyeY;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            g.Object[s.SpotX, s.SpotY] = Cowardice;
            g.Spawn.Add((s.SpotX, s.SpotY));
            summary.BossX = bossX;
            summary.BossY = bossY;

            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    if (g.Object[x, y] == Switch)
                        summary.Switches.Add((x, y));
            foreach (var r in layout.Rooms)
                summary.Rooms.Add(new RoomInfo
                {
                    Kind = r.Kind, Prefab = r.Prefab.Name, X = r.X, Y = r.Y, W = r.W, H = r.H, Distance = r.Distance,
                    Degree = layout.Halls.FindAll(h => h.From == r || h.To == r).Count
                });
            return g;
        }
    }
}
