using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core;

namespace WorldServer.logic.loot
{
    public abstract class MobDrops
    {
        protected static XmlData XmlData;
        protected readonly IList<LootDef> LootDefs = new List<LootDef>();

        public static void Initialize(GameServer gameServer)
        {
            if (XmlData != null)
                throw new Exception("MobDrops already initialized");
            XmlData = gameServer.Resources.GameData;
        }

        public virtual void Populate(IList<LootDef> lootDefs, LootDef overrides = null)
        {
            if (overrides == null)
            {
                foreach (var lootDef in LootDefs)
                    lootDefs.Add(lootDef);
                return;
            }

            foreach (var lootDef in LootDefs)
            {
                lootDefs.Add(new LootDef(
                    lootDef.Item,
                    overrides.Probabilty >= 0 ? overrides.Probabilty : lootDef.Probabilty,
                    overrides.Threshold >= 0 ? overrides.Threshold : lootDef.Threshold, lootDef.Tier, lootDef.ItemType)
                {
                    OnePlayer = lootDef.OnePlayer,
                    RepeatProbability = lootDef.RepeatProbability,
                    SeasonalKey = lootDef.SeasonalKey,
                    UntieredPool = lootDef.UntieredPool
                });
            }
        }
    }

    public class ItemLoot : MobDrops
    {
        public ItemLoot(string item, double probability = 1, int numRequired = 0, double threshold = 0)
        {
            // a closed dungeon's key doesn't drop (SealedDungeons)
            if (!core.worlds.SealedDungeons.IsSealedItem(item))
                LootDefs.Add(new LootDef(item, probability, threshold));
        }
    }

    public class SeasonalRepeatItemLoot : MobDrops
    {
        public SeasonalRepeatItemLoot(string item, string seasonalKey, double probability,
            double repeatProbability, double threshold = 0)
        {
            if (!core.worlds.SealedDungeons.IsSealedItem(item))
                LootDefs.Add(new LootDef(item, probability, threshold)
                {
                    SeasonalKey = seasonalKey,
                    RepeatProbability = repeatProbability
                });
        }
    }

    public class UntieredItemPoolLoot : MobDrops
    {
        public UntieredItemPoolLoot(double probability = 1, double threshold = 0)
        {
            LootDefs.Add(new LootDef(null, probability, threshold) { UntieredPool = true });
        }
    }

    // An item one player is sure of at the given chance (rolled once per kill, the player picked at
    // random among those past the threshold), while everyone else rolls the smaller chance as usual:
    // Oryx 3's and 4's incantations.
    public class OnePlayerLoot : MobDrops
    {
        public OnePlayerLoot(string item, double onePlayer, double others)
        {
            if (!core.worlds.SealedDungeons.IsSealedItem(item))
                LootDefs.Add(new LootDef(item, others, 0) { OnePlayer = onePlayer });
        }
    }

    public class TierLoot : MobDrops
    {
        // the slot types after the betterSkillys ones are the Doomed Realms classes' (DoomedClassSlots)
        private static readonly int[] WeaponT = new int[] { 1, 2, 3, 8, 17, 24, 36, 200 };
        private static readonly int[] AbilityT = new int[] { 4, 5, 11, 12, 13, 15, 16, 18, 19, 20, 21, 22, 23, 25, 27, 28, 37, 30, 32, 126, 128, 130, 132, 134, 136, 138, 140, 5000, 5005 };
        private static readonly int[] ArmorT = new int[] { 6, 7, 14, };
        private static readonly int[] RingT = new int[] { 9 };
        private static readonly int[] PotionT = new int[] { 10 };

        // slot types only the Doomed Realms classes use: Blademaster's blades (36) and jacket (37),
        // Monk's fists (200) and ability (130), Druid's pearl (30), Mechanic's turret (32),
        // Ascendant's halo (126), Summoner's scroll (128), Sharklord's (5000) and Pirate's cannon (5005)
        public static readonly HashSet<int> DoomedClassSlots = new HashSet<int> { 36, 37, 30, 32, 126, 128, 130, 200, 5000, 5005 };

        // Doomed Realms items that join the tier pools of their slot all the same: the staves' T15, and
        // the T16 armours (Hide of the Firmament, Armor of Ascension, Robe of Absolution), which only
        // Oryx the Ascended God rolls
        public static readonly HashSet<string> DoomedPoolItems = new HashSet<string>
        {
            "Staff of Endless Energy", "Sphinx Leather Armor", "Armor of the Pyramid", "Robe of the Nile"
        };

        // untiered items that join a tier pool all the same, at a weight (any other item's is 1): the
        // Penetrating Blast Spell (id ST Spell) with the T6 abilities, at a quarter of a T6's chance
        public static readonly Dictionary<string, (int Tier, double Weight)> ExtraPoolItems = new Dictionary<string, (int Tier, double Weight)>
        {
            ["ST Spell"] = (6, 0.25),
        };

