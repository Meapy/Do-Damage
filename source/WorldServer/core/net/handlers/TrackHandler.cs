using Shared;
using WorldServer.core.worlds;
using WorldServer.core.worlds.realm2;
using WorldServer.networking;

namespace WorldServer.core.net.handlers
{
    // The Track window (TRACK): the list of what there is to track (0), something to track from now on
    // (1), or no more (2). Any of them says the client knows the messages that answer.
    public class TrackHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.TRACK;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var act = rdr.ReadByte();
            var kind = (TrackKind)rdr.ReadByte();
            var id = rdr.ReadUInt16();
            var player = client.Player;
            if (player?.World == null)
                return;
            player.WantsTrack = true;
            switch (act)
            {
                case 0:
                    player.SendTrackList();
                    break;
                case 1:
                    player.StartTrack(kind, id);
                    break;
                case 2:
                    player.StopTrack();
                    break;
            }
        }
    }
}
