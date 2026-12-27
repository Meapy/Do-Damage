// The Mad Lab laid out anew each visit, as Exalted Sanctum lays it out (its
// realm/worlds/MadLabMapGenerator.cs, AGPL-3.0, as this repository): from the spawn and its vat
// a run of seven to nine rooms to Dr Terrible's vat and lab, five or six more off them, one or two
// on the way shut by breakable walls; rooms from rooms/MadLabRooms.cs joined by halls four lanes
// wide (RoomDungeon), mirrored at random. The Horrific Creation's room lies behind Dr Terrible's,
// past a secret wall (Blue Torch Walls). MadLabWorld runs it.
using System;
using System.Collections.Generic;
using Shared.resources;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    public static class MadLabLayout
    {
        public const int Width = 512, Height = 512;
        public const int MinRoute = 7, MaxRoute = 9;
        public const int MinSide = 5, MaxSide = 6;
        public const string Floor = "Lab Floor", HallWall = "Lab Wall", CornerWall = "Lab Emergency Wall", UnderWall = "Space";
        public const string Boss = "Dr Terrible", Coil = "Tesla Coil", Breakable = "Lab Destructible Wall", SecretWall = "Blue Torch Wall";
        public const int CreationDX = -1, CreationDY = -22;

        public sealed class Summary
        {
            public int Seed, Attempt, Rooms, Hallways, Coils, Enemies, ClosedRooms, Breakables, RouteRooms;
            public int CoilsInVats;
            public int SpawnX, SpawnY, BossX, BossY, CreationX, CreationY;
            public readonly List<int[]> SecretWalls = new List<int[]>();
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<int[]> CoilSpots = new List<int[]>();
            public readonly List<int[]> BreakableSpots = new List<int[]>();
            public RoomDungeon Layout;
        }

        private static readonly HashSet<string> Corners = new HashSet<string>(MadLabRooms.Corners);

        // (the Elder lab's too)
        public static bool IsVat(string ground) { return ground != null && ground.Contains("Lab ") && ground.Contains(" Vat "); }

        // the lamps that light the Elder lab (tools/make_elder.py's LAMPS names it too)
        public const string Lamp = "Elder Work Lamp";

        // a layout as the Elder lab's: its Elder grounds, walls and monsters, and work lamps by the
        // walls, none in a vat
        public static void ToElder(XmlData data, RoomLayouts.Grid grid) { RoomLayouts.ToElder(data, grid, Lamp, IsVat); }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                List<RoomDungeon.Room> closed;
                List<int[]> sides;
                RoomDungeon layout = BuildLayout(random, out closed, out sides);
                if (layout != null)
                {
                    var g = Paint(layout, closed, sides, random, out summary);
                    summary.Seed = seed;
                    summary.Attempt = attempt;
                    return g;
                }
            }
            throw new InvalidOperationException("The Mad Lab found no layout for seed " + seed + ".");
        }

        private static RoomDungeon.Style NewStyle(List<int[]> sides)
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Lane = 4,
                Rooms = MadLabRooms.Rooms,
                HallLengths = MadLabRooms.HallLengths,
                FloorGround = g => g != UnderWall,
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = Floor;
                    objects[x, y] = null;
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] == null)
                    {
                        ground[x, y] = UnderWall;
                        objects[x, y] = HallWall;
                    }
                    else if (ring && objects[x, y] != null && objects[x, y].EndsWith(" Wall"))
                    {
                        objects[x, y] = CornerWall;
                        sides.Add(new[] { x, y });
                    }
                }
            };
        }

        public struct Door
        {
            public char Side;
            public int Lane;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        public static List<Door> DoorsOf(RoomDungeon.Room r)
        {
            var list = new List<Door>();
            string[] slots;
            if (!MadLabRooms.Doors.TryGetValue(r.Prefab.Name, out slots)) return list;
            foreach (string slot in slots)
            {
                char side = slot[0];
                int o = int.Parse(slot.Substring(1));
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

        private const int Lane = 4;

        private sealed class Placing
        {
            public RoomDungeon Layout;
            public readonly Dictionary<RoomDungeon.Room, List<Door>> Used = new Dictionary<RoomDungeon.Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();

            public List<Door> Free(RoomDungeon.Room r)
            {
                List<Door> used;
                Used.TryGetValue(r, out used);
                return DoorsOf(r).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && u.Lane == d.Lane));
            }

            public void Use(RoomDungeon.Room r, Door d)
            {
                if (!Used.ContainsKey(r)) Used[r] = new List<Door>();
                Used[r].Add(d);
            }
        }

        private static RoomDungeon.Room Attach(Placing pl, RoomDungeon.Room from, RoomDungeon.Prefab prefab, RoomDungeon.Kind kind, string sides,
            bool mirror, int[] lengths, Random random)
        {
            var layout = pl.Layout;
            var doors = pl.Free(from).FindAll(d => sides == null || sides.IndexOf(d.Side) >= 0);
            for (int tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                Door fd = doors[random.Next(doors.Count)];
                var room = layout.NewRoom(prefab, kind);
                room.MirrorX = mirror && random.Next(2) == 0;
                room.MirrorY = mirror && random.Next(2) == 0;
                room.X = room.Y = 0;
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0) continue;
                Door td = mine[random.Next(mine.Count)];
                int gap = lengths[random.Next(lengths.Length)] - 2;
                bool across = fd.Side == 'W' || fd.Side == 'E';
                if (across) room.Y = fd.Lane - td.Lane;
                else room.X = fd.Lane - td.Lane;
                if (fd.Side == 'N') room.Y = from.Y - gap - room.H;
                else if (fd.Side == 'S') room.Y = from.Y + from.H + gap;
                else if (fd.Side == 'W') room.X = from.X - gap - room.W;
                else room.X = from.X + from.W + gap;
                if (!layout.Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (var other in layout.Rooms)
                {
                    if (other == from) continue;
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 0)) { clash = true; break; }
                }
                if (clash) continue;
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
                    if (hw > 0 && hh > 0 && other != from && other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (var b in pl.HallBoxes)
                {
                    if (hw > 0 && hh > 0 && b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1) { clash = true; break; }
                    if (room.Overlaps(b[0], b[1], b[2], b[3], 0)) { clash = true; break; }
                }
                if (clash) continue;
                Door placed = new Door { Side = td.Side, Lane = td.Lane + (across ? room.Y : room.X) };
                layout.Rooms.Add(room);
                layout.Hallways.Add(new RoomDungeon.Hallway
                {
                    From = from, To = room, Start = fd.Lane,
                    DX = fd.Side == 'E' ? 1 : fd.Side == 'W' ? -1 : 0, DY = fd.Side == 'S' ? 1 : fd.Side == 'N' ? -1 : 0
                });
                if (hw > 0 && hh > 0) pl.HallBoxes.Add(new[] { hx, hy, hw, hh });
                pl.Use(from, fd);
                pl.Use(room, placed);
                return room;
            }
            return null;
        }

        private static RoomDungeon.Room AttachPlain(Placing pl, RoomDungeon.Room from, List<RoomDungeon.Prefab> unused, bool through, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(MadLabRooms.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                string[] slots;
                if (through && (!MadLabRooms.Doors.TryGetValue(prefab.Name, out slots) || slots.Length < 2)) continue;
                var room = Attach(pl, from, prefab, RoomDungeon.Kind.Plain, null, true, LengthsBetween(from.Prefab, prefab), random);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static readonly int[] Adjacent = { 1 };

        private static readonly int[] PlainLengths = Array.FindAll(MadLabRooms.HallLengths, n => n > 1);
        private static readonly string[] SharedWall = { "Room23", "Room25", "Room27" };

        private static int[] LengthsBetween(RoomDungeon.Prefab a, RoomDungeon.Prefab b)
        {
            bool cluster = a.Name == "Room24" && Array.IndexOf(SharedWall, b.Name) >= 0 || b.Name == "Room24" && Array.IndexOf(SharedWall, a.Name) >= 0;
            return cluster ? Adjacent : PlainLengths;
        }

        private static RoomDungeon BuildLayout(Random random, out List<RoomDungeon.Room> closed, out List<int[]> sides)
        {
            sides = new List<int[]>();
            closed = new List<RoomDungeon.Room>();
            var style = NewStyle(sides);
            var layout = new RoomDungeon(style);
            var pl = new Placing { Layout = layout };
            var spawn = layout.NewRoom(MadLabRooms.Spawns[random.Next(MadLabRooms.Spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height - 120 + random.Next(-20, 21);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            RoomDungeon.Prefab[] spawnVats = Array.FindAll(MadLabRooms.Vats, p => p.Width == 10), bossVats = Array.FindAll(MadLabRooms.Vats, p => p.Width == 8);
            RoomDungeon.Room vat = Attach(pl, spawn, spawnVats[random.Next(spawnVats.Length)], RoomDungeon.Kind.Plain, "N", false, Adjacent, random);
            if (vat == null) return null;

            var unused = new List<RoomDungeon.Prefab>(MadLabRooms.Rooms);
            var route = new List<RoomDungeon.Room>();
            RoomDungeon.Room parent = vat;
            int plain = random.Next(MinRoute, MaxRoute + 1);
            for (int i = 0; i < plain; i++)
            {
                RoomDungeon.Room next = AttachPlain(pl, parent, unused, true, random);
                if (next == null) return null;
                route.Add(next);
                parent = next;
            }
            RoomDungeon.Room bossVat = null, boss = null;
            var bossPiece = MadLabRooms.Bosses[random.Next(MadLabRooms.Bosses.Length)];
            for (int tries = 0; tries < 12 && boss == null; tries++)
            {
                int boxes = pl.HallBoxes.Count;
                bossVat = Attach(pl, parent, bossVats[random.Next(bossVats.Length)], RoomDungeon.Kind.Plain, "N", false, PlainLengths, random);
                if (bossVat == null) continue;
                boss = Attach(pl, bossVat, bossPiece, RoomDungeon.Kind.Boss, "N", false, Adjacent, random);
                if (boss == null)
                {
                    layout.Rooms.Remove(bossVat);
                    layout.Hallways.RemoveAll(h => h.To == bossVat);
                    pl.Used[parent].RemoveAt(pl.Used[parent].Count - 1);
                    pl.HallBoxes.RemoveRange(boxes, pl.HallBoxes.Count - boxes);
                    bossVat = null;
                }
            }
            if (boss == null) return null;
            layout.Boss = boss;

            var fixedRooms = new HashSet<RoomDungeon.Room> { spawn, vat, bossVat, boss };
            int side = random.Next(MinSide, MaxSide + 1);
            for (int tries = 0; tries < 300 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (fixedRooms.Contains(from)) continue;
                if (AttachPlain(pl, from, unused, false, random) != null) side--;
            }
            if (side > 0) return null;

            int shut = random.Next(1, 3);
            var candidates = new List<RoomDungeon.Room>(route);
            while (shut-- > 0 && candidates.Count > 0)
            {
                var r = candidates[random.Next(candidates.Count)];
                candidates.Remove(r);
                closed.Add(r);
            }
            return layout;
        }

        private static RoomLayouts.Grid Paint(RoomDungeon layout, List<RoomDungeon.Room> closed, List<int[]> sides, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, ClosedRooms = closed.Count, Layout = layout };
            layout.Paint(ground, objects);
            foreach (int[] s in sides)
            {
                RoomDungeon.Room owner = layout.Rooms.Find(r => s[0] >= r.X && s[0] < r.X + r.W && s[1] >= r.Y && s[1] < r.Y + r.H);
                if (owner != null && !Corners.Contains(owner.Prefab.Name)) objects[s[0], s[1]] = HallWall;
            }
            foreach (RoomDungeon.Room room in closed)
                foreach (RoomDungeon.Hallway h in layout.Hallways)
                {
                    if (h.From != room && h.To != room) continue;
                    bool across = h.DX != 0;
                    int step = room == h.To ? h.DX + h.DY : -(h.DX + h.DY);
                    for (int k = 0; k < layout.S.Lane; k++)
                    {
                        int line = h.Start + k;
                        int lo = across ? room.X : room.Y, hi = lo + (across ? room.W : room.H) - 1;
                        for (int t = step > 0 ? lo + 1 : hi - 1; t >= lo + 1 && t <= hi - 1; t += step)
                        {
                            int x = across ? t : line, y = across ? line : t;
                            if (!room.Floor(x, y)) continue;
                            int rx = across ? t - step : line, ry = across ? line : t - step;
                            objects[rx, ry] = Breakable;
                            summary.BreakableSpots.Add(new[] { rx, ry });
                            break;
                        }
                    }
                }
            summary.Breakables = summary.BreakableSpots.Count;

            var routeSet = new HashSet<RoomDungeon.Room>();
            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                routeSet.Add(at);
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            summary.RouteRooms = routeSet.Count;
            foreach (RoomDungeon.Room room in layout.Rooms)
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });

            var map = new RoomLayouts.Grid(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    string o = objects[x, y];
                    // the secret wall before the Horrific Creation's room stays on the map; the
                    // world takes it away when the door opens
                    if (o == SecretWall)
                        summary.SecretWalls.Add(new[] { x, y });
                    map.Ground[x, y] = ground[x, y];
                    map.Object[x, y] = o;
                    if (o == null) continue;
                    if (o == Coil) { summary.Coils++; summary.CoilSpots.Add(new[] { x, y }); if (IsVat(ground[x, y])) summary.CoilsInVats++; }
                    else if (o == "Mini Bot" || o == "Rampage Cyborg" || o == "Escaped Experiment" || o == "Enforcer Bot 3000" || o == "Crusher Abomination")
                        summary.Enemies++;
                }
            RoomDungeon.Room s0 = layout.Spawn;
            summary.SpawnX = s0.SpotX;
            summary.SpawnY = s0.SpotY;
            map.Object[s0.SpotX, s0.SpotY] = "Portal of Cowardice";
            map.Spawn.Add((s0.SpotX, s0.SpotY));
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            summary.CreationX = summary.BossX + CreationDX;
            summary.CreationY = summary.BossY + CreationDY;
            return map;
        }
    }
}
