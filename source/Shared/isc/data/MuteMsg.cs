using System;

namespace Shared.isc.data
{
    // An address was muted, or its mute lifted (Until null): Shared.database.Mutes
    public struct MuteMsg
    {
        public string Ip;
        public DateTime? Until;
        // for the players there: who did it, and for how many minutes (0: until it's lifted)
        public string By;
        public int Minutes;
    }
}
