using System;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // Dreadstump's cannons (BehaviorDb.PirateCave.cs). In Exalted Sanctum (AGPL-3.0, as this
    // repository) his ship's cannons, on its two sides, fire across the deck once he calls them;
    // here there is no ship, so cannons stand at the walls of his room: on each of `rows` rows
    // `spacing` tiles apart through his spawn point, one at the west wall firing east and one at
    // the east firing west, each every `coolDown`, with projectile `index` of his own.
    internal class Broadsides : Behavior
    {
        private readonly int _index, _rows;
        private readonly double _spacing;
        private readonly Cooldown _coolDown;
        private const int Reach = 24;

        public Broadsides(int index, int rows, double spacing, Cooldown coolDown)
        {
            _index = index;
            _rows = rows;
            _spacing = spacing;
            _coolDown = coolDown.Normalize();
        }

        private sealed class Cannon
        {
            public Position At;
            public float Angle;
            public int Cool;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var cannons = new System.Collections.Generic.List<Cannon>();
            var home = host.SpawnPoint ?? new Position(host.X, host.Y);
            for (var r = 0; r < _rows; r++)
            {
                var y = home.Y + (r - (_rows - 1) / 2.0) * _spacing;
                foreach (var dir in new[] { -1, 1 })
                {
                    // walk out from the spawn point to the last open square before the wall
                    double x = home.X, last = double.NaN;
                    for (var i = 0; i < Reach; i++, x += dir)
                    {
                        if (!host.World.IsPassable(x, y))
                            break;
                        last = x;
                    }
                    if (double.IsNaN(last) || Math.Abs(last - home.X) < 3)
                        continue;
                    cannons.Add(new Cannon
                    {
                        At = new Position((float)last, (float)y),
                        Angle = dir < 0 ? 0f : MathF.PI,
                        Cool = _coolDown.Next(Random)
                    });
                }
            }
            state = cannons;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not System.Collections.Generic.List<Cannon> cannons || host.World == null)
                return;
            if (!host.ObjectDesc.Projectiles.TryGetValue(_index, out var desc))
                return;
            foreach (var c in cannons)
            {
                c.Cool -= time.ElapsedMsDelta;
                if (c.Cool > 0)
                    continue;
                c.Cool += _coolDown.Next(Random);
                EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, Random), c.At, c.Angle);
            }
        }
    }
}
