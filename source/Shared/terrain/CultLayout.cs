using System;
using System.Collections.Generic;
using System.Linq;
using Shared.terrain.rooms;

namespace Shared.terrain
{
    // The Cultist Hideout, laid out anew each visit: Exalted Sanctum's CultistHideoutMapGenerator (AGPL-3.0,
    // as this repository). Brown brick corridors seven squares across turn at square corners from the spawn's
    // dead end to the pentagram's room (rooms/CultRooms.cs), always entered from the south. Two dead ends fork
    // off them, each behind a beam across its mouth, so that an open way is the way on; one visit in two a
    // passage in a north wall leads to two graves. The cult stands along the corridors in groups, the mixed
    // ones by the spawn. CultistHideoutWorld puts Malus and his four in their room.
    public static class CultLayout
    {
        public const int Width = 256, Height = 256, Margin = 3, DeadEnd = 28, Approach = 12;
        public const string Floor = "LH Cult Main Tile", BloodyFloor = "LH Cult Bloody Tile", BeamRow = "LH Cult Top Tile H",
            BeamColumn = "LH Cult Top Tile V", Wall = "LH Cult Wall", BloodyWall = "LH Cult Bloody Wall", Entrance = "Portal of Cowardice";
        public const string Controller = "LH Cult Controller", Circle = "LH Cultists Spawner";
        public const double LoreChance = 0.5;

        /// <summary>Who stands in the pentagram's room, by their place from the star's middle.</summary>
        public static readonly (string id, int x, int y)[] People =
        {
            (Controller, 0, 0), ("LH Malus", 0, 4), ("LH Argus", 3, -3), ("LH Gaius", -4, 1), ("LH Basaran", 4, 1), ("LH Dirge", -3, -3),
            (Circle, -14, 0), (Circle, 0, -14), (Circle, 0, 14), (Circle, 14, 0)
        };

        // the corridors' lengths between two corners: the spawn's own, and the others by direction
        private static readonly int[] SpawnRun = { 104, 66 }, SpawnFall = { 19 }, Runs = { 12, 87, 40 }, Falls = { 21 };
        // the squares between two groups, and from the spawn to the first
        private static readonly double[] GroupGaps = { 11.7, 21.0, 13.1, 18.0, 18.9, 15.5, 11.9, 14.9, 10.4, 25.6, 23.7, 13.3, 15.2, 15.2, 15.0, 13.0, 16.2 };
        private static readonly double[] FirstGroup = { 17.9, 17.3, 20.0 };
        private static readonly string[] SpawnGroups = { "Yellow Purple Blue", "Red Blue Purple", "Red Blue Purple", "Yellow Red Blue", "Blue Red Red Blue" };
        private static readonly string[] Groups =
        {
            "White Green White", "Yellow Yellow Yellow", "White Blue White", "White Black White", "Purple Purple Purple", "Blue Yellow Blue",
            "White Black White", "White White White White", "Red Red Red", "Black", "White Red White", "Red Red Red", "Blue Yellow Blue",
            "Purple Purple Purple", "Blue Yellow Blue", "White Yellow White", "Black Green", "Blue Yellow Blue", "Black White",
            "White Yellow White", "Yellow Yellow Yellow", "Blue Yellow Blue", "White White"
        };
        private static readonly string[] Props =
        {
            "LH Small Candle", "LH Small Candle", "LH Small Candle", "LH Big Candle", "LH Cult Prop1", "LH Cult Prop2", "LH Cult Prop3",
            "LH Cult Prop4", "LH Cult Prop5", "LH Cult Prop6", "LH Cult Prop7", "LH Cult Prop8", "LH Cult Prop9", "LH Remains"
        };
        private const double PropChance = 21.0 / 29;
        /// <summary>The followers by name, as make_elder.py and the layouts read them.</summary>
        private static readonly Dictionary<string, string> Followers = new Dictionary<string, string>
        {
            ["Red"] = "LH Red Cultist", ["Blue"] = "LH Blue Cultist", ["Yellow"] = "LH Yellow Cultist", ["White"] = "LH White Cultist",
            ["Purple"] = "LH Purple Cultist", ["Black"] = "LH Black Cultist", ["Green"] = "LH Green Cultist"
        };

        public sealed class Summary
        {
            public int SpawnX, SpawnY, BossX, BossY, Enemies, Groups, LoreX, LoreY;
            public bool Lore;
            /// <summary>The way's corridors from the spawn: which way each runs and how far.</summary>
            public string Way = "";
            /// <summary>The middle of each dead end's far end.</summary>
            public readonly List<(int x, int y)> DeadEnds = new List<(int, int)>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        // a corridor's floor, corners included
        private sealed class Box
        {
            public readonly int X0, Y0, X1, Y1;
            public readonly bool Across;
            public readonly char Dir;

