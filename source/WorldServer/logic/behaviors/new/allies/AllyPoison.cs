using System.Collections.Generic;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // An ally's one poisoning: it waits for an enemy within `reach`, then deals `impact` and poisons for
    // `total` over `ms`, ignoring defense and credited to the player who summoned it (Player.PoisonFrom).
    // It takes the nearest, with a bolt to it, or with `radius` everything that near. The Soul's Guidance's
    // soul, the Blacklight Artifice's wounds.
    internal class AllyPoison : Behavior
    {
        private readonly float _reach;
        private readonly int _impact;
        private readonly int _total;
        private readonly int _ms;
        private readonly uint _color;
        private readonly float _radius;

        public AllyPoison(float reach, int impact, int total, int ms, uint color, float radius = 0)
        {
            _reach = reach;
            _impact = impact;
            _total = total;
            _ms = ms;
            _color = color;
            _radius = radius;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = false;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is true)
                return;
            var player = host.World.Players.GetValueOrDefault(host.AllyOwnerId);
            if (player == null || AllyTargets.Pick(host, _reach, false) is not Enemy nearest)
                return;
            state = true;

            var caught = new List<Enemy> { nearest };
            if (_radius > 0)
            {
                caught.Clear();
                host.World.AOE(host.Position, _radius, false, e =>
                {
                    if (AllyTargets.Hostile(e))
                        caught.Add((Enemy)e);
                });
            }
            else
                host.World.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Lightning,
                    TargetObjectId = host.Id,
                    Color = new ARGB(_color),
                    Pos1 = new Position() { X = nearest.X, Y = nearest.Y },
                    Pos2 = new Position() { X = 350 }
                }, host);
            foreach (var enemy in caught)
            {
                if (_impact > 0)
                    enemy.Damage(player, ref time, host.AllyDamage(_impact), true);
                player.PoisonFrom(enemy, host.AllyDamage(_total), _ms);
            }
        }
    }
}
