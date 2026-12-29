using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldServer.core.worlds.impl
{
    // Season 3 of the Arena's pickups (docs/plans/arena-season-3.md, "Pickups"): relics that appear on the
    // floor during fights, each a timed power for whoever walks onto it first. The rules are here;
    // DoomedBattleArena.Pickups.cs puts them down and hands them out, Player.ArenaPowers.cs runs
    // the powers. The Rust client words their names and hints itself (arenapowers.rs, by number):
    // change both together.
    public enum ArenaPower : byte
    {
        None = 0,
        // common: they stack with each other and with a major one
        EmberHeart = 1,
        Stormcaller = 2,
        Quicksilver = 3,
        VampiricFang = 4,
        FrostCrown = 5,
        // rare
        TitansBlood = 6,
        PhantomVeil = 7,
        MirrorShard = 8,
        Overcharge = 9,
        GoldenIdol = 10,
        // cursed
        GamblersSkull = 11,
        // legendary
        AegisAltar = 12,
        ChronoHourglass = 13,
        Starfall = 14,
    }

    public enum PickupRarity : byte { Common, Rare, Cursed, Legendary }

    public static class ArenaPickups
    {
        public static readonly ArenaPower[] All = Enum.GetValues<ArenaPower>().Where(p => p != ArenaPower.None).ToArray();

        // the first pickup comes this long into a fight, then one every EveryMinMs to EveryMaxMs
        public const int FirstMs = 8000, EveryMinMs = 20000, EveryMaxMs = 30000;
        // a pickup on the floor fades after LastsMs (blinking through its last BlinkMs, the client's)
        public const int LastsMs = 20000, BlinkMs = 5000;
        // taken by a player within TakeRadius; put down at least KeepAway from every player, and
        // never on the dais (DaisClear of the middle)
        public const float TakeRadius = 0.8f, KeepAway = 6, DaisClear = 6.5f;
        // a boss drops one OneIn of the time, an elite (rare, epic) monster one EliteOneIn
        public const int BossOneIn = 4, EliteOneIn = 15;

        public static int MaxOnFloor(int players) => 2 + Math.Max(0, players) / 2;

        public static PickupRarity Rarity(ArenaPower p) => p switch
        {
            ArenaPower.TitansBlood or ArenaPower.PhantomVeil or ArenaPower.MirrorShard
                or ArenaPower.Overcharge or ArenaPower.GoldenIdol => PickupRarity.Rare,
            ArenaPower.GamblersSkull => PickupRarity.Cursed,
            ArenaPower.AegisAltar or ArenaPower.ChronoHourglass or ArenaPower.Starfall => PickupRarity.Legendary,
            _ => PickupRarity.Common,
        };

        // only one major power at a time (rare, cursed, legendary): taking another ends it
        public static bool Major(ArenaPower p) => Rarity(p) != PickupRarity.Common;

        // how long it lasts, ms
        public static int Ms(ArenaPower p) => p switch
        {
            ArenaPower.Quicksilver => 10000,
            ArenaPower.PhantomVeil => 6000,
            ArenaPower.MirrorShard => 15000,
            ArenaPower.Overcharge => 10000,
            ArenaPower.GoldenIdol => 20000,
            ArenaPower.GamblersSkull => 15000,
            ArenaPower.AegisAltar => 10000,
            ArenaPower.ChronoHourglass => 8000,
            ArenaPower.Starfall => 10000,
            _ => 12000,
        };

        public static string Title(ArenaPower p) => p switch
        {
            ArenaPower.EmberHeart => "Ember Heart",
            ArenaPower.Stormcaller => "Stormcaller",
            ArenaPower.Quicksilver => "Quicksilver",
            ArenaPower.VampiricFang => "Vampiric Fang",
            ArenaPower.FrostCrown => "Frost Crown",
            ArenaPower.TitansBlood => "Titan's Blood",
            ArenaPower.PhantomVeil => "Phantom Veil",
            ArenaPower.MirrorShard => "Mirror Shard",
            ArenaPower.Overcharge => "Overcharge",
            ArenaPower.GoldenIdol => "Golden Idol",
            ArenaPower.GamblersSkull => "Gambler's Skull",
            ArenaPower.AegisAltar => "Aegis Altar",
            ArenaPower.ChronoHourglass => "Chrono Hourglass",
            ArenaPower.Starfall => "Starfall",
            _ => "",
        };

        // what it does, for the chat line (the Rust client words its own)
        public static string Hint(ArenaPower p) => p switch
        {
            ArenaPower.EmberHeart => "Berserk, and a trail of fire behind you.",
            ArenaPower.Stormcaller => "Every fourth hit calls down chain lightning.",
            ArenaPower.Quicksilver => "Swift, and nothing slows or holds you.",
            ArenaPower.VampiricFang => "Your shots heal you for some of their damage.",
            ArenaPower.FrostCrown => "Your shots slow what they hit.",
            ArenaPower.TitansBlood => "You grow huge and Armored, and knock monsters back.",
            ArenaPower.PhantomVeil => "Monsters lose you; your next hit after deals triple.",
            ArenaPower.MirrorShard => "A ghost of you fights at your side.",
            ArenaPower.Overcharge => "Your ability is ready at once and costs no mana.",
            ArenaPower.GoldenIdol => "Double fame from kills, and full loot.",
            ArenaPower.GamblersSkull => "You deal double damage, and take double damage.",
            ArenaPower.AegisAltar => "A dome where you stand: all inside take half damage.",
            ArenaPower.ChronoHourglass => "Every monster in the ring is slowed.",
            ArenaPower.Starfall => "Meteors fall on the monsters round you.",
            _ => "",
        };

        // its colour, for its glow, its aura and its beam (the client's are the same)
        public static uint Color(ArenaPower p) => p switch
        {
            ArenaPower.EmberHeart => 0xFFFF6A2A,
            ArenaPower.Stormcaller => 0xFF8AC8FF,
            ArenaPower.Quicksilver => 0xFFE0E8F0,
            ArenaPower.VampiricFang => 0xFFD0204A,
            ArenaPower.FrostCrown => 0xFF8AEAFF,
            ArenaPower.TitansBlood => 0xFFE04040,
            ArenaPower.PhantomVeil => 0xFFB090FF,
            ArenaPower.MirrorShard => 0xFFC070FF,
            ArenaPower.Overcharge => 0xFF4AA0FF,
            ArenaPower.GoldenIdol => 0xFFFFD040,
            ArenaPower.GamblersSkull => 0xFFFF3030,
            ArenaPower.AegisAltar => 0xFFFFE8A0,
            ArenaPower.ChronoHourglass => 0xFF4AF0FF,
            ArenaPower.Starfall => 0xFFFFB050,
            _ => 0xFFFFFFFF,
        };

        // the pickup's object (CustomObjects.xml, its sprite drawn by tools/draw_arena_pickups.py)
        public static string ObjectId(ArenaPower p) => "Arena Pickup " + Title(p);

        public static ArenaPower? Parse(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;
            var key = Key(name);
            foreach (var p in All)
                if (Key(Title(p)) == key || Key(p.ToString()) == key || key.Length >= 4 && Key(Title(p)).StartsWith(key))
                    return p;
            return null;
        }

        private static string Key(string s) => new string(s.Where(char.IsLetter).ToArray()).ToLowerInvariant();

        // each stage leans to the powers that suit it: three times as likely there
        public static ArenaPower Leans(ArenaStage s) => s switch
        {
            ArenaStage.MoltenCross or ArenaStage.LavaRivers or ArenaStage.EmberSteps or ArenaStage.SerpentCoil => ArenaPower.EmberHeart,
            ArenaStage.TidalRing or ArenaStage.Frostglass or ArenaStage.Marsh or ArenaStage.GlacierMaze => ArenaPower.FrostCrown,
            ArenaStage.ShatteredIsles or ArenaStage.ShatteredCrown or ArenaStage.Archipelago or ArenaStage.Needle => ArenaPower.Quicksilver,
            ArenaStage.Orbits or ArenaStage.Galaxy or ArenaStage.NarrowHalo or ArenaStage.BrokenRim => ArenaPower.Stormcaller,
            ArenaStage.Colonnade or ArenaStage.Courtyard or ArenaStage.Bloom or ArenaStage.TwinMoons or ArenaStage.Crossroads => ArenaPower.VampiricFang,
            _ => ArenaPower.None,
        };

        // how likely each rarity is at a wave, out of 100: common only before wave 11; rare from
        // 11; cursed and legendary from 21; the better ones more likely the further the run goes
        public static (int Common, int Rare, int Cursed, int Legendary) Weights(int wave)
        {
            if (wave < 11)
                return (100, 0, 0, 0);
            if (wave < 21)
                return (80, 20, 0, 0);
            var past = Math.Min(6, (wave - 21) / 10);
            return (60 - 5 * past, 25 + 2 * past, 8, 7 + 3 * past);
        }

        public static ArenaPower Pick(int wave, ArenaStage stage, Random rng, PickupRarity? only = null)
        {
            var rarity = only ?? RollRarity(Weights(wave), rng);
            var pool = All.Where(p => Rarity(p) == rarity).ToArray();
            var lean = Leans(stage);
            var weights = pool.Select(p => p == lean ? 3 : 1).ToArray();
            var roll = rng.Next(weights.Sum());
            for (var i = 0; i < pool.Length; i++)
            {
                if (roll < weights[i])
                    return pool[i];
                roll -= weights[i];
            }
            return pool[^1];
        }

        private static PickupRarity RollRarity((int Common, int Rare, int Cursed, int Legendary) w, Random rng)
        {
            var roll = rng.Next(w.Common + w.Rare + w.Cursed + w.Legendary);
            if ((roll -= w.Common) < 0)
                return PickupRarity.Common;
            if ((roll -= w.Rare) < 0)
                return PickupRarity.Rare;
            if ((roll -= w.Cursed) < 0)
                return PickupRarity.Cursed;
            return PickupRarity.Legendary;
        }

        // the wait before the next pickup in a fight
        public static int NextGapMs(Random rng) => rng.Next(EveryMinMs, EveryMaxMs + 1);

        // the Overflow twist: one every 8 s, and room for two more on the floor
        public const int OverflowGapMs = 8000;
        public const int OverflowMore = 2;
        // the Drought twist: the wave's fame pot, half again
        public const double DroughtFame = 1.5;

        // ground a pickup may lie on: walkable, not hurting, not slowing or sinking, not ice
        public static bool GoodGround(Shared.resources.TileDesc t) =>
            t != null && !t.NoWalk && !t.Damaging && !t.Sink && !t.Sinking && (t.Speed <= 0 || t.Speed >= 1)
            && t.ObjectId != null && !t.ObjectId.Contains("Ice") && t.ObjectId != "Empty";
    }
}
