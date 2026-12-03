using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // The answer to REALMFORGE (Realmforge.cs): whether it worked, which action, the item it made or
    // changed, and what went wrong.
    public class RealmforgeResult : OutgoingMessage
    {
        public bool Success { get; set; }
        public byte Action { get; set; }
        public ushort Item { get; set; }
        public string Message { get; set; }

        public override MessageId MessageId => MessageId.REALMFORGE_RESULT;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Success);
            wtr.Write(Action);
            wtr.Write(Item);
            wtr.WriteUTF16(Message ?? "");
        }
    }
}
