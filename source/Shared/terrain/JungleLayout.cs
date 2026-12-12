using Shared.terrain.rooms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.terrain
{
    // The Forbidden Jungle, laid out anew each visit as Exalted Sanctum lays it out
    // (ForbiddenJungleMapGenerator): from a small clearing, a winding route of nine more to
    // Mixcoatl's, and five side clearings off any of them, each turned over at random and joined to
    // the one before by a dirt trail four wide at any angle. Round it all stands a belt of trees and
    // brush fifteen deep. The tribe, the basilisks and the totems stand where each clearing was drawn.
    public static class JungleLayout
    {
        public const int Width = 256, Height = 256;
        public const int Belt = 15, Margin = Belt + 4;      // how deep the jungle round it is
        public const int Route = 10, Side = 5;              // clearings on the way to the boss's, the first included
        private const double TrailHalf = 2.0;
        public const string Boss = "Mixcoatl the Masked God", Cowardice = "Portal of Cowardice";
        private const string Trail = "Dirt", Forest = "SpiderDirt", Hole = "Spider Dirt Hole";
        private const string Tree = "Jungle Tree Big", Plant = "Jungle Plant Unbreakable", Flowers = "Jungle Flowers Solid", Grass = "Jungle Grass Solid";
        private const string Breakable = "Jungle Plant Solid";
        private static readonly HashSet<string> Solid = new HashSet<string>
            { "Jungle Rock", "Jungle Brazier", Breakable, Tree, Plant, Flowers, Grass };

        // what stands for walls here, the Elder version's too (its braziers go beside them)
        public static bool IsThicket(string obj)
        {
            if (obj != null && obj.StartsWith("Elder "))
                obj = obj.Substring(6);
            return obj is Tree or Plant or Flowers or Grass;
        }

        // the ground of the belt, where nobody walks
        public static bool IsForest(string ground) => ground != null && ground.EndsWith(Forest);

        private sealed class Room
        {
            public RoomPrefab Prefab;
            public bool FlipX, FlipY;
            public int X, Y;
            public Room Parent;
            public int W => Prefab.Width;
            public int H => Prefab.Height;
            public double CX => X + W / 2.0;
            public double CY => Y + H / 2.0;
            public double R => Math.Max(W, H) / 2.0;
            public int SpotX => X + (FlipX ? W - 1 - Prefab.SpotX : Prefab.SpotX);
            public int SpotY => Y + (FlipY ? H - 1 - Prefab.SpotY : Prefab.SpotY);

            // "ground|object" at a square of the map, null outside the clearing
            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H)
                    return null;
                var c = Prefab.Cell(FlipX ? W - 1 - x : x, FlipY ? H - 1 - y : y);
                return c == "|" ? null : c;
            }

            public bool Floor(int mx, int my) => Cell(mx, my) != null;

            public IEnumerable<(int x, int y)> Squares()
            {
                for (var y = Y; y < Y + H; y++)
                    for (var x = X; x < X + W; x++)
                        if (Floor(x, y))
                            yield return (x, y);
            }

            public void Flip(Random random)
            {
                FlipX = random.Next(2) == 0;
                FlipY = random.Next(2) == 0;
            }
        }

        public static RoomLayouts.Grid Generate(int seed)
        {
            for (var attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var rooms = Lay(random);
                if (rooms != null)
                    return Paint(rooms, random);
            }
            return null;
        }

        private static List<Room> Lay(Random random)
        {
            var rooms = new List<Room>();
            var floor = new bool[Width, Height];
            var spawn = new Room { Prefab = JungleRooms.Spawns[random.Next(JungleRooms.Spawns.Length)] };
            spawn.Flip(random);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-40, 41);
            rooms.Add(spawn);
            Mark(floor, spawn);

            var pool = JungleRooms.Rooms.OrderBy(_ => random.Next()).ToList();
            var next = 0;
            var parent = spawn;
            for (var i = 0; i < Route - 1; i++)
            {
                parent = Attach(rooms, floor, parent, pool[next++], random, true);
                if (parent == null)
                    return null;
            }
            var boss = Attach(rooms, floor, parent, JungleRooms.Bosses[0], random, false);
            if (boss == null)
                return null;
            for (var tries = 0; tries < 200 && rooms.Count < Route + 1 + Side; tries++)
            {
                var from = rooms[1 + random.Next(rooms.Count - 1)];
                if (from != boss && Attach(rooms, floor, from, pool[next], random, true) != null)
                    next++;
            }
            return rooms.Count == Route + 1 + Side ? rooms : null;
        }

        // a clearing beside another, one to four squares of trail apart, clear of everything else
        private static Room Attach(List<Room> rooms, bool[,] floor, Room from, RoomPrefab prefab, Random random, bool flip)
        {
            for (var tries = 0; tries < 24; tries++)
            {
                var room = new Room { Prefab = prefab, Parent = from };
                if (flip)
                    room.Flip(random);
                double angle = random.NextDouble() * 2 * Math.PI, d = from.R + room.R + 1 + random.NextDouble() * 3;
                room.X = (int)Math.Round(from.CX + Math.Cos(angle) * d - room.W / 2.0);
                room.Y = (int)Math.Round(from.CY + Math.Sin(angle) * d - room.H / 2.0);
                if (room.X < Margin || room.Y < Margin || room.X + room.W > Width - Margin || room.Y + room.H > Height - Margin)
                    continue;
                var mine = room.Squares().ToList();
                if (mine.Any(c => Around(c, 1).Any(n => from.Floor(n.x, n.y))))
                    continue;
                mine.AddRange(TrailSquares(from, room).Where(c => !room.Floor(c.x, c.y) && !from.Floor(c.x, c.y)));
                if (mine.Any(c => Around(c, 2).Any(n => floor[n.x, n.y] && !from.Floor(n.x, n.y))))
                    continue;
                rooms.Add(room);
                Mark(floor, room);
                return room;
            }
            return null;
        }

        private static IEnumerable<(int x, int y)> Around((int x, int y) c, int reach)
        {
            for (var dy = -reach; dy <= reach; dy++)
                for (var dx = -reach; dx <= reach; dx++)
                    yield return (c.x + dx, c.y + dy);
        }

        private static void Mark(bool[,] floor, Room room)
        {
            foreach (var (x, y) in room.Squares())
                floor[x, y] = true;
            if (room.Parent != null)
                foreach (var (x, y) in TrailSquares(room.Parent, room))
                    floor[x, y] = true;
        }

        // the squares within two of the line between two clearings' middles
        private static IEnumerable<(int x, int y)> TrailSquares(Room a, Room b)
        {
            double ax = a.CX, ay = a.CY, dx = b.CX - ax, dy = b.CY - ay, len2 = dx * dx + dy * dy;
            int x0 = (int)Math.Floor(Math.Min(ax, b.CX) - 3), x1 = (int)Math.Ceiling(Math.Max(ax, b.CX) + 3);
            int y0 = (int)Math.Floor(Math.Min(ay, b.CY) - 3), y1 = (int)Math.Ceiling(Math.Max(ay, b.CY) + 3);
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    double px = x + 0.5 - ax, py = y + 0.5 - ay, t = Math.Clamp((px * dx + py * dy) / len2, 0, 1);
                    double ex = px - t * dx, ey = py - t * dy;
                    if (ex * ex + ey * ey <= TrailHalf * TrailHalf)
                        yield return (x, y);
                }
        }

        private static RoomLayouts.Grid Paint(List<Room> rooms, Random random)
        {
            var g = new RoomLayouts.Grid(Width, Height);
            foreach (var room in rooms.Where(r => r.Parent != null))
                foreach (var (x, y) in TrailSquares(room.Parent, room))
                    g.Ground[x, y] = Trail;
            foreach (var room in rooms)
                foreach (var (x, y) in room.Squares())
                {
                    var c = room.Cell(x, y).Split('|');
                    g.Ground[x, y] = c[0];
                    g.Object[x, y] = c[1].Length > 0 ? c[1] : null;
                }
            var spot = (x: rooms[0].SpotX, y: rooms[0].SpotY);
            g.Object[spot.x, spot.y] = null;

            // floor nothing leads to (past rocks or braziers; plants break) goes back to the jungle
            var reached = new bool[Width, Height];
            var queue = new Queue<(int x, int y)>();
            reached[spot.x, spot.y] = true;
            queue.Enqueue(spot);
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    var o = g.Object[nx, ny];
                    if (reached[nx, ny] || g.Ground[nx, ny] == null || (o != null && o != Breakable && Solid.Contains(o)))
                        continue;
                    reached[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
            }

            // the belt, by how far each square is from open floor
            var dist = new int[Width, Height];
            for (var x = 0; x < Width; x++)
                for (var y = 0; y < Height; y++)
                {
                    var open = g.Ground[x, y] != null && (g.Object[x, y] == null || !Solid.Contains(g.Object[x, y]));
                    if (open && !reached[x, y])
                    {
                        g.Ground[x, y] = g.Object[x, y] = null;
                        open = false;
                    }
                    dist[x, y] = open ? 0 : -1;
                    if (open)
                        queue.Enqueue((x, y));
                }
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (dist[c.x, c.y] >= Belt)
                    continue;
                foreach (var (nx, ny) in Around(c, 1))
                    if (g.In(nx, ny) && dist[nx, ny] < 0)
                    {
                        dist[nx, ny] = dist[c.x, c.y] + 1;
                        queue.Enqueue((nx, ny));
                    }
            }
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    if (dist[x, y] <= 0 || g.Ground[x, y] != null)
                        continue;
                    // trees and plants thick along the edge, with gaps and brush further in
                    string solid = null;
                    var roll = random.Next(100);
                    if (dist[x, y] == 1)
                        solid = roll < 77 ? Tree : Plant;
                    else if (roll >= 15)
                    {
                        roll = random.Next(100);
                        solid = roll < 35 ? Tree : roll < 58 ? Plant : roll < 82 ? Flowers : Grass;
                    }
                    var hole = random.Next(100);
                    g.Ground[x, y] = solid == Tree && hole < 30 || solid == Plant && hole < 19 ? Hole : Forest;
                    g.Object[x, y] = solid;
                }

            g.Spawn.Add(spot);
            g.Object[spot.x, spot.y] = Cowardice;
            return g;
        }
    }
}
