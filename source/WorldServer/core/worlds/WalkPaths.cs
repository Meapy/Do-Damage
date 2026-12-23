using System;
using System.Collections.Generic;
using WorldServer.core.objects;

namespace WorldServer.core.worlds
{
    /// <summary>
    /// How the NPCs who walk about find their way and take their steps: the Nexus's villagers
    /// (NexusVillagers) and the Lantern Company (core/adventurers). Over dry ground that does no
    /// harm, round whatever stands in the way, and in a world of stacked floors over its bridges.
    /// </summary>
    public sealed class WalkPaths
    {
        // on stacked floors, how much higher or lower the next square of a path may be (a bridge's
        // deck rises a quarter of a tile a square)
        private const float STEP_UP = 0.5f;
        private const int MOST = 9000;      // squares looked at before a search gives up

        private readonly World _world;

        public WalkPaths(World world) => _world = world;

        private bool Stacked => _world.Levels != null;

        /// <summary>A path from where it stands to (x, y), on the floor at height z there (its own floor
        /// without one), no further than `within` squares away; null for none.</summary>
        public List<(float X, float Y)> To(Entity e, float x, float y, float? z = null, int within = int.MaxValue)
        {
            var from = ((int)e.X, (int)e.Y);
            var level = LevelOf(from.Item1, from.Item2, e.Z) ?? NearestLevel(from.Item1, from.Item2, e.Z);
            var to = LevelOf((int)x, (int)y, z ?? e.Z) ?? level;
            if (!Walkable((int)x, (int)y, to))
                return null;
            return Find(from, level, ((int)x, (int)y), to, within);
        }

        /// <summary>So far along a path, taking what it passes off it.</summary>
        public void Step(Entity e, List<(float X, float Y)> path, float left)
        {
            var (x, y) = (e.X, e.Y);
            while (left > 0 && path.Count > 0)
            {
                var next = path[0];
                var d = MathF.Sqrt((x - next.X) * (x - next.X) + (y - next.Y) * (y - next.Y));
                // half a square at most, so after a long tick it still takes every step of a
                // bridge's deck: a height skipped leaves it on no floor at all
                var step = Math.Min(left, 0.5f);
                if (d <= step)
                {
                    (x, y) = next;
                    left -= d;
                    path.RemoveAt(0);
                }
                else
                {
                    x += (next.X - x) / d * step;
                    y += (next.Y - y) / d * step;
                    left -= step;
                }
                // up or down a bridge's deck as it goes
                if (Stacked)
                    e.Z = _world.SurfaceZ(x, y, e.Z);
            }
            MoveTo(e, x, y);
        }

        /// <summary>A step to (x, y), on stacked floors at the height of the ground there.</summary>
        public void MoveTo(Entity e, float x, float y)
        {
            e.Move(x, y);
            if (Stacked)
                e.Z = _world.SurfaceZ(x, y, e.Z);
        }

        // Breadth-first over the walkable squares, not through water nor anything standing; the
        // path is then cut to the turns that matter (the square middles between straight runs). On
        // stacked floors a square is on a floor, and the next may be on another where the ground
        // meets it within STEP_UP (a bridge's end), so paths cross the bridges between the islands.
        // `within`: no further than this from the start, either way, for a short walk in a big world.
        public List<(float X, float Y)> Find((int X, int Y) from, int fromLevel, (int X, int Y) to, int toLevel, int within = int.MaxValue)
        {
            var start = (from.X, from.Y, fromLevel);
            var goal = (to.X, to.Y, toLevel);
            var prev = new Dictionary<(int X, int Y, int L), (int X, int Y, int L)> { [start] = start };
            var queue = new Queue<(int X, int Y, int L)>();
            queue.Enqueue(start);
            var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            var levels = Stacked ? _world.Levels.Count : 1;
            while (queue.Count > 0 && prev.Count < MOST)
            {
                var c = queue.Dequeue();
                if (c == goal)
                    break;
                // (no ground where it starts: nowhere to go, rather than an error every tick, which
                // stopped the whole Nexus)
                if (Surface(c.X, c.Y, c.L) is not float here)
                    continue;
                foreach (var (dx, dy) in dirs)
                    for (var l = 0; l < levels; l++)
                    {
                        var n = (c.X + dx, c.Y + dy, l);
                        if (Math.Max(Math.Abs(n.Item1 - from.X), Math.Abs(n.Item2 - from.Y)) > within)
                            continue;
                        if (prev.ContainsKey(n) || !Walkable(n.Item1, n.Item2, l))
                            continue;
                        if (Stacked && (Surface(n.Item1, n.Item2, l) is not float s || MathF.Abs(s - here) > STEP_UP))
                            continue;
                        prev[n] = c;
                        queue.Enqueue(n);
                    }
            }
            if (!prev.ContainsKey(goal))
                return null;
            var tiles = new List<(int X, int Y, int L)>();
            for (var c = goal; c != start; c = prev[c])
                tiles.Add(c);
            tiles.Reverse();
            var path = new List<(float X, float Y)>();
            for (var i = 0; i < tiles.Count; i++)
            {
                var last = i == tiles.Count - 1;
                if (!last)
                {
                    var a = i == 0 ? start : tiles[i - 1];
                    var b = tiles[i + 1];
                    if (b.X - tiles[i].X == tiles[i].X - a.X && b.Y - tiles[i].Y == tiles[i].Y - a.Y)
                        continue;   // still going straight
                }
                path.Add((tiles[i].X + 0.5f, tiles[i].Y + 0.5f));
            }
            return path;
        }

        // the ground's height on a floor (0 on a flat map), or null where it has none
        public float? Surface(int x, int y, int level) => Stacked ? _world.FloorZ(level, x, y) : 0f;

        // the floor at (x, y) whose ground is within reach of height z, or null (0 on a flat map)
        public int? LevelOf(int x, int y, float z)
        {
            if (!Stacked)
                return 0;
            var level = _world.LevelAt(x, y, z);
            return level < 0 ? null : level;
        }

        // the floor with ground at (x, y) nearest to height z, for one that's between floors (0 for none)
        public int NearestLevel(int x, int y, float z)
        {
            var (best, off) = (0, float.MaxValue);
            for (var l = 0; l < _world.Levels.Count; l++)
                if (Surface(x, y, l) is float s && MathF.Abs(s - z) < off)
                    (best, off) = (l, MathF.Abs(s - z));
            return best;
        }

        public bool Walkable(int x, int y, int level)
        {
            if (!_world.Map.Contains(x, y))
                return false;
            if (!Stacked)
            {
                if (!_world.IsPassable(x, y, true))
                    return false;
                var flat = _world.GameServer.Resources.GameData.Tiles[_world.Map[x, y].TileId];
                return !flat.Sink && !flat.Damaging && flat.Speed >= 1f;
            }
            var tile = _world.Levels[level][x, y];
            if (!tile.Exists || tile.TileId == 0xFF)
                return false;
            if (tile.ObjType != 0 && tile.ObjDesc != null && (tile.ObjDesc.FullOccupy || tile.ObjDesc.EnemyOccupySquare || tile.ObjDesc.OccupySquare))
                return false;
            var desc = _world.GameServer.Resources.GameData.Tiles[tile.TileId];
            return !desc.NoWalk && !desc.Sink && !desc.Damaging && desc.Speed >= 1f;
        }
    }
}
