using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.utils;

// The Deadwater Docks' pieces from Exalted Sanctum (AGPL-3.0, as this repository; its
// logic/behaviors/DeadwaterDocks.cs): cannons, Jon Bilgewater's ship giving way under him, his
// parrots, blasts, his circling, and the Calamity Crab's island walk. Speeds here are in tiles a
// second (theirs x is 5.55x + 0.74).
namespace WorldServer.logic.behaviors
{
    internal static class Docks
    {
        public const string Jon = "Jon Bilgewater the Pirate King";
        public const string Wood = "Docks King Wood", Cracked = "Docks King Wood Crack", NoWalk = "Docks King Wood NoWalk";
        public const string Water = "Docks Water", DarkWater = "Docks Dark Water", Sand = "Docks Sand";
        public const string ShipWall = "Docks Ship Wall", ShipWallCracked = "Docks Ship Wall Cracked";

        public static ushort Ground(Entity host, string id) => host.GameServer.Resources.GameData.IdToTileType[id];

        public static bool Inside(World w, int x, int y) => x >= 0 && y >= 0 && x < w.Map.Width && y < w.Map.Height;

        public static void SetGround(World w, int x, int y, ushort type)
        {
            if (Inside(w, x, y))
                TombCourt.Court.SetGround(w, w.Map[x, y], type);
        }

