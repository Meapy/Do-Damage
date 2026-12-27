using System;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    internal class DropPortalOnDeath : Behavior
    {
        private readonly float _probability;
        private readonly ushort _target;
        private readonly int? _timeout;
        private readonly float xAdjustment;
        private readonly float yAdjustment;
        private readonly string _name;
        private readonly string _lockedHint;
        private readonly ushort[] _lastOf;

        // name: shown instead of the portal's own (a locked portal says where it leads);
        // lockedHint: what a player trying to enter it while locked is told; lastOf: only as the last
        // of these falls (a fight's several bosses, any of which may be the last)
        public DropPortalOnDeath(string target, double probability = 1, int? timeout = null, float xAdjustment = 0, float yAdjustment = 0,
            string name = null, string lockedHint = null, string[] lastOf = null)
        {
            _lastOf = lastOf?.Select(GetObjType).ToArray();
            _target = GetObjType(target);
            _name = name;
            _lockedHint = lockedHint;
            _probability = (float)probability;
            this.xAdjustment = xAdjustment;
            this.yAdjustment = yAdjustment;
            _timeout = timeout; // a value of 0 means never timeout,
            // null means use xml timeout,
            // a value means override xml timeout with that value (in seconds)
        }

        public DropPortalOnDeath(string target, int probability = 1, int dropDelaySec = 0, float XAdjustment = 0, float YAdjustment = 0, int? timeout = null)
        {
            _target = GetObjType(target);
            _probability = probability;

            xAdjustment = XAdjustment;
            yAdjustment = YAdjustment;

            _timeout = timeout;
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            var owner = host.World;

            if (owner.IdName.Contains("Arena") || host.Spawned)
                return;

            if (_lastOf != null && owner.Enemies.Values.Any(e => e != host && !e.Dead && _lastOf.Contains(e.ObjectType)))
                return;

            if (Random.NextDouble() < _probability)
            {
                var manager = host.GameServer;
                var gameData = manager.Resources.GameData;
                var timeoutTime = _timeout == null ? gameData.Portals[_target].Timeout : _timeout.Value;
                // an Empowered event's monster opens the dungeon's Elder form, where it has one,
                // open as long as the dungeon's own portal would be
                var target = ElderPortals.Opens(host) ? ElderPortals.For(gameData, _target) : _target;
                var entity = Entity.Resolve(manager, target);
                // beside the boss, so its loot bags don't cover the portal; on the other side when
                // that spot is a wall (a boss that chases players can die beside one)
                var (x, y) = (host.X + xAdjustment, host.Y + yAdjustment);
                if (!owner.IsPassable(x, y) && owner.IsPassable(host.X - xAdjustment, host.Y - yAdjustment))
                    (x, y) = (host.X - xAdjustment, host.Y - yAdjustment);
                entity.Move(x, y);
                if (_name != null)
                    entity.Name = _name;
                if (entity is Portal portal && _lockedHint != null)
                    portal.LockedHint = _lockedHint;
                ElderPortals.Open(owner, entity, timeoutTime);
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}