            public Box(int xa, int ya, int xb, int yb, char dir)
            {
                (X0, X1, Y0, Y1) = (Math.Min(xa, xb), Math.Max(xa, xb), Math.Min(ya, yb), Math.Max(ya, yb));
                Dir = dir;
                Across = dir is 'E' or 'W';
            }

            public int Long => Across ? X1 - X0 + 1 : Y1 - Y0 + 1;
            public bool Hits(Box o, int pad) => X0 - pad <= o.X1 && o.X0 - pad <= X1 && Y0 - pad <= o.Y1 && o.Y0 - pad <= Y1;
            public bool Inside => X0 >= Margin && Y0 >= Margin && X1 < Width - Margin && Y1 < Height - Margin;
        }

        private sealed class Plan
        {
            public readonly List<Box> Way = new List<Box>(), Dead = new List<Box>();
            public readonly List<int> Lengths = new List<int>();
            // the middle lane's corners, from the spawn to the pentagram's room
            public readonly List<(int x, int y)> Path = new List<(int, int)>();
            public int SpawnX, SpawnY, BossX, BossY, LoreX = -1, LoreY;
            public Box Boss;
        }

        public static RoomLayouts.Grid Generate(int seed, out Summary summary)
        {
            for (var attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                if (Lay(random) is { } plan)
                    return Paint(plan, random, out summary);
            }
            throw new InvalidOperationException("The Cultist Hideout found no layout for seed " + seed + ".");
        }

        private static T Pick<T>(T[] list, Random r) => list[r.Next(list.Length)];
        private static int Sign(char dir) => dir is 'E' or 'S' ? 1 : -1;

        // ---- the corridors: east or west and north or south by turns, the last north into the pentagram's room

        private static Plan Lay(Random r)
        {
            var p = new Plan();
            var acrossFirst = r.Next(3) < 2;
            var legs = acrossFirst ? 6 : 5;
            int x = r.Next(20, Width - 20), y = r.Next(20, Height - 20);
            (p.SpawnX, p.SpawnY) = (x, y);
            p.Path.Add((x, y));
            for (var i = 0; i < legs; i++)
            {
                var last = i == legs - 1;
                var across = i % 2 == 0 == acrossFirst;
                var length = last ? Approach : i == 0 ? Pick(across ? SpawnRun : SpawnFall, r) : Pick(across ? Runs : Falls, r);
                var dir = last ? 'N' : across ? (r.Next(2) == 0 ? 'E' : 'W') : r.Next(2) == 0 ? 'N' : 'S';
                var s = Sign(dir);
                Box b;
                if (across)
                {
                    // from the corner square it opens from (or the spawn's end), its length, and the next corner square
                    var start = i == 0 ? x : x - 3 * s;
                    var far = x + (i == 0 ? length + 6 : length + 10) * s;
                    b = new Box(start, y - 3, far, y + 3, dir);
                    x = far - 3 * s;
                }
                else
                {
                    // from the wall it leaves through to the next corridor's wall, whose middle lane is four squares on
                    var first = i == 0 ? y : y + 4 * s;
                    var end = first + s * (length - 1);
                    b = new Box(x - 3, first, x + 3, end, dir);
                    y = last ? end : end + 4 * s;
                }
                if (!b.Inside || p.Way.Take(Math.Max(0, p.Way.Count - 1)).Any(w => w.Hits(b, 3)))
                    return null;
                p.Way.Add(b);
                p.Lengths.Add(length);
                p.Path.Add((x, y));
            }
            (p.BossX, p.BossY) = (x, y - 9 - 22);
            p.Boss = new Box(p.BossX - 21, p.BossY - 21, p.BossX + 21, p.BossY + 30, 'N');
            if (!p.Boss.Inside || p.Way.Take(p.Way.Count - 1).Any(w => w.Hits(p.Boss, 2)))
                return null;
            if (!AddDeadEnd(p, r) || !AddDeadEnd(p, r))
                return null;
            if (r.NextDouble() < LoreChance)
                AddLore(p, r);
            return p;
        }

