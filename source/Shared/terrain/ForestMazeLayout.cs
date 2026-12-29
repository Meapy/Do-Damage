using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Forest Maze, laid out anew each visit: Exalted Sanctum's realm/worlds/
    // ForestMazeMapGenerator.cs (AGPL-3.0, as this repository). A tree of 17 to 21 grassy rooms ringed
    // by trees, five of them between the spawn's and Mama Megamoth's, joined by four-wide dark passages:
    // one or two rows, or now and then a corridor piece with a winding strip of grass.
    public static class ForestMazeLayout
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 3;
        public const int Lane = 4;
        public const string Tree = "Forrest Wall Single Tree", BlackWall = "Forrest Wall Black", AllBlack = "All Black Wall";
        public const string FullBlack = "Forrest Floor FullBlack", UnderWall = "Black", Boss = "Mama Megamoth", Cowardice = "Portal of Cowardice";
        private static readonly HashSet<string> Walls = new HashSet<string> { Tree, BlackWall, AllBlack };
        private static readonly HashSet<string> Dark = new HashSet<string> { FullBlack, "Forrest Floor BlackTop", UnderWall };

        public sealed class Summary
        {
            public int Rooms, Route, Corridors, Pieces, Enemies;
            public int OneRow, TwoRows, DoubleEnds; // passages of one and two joint rows alone; corridor ends of two joint rows
            public int SpawnX, SpawnY, BossX, BossY;
        }

        private sealed class Room
        {
            public ForestMazeRooms.Prefab Prefab;
            public int X, Y; // top left on the map
            public int Roster;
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
                string[] c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && !Dark.Contains(c[0]) && !Walls.Contains(c[1]);
            }

            public int SpotX { get { return X + Prefab.SpotX; } }
            public int SpotY { get { return Y + Prefab.SpotY; } }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        private sealed class Corridor
        {
            public Room From, To;
            public int DX, DY; // the way from From to To
            public int Start; // the first of the four lanes, across the way
            public readonly List<ForestMazeRooms.Prefab> Pieces = new List<ForestMazeRooms.Prefab>();
            public readonly List<bool> Flips = new List<bool>(); // each piece mirrored along the way
            public bool Across; // mirrored across the way
            public int Before = 1; // joint rows before the first piece (1 or 2; the rows after it fill the rest)
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Corridor> Corridors = new List<Corridor>();
            public Room Spawn, Boss;
            public int Route;
        }

        public static RoomLayouts.Grid Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = BuildLayout(random);
                if (layout != null) return Paint(layout, out summary);
            }
            throw new InvalidOperationException("The Forest Maze found no layout for seed " + seed + ".");
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
        public const int RouteRooms = 5, MinRooms = 17, MaxRooms = 21;

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var spawn = new Room { Prefab = ForestMazeRooms.Spawns[random.Next(ForestMazeRooms.Spawns.Length)] };
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-40, 41);
            if (!Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            // the way to Mama: five plain rooms, each a different shape where it can be
            var unused = new List<ForestMazeRooms.Prefab>(ForestMazeRooms.Rooms);
            layout.Route = RouteRooms;
            Room parent = spawn;
            for (int i = 0; i < layout.Route; i++)
            {
                Room next = AttachPlain(layout, parent, unused, random);
                if (next == null) return null;
                parent = next;
            }
            Room boss = null;
            foreach (int[] way in Shuffled(Ways, random))
            {
                boss = Attach(layout, parent, ForestMazeRooms.Boss, way[0], way[1], random);
                if (boss != null) break;
            }
            if (boss == null) return null;
            layout.Boss = boss;

            // side rooms off any room but Mama's, to seventeen to twenty-one in all
            int total = random.Next(MinRooms, MaxRooms + 1);
            for (int tries = 0; tries < 80 && layout.Rooms.Count < total; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from == boss) continue;
                AttachPlain(layout, from, unused, random);
            }
            return layout.Rooms.Count >= MinRooms ? layout : null;
        }

        private static int[][] Shuffled(int[][] ways, Random random)
        {
            var list = new List<int[]>(ways);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int[] t = list[i]; list[i] = list[j]; list[j] = t;
            }
            return list.ToArray();
        }

        private static Room AttachPlain(Layout layout, Room from, List<ForestMazeRooms.Prefab> unused, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(ForestMazeRooms.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                int[] way = Ways[random.Next(Ways.Length)];
                Room room = Attach(layout, from, prefab, way[0], way[1], random);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        // The tiles between two rooms' tree rings: in 30 of 36 passages one or two dark rows alone, in 6 a corridor (one of them two
        // pieces long) with one or two dark rows at each end and one between two pieces.
        private static int PickGap(bool across, Random random, List<ForestMazeRooms.Prefab> pieces, List<bool> flips, out int before)
        {
            before = 1;
            int roll = random.Next(36);
            if (roll >= 6) return random.Next(30) < 13 ? 1 : 2;
            var pool = across ? ForestMazeRooms.Horizontals : ForestMazeRooms.Verticals;
            int count = roll == 0 ? 2 : 1;
            before = EndJoint(random);
            int gap = before + EndJoint(random) + count - 1;
            for (int i = 0; i < count; i++)
            {
                var piece = pool[random.Next(pool.Length)];
                pieces.Add(piece);
                flips.Add(random.Next(2) == 0);
                gap += across ? piece.Width : piece.Height;
            }
            return gap;
        }

        private static int EndJoint(Random random)
        {
            return random.Next(12) < 4 ? 2 : 1;
        }

        // Places a piece dx, dy of from (one of them 0), a gap past from's tree ring, where four lanes meet floor on both sides.
        // Nothing may touch another room or corridor.
        private static Room Attach(Layout layout, Room from, ForestMazeRooms.Prefab prefab, int dx, int dy, Random random)
        {
            var room = new Room { Prefab = prefab, Roster = prefab.Rosters.Length == 0 ? -1 : random.Next(prefab.Rosters.Length) };
            bool across = dx != 0; // the way runs along x; the lanes are rows
            for (int tries = 0; tries < 16; tries++)
            {
                var pieces = new List<ForestMazeRooms.Prefab>();
                var flips = new List<bool>();
                int before;
                int gap = PickGap(across, random, pieces, flips, out before);
                if (dx > 0) room.X = from.X + from.W + gap;
                else if (dx < 0) room.X = from.X - gap - room.W;
                if (dy > 0) room.Y = from.Y + from.H + gap;
                else if (dy < 0) room.Y = from.Y - gap - room.H;
                if (across) room.Y = from.Y + from.H / 2 - room.H / 2 + random.Next(-6, 7);
                else room.X = from.X + from.W / 2 - room.W / 2 + random.Next(-6, 7);
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                // rooms that are not joined stand as close as one tile of nothing between their rings
                bool clash = false;
                foreach (Room other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash) continue;
                // the lanes: rows (or columns) where the tile inside each ring is floor, all four, and the rings are trees
                var good = new List<int>();
                int lo = across ? Math.Max(from.Y, room.Y) : Math.Max(from.X, room.X);
                int hi = across ? Math.Min(from.Y + from.H, room.Y + room.H) : Math.Min(from.X + from.W, room.X + room.W);
                for (int s = lo + 2; s + Lane + 1 < hi; s++)
                {
                    bool ok = true;
                    for (int k = 0; k < Lane && ok; k++)
                        ok = Opens(from, across, s + k, dx + dy > 0) && Opens(room, across, s + k, dx + dy < 0);
                    if (ok) good.Add(s);
                }
                if (good.Count == 0) continue;
                int start = good[random.Next(good.Count)];
                var corridor = new Corridor { From = from, To = room, DX = dx, DY = dy, Start = start, Across = random.Next(2) == 0, Before = before };
                corridor.Pieces.AddRange(pieces);
                corridor.Flips.AddRange(flips);
                int cx, cy, cw, ch;
                Box(corridor, out cx, out cy, out cw, out ch);
                foreach (Room other in layout.Rooms)
                    if (other != from && other.Overlaps(cx, cy, cw, ch, 1)) { clash = true; break; }
                foreach (Corridor c in layout.Corridors)
                {
                    int ox, oy, ow, oh;
                    Box(c, out ox, out oy, out ow, out oh);
                    if (ox - 1 < cx + cw && cx < ox + ow + 1 && oy - 1 < cy + ch && cy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, 1)) { clash = true; break; }
                }
                if (clash) continue;
                layout.Rooms.Add(room);
                layout.Corridors.Add(corridor);
                return room;
            }
            return null;
        }

        // whether a door can open on this row (across) or column of a room's ring on the given side: a tree on the ring and floor
        // just inside it
        private static bool Opens(Room room, bool across, int line, bool farSide)
        {
            int ringX, ringY, inX, inY;
            if (across)
            {
                if (line < room.Y || line >= room.Y + room.H) return false;
                ringX = farSide ? room.X + room.W - 1 : room.X;
                inX = farSide ? ringX - 1 : ringX + 1;
                ringY = inY = line;
            }
            else
            {
                if (line < room.X || line >= room.X + room.W) return false;
                ringY = farSide ? room.Y + room.H - 1 : room.Y;
                inY = farSide ? ringY - 1 : ringY + 1;
                ringX = inX = line;
            }
            return room.Cell(ringX, ringY).EndsWith("|" + Tree) && room.Floor(inX, inY);
        }

        // the corridor's box between the two rooms' rings, two tiles wider than its lanes each side for the widest piece's walls
        private static void Box(Corridor c, out int x, out int y, out int w, out int h)
        {
            Room a = c.From, b = c.To;
            if (c.DX != 0)
            {
                x = c.DX > 0 ? a.X + a.W : b.X + b.W;
                w = (c.DX > 0 ? b.X : a.X) - x;
                y = c.Start - 2;
                h = Lane + 4;
            }
            else
            {
                y = c.DY > 0 ? a.Y + a.H : b.Y + b.H;
                h = (c.DY > 0 ? b.Y : a.Y) - y;
                x = c.Start - 2;
                w = Lane + 4;
            }
        }

        private static bool Inside(int x, int y, int w, int h)
        {
            return x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;
        }

        // The oriented tiles swap sides when a piece is mirrored: the floor's edge, corner and inner-corner grounds and the shady
        // decals (their names say which way they face).
        public static string Mirror(string cell, bool mirrorX, bool mirrorY)
        {
            if (!mirrorX && !mirrorY) return cell;
            string[] c = cell.Split('|');
            string g = c[0], o = c[1];
            if (g.StartsWith("Forrest Floor "))
            {
                if (mirrorX) g = Swap(g, " Rt", " Lf", " TR", " TL", " BR", " BL");
                if (mirrorY) g = Swap(g, " Top", " Bot", " TR", " BR", " TL", " BL");
            }
            if (o.StartsWith("Forrest Shady "))
            {
                if (mirrorX) o = Swap(o, " UR", " UL", " DR", " DL", " RT", " LF");
                if (mirrorY) o = Swap(o, " UR", " DR", " UL", " DL", " UP", " DN");
            }
            return g + "|" + o;
        }

        private static string Swap(string name, params string[] pairs)
        {
            for (int i = 0; i < pairs.Length; i += 2)
            {
                if (name.EndsWith(pairs[i])) return name.Substring(0, name.Length - pairs[i].Length) + pairs[i + 1];
                if (name.EndsWith(pairs[i + 1])) return name.Substring(0, name.Length - pairs[i + 1].Length) + pairs[i];
            }
            return name;
        }

        private static RoomLayouts.Grid Paint(Layout layout, out Summary summary)
        {
            var map = new RoomLayouts.Grid(Width, Height);
            string[,] ground = map.Ground, objects = map.Object;
            summary = new Summary { Rooms = layout.Rooms.Count, Route = layout.Route, Corridors = layout.Corridors.Count };
            foreach (Room room in layout.Rooms)
            {
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
                if (room.Roster >= 0)
                    foreach (string e in room.Prefab.Rosters[room.Roster])
                    {
                        string[] p = e.Split(',');
                        int ex = int.Parse(p[1]), ey = int.Parse(p[2]);
                        // one object a tile: an enemy on a decal or another enemy goes to the nearest free floor tile
                        for (int r = 0; r < 4; r++)
                        {
                            bool placed = false;
                            for (int dy = -r; dy <= r && !placed; dy++)
                                for (int dx = -r; dx <= r && !placed; dx++)
                                {
                                    int tx = room.X + ex + dx, ty = room.Y + ey + dy;
                                    if (!room.Floor(tx, ty) || objects[tx, ty] != null) continue;
                                    objects[tx, ty] = p[0];
                                    summary.Enemies++;
                                    placed = true;
                                }
                            if (placed) break;
                        }
                    }
                if (room == layout.Boss)
                {
                    objects[room.SpotX, room.SpotY] = Boss;
                    summary.Enemies++;
                }
            }
            foreach (Corridor c in layout.Corridors)
            {
                summary.Pieces += Carve(ground, objects, c);
                int gap = Gap(c);
                if (c.Pieces.Count == 0) { if (gap == 1) summary.OneRow++; else summary.TwoRows++; continue; }
                int after = gap - c.Before - (c.Pieces.Count - 1);
                foreach (var piece in c.Pieces) after -= c.DX != 0 ? piece.Width : piece.Height;
                summary.DoubleEnds += (c.Before == 2 ? 1 : 0) + (after == 2 ? 1 : 0);
            }

            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            objects[s.SpotX, s.SpotY] = Cowardice;
            map.Spawn.Add((s.SpotX, s.SpotY));
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            return map;
        }

        private static int Gap(Corridor c)
        {
            Room a = c.From, b = c.To;
            if (c.DX > 0) return b.X - (a.X + a.W);
            if (c.DX < 0) return a.X - (b.X + b.W);
            if (c.DY > 0) return b.Y - (a.Y + a.H);
            return a.Y - (b.Y + b.H);
        }

        // From one ring to the other: the two rings' tiles on the lanes opened (FullBlack, no tree), a joint row at each ring and
        // after each piece (All Black Wall beside the lanes), the pieces between with their own Forrest Wall Black sides. Returns the
        // pieces laid.
        private static int Carve(string[,] ground, string[,] objects, Corridor c)
        {
            bool across = c.DX != 0;
            int step = c.DX + c.DY;
            Room a = c.From, b = c.To;
            int ringA = across ? (step > 0 ? a.X + a.W - 1 : a.X) : (step > 0 ? a.Y + a.H - 1 : a.Y);
            int ringB = across ? (step > 0 ? b.X : b.X + b.W - 1) : (step > 0 ? b.Y : b.Y + b.H - 1);
            int first = Math.Min(ringA, ringB), last = Math.Max(ringA, ringB);
            // the rings' doors
            for (int k = 0; k < Lane; k++)
                foreach (int t in new[] { ringA, ringB })
                {
                    int x = across ? t : c.Start + k, y = across ? c.Start + k : t;
                    ground[x, y] = FullBlack;
                    objects[x, y] = null;
                }
            // the joints and pieces along the way, in the way's own order
            int length = last - first - 1;
            var plan = new List<object>(); // "joint" or a piece
            for (int i = 0; i < (c.Pieces.Count > 0 ? c.Before : 1); i++) plan.Add("joint");
            for (int i = 0; i < c.Pieces.Count; i++) { plan.Add(i); plan.Add("joint"); }
            int laid = 0, pos = step > 0 ? first + 1 : last - 1;
            foreach (object item in plan)
            {
                if (item is string)
                {
                    if (laid >= length) break;
                    Joint(ground, objects, across, pos, c.Start);
                    pos += step; laid++;
                }
                else
                {
                    var piece = c.Pieces[(int) item];
                    bool flip = c.Flips[(int) item];
                    int len = across ? piece.Width : piece.Height, wide = across ? piece.Height : piece.Width;
                    int side0 = c.Start - (wide - Lane) / 2; // the piece's walls either side of the lanes
                    for (int i = 0; i < len; i++)
                    {
                        int along = step > 0 ? pos + i : pos - i;
                        for (int j = 0; j < wide; j++)
                        {
                            int px = across ? i : j, py = across ? j : i;
                            bool mx = across ? flip : c.Across, my = across ? c.Across : flip;
                            if (mx) px = piece.Width - 1 - px;
                            if (my) py = piece.Height - 1 - py;
                            string[] cell = Mirror(piece.Cell(px, py), mx, my).Split('|');
                            int x = across ? along : side0 + j, y = across ? side0 + j : along;
                            ground[x, y] = cell[0].Length > 0 ? cell[0] : null;
                            objects[x, y] = cell[1].Length > 0 ? cell[1] : null;
                        }
                    }
                    pos += step * len; laid += len;
                }
            }
            // a gap of plain joints (one or two) has no piece: every row between the rings is a joint; after a corridor's last piece
            // the rest (one or two) are its far end's joint
            while (laid < length)
            {
                Joint(ground, objects, across, pos, c.Start);
                pos += step; laid++;
            }
            return c.Pieces.Count;
        }

        // one row (or column) of a passage: the four lanes FullBlack, an All Black Wall at each side
        private static void Joint(string[,] ground, string[,] objects, bool across, int along, int start)
        {
            for (int k = -1; k <= Lane; k++)
            {
                int x = across ? along : start + k, y = across ? start + k : along;
                bool side = k < 0 || k == Lane;
                ground[x, y] = side ? UnderWall : FullBlack;
                objects[x, y] = side ? AllBlack : null;
            }
        }
    }
}
