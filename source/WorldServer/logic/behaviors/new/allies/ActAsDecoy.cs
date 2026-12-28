using System;
using System.Collections.Generic;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    public class ActAsDecoy : Behavior
    {
        // the decoy put up for each monster is its state
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null)
                return;
            var player = host.World.Players.GetValueOrDefault(host.AllyOwnerId);
            if (player == null)
                return;
            var decoy = new Decoy(player, 999999, 0, host.Position,
                0, null, 0x4972);
            decoy.Move(host.X, host.Y);
            decoy.Z = host.Z;
            host.World.EnterWorld(decoy);
            state = decoy;
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.StateStorage.TryGetValue(this, out var state) && state is Entity decoy)
                host.World?.LeaveWorld(decoy);
        }
    }
}
