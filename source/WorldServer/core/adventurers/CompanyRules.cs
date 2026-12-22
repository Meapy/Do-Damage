using System;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company's numbers and rules, with no game code in them (Tests/CompanyTests.cs
    /// holds them to it). What they're for: the adventurers make the Nexus and Realm 2 feel lived in,
    /// and never compete with a player, get in the way or pass for one.
    /// </summary>
    public static class CompanyRules
    {
        public const int MostInNexus = 3;
        public const float NearPlayers = 45;        // tiles: further from everyone than this only their clocks run
        public const float Hands = 8;               // a monster with a player this near is the player's
        public const float FightReach = 11;         // how far off they pick a fight
        public const float EventReach = 30;         // an event's ground: no strolling there between events
        public const float HearRange = 14;
        public const float SpeakEveryS = 45;        // at most one balloon (or a line and its answer) this often in a world

        /// <summary>How many are in Realm 2, with so many players there: fewer as it fills, none in a crowd.</summary>
        public static int InRealm(int players) => players < 5 ? 5 : players < 10 ? 3 : players < 20 ? 2 : 0;

        /// <summary>
        /// Whether they may pick, or go on with, a fight with a monster: an ordinary one of the
        /// realm's, that no player has hit nor stands by.
        /// </summary>
        /// <param name="kept">it belongs to an event, a camp or a land's quest, or can't be hurt</param>
        public static bool MayFight(bool kept, int maxHealth, int damageByPlayers, float nearestPlayer) =>
            !kept && maxHealth > 0 && damageByPlayers <= 0 && nearestPlayer > Hands;

        /// <summary>How long one of them takes over a monster: a god about 45 s.</summary>
        public static float FightSeconds(int maxHealth) => Math.Clamp(12 + maxHealth / 40f, 12, 45);

        /// <summary>What a shot takes off an ordinary monster, with so long between shots.</summary>
        public static int Hit(int maxHealth, float cadence) => (int)MathF.Ceiling(maxHealth * cadence / FightSeconds(maxHealth));

        // ---- events (RealmCompany.Plan)

        public const float TravelSpeed = 4.2f;      // tiles a second, all together
        public const float DodgeSpeed = 3.4f;
        public const float LostAfterS = 60;         // late by this much: they give that event up
        public const float AtEvent = 11;            // from its heart: there
        public const float WithPlayers = 22;        // a player this near is at it too

        // where the players are (RealmCompany.Join)
        public const float Met = 13;                // one of them this near is on a player's screen
        public const float JoinAfterS = 8;          // unseen for so long, they go to the event a player is at
        public const float MeetFirstS = 25;         // or by a player, after the realm was empty
        public const float MeetAgainS = 120;        // and again
        public const float VisitS = 40;

        /// <summary>How long they're on the way, out of sight: with players there it's cut short, or a far event
        /// would be over before they came.</summary>
        public static float WalkSeconds(float tiles, bool players) => players ? Math.Min(tiles / TravelSpeed, 15) : tiles / TravelSpeed;

        public const float LeaveAfterS = 25;        // half beaten and nobody else come: the rest is a player's
        public const float MostAtEventS = 420;
        public const float LeftForS = 900;          // and not back for so long

        private const float HalfInS = 240;          // the party has half of it off in about so long

        /// <summary>They never take an event below half its health: the kill, and all it drops, is a player's.</summary>
        public static int EventFloor(int maxHealth) => (maxHealth + 1) / 2;

        /// <summary>What one shot takes off an event's monster, with so many of them at it.</summary>
        public static int EventHit(int maxHealth, float cadence, int party) =>
            Math.Max(1, (int)(maxHealth * 0.5f * cadence / HalfInS / Math.Max(1, party)));

        // ---- the realm's bar (RealmManager.Company.cs)

        /// <summary>The most their kills come to in a realm: one event's worth (RealmManager.EventWorth), inside
        /// the five events that everything but events may fill.</summary>
        public const int MostKills = 200;

        /// <summary>Whether another kill of theirs counts: never the push that closes a realm, which is a
        /// player's to give.</summary>
        public static bool KillCounts(int kills, double progressWithIt, int needed) =>
            kills < MostKills && progressWithIt < needed;

        public const long EmptyForMs = 10 * 60000;      // nobody in the realm, nor in a dungeon off it, for this long
        public const long EventEveryMs = 12 * 60000;    // then they beat one of its events this often
        public const int MostEventsHelped = 3;          // of a realm players have helped with

        /// <summary>
        /// Whether they may beat one of an empty realm's events. A realm that players have helped with
        /// keeps its last events, and its close, for them; one nobody has touched they may finish.
        /// </summary>
        public static bool MayTakeEvent(int players, long emptyFor, long sinceLast, int taken, bool helped, double progress, int needed) =>
            players == 0 && emptyFor >= EmptyForMs && sinceLast >= EventEveryMs
            && (!helped || taken < MostEventsHelped && progress + 1 < needed);
    }
}
