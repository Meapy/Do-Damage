using System;
using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

// The Puppet Master's Theatre's pieces from Exalted Sanctum (AGPL-3.0, as this repository; its
// logic/behaviors/PuppetTheatre.cs): steps from the spawn point, summoning from a list, the
// Samurai Puppet's wall of slashes, the Oryx Puppet's health floors and the False Puppet Master's
// burst of assassins. Their thrown bombs are our Grenade. Speeds here are in tiles a second.
namespace WorldServer.logic.behaviors
{
    // to (dx, dy) from its spawn point, once each time the state starts
    internal class TheatreStep : CycleBehavior
    {
        private readonly double _dx, _dy, _speed;

        public TheatreStep(double dx, double dy, double tilesPerSecond)
        {
            _dx = dx;
            _dy = dy;
            _speed = tilesPerSecond;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = false;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (state is true || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var spawn = host.SpawnPoint ?? new Position(host.X, host.Y);
            double x = spawn.X + _dx, y = spawn.Y + _dy;
            double px = x - host.X, py = y - host.Y, d = Math.Sqrt(px * px + py * py);
            var step = _speed * time.ElapsedMsDelta / 1000.0;
            Status = CycleStatus.InProgress;
            if (d <= step)
            {
                host.ValidateAndMove((float)x, (float)y);
                state = true;
                Status = CycleStatus.Completed;
                return;
            }
            host.ValidateAndMove(host.X + (float)(px / d * step), host.Y + (float)(py / d * step));
        }
    }

    // one of `kinds` at random beside it every `coolDownMs` (give or take `varianceMs`) while a
    // player is within 15 tiles, no more than `maxAlive` of its own at once; `first`: one at once
    internal class TheatreSummon : Behavior
    {
        private readonly string[] _kinds;
        private readonly int _maxAlive, _coolDown, _variance;
        private readonly bool _first;

        public TheatreSummon(string[] kinds, int maxAlive, int coolDownMs, int varianceMs = 0, bool first = false)
        {
            _kinds = kinds;
            _maxAlive = maxAlive;
            _coolDown = coolDownMs;
            _variance = varianceMs;
            _first = first;
        }

        private sealed class Made
        {
            public int Cool;
            public readonly List<Entity> Alive = new List<Entity>();
        }

        private int Next() => _coolDown + (_variance > 0 ? Random.Next(-_variance, _variance + 1) : 0);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Made { Cool = _first ? 0 : Next() };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Made made || host.World == null)
                return;
            made.Alive.RemoveAll(FightShots.Gone);
            made.Cool -= time.ElapsedMsDelta;
            if (made.Cool > 0)
                return;
            made.Cool = Next();
            if (made.Alive.Count >= _maxAlive || host.GetNearestEntity(15, null) == null)
                return;
            made.Alive.Add(FightShots.Add(host, _kinds[Random.Next(_kinds.Length)], host.X, host.Y));
        }
    }

    // a wall of five slashes, set four tiles off the nearest player and flying across where they
    // stand, every `coolDownMs`
    internal class TheatreWall : Behavior
    {
        private readonly double _range;
        private readonly int _index, _coolDown;

        public TheatreWall(double range, int projectileIndex, int coolDownMs)
        {
            _range = range;
            _index = projectileIndex;
            _coolDown = coolDownMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool = _coolDown;
                var p = host.HasConditionEffect(ConditionEffectIndex.Stunned) ? null : host.GetNearestEntity(_range, null);
                if (p != null && host.ObjectDesc.Projectiles.TryGetValue(_index, out var desc))
                {
                    var a = Random.NextDouble() * 2 * Math.PI;
                    double dx = Math.Cos(a), dy = Math.Sin(a), px = -dy, py = dx;
                    double cx = p.X - 4 * dx, cy = p.Y - 4 * dy;
                    for (var k = -2; k <= 2; k++)
                    {
                        var at = new Position((float)(cx + k * 0.5 * (dx + px)), (float)(cy + k * 0.5 * (dy + py)));
                        EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, Random), at, (float)a, 0, 1);
                    }
                }
            }
            state = cool;
        }
    }

    // on entering the state, its health raised to `share` of its most if it has less: a big hit
    // doesn't skip a phase
    internal class TheatreHold : Behavior
    {
        private readonly double _share;

        public TheatreHold(double share) => _share = share;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host is not Enemy e)
                return;
            var hold = (int)(e.MaxHealth * _share);
            if (e.Health < hold)
                e.Health = hold;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // the False Puppet Master found out: it goes, and seven assassins and rogues come out where it
    // stood over three seconds
    internal class TheatreBurst : Behavior
    {
        private static readonly int[] Delays = { 0, 0, 800, 800, 1800, 1800, 2800 };
        private static readonly string[] Names = { "Assassin Puppet", "Rogue Puppet", "Assassin Puppet", "Rogue Puppet", "Assassin Puppet", "Rogue Puppet", "Rogue Puppet" };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var world = host.World;
            if (world == null)
                return;
            float x = host.X, y = host.Y;
            for (var i = 0; i < Delays.Length; i++)
            {
                var name = Names[i];
                world.StartNewTimer(Delays[i] + 1, (w, t) =>
                {
                    var e = Entity.Resolve(w.GameServer, name);
                    e.Move(x, y);
                    w.EnterWorld(e);
                });
            }
            world.LeaveWorld(host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}
