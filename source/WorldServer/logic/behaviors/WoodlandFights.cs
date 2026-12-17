using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.logic.transitions;
using WorldServer.utils;

// The Woodland Labyrinth's fights, from Exalted Sanctum's logic/behaviors/WoodlandLabyrinth.cs
// (AGPL-3.0, as this repository): the Epic Larva's puke, the Mammoth's fans and hops between
// corners, the larvae that grow into moths as they die, the Swarm Tree's stars and bombs. The
// states they run in are BehaviorDb.Woodland.cs.
namespace WorldServer.logic.behaviors
{
    internal static class WoodlandFight
    {
        public static int[][] Spots(string text) =>
            text.Split(' ').Select(t => t.Split(',').Select(int.Parse).ToArray()).ToArray();
    }

    // Dying, the boss becomes its next form where it fell, which keeps its spawn point: the fight
    // stays in its room however far it was led. (Theirs holds at 1 health and walks home first; ours
    // has no such hold, and one blow could pass it.)
    internal class WoodlandNextForm : Behavior
    {
        private readonly ushort _next;

        public WoodlandNextForm(string next) => _next = GetObjType(next);

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World == null)
                return;
            var next = Entity.Resolve(host.GameServer, _next);
            next.Move(host.X, host.Y);
            if (host.SpawnPoint is { } home)
                next.SetSpawnPoint(home);
            if (host is Enemy { Spawned: true } && next is Enemy e)
            {
                e.Spawned = true;
                e.ApplyPermanentConditionEffect(ConditionEffectIndex.Invisible);
            }
            next.SummonedBy(host);
            host.World.EnterWorld(next);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Throws puke on the ground round the host, two squares every 0.2 s in one of two shapes: each
    // square it lands on hurts to stand in until the last of her forms dies (WoodlandClear).
    internal class LarvaPuke : Behavior
    {
        private const string Puke = "Puke Water";
        private const int LandMs = 1500, EveryMs = 200;
        private static readonly int[][][] Shapes =
        {
            WoodlandFight.Spots("-1,-2 -1,-4 -1,4 -1,5 -2,-1 -2,-4 -2,2 -2,3 -3,1 -3,2 -4,0 -4,4 -5,4 0,-5 0,5 1,-1 1,-4 1,3 2,-5 2,0 2,3 2,5 3,1 3,4 5,3 5,4"),
            WoodlandFight.Spots("-1,-1 -1,3 -1,6 -2,-4 -2,1 -2,3 -3,-2 -3,2 -3,3 -3,6 -4,-2 -5,-5 -5,0 -6,-1 0,-1 0,-5 0,-7 0,5 1,-2 1,1 1,2 1,3 1,4 2,2 3,1 3,3 5,-5 5,1 6,1")
        };

        // what each world's puke lies on
        private static readonly ConditionalWeakTable<World, List<(int X, int Y, ushort Was)>> Laid = new();

        private sealed class Progress { public Queue<int[]> Left; public int Cool; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Progress { Left = new Queue<int[]>(Shapes[Random.Next(Shapes.Length)].OrderBy(_ => Random.Next())) };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress s || host.World == null || s.Left.Count == 0 || (s.Cool -= time.ElapsedMsDelta) > 0)
                return;
            s.Cool += EveryMs;
            for (var i = 0; i < 2 && s.Left.Count > 0; i++)
            {
                var t = s.Left.Dequeue();
                int x = (int)host.X + t[0], y = (int)host.Y + t[1];
                LibraryShots.ThrowArc(host, x + 0.5, y + 0.5, 0xFFEBF725);
                host.World.StartNewTimer(LandMs, (w, _) => Lay(w, x, y));
            }
        }

        private static void Lay(World w, int x, int y)
        {
            if (!w.Map.Contains(x, y) || !w.GameServer.Resources.GameData.IdToTileType.TryGetValue(Puke, out var puke))
                return;
            var tile = w.Map[x, y];
            if (tile.TileId == puke || tile.TileId == 0xFF || tile.ObjType != 0)
                return;
            Laid.GetOrCreateValue(w).Add((x, y, tile.TileId));
            tile.TileId = puke;
            tile.UpdateCount++;
        }