        private static bool AddDeadEnd(Plan p, Random r)
        {
            for (var tries = 0; tries < 60; tries++)
            {
                // never off the last corridor
                var leg = r.Next(p.Way.Count - 1);
                var w = p.Way[leg];
                Box b;
                var straightOn = false;
                if (w.Across && r.Next(4) != 0)
                {
                    if (w.X1 - w.X0 < 30)
                        continue;
                    var x0 = r.Next(w.X0 + 8, w.X1 - 13);
                    b = r.Next(2) == 0 ? new Box(x0, w.Y0 - DeadEnd, x0 + 6, w.Y0 - 1, 'N') : new Box(x0, w.Y1 + 1, x0 + 6, w.Y1 + DeadEnd, 'S');
                }
                else if (!w.Across)
                {
                    if (w.Y1 - w.Y0 < 16)
                        continue;
                    var y0 = r.Next(w.Y0 + 4, w.Y1 - 9);
                    b = r.Next(2) == 0 ? new Box(w.X1 + 1, y0, w.X1 + DeadEnd, y0 + 6, 'E') : new Box(w.X0 - DeadEnd, y0, w.X0 - 1, y0 + 6, 'W');
                }
                else
                {
                    // straight on past the corner where the way turns
                    straightOn = true;
                    b = w.Dir == 'E' ? new Box(w.X1 + 1, w.Y0, w.X1 + DeadEnd, w.Y1, 'E') : new Box(w.X0 - DeadEnd, w.Y0, w.X0 - 1, w.Y1, 'W');
                }
                if (!b.Inside || p.Boss.Hits(b, 3) || p.Dead.Any(o => o.Hits(b, 3))
                    || p.Way.Where((_, k) => k != leg && !(straightOn && k == leg + 1)).Any(o => o.Hits(b, 3)))
                    continue;
                p.Dead.Add(b);
                return true;
            }
            return false;
        }

        private static void AddLore(Plan p, Random r)
        {
            var piece = CultRooms.LoreRoom;
            for (var tries = 0; tries < 40; tries++)
            {
                var w = p.Way[r.Next(p.Way.Count - 1)];
                if (!w.Across || w.X1 - w.X0 < 30)
                    continue;
                int lane = r.Next(w.X0 + 10, w.X1 - 10), row = w.Y0 - 1;
                var box = new Box(lane - 5, row - (piece.Height - 1), lane - 6 + piece.Width, row - 1, 'N');
                if (!box.Inside || p.Boss.Hits(box, 2) || p.Way.Any(o => o != w && o.Hits(box, 2)) || p.Dead.Any(o => o.Hits(box, 2)
                    || (o.X1 >= lane - 4 && o.X0 <= lane + 5 && o.Y1 >= w.Y0 - 1 && o.Y0 <= w.Y1 + 1)))
                    continue;
                (p.LoreX, p.LoreY) = (lane, row);
                return;
            }
        }

        // ---- painting

        private static RoomLayouts.Grid Paint(Plan p, Random r, out Summary s)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            s = new Summary { BossX = p.BossX, BossY = p.BossY, Way = string.Join(" ", p.Way.Select((b, i) => $"{b.Dir}{p.Lengths[i]}")) };
            foreach (var b in p.Way.Concat(p.Dead))
                for (var y = b.Y0; y <= b.Y1; y++)
                    for (var x = b.X0; x <= b.X1; x++)
                        g.Ground[x, y] = r.NextDouble() < 0.0163 ? BloodyFloor : Floor;
            Stamp(g, CultRooms.BossRoom, p.BossX - 21, p.BossY - 21);
            Beams(g, p, r);
            if (p.LoreX >= 0)
            {
                Stamp(g, CultRooms.LoreRoom, p.LoreX - 5, p.LoreY - (CultRooms.LoreRoom.Height - 1));
                var w = p.Way.First(b => b.Across && b.Y0 - 1 == p.LoreY && b.X0 <= p.LoreX && p.LoreX <= b.X1);
                Beam(g, w, p.LoreX - 1);
                Beam(g, w, p.LoreX + 2);
                (s.Lore, s.LoreX, s.LoreY) = (true, p.LoreX, p.LoreY - 8);
            }
            Walls(g, r);

            // the way out three squares in from the spawn's end
            var d = p.Way[0].Dir;
            s.SpawnX = p.SpawnX + (d == 'E' ? 3 : d == 'W' ? -3 : 0);
            s.SpawnY = p.SpawnY + (d == 'S' ? 3 : d == 'N' ? -3 : 0);
            g.Object[s.SpawnX, s.SpawnY] = Entrance;
            g.Spawn.Add((s.SpawnX, s.SpawnY));
            foreach (var b in p.Dead)
                s.DeadEnds.Add((b.Dir == 'E' ? b.X1 : b.Dir == 'W' ? b.X0 : (b.X0 + b.X1) / 2, b.Dir == 'S' ? b.Y1 : b.Dir == 'N' ? b.Y0 : (b.Y0 + b.Y1) / 2));
            PlaceGroups(g, p, r, s);
            return g;
        }

