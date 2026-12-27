using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.pass
{
    // How an account's pass stands in the season running now, to be looked at (the staff dashboard):
    // worked out on a copy, so nothing is paid or changed. A pass last played in an earlier season
    // starts afresh here, as it will when its player next comes in.
    public sealed class PassStanding
    {
        public Season Season;
        // of Tiers; the XP into the next one (past the last: towards a cache), of XpForTier
        public int Tier, Tiers, Xp, XpIntoTier, XpForTier;
        public bool Gilded;
        // tiers with something to claim, and Wayfarer's Caches to open
        public int TiersReady, CachesReady;
        // the seasons whose pass was Gilded, by name, the one running now included
        public List<string> GildedSeasons = new List<string>();

        // null when no season is running
        public static PassStanding Of(PassData data, string json, DateTime now, int givenTiers = 0, int givenXp = 0)
        {
            var book = new PassBook(data, PassState.FromJson(json));
            book.Refresh(now, new Random(0));
            if (!book.Active)
                return null;
            book.Give(givenTiers, givenXp);
            return new PassStanding
            {
                Season = book.Season,
                Tier = book.Tier,
                Tiers = data.Tiers,
                Xp = book.State.Xp,
                XpIntoTier = book.XpIntoTier,
                XpForTier = book.XpForTier,
                Gilded = book.State.Gilded,
                TiersReady = book.ReadyCount - book.CachesReady,
                CachesReady = book.CachesReady,
                GildedSeasons = book.State.GildedSeasons.Select(key => data.NameOf(key) ?? key).ToList()
            };
        }
    }
}
