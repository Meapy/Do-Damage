namespace Shared.champions
{
    // Where a player's chat name colour and glow come from, as chosen in the client's Customize
    // window (QuestTracker's COLOR and GLOW claims), kept on the account (DbAccount.NameFrom,
    // GlowFrom). A choice whose source the player no longer has (a Hall of Champions place lost)
    // falls back to the usual order, and comes back with the place.
    public static class LookChoice
    {
        // the name colour: Auto is the Hall of Champions' (Achievements board) while the place is
        // held, else the one chosen (an achievement rank's colour, /namecolor); Chosen always
        // that one
        public const int NameAuto = 0, NameChosen = 1;

        // the glow: Auto is the player's own (/glow), then a champion's (Stars board), then the
        // Arena's (the #1 solo or group run of a past Arena season, ArenaFirsts: the newest
        // season's colour they hold), then a legend's (a character on the Legends, the dead's
        // board); or one of them; or none. The Arena's are one a season: 5 Season 1's hot pink,
        // 6 Season 2's, and so on (GlowArenaOf).
        public const int GlowAuto = 0, GlowChampion = 1, GlowLegend = 2, GlowOwn = 3, GlowNone = 4, GlowArena = 5;

        public const int LegendGlow = 0xFF0000;
        // Season 1's hot pink
        public static readonly int ArenaGlow = Shared.database.leaderboard.ArenaFirsts.Glow(1);

        // an Arena season's glow source, and the season a source is (0: not the Arena's)
        public static int GlowArenaOf(int season) => GlowArena - 1 + season;
        public static int ArenaSeasonOf(int from) => from >= GlowArena ? from - GlowArena + 1 : 0;

        public static int NameColor(int from, int champion, int chosen) =>
            from != NameChosen && champion != 0 ? champion : chosen;

        // `arena`: the ended Arena seasons the player came first in
        public static int Glow(int from, int own, int champion, bool legend, int[] arena = null)
        {
            arena ??= System.Array.Empty<int>();
            switch (from)
            {
                case GlowNone: return 0;
                case GlowChampion when champion != 0: return champion;
                case GlowLegend when legend: return LegendGlow;
                case GlowOwn when own != 0: return own;
            }
            var season = ArenaSeasonOf(from);
            if (season != 0 && System.Array.IndexOf(arena, season) >= 0)
                return Shared.database.leaderboard.ArenaFirsts.Glow(season);
            var newest = 0;
            foreach (var s in arena)
                newest = System.Math.Max(newest, s);
            return own != 0 ? own : champion != 0 ? champion
                : newest != 0 ? Shared.database.leaderboard.ArenaFirsts.Glow(newest)
                : legend ? LegendGlow : 0;
        }

        // "auto", "champion", "legend", "own", "none", "arena" (Season 1's), "arena2", "arena3"...:
        // the GLOW claim's id; -1 if none of them
        public static int GlowNamed(string name) => name switch
        {
            "auto" => GlowAuto,
            "champion" => GlowChampion,
            "legend" => GlowLegend,
            "own" => GlowOwn,
            "none" => GlowNone,
            "arena" => GlowArena,
            _ when name != null && name.StartsWith("arena") && int.TryParse(name.Substring(5), out var n) && n >= 1 && n <= 99 => GlowArenaOf(n),
            _ => -1,
        };
    }
}