        private static void Stamp(RoomLayouts.Grid g, LostHallsRooms.Piece piece, int x0, int y0)
        {
            for (var y = 0; y < piece.Height; y++)
                for (var x = 0; x < piece.Width; x++)
                {
                    var (ground, obj) = piece.At(x, y);
                    if (ground == null && obj == null)
                        continue;
                    g.Ground[x0 + x, y0 + y] = ground;
                    g.Object[x0 + x, y0 + y] = obj;
                }
        }

        // a beam over the corridor's seven lanes, at a row of one running north or south, a column of one running east or west
        private static void Beam(RoomLayouts.Grid g, Box b, int at)
        {
            if (b.Across)
                for (var y = b.Y0; y <= b.Y1; y++)
                    g.Ground[at, y] = BeamColumn;
            else
                for (var x = b.X0; x <= b.X1; x++)
                    g.Ground[x, at] = BeamRow;
        }

        private static void Beams(RoomLayouts.Grid g, Plan p, Random r)
        {
            for (var i = 0; i < p.Way.Count; i++)
            {
                var b = p.Way[i];
                if (!b.Across)
                {
                    // between two others, from the end it leaves; none in the spawn's or the last
                    if (i > 0 && i < p.Way.Count - 1)
                        for (var y = b.Dir == 'N' ? b.Y1 : b.Y0; y >= b.Y0 && y <= b.Y1; y += 10 * Sign(b.Dir))
                            Beam(g, b, y);
                    continue;
                }
                if (b.Long < 30)
                    continue;
                // in threes: in the middle of the spawn's, by a corner and, in a long one, past the middle of the others
                var mids = new List<int>();
                if (i == 0)
                    mids.Add((b.X0 + b.X1) / 2);
                else
                {
                    var west = r.Next(2) == 0;
                    mids.Add(west ? b.X0 + 17 : b.X1 - 17);
                    if (b.Long >= 80)
                        mids.Add((b.X0 + b.X1) / 2 + (west ? 10 : -10));
                }
                foreach (var x in mids.SelectMany(m => new[] { m - 10, m, m + 10 }))
                    if (!(x <= b.X0 + 6 && i > 0) && x < b.X1 - 6 && !NearMouth(p, x, b))
                        Beam(g, b, x);
            }
            // the way on beside a dead end has none; the dead end has one across its mouth and every ten squares into it
            foreach (var d in p.Dead)
                ClearBeside(g, p, d);
            foreach (var d in p.Dead)
                for (int k = 0, at = d.Dir switch { 'E' => d.X0, 'W' => d.X1, 'S' => d.Y0, _ => d.Y1 }; k < DeadEnd - 1; k += 10)
                    Beam(g, d, at + k * Sign(d.Dir));
        }

        private static bool NearMouth(Plan p, int x, Box w) =>
            p.Dead.Any(d => !d.Across && (d.Y1 == w.Y0 - 1 || d.Y0 == w.Y1 + 1) && x >= d.X0 - 3 && x <= d.X1 + 3)
            || (p.LoreX >= 0 && w.Y0 - 1 == p.LoreY && x >= p.LoreX - 4 && x <= p.LoreX + 5);

        private static void ClearBeside(RoomLayouts.Grid g, Plan p, Box d)
        {
            // the squares of other corridors within four of its mouth
            var mouth = d.Dir switch
            {
                'E' => new Box(d.X0 - 7, d.Y0 - 4, d.X0 - 1, d.Y1 + 4, 'E'), 'W' => new Box(d.X1 + 1, d.Y0 - 4, d.X1 + 7, d.Y1 + 4, 'W'),
                'S' => new Box(d.X0 - 3, d.Y0 - 7, d.X1 + 3, d.Y0 - 1, 'S'), _ => new Box(d.X0 - 3, d.Y1 + 1, d.X1 + 3, d.Y1 + 7, 'N')
            };
            foreach (var w in p.Way)
                for (var y = Math.Max(w.Y0, mouth.Y0); y <= Math.Min(w.Y1, mouth.Y1); y++)
                    for (var x = Math.Max(w.X0, mouth.X0); x <= Math.Min(w.X1, mouth.X1); x++)
                        if (g.Ground[x, y] is BeamRow or BeamColumn)
                            g.Ground[x, y] = Floor;
        }

