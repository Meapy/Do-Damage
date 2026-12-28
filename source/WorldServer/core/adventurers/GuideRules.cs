using System;
using System.Collections.Generic;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The numbers and rules of the guides who take a new player through their First Steps
    /// (Guides.cs), with no game code in them (Tests/CompanyTests.cs holds them to it). Their help is
    /// the new player's alone: only they see it, and it never touches what another player fights.
    /// </summary>
    public static class GuideRules
    {
        /// <summary>Where the player is, as far as their guide cares.</summary>
        public enum Place { Nexus, Vault, Realm, Sprites, Elder, Elsewhere }

        private const int Bram = Company.Bram, Tilly = Company.Tilly, Fenn = Company.Fenn, Oda = Company.Oda, Pip = Company.Pip,
            Dorrin = Company.Dorrin, Kestrel = Company.Kestrel, Morrow = Company.Morrow;
        private static readonly int[] None = Array.Empty<int>();

        /// <summary>
        /// Who is with the player at a step in a place, whoever speaks first. Nobody follows into
        /// other people's dungeons, but Oda, to say how to leave one.
        /// </summary>
        /// <param name="grown">at the level the later steps ask for</param>
        /// <param name="raised">Limon is rising or up again, and the whole Company with the player</param>
        public static int[] With(string step, Place place, bool grown, bool raised)
        {
            // a new character after a death: up to level 20 again first
            if (!grown && step is ("gods" or "sprite" or "elder" or "raise"))
                return place switch { Place.Nexus => new[] { step == "gods" ? Bram : Morrow }, Place.Realm => new[] { Kestrel }, _ => None };
            return (step, place) switch
            {
                ("gear", Place.Nexus) => new[] { Tilly },
                ("level10", Place.Nexus) => new[] { Tilly },
                ("level20", Place.Nexus) => new[] { Bram },
                ("level10" or "level20", Place.Realm) => new[] { Kestrel },
                ("nexus", Place.Realm or Place.Elsewhere) => new[] { Oda },
                ("vault", Place.Nexus or Place.Vault) => new[] { Pip },
                ("gods", Place.Nexus or Place.Realm) => new[] { Fenn },
                ("sprite", Place.Nexus or Place.Realm or Place.Sprites) => new[] { Dorrin },
                ("elder", Place.Nexus or Place.Realm or Place.Sprites) => new[] { Morrow },
                ("elder", Place.Elder) => new[] { Morrow, Oda },
                ("raise", Place.Nexus or Place.Realm or Place.Sprites) => new[] { Morrow },
                ("raise", Place.Elder) => raised ? new[] { Morrow, Oda, Tilly, Bram, Fenn, Pip, Dorrin, Kestrel } : new[] { Morrow, Oda },
                ("lantern", Place.Nexus) => new[] { Tilly, Morrow, Oda, Bram, Fenn, Pip, Dorrin, Kestrel },
                _ => None,
            };
        }

        // ---- walking

        public const float Beside = 3;          // how near they keep
        public const float WaitsAt = 8;         // leading: stops for a player further behind than this
        public const float ComesBackAt = 16;    // and comes back for one further than this
        public const float LostAt = 24;         // too far to walk: beside the player again
        public const float StuckS = 5;          // no nearer for this long: the same

        public enum Walk { On, Wait, Back }

        /// <summary>What a guide leading the way does with the player so far off.</summary>
        public static Walk Lead(float playerOff) =>
            playerOff > ComesBackAt ? Walk.Back : playerOff > WaitsAt ? Walk.Wait : Walk.On;

        /// <summary>How fast one keeps up (tiles a second): quicker the further behind it is.</summary>
        public static float Pace(float off) => Math.Clamp(off * 1.6f, 2.2f, 11);

        // ---- talking

        /// <summary>
        /// Whether to remind the player what to do: a minute after the step's first words, three
        /// more after that, then never again.
        /// </summary>
        public static bool Reminds(float quietFor, int reminders) =>
            reminders == 0 && quietFor >= 60 || reminders == 1 && quietFor >= 180;

        public const float LowHealth = 0.4f;    // below this in the realm: "Out! Type /nexus, now!"
        public const float WarnEveryS = 40;

        // ---- fighting

        public const int WearBelowLevel = 12;

        /// <summary>
        /// How much of a monster by the player a guide takes off with a shot (0: none): to a third of
        /// its health and no lower, so the kill and its experience are the player's; only while
        /// they're small, and never one another player has hit.
        /// </summary>
        public static int Wears(int level, bool hardMode, bool othersHit, int health, int maxHealth)
        {
            var floor = WearFloor(maxHealth);
            return hardMode || othersHit || level >= WearBelowLevel || health <= floor ? 0 : Math.Min(health - floor, Math.Max(1, maxHealth / 8));
        }

        public static int WearFloor(int maxHealth) => (int)Math.Ceiling(maxHealth / 3.0);

        /// <summary>The land for a level: 0 the shore, 1 the midlands, 2 the Godlands' edge.</summary>
        public static int Land(int level) => level < 12 ? 0 : level < 17 ? 1 : 2;

        // the raised Limon: a newcomer could never wear him down alone, so the Company does, in under a
        // minute of the time he can be hurt, the last blow too if it comes to that
        public const float RaisedEveryS = 1.5f;
        private const int ShotsForRaised = 240;

        /// <summary>What a shot of the Company's (one each every RaisedEveryS) takes off the raised boss.</summary>
        public static int RaisedHit(int maxHealth) => Math.Max(1, maxHealth / ShotsForRaised);

        /// <summary>Who goes for the souls and sprites round the player first, and for Limon when there are none.</summary>
        public static bool Guards(int who) => who is Kestrel or Pip or Fenn;

        public const float GuardReach = 10;     // from the player

        /// <summary>Whether a monster of that fight is one for the guards: not what's as good as unbreakable (his elements).</summary>
        public static bool Guarded(int maxHealth, int bossHealth) => maxHealth < bossHealth / 5;

        public static int GuardHit(int maxHealth) => maxHealth / 3 + 1;

        /// <summary>How often Bram's shield (Armored) and Dorrin's shout (Berserk) come in that fight: each
        /// lasts until the next.</summary>
        public const float ShoutEveryS = 4;
        public const int ShoutMs = 5000;

        public static float HealEveryS(bool raised) => raised ? 2 : 3;
        public static float HealReach(bool raised) => raised ? 15 : 9;

        /// <summary>What Oda mends every HealEveryS in the player's own Elder Sprite World.</summary>
        public static int Heals(int maxHealth, bool raised) => Math.Max(20, maxHealth * (raised ? 12 : 7) / 100);

        // ---- death

        /// <summary>How long monsters don't notice a player on the way to level 20 as they arrive in the realm
        /// (3 s for anyone else).</summary>
        public const int ArrivalCoverMs = 10000;

        /// <summary>That cover only begins to run out as they first move, or after this long: time to read
        /// what their guide says and find the keys.</summary>
        public const int ArrivalStandMs = 60000;

        /// <summary>
        /// Whether a blow that would kill the player leaves them at full health instead, where they
        /// stand, every time: in the Elder Sprite World of their own, so anyone can finish it.
        /// Never a Hard Mode character.
        /// </summary>
        public static bool Undying(Place place, bool hardMode) => place == Place.Elder && !hardMode;

        /// <summary>
        /// Which rescue a blow that would kill the player spends (null: none, and it kills): one in
        /// the realm on the way to level 20, one from the first Sprite World on (in the Elder one
        /// they're Undying). Never a Hard Mode character's.
        /// </summary>
        public static string Rescue(string step, Place place, bool hardMode, ICollection<string> had)
        {
            var kind = step switch
            {
                "gear" or "level10" or "level20" when place == Place.Realm => "realm",
                "sprite" or "elder" or "raise" when place != Place.Elsewhere => "sprites",
                _ => null,
            };
            return hardMode || kind == null || had.Contains(kind) ? null : kind;
        }

        /// <summary>After a death Morrow has another potion, this many times: at full defense already
        /// one turns into ten smaller ones, which mustn't be worth dying for.</summary>
        public const int MostKits = 3;
    }
}
