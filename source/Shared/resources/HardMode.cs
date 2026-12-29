using System.Collections.Generic;
using System.Linq;

namespace Shared.resources
{
    // Hard Mode characters (docs/plans/hard-mode.md): chosen at creation, self-found, death final. What
    // they gain and the marks they earn, in one place for the world server, the account server and
    // the tests. The rules that refuse things are WorldServer/core/HardModeRules.cs.
    public static class HardMode
    {
        // fame at death, after every other bonus (FameStats: the "Hard Mode" line)
        public const double FameMultiplier = 1.5;

        // an item that drops in a white bag: its own chance times this, before the boosts (Loots)
        public const double WhiteBagMultiplier = 2;

        // the Necromantic Relic's chance from an Elder boss, times this in the same way
        public const double RelicMultiplier = 1.5;

        // what a Hard Mode character's pet does, of what it would (Pet.Hit, Pet.Rated, Pet.RatedMs)
        public const float PetRate = 0.5f;

        // the items a Hard Mode character may have sealed in the vault at once: one chest's worth, or
        // two while its account's Realm Pass is Gilded (client-rs pass.rs, HARD_VAULT: keep in step)
        public const int VaultSpace = 8, GildedVaultSpace = 16;

        public static int VaultSpaceFor(bool gilded) => gilded ? GildedVaultSpace : VaultSpace;

        // the base fame on a Hard Mode character for each of a class's five Hard Mode marks: ten
        // times the class quests' (20, 150, 400, 800, 2000)
        public static readonly int[] Marks = { 200, 1500, 4000, 8000, 20000 };

        public static int MarksFor(int hardBest) => Marks.Count(m => hardBest >= m);

        // a Hard Mode death with this much base fame or more is posted in Discord's #hall-of-iron
        // (DbHardModeDeaths): the class's second mark
        public static int DiscordFame => Marks[1];

        // The star's look, never its colour (client-rs stars.rs):
        //   0 none; 1 a mark anywhere: an iron rim; 2 a class with all five (20,000): spikes;
        //   3 every class at 8,000 or more: a crown ring; 4 every class at 20,000: a sheen.
        public const int StageMax = 4;

        // classes: how many classes there are to play (not the admin-only ones); hardBests: each
        // class's best Hard Mode base fame (classes with none may be left out)
        public static (int Marks, int Stage) Account(IEnumerable<int> hardBests, int classes)
        {
            var bests = hardBests.ToList();
            var marks = bests.Sum(MarksFor);
            var stage = 0;
            if (marks > 0) stage = 1;
            if (bests.Any(b => b >= Marks[4])) stage = 2;
            if (classes > 0 && bests.Count(b => b >= Marks[3]) >= classes) stage = 3;
            if (classes > 0 && bests.Count(b => b >= Marks[4]) >= classes) stage = 4;
            return (marks, stage);
        }

        // The outline's metal (client-rs stars.rs, METALS: keep in step): 1 Iron .. 5 Platinum, by
        // the account's marks as a share of every mark there is (classes x 5), in percent; 0 none.
        // Platinum needs every mark of every class.
        public static readonly string[] MetalNames = { "Iron", "Bronze", "Silver", "Gold", "Platinum" };
        public static readonly int[] MetalPercents = { 0, 10, 30, 60, 100 };

        public static int MetalMarks(int metal, int classes)
        {
            var most = System.Math.Max(1, classes) * Marks.Length;
            var pct = MetalPercents[System.Math.Clamp(metal, 1, 5) - 1];
            return System.Math.Max(1, (most * pct + 99) / 100);
        }

        public static int Metal(int marks, int classes)
        {
            if (marks <= 0)
                return 0;
            var metal = 1;
            for (var m = 2; m <= MetalNames.Length; m++)
                if (marks >= MetalMarks(m, classes))
                    metal = m;
            return metal;
        }

        // The Hard Mode wardrobe (/hardmode dye): each metal reached dyes any of the account's
        // characters, its clothing in the metal's body and its accessory in its light edge (solid
        // dyes, 0x01RRGGBB, as the dye items' Tex1 and Tex2).
        public static readonly (int Body, int Light)[] MetalDyes =
        {
            (0x3B4048, 0xA7B0BC), // iron
            (0x9A5F2E, 0xF0B070), // bronze
            (0xA9B2BC, 0xF4F8FC), // silver
            (0xD4A021, 0xFFEC8A), // gold
            (0xD2DEE6, 0xFFFFFF), // platinum
        };

        public static int SolidDye(int rgb) => 0x01000000 | (rgb & 0xFFFFFF);

        // The player stat (StatDataType.HardMode): bit 0 this character is Hard Mode, bits 1-3 the
        // account's star stage, the rest the account's marks.
        public static int StatValue(bool hard, int stage, int marks) => (hard ? 1 : 0) | (stage << 1) | (marks << 4);
    }
}
