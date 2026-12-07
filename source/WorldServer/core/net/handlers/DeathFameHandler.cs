using Shared;
using WorldServer.core.worlds;
using WorldServer.networking;

namespace WorldServer.core.net.handlers
{
    // The client asks what its character's death would pay now (the Records' Death fame, every
    // few seconds while it shows): answered with DeathFame (Player.SendDeathFame).
    public class DeathFameHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.DEATH_FAME;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time) => client.Player?.SendDeathFame();
    }
}
