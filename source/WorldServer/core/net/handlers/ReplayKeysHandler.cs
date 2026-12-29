using Shared;
using WorldServer.core.replay;
using WorldServer.core.worlds;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.net.handlers
{
    // The keys a player holds, for their death replay (core/replay/ReplayRecorder.cs): 255, once in
    // each world, offers them, and a world that keeps death replays answers (ReplayKeysWanted);
    // after that each change of what's held (ReplayRecorder.Key* bits).
    public class ReplayKeysHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.REPLAY_KEYS;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var keys = rdr.ReadByte();
            var player = client.Player;
            if (player?.World == null)
                return;
            player.KeysTold(keys);
            if (keys == 255)
            {
                if (ReplayRecorder.Records(player.World))
                    client.SendPacket(new ReplayKeysWanted());
                return;
            }
            player.Replay.Keys(keys);
        }
    }
}
