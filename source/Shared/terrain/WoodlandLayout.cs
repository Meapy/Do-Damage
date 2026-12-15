using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Woodland Labyrinth, laid out anew each visit: Exalted Sanctum's
    // realm/worlds/WoodlandLabyrinthMapGenerator.cs (AGPL-3.0, as this repository). Five or six rooms
    // in a line from the spawn's to the Epic Larva's, entered from the south; a treasure room with the
    // Swarm Tree behind a narrow dark passage off one of them; and more rooms until there are 20 to 26.
    public static class WoodlandLayout
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 3;
        public const int Lane = 4;
        public const int TreasureRows = 11;
        public const string Wall = "Woodland Wall", AllBlack = "All Black Wall", FullBlack = "Woodland Floor FullBlack", UnderWall = "Black";
        public const string Boss = "Epic Larva", Tree = "Woodland Swarm Tree", Cowardice = "Portal of Cowardice";
        public const int MinRoute = 5, MaxRoute = 6;
        public const int MinRooms = 20, MaxRooms = 26;
        private static readonly HashSet<string> Walls = new HashSet<string> { Wall, AllBlack };
        private static readonly HashSet<string> Dark = new HashSet<string> { FullBlack, "Woodland Floor BlackTop", UnderWall, "Space" };

        public sealed class Summary
        {
            public int Seed, Attempt, Rooms, Route, Passages, Pieces, Enemies;
            public int SpawnX, SpawnY, BossX, BossY, TreasureX, TreasureY;
            public char BossEntry;
            public int TreasureParent;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public WoodlandRooms.Prefab Prefab;
            public int X, Y;
            public string[] Roster;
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

        private sealed class Passage
        {
            public Room From, To;
            public int DX, DY;
            public int Start;
            public string[] Tokens;
            public bool Treasure;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Passage> Passages = new List<Passage>();
            public Room Spawn, Boss, Treasure, TreasureParent;
            public int Route;
        }

        public static RoomLayouts.Grid Generate(int seed)
        {
            return Generate(seed, out _);
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = BuildLayout(random);
                if (layout == null) continue;
                var grid = Paint(layout, out summary);
                summary.Seed = seed;
                summary.Attempt = attempt;
                return grid;
            }
            throw new InvalidOperationException("The Woodland Labyrinth found no layout for seed " + seed + ".");
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var spawnPrefab = WoodlandRooms.Spawns[random.Next(WoodlandRooms.Spawns.Length)];
            var spawn = new Room { Prefab = spawnPrefab, Roster = PickRoster(spawnPrefab, random) };
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-50, 51);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-50, 51);
            if (!Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<WoodlandRooms.Prefab>(WoodlandRooms.Rooms);
            layout.Route = random.Next(MinRoute, MaxRoute + 1);
            Room parent = spawn;
            for (int i = 0; i < layout.Route; i++)
            {
                Room next = AttachPlain(layout, parent, unused, random);
                if (next == null) return null;
                parent = next;
            }
            var bossPrefab = WoodlandRooms.Bosses[random.Next(WoodlandRooms.Bosses.Length)];
            Room boss = Attach(layout, parent, bossPrefab, 0, -1, false, random);
            if (boss == null) return null;
            layout.Boss = boss;

            var treasurePrefab = WoodlandRooms.Treasures[random.Next(WoodlandRooms.Treasures.Length)];
            Room treasure = null;
            for (int tries = 0; tries < 40 && treasure == null; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from == boss) continue;
                int[] way = Ways[random.Next(Ways.Length)];
                treasure = Attach(layout, from, treasurePrefab, way[0], way[1], true, random);
                if (treasure != null) layout.TreasureParent = from;
            }
            if (treasure == null) return null;
            layout.Treasure = treasure;

            int total = random.Next(MinRooms, MaxRooms + 1);
            for (int tries = 0; tries < 120 && layout.Rooms.Count < total; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from == treasure) continue;
                AttachPlain(layout, from, unused, random);
            }
            return layout.Rooms.Count >= MinRooms ? layout : null;
        }

        private static string[] PickRoster(WoodlandRooms.Prefab prefab, Random random)
        {
            var rosters = prefab.Rosters;
            if (prefab.Kind == WoodlandRooms.Kind.Treasure)
            {
                var all = new List<string[]>();
                foreach (var t in WoodlandRooms.Treasures)
                    foreach (var r in t.Rosters)
                        if (r.Length > 0) all.Add(r);
                rosters = all.ToArray();
            }
            return rosters.Length == 0 ? new string[0] : rosters[random.Next(rosters.Length)];
        }

        private static Room AttachPlain(Layout layout, Room from, List<WoodlandRooms.Prefab> unused, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(WoodlandRooms.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                int[] way = Ways[random.Next(Ways.Length)];
                Room room = Attach(layout, from, prefab, way[0], way[1], false, random);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static string[] PickPassage(bool across, bool treasure, Random random)
        {
            var pool = new List<string[]>();
            string axis = across ? "H" : "V";
            foreach (string p in treasure ? WoodlandRooms.TreasurePassages : WoodlandRooms.Passages)
            {
                string[] t = p.Split(' ');
                if (t[0] == axis || treasure) pool.Add(t);
            }
            string[] pick = pool[random.Next(pool.Count)];
            var tokens = new List<string>();
            for (int i = 1; i < pick.Length; i++)
                if (pick[i] != "T") tokens.Add(pick[i]);
            if (treasure)
                for (int i = 0; i < TreasureRows; i++) tokens.Add("T");
            return tokens.ToArray();
        }

        private static int Length(string[] tokens)
        {
            int n = 0;
            foreach (string t in tokens)
                n += t == "J" || t == "T" ? 1 : WoodlandRooms.Pieces[int.Parse(t)].Height;
            return n;
        }

        private static Room Attach(Layout layout, Room from, WoodlandRooms.Prefab prefab, int dx, int dy, bool treasure, Random random)
        {
            var room = new Room { Prefab = prefab, Roster = PickRoster(prefab, random) };
            bool across = dx != 0;
            for (int tries = 0; tries < 16; tries++)
            {
                string[] tokens = PickPassage(across, treasure, random);
                int gap = Length(tokens);
                if (dx > 0) room.X = from.X + from.W + gap;
                else if (dx < 0) room.X = from.X - gap - room.W;
                if (dy > 0) room.Y = from.Y + from.H + gap;
                else if (dy < 0) room.Y = from.Y - gap - room.H;
                if (across) room.Y = from.Y + from.H / 2 - room.H / 2 + random.Next(-7, 8);
                else room.X = from.X + from.W / 2 - room.W / 2 + random.Next(-7, 8);
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (Room other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash) continue;
                var good = new List<int>();
                int lo = across ? Math.Max(from.Y, room.Y) : Math.Max(from.X, room.X);
                int hi = across ? Math.Min(from.Y + from.H, room.Y + room.H) : Math.Min(from.X + from.W, room.X + room.W);
                for (int s = lo + 3; s + Lane + 1 < hi; s++)
                {
                    bool ok = true;
                    for (int k = 0; k < Lane && ok; k++)
                        ok = Opens(from, across, s + k, dx + dy > 0) && Opens(room, across, s + k, dx + dy < 0);
                    if (ok && treasure) ok = Opens(room, across, s - 1, dx + dy < 0);
                    if (ok) good.Add(s);
                }
                if (good.Count == 0) continue;
                int start = good[random.Next(good.Count)];
                var passage = new Passage { From = from, To = room, DX = dx, DY = dy, Start = start, Tokens = tokens, Treasure = treasure };
                int cx, cy, cw, ch;
                Box(passage, out cx, out cy, out cw, out ch);
                foreach (Room other in layout.Rooms)
                    if (other != from && other.Overlaps(cx, cy, cw, ch, 1)) { clash = true; break; }
                foreach (Passage p in layout.Passages)
                {
                    int ox, oy, ow, oh;
                    Box(p, out ox, out oy, out ow, out oh);
                    if (ox - 1 < cx + cw && cx < ox + ow + 1 && oy - 1 < cy + ch && cy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, 1)) { clash = true; break; }
                }
                if (clash) continue;
                layout.Rooms.Add(room);
                layout.Passages.Add(passage);
                return room;
            }
            return null;
        }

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
            return room.Cell(ringX, ringY).EndsWith("|" + Wall) && room.Floor(inX, inY);
        }

        private static void Box(Passage c, out int x, out int y, out int w, out int h)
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

        public static string Transpose(string cell)
        {
            string[] c = cell.Split('|');
            string g = c[0];
            string[][] pairs = { new[] { " Lf", " Top" }, new[] { " Rt", " Bot" }, new[] { " TR", " BL" } };
            foreach (string[] p in pairs)
            {
                if (g.EndsWith(p[0])) { g = g.Substring(0, g.Length - p[0].Length) + p[1]; break; }
                if (g.EndsWith(p[1])) { g = g.Substring(0, g.Length - p[1].Length) + p[0]; break; }
            }
            return g + "|" + c[1];
        }

        private static RoomLayouts.Grid Paint(Layout layout, out Summary summary)
        {
            var map = new RoomLayouts.Grid(Width, Height);
            string[,] ground = map.Ground, objects = map.Object;
            summary = new Summary { Rooms = layout.Rooms.Count, Route = layout.Route, Passages = layout.Passages.Count };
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
                foreach (string e in room.Roster)
                {
                    string[] p = e.Split(',');
                    int ex = int.Parse(p[1]), ey = int.Parse(p[2]);
                    for (int r = 0; r < 4; r++)
                    {
                        bool placed = false;
                        for (int dy = -r; dy <= r && !placed; dy++)
                            for (int dx = -r; dx <= r && !placed; dx++)
                            {
                                int tx = room.X + ex + dx, ty = room.Y + ey + dy;
                                if (!room.Floor(tx, ty) || objects[tx, ty] != null) continue;
                                objects[tx, ty] = p[0];
                                Count(summary, p[0]);
                                placed = true;
                            }
                        if (placed) break;
                    }
                }
                if (room == layout.Boss)
                {
                    objects[room.SpotX, room.SpotY] = Boss;
                    Count(summary, Boss);
                }
                if (room == layout.Treasure)
                {
                    objects[room.SpotX, room.SpotY] = Tree;
                    Count(summary, Tree);
                }
                bool spot = room == layout.Spawn || room == layout.Boss || room == layout.Treasure;
                summary.RoomSpots.Add(new[] { spot ? room.SpotX : room.X + room.W / 2, spot ? room.SpotY : room.Y + room.H / 2 });
                summary.RoomNames.Add(room.Prefab.Name);
            }
            foreach (Passage c in layout.Passages)
                summary.Pieces += Carve(ground, objects, c);

            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            objects[s.SpotX, s.SpotY] = Cowardice;
            map.Spawn.Add((s.SpotX, s.SpotY));
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            summary.BossEntry = 'S';
            summary.TreasureX = layout.Treasure.SpotX;
            summary.TreasureY = layout.Treasure.SpotY;
            summary.TreasureParent = layout.Rooms.IndexOf(layout.TreasureParent);
            return map;
        }

        private static void Count(Summary summary, string name)
        {
            summary.Enemies++;
            int n;
            summary.EnemyCounts.TryGetValue(name, out n);
            summary.EnemyCounts[name] = n + 1;
        }

        private static int Carve(string[,] ground, string[,] objects, Passage c)
        {
            bool across = c.DX != 0;
            int step = c.DX + c.DY;
            Room a = c.From, b = c.To;
            int ringA = across ? (step > 0 ? a.X + a.W - 1 : a.X) : (step > 0 ? a.Y + a.H - 1 : a.Y);
            int ringB = across ? (step > 0 ? b.X : b.X + b.W - 1) : (step > 0 ? b.Y : b.Y + b.H - 1);
            int first = Math.Min(ringA, ringB), last = Math.Max(ringA, ringB);
            for (int k = c.Treasure ? -1 : 0; k < Lane; k++)
                foreach (int t in new[] { ringA, ringB })
                {
                    if (k < 0 && t != ringB) continue;
                    int x = across ? t : c.Start + k, y = across ? c.Start + k : t;
                    ground[x, y] = FullBlack;
                    objects[x, y] = null;
                }
            var tokens = new List<string>(c.Tokens);
            bool reverse = c.Treasure && step < 0;
            int pos = reverse ? last - 1 : first + 1, dir = reverse ? -1 : 1, pieces = 0;
            for (int i = 0; i < tokens.Count; i++)
            {
                string t = tokens[i];
                if (t == "J" || t == "T")
                {
                    bool beforeTreasure = t == "J" && i + 1 < tokens.Count && tokens[i + 1] == "T";
                    Row(ground, objects, across, pos, c.Start, t == "T", beforeTreasure);
                    pos += dir;
                    continue;
                }
                var piece = WoodlandRooms.Pieces[int.Parse(t)];
                pieces++;
                for (int r = 0; r < piece.Height; r++)
                {
                    int along = reverse ? pos - (piece.Height - 1) + r : pos + r;
                    for (int j = 0; j < piece.Width; j++)
                    {
                        string cell = piece.Cell(j, r);
                        if (cell == "|") continue;
                        if (across) cell = Transpose(cell);
                        string[] parts = cell.Split('|');
                        int x = across ? along : c.Start - 2 + j, y = across ? c.Start - 2 + j : along;
                        ground[x, y] = parts[0].Length > 0 ? parts[0] : null;
                        objects[x, y] = parts[1].Length > 0 ? parts[1] : null;
                    }
                }
                pos += dir * piece.Height;
            }
            return pieces;
        }

        private static void Row(string[,] ground, string[,] objects, bool across, int along, int start, bool treasure, bool beforeTreasure)
        {
            int from = treasure ? -2 : (beforeTreasure ? -2 : -1);
            for (int k = from; k <= Lane; k++)
            {
                int x = across ? along : start + k, y = across ? start + k : along;
                bool side = k == from || k == Lane || (beforeTreasure && k == -1);
                ground[x, y] = side ? UnderWall : FullBlack;
                objects[x, y] = side ? AllBlack : null;
            }
        }
    }
}
