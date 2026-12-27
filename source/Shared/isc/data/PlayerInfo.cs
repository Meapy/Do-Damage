namespace Shared.isc.data
{
    public class PlayerInfo
    {
        public int AccountId;
        public int GuildId;
        public bool Hidden;
        public string Name;
        public int WorldInstance;
        public string WorldName;
        // the world's name as players see it (/swho on the other servers); null from older servers
        public string WorldDisplay;
        // the character they're playing, and since when they've been in the game (PlaySession, Unix
        // seconds): for the staff dashboard; 0 while they're coming in, and from older servers
        public ushort Class;
        public int Level;
        public long Since;
    }
}