        public static int[] GetSlotTypes(ItemType itemType)
        {
            int[] types;
            switch (itemType)
            {
                case ItemType.Weapon:
                    types = WeaponT; break;
                case ItemType.Ability:
                    types = AbilityT; break;
                case ItemType.Armor:
                    types = ArmorT; break;
                case ItemType.Ring:
                    types = RingT; break;
                case ItemType.Potion:
                    types = PotionT; break;
                default:
                    throw new NotSupportedException(itemType.ToString());
            }
            return types;
        }

        public static bool TryGetItemType(int slotType, out ItemType type)
        {
            type = ItemType.Weapon;
            if (!WeaponT.Contains(slotType) && !AbilityT.Contains(slotType) && !ArmorT.Contains(slotType) &&
                !RingT.Contains(slotType) && !PotionT.Contains(slotType))
                return false;
            type = SlotTypesToItemType(slotType);
            return true;
        }

        public static ItemType SlotTypesToItemType(int slotType)
        {
            if (WeaponT.Contains(slotType))
                return ItemType.Weapon;
            if (AbilityT.Contains(slotType))
                return ItemType.Ability;
            if (ArmorT.Contains(slotType))
                return ItemType.Armor;
            if (RingT.Contains(slotType))
                return ItemType.Ring;
            if (PotionT.Contains(slotType))
                return ItemType.Potion;
            throw new NotSupportedException(slotType.ToString());
        }

        public TierLoot(int tier, ItemType type, double probability = 1, int numRequired = 0, double threshold = 0)
        {
            LootDefs.Add(new LootDef(null, probability, threshold, tier, type));
        }
    }

    public class LootTemplates : MobDrops
    {
        // the Godlands' gods' gear, and the lands' monsters' (R2Mob)
        public static MobDrops[] MountainDrop()
        {
            return
            [
                new TierLoot(6, ItemType.Weapon, 0.05),
                new TierLoot(7, ItemType.Weapon, 0.03),
                new TierLoot(8, ItemType.Weapon, 0.02),
                new TierLoot(9, ItemType.Weapon, 0.01),
                new TierLoot(6, ItemType.Armor, 0.05),
                new TierLoot(7, ItemType.Armor, 0.03),
                new TierLoot(8, ItemType.Armor, 0.02),
                new TierLoot(9, ItemType.Armor, 0.02),
                new TierLoot(10, ItemType.Armor, 0.01),
                new TierLoot(2, ItemType.Ability, 0.03),
                new TierLoot(3, ItemType.Ability, 0.02),
                new TierLoot(4, ItemType.Ability, 0.02),
                new TierLoot(3, ItemType.Ring, 0.03),
                new TierLoot(4, ItemType.Ring, 0.02)
            ];
        }
        // a realm event's gear (BasicDrop, a dungeon boss's, is twice that)
        public static MobDrops[] EventDrop()
        {
            return
            [
                new TierLoot(10, ItemType.Weapon, .035),
                new TierLoot(11, ItemType.Weapon, .035),
                new TierLoot(4, ItemType.Ability, .035),
                new TierLoot(5, ItemType.Ability, .035),
                new TierLoot(11, ItemType.Armor, .035),
                new TierLoot(12, ItemType.Armor, .035),
                new TierLoot(4, ItemType.Ring, .035),
                new TierLoot(5, ItemType.Ring, .035)
            ];
        }

        // the same for each part of an event killed in parts, as EventPartPots
        public static MobDrops[] EventPartDrop()
        {
            return
            [
                new TierLoot(10, ItemType.Weapon, .0175),
                new TierLoot(11, ItemType.Weapon, .0175),
                new TierLoot(4, ItemType.Ability, .0175),
                new TierLoot(5, ItemType.Ability, .0175),
                new TierLoot(11, ItemType.Armor, .0175),
                new TierLoot(12, ItemType.Armor, .0175),
                new TierLoot(4, ItemType.Ring, .0175),
                new TierLoot(5, ItemType.Ring, .0175)
            ];
        }

        // and for each of the Pentaract's five towers
        public static MobDrops[] PentaractDrop()
        {
            return
            [
                new TierLoot(10, ItemType.Weapon, .01),
                new TierLoot(11, ItemType.Weapon, .01),
                new TierLoot(4, ItemType.Ability, .01),
                new TierLoot(5, ItemType.Ability, .01),
                new TierLoot(11, ItemType.Armor, .01),
                new TierLoot(12, ItemType.Armor, .01),
                new TierLoot(4, ItemType.Ring, .01),
                new TierLoot(5, ItemType.Ring, .01)
            ];
        }