        // a step of up to `tilesPerSecond` towards (x, y), stopping `stop` short
        public static void StepTo(Entity host, double x, double y, double tilesPerSecond, int dtMs, double stop = 0)
        {
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= stop || d < 0.01)
                return;
            var speed = host.HasConditionEffect(ConditionEffectIndex.Slowed) ? tilesPerSecond / 2 : tilesPerSecond;
            var step = Math.Min(d - stop, speed * dtMs / 1000.0);
            host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
        }
    }

    // A cannon: every `coolDownMs` (the first after `offsetMs`, or at random within the first
    // cooldown when that's negative), while a player is within `range`, one shot of one of its
    // projectiles (at random) the way it points: as its room points it, Jon's either side of his
    // ship, else the way along which most open ground lies.
    internal class DocksCannon : Behavior
    {
        private readonly int[] _projectiles;
        private readonly int _coolDown, _offset;
        private readonly double _range;

        private sealed class Aim
        {
            public double? Angle;
            public int Cool;
        }

        public DocksCannon(int coolDownMs, int offsetMs = 0, double range = 35, params int[] projectiles)
        {
            _projectiles = projectiles.Length == 0 ? new[] { 0 } : projectiles;
            _coolDown = coolDownMs;
            _offset = offsetMs;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var old = state as Aim;
            state = new Aim { Angle = old?.Angle, Cool = _offset < 0 ? Random.Next(_coolDown) : _offset };
        }

        private static double Point(Entity host)
        {
            int x = (int)host.X, y = (int)host.Y;
            if (host.World is DocksWorld docks && host.ObjectDesc.IdName == "Docks Cannon" && docks.CannonAngle(x, y, out var angle))
                return angle;
            if (host.ObjectDesc.IdName == "Docks Bilgewater Cannon" &&
                host.GetNearestEntity(30, host.GameServer.Resources.GameData.IdToObjectType[Docks.Jon]) is Enemy jon)
                return host.X < jon.SpawnPoint.Value.X ? 0 : 180;
            double best = 0;
            var most = -1;
            foreach (var (dx, dy, a) in new[] { (1, 0, 0.0), (0, 1, 90.0), (-1, 0, 180.0), (0, -1, 270.0) })
            {
                var n = 0;
                for (var i = 1; i <= 10; i++)
                {
                    int tx = x + dx * i, ty = y + dy * i;
                    if (!Docks.Inside(host.World, tx, ty))
                        break;
                    var tile = host.World.Map[tx, ty];
                    if (tile.ObjType != 0)
                        break;
                    if (!host.GameServer.Resources.GameData.Tiles.TryGetValue(tile.TileId, out var desc) || desc.NoWalk || desc.MaxDamage > 0)
                        continue;
                    n++;
                }
                if (n > most)
                {
                    most = n;
                    best = a;
                }
            }
            return best;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Aim aim || host.World == null)
                return;
            aim.Angle ??= Point(host);
            aim.Cool -= time.ElapsedMsDelta;
            if (aim.Cool > 0)
                return;
            if (host.GetNearestEntity(_range, null) == null)
            {
                aim.Cool = 200;
                return;
            }
            FightShots.Fire(host, _projectiles[Random.Next(_projectiles.Length)], aim.Angle.Value);
            aim.Cool += _coolDown;
            if (aim.Cool < 0)
                aim.Cool = _coolDown;
        }
    }

    // Jon's ship gives way: on entering, the cracks laid last time break through (the deck there
    // falls into the sea 2.25 s later), `lay` new cracks appear on the deck round his place, and
    // `sink` squares of the hull's edge (all the rest when negative) go under, the first twenty at
    // once and the rest over ten seconds, splitting the walls beside them.
    internal class DocksShipBreak : Behavior
    {
        private const int BreakMs = 2250, Burst = 20, TrickleMs = 10000;
        private static readonly string[] Cracks = { "Docks King Wood Crack 1", "Docks King Wood Crack 2", "Docks King Wood Crack 3", "Docks King Wood Crack 4" };
        private static readonly int[,] CrackedWalls =
        {
            { -12, -14 }, { -6, -14 }, { 6, -14 }, { -14, -12 }, { 14, -11 }, { -14, -10 }, { 14, -9 }, { -14, -8 }, { 14, -7 }, { -14, -6 },
            { -14, -5 }, { 14, -5 }, { -14, -3 }, { 14, -2 }, { -14, -1 }, { 14, 0 }, { -14, 1 }, { 14, 1 }, { -14, 3 }, { -14, 4 }, { 14, 4 },
            { -14, 6 }, { -14, 7 }, { 14, 7 }, { -14, 9 }, { -14, 10 }, { 14, 10 }, { -14, 11 }, { 14, 11 }, { -13, 12 }, { -10, 12 },
            { -9, 12 }, { -7, 12 }, { -5, 12 }, { -3, 12 }, { -1, 12 }, { 1, 12 }, { 3, 12 }, { 4, 12 }, { 5, 12 }, { 7, 12 }, { 8, 12 },
            { 10, 12 }, { 12, 12 }
        };
        private static readonly ConditionalWeakTable<Entity, List<Entity>> Laid = new ConditionalWeakTable<Entity, List<Entity>>();
        private static readonly ConditionalWeakTable<Entity, List<IntPoint>> Hull = new ConditionalWeakTable<Entity, List<IntPoint>>();

        private readonly int _lay, _sink;

        public DocksShipBreak(int lay, int sink)
        {
            _lay = lay;
            _sink = sink;
        }

        private static IEnumerable<IntPoint> Room(Entity jon, int left = 11, int top = 10, int right = 11, int bottom = 9)
        {
            int cx = (int)jon.SpawnPoint.Value.X, cy = (int)jon.SpawnPoint.Value.Y;
            for (var y = cy - top; y <= cy + bottom; y++)
                for (var x = cx - left; x <= cx + right; x++)
                    yield return new IntPoint(x, y);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var w = host.World;
            if (w is not DocksWorld)
                return;
            ushort wood = Docks.Ground(host, Docks.Wood), cracked = Docks.Ground(host, Docks.Cracked),
                water = Docks.Ground(host, Docks.Water), noWalk = Docks.Ground(host, Docks.NoWalk), dark = Docks.Ground(host, Docks.DarkWater);
            var laid = Laid.GetOrCreateValue(host);
            foreach (var crack in laid)
            {
                int x = (int)crack.X, y = (int)crack.Y;
                if (!FightShots.Gone(crack))
                    w.LeaveWorld(crack);
                var anim = FightShots.Add(host, crack.ObjectDesc.IdName + " Anim", crack.X, crack.Y);
                if (w.Map[x, y].TileId == wood)
                    Docks.SetGround(w, x, y, cracked);
                w.StartNewTimer(BreakMs, (world, t) =>
                {
                    if (world.Map[x, y].TileId == cracked)
                        Docks.SetGround(world, x, y, water);
                    if (!FightShots.Gone(anim))
                        world.LeaveWorld(anim);
                });
            }
            laid.Clear();

            foreach (var p in Room(host).Where(p => Docks.Inside(w, p.X, p.Y) && w.Map[p.X, p.Y].TileId == wood && w.Map[p.X, p.Y].ObjType == 0)
                         .OrderBy(p => Random.Next()).Take(_lay).ToList())
                laid.Add(FightShots.Add(host, Cracks[Random.Next(Cracks.Length)], p.X + 0.5, p.Y + 0.5));

            if (_sink == 0)
                return;
            if (!Hull.TryGetValue(host, out var hull))
            {
                hull = Room(host, 14, 15, 14, 12).Where(p => Docks.Inside(w, p.X, p.Y) && w.Map[p.X, p.Y].TileId == noWalk)
                    .OrderBy(p => p.X > host.SpawnPoint.Value.X).ThenBy(p => Random.Next()).ToList();
                Hull.Add(host, hull);
            }
            var share = _sink < 0 ? hull.Count : Math.Min(_sink, hull.Count);
            var now = hull.Take(share).ToList();
            hull.RemoveRange(0, share);
            var last = hull.Count == 0;
            int cx = (int)host.SpawnPoint.Value.X, cy = (int)host.SpawnPoint.Value.Y;
            var at = now.Select((p, i) => i < Burst ? 1 : 1000 + Random.Next(TrickleMs - 1000)).ToArray();
            var lastAt = at.Length == 0 ? 0 : at.Max();
            for (var i = 0; i < now.Count; i++)
            {
                var p = now[i];
                var final = last && at[i] == lastAt;
                w.StartNewTimer(at[i], (world, t) =>
                {
                    if (world.Map[p.X, p.Y].TileId == noWalk)
                        Docks.SetGround(world, p.X, p.Y, dark);
                    for (var k = 0; k < CrackedWalls.GetLength(0); k++)
                    {
                        int x = cx + CrackedWalls[k, 0], y = cy + CrackedWalls[k, 1];
                        if (final || (Math.Abs(x - p.X) <= 1 && Math.Abs(y - p.Y) <= 1))
                            CrackWall(world, x, y);
                    }
                });
            }
        }

        private static void CrackWall(World w, int x, int y)
        {
            if (!Docks.Inside(w, x, y))
                return;
            var dat = w.GameServer.Resources.GameData;
            ushort whole = dat.IdToObjectType[Docks.ShipWall], broken = dat.IdToObjectType[Docks.ShipWallCracked];
            var tile = w.Map[x, y];
            if (tile.ObjType == whole)
            {
                TombCourt.Court.Place(w, tile, broken, null);
                return;
            }
            var wall = w.StaticObjects.Values.FirstOrDefault(o => o.ObjectType == whole && (int)o.X == x && (int)o.Y == y);
            if (wall == null)
                return;
            w.LeaveWorld(wall);
            w.CreateNewEntity(Docks.ShipWallCracked, x + 0.5f, y + 0.5f);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // Jon shuts the way off his ship: over 4.5 s the walkway's mouth below him is walled, from the
    // sides in, and the deck in front of it can't be walked.
    internal class DocksSealExit : Behavior
    {
        private static readonly int[] Steps = { 0, 1985, 3425, 4450 };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var w = host.World;
            if (w is not DocksWorld)
                return;
            ushort wood = Docks.Ground(host, Docks.Wood), noWalk = Docks.Ground(host, Docks.NoWalk);
            int cx = (int)host.SpawnPoint.Value.X, cy = (int)host.SpawnPoint.Value.Y;
            for (var k = 0; k < Steps.Length; k++)
            {
                var dx = 3 - k;
                w.StartNewTimer(Steps[k] + 1, (world, t) =>
                {
                    foreach (var x in dx == 0 ? new[] { cx } : new[] { cx - dx, cx + dx })
                    {
                        for (var y = cy + 12; y <= cy + 18; y++)
                            if (Docks.Inside(world, x, y) && world.Map[x, y].ObjType == 0)
                                world.CreateNewEntity(Docks.ShipWall, x + 0.5f, y + 0.5f);
                        for (var y = cy + 10; y <= cy + 11; y++)
                            if (Docks.Inside(world, x, y) && world.Map[x, y].TileId == wood)
                                Docks.SetGround(world, x, y, noWalk);
                    }
                });
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // Bartholomew and `macaws` macaws let out of the nearest parrot cage `delayMs` after entering
    internal class DocksReleaseParrots : Behavior
    {
        private readonly int _delay, _macaws;

        public DocksReleaseParrots(int delayMs, int macaws)
        {
            _delay = delayMs;
            _macaws = macaws;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var w = host.World;
            if (w == null)
                return;
            var cage = host.GetNearestEntity(25, host.GameServer.Resources.GameData.IdToObjectType["Parrot Cage"]);
            float x = cage?.X ?? host.X, y = cage?.Y ?? host.Y;
            w.StartNewTimer(_delay, (world, t) =>
            {
                if (FightShots.Gone(host))
                    return;
                foreach (var name in new[] { "Deadwater Docks Bartholomew" }.Concat(Enumerable.Repeat("Deadwater Docks Macaw", _macaws)))
                    world.CreateNewEntity(name, x, y);
            });
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a blast round itself every `coolDownMs` while a player is within `sight`
    internal class DocksPulse : Behavior
    {
        private readonly double _radius, _sight;
        private readonly int _damage, _coolDown;
        private readonly uint _color;

        public DocksPulse(double radius, int damage, int coolDownMs, double sight = 10, uint color = 0xFFFF4040)
        {
            _radius = radius;
            _damage = damage;
            _coolDown = coolDownMs;
            _sight = sight;
            _color = color;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0 && host.World != null && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                if (host.GetNearestEntity(_sight, null) != null)
                    ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), _radius, _damage, _color, ConditionEffectIndex.Nothing, 0);
                cool = _coolDown;
            }
            state = cool;
        }
    }

    // circling its spawn point `radius` tiles out, `tilesPerSecond`
    internal class DocksCircle : CycleBehavior
    {
        private readonly double _speed, _radius;

        public DocksCircle(double tilesPerSecond, double radius)
        {
            _speed = tilesPerSecond;
            _radius = radius;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var c = host.SpawnPoint.Value;
            var angle = host.X == c.X && host.Y == c.Y ? 0 : Math.Atan2(host.Y - c.Y, host.X - c.X);
            var step = (host.HasConditionEffect(ConditionEffectIndex.Slowed) ? _speed / 2 : _speed) * time.ElapsedMsDelta / 1000.0;
            angle -= step / _radius;
            double tx = c.X + Math.Cos(angle) * _radius - host.X, ty = c.Y + Math.Sin(angle) * _radius - host.Y;
            var d = Math.Sqrt(tx * tx + ty * ty);
            if (d > step)
            {
                tx = tx / d * step;
                ty = ty / d * step;
            }
            host.ValidateAndMove(host.X + (float)tx, host.Y + (float)ty);
            Status = CycleStatus.InProgress;
        }
    }

    internal static class DocksCrab
    {
        // on a ship's deck (or its stairs and carpets)
        public static bool OnShip(World w, float x, float y)
        {
            int tx = (int)x, ty = (int)y;
            if (w == null || !Docks.Inside(w, tx, ty))
                return false;
            return w.GameServer.Resources.GameData.Tiles.TryGetValue(w.Map[tx, ty].TileId, out var desc) &&
                   desc.ObjectId != null && desc.ObjectId.StartsWith("Docks King");
        }

        // the nearest player within range who isn't on a ship
        public static Entity Prey(Entity host, double range) =>
            host.GetNearestEntity(range, true, p => !OnShip(host.World, p.X, p.Y));

        public static bool Open(Entity host, int x, int y)
        {
            var w = host.World;
            if (!Docks.Inside(w, x, y))
                return false;
            var tile = w.Map[x, y];
            if (tile.TileId == 0xFF || tile.TileId == 0xFD)
                return false;
            if (w.GameServer.Resources.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && desc.NoWalk)
                return false;
            return !host.TileOccupied(x + 0.5f, y + 0.5f) && !OnShip(w, x + 0.5f, y + 0.5f);
        }
    }

    // The Calamity Crab's walk while nobody's near: from island to island, to one of the three
    // rooms nearest it (not the one it just left), by the way the ground allows.
    internal class DocksCrabPatrol : Behavior
    {
        private const int StuckMs = 3000, MaxSearch = 30000;
        private readonly double _speed;

        private sealed class Walk
        {
            public int Target = -1, Last = -1, Stuck;
            public double Best = double.MaxValue;
            public List<IntPoint> Way = new List<IntPoint>();
        }

        public DocksCrabPatrol(double tilesPerSecond) => _speed = tilesPerSecond;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Walk();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var spots = (host.World as DocksWorld)?.Layout?.RoomSpots;
            if (state is not Walk s || spots == null || spots.Count < 2 || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            if (s.Target < 0)
            {
                var near = Enumerable.Range(0, spots.Count).Where(i => i != s.Last).OrderBy(i => Dist(host, spots[i])).ToList();
                var here = near[0];
                if (Dist(host, spots[here]) < 9)
                {
                    s.Last = here;
                    near.RemoveAt(0);
                }
                s.Target = near[Random.Next(Math.Min(3, near.Count))];
                s.Way = Way(host, spots[s.Target][0], spots[s.Target][1]);
                s.Best = double.MaxValue;
                s.Stuck = 0;
            }
            if (s.Way.Count == 0)
            {
                s.Last = s.Target;
                s.Target = -1;
                return;
            }
            var to = s.Way[0];
            double dx = to.X + 0.5 - host.X, dy = to.Y + 0.5 - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.2)
            {
                s.Way.RemoveAt(0);
                s.Best = double.MaxValue;
                return;
            }
            Docks.StepTo(host, to.X + 0.5, to.Y + 0.5, _speed, time.ElapsedMsDelta);
            if (d < s.Best - 0.05)
            {
                s.Best = d;
                s.Stuck = 0;
            }
            else if ((s.Stuck += time.ElapsedMsDelta) >= StuckMs)
            {
                s.Last = -1;
                s.Target = -1;
            }
        }

        private static List<IntPoint> Way(Entity host, int tx, int ty)
        {
            var w = host.World;
            int sx = (int)host.X, sy = (int)host.Y, width = w.Map.Width;
            var from = new Dictionary<int, int> { { sx + sy * width, -1 } };
            var queue = new Queue<int>();
            queue.Enqueue(sx + sy * width);
            var end = -1;
            while (queue.Count > 0 && from.Count < MaxSearch)
            {
                int i = queue.Dequeue(), x = i % width, y = i / width;
                if (Math.Abs(x - tx) <= 1 && Math.Abs(y - ty) <= 1)
                {
                    end = i;
                    break;
                }
                foreach (var (ax, ay) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + ax, ny = y + ay, j = nx + ny * width;
                    if (from.ContainsKey(j) || !DocksCrab.Open(host, nx, ny))
                        continue;
                    from[j] = i;
                    queue.Enqueue(j);
                }
            }
            var way = new List<IntPoint>();
            for (var i = end; i >= 0 && from[i] >= 0; i = from[i])
                way.Insert(0, new IntPoint(i % width, i / width));
            return way;
        }

        private static double Dist(Entity host, int[] spot)
        {
            double dx = spot[0] + 0.5 - host.X, dy = spot[1] + 0.5 - host.Y;
            return dx * dx + dy * dy;
        }
    }

    // The Calamity Crab after the nearest player off the ships, crushing the crates and barrels
    // in its way (not walls)
    internal class DocksCrabChase : Behavior
    {
        private readonly double _speed, _range, _stop;

        public DocksCrabChase(double tilesPerSecond, double range, double stop)
        {
            _speed = tilesPerSecond;
            _range = range;
            _stop = stop;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World;
            if (w == null || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            Crush(host);
            var prey = DocksCrab.Prey(host, _range);
            if (prey != null)
                Docks.StepTo(host, prey.X, prey.Y, _speed, time.ElapsedMsDelta, _stop);
        }

        private static void Crush(Entity host)
        {
            var w = host.World;
            var dat = host.GameServer.Resources.GameData;
            for (var y = (int)(host.Y - 1); y <= (int)(host.Y + 1); y++)
                for (var x = (int)(host.X - 1); x <= (int)(host.X + 1); x++)
                {
                    if (!Docks.Inside(w, x, y) || Math.Abs(x + 0.5f - host.X) > 1.2f || Math.Abs(y + 0.5f - host.Y) > 1.2f)
                        continue;
                    var tile = w.Map[x, y];
                    if (tile.ObjType == 0 || !dat.ObjectDescs.TryGetValue(tile.ObjType, out var desc))
                        continue;
                    if (!(desc.OccupySquare || desc.FullOccupy) || desc.IdName.Contains("Wall") || desc.Class is "Wall" or "CaveWall" or "ConnectedWall")
                        continue;
                    w.Map.ClearObject(x, y);
                    tile.UpdateCount++;
                }
        }
    }

    // Its ground turns to sand round it when it dies
    internal class DocksSandOnDeath : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            var w = host.World;
            if (w == null || !w.GameServer.Resources.GameData.IdToTileType.TryGetValue(Docks.Sand, out var sand))
                return;
            int cx = (int)host.X, cy = (int)host.Y, i = 0;
            foreach (var p in Enumerable.Range(0, 9).Select(k => new IntPoint(cx - 1 + k % 3, cy - 1 + k / 3)).OrderBy(p => Random.Next()).ToList())
            {
                if (!Docks.Inside(w, p.X, p.Y) || w.Map[p.X, p.Y].TileId == sand)
                    continue;
                var at = p;
                w.StartNewTimer(200 * i++ + 1, (world, t) =>
                {
                    if (world.Map[at.X, at.Y].ObjType == 0)
                        Docks.SetGround(world, at.X, at.Y, sand);
                });
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}

namespace WorldServer.logic.transitions
{
    // The Calamity Crab gives up when every player near it (within `range`) has been on a ship for
    // `ms`
    internal class DocksShipRefugeTransition : Transition
    {
        private readonly double _range;
        private readonly int _ms;

        public DocksShipRefugeTransition(double range, int ms, string targetState) : base(targetState)
        {
            _range = range;
            _ms = ms;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var held = state as int? ?? 0;
            var hiding = host.GetNearestEntity(_range, null) != null && behaviors.DocksCrab.Prey(host, _range) == null;
            held = hiding ? held + time.ElapsedMsDelta : 0;
            state = held;
            return hiding && held >= _ms;
        }
    }

    // the first time it's Exposed, once
    internal class DocksFirstExposedTransition : Transition
    {
        private static readonly ConditionalWeakTable<Entity, object> Staggered = new ConditionalWeakTable<Entity, object>();

        public DocksFirstExposedTransition(string targetState) : base(targetState)
        {
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (!host.HasConditionEffect(ConditionEffectIndex.Exposed) || Staggered.TryGetValue(host, out _))
                return false;
            Staggered.Add(host, true);
            return true;
        }
    }
}
