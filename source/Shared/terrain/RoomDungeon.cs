// Rooms joined door to door by halls, as Exalted Sanctum lays out its room dungeons: its
// realm/worlds/RoomDungeon.cs and RoomPrefab.cs (AGPL-3.0, as this repository). A Style says the
// grounds, hall widths and how halls are painted; rooms may be mirrored. MadLabLayout uses it.
using System;
using System.Collections.Generic;

namespace Shared.terrain
{
    public sealed class RoomDungeon
    {
        // a room drawn as rows of letters (two a cell when Wide), each one of its Cells
        // ("ground|object"; "|" outside the room); SpotX/Y where its spawn or boss stands
        public sealed class Prefab
        {
            public string Name;
            public string Capture;
            public int CaptureX, CaptureY;
            public int SpotX, SpotY;
            public int DoorX = -1, DoorWidth;
            public string[] Cells;
            public string[] Rows;
            public bool Wide;

            public int Width { get { return Wide ? Rows[0].Length / 2 : Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Cell(int x, int y)
            {
                if (!Wide) return Cells[Alphabet.IndexOf(Rows[y][x])];
                return Cells[Alphabet.IndexOf(Rows[y][2 * x]) * Alphabet.Length + Alphabet.IndexOf(Rows[y][2 * x + 1])];
            }

            private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";
        }

        public enum Kind
        {
            Spawn,
            Plain,
            Star,
            Boss
        }

        public sealed class Style
        {
            public int Width = 256, Height = 256, Margin = 3, Lane = 5;
            public Prefab[] Rooms;
            public int[] HallLengths;
            public Func<Prefab, bool> IsStar = p => false;
            public Func<string, bool> FloorGround;
            public bool FlatMouths;
            public Action<string[,], string[,], int, int, bool> PaintLane;
            public Action<string[,], string[,], int, int, bool> PaintSide;
            public double StarChance;
        }

        public sealed class Room
        {
            public Prefab Prefab;
            public Kind Kind;
            public int X, Y;
            public bool MirrorX, MirrorY;
            internal Style Style;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return MirrorSided(Prefab.Cell(x, y), MirrorX, MirrorY);
            }

            private static string MirrorSided(string cell, bool mirrorX, bool mirrorY)
            {
                if (!mirrorX && !mirrorY) return cell;
                int bar = cell.IndexOf('|');
                if (bar < 0 || string.CompareOrdinal(cell, bar + 1, "MadLab ", 0, 7) != 0) return cell;
                string o = cell.Substring(bar + 1);
                if (!o.StartsWith("MadLab Warning ") && !o.StartsWith("MadLab Cables ")) return cell;
                int sp = o.LastIndexOf(' ');
                var dir = o.Substring(sp + 1).ToCharArray();
                for (int i = 0; i < dir.Length; i++)
                {
                    if (mirrorX && dir[i] == 'L') dir[i] = 'R'; else if (mirrorX && dir[i] == 'R') dir[i] = 'L';
                    else if (mirrorY && dir[i] == 'U') dir[i] = 'D'; else if (mirrorY && dir[i] == 'D') dir[i] = 'U';
                }
                return cell.Substring(0, bar + 1) + o.Substring(0, sp + 1) + new string(dir);
            }

            public bool Floor(int mx, int my)
            {
                string[] c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && Style.FloorGround(c[0]) && !c[1].EndsWith(" Wall");
            }

            public int SpotX { get { return X + (MirrorX ? W - 1 - Prefab.SpotX : Prefab.SpotX); } }
            public int SpotY { get { return Y + (MirrorY ? H - 1 - Prefab.SpotY : Prefab.SpotY); } }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        public sealed class Hallway
        {
            public Room From, To;
            public int DX, DY;
            public int Start;
        }

        public readonly Style S;
        public readonly List<Room> Rooms = new List<Room>();
        public readonly List<Hallway> Hallways = new List<Hallway>();
        public Room Spawn, Boss;

        public RoomDungeon(Style style)
        {
            S = style;
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        public Room NewRoom(Prefab prefab, Kind kind)
        {
            return new Room { Prefab = prefab, Kind = kind, Style = S };
        }

        public int HallwaysOf(Room room)
        {
            return Hallways.FindAll(h => h.From == room || h.To == room).Count;
        }

        public Room AttachPlain(Room from, List<Prefab> unused, Random random, bool stars)
        {
            if (stars && S.StarChance > 0 && pending == null) { pending = random.NextDouble() < S.StarChance; pendingTries = 0; }
            bool? wantStar = stars && S.StarChance > 0 ? pending : null;
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(S.Rooms);
                if (wantStar != null && !unused.Exists(p => S.IsStar(p) == wantStar.Value)) unused.AddRange(Array.FindAll(S.Rooms, p => S.IsStar(p) == wantStar.Value));
                var prefab = wantStar == null ? unused[random.Next(unused.Count)] : PickKind(unused, wantStar.Value, random);
                if (!stars && S.IsStar(prefab)) continue;
                int[] way = Ways[random.Next(Ways.Length)];
                Kind kind = S.IsStar(prefab) ? Kind.Star : Kind.Plain;
                Room room = Attach(from, prefab, kind, way[0], way[1], random.Next(2) == 0, random.Next(2) == 0, -1, random);
                if (room == null) continue;
                unused.Remove(prefab);
                if (wantStar != null) pending = null;
                return room;
            }
            if (wantStar != null && ++pendingTries >= 20) pending = null;
            return null;
        }

        private bool? pending;
        private int pendingTries;

        private Prefab PickKind(List<Prefab> unused, bool star, Random random)
        {
            var some = unused.FindAll(p => S.IsStar(p) == star);
            return some[random.Next(some.Count)];
        }

        public Room AttachAnyWay(Room from, Prefab prefab, Kind kind, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                int[] way = Ways[random.Next(Ways.Length)];
                Room room = Attach(from, prefab, kind, way[0], way[1], random.Next(2) == 0, random.Next(2) == 0, -1, random);
                if (room != null) return room;
            }
            return null;
        }