        public static void Clear(World w)
        {
            if (!Laid.TryGetValue(w, out var laid))
                return;
            Laid.Remove(w);
            foreach (var (x, y, was) in laid)
            {
                var tile = w.Map[x, y];
                tile.TileId = was;
                tile.UpdateCount++;
            }
        }
    }

    // the last form's death: the puke goes, and the larvae and moths about it
    internal class WoodlandClear : Behavior
    {
        private static readonly string[] Minions = { "Mini Larva", "Woodland Mini Megamoth", "Woodland Guardian Megamoth" };

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World == null)
                return;
            LarvaPuke.Clear(host.World);
            foreach (var e in host.World.Enemies.Values.ToArray())
                if (e != host && !e.Dead && Minions.Contains(e.ObjectDesc.IdName) && e.DistTo(host) < 20)
                    host.World.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // dying within 25 tiles of one of `under`, it comes back 0.2 s later as `into`
    internal class EvolveOnDeath : Behavior
    {
        private readonly ushort _into;
        private readonly string[] _under;

        public EvolveOnDeath(string into, params string[] under)
        {
            _into = GetObjType(into);
            _under = under;
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            var boss = host.World?.Enemies.Values.FirstOrDefault(e => !e.Dead && _under.Contains(e.ObjectDesc.IdName) && e.DistTo(host) < 25);
            if (boss == null)
                return;
            float x = host.X, y = host.Y;
            host.World.StartNewTimer(200, (_, _) =>
            {
                if (!FightShots.Gone(boss))
                    Summon.At(boss, _into, x, y);
            });
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // below a share of its health drawn between two as the state begins
    internal class HpRandomLessTransition : Transition
    {
        private readonly double _low, _high;

        public HpRandomLessTransition(double low, double high, string targetState) : base(targetState)
        {
            _low = low;
            _high = high;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            state ??= _low + Random.NextDouble() * (_high - _low);
            return host is Enemy e && e.Health < e.MaxHealth * (double)state;
        }
    }

    // Four fans of shots, a square's sides or its corners by turns every 2.4 s, each volley a shot
    // wider until they are six wide, then five and six.
    internal class MammothFans : Behavior
    {
        private const int Shot = 8, EveryMs = 200, TurnMs = 2400;
        private const double Gap = 7.5;

        private sealed class Progress { public int Cool, Volley, Ms; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Progress();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress s)
                return;
            s.Ms += time.ElapsedMsDelta;
            if ((s.Cool -= time.ElapsedMsDelta) > 0)
                return;
            s.Cool += EveryMs;
            var n = s.Volley < 6 ? s.Volley + 1 : s.Volley % 2 == 0 ? 5 : 6;
            s.Volley++;
            double turn = s.Ms / TurnMs % 2 == 0 ? 0 : 45, middle = -Gap * (n / 2) + Gap * (n - 1) / 2;
            for (var k = 0; k < 4; k++)
                LibraryShots.Fire(host, Shot, host.X, host.Y, turn + 90 * k + middle, n, Gap);
        }
    }

    // Moves from corner to corner of a square `half` tiles from its spawn point, the next at random.
    internal class SpawnCorners : CycleBehavior
    {
        private readonly float _speed, _half;

        public SpawnCorners(double speed, double half)
        {
            _speed = (float)speed;
            _half = (float)half;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = Random.Next(4);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (state is not int corner || host.SpawnPoint is not { } home || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            double tx = home.X + (corner is 1 or 2 ? _half : -_half), ty = home.Y + (corner >= 2 ? _half : -_half);
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            var step = host.GetSpeed(_speed) * time.BehaviourTickTime;
            if (d <= step)
            {
                host.ValidateAndMove((float)tx, (float)ty);
                state = (corner + 1 + Random.Next(3)) % 4;
            }
            else
                host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            Status = CycleStatus.InProgress;
        }
    }

    // The Swarm Tree's stars: every 2.2 s a ring of green ones round it, near or far; a second later
    // pink ones where they stood, which hurt.
    internal class SwarmStars : Behavior
    {
        private const int Warn = 0, Hurt = 1, EveryMs = 2200, WarnMs = 1000;
        private static readonly int[][][] Rings =
        {
            WoodlandFight.Spots("-4,-1 -4,0 -4,1 -3,-3 -3,-2 -3,-1 -3,0 -3,1 -3,2 -3,3 -2,-3 -2,-2 -2,-1 -2,1 -2,2 -2,3 -1,-4 -1,-3 -1,-2 -1,2 -1,3 -1,4 0,-4 0,-3 0,3 0,4 1,-4 1,-3 1,-2 1,2 1,3 1,4 2,-3 2,-2 2,-1 2,1 2,2 2,3 3,-3 3,-2 3,-1 3,0 3,1 3,2 3,3 4,-1 4,0 4,1"),
            WoodlandFight.Spots("-6,-2 -6,-1 -6,0 -6,1 -6,2 -5,-4 -5,-3 -5,-2 -5,-1 -5,0 -5,1 -5,2 -5,3 -5,4 -4,-5 -4,-4 -4,-3 -4,-2 -4,2 -4,3 -4,4 -4,5 -3,-5 -3,-4 -3,4 -3,5 -2,-6 -2,-5 -2,-4 -2,4 -2,5 -2,6 -1,-6 -1,-5 -1,5 -1,6 0,-6 0,-5 0,5 0,6 1,-6 1,-5 1,5 1,6 2,-6 2,-5 2,-4 2,4 2,5 2,6 3,-5 3,-4 3,4 3,5 4,-5 4,-4 4,-3 4,-2 4,2 4,3 4,4 4,5 5,-4 5,-3 5,-2 5,-1 5,0 5,1 5,2 5,3 5,4 6,-2 6,-1 6,0 6,1 6,2")
        };

        private sealed class Progress { public int Cool = 1000, HurtIn; public int[][] Ring; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Progress();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress s)
                return;
            if (s.Ring != null && (s.HurtIn -= time.ElapsedMsDelta) <= 0)
            {
                Stars(host, s.Ring, Hurt);
                s.Ring = null;
            }
            if ((s.Cool -= time.ElapsedMsDelta) > 0)
                return;
            s.Cool += EveryMs;
            s.Ring = Rings[Random.Next(Rings.Length)];
            s.HurtIn = WarnMs;
            Stars(host, s.Ring, Warn);
        }

        private static void Stars(Entity host, int[][] ring, int shot)
        {
            foreach (var t in ring)
                LibraryShots.Fire(host, shot, (int)host.X + t[0] + 0.5, (int)host.Y + t[1] + 0.5, 0);
        }
    }

    // The Swarm Tree's bombs: every second three, one at the nearest player and two as far out a
    // third of the way round each side.
    internal class SwarmBombs : Behavior
    {
        private const int EveryMs = 1000, LandMs = 1500, Damage = 200;
        private const double Radius = 2;
        private readonly double _range;

        public SwarmBombs(double range) => _range = range;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0 && host.GetNearestEntity(_range, null) is { } p)
            {
                cool += EveryMs;
                double d = Math.Clamp(p.DistTo(host), 2, 9), a = Math.Atan2(p.Y - host.Y, p.X - host.X);
                for (var i = 0; i < 3; i++)
                {
                    var b = a + i * 2 * Math.PI / 3;
                    var at = new Position((float)(host.X + d * Math.Cos(b)), (float)(host.Y + d * Math.Sin(b)));
                    LibraryShots.ThrowArc(host, at.X, at.Y, 0xFF008000);
                    host.World.StartNewTimer(LandMs, (w, _) =>
                    {
                        if (!FightShots.Gone(host))
                            ThicketFights.Blast(w, host, at, Radius, Damage, 0xFF008000, default, 0);
                    });
                }
            }
            state = Math.Max(0, cool);
        }
    }
}
