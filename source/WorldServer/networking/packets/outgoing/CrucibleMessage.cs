using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // The Crucible's climb (CrucibleWorld), to everyone in it, for the Rust client's banners, its
    // floor tracker and its sky (crucible.rs, cruciblesky.rs). Kind (below); the floor (1 to 5, 0
    // the Threshold); a cue (a phase of the fight, Shared.crucible.CrucibleCues); the champion's
    // object type; seconds (a countdown, a floor's time or the run's); and the English of what's
    // shown, for a client that doesn't know the cue.
    public sealed class CrucibleMessage : OutgoingMessage
    {
        // Lobby: the Threshold's countdown (seconds; 0 waiting for players). Ascend: the climb to
        // `floor` begins (the client's warp; players move halfway through). Floor: its champion
        // arrives. Cue: a phase begins. Cleared: the floor's champion fell (seconds: the floor's
        // time). Rest: no longer sent (the rest before an ascent, seconds left). Victory: the
        // Sovereign fell (seconds: the whole climb). Status: where the climb is, for whoever just
        // arrived (seconds: since it began). Way: the way up to `floor` is open (seconds: how far
        // along it the leader is, 0 to 100). Trials: the Duat's run (cue: the trials failed;
        // seconds: how many end it; champion: how much pets do there, in percent), shown as a
        // strike counter (older clients ignore it). Canvas: how much of Nocthul's canvas is light
        // (seconds, in percent; -1 puts the bar away) and how much unveils him (cue); older clients
        // ignore it. Deal, Hand and Votes: Mirabel's cards (logic/behaviors/Wager.cs), older clients
        // ignore them. Deal: the three on the felt (champion: four bits each, the first lowest; 0 none),
        // the marked one (cue, 1 to 3) and how long they have (seconds, in ms). Hand: what's in play
        // (champion: a byte each of up to two, the gain in its low four bits and the price in its high).
        // Votes: how many stand on each of the three (seconds, a byte each).
        public const byte Lobby = 0, Ascend = 1, Floor = 2, Cue = 3, Cleared = 4, Rest = 5, Victory = 6, Status = 7, Way = 8, Trials = 9, CanvasLit = 10, Deal = 11, Hand = 12, Votes = 13;

        public byte Kind { get; set; }
        public byte FloorNumber { get; set; }
        public byte CueId { get; set; }
        public ushort Champion { get; set; }
        public int Seconds { get; set; }
        public string Text { get; set; } = "";

        public override MessageId MessageId => MessageId.CRUCIBLE;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Kind);
            wtr.Write(FloorNumber);
            wtr.Write(CueId);
            wtr.Write(Champion);
            wtr.Write(Seconds);
            wtr.WriteUTF16(Text ?? "");
        }
    }
}
