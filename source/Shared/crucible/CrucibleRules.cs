using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.crucible
{
    /// The Crucible: the boss-only tower over the Arena (WorldServer CrucibleWorld, BehaviorDb.Crucible.cs,
    /// tools/build_crucible.py). Who may climb it, its floors and the phases its champions announce.
    /// No game code here, so the tests cover it (CrucibleTests).
    public static class CrucibleRules
    {
        /// The Arena round to have reached (in any season) to climb it.
        public const int UnlockRound = 50;

        /// The world's name (Dungeons.xml) and its portal's (CrucibleObjects.xml).
        public const string WorldName = "The Crucible";
        public const string PortalName = "Crucible Portal";

        /// How many may climb together.
        public const int MaxClimbers = 4;

        /// Whether an account may climb: it reached round 50 of the Arena, holds this month's
        /// Gilded Realm Pass, or is an admin's.
        public static bool Unlocked(int bestArenaRound, bool gilded, bool admin) =>
            admin || gilded || bestArenaRound >= UnlockRound;

        /// Climbs a day (UTC): one, or two with a Gilded Realm Pass. A climb counts as it begins (the
        /// lobby's countdown ends), so leaving a lobby costs nothing. An event may multiply them
        /// (ServerEvents.CrucibleClimbs).
        public static int DailyClimbs(bool gilded, int eventTimes = 1) => (gilded ? 2 : 1) * Math.Max(1, eventTimes);

        /// The UTC day a time falls on, as a number (days since 1970).
        public static int Day(DateTime utc) => (int)(utc - DateTime.UnixEpoch).TotalDays;

        /// Climbs left today, from the day the account last climbed and how many it began that day.
        /// Admins aren't limited.
        public static int ClimbsLeft(int today, int lastDay, int climbsThatDay, bool gilded, bool admin, int eventTimes = 1) =>
            admin ? int.MaxValue : Math.Max(0, DailyClimbs(gilded, eventTimes) - (lastDay == today ? climbsThatDay : 0));

        /// What a player out of climbs is told, with the time until the next UTC day.
        public static string SpentHint(bool gilded, TimeSpan untilReset, int eventTimes = 1) =>
            $"You've climbed the Crucible {Times(DailyClimbs(gilded, eventTimes))} today, all a day allows" +
            (gilded ? "" : " (a Gilded Realm Pass doubles that)") +
            $". It opens to you again in {Math.Max(0, (int)untilReset.TotalHours)}h {Math.Max(0, untilReset.Minutes)}m (00:00 UTC).";

        private static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : $"{n} times";

        /// What a locked player is told at the portal.
        public static string LockedHint(int bestArenaRound) =>
            $"The Crucible opens to those who reach round {UnlockRound} in the Arena (your best: {Math.Max(0, bestArenaRound)}), " +
            "or who hold a Gilded Realm Pass.";

        /// The tower's floors, bottom to top: (number, name, its Heart, its champion, its white bag).
        public static readonly IReadOnlyList<CrucibleFloor> Floors = new[]
        {
            new CrucibleFloor(1, "The Iron Bastion", "Bastion Heart", "Ferrogrim, the Iron Warden", "Ferrogrim's Bastion Turret"),
            new CrucibleFloor(2, "The Drowned Sanctum", "Sanctum Heart", "Nerissa, the Tidecaller", "Nerissa's Tidepearl"),
            new CrucibleFloor(3, "The Ember Foundry", "Foundry Heart", "Pyrrhax, the Forge Tyrant", "Pyrrhax's Meteor Mortar"),
            new CrucibleFloor(4, "The Clockwork Orrery", "Orrery Heart", "Chronarch, the Hour Thief", "Chronarch's Coat of Stolen Hours"),
            new CrucibleFloor(5, "The Apex", "Apex Heart", "Vaelith, the Crucible Sovereign", "Vaelith's Final Aria"),
            // the tower goes on above the Sovereign's throne: the climbers from before him
            new CrucibleFloor(6, "The Stormspire", "Stormspire Heart", "Tavrex, the Storm Warden", "Tavrex's Conductor"),
            new CrucibleFloor(7, "The Lightless Gallery", "Gallery Heart", "Nocthul, the Unlit", "Nocthul's Brush"),
            new CrucibleFloor(8, "The Wyrmcoil", "Wyrmcoil Heart", "Ouroveth, the Sky-Eater", "Ouroveth's Fang"),
            new CrucibleFloor(9, "The Gilded Table", "Table Heart", "Mirabel, the Last Wager", "Mirabel's Marked Deck"),
            new CrucibleFloor(10, "The Summit", "Summit Heart", "Caedryn, the First Climber", "The First Climber's Band"),
        };

        /// The floor from which a climb may be left with what it earned: a portal home opens there
        /// as each champion falls, and the floors a climber has cleared by then stay on the board
        /// even if they go on and fall (Standings).
        public const int ExitFloor = 5;

        /// A floor's number as the clients are told it: 10 and 11 were already the encounters
        /// outside the Crucible (CrucibleCues.IceTombFloor), so the tenth floor goes as 20
        /// (client-rs crucible.rs `step`).
        public static byte WireFloor(int floor) => (byte)(floor == 10 ? 20 : floor);

        /// Who goes on the leaderboard for a climb, and for what: `banked` holds the last floor each
        /// climber was there to clear and the seconds into the climb it fell at. Those there for the
        /// climb's last floor share its entry unless they fell after it; from ExitFloor up a floor
        /// cleared is kept whatever comes after, so one that somebody left by its portal, or fell
        /// above, has an entry too, with everyone who cleared it (those who climbed on as well).
        /// Best first.
        public static List<CrucibleStanding> Standings(IReadOnlyDictionary<string, (int Floor, int Seconds)> banked,
            int cleared, ISet<string> fallen) =>
            banked.Where(b => b.Value.Floor >= ExitFloor || b.Value.Floor > 0 && b.Value.Floor == cleared && !fallen.Contains(b.Key))
                .GroupBy(b => b.Value)
                .Select(g => new CrucibleStanding(g.Key.Floor, g.Key.Seconds,
                    (g.Key.Floor >= ExitFloor ? banked.Where(b => b.Value.Floor >= g.Key.Floor) : g)
                        .Select(b => b.Key).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList()))
                .OrderByDescending(s => s.Floor).ThenBy(s => s.Seconds)
                .ToList();

        /// The climbs that hold a place, of a board's climbs best first: each has to bring a player
        /// no better one has. So a player's (or a group's) best climb is on the board and their
        /// others don't fill it, and nobody's best climb is ever left out. The leaderboard
        /// (DbCrucibleRuns) and the Hall of Champions (ChampionSweep) both go by it.
        public static IEnumerable<T> Places<T, TKey>(IEnumerable<T> climbs, Func<T, IEnumerable<TKey>> players, IEqualityComparer<TKey> same = null)
        {
            var seen = new HashSet<TKey>(same);
            foreach (var climb in climbs)
            {
                var before = seen.Count;
                seen.UnionWith(players(climb));
                if (seen.Count > before)
                    yield return climb;
            }
        }

        /// What a climb reached, in the server's words: "floor 5 of 10", or "conquered".
        public static string Reached(int floors) =>
            floors >= Floors.Count ? "conquered" : $"floor {floors} of {Floors.Count}";

        private static readonly HashSet<string> WhiteBagIds = new HashSet<string>(Floors.Select(f => f.WhiteBag));

        /// Whether an item is one of the champions' white bags (an event may make them drop more often,
        /// ServerEvents.CrucibleWhiteChance).
        public static bool IsWhiteBag(string itemId) => itemId != null && WhiteBagIds.Contains(itemId);

        // the music of a floor's fight (web/music): each champion's own (tools/crucible/boss_sound.py);
        // the tower's between them
        public const string TowerMusic = "the_crucible";
        public static string Music(int floor) => floor switch
        {
            1 => "crucible_ferrogrim",
            2 => "crucible_nerissa",
            3 => "crucible_pyrrhax",
            4 => "crucible_chronarch",
            5 => "crucible_vaelith",
            6 => "crucible_tavrex",
            7 => "crucible_nocthul",
            8 => "crucible_ouroveth",
            9 => "crucible_mirabel",
            10 => "crucible_caedryn",
            _ => TowerMusic,
        };

        public static CrucibleFloor Floor(int number) => Floors.FirstOrDefault(f => f.Number == number);

        /// Every champion's name (the tests check each has a behaviour).
        public static IEnumerable<string> Champions => Floors.Select(f => f.Champion);
    }

    /// One entry a climb puts on the leaderboard (CrucibleRules.Standings).
    public sealed record CrucibleStanding(int Floor, int Seconds, List<string> Players);

    /// A floor of the tower: its number, its name as players read it, the invisible Heart at its
    /// centre (where its champion arrives) and the champion. It pays no fame: the champions' loot is
    /// the reward.
    public sealed class CrucibleFloor
    {
        public readonly int Number;
        public readonly string Name;
        public readonly string Heart;
        public readonly string Champion;
        public readonly string WhiteBag;

        public CrucibleFloor(int number, string name, string heart, string champion, string whiteBag)
        {
            Number = number;
            Name = name;
            Heart = heart;
            Champion = champion;
            WhiteBag = whiteBag;
        }
    }

    /// The phases the champions announce (CrucibleMessage.Cue; the Rust client names them in the
    /// player's language, crucible.rs `cue_name`). Never renumber one: clients know them by number.
    public static class CrucibleCues
    {
        public static readonly IReadOnlyDictionary<byte, string> Names = new Dictionary<byte, string>
        {
            // I. Ferrogrim
            [1] = "Hammerfall", [2] = "Lockdown", [3] = "Grinding Blades", [4] = "Iron Tempest",
            // II. Nerissa
            [5] = "Tidal Lanes", [6] = "Rising Tide", [7] = "Whirlpool", [8] = "Maelstrom",
            // III. Pyrrhax
            [9] = "Lava Veins", [10] = "Meteor Storm", [11] = "The Crucible Pours", [12] = "Molten Core",
            // IV. Chronarch
            [13] = "Hour Hands", [14] = "Midnight Chime", [15] = "Time Fracture", [16] = "Reversal",
            // V. Vaelith
            [17] = "Sovereign's Decree", [18] = "Echo of Iron", [19] = "Echo of the Tide", [20] = "Echo of the Forge",
            [21] = "Echo of the Hours", [22] = "The Crucible Breaks", [23] = "Unbound",
            // the champions' last stands (2.6.5), one each, in the order of the floors
            [24] = "Last Bastion", [25] = "Tsunami", [26] = "Molten Sea", [27] = "Zero Hour", [28] = "Final Aria",
            // the Ice Tomb's Frozen Court (2.6.9; WorldServer logic/behaviors/IceTomb.cs), shown as an
            // encounter of its own (FloorNumber IceTombFloor)
            [29] = "The Frozen Court Wakes", [30] = "Avalanche", [31] = "Glacial Bulwark", [32] = "Aurora Veil",
            [33] = "Blizzard", [34] = "Frost Fissures", [35] = "Hailstorm", [36] = "Aurora's Grace", [37] = "Reaver's Frenzy",
            [38] = "Permafrost", [39] = "Polar Night", [40] = "Shattered Lake", [41] = "The Court Mourns",
            [42] = "The Court Falls", [43] = "The Way Opens",
            // (2.6.10) Kaldrun's, Ysolde's and Hrimgar's third phases
            [44] = "Calving Glacier", [45] = "Frozen Hours", [46] = "Wolf Moon",
            // the Duat (WorldServer logic/behaviors/Duat.cs), an encounter of its own (FloorNumber
            // DuatFloor): Kheperu's boss phases, his veil falling, and each keeper's objective
            [47] = "The Veil", [48] = "The Two Lights", [49] = "Twin Spiral", [50] = "The Two Flames",
            [51] = "Djet, the Stillness", [52] = "All My Shadows", [53] = "The Many Forms", [54] = "Unbound at Last",
            [55] = "The Veil Falls", [56] = "Break the Wardstones", [57] = "Carry the Feather and the Heart",
            [58] = "Break the Mirror", [59] = "Before the Hours Run Out", [60] = "Hold the Marks",
            // (the Duat) Kheperu's third boss phase, and his finale and its last stretch
            [61] = "The Narrow Way", [62] = "Rebirth", [63] = "Dawn",
            // VI. Tavrex
            [64] = "Lightning Rods", [65] = "Blackout", [66] = "Live Wires", [67] = "Thunderhead", [68] = "Grounded",
            [69] = "Overload",
            // VII. Nocthul (75: his canvas lit, and he with it)
            [70] = "First Stroke", [71] = "The Unfinished Portrait", [72] = "Negative", [73] = "Blot", [74] = "Lights Out",
            [75] = "Unveiled",
            // VIII. Ouroveth (81: his coil broken, 82: his heart stopped)
            [76] = "Sky-Eater", [77] = "Constrict", [78] = "Swallowed", [79] = "Thrash", [80] = "Ouroboros",
            [81] = "Coil Broken", [82] = "Heart Stopped",
            // IX. Mirabel (87: her marked card called, 88: her wheel beaten)
            [83] = "Opening Bets", [84] = "The Wheel", [85] = "High Stakes", [86] = "All In",
            [87] = "Bluff Called", [88] = "House Broken",
            // X. Caedryn (94: the first of his crafts to hit nobody)
            [89] = "The Duel", [90] = "Five Relics", [91] = "The Tower Remembers", [92] = "The Last Ascent", [93] = "The Crown",
            [94] = "Off Balance",
            // the Elder Ice Tomb's Court (2.7.10), an encounter of its own (FloorNumber ElderIceTombFloor)
            [95] = "Avalanche Siege", [96] = "Stolen Dawn", [97] = "The Great Hunt", [98] = "The Long Night",
        };

        /// The "floor" an Ice Tomb banner carries: clients from 2.6.9 show floors from 10 on as
        /// encounters outside the Crucible (no climb tracker, their own title and colour).
        public const byte IceTombFloor = 10;
        public const byte CourtWakes = 29, WayOpens = 43, CourtFalls = 42, CourtMourns = 41;

        /// The "floor" the Duat's banners carry (clients from 2.7.2 on).
        public const byte DuatFloor = 11;
        public const byte VeilFalls = 55;

        /// The "floor" the Elder Ice Tomb's banners carry (clients from 2.7.10 on).
        public const byte ElderIceTombFloor = 12;
        public const byte AvalancheSiege = 95, StolenDawn = 96, GreatHunt = 97, LongNight = 98;

        public static string Name(byte cue) => Names.TryGetValue(cue, out var n) ? n : "";
    }
}
