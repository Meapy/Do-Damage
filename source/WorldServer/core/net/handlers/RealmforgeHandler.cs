using Shared;
using WorldServer.core.commands.doomed;
using WorldServer.core.worlds;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.net.handlers
{
    // The Realmforge tab of the Divine Forge's window (Realmforge.cs): action, the item to craft,
    // the inventory slot it works on and the form chosen. Answered by REALMFORGE_RESULT; the forge
    // storage's new counts come as FORGE_SHARDS.
    public class RealmforgeHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.REALMFORGE;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var action = rdr.ReadByte();
            var type = rdr.ReadUInt16();
            var slot = rdr.ReadByte();
            var form = rdr.ReadByte();
            var player = client.Player;
            if (player == null)
                return;
            var error = Realmforge.Act(player, action, type, slot, form, out var made);
            if (error == null && action != Realmforge.Reform)
                player.Quests?.Event(new Shared.quests.QuestEvent(
                    action == Realmforge.Temper ? Shared.quests.QuestEvents.Temper : Shared.quests.QuestEvents.Realmforge));
            if (error == null)
                player.RealmForgeFx(action, made, slot);
            client.SendPacket(new RealmforgeResult { Success = error == null, Action = action, Item = made, Message = error });
        }
    }
}
