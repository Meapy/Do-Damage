using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // The Key & Pet Storage's answer (core/keypets/KeyPetStorage.cs): whether the last act worked and
    // what to say about it (empty for a plain ask); for keys and then for pets, how many of each it
    // holds and what one more costs in fame and in gold; then every copy kept, its item and its data
    // as JSON (empty for a plain one), an item's copies together and in the order they're taken by.
    public class KeyPets : OutgoingMessage
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = "";
        public (int Holds, int Fame, int Gold) Keys { get; set; }
        public (int Holds, int Fame, int Gold) Pets { get; set; }
        public (ushort Item, string Data)[] Items { get; set; }

        public override MessageId MessageId => MessageId.KEY_PETS;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Ok);
            wtr.WriteUTF16(Message);
            foreach (var (holds, fame, gold) in new[] { Keys, Pets })
            {
                wtr.Write(holds);
                wtr.Write(fame);
                wtr.Write(gold);
            }
            wtr.Write((short)Items.Length);
            foreach (var (item, data) in Items)
            {
                wtr.Write(item);
                wtr.WriteUTF16(data);
            }
        }
    }
}
