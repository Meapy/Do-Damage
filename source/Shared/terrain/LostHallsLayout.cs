using System;
using System.Collections.Generic;
using System.Linq;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Lost Halls, laid out anew each visit: Exalted Sanctum's LostHallsMapGenerator (AGPL-3.0, as this
    // repository) over its rooms (rooms/LostHallsRooms.cs). On a grid of up to 9 by 9 rooms one way leads
    // from the spawn past nine rooms to the Marble Defender, with the Marble Colossus's room behind it; one
    // visit in three a square of four rooms on the way is a loop, and counts as one. Six splits leave it:
    // five end in a pot room, each with one flame pot, and one in the Agonized Titan's room, entered from
    // its south only. Each other room holds one group of monsters. LostHallsWorld opens the doors and flies
    // the flames.
    public static class LostHallsLayout
    {
        public const int Width = 256, Height = 256;
        public const int Pitch = LostHallsRooms.Pitch, Size = LostHallsRooms.Size, Door = LostHallsRooms.Door, Lanes = LostHallsRooms.Lanes;
        public const int Between = 9, Dead = 6, PotRoomCount = 5, MaxBranch = 4;
        // how near the spawn no Crusade stands, in rooms
        public const int NoCrusadeWithin = 2;
        public const string Sentry = "LH Spectral Sentry", HallTile = "LH Hall Tile", UnderWall = "Space", BossWall = "LH Boss Wall",
            MainWall = "LH Main Wall", Pillar = "LH Spawn Pillar", Titan = "LH Agonized Titan", CultLocked = "LH Cult Portal Locked",
            CultOpen = "LH Cult Portal", Defender = "LH Marble Defender", Colossus = "LH Marble Colossus", Statue = "LH Marble Defender S",
            // unseen in the middle of the Colossus's room (ColossusArena finds the room by it)
            Middle = "LH Monster Spawner", Entrance = "Portal of Cowardice";
        public static readonly string[] Kinds = { "Crusade", "Oryx", "Golem", "Grotto" };

        public enum Kind { Spawn, Main, Loop, Branch, Pot, Treasure, Defender }

        public sealed class Room
        {
            // the grid cell, and the ring's top left square
            public int CX, CY, X, Y;
            public Kind Kind;
            // on the way: rooms from the spawn (the loop's two share one); off it, which split it hangs on
            public int Step = -1, Branch = -1;
            // Crusade, Oryx, Golem, Grotto or Sentry
            public string Group;
            public LostHallsRooms.Piece Piece;
            public readonly List<char> Doors = new List<char>();
            public int MidX => X + Size / 2;
            public int MidY => Y + Size / 2;
        }

        public sealed class Summary
        {
            public int GridW, GridH, OriginX, OriginY, Hallways, Enemies, Splits;
            public bool Loop;
            // which way the Colossus's room lies from the Defender's
            public char BossFacing;
            public Room Spawn, DefenderRoom, Treasure;
            public readonly List<Room> Rooms = new List<Room>();
            // the spawn to the Defender's room, the loop's rooms in order
            public readonly List<Room> Main = new List<Room>();
            public readonly List<List<Room>> Branches = new List<List<Room>>();
            public int SpawnX, SpawnY, DefenderX, DefenderY, ColossusX, ColossusY, TitanX, TitanY, CultX, CultY;
            public readonly List<(int x, int y, char side)> SpawnPillars = new List<(int, int, char)>();
            public readonly Dictionary<char, List<(int x, int y)>> SpawnWalls = new Dictionary<char, List<(int, int)>>();
            // the Boss Walls behind the Defender
            public readonly List<(int x, int y)> BossDoor = new List<(int, int)>();
            // the squares the waking Colossus walls up, in which of its three goes, and whether in the hallway
            public readonly List<(int x, int y, int batch, bool hallway)> BossSeal = new List<(int, int, int, bool)>();
            public readonly List<(int x, int y)> Statues = new List<(int, int)>();
            // the five flame pots and their numbers (LH Pot 3 to 7)
            public readonly List<(int x, int y, int pot)> FlamePots = new List<(int, int, int)>();
            // the eyes and pillars with a colour of their own, by their AltTexture
            public readonly List<(int x, int y, int look)> Eyes = new List<(int, int, int)>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
            // each hallway's two grid cells: cx1, cy1, cx2, cy2
            public readonly List<int[]> Edges = new List<int[]>();
        }

        private static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        private const string Sides = "NESW";

        /// <summary>The Elder halls: every ground and object its Elder copy, lit by braziers. None stands in the Colossus's
        /// room, where the fight needs its floor.</summary>
        public static void ToElder(Shared.resources.XmlData data, RoomLayouts.Grid grid, Summary s)
        {
            RoomLayouts.ToElder(data, grid);
            for (var x = 0; x < grid.W; x++)
                for (var y = 0; y < grid.H; y++)
                    if (grid.Object[x, y] == RoomLayouts.Brazier && Math.Sqrt(Math.Pow(x - s.ColossusX, 2) + Math.Pow(y - s.ColossusY, 2)) < 14)
                        grid.Object[x, y] = null;
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var plan = Layout(random);
                if (plan == null)
                    continue;
                Sentries(plan, new Random(unchecked(seed * 31 + 2007)));
                summary = plan;
                return Paint(plan, random);
            }
            throw new InvalidOperationException("The Lost Halls found no layout for seed " + seed + ".");
        }

        // ---- the grid ----

        private sealed class Plan
        {
            public int W, H;
            public Room[,] Cells;
            public bool[,] Reserved;
            public bool Free(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && Cells[x, y] == null && !Reserved[x, y]; }
        }

        private static void Join(Summary s, Room a, Room b)
        {
            int d = b.CX > a.CX ? 1 : b.CX < a.CX ? 3 : b.CY > a.CY ? 2 : 0;
            a.Doors.Add(Sides[d]);
            b.Doors.Add(Sides[(d + 2) % 4]);
            s.Edges.Add(new[] { a.CX, a.CY, b.CX, b.CY });
        }

        private static Room Put(Plan g, Summary s, int x, int y, Kind kind)
        {
            var r = new Room { CX = x, CY = y, Kind = kind };
            g.Cells[x, y] = r;
            s.Rooms.Add(r);
            return r;
        }

        private static Summary Layout(Random random)
        {
            var s = new Summary();
            // 9 by 9 mostly, 9 by 8, 8 by 9 or 8 by 8 at times
            int roll = random.Next(6);
            s.GridW = roll == 1 || roll == 3 ? 8 : 9;
            s.GridH = roll == 2 || roll == 3 ? 8 : 9;
            var g = new Plan { W = s.GridW, H = s.GridH, Cells = new Room[s.GridW, s.GridH], Reserved = new bool[s.GridW, s.GridH] };
            s.Loop = random.Next(3) == 0;

            // the way: the spawn, 9 rooms (a loop's square counting as one), the Defender's room, then the Colossus's
            var cells = new List<int[]>();
            int sx = random.Next(g.W), sy = random.Next(g.H);
            int loopAt = s.Loop ? random.Next(Between + 1) : -1;
            if (!Walk(g, random, sx, sy, cells, loopAt, Between + 1 + LoopExtra(loopAt))) return null;
            var spawn = Put(g, s, sx, sy, Kind.Spawn);
            spawn.Step = 0;
            s.Spawn = spawn;
            s.Main.Add(spawn);
            Room prev = spawn;
            for (int i = 0; i < cells.Count; i++)
            {
                int[] c = cells[i];
                if (c.Length == 4)
                {
                    // the loop: the two rooms stand corner to corner, and both corners between them join each
                    var a = Put(g, s, c[0], prev.CY, Kind.Loop);
                    var b = Put(g, s, prev.CX, c[1], Kind.Loop);
                    a.Step = b.Step = i + 1;
                    Join(s, prev, a);
                    Join(s, prev, b);
                    s.Main.Add(a);
                    s.Main.Add(b);
                    var next = Put(g, s, c[0], c[1], i + 1 == cells.Count - 1 ? Kind.Defender : Kind.Main);
                    next.Step = i + 2;
                    Join(s, a, next);
                    Join(s, b, next);
                    s.Main.Add(next);
                    prev = next;
                    i++;
                    continue;
                }
                var r = Put(g, s, c[0], c[1], i == cells.Count - 1 ? Kind.Defender : Kind.Main);
                r.Step = i + 1;
                Join(s, prev, r);
                s.Main.Add(r);
                prev = r;
            }
            s.DefenderRoom = prev;
            Room before = s.Main[s.Main.Count - 2];
            int f = s.DefenderRoom.CX > before.CX ? 1 : s.DefenderRoom.CX < before.CX ? 3 : s.DefenderRoom.CY > before.CY ? 2 : 0;
            s.BossFacing = Sides[f];
            // the Colossus's room: two cells on the way it was going, each with its neighbours across
            int px = DY[f] != 0 ? 1 : 0, py = DX[f] != 0 ? 1 : 0;
            for (int k = 1; k <= 2; k++)
                for (int side = -1; side <= 1; side++)
                {
                    int x = s.DefenderRoom.CX + DX[f] * k + px * side, y = s.DefenderRoom.CY + DY[f] * k + py * side;
                    if (!g.Free(x, y) || !Inner(g, x, y)) return null;
                    g.Reserved[x, y] = true;
                }

            // the splits: the Titan's first (its rules are the tightest), then the five pot rooms
            var hosts = new List<Room>();
            foreach (Room r in s.Main)
                if (r.Kind != Kind.Defender) hosts.Add(r);
            var noSplit = new HashSet<Room>();
            for (int k = 0; k < Dead; k++)
            {
                bool treasure = k == 0;
                List<Room> chain = null;
                for (int tries = 0; tries < 40 && chain == null; tries++)
                {
                    Room host = hosts[random.Next(hosts.Count)];
                    if (noSplit.Contains(host)) continue;
                    int length = treasure ? 2 + random.Next(MaxBranch - 1) : 1 + random.Next(MaxBranch);
                    chain = Branch(g, s, random, host, length, treasure, k);
                }
                if (chain == null) return null;
                s.Branches.Add(chain);
                if (treasure)
                {
                    s.Treasure = chain[chain.Count - 1];
                    noSplit.Add(chain[chain.Count - 2]);
                }
            }
            s.Splits = s.Branches.Count;

            // a group a room, but never the Crusade within two rooms of the spawn
            int total = 0;
            foreach (string k in Kinds) total += LostHallsRooms.GroupWeights[k];
            var fromSpawn = FromSpawn(s);
            foreach (Room r in s.Rooms)
            {
                if (r.Kind != Kind.Main && r.Kind != Kind.Loop && r.Kind != Kind.Branch) continue;
                bool nearSpawn = fromSpawn[r] <= NoCrusadeWithin;
                while (r.Group == null)
                {
                    int n = random.Next(total);
                    foreach (string k in Kinds)
                    {
                        n -= LostHallsRooms.GroupWeights[k];
                        if (n < 0) { r.Group = k; break; }
                    }
                    if (nearSpawn && r.Group == "Crusade") r.Group = null;
                }
            }
            return s;
        }

        // now and then a Spectral Sentry stands in a room in place of its group, never within two rooms of the spawn
        public const double SentryChance = 0.03;

        private static void Sentries(Summary s, Random random)
        {
            var dist = FromSpawn(s);
            foreach (Room r in s.Rooms)
            {
                int d;
                if (r.Group == null || !dist.TryGetValue(r, out d) || d <= 2) continue;
                if (random.NextDouble() < SentryChance) r.Group = "Sentry";
            }
        }

        // each room's distance from the spawn, in rooms
        public static Dictionary<Room, int> FromSpawn(Summary s)
        {
            var dist = new Dictionary<Room, int> { { s.Spawn, 0 } };
            var queue = new Queue<Room>();
            queue.Enqueue(s.Spawn);
            while (queue.Count > 0)
            {
                Room a = queue.Dequeue();
                foreach (Room b in s.Rooms)
                    if (!dist.ContainsKey(b) && Joined(s, a, b))
                    {
                        dist[b] = dist[a] + 1;
                        queue.Enqueue(b);
                    }
            }
            return dist;
        }

        // the places a loop's square takes on the way beyond the one it counts as
        public static int LoopExtra(int loopAt) { return loopAt < 0 ? 0 : loopAt == 0 ? 1 : 2; }

        public static bool Joined(Summary s, Room a, Room b)
        {
            foreach (int[] e in s.Edges)
                if ((e[0] == a.CX && e[1] == a.CY && e[2] == b.CX && e[3] == b.CY) || (e[2] == a.CX && e[3] == a.CY && e[0] == b.CX && e[1] == b.CY))
                    return true;
            return false;
        }

        // a walk from the spawn that never crosses itself, its last step into the Defender's room; at loopAt one step is
        // corner to corner and takes both corners
        private static bool Walk(Plan g, Random random, int sx, int sy, List<int[]> cells, int loopAt, int steps)
        {
            var used = new HashSet<int> { sx + sy * 100 };
            int budget = 4000;
            return Step(g, random, sx, sy, cells, used, steps, loopAt, ref budget);
        }

        private static bool Step(Plan g, Random random, int x, int y, List<int[]> cells, HashSet<int> used, int steps, int loopAt, ref int budget)
        {
            if (cells.Count == steps) return true;
            if (--budget < 0) return false;
            var order = new List<int> { 0, 1, 2, 3 };
            RoomLayouts.Shuffle(random, order);
            bool diagonal = cells.Count == loopAt;
            foreach (int d in order)
            {
                if (diagonal)
                {
                    int ax = d == 0 || d == 1 ? 1 : -1, ay = d == 0 || d == 3 ? -1 : 1;
                    int nx = x + ax, ny = y + ay;
                    if (!InGrid(g, nx, ny) || !InGrid(g, nx, y) || !InGrid(g, x, ny)) continue;
                    if (used.Contains(nx + ny * 100) || used.Contains(nx + y * 100) || used.Contains(x + ny * 100)) continue;
                    used.Add(nx + ny * 100); used.Add(nx + y * 100); used.Add(x + ny * 100);
                    cells.Add(new[] { nx, ny, 0, 0 });
                    cells.Add(new[] { nx, ny });
                    if (Step(g, random, nx, ny, cells, used, steps, loopAt, ref budget)) return true;
                    cells.RemoveAt(cells.Count - 1);
                    cells.RemoveAt(cells.Count - 1);
                    used.Remove(nx + ny * 100); used.Remove(nx + y * 100); used.Remove(x + ny * 100);
                    continue;
                }
                int mx = x + DX[d], my = y + DY[d];
                if (!InGrid(g, mx, my) || used.Contains(mx + my * 100)) continue;
                used.Add(mx + my * 100);
                cells.Add(new[] { mx, my });
                if (cells.Count == steps && !BossFits(g, used, mx, my, d)) { cells.RemoveAt(cells.Count - 1); used.Remove(mx + my * 100); continue; }
                if (Step(g, random, mx, my, cells, used, steps, loopAt, ref budget)) return true;
                cells.RemoveAt(cells.Count - 1);
                used.Remove(mx + my * 100);
            }
            return false;
        }

        // the Colossus's room fits beyond the Defender's: two cells on, one each side across, off the grid's edge
        private static bool BossFits(Plan g, HashSet<int> used, int x, int y, int d)
        {
            int px = DY[d] != 0 ? 1 : 0, py = DX[d] != 0 ? 1 : 0;
            for (int k = 1; k <= 2; k++)
                for (int side = -1; side <= 1; side++)
                {
                    int bx = x + DX[d] * k + px * side, by = y + DY[d] * k + py * side;
                    if (!Inner(g, bx, by) || used.Contains(bx + by * 100)) return false;
                }
            return true;
        }

        private static bool InGrid(Plan g, int x, int y) { return x >= 0 && y >= 0 && x < g.W && y < g.H; }

        public static bool Inner(int w, int h, int x, int y) { return x >= 1 && y >= 1 && x < w - 1 && y < h - 1; }
        private static bool Inner(Plan g, int x, int y) { return Inner(g.W, g.H, x, y); }

        // a split off host, its last room a pot room or the Titan's (entered from its south)
        private static List<Room> Branch(Plan g, Summary s, Random random, Room host, int length, bool treasure, int index)
        {
            var path = new List<int[]>();
            var used = new HashSet<int>();
            // its first step leans away from the Defender's room
            double ax = s.Spawn.CX - s.DefenderRoom.CX, ay = s.Spawn.CY - s.DefenderRoom.CY;
            if (!BranchStep(g, random, host.CX, host.CY, length, treasure, path, used, 200, ax, ay)) return null;
            var chain = new List<Room>();
            Room prev = host;
            for (int i = 0; i < path.Count; i++)
            {
                bool last = i == path.Count - 1;
                var r = Put(g, s, path[i][0], path[i][1], last ? (treasure ? Kind.Treasure : Kind.Pot) : Kind.Branch);
                r.Branch = index;
                Join(s, prev, r);
                chain.Add(r);
                prev = r;
            }
            return chain;
        }

        private static bool BranchStep(Plan g, Random random, int x, int y, int left, bool treasure, List<int[]> path, HashSet<int> used, int budget,
            double awayX = 0, double awayY = 0)
        {
            if (left == 0) return true;
            var order = new List<int> { 0, 1, 2, 3 };
            RoomLayouts.Shuffle(random, order);
            if (path.Count == 0 && (awayX != 0 || awayY != 0))
            {
                double len = Math.Sqrt(awayX * awayX + awayY * awayY);
                var score = new double[4];
                for (int d = 0; d < 4; d++) score[d] = (DX[d] * awayX + DY[d] * awayY) / len + random.NextDouble() * 1.2;
                order.Sort((a, b) => score[b].CompareTo(score[a]));
            }
            foreach (int d in order)
            {
                if (treasure && left == 1 && d != 0) continue;
                int nx = x + DX[d], ny = y + DY[d];
                if (!g.Free(nx, ny) || used.Contains(nx + ny * 100)) continue;
                used.Add(nx + ny * 100);
                path.Add(new[] { nx, ny });
                if (BranchStep(g, random, nx, ny, left - 1, treasure, path, used, budget - 1)) return true;
                path.RemoveAt(path.Count - 1);
                used.Remove(nx + ny * 100);
            }
            return false;
        }

        // ---- painting ----

        private static RoomLayouts.Grid Paint(Summary s, Random random)
        {
            var grid = new RoomLayouts.Grid(Width, Height);
            var ground = grid.Ground;
            var objects = grid.Object;
            int spanX = Pitch * s.GridW - (Pitch - Size), spanY = Pitch * s.GridH - (Pitch - Size);
            s.OriginX = 2 + random.Next(Math.Max(1, Width - spanX - 4));
            s.OriginY = 2 + random.Next(Math.Max(1, Height - spanY - 4));
            foreach (var r in s.Rooms)
            {
                r.X = s.OriginX + Pitch * r.CX;
                r.Y = s.OriginY + Pitch * r.CY;
            }

            foreach (var r in s.Rooms)
            {
                if (r.Kind == Kind.Defender)
                    continue; // the boss piece, below
                var pool = r.Kind == Kind.Spawn ? LostHallsRooms.Spawns : r.Kind == Kind.Treasure ? LostHallsRooms.Treasures
                    : r.Kind == Kind.Pot ? LostHallsRooms.PotRooms : LostHallsRooms.Rooms;
                r.Piece = pool[random.Next(pool.Length)];
                Stamp(grid, r.Piece, r.X, r.Y);
                foreach (var side in Sides)
                    DoorSlot(grid, r, side, r.Kind == Kind.Spawn ? 2 : r.Doors.Contains(side) ? 1 : 0, random, s);
                foreach (var (piece, x, y, look) in EyeLooks)
                    if (piece == r.Piece.Name)
                        s.Eyes.Add((r.X + x, r.Y + y, look));
            }

            foreach (var e in s.Edges)
            {
                int x0 = s.OriginX + Pitch * Math.Min(e[0], e[2]), y0 = s.OriginY + Pitch * Math.Min(e[1], e[3]);
                if (e[0] != e[2])
                    Stamp(grid, LostHallsRooms.HallsWE[random.Next(LostHallsRooms.HallsWE.Length)], x0 + Size, y0 + Door - 1);
                else
                    Stamp(grid, LostHallsRooms.HallsNS[random.Next(LostHallsRooms.HallsNS.Length)], x0 + Door - 1, y0 + Size);
                s.Hallways++;
            }

            PaintBoss(grid, s);

            // the way out in the middle of the spawn, and a pillar before each of its doors that leads somewhere
            var spawn = s.Spawn;
            s.SpawnX = spawn.MidX;
            s.SpawnY = spawn.MidY;
            objects[s.SpawnX, s.SpawnY] = Entrance;
            grid.Spawn.Add((s.SpawnX, s.SpawnY));
            for (var d = 0; d < 4; d++)
            {
                if (!spawn.Doors.Contains(Sides[d]))
                    continue;
                int x = spawn.MidX + DX[d] * 7, y = spawn.MidY + DY[d] * 7;
                objects[x, y] = Pillar;
                s.SpawnPillars.Add((x, y, Sides[d]));
            }

            s.TitanX = s.CultX = s.Treasure.MidX;
            s.TitanY = s.Treasure.MidY;
            s.CultY = s.TitanY - 6;
            objects[s.TitanX, s.TitanY] = Titan;
            objects[s.CultX, s.CultY] = CultLocked;

            // each pot room's one flame pot is a different one of LH Pot 3 to 7
            var flames = new List<int> { 3, 4, 5, 6, 7 };
            RoomLayouts.Shuffle(random, flames);
            var next = 0;
            foreach (var r in s.Rooms.Where(r => r.Kind == Kind.Pot))
            {
                for (var y = r.Y; y < r.Y + Size; y++)
                    for (var x = r.X; x < r.X + Size; x++)
                        if (IsFlamePot(objects[x, y]))
                        {
                            objects[x, y] = "LH Pot " + flames[next];
                            s.FlamePots.Add((x, y, flames[next]));
                        }
                next++;
            }

            // the groups, each monster where it stands in the room or on the nearest free floor
            foreach (var r in s.Rooms)
            {
                if (r.Group == null)
                    continue;
                if (r.Group == "Sentry")
                {
                    if (FreeFloor(grid, r, r.MidX, r.MidY) is (int mx, int my))
                        objects[mx, my] = Sentry;
                    continue;
                }
                var sets = LostHallsRooms.Groups[r.Group];
                foreach (var e in sets[random.Next(sets.Length)].Split(';'))
                {
                    var (name, x, y) = Spot(e);
                    if (FreeFloor(grid, r, r.X + x, r.Y + y) is (int fx, int fy))
                        objects[fx, fy] = name;
                }
            }

            foreach (var o in objects)
                if (o != null && IsEnemy(o))
                {
                    s.Enemies++;
                    s.EnemyCounts[o] = s.EnemyCounts.GetValueOrDefault(o) + 1;
                }
            return grid;
        }

        // the eyes and pillars of the rooms that have a colour of their own: piece, x, y, AltTexture
        private static readonly (string piece, int x, int y, int look)[] EyeLooks =
        {
            ("Room14", 9, 13, 2), ("Room17", 3, 15, 1), ("Room17", 15, 3, 5), ("Room23", 9, 13, 1), ("Room38", 15, 9, 2),
            ("Room40", 16, 16, 1), ("Room42", 3, 9, 3), ("Room42", 15, 9, 7),
        };

        public static bool IsFlamePot(string o) => o != null && o.StartsWith("LH Pot ") && o != "LH Pot 1" && o != "LH Pot 2";

        // what the monsters' count counts
        public static bool IsEnemy(string o) =>
            o.StartsWith("LH ") && (!o.Contains(" Wall") || o.Contains("Wall Trap")) && o is not ("LH Remains" or "LH Slime Goop" or "LH Broken Pillar")
            && o != CultLocked && o != Middle && o != Statue;

        private static (string name, int x, int y) Spot(string s)
        {
            int at = s.IndexOf('@'), comma = s.IndexOf(',', at);
            return (s.Substring(0, at), int.Parse(s.Substring(at + 1, comma - at - 1)), int.Parse(s.Substring(comma + 1)));
        }

        // a side's door: 0 shut (the ring's walls), 1 open, 2 the spawn's Boss Walls
        private static void DoorSlot(RoomLayouts.Grid g, Room r, char side, int how, Random random, Summary s)
        {
            var walls = how == 2 ? s.SpawnWalls[side] = new List<(int, int)>() : null;
            for (var k = 0; k < Lanes; k++)
            {
                var (x, y) = DoorSquare(r, side, k);
                g.Ground[x, y] = how == 0 ? UnderWall : HallTile;
                g.Object[x, y] = how == 0 ? RingWall(random) : how == 2 ? BossWall : null;
                walls?.Add((x, y));
            }
        }

        private static (int x, int y) DoorSquare(Room r, char side, int k) =>
            (side == 'W' ? r.X : side == 'E' ? r.X + Size - 1 : r.X + Door + k, side == 'N' ? r.Y : side == 'S' ? r.Y + Size - 1 : r.Y + Door + k);

        private static string RingWall(Random random)
        {
            var n = random.Next(LostHallsRooms.RingWeights.Sum());
            var i = 0;
            while ((n -= LostHallsRooms.RingWeights[i]) >= 0)
                i++;
            return LostHallsRooms.RingWalls[i];
        }

        // the Defender's room, the hallway and the Colossus's room, turned from east to face the way in
        private static void PaintBoss(RoomLayouts.Grid g, Summary s)
        {
            var p = LostHallsRooms.Boss;
            var turns = "ESWN".IndexOf(s.BossFacing); // quarter turns clockwise
            int w = p.Width, h = p.Height;
            // where the Defender's room's top left corner lands once turned
            var c0 = Turn(LostHallsRooms.BossCellX, LostHallsRooms.BossCellY, w, h, turns);
            var c1 = Turn(LostHallsRooms.BossCellX + Size - 1, LostHallsRooms.BossCellY + Size - 1, w, h, turns);
            int ox = s.DefenderRoom.X - Math.Min(c0.x, c1.x), oy = s.DefenderRoom.Y - Math.Min(c0.y, c1.y);
            (int x, int y) Placed(int x, int y)
            {
                var q = Turn(x, y, w, h, turns);
                return (ox + q.x, oy + q.y);
            }
            s.DefenderRoom.Piece = p;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var (ground, obj) = p.At(x, y);
                    if (ground == null && obj == null)
                        continue;
                    var (tx, ty) = Placed(x, y);
                    g.Ground[tx, ty] = ground == null ? null : TurnTile(ground, turns);
                    g.Object[tx, ty] = obj;
                    if (obj == BossWall)
                        s.BossDoor.Add((tx, ty));
                }
            // the door it's entered by
            var back = Sides[(Sides.IndexOf(s.BossFacing) + 2) % 4];
            for (var k = 0; k < Lanes; k++)
            {
                var (x, y) = DoorSquare(s.DefenderRoom, back, k);
                g.Ground[x, y] = HallTile;
                g.Object[x, y] = null;
            }
            foreach (var spot in LostHallsRooms.BossSpots)
            {
                var (name, px, py) = Spot(spot);
                var (x, y) = Placed(px, py);
                if (name == Statue)
                    s.Statues.Add((x, y));
                else if (name == Defender)
                    (s.DefenderX, s.DefenderY) = (x, y);
                else
                    (s.ColossusX, s.ColossusY) = (x, y);
                // (the world places the Colossus: its square holds what marks the room's middle)
                g.Object[x, y] = name == Colossus ? Middle : name;
            }
            foreach (var (x, y, batch, hallway) in SealLayers)
            {
                var (tx, ty) = Placed(x, y);
                s.BossSeal.Add((tx, ty, batch, hallway));
            }
        }

        // a square of a w x h piece turned a quarter clockwise n times
        private static (int x, int y) Turn(int x, int y, int w, int h, int n)
        {
            for (var i = 0; i < n; i++)
            {
                (x, y) = (h - 1 - y, x);
                (w, h) = (h, w);
            }
            return (x, y);
        }

        /// <summary>The Colossus's seal: as it wakes, the Defender's room (17 x 17) and the hallway (9 x 7) fill with walls in
        /// three goes, by each square's distance to the nearest wall: 1 or 2 first, then 3, then the rest (144, 72 and 136).
        /// In the boss piece's own squares, facing east.</summary>
        public static readonly (int x, int y, int batch, bool hallway)[] SealLayers = BuildSeal();

        private static (int, int, int, bool)[] BuildSeal()
        {
            int top = LostHallsRooms.BossCellY, lane0 = top + Door, lane1 = top + Door + Lanes - 1;
            bool Fill(int x, int y) => (x >= 1 && x <= Size - 2 && y >= top + 1 && y <= top + Size - 2)
                || (x >= Size - 1 && x <= Pitch && y >= lane0 && y <= lane1);
            // the door back to the halls and the Colossus's room count as open
            bool Open(int x, int y) => x > Pitch || (x <= 0 && y >= lane0 && y <= lane1);
            var list = new List<(int, int, int, bool)>();
            for (var x = 0; x <= Pitch; x++)
                for (var y = top; y < top + Size; y++)
                {
                    if (!Fill(x, y))
                        continue;
                    var d = 0;
                    for (var hit = false; !hit;)
                    {
                        d++;
                        for (var dx = -d; dx <= d && !hit; dx++)
                            for (var dy = -d; dy <= d && !hit; dy++)
                                hit = !Fill(x + dx, y + dy) && !Open(x + dx, y + dy);
                    }
                    list.Add((x, y, d <= 2 ? 1 : d == 3 ? 2 : 3, x >= Size - 1));
                }
            return list.ToArray();
        }

        // the edge tiles (LH Main Tile U, LH Hole Tile BR...) turn with the piece
        private static string TurnTile(string tile, int n)
        {
            var space = tile.LastIndexOf(' ');
            string[] ring = { "U", "UR", "R", "BR", "B", "BL", "L", "UL" }; // clockwise: a quarter turn is two on
            var i = Array.IndexOf(ring, tile.Substring(space + 1));
            return i < 0 ? tile : tile.Substring(0, space + 1) + ring[(i + 2 * n) % 8];
        }

        private static void Stamp(RoomLayouts.Grid g, LostHallsRooms.Piece p, int x0, int y0)
        {
            for (var y = 0; y < p.Height; y++)
                for (var x = 0; x < p.Width; x++)
                {
                    var (ground, obj) = p.At(x, y);
                    if ((ground == null && obj == null) || !g.In(x0 + x, y0 + y))
                        continue;
                    g.Ground[x0 + x, y0 + y] = ground;
                    g.Object[x0 + x, y0 + y] = obj;
                }
        }

        public static bool Walkable(string ground) =>
            ground != null && ground != UnderWall && !ground.StartsWith("LH Hole") && ground != "Pure Evil" && !ground.Contains("NoWalk");

        // the nearest floor of the room with nothing on it
        private static (int x, int y)? FreeFloor(RoomLayouts.Grid g, Room r, int x, int y)
        {
            for (var d = 0; d < 9; d++)
                for (var py = y - d; py <= y + d; py++)
                    for (var px = x - d; px <= x + d; px++)
                        if (px > r.X && py > r.Y && px < r.X + Size - 1 && py < r.Y + Size - 1 && Walkable(g.Ground[px, py]) && g.Object[px, py] == null)
                            return (px, py);
            return null;
        }
    }
}
