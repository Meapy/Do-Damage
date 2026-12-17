using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.resources
{
    // One realm event's signature line: its UT (tradeable, dropped by the event or forged at the
    // Realmforge), that UT's Realmforged form (untradeable, forged from it and chosen in one of two
    // forms) and the event's core, the material both are forged from with Realmstone. The items are
    // written by tools/build_realm_lines.py; the forms' powers are in Player.Realmforged.cs.
    public sealed class RealmLine
    {
        public readonly string Event;           // as players know it
        public readonly string[] Bosses;        // the monsters whose kill counts as the event's
        public readonly string Ut, Forged, Core;
        public readonly bool Weapon;            // a weapon (else an ability)
        public readonly string[] Forms;         // the two forms' powers, by ItemData.Form
        public readonly string[] FormNames;     // and their names, as players see them
        public readonly int Realmstone;         // to each player past the threshold, per event
        public int Kills => Bosses.Length > 1 ? Bosses.Length : Bosses[0] == "Pentaract Tower Corpse" ? 5 : 1;  // boss kills an event takes

        public RealmLine(string ev, string[] bosses, string ut, string forged, string core, bool weapon,
            string[] forms, string[] formNames, int realmstone = 1)
        {
            Event = ev; Bosses = bosses; Ut = ut; Forged = forged; Core = core; Weapon = weapon;
            Forms = forms; FormNames = formNames; Realmstone = realmstone;
        }
    }

    // The Realmforge's lines, recipes and tempering: the realm as the place to grind. Nothing here
    // is random: every price and every rank's gain is fixed.
    public static class RealmLines
    {
        public const string Realmstone = "Realmstone";

        public static readonly RealmLine[] All =
        {
            new RealmLine("Cube God", new[] { "Cube God" }, "Dirk of Cronus", "Realmforged Dirk of Cronus",
                "Cube Fragment", true, new[] { "CubicSplit", "Tesseract" }, new[] { "Cubic Split", "Tesseract" }),
            new RealmLine("Pentaract", new[] { "Pentaract Tower Corpse" }, "Halo of the Watching Eyes",
                "Realmforged Halo of the Watching Eyes", "Pentaract Iris", false,
                new[] { "FiveEyes", "AllSeeing" }, new[] { "Five Eyes", "All-Seeing" }, 2),
            new RealmLine("Lord of the Lost Lands", new[] { "Lord of the Lost Lands" }, "Coat of the Lost Lands",
                "Realmforged Coat of the Lost Lands", "Lost Crystal", false,
                new[] { "CrystalGuard", "CrystalWall" }, new[] { "Crystal Guard", "Crystal Wall" }),
            new RealmLine("Ghost Ship", new[] { "Ghost Ship" }, "Vile Spirit Cannon", "Realmforged Vile Spirit Cannon",
                "Spectral Plank", false, new[] { "HauntedWake", "GhostCrew" }, new[] { "Haunted Wake", "Ghost Crew" }, 2),
            new RealmLine("Grand Sphinx", new[] { "Grand Sphinx" }, "Wraps of the Sand Riddle",
                "Realmforged Wraps of the Sand Riddle", "Sphinx Scarab", true,
                new[] { "SandRiddle", "LionsPounce" }, new[] { "Riddle of the Sands", "Lion's Pounce" }),
            new RealmLine("Hermit God", new[] { "Hermit God" }, "Hermit's Pearl", "Realmforged Hermit's Pearl",
                "Hermit Shell", false, new[] { "ShellWard", "TidePull" }, new[] { "Shell Ward", "Tide Pull" }),
            new RealmLine("Skull Shrine", new[] { "Skull Shrine" }, "Censer of the Bonefields",
                "Realmforged Censer of the Bonefields", "Shrine Ember", false,
                new[] { "BoneToll", "Skullbrand" }, new[] { "Bone Toll", "Skullbrand" }),
            new RealmLine("Garnet and Jade Statues", new[] { "Jade Statue", "Garnet Statue" }, "Kageboshi",
                "Realmforged Kageboshi", "Jade Sliver", false,
                new[] { "JadeEcho", "GarnetJade" }, new[] { "Jade Echo", "Garnet and Jade" }),
            new RealmLine("Dragon Head", new[] { "Dragon Head" }, "Dragonscale Wakizashi",
                "Realmforged Dragonscale Wakizashi", "Dragon Scale", false,
                new[] { "Scales", "DragonsBreath" }, new[] { "Scales", "Dragon's Breath" }),
            new RealmLine("Avatar of the Forgotten King", new[] { "shtrs Defense System" }, "Defense System Turret",
                "Realmforged Defense System Turret", "Sentry Core", false,
                new[] { "ShieldGenerator", "Overclock" }, new[] { "Shield Generator", "Overclock" }, 2),
            new RealmLine("Killer Bee Nest", new[] { "EH Blue Guardian Bee", "EH Yellow Guardian Bee", "EH Red Guardian Bee" },
                "Heart of the Hive", "Realmforged Heart of the Hive", "Royal Honeycomb", false,
                new[] { "Swarm", "RoyalJelly" }, new[] { "Swarm", "Royal Jelly" }),
            new RealmLine("Gilded Thief", new[] { "Gilded Thief" }, "Pickpocket's Twinblades",
                "Realmforged Pickpocket's Twinblades", "Gilded Coin", true,
                new[] { "Sleight", "Greed" }, new[] { "Sleight of Hand", "Gilded Greed" }),
            new RealmLine("Starborn Colossus", new[] { "Starborn Colossus" }, "Starfallen Wings",
                "Realmforged Starfallen Wings", "Starborn Fragment", false,
                new[] { "Starfall", "LongNight" }, new[] { "Starfall", "Long Night" }),
            new RealmLine("Blight Mother", new[] { "Blight Mother" }, "Scroll of the Blight Mother",
                "Realmforged Scroll of the Blight Mother", "Blight Spore", false,
                new[] { "Sporelings", "BlightedBond" }, new[] { "Sporelings", "Blighted Bond" }),
            new RealmLine("Rime Herald", new[] { "Rime Herald" }, "Rimesong Lute", "Realmforged Rimesong Lute",
                "Rime Crystal", false, new[] { "BarrowChill", "FrozenRefrain" }, new[] { "Barrow Chill", "Frozen Refrain" }),
            new RealmLine("Plague Doctor", new[] { "Plague Doctor" }, "Flask of the Last Cure",
                "Realmforged Flask of the Last Cure", "Plague Phial", false,
                new[] { "SideEffects", "BedsideManner" }, new[] { "Side Effects", "Bedside Manner" }),
            new RealmLine("Possessed Pumpkin", new[] { "Possessed Pumpkin" }, "Jack-o'-Lantern Trap",
                "Realmforged Jack-o'-Lantern Trap", "Grinning Seed", false,
                new[] { "Trick", "Treat" }, new[] { "Trick", "Treat" }),
            new RealmLine("Ancient Kaiju", new[] { "Ancient Kaiju" }, "Titan's Backplate",
                "Realmforged Titan's Backplate", "Kaiju Scute", false,
                new[] { "AtomicBreath", "Aftershock" }, new[] { "Atomic Breath", "Aftershock" }),
        };

        // The daily bounty: one line a day (UTC) whose event gives double cores.
        public static RealmLine Bounty(DateTime utc) => All[(int)((utc.Date - new DateTime(2026, 1, 1)).TotalDays % All.Length + All.Length) % All.Length];

        // What one boss kill gives each player past its threshold, on average: Realmstone and cores
        // (an event of several kills shares them out; the bounty and an Empowered event double the
        // cores; Realm 2 gives the same as a realm).
        public static (double Stone, double Cores) PerKill(RealmLine line, bool bounty, bool empowered = false) =>
            ((double)line.Realmstone / line.Kills, (bounty ? 2.0 : 1.0) * (empowered ? EmpoweredCores : 1) / line.Kills);

        // ---- Empowered events (RealmManager.Empowered.cs) ----

        // The chance a realm event comes Empowered: 5%, half a point more for each player in the realm
        // past 6, 12% at most (20 players).
        public static double EmpoweredChance(int players) => Math.Min(0.12, 0.05 + 0.005 * Math.Max(0, players - 6));
        // its cores are multiplied by this, and its Realmforged item's chance (the loot boost every
        // Empowered boss gives doesn't count for that item)
        public const int EmpoweredCores = 2;
        public const int EmpoweredForged = 3;

        // A realm's close: to each player still in it who helped with CacheEvents of its events,
        // CacheCores cores (of those events) and CacheStone Realmstone; fewer events give a share
        // of that, rounded (1 event: 1 core and 2 Realmstone; 2: 2 and 3) (Realmforge.CloseCaches).
        public const int CacheEvents = 3, CacheStone = 5, CacheCores = 3;

        public static (int Cores, int Stone) CloseCache(int events)
        {
            var k = Math.Clamp(events, 0, CacheEvents);
            int Share(int full) => (full * k * 2 + CacheEvents) / (CacheEvents * 2);
            return (Share(CacheCores), Share(CacheStone));
        }

        // The events a player helped with, one entry each (its core; null for a starter event), from
        // what RealmManager.EventHelped kept: a core for every boss kill helped with, so an event of
        // several kills counts once, rounded (one of the two statues counts, two of the five
        // Pentaract towers don't).
        public static List<string> HelpedEvents(IEnumerable<string> kills)
        {
            var events = new List<string>();
            foreach (var g in kills.GroupBy(c => c ?? ""))
            {
                var line = g.Key == "" ? null : OfCore(g.Key);
                var n = line == null ? g.Count() : (int)Math.Round((double)g.Count() / line.Kills, MidpointRounding.AwayFromZero);
                for (var i = 0; i < n; i++)
                    events.Add(g.Key == "" ? null : g.Key);
            }
            return events;
        }
        // a share of a boss's health a player must have dealt (or earned in assists) for its materials
        public const double Threshold = 0.005;

        // the forge storage's order of the realm materials (ForgeStorage.Shards appends these)
        public static readonly string[] Materials = new[] { Realmstone }.Concat(All.Select(l => l.Core)).ToArray();

        private static readonly Dictionary<string, RealmLine> ByItem = All
            .SelectMany(l => new[] { (l.Ut, l), (l.Forged, l) }).ToDictionary(p => p.Item1, p => p.l);
        private static readonly Dictionary<string, RealmLine> ByBoss = All
            .SelectMany(l => l.Bosses.Select(b => (b, l))).ToDictionary(p => p.b, p => p.l);

        public static RealmLine OfItem(string itemId) => itemId != null && ByItem.TryGetValue(itemId, out var l) ? l : null;
        public static RealmLine OfBoss(string objectId) => objectId != null && ByBoss.TryGetValue(objectId, out var l) ? l : null;
        public static RealmLine OfCore(string itemId) => All.FirstOrDefault(l => l.Core == itemId);
        public static bool IsMaterial(string itemId) => Array.IndexOf(Materials, itemId) >= 0;

        // The recipes: a signature UT from its cores; its Realmforged from the UT and more; a switch of
        // form. Final prices: the forge's PriceScale doesn't touch them.
        public const int UtCores = 30, UtStone = 120, UtFame = 750;
        public const int ForgedCores = 15, ForgedStone = 75, ForgedFame = 1500;
        public const int ReformCores = 15, ReformStone = 38;

        // Tempering, by the rank it reaches (index 1-5): Realmstone, cores, fame, and a forge shard
        // of the item's kind from rank IV (Infernal) and V (Ascended), as Oryx 4 and 5 drop them.
        public const int MaxTemper = 5;
        public const int AwakenedAt = 3;
        private static readonly (int Stone, int Cores, int Fame)[] TemperCosts =
        {
            (0, 0, 0), (30, 5, 250), (45, 9, 500), (60, 14, 750), (90, 18, 1000), (120, 23, 1500),
        };

        public static (int Stone, int Cores, int Fame) TemperCost(int rank) => TemperCosts[Math.Clamp(rank, 1, MaxTemper)];

        // the forge shard rank `rank` takes, or null
        public static string TemperShard(int rank, RealmLine line) => rank switch
        {
            4 => $"Infernal {(line.Weapon ? "Weapon" : "Ability")} Shard",
            5 => $"Ascended {(line.Weapon ? "Weapon" : "Ability")} Shard",
            _ => null,
        };

        public static bool Awakened(int temper) => temper >= AwakenedAt;

        // The Realm Bond: in the realm and Realm 2, a Realmforged weapon does BondDamage% more and its
        // form's power BondPower% more (its numbers, not how often it comes).
        public const int BondDamage = 10;
        public const int BondPower = 25;

        // what tempering adds: weapons TemperDamage% damage a rank; abilities TemperAbility% to their
        // numbers and a mana point less a rank
        public const int TemperDamage = 4;
        public const int TemperAbility = 2;

        // A Realmforged weapon's damage steps, as ImprintShot applies them: its temper, then the Bond.
        public static int[] WeaponDamagePercents(int temper, bool bond)
        {
            var steps = new List<int>(2);
            if (temper > 0)
                steps.Add(100 + TemperDamage * Math.Clamp(temper, 0, MaxTemper));
            if (bond)
                steps.Add(100 + BondDamage);
            return steps.ToArray();
        }

        // an ability's numbers after tempering, in percent
        public static int AbilityPercent(int temper) => 100 + TemperAbility * Math.Clamp(temper, 0, MaxTemper);

        // its mana cost after tempering
        public static int MpCost(int mpCost, int temper) => Math.Max(0, mpCost - Math.Clamp(temper, 0, MaxTemper));

        // a form's power number, awakened or not, with the Bond: n x (100 + BondPower)% in a realm
        public static int Power(int n, bool bond) => bond ? n * (100 + BondPower) / 100 : n;

        // The Chronicle (ItemData.Chronicle): what the item has helped defeat, by these indexes.
        public const int ChronicleEvents = 0, ChronicleGods = 1, ChronicleRealms = 2, ChronicleLength = 3;
        public static readonly (int Events, string Title)[] Milestones =
        {
            (25, "Blooded"), (100, "Bane"), (500, "Storied"), (2000, "Legendary"),
        };

        // the milestone reached at `events` event bosses: 0 for none, 1-4
        public static int Milestone(int events)
        {
            var m = 0;
            for (var i = 0; i < Milestones.Length; i++)
                if (events >= Milestones[i].Events)
                    m = i + 1;
            return m;
        }
    }
}
