using System;
using System.Collections.Generic;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Puppet Master's Theatre, laid out anew each visit: Exalted Sanctum's
    // PuppetTheatreMapGenerator and the parts of its RoomDungeon it uses (AGPL-3.0, as this
    // repository), over its rooms (rooms/TheatreRooms.cs). From the spawn a run of seven rooms to the
    // Puppet Master's stage, then 11 to 13 more rooms off any of them, each one in 12 (about) the
    // Oryx Puppet's treasure room. Rooms join door to door by halls three squares wide, filled with
    // breakable brown walls, each room mirrored at random (but the stage).
    public static class TheatreLayout
    {
        public const int Width = 128, Height = 128, Margin = 1, Lane = 3;
        public const int Route = 7, MinSide = 11, MaxSide = 13;
        public const double TreasureChance = 3.0 / 36;
        public const string Floor = "Wood Plank Floor", Wall = "Brown Wall", UnderWall = "Space", Breakable = "Destructible Brown Wall";
        public const string Boss = "The Puppet Master", Treasure = "Oryx Puppet", Cowardice = "Portal of Cowardice";

        public enum Kind { Spawn, Plain, Treasure, Boss }

        public sealed class Summary
        {
            public int Rooms, Hallways, Treasures, Breakables, Enemies, RouteRooms, Attempt;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<(int x, int y)> TreasureSpots = new List<(int, int)>();
            public readonly List<(int x, int y)> RoomSpots = new List<(int, int)>();
            public readonly List<(int x, int y)> RouteSpots = new List<(int, int)>();
            public readonly Dictionary<string, int> Kinds = new Dictionary<string, int>();
        }

        private struct Door
        {
            public char Side;
            public int Lane;
        }

        private sealed class Room
        {
            public RoomPrefab Prefab;
            public Kind Kind;
            public int X, Y;
            public bool MirrorX, MirrorY;
            public int W => Prefab.Width;
            public int H => Prefab.Height;

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H)
                    return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return Prefab.Cell(x, y);
            }

            public bool Floor(int mx, int my)
            {
                var c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && c[0] != UnderWall && !c[1].EndsWith(" Wall");
            }

            public int SpotX => X + (MirrorX ? W - 1 - Prefab.SpotX : Prefab.SpotX);
            public int SpotY => Y + (MirrorY ? H - 1 - Prefab.SpotY : Prefab.SpotY);

            public bool Overlaps(int x, int y, int w, int h, int gap) =>
                X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
        }

        private sealed class Hallway
        {
            public Room From, To;
            public int DX, DY, Start;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hallway> Hallways = new List<Hallway>();
            public readonly Dictionary<Room, List<Door>> Used = new Dictionary<Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();
            public Room Spawn, Boss;

            public List<Door> Free(Room r)
            {
                Used.TryGetValue(r, out var used);
                return DoorsOf(r).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && Math.Abs(u.Lane - d.Lane) < Lane + 2));
            }

            public void Use(Room r, Door d)
            {
                if (!Used.ContainsKey(r))
                    Used[r] = new List<Door>();
                Used[r].Add(d);
            }
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var layout = Build(random);
                if (layout == null)
                    continue;
                var grid = Paint(layout, out summary);
                summary.Attempt = attempt;
                return grid;
            }
            throw new InvalidOperationException($"The Puppet Master's Theatre found no layout for seed {seed}.");
        }

        private static char Opposite(char side) => side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';

        private static List<Door> DoorsOf(Room r)
        {
            var list = new List<Door>();
            foreach (var slot in r.Prefab.Doors)
            {
                var side = slot[0];
                var o = int.Parse(slot.Substring(1));
                if (side == 'N' || side == 'S')
                {
                    if (r.MirrorX) o = r.W - Lane - o;
                    if (r.MirrorY) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.X + o });
                }
                else
                {
                    if (r.MirrorY) o = r.H - Lane - o;
                    if (r.MirrorX) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.Y + o });
                }
            }
            return list;
        }

        private static bool Inside(int x, int y, int w, int h) =>
            x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;

        private static Room Attach(Layout layout, Room from, RoomPrefab prefab, Kind kind, bool mirror, Random random, bool mirrorY = true)
        {
            var doors = layout.Free(from);
            var lengths = TheatreRooms.HallLengths;
            for (var tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                var fd = doors[random.Next(doors.Count)];
                var room = new Room { Prefab = prefab, Kind = kind };
                room.MirrorX = mirror && random.Next(2) == 0;
                room.MirrorY = mirror && mirrorY && random.Next(2) == 0;
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0)
                    continue;
                var td = mine[random.Next(mine.Count)];
                var gap = lengths[random.Next(lengths.Length)] - 2;
                var across = fd.Side == 'W' || fd.Side == 'E';
                if (across) room.Y = fd.Lane - td.Lane;
                else room.X = fd.Lane - td.Lane;
                if (fd.Side == 'N') room.Y = from.Y - gap - room.H;
                else if (fd.Side == 'S') room.Y = from.Y + from.H + gap;
                else if (fd.Side == 'W') room.X = from.X - gap - room.W;
                else room.X = from.X + from.W + gap;
                if (!Inside(room.X, room.Y, room.W, room.H))
                    continue;
                var clash = false;
                foreach (var other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash)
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
                foreach (var other in layout.Rooms)
                    if (other != from && other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (var b in layout.HallBoxes)
                {
                    if (b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1) { clash = true; break; }
                    if (room.Overlaps(b[0], b[1], b[2], b[3], 0)) { clash = true; break; }
                }
                if (clash)
                    continue;
                var placed = new Door { Side = td.Side, Lane = td.Lane + (across ? room.Y : room.X) };
                layout.Rooms.Add(room);
                layout.Hallways.Add(new Hallway
                {
                    From = from, To = room, Start = fd.Lane,
                    DX = fd.Side == 'E' ? 1 : fd.Side == 'W' ? -1 : 0,
                    DY = fd.Side == 'S' ? 1 : fd.Side == 'N' ? -1 : 0
                });
                layout.HallBoxes.Add(new[] { hx, hy, hw, hh });
                layout.Use(from, fd);
                layout.Use(room, placed);
                return room;
            }
            return null;
        }

        private static Room AttachPlain(Layout layout, Room from, List<RoomPrefab> unused, bool through, Random random)
        {
            for (var tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0)
                    unused.AddRange(TheatreRooms.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                if (through && prefab.Doors.Length < 2)
                    continue;
                var room = Attach(layout, from, prefab, Kind.Plain, true, random);
                if (room == null)
                    continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static Layout Build(Random random)
        {
            var layout = new Layout();
            var spawn = new Room { Prefab = TheatreRooms.Spawns[random.Next(TheatreRooms.Spawns.Length)], Kind = Kind.Spawn };
            spawn.MirrorX = random.Next(2) == 0;
            spawn.MirrorY = random.Next(2) == 0;
            spawn.X = Margin + random.Next(Width - 2 * Margin - spawn.W);
            spawn.Y = Margin + random.Next(Height - 2 * Margin - spawn.H);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(TheatreRooms.Rooms);
            var parent = spawn;
            for (var i = 0; i < Route; i++)
            {
                var next = AttachPlain(layout, parent, unused, true, random);
                if (next == null)
                    return null;
                parent = next;
            }
            Room boss = null;
            for (var tries = 0; tries < 8 && boss == null; tries++)
                boss = Attach(layout, parent, TheatreRooms.Bosses[random.Next(TheatreRooms.Bosses.Length)], Kind.Boss, false, random);
            if (boss == null)
                return null;
            layout.Boss = boss;

            var side = random.Next(MinSide, MaxSide + 1);
            bool? treasure = null;
            for (var tries = 0; tries < 400 && side > 0; tries++)
            {
                treasure ??= random.NextDouble() < TreasureChance;
                var from = layout.Rooms[random.Next(layout.Rooms.Count)];
                Room room;
                if (treasure.Value)
                    room = Attach(layout, from, TheatreRooms.Treasures[random.Next(TheatreRooms.Treasures.Length)], Kind.Treasure, true, random, false);
                else
                    room = AttachPlain(layout, from, unused, false, random);
                if (room == null)
                    continue;
                side--;
                treasure = null;
            }
            return side > 0 ? null : layout;
        }

        private static RoomLayouts.Grid Paint(Layout layout, out Summary summary)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count };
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
            foreach (var h in layout.Hallways)
                Carve(g, h);

            for (var at = layout.Boss; at != null;)
            {
                summary.RouteSpots.Insert(0, (at.SpotX, at.SpotY));
                var back = layout.Hallways.Find(h => h.To == at);
                at = back?.From;
            }
            summary.RouteRooms = summary.RouteSpots.Count;
            foreach (var room in layout.Rooms)
            {
                summary.RoomSpots.Add((room.SpotX, room.SpotY));
                if (room.Kind == Kind.Treasure)
                    summary.Treasures++;
            }

            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var o = g.Object[x, y];
                    if (o == null)
                        continue;
                    if (o == Breakable)
                        summary.Breakables++;
                    else if (o == Treasure)
                        summary.TreasureSpots.Add((x, y));
                    else if (o.EndsWith(" Puppet") || o.StartsWith("Puppet "))
                    {
                        summary.Enemies++;
                        summary.Kinds.TryGetValue(o, out var n);
                        summary.Kinds[o] = n + 1;
                    }
                }

            var s0 = layout.Spawn;
            summary.SpawnX = s0.SpotX;
            summary.SpawnY = s0.SpotY;
            g.Object[s0.SpotX, s0.SpotY] = Cowardice;
            g.Spawn.Add((s0.SpotX, s0.SpotY));
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            return g;
        }

        // a hall: its lanes floored and filled with breakable walls up to each room's first floor,
        // its two sides walled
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
                    if (!g.In(x, y))
                        continue;
                    if (!side)
                    {
                        g.Ground[x, y] = Floor;
                        g.Object[x, y] = Breakable;
                    }
                    else if (g.Ground[x, y] == null)
                    {
                        g.Ground[x, y] = UnderWall;
                        g.Object[x, y] = Wall;
                    }
                }
            }
        }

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