        private static bool IsWall(string o) => o is Wall or BloodyWall;
        private static bool Open(RoomLayouts.Grid g, int x, int y) => g.In(x, y) && g.Ground[x, y] != null && !IsWall(g.Object[x, y]);

        // bricks round every square of floor: along three in seven of the walls running east and west a bloody one every five,
        // and one in fifteen of the others
        private static void Walls(RoomLayouts.Grid g, Random r)
        {
            var walls = new bool[Width, Height];
            for (var y = 1; y < Height - 1; y++)
                for (var x = 1; x < Width - 1; x++)
                    if (Open(g, x, y))
                        for (var dy = -1; dy <= 1; dy++)
                            for (var dx = -1; dx <= 1; dx++)
                                if (g.Ground[x + dx, y + dy] == null && g.Object[x + dx, y + dy] == null)
                                    walls[x + dx, y + dy] = true;
            var runs = new Dictionary<(int, int), int>();
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (!walls[x, y])
                        continue;
                    var bloody = false;
                    if (Open(g, x, y - 1) || Open(g, x, y + 1))
                    {
                        var start = x;
                        while (start > 0 && walls[start - 1, y])
                            start--;
                        if (!runs.TryGetValue((start, y), out var phase))
                            runs[(start, y)] = phase = r.Next(7) < 3 ? r.Next(5) : -1;
                        bloody = phase >= 0 && (x - start) % 5 == phase;
                    }
                    else
                        bloody = r.NextDouble() < 0.065;
                    g.Object[x, y] = bloody ? BloodyWall : Wall;
                }
        }

        // ---- the cult

        private static void PlaceGroups(RoomLayouts.Grid g, Plan p, Random r, Summary s)
        {
            var lane = new List<(int x, int y, bool across)>();
            for (var i = 0; i + 2 < p.Path.Count; i++)
            {
                var (a, b) = (p.Path[i], p.Path[i + 1]);
                for (var k = 0; k < Math.Abs(b.x - a.x) + Math.Abs(b.y - a.y); k++)
                    lane.Add((a.x + Math.Sign(b.x - a.x) * k, a.y + Math.Sign(b.y - a.y) * k, a.x != b.x));
            }
            var mixed = 0;
            for (var at = Pick(FirstGroup, r); at < lane.Count - 6; at += Pick(GroupGaps, r))
            {
                var (x, y, across) = lane[(int)at];
                PutGroup(g, Pick(mixed < 2 && at < 40 ? SpawnGroups : Groups, r), x, y, across, r, s);
                mixed++;
            }
            foreach (var b in p.Dead)
                foreach (var deep in new[] { 10, 22 })
                    PutGroup(g, Pick(Groups, r), b.Dir == 'E' ? b.X0 + deep : b.Dir == 'W' ? b.X1 - deep : (b.X0 + b.X1) / 2,
                        b.Dir == 'S' ? b.Y0 + deep : b.Dir == 'N' ? b.Y1 - deep : (b.Y0 + b.Y1) / 2, b.Across, r, s);
        }

        // one, two or three in a line across the corridor, four in a diamond; and mostly something of the cult's beside them
        private static void PutGroup(RoomLayouts.Grid g, string group, int x, int y, bool across, Random r, Summary s)
        {
            var colours = group.Split(' ');
            var spots = colours.Length switch
            {
                1 => new[] { (0, 0) }, 2 => new[] { (0, -1), (0, 1) }, 3 => new[] { (0, -2), (0, 0), (0, 2) },
                _ => new[] { (-1, 0), (0, -1), (0, 1), (1, 0) }
            };
            for (var i = 0; i < colours.Length; i++)
            {
                var (a, b) = spots[i];
                int px = x + (across ? a : b), py = y + (across ? b : a);
                if (!Open(g, px, py) || g.Object[px, py] != null)
                    continue;
                var id = Followers[colours[i]];
                g.Object[px, py] = id;
                s.Enemies++;
                s.EnemyCounts[id] = s.EnemyCounts.GetValueOrDefault(id) + 1;
            }
            s.Groups++;
            if (r.NextDouble() >= PropChance)
                return;
            for (var tries = 0; tries < 12; tries++)
            {
                int px = x + r.Next(-5, 6), py = y + r.Next(-5, 6);
                if (!Open(g, px, py) || g.Object[px, py] != null)
                    continue;
                g.Object[px, py] = Pick(Props, r);
                return;
            }
        }
    }
}
