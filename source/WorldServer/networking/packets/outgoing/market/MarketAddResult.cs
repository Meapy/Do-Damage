using Shared;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.networking.packets.outgoing.market
{
    public class MarketAddResult : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.MARKET_ADD_RESULT;

        public const int SLOT_IS_NULL = 1;

        public int Code;
        public string Description;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Code);
            wtr.WriteUTF16(Description);
        }
    }
}
