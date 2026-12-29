using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // After Exalted Sanctum's (AGPL-3.0, as this repository). Summoned monsters as Spawn makes
    // them: no experience, counted as the summoner's.
    internal static class Summon
    {
        public static Entity At(Entity host, ushort type, double x, double y)
        {
            if (host.World == null)
                return null;
            var e = Entity.Resolve(host.GameServer, type);
            e.Move((float)x, (float)y);
            e.SpawnedByBehavior = true;
            e.GivesNoXp = true;
            if (host is Enemy parent && e is Enemy child)
            {
                child.Terrain = parent.Terrain;
                if (parent.Spawned)
                {
                    child.Spawned = true;
                    child.ApplyPermanentConditionEffect(ConditionEffectIndex.Invisible);
                }
            }
            e.SummonedBy(host);
            host.World.EnterWorld(e);
            return e;
        }
    }

    // Keeps up to `max` of `child` within `radius`, one every `coolDown` while there are fewer
    // (the first at once).
    internal class KeepChildren : Behavior
    {
        private readonly ushort _child;
        private readonly int _max;
        private readonly double _radius;
        private readonly Cooldown _coolDown;

        public KeepChildren(string child, int max, double radius, Cooldown coolDown)
        {
            _child = GetObjType(child);
            _max = max;
            _radius = radius;
            _coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                if (host.CountEntity(_radius, _child) < _max)
                {
                    Summon.At(host, _child, host.X, host.Y);
                    cool += _coolDown.Next(Random);
                }
                else
                    cool = 0;
            }
            state = cool;
        }
    }

    // One `child` at (dx, dy) tiles from the monster as the state begins.
    internal class SpawnAt : Behavior
    {
        private readonly ushort _child;
        private readonly double _dx, _dy;

        public SpawnAt(string child, double dx, double dy)
        {
            _child = GetObjType(child);
            _dx = dx;
            _dy = dy;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            Summon.At(host, _child, host.X + _dx, host.Y + _dy);
    }
}
