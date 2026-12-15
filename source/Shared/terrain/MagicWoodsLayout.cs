// The Magic Woods laid out anew each visit, as Exalted Sanctum lays them out (its
// realm/worlds/MagicWoodsMapGenerator.cs, AGPL-3.0, as this repository): glades from
// rooms/MagicWoodsRooms.cs joined by dirt paths, four on the way from the spawn to the Fountain
// Spirit's, 12 to 14 in all, each with its crew; a forest of trees, bushes, flowers and stones
// round them. MagicWoodsWorld runs it.
using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    public static class MagicWoodsLayout
    {
        public const int Width = 256, Height = 256;
        public const int Forest = 10;
        public const int Margin = Forest + 5;
        public const int Route = 4;
        public const int MinRooms = 12, MaxRooms = 14;
        public const string ForestGround = "Magic Woods Dirt Wall", PathGround = "Magic Woods Dirt";
        public const string Boss = "MW Fountain Spirit";
        private static readonly string[] Solids = { "Magic Woods Tree", "Magic Woods Bush Solid", "Magic Woods Flower Solid", "Magic Woods Stone Solid" };
        private static readonly int[] SolidWeights = { 6128, 5180, 4188, 3104 };
        private const int BareWeight = 2176;

        public sealed class Summary
        {
            public int Seed, Attempt, Rooms, Paths, Enemies, Solids, RouteLength;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<string> Shapes = new List<string>();
        }

        private enum Kind
        {
            Spawn,
            Plain,
            Boss
        }

        private sealed class Room
        {
            public MagicWoodsRooms.Prefab Prefab;
            public MagicWoodsRooms.Prefab Crew;
            public int Shape = -1;
            public Kind Kind;
            public int X, Y;
            public readonly HashSet<MagicWoodsRooms.Door> Used = new HashSet<MagicWoodsRooms.Door>();
            public int Depth;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                return Prefab.Cell(x, y);
            }

            public bool Floor(int mx, int my)
            {
                return Cell(mx, my).Split('|')[0].Length > 0;
            }

            public int SpotX { get { return X + Prefab.SpotX; } }
            public int SpotY { get { return Y + Prefab.SpotY; } }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        private sealed class Path
        {
            public Room From, To;
            public char Side;
            public int Start, End;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Path> Paths = new List<Path>();
            public Room Spawn, Boss;
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = BuildLayout(random);
                if (layout != null)
                {
                    var g = Paint(layout, random, out summary);
                    summary.Seed = seed;
                    summary.Attempt = attempt;
                    return g;
                }
            }
            throw new InvalidOperationException("The Magic Woods found no layout for seed " + seed + ".");
        }

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var spawn = new Room { Prefab = MagicWoodsRooms.Spawn, Kind = Kind.Spawn };
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-20, 21);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-20, 21);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            Room parent = spawn;
            var unused = new List<int>();
            for (int i = 0; i < Route; i++)
            {
                Room next = AttachPlain(layout, parent, unused, random, true);
                if (next == null) return null;
                parent = next;
            }
            Room boss = Attach(layout, parent, new[] { MagicWoodsRooms.Boss }, -1, Kind.Boss, random);
            if (boss == null) return null;
            layout.Boss = boss;

            int target = random.Next(MinRooms, MaxRooms + 1);
            for (int tries = 0; tries < 200 && layout.Rooms.Count < target; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == Kind.Boss) continue;
                AttachPlain(layout, from, unused, random, false);
            }
            return layout.Rooms.Count >= MinRooms ? layout : null;
        }

        private static Room AttachPlain(Layout layout, Room from, List<int> unused, Random random, bool onward)
        {
            for (int tries = 0; tries < 16; tries++)
            {
                if (unused.Count == 0)
                    for (int s = 0; s < MagicWoodsRooms.Rooms.Length; s++) unused.Add(s);
                int shape = unused[random.Next(unused.Count)];
                MagicWoodsRooms.Prefab[] copies = MagicWoodsRooms.Rooms[shape];
                if (onward && copies[0].Doors.Length < 2) continue;
                Room room = Attach(layout, from, copies, shape, Kind.Plain, random);
                if (room == null) continue;
                unused.Remove(shape);
                return room;
            }
            return null;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'E' ? 'W' : 'E';
        }

        private static Room Attach(Layout layout, Room from, MagicWoodsRooms.Prefab[] copies, int shape, Kind kind, Random random)
        {
            var exits = new List<MagicWoodsRooms.Door>();
            foreach (var d in from.Prefab.Doors)
                if (!from.Used.Contains(d)) exits.Add(d);
            Shuffle(exits, random);
            MagicWoodsRooms.Prefab look = copies[random.Next(copies.Length)];
            var crews = new List<MagicWoodsRooms.Prefab>();
            foreach (var c in copies)
                if (c.Enemies.Length > 0) crews.Add(c);
            foreach (var exit in exits)
            {
                var entries = new List<MagicWoodsRooms.Door>();
                foreach (var e in look.Doors)
                    if (e.Side == Opposite(exit.Side)) entries.Add(e);
                Shuffle(entries, random);
                foreach (var entry in entries)
                {
                    var room = new Room
                    {
                        Prefab = look, Crew = crews.Count > 0 ? crews[random.Next(crews.Count)] : look, Shape = shape, Kind = kind,
                        Depth = from.Depth + 1
                    };
                    int gap = random.Next(4, 9);
                    bool across = exit.Side == 'E' || exit.Side == 'W';
                    int fromMid = (across ? from.Y : from.X) * 2 + exit.From + exit.To;
                    int lane = (int) Math.Round((fromMid - (entry.From + entry.To)) / 2.0);
                    if (exit.Side == 'E') room.X = from.X + from.W + gap;
                    else if (exit.Side == 'W') room.X = from.X - gap - room.W;
                    else if (exit.Side == 'S') room.Y = from.Y + from.H + gap;
                    else room.Y = from.Y - gap - room.H;
                    if (across) room.Y = lane;
                    else room.X = lane;
                    if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                    int a0 = (across ? from.Y : from.X) + exit.From, a1 = (across ? from.Y : from.X) + exit.To;
                    int b0 = lane + entry.From, b1 = lane + entry.To;
                    int start = Math.Max(a0, b0), end = Math.Min(a1, b1);
                    if (end - start < 3) continue;
                    var path = new Path { From = from, To = room, Side = exit.Side, Start = start, End = end };
                    if (Clashes(layout, room, path)) continue;
                    from.Used.Add(exit);
                    room.Used.Add(entry);
                    layout.Rooms.Add(room);
                    layout.Paths.Add(path);
                    return room;
                }
            }
            return null;
        }

        private static bool Clashes(Layout layout, Room room, Path path)
        {
            int px, py, pw, ph;
            PathBox(path, room, out px, out py, out pw, out ph);
            foreach (Room other in layout.Rooms)
            {
                if (other.Overlaps(room.X, room.Y, room.W, room.H, 4)) return true;
                if (other != path.From && other.Overlaps(px, py, pw, ph, 4)) return true;
            }
            foreach (Path p in layout.Paths)
            {
                int ox, oy, ow, oh;
                PathBox(p, p.To, out ox, out oy, out ow, out oh);
                if (room.Overlaps(ox, oy, ow, oh, 4)) return true;
                if (ox - 4 < px + pw && px < ox + ow + 4 && oy - 4 < py + ph && py < oy + oh + 4 && p.From != path.From) return true;
            }
            return false;
        }

        private static void PathBox(Path p, Room to, out int x, out int y, out int w, out int h)
        {
            Room a = p.From, b = to;
            if (p.Side == 'E' || p.Side == 'W')
            {
                x = p.Side == 'E' ? a.X + a.W : b.X + b.W;
                w = (p.Side == 'E' ? b.X : a.X) - x;
                y = p.Start;
                h = p.End - p.Start + 1;
            }
            else
            {
                y = p.Side == 'S' ? a.Y + a.H : b.Y + b.H;
                h = (p.Side == 'S' ? b.Y : a.Y) - y;
                x = p.Start;
                w = p.End - p.Start + 1;
            }
        }

        private static bool Inside(int x, int y, int w, int h)
        {
            return x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }

        private static RoomLayouts.Grid Paint(Layout layout, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Paths = layout.Paths.Count, RouteLength = layout.Boss.Depth };
            foreach (Room room in layout.Rooms)
            {
                summary.Shapes.Add(room.Prefab.Name);
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0) continue;
                        ground[x, y] = c[0];
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            }
            foreach (Path p in layout.Paths)
                Carve(ground, objects, p);

            foreach (Room room in layout.Rooms)
            {
                if (room.Kind != Kind.Plain) continue;
                foreach (var e in room.Crew.Enemies)
                {
                    int ex = room.X + (int) e.X, ey = room.Y + (int) e.Y;
                    bool placed = false;
                    for (int r = 0; r < 5 && !placed; r++)
                        for (int dy = -r; dy <= r && !placed; dy++)
                            for (int dx = -r; dx <= r && !placed; dx++)
                            {
                                int x = ex + dx, y = ey + dy;
                                if (!room.Floor(x, y) || objects[x, y] != null || ground[x, y] == null || ground[x, y].Contains("Unwalkable")) continue;
                                objects[x, y] = e.Name;
                                placed = true;
                                summary.Enemies++;
                            }
                }
            }

            var wide = Reach(ground, Forest + Close);
            var near = new bool[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!wide[x, y]) continue;
                    bool keep = true;
                    for (int dy = -Close; dy <= Close && keep; dy++)
                        for (int dx = -Close; dx <= Close && keep; dx++)
                        {
                            int fx = x + dx, fy = y + dy;
                            keep = fx >= 0 && fy >= 0 && fx < Width && fy < Height && wide[fx, fy];
                        }
                    near[x, y] = keep;
                }
            int total = BareWeight;
            foreach (int w in SolidWeights) total += w;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!near[x, y] || ground[x, y] != null) continue;
                    ground[x, y] = ForestGround;
                    int roll = random.Next(total);
                    for (int i = 0; i < Solids.Length; i++)
                    {
                        if (roll < SolidWeights[i])
                        {
                            objects[x, y] = Solids[i];
                            summary.Solids++;
                            break;
                        }
                        roll -= SolidWeights[i];
                    }
                }

            var map = new RoomLayouts.Grid(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    map.Ground[x, y] = ground[x, y];
                    map.Object[x, y] = objects[x, y];
                }
            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            map.Object[s.SpotX, s.SpotY] = "Portal of Cowardice";
            map.Spawn.Add((s.SpotX, s.SpotY));
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            map.Object[summary.BossX, summary.BossY] = Boss;
            return map;
        }

        private const int Close = 3;

        private static bool[,] Reach(string[,] ground, int reach)
        {
            var near = new bool[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ground[x, y] == null) continue;
                    for (int dy = -reach; dy <= reach; dy++)
                        for (int dx = -reach; dx <= reach; dx++)
                        {
                            int fx = x + dx, fy = y + dy;
                            if (fx >= 0 && fy >= 0 && fx < Width && fy < Height) near[fx, fy] = true;
                        }
                }
            return near;
        }

        private static void Carve(string[,] ground, string[,] objects, Path p)
        {
            bool across = p.Side == 'E' || p.Side == 'W';
            int step = p.Side == 'E' || p.Side == 'S' ? 1 : -1;
            for (int line = p.Start; line <= p.End; line++)
            {
                int a = LaneEdge(p.From, across, line, step), b = LaneEdge(p.To, across, line, -step);
                for (int t = Math.Min(a, b) + 1; t < Math.Max(a, b); t++)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (p.From.Floor(x, y) || p.To.Floor(x, y)) continue;
                    ground[x, y] = PathGround;
                    objects[x, y] = null;
                }
            }
        }

        private static int LaneEdge(Room room, bool across, int line, int step)
        {
            int lo = across ? room.X : room.Y, hi = lo + (across ? room.W : room.H) - 1;
            if (step > 0)
            {
                for (int t = hi; t >= lo; t--)
                    if (across ? room.Floor(t, line) : room.Floor(line, t)) return t;
            }
            else
            {
                for (int t = lo; t <= hi; t++)
                    if (across ? room.Floor(t, line) : room.Floor(line, t)) return t;
            }
            return step > 0 ? lo : hi;
        }
    }
}
