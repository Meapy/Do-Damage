using System;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company's numbers and rules, with no game code in them (Tests/CompanyTests.cs
    /// holds them to it). What they're for: the adventurers play as people do, hunting, coming to
    /// events and along through dungeons, and are of use there; but what a player fights stays the
    /// player's, bosses are the players' to beat, and nobody could take them for one.
    /// </summary>
    public static class CompanyRules
    {
        public const int MostInNexus = 3;
        public const float Hands = 8;               // a monster with a player this near is the player's
        public const float FightReach = 11;         // how far off they pick a fight
        public const float EventReach = 30;         // an event's ground: no hunting there between events
        public const float HearRange = 14;
        public const float SpeakEveryS = 45;        // at most one balloon (or a line and its answer) this often in a world

        /// <summary>How many are in Realm 2, with so many players there: fewer as it fills, none in a crowd.</summary>
        public static int InRealm(int players) => players < 5 ? 5 : players < 10 ? 4 : players < 20 ? 3 : 0;

        /// <summary>How many come along into a dungeon with so many players in it; on Oryx's chain more.</summary>
        public static int InDungeon(int players, bool chain) =>
            chain ? players < 4 ? 5 : players < 8 ? 3 : players < 15 ? 2 : 0 : players < 3 ? 3 : players < 5 ? 2 : players < 7 ? 1 : 0;

        /// <summary>How many there are with /help's: one more than come along by themselves.</summary>
        public static int ForHelp(int players, bool chain) => InDungeon(players, chain) is var n && n == 0 ? 0 : n + 1;

        /// <summary>
        /// How far down they may take an ordinary monster of the realm's: one a player has hit, all the
        /// way, and it pays that player as their own kill would; one with a player by it who hasn't yet,
        /// to a quarter, and the rest is theirs; nobody's, all the way, and it pays nobody.
        /// </summary>
        public static int Floor(int maxHealth, bool hitByPlayers, float nearestPlayer) =>
            hitByPlayers || nearestPlayer > Hands ? 0 : (maxHealth + 3) / 4;

        /// <summary>How long one of them takes over a monster: a god about 45 s.</summary>
        public static float FightSeconds(int maxHealth) => Math.Clamp(12 + maxHealth / 40f, 12, 45);

        /// <summary>What a shot takes off an ordinary monster, with so long between shots.</summary>
        public static int Hit(int maxHealth, float cadence) => (int)MathF.Ceiling(maxHealth * cadence / FightSeconds(maxHealth));

        // ---- with players (Party, Band)

        public const float LostAt = 24;             // too far behind to walk: they teleport
        public const float StuckS = 5;              // no nearer for this long: the same
        public const float Leash = 15;              // no fight further than this from whoever they're with
        public const float WaitS = 20;              // in a dungeon with nobody left in it: then home

        /// <summary>How fast one keeps up (tiles a second): quicker the further behind it is.</summary>
        public static float Pace(float off) => Math.Clamp(off * 1.5f, 3f, 10);

        /// <summary>How long one of them takes over an ordinary monster in a dungeon.</summary>
        public static float DungeonSeconds(int maxHealth) => Math.Clamp(5 + maxHealth / 150f, 5, 25);

        public static int DungeonHit(int maxHealth, float cadence) => (int)MathF.Ceiling(maxHealth * cadence / DungeonSeconds(maxHealth));

        /// <summary>A dungeon's boss, or a quest monster in the realm: they never take its last quarter.</summary>
        public static int BossFloor(int maxHealth) => (int)Math.Ceiling(maxHealth / 4.0);

        private const float BossThirdInS = 100;     // all of them together have a third of it off in about so long

        public static int BossHit(int maxHealth, float cadence, int party) =>
            Math.Max(1, (int)(maxHealth / 3f * cadence / BossThirdInS / Math.Max(1, party)));

        public const float HelpReach = 9;
        public const float LowHealth = 0.35f;       // "out, now!"
        public const float WarnEveryS = 40;
        public const float HealEveryS = 4;
        public const float ShoutEveryS = 18;        // Dorrin's shout (Berserk), Bram's shield (Armored)
        public const int ShoutMs = 4000;

        /// <summary>What Oda mends every HealEveryS.</summary>
        public static int Heals(int maxHealth) => Math.Max(15, maxHealth / 20);

        // ---- the realm (RealmCompany.Plan)

        public const float CalledFrom = 45;         // a player this near an event: they teleport to them
        public const float JumpEveryS = 20;         // all together, no oftener than this
        public const float HuntTogether = 25;       // a player in the Godlands with none of them this near: there
        public const float CallEveryS = 60;         // /help in the realm
        public const float EscortS = 150;           // and they stay for so long

        public const float TravelSpeed = 5.6f;      // tiles a second, about a player's
        public const float DodgeSpeed = 4.4f;
        public const float LostAfterS = 60;         // late by this much: they give that event up
        public const float AtEvent = 11;            // from its heart: there
        public const float WithPlayers = 22;        // a player this near is at it too

        public const float LeaveAfterS = 25;        // half beaten and nobody else come: the rest is a player's
        public const float MostAtEventS = 420;
        public const float LeftForS = 900;          // and not back for so long

        private const float HalfInS = 240;          // the party has half of it off in about so long

        /// <summary>By themselves they never take an event below half its health, and with players there never its
        /// last quarter: the kill, and all it drops, is a player's.</summary>
        public static int EventFloor(int maxHealth, bool joined) => joined ? (int)Math.Ceiling(maxHealth / 4.0) : (maxHealth + 1) / 2;

        /// <summary>What one shot takes off an event's monster, with so many of them at it: twice as much with players.</summary>
        public static int EventHit(int maxHealth, float cadence, int party, bool joined) =>
            Math.Max(1, (int)(maxHealth * (joined ? 1 : 0.5f) * cadence / HalfInS / Math.Max(1, party)));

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
