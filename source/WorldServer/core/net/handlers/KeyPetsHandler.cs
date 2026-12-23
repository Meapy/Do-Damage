using Shared;
using WorldServer.core.keypets;
using WorldServer.core.worlds;
using WorldServer.networking;

namespace WorldServer.core.net.handlers
{
    // The Key & Pet Storage's window (the Rust client): an act (KeyPetStorage.Act*), the item it's
    // about, an inventory slot, a copy's place or a half of the storage, and the price seen.
    public class KeyPetsHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.KEY_PETS_ACT;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var action = rdr.ReadByte();
            var item = rdr.ReadUInt16();
            var at = rdr.ReadUInt16();
            var price = rdr.ReadInt32();
            if (client.Player?.World != null)
                client.SendPacket(KeyPetStorage.Act(client.Player, action, item, at, price));
        }
    }
}
