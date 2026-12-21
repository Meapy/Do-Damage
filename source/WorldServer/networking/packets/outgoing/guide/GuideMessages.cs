using System;
using Shared;

namespace WorldServer.networking.packets.outgoing.guide
{
    // A new player's guide says a line (core/adventurers/Guides.cs), over its head: the line's id in
    // quests.json's guideLines, for the client's own words in its language, the number that goes in
    // it, and the English for a line it doesn't know. Only to a client that has said it knows these.
    public class GuideLineMessage : OutgoingMessage
    {
        public int ObjectId;
        public string Line;
        public int N;
        public string Text;

        public override MessageId MessageId => MessageId.GUIDE_LINE;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.WriteUTF16(Line);
            wtr.Write(N);
            wtr.WriteUTF16(Text);
        }
    }

    // Which of the Company is guiding the player now (Company.Names' place; 255: nobody) and where,
    // whether there's something to talk to it for, whether the player sent the guides away, and
    // whether the Company is about at all.
    public class GuideStateMessage : OutgoingMessage
    {
        public byte Who;
        public int ObjectId;
        public float X, Y;
        public bool News, Off, On;

        public override MessageId MessageId => MessageId.GUIDE_STATE;

        public bool Same(GuideStateMessage o) => Who == o.Who && ObjectId == o.ObjectId && News == o.News && Off == o.Off && On == o.On;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Who);
            wtr.Write(ObjectId);
            wtr.Write(X);
            wtr.Write(Y);
            wtr.Write(News);
            wtr.Write(Off);
            wtr.Write(On);
        }
    }
}
