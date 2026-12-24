using Shared;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.core.net.datas;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // What the Crucible's first five champions are heard doing. The upper five's sounds go with
    // effects of their own; these five fight with the floor and with marks that other places use too, so
    // the server says when: a ShowEffect that shows nothing (look 137), its kind in objectType. The Rust
    // client has the sounds (bosssound.rs, the same numbers: never renumber one); clients from before
    // it ignore the look. Everyone in the tower hears it, however far off on the floor they stand.
    internal static class ChampionSounds
    {
        public const int Look = 137;

        public const byte
            // Ferrogrim: his hammer down (a slam, a leap), his charge, a molten ring or wall setting
            // off, the blades grinding round, the grates rising
            Slam = 10, Charge = 11, Wall = 12, Blades = 13, Gates = 14,
            // Nerissa: the sea drawing back, the wave coming, the whirlpool turning, the water rising
            Draw = 20, Wave = 21, Whirl = 22, Flood = 23,
            // Pyrrhax: a meteor down, the floor cracking open, his leap landing, the lava let in
            Meteor = 30, Crack = 31, Quake = 32, Pour = 33,
            // Chronarch: the hours about to strike, and striking, his blink, the hands going round
            Ticking = 40, Bell = 41, Blink = 42, Hands = 43,
            // Vaelith: gold falling, her flames sweeping round
            Judgment = 50, Flame = 51;

        public static void Play(World world, int source, Position at, byte kind)
        {
            if (world == null || kind == 0)
                return;
            foreach (var p in world.Players.Values)
                p.Client?.SendPacket(new ShowEffect
                {
                    EffectType = EffectType.Relic, TargetObjectId = source, Pos1 = at, Pos2 = new Position(1, Look),
                    Color = new ARGB(0xFFFFFFFF), Duration = 1, ObjectType = kind, SourceId = source,
                });
        }
    }

    // One of those sounds as the state begins, `delayMs` in.
    internal class ChampionSound : Behavior
    {
        private readonly byte _kind;
        private readonly int _delayMs;

        public ChampionSound(byte kind, int delayMs = 0)
        {
            _kind = kind;
            _delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _delayMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not int left || left < 0)
                return;
            left -= time.ElapsedMsDelta;
            if (left <= 0)
                ChampionSounds.Play(host.World, host.Id, new Position(host.X, host.Y), _kind);
            state = left <= 0 ? -1 : left;
        }
    }
}
