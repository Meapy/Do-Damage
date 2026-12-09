using System.Collections.Generic;
using System.Runtime.CompilerServices;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // Turns some monsters of a kind into others when they first tick, where the map put them. One
    // roll picks among the options, each with its chance (what's left keeps the monster as it is),
    // and an option with a `max` comes at most that many times in a world. It lets a dungeon's map
    // stay as it is while a share of its monsters, its traps or a single miniboss, come as
    // something new; the new one takes the old one's place, as Transform's does.
    internal class BecomeSome : Behavior
    {
        private static readonly ConditionalWeakTable<World, Dictionary<string, int>> Made = new();

        private readonly (string Target, ushort Type, double Chance, int Max)[] _options;

        public BecomeSome(params (string target, double chance, int max)[] options)
        {
            _options = new (string, ushort, double, int)[options.Length];
            for (var i = 0; i < options.Length; i++)
                _options[i] = (options[i].target, GetObjType(options[i].target), options[i].chance, options[i].max);
        }

        public BecomeSome(string target, double chance, int max = 0) : this((target, chance, max)) { }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null)
                return;
            state = true;

            var world = host.World;
            if (world == null)
                return;
            var roll = Random.NextDouble();
            foreach (var o in _options)
            {
                if (roll >= o.Chance)
                {
                    roll -= o.Chance;
                    continue;
                }
                // per world, on its own thread: the count needs no lock
                var made = Made.GetOrCreateValue(world);
                made.TryGetValue(o.Target, out var n);
                if (o.Max > 0 && n >= o.Max)
                    return;
                made[o.Target] = n + 1;

                var entity = Entity.Resolve(host.GameServer, o.Type);
                entity.Move(host.X, host.Y);
                entity.SummonedBy(host);
                world.EnterWorld(entity);
                world.LeaveWorld(host);
                return;
            }
        }
    }
}
