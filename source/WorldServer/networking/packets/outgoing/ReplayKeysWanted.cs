using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // This world keeps death replays: the client may say which keys it holds (REPLAY_KEYS), the
    // answer to its offer (ReplayKeysHandler). No body.
    public class ReplayKeysWanted : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.REPLAY_KEYS;

        public override void Write(NetworkWriter wtr)
        {
        }
    }
}