        public static MobDrops[] BasicDrop()
        {
            return
            [
                new TierLoot(10, ItemType.Weapon, .07),
                new TierLoot(11, ItemType.Weapon, .07),
                new TierLoot(4, ItemType.Ability, .07),
                new TierLoot(5, ItemType.Ability, .07),
                new TierLoot(11, ItemType.Armor, .07),
                new TierLoot(12, ItemType.Armor, .07),
                new TierLoot(4, ItemType.Ring, .07),
                new TierLoot(5, ItemType.Ring, .07)
            ];
        }

        public static MobDrops[] StrongerDrop()
        {
            return
            [
                new TierLoot(11, ItemType.Weapon, .1),
                new TierLoot(12, ItemType.Weapon, .05),
                new TierLoot(5, ItemType.Ability, .1),
                new TierLoot(6, ItemType.Ability, .05),
                new TierLoot(12, ItemType.Armor, .1),
                new TierLoot(13, ItemType.Armor, .05),
                new TierLoot(5, ItemType.Ring, .1),
                new TierLoot(6, ItemType.Ring, .05)
            ];
        }

        public static MobDrops[] BasicPots()
        {
            return
            [
                new ItemLoot("Potion of Defense", .16),
                new ItemLoot("Potion of Attack", .16),
                new ItemLoot("Potion of Speed", .16),
                new ItemLoot("Potion of Vitality", .16),
                new ItemLoot("Potion of Wisdom", .16),
                new ItemLoot("Potion of Dexterity", .16)
            ];
        }

        // a realm event's potions: about half of one a kill (BasicPots, a dungeon boss's, is twice that)
        public static MobDrops[] EventPots()
        {
            return
            [
                new ItemLoot("Potion of Defense", .08),
                new ItemLoot("Potion of Attack", .08),
                new ItemLoot("Potion of Speed", .08),
                new ItemLoot("Potion of Vitality", .08),
                new ItemLoot("Potion of Wisdom", .08),
                new ItemLoot("Potion of Dexterity", .08)
            ];
        }

        // the same for an event killed in parts (the statues, the guardian bees, the Gilded Thief's
        // coffers), for each of them; PentaractPots for each of the Pentaract's five towers
        public static MobDrops[] EventPartPots()
        {
            return
            [
                new ItemLoot("Potion of Defense", .04),
                new ItemLoot("Potion of Attack", .04),
                new ItemLoot("Potion of Speed", .04),
                new ItemLoot("Potion of Vitality", .04),
                new ItemLoot("Potion of Wisdom", .04),
                new ItemLoot("Potion of Dexterity", .04)
            ];
        }

        public static MobDrops[] PentaractPots()
        {
            return
            [
                new ItemLoot("Potion of Defense", .025),
                new ItemLoot("Potion of Attack", .025),
                new ItemLoot("Potion of Speed", .025),
                new ItemLoot("Potion of Vitality", .025),
                new ItemLoot("Potion of Wisdom", .025),
                new ItemLoot("Potion of Dexterity", .025)
            ];
        }

        public static MobDrops[] StrongerPots()
        {
            return
            [
                new ItemLoot("Potion of Defense", .1),
                new ItemLoot("Potion of Attack", .1),
                new ItemLoot("Potion of Speed", .1),
                new ItemLoot("Potion of Vitality", .1),
                new ItemLoot("Potion of Wisdom", .1),
                new ItemLoot("Potion of Dexterity", .1),
                new ItemLoot("Potion of Life", .1),
                new ItemLoot("Potion of Mana", .1)
            ];
        }
    }

    public class Threshold : MobDrops
    {
        public Threshold(double threshold, params MobDrops[] children)
        {
            foreach (var i in children)
                i.Populate(LootDefs, new LootDef(null, -1, threshold));
        }
    }

    public class SeasonalThreshold : MobDrops
    {
        // Every item a seasonal drop names, in season or not (the forge never makes them)
        public static readonly HashSet<string> Items = new HashSet<string>();

        // its season (TimeOfYear.InSeason) and its drops, in season or not (Tests/LootTablesTests.cs
        // writes them for the wiki's loot calculator)
        public readonly string Season;
        public readonly IReadOnlyList<LootDef> Drops;

        public SeasonalThreshold(string season, double threshold, params MobDrops[] children)
        {
            var drops = new List<LootDef>();
            foreach (var i in children)
                i.Populate(drops, new LootDef(null, -1, threshold));
            Items.UnionWith(drops.Where(d => d.Item != null).Select(d => d.Item));
            Season = season;
            Drops = drops;

            if (!TimeOfYear.InSeason(season))
                return;

            foreach (var drop in drops)
                LootDefs.Add(drop);
        }
    }
}
