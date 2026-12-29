using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using BL = WorldServer.logic.loot;

// What the monsters drop. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    public interface ILoot
    {
        IEnumerable<BL.MobDrops> ToDrops(double probability, double threshold);
    }

    internal class TierLoot : ILoot
    {
        private readonly byte tier;
        private readonly ItemType type;
        public TierLoot(byte tier, ItemType type) { this.tier = tier; this.type = type; }
        public IEnumerable<BL.MobDrops> ToDrops(double p, double threshold) { yield return new BL.TierLoot(tier, type, p, 0, threshold); }
    }

    internal class ItemLoot : ILoot
    {
        private readonly string item;
        public ItemLoot(string item) => this.item = item;

        public IEnumerable<BL.MobDrops> ToDrops(double p, double threshold)
        {
            if (BehaviorDb.InitGameData != null && BehaviorDb.InitGameData.IdToObjectType.ContainsKey(item))
                yield return new BL.ItemLoot(item, p, 0, threshold);
        }
    }

    internal class HpPotionLoot : ItemLoot
    {
        public static readonly HpPotionLoot Instance = new HpPotionLoot();
        private HpPotionLoot() : base("Health Potion") { }
    }

    internal class MpPotionLoot : ItemLoot
    {
        public static readonly MpPotionLoot Instance = new MpPotionLoot();
        private MpPotionLoot() : base("Magic Potion") { }
    }

    // a health or a magic potion
    internal class PotionLoot : ILoot
    {
        public static readonly PotionLoot Instance = new PotionLoot();

        public IEnumerable<BL.MobDrops> ToDrops(double p, double threshold) =>
            HpPotionLoot.Instance.ToDrops(p / 2, threshold).Concat(MpPotionLoot.Instance.ToDrops(p / 2, threshold));
    }

    public enum StatPotion { Att, Def, Spd, Vit, Wis, Dex, Life, Mana }

    internal class StatPotionLoot : ItemLoot
    {
        internal static readonly Dictionary<StatPotion, string> Names = new Dictionary<StatPotion, string>
        {
            [StatPotion.Att] = "Potion of Attack", [StatPotion.Def] = "Potion of Defense", [StatPotion.Spd] = "Potion of Speed",
            [StatPotion.Vit] = "Potion of Vitality", [StatPotion.Wis] = "Potion of Wisdom", [StatPotion.Dex] = "Potion of Dexterity",
            [StatPotion.Life] = "Potion of Life", [StatPotion.Mana] = "Potion of Mana"
        };

        public StatPotionLoot(StatPotion pot) : base(Names[pot]) { }
    }

    internal class StatPotionsLoot : ILoot
    {
        private static readonly StatPotion[][] Tiers =
        {
            new[] { StatPotion.Att, StatPotion.Def, StatPotion.Spd },
            new[] { StatPotion.Vit, StatPotion.Wis, StatPotion.Dex },
            new[] { StatPotion.Life, StatPotion.Mana }
        };

        private readonly StatPotion[] pots;
        public StatPotionsLoot(params int[] tiers) => pots = tiers.SelectMany(t => Tiers[t - 1]).Distinct().ToArray();

        // one of them at random: each with an equal share of the chance
        public IEnumerable<BL.MobDrops> ToDrops(double p, double threshold) =>
            pots.SelectMany(pot => new StatPotionLoot(pot).ToDrops(p / pots.Length, threshold));
    }

    internal class LootDef
    {
        public static readonly LootDef Empty = new LootDef(0, 0, 0, 0);
        public readonly Tuple<double, ILoot>[] Loots;

        public LootDef(int baseLootCount, int personMult, int minLootCount, int maxLootCount, params Tuple<double, ILoot>[] loots) => Loots = loots;
    }

    internal class LootBehavior
    {
        public readonly LootDef PublicBag;
        public readonly Tuple<int, LootDef>[] SoulBag;

        public LootBehavior(LootDef pub, params Tuple<int, LootDef>[] soul)
        {
            PublicBag = pub ?? LootDef.Empty;
            SoulBag = soul ?? new Tuple<int, LootDef>[0];
        }

        // Each entry drops with its own chance; soulbound bags need the player to have dealt the
        // Doomed Realms damage threshold, expressed as a share of the monster's health.
        public BL.MobDrops[] ToDrops(int maxHp)
        {
            var drops = new List<BL.MobDrops>();
            foreach (var l in PublicBag.Loots)
                drops.AddRange(l.Item2.ToDrops(l.Item1, 0));
            foreach (var soul in SoulBag)
            {
                var threshold = maxHp > 0 ? Math.Min(0.25, Math.Max(0.001, soul.Item1 / (double)maxHp)) : 0.01;
                foreach (var l in soul.Item2.Loots)
                    drops.AddRange(l.Item2.ToDrops(l.Item1, threshold));
            }
            return drops.ToArray();
        }
    }
}
