using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldServer.core.worlds
{
    // Dungeons closed to players for now, or kept for special events (admins still get in). For
    // each: the portal that leads there, the item that opens that portal (refused before it's
    // spent, not sold and not dropped), and what a player is told. Remove an entry to open its
    // dungeon again.
    public static class SealedDungeons
    {
        private static readonly (string Dungeon, string Portal, string Item, string Why)[] Sealed =
        {
            // special events only
            ("Chicken Chamber", "Oryx Chicken Chamber Portal", "Oryx Chicken Chamber Key",
                "The Chicken Chamber only opens for special events."),
            ("Christmas Oryxs Chamber", "Oryx's Christmas Portal", "Christmas Key",
                "Oryx's Christmas Chamber only opens for special events."),
            // for example:
            // ("Oryx's Elysium", "Oryx's Elysium Portal", "Doomed Cellar Incantation",
            //     "Oryx's Elysium is sealed for now: Oryx the Ascended God is being reworked."),
        };

        // Dungeons still being tested, for admins only by any way at all: /dungeon opens one
        // (DungeonCommand) and an admin may put down its portal (/spawn), but everyone else is
        // turned away at the portal, and from a /visit, /summon, /back or party join into one
        // (Player.Reconnect, World.CanEnter). Remove an entry to let players in.
        private static readonly (string Dungeon, string Why)[] AdminsOnly =
        {
            // for example (the Duat was, until 2.7.3):
            // ("The Duat", "The Duat is still being tested: only admins can go in for now."),
        };

        // why only admins may go into `dungeon` (a world's IdName), or null
        public static string WhyAdminsOnly(string dungeon) =>
            AdminsOnly.FirstOrDefault(s => string.Equals(s.Dungeon, dungeon, StringComparison.OrdinalIgnoreCase)).Why;

        public static string WhyDungeon(string dungeon) =>
            Sealed.FirstOrDefault(s => string.Equals(s.Dungeon, dungeon, StringComparison.OrdinalIgnoreCase)).Why
            ?? WhyAdminsOnly(dungeon);

        public static string WhyPortal(string portalId) =>
            Sealed.FirstOrDefault(s => string.Equals(s.Portal, portalId, StringComparison.OrdinalIgnoreCase)).Why;

        public static string WhyItem(string itemId) =>
            Sealed.FirstOrDefault(s => string.Equals(s.Item, itemId, StringComparison.OrdinalIgnoreCase)).Why;

        public static bool IsSealedItem(string itemId) => WhyItem(itemId) != null;
    }
}
