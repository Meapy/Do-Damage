using StackExchange.Redis;
using System.Collections.Generic;
using System.Linq;

namespace Shared.database.leaderboard
{
    /// The players who came first in an ended Arena season: everyone in its #1 solo run and its
    /// #1 group run. They may glow in that season's colour (Glow; LookChoice.GlowArenaOf), for
    /// good: Season 1's hot pink, Season 2's ghostly cyan and so on. Every season but the current
    /// one has ended, so its names are read once per world server and kept; a run keeps names, not
    /// accounts, so an account renamed since finds its place again only under the name it ran with.
    public static class ArenaFirsts
    {
        /// The seasons whose #1s glow: every one but the season being played.
        public static IEnumerable<ArenaSeason> Ended => ArenaSeasons.All.Where(s => s != ArenaSeasons.Current);

        /// Each season's glow, kept as the seasons end (a test checks every ended season has one).
        public static int Glow(int season) => season switch
        {
            1 => 0xFF69B4, // hot pink
            2 => 0x40F0FF, // ghostly cyan, the Fallen risen
            3 => 0x9D6BFF, // twilight violet, the ring in the sky
            _ => 0,
        };

        /// Its colour's name, for the server's messages.
        public static string GlowName(int season) => season switch
        {
            1 => "hot pink",
            2 => "ghostly cyan",
            3 => "twilight violet",
            _ => "colour",
        };

        private static readonly object _lock = new object();
        private static Dictionary<int, HashSet<int>> _accounts;

        /// The names in a season's #1 solo and #1 group run.
        public static List<string> Names(IDatabase db, int season)
        {
            var s = ArenaSeasons.Get(season);
            if (s == null)
                return new List<string>();
            return new[] { true, false }.SelectMany(solo => DbArenaRuns.Top(db, s, 1, solo))
                .SelectMany(r => r.Players)
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// The ended seasons the account came first in, oldest first (reads Redis the first time).
        public static int[] Held(Database db, int accountId)
        {
            lock (_lock)
            {
                _accounts ??= Ended.ToDictionary(s => s.Number,
                    s => Names(db.Conn, s.Number).Select(db.ResolveId).Where(id => id != 0).ToHashSet());
                return _accounts.Where(e => e.Value.Contains(accountId)).Select(e => e.Key).OrderBy(n => n).ToArray();
            }
        }
    }
}
