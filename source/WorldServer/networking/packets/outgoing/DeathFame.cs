using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // What the character's death would pay now (the Records' Death fame, FameStats.Expected): its
    // fame, the total, and every bonus with what it would add and whether it's met; the answer to
    // the client's DEATH_FAME.
    public class DeathFame : OutgoingMessage
    {
        public int BaseFame { get; set; }
        public int Total { get; set; }
        public FameBonusLine[] Lines { get; set; }

        public override MessageId MessageId => MessageId.DEATH_FAME;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(BaseFame);
            wtr.Write(Total);
            wtr.Write((byte)Lines.Length);
            foreach (var line in Lines)
            {
                wtr.WriteUTF16(line.Name ?? "");
                wtr.WriteUTF16(line.Description ?? "");
                wtr.Write(line.Amount);
                wtr.Write(line.Met);
            }
        }
    }
}