        private int Gap(Random random)
        {
            int[] lengths = S.HallLengths;
            return Math.Max(2, lengths[random.Next(lengths.Length)]) - 2;
        }

        public Room Attach(Room from, Prefab prefab, Kind kind, int dx, int dy, bool mirrorX, bool mirrorY, int door, Random random)
        {
            int Lane = S.Lane;
            var room = new Room { Prefab = prefab, Kind = kind, MirrorX = mirrorX, MirrorY = mirrorY, Style = S };
            bool across = dx != 0;
            int step = dx + dy;
            for (int tries = 0; tries < 16; tries++)
            {
                int gap = Gap(random);
                if (dx > 0) room.X = from.X + from.W + gap;
                else if (dx < 0) room.X = from.X - gap - room.W;
                if (dy > 0) room.Y = from.Y + from.H + gap;
                else if (dy < 0) room.Y = from.Y - gap - room.H;
                int lane;
                if (door >= 0)
                {
                    int span = across ? from.H : from.W;
                    int local = across ? (mirrorY ? room.H - Lane - door : door) : (mirrorX ? room.W - Lane - door : door);
                    lane = (across ? from.Y : from.X) + 2 + random.Next(Math.Max(1, span - Lane - 4));
                    if (across) room.Y = lane - local;
                    else room.X = lane - local;
                }
                else
                {
                    if (across) room.Y = from.Y + from.H / 2 - room.H / 2 + random.Next(-6, 7);
                    else room.X = from.X + from.W / 2 - room.W / 2 + random.Next(-6, 7);
                    lane = -1;
                }
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (Room other in Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 0)) { clash = true; break; }
                if (clash) continue;
                var good = new List<int>();
                int lo = across ? Math.Max(from.Y, room.Y) : Math.Max(from.X, room.X);
                int hi = across ? Math.Min(from.Y + from.H, room.Y + room.H) : Math.Min(from.X + from.W, room.X + room.W);
                for (int s = lo + 1; s + Lane < hi; s++)
                {
                    if (lane >= 0 && s != lane) continue;
                    bool ok = true;
                    for (int k = 0; k < Lane && ok; k++)
                        ok = Reaches(from, across, s + k) && Reaches(room, across, s + k);
                    if (ok && S.FlatMouths) ok = Flat(from, across, s, step) && Flat(room, across, s, -step);
                    if (ok) good.Add(s);
                }
                if (good.Count == 0) continue;
                good.Sort((a, b) => Math.Abs(a - (lo + hi - Lane) / 2).CompareTo(Math.Abs(b - (lo + hi - Lane) / 2)));
                int start = good[random.Next(Math.Min(3, good.Count))];
                var hall = new Hallway { From = from, To = room, DX = dx, DY = dy, Start = start };
                int hx, hy, hw, hh;
                HallBox(hall, out hx, out hy, out hw, out hh);
                foreach (Room other in Rooms)
                    if (other != from && other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (Hallway h in Hallways)
                {
                    int ox, oy, ow, oh;
                    HallBox(h, out ox, out oy, out ow, out oh);
                    if (ox - 1 < hx + hw && hx < ox + ow + 1 && oy - 1 < hy + hh && hy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, 0)) { clash = true; break; }
                }
                if (clash) continue;
                Rooms.Add(room);
                Hallways.Add(hall);
                return room;
            }
            return null;
        }

