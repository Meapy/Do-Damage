using System.Collections.Generic;
using Shared;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.objects;
using WorldServer.networking;

namespace WorldServer.core.net.handlers
{
    // The Pen Keeper's window (the Rust client): an act and the pet as it is after it (Player.PetPen.cs).
    // Only in the Nexus, where he stands.
    public class PetPenActHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.PET_PEN_ACT;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var action = rdr.ReadByte();
            var slot = rdr.ReadByte();
            // 15 (since 2.7.3) feeds several slots at once: `slot` of them follow, a byte each
            List<int> slots = null;
            if (action == Player.FeedManyAct)
            {
                slots = new List<int>();
                for (var i = 0; i < slot; i++)
                    slots.Add(rdr.ReadByte());
            }
            var player = client.Player;
            if (player?.World == null)
                return;
            if (action != 0 && player.World is not NexusWorld)
            {
                client.SendPacket(player.PetPenState(false, "Only the Pen Keeper in the Nexus does that."));
                return;
            }
            client.SendPacket(slots != null ? player.FeedMany(slots) : player.PetPenAct(action, slot));
        }
    }
}