        private bool Flat(Room room, bool across, int start, int step)
        {
            int edge = LaneEdge(room, across, start, step);
            for (int k = 0; k < S.Lane; k++)
                if (LaneEdge(room, across, start + k, step) != edge) return false;
            foreach (int line in new[] { start - 1, start + S.Lane })
            {
                string o = across ? room.Cell(edge + step, line).Split('|')[1] : room.Cell(line, edge + step).Split('|')[1];
                if (!o.EndsWith(" Wall")) return false;
            }
            return true;
        }

        private static bool Reaches(Room room, bool across, int line)
        {
            if (across)
            {
                if (line < room.Y || line >= room.Y + room.H) return false;
                for (int x = room.X; x < room.X + room.W; x++)
                    if (room.Floor(x, line)) return true;
            }
            else
            {
                if (line < room.X || line >= room.X + room.W) return false;
                for (int y = room.Y; y < room.Y + room.H; y++)
                    if (room.Floor(line, y)) return true;
            }
            return false;
        }

        private void HallBox(Hallway h, out int x, out int y, out int w, out int hh)
        {
            Room a = h.From, b = h.To;
            if (h.DX != 0)
            {
                x = h.DX > 0 ? a.X + a.W : b.X + b.W;
                w = (h.DX > 0 ? b.X : a.X) - x;
                y = h.Start - 1;
                hh = S.Lane + 2;
            }
            else
            {
                y = h.DY > 0 ? a.Y + a.H : b.Y + b.H;
                hh = (h.DY > 0 ? b.Y : a.Y) - y;
                x = h.Start - 1;
                w = S.Lane + 2;
            }
        }

        public bool Inside(int x, int y, int w, int h)
        {
            return x >= S.Margin && y >= S.Margin && x + w <= S.Width - S.Margin && y + h <= S.Height - S.Margin;
        }

        public void Paint(string[,] ground, string[,] objects)
        {
            foreach (Room room in Rooms)
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            foreach (Hallway h in Hallways)
                Carve(ground, objects, h);
        }

        private void Carve(string[,] ground, string[,] objects, Hallway h)
        {
            int Lane = S.Lane;
            bool across = h.DX != 0;
            int step = h.DX + h.DY;
            Room from = h.From, to = h.To;
            int ea = Edge(from, across, h.Start, step), eb = Edge(to, across, h.Start, -step);
            for (int k = -1; k <= Lane; k++)
            {
                int line = h.Start + k;
                bool side = k < 0 || k == Lane;
                int a = ea, b = eb;
                int first = Math.Min(a, b), last = Math.Max(a, b);
                if (!side)
                {
                    a = LaneEdge(from, across, line, step);
                    b = LaneEdge(to, across, line, -step);
                    first = Math.Min(a, b) + 1;
                    last = Math.Max(a, b) - 1;
                }
                for (int t = first; t <= last; t++)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (!side) S.PaintLane(ground, objects, x, y, ground[x, y] != null);
                    else S.PaintSide(ground, objects, x, y, t == ea + step || t == eb - step);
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

        private int Edge(Room room, bool across, int start, int step)
        {
            int best = step > 0 ? int.MaxValue : int.MinValue;
            for (int k = 0; k < S.Lane; k++)
            {
                int e = LaneEdge(room, across, start + k, step);
                best = step > 0 ? Math.Min(best, e) : Math.Max(best, e);
            }
            return best;
        }
    }
}
