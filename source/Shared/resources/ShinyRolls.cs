using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.character.inventory;

namespace Shared.resources
{
    public enum ShinyKind { None, Weapon, Ability, Armor, Ring }

    // Shiny UTs: now and then an untiered item a monster drops (ShinyDrops.cs) comes out Shiny,
    // different from the plain one by amounts rolled for that copy alone. Not every roll is a gain: often
    // one is worse than the plain item (a flaw), but the whole always comes out better (Better). They're
    // kept on its ItemData:
    //
    //   Shiny       [version, damage, rate of fire, range, power, mana, quality], in tenths of a percent;
    //               below 0 it's worse (mana is how much less it costs, so below 0 it costs more)
    //   ShinyStats  [stat, amount, stat, amount, ...], what it adds to the wearer's stats, or takes
    //               below 0: its bonus stats, and for armour and rings a share more (or less) of what
    //               the item raises itself
    //   ShinyNo     the how manieth Shiny of this item ever found (Redis, shiny:count); 0 for an admin's
    //   ShinyBy     who found it
    //
    // The amounts are kept, never worked out again, so changing the ranges here leaves every item found
    // as it is. The Rust client's bsk_data::shiny reads them and does the same sums.
    public static class ShinyRolls
    {
        public const int Version = 1;

        // the places in ItemData.Shiny
        public const int Damage = 1, Rate = 2, Range = 3, Power = 4, Mana = 5, Quality = 6, Length = 7;

        // Each roll's range, in tenths of a percent. A weapon's: damage, rate of fire, range; an
        // ability's: its damage, heals and shields (Power), and how much less mana it takes.
        public static readonly (int Min, int Max) DamageRange = (40, 120), RateRange = (20, 80), RangeRange = (20, 80),
            PowerRange = (60, 160), ManaRange = (50, 150);

        // the same for a roll that's a flaw, worst first
        public static readonly (int Min, int Max) DamageFlaw = (-40, -10), RateFlaw = (-40, -10), RangeFlaw = (-80, -20),
            PowerFlaw = (-50, -10), ManaFlaw = (-100, -30);

        // the share more of each stat it raises itself, for armour and rings (at least 1), and the share
        // less for a flaw, which only a stat it raises by OwnFlawFrom or more can have
        public const double OwnMin = 0.08, OwnMax = 0.25, OwnFlawMin = 0.05, OwnFlawMax = 0.15;
        public const int OwnFlawFrom = 4;

        // How often one of those rolls is a flaw (never two), and how often one more stat drops by up to
        // StatFlawMost points, its bonus stats getting as many more; oftener when the item has no roll of
        // its own that could be one.
        public const double RollFlaw = 0.5, StatFlaw = 1 / 3.0, OnlyStatFlaw = 2 / 3.0;
        public const int StatFlawMost = 3;

        // What every Shiny beats the plain item by, whatever its flaws: a weapon's damage a second and an
        // ability's power for its mana, times this; armour's and rings' stats, in points. A weapon isn't
        // behind either against a defense that takes half of each of the plain one's shots, where
        // firing faster makes up less for hitting softer.
        public const double LeastDps = 1.03, LeastPower = 1.05;
        public const int LeastPoints = 4;

        // The bonus stats: so many points shared over so many different stats, each getting one at
        // least. Armour, rings and abilities with no power to raise get more of them, over three.
        public static readonly (int Min, int Max) FewPoints = (5, 7), ManyPoints = (8, 11);
        public const int FewStats = 2, ManyStats = 3;
        // HP and MP: ten a point, and up to 4 less or 5 more
        public const int PoolPoint = 10, PoolLess = 4, PoolMore = 5;

        // the stats' ids, as <ActivateOnEquip stat=...> and StatDataType have them: HP, MP, attack,
        // defense, speed, vitality, wisdom, dexterity
        public static readonly int[] Stats = { 0, 3, 20, 21, 22, 26, 27, 28 };
        private static bool Pool(int stat) => stat is 0 or 3;

        // What it is to the classes that wear it, by where their slots have its type; None for
        // anything that can't be Shiny: tiered gear, Enthroned, Realmforged (one forged from a Shiny
        // keeps its rolls, Realmforge.cs), what's never traded, and what isn't worn.
        public static ShinyKind KindOf(XmlData data, Item item)
        {
            if (item == null || item.Tier >= 0 || item.Ascended || item.Realmforged || item.Untradeable
                || item.Consumable || item.TypeOfConsumable || item.SlotType == 0)
                return ShinyKind.None;
            foreach (var c in data.Classes.Values)
                for (var i = 0; i < 4 && c.SlotTypes != null && i < c.SlotTypes.Length; i++)
                    if (c.SlotTypes[i] == item.SlotType)
                        return (ShinyKind)(i + 1);
            return ShinyKind.None;
        }

        // Whether an ability does damage, heals or shields: what Power raises.
        public static bool HasPower(Item item) =>
            item.ActivateEffects.Any(e => e.Powered
                || e.Effect is ActivateEffects.Summon or ActivateEffects.BuildTower
                || item.Projectiles.Length > 0 && e.Effect is ActivateEffects.Shoot or ActivateEffects.BulletNova or ActivateEffects.BulletCreate);

        // Rolls this item: its data with the rolls on it, keeping whatever else `data` had. A draw whose
        // flaw outweighs its gains is drawn again with the same flaw, so what's left is how often each
        // kind of flaw comes.
        public static ItemData Roll(ShinyKind kind, Item item, Random random, int number, string finder, ItemData data = null)
        {
            var flaws = Flaws(kind, item);
            var flaw = flaws.Count > 0 && random.NextDouble() < RollFlaw ? flaws[random.Next(flaws.Count)] : -1;
            var worse = random.NextDouble() < (flaws.Count > 0 ? StatFlaw : OnlyStatFlaw);
            int[] shiny;
            SortedDictionary<int, int> stats;
            do
                (shiny, stats) = Draw(kind, item, random, flaw, worse);
            while (!Better(kind, item, shiny, stats));

            var rolled = data?.Copy() ?? new ItemData { ObjectId = item.ObjectId };
            rolled.Shiny = shiny;
            rolled.ShinyStats = stats.SelectMany(s => new[] { s.Key, s.Value }).ToArray();
            rolled.ShinyNo = number;
            rolled.ShinyBy = finder;
            return rolled;
        }

        // Which of an item's rolls can be a flaw: a weapon's or an ability's by their place in
        // ItemData.Shiny, armour's and a ring's by which of its own raises it is.
        private static List<int> Flaws(ShinyKind kind, Item item)
        {
            if (kind == ShinyKind.Weapon)
                return new List<int> { Damage, Rate, Range };
            if (kind != ShinyKind.Ability)
                return Enumerable.Range(0, item.ActivateOnEquips.Length).Where(i => item.ActivateOnEquips[i].Value >= OwnFlawFrom).ToList();
            var flaws = new List<int>();
            // (without mana to save, nothing could make up for less power)
            if (HasPower(item) && item.MpCost > 0)
                flaws.Add(Power);
            if (item.MpCost > 0)
                flaws.Add(Mana);
            return flaws;
        }

        // Whether these rolls make the item better than the plain one, all in all
        public static bool Better(ShinyKind kind, Item item, int[] shiny, IReadOnlyDictionary<int, int> stats) => kind switch
        {
            ShinyKind.Weapon => (1 + shiny[Damage] / 1000.0) * (1 + shiny[Rate] / 1000.0) >= LeastDps
                && (1 + 2 * shiny[Damage] / 1000.0) * (1 + shiny[Rate] / 1000.0) >= 1,
            ShinyKind.Ability when HasPower(item) => (1 + shiny[Power] / 1000.0) / (1 - shiny[Mana] / 1000.0) >= LeastPower,
            _ => stats.Sum(s => Pool(s.Key) ? s.Value / (double)PoolPoint : s.Value) >= LeastPoints,
        };

        private static (int[] Shiny, SortedDictionary<int, int> Stats) Draw(ShinyKind kind, Item item, Random random, int flaw, bool worse)
        {
            var shiny = new int[Length];
            shiny[0] = Version;
            var stats = new SortedDictionary<int, int>();
            // how good each roll is, from 0 (the worst flaw) to 1, and how much it counts
            var parts = new List<(double Good, double Weight)>();

            int Between(int min, int max) =>
                min + (int)Math.Round((max - min) * (random.NextDouble() + random.NextDouble()) / 2, MidpointRounding.AwayFromZero);
            void Value(int place, (int Min, int Max) range, (int Min, int Max) bad, double weight)
            {
                shiny[place] = place == flaw ? Between(bad.Min, bad.Max) : Between(range.Min, range.Max);
                parts.Add(((shiny[place] - bad.Min) / (double)(range.Max - bad.Min), weight));
            }

            var many = kind is ShinyKind.Armor or ShinyKind.Ring;
            if (kind == ShinyKind.Weapon)
            {
                Value(Damage, DamageRange, DamageFlaw, 3);
                Value(Rate, RateRange, RateFlaw, 2);
                Value(Range, RangeRange, RangeFlaw, 1);
            }
            else if (kind == ShinyKind.Ability)
            {
                if (HasPower(item))
                    Value(Power, PowerRange, PowerFlaw, 3);
                else
                    many = true;
                if (item.MpCost > 0)
                    Value(Mana, ManaRange, ManaFlaw, 1);
            }
            else
            {
                var own = new List<double>();
                for (var i = 0; i < item.ActivateOnEquips.Length; i++)
                {
                    var b = item.ActivateOnEquips[i];
                    if (b.Value <= 0)
                        continue;
                    var (min, max) = OwnRange(b.Value);
                    var (worst, least) = OwnFlawRange(b.Value);
                    var by = i == flaw ? Between(worst, least) : Between(min, max);
                    stats[b.Key] = stats.GetValueOrDefault(b.Key) + by;
                    if (max > worst)
                        own.Add((by - worst) / (double)(max - worst));
                }
                if (own.Count > 0)
                    parts.Add((own.Average(), 2));
            }

            // the bonus stats
            var points = many ? ManyPoints : FewPoints;
            var count = many ? ManyStats : FewStats;
            var total = Between(points.Min, points.Max);
            parts.Add(((total - points.Min) / (double)(points.Max - points.Min), many ? 2 : 1));
            // one that drops, for as many points more in the others: none the item raises itself
            var spare = Stats.Where(s => !stats.ContainsKey(s)).ToArray();
            var drops = -1;
            if (worse && spare.Length > 0)
            {
                drops = spare[random.Next(spare.Length)];
                var n = random.Next(1, StatFlawMost + 1);
                stats[drops] = Pool(drops) ? -n * PoolPoint + random.Next(-PoolLess, PoolLess + 1) : -n;
                total += n;
            }
            var picked = Stats.Where(s => s != drops).OrderBy(_ => random.Next()).Take(count).ToArray();
            // one each, and the rest where the cuts fall, each way of sharing them as likely
            var cuts = Enumerable.Range(1, total - 1).OrderBy(_ => random.Next()).Take(count - 1).Append(0).Append(total).OrderBy(c => c).ToArray();
            for (var i = 0; i < count; i++)
            {
                var n = cuts[i + 1] - cuts[i];
                var by = Pool(picked[i]) ? n * PoolPoint + random.Next(-PoolLess, PoolMore + 1) : n;
                stats[picked[i]] = stats.GetValueOrDefault(picked[i]) + by;
            }
            // (a flaw and a bonus on the same stat may cancel out)
            foreach (var stat in stats.Where(s => s.Value == 0).Select(s => s.Key).ToArray())
                stats.Remove(stat);

            shiny[Quality] = (int)Math.Round(1000 * parts.Sum(p => p.Good * p.Weight) / parts.Sum(p => p.Weight));
            return (shiny, stats);
        }

        // how much more a stat the item raises by `amount` can get
        public static (int Min, int Max) OwnRange(int amount)
        {
            int Share(double s) => Math.Max(1, (int)Math.Round(amount * s, MidpointRounding.AwayFromZero));
            return (Share(OwnMin), Share(OwnMax));
        }

        // how much a flaw takes from it, worst first
        public static (int Min, int Max) OwnFlawRange(int amount)
        {
            int Share(double s) => Math.Max(1, (int)Math.Round(amount * s, MidpointRounding.AwayFromZero));
            return (-Share(OwnFlawMax), -Share(OwnFlawMin));
        }

        // The chance an untiered drop is Shiny: serverSettings.shinyChance, times what the timed events
        // running now make it. The loot boosts don't count: they already raised the drop's own chance.
        public static double Chance(double setting, ServerEvent[] events, DateTime utcNow) =>
            Math.Clamp(setting * ServerEvents.ShinyChance(events, utcNow), 0, 1);

        // `value` raised by so many tenths of a percent, or lowered below 0 (whole numbers, as the client works it out)
        public static int Raise(int value, int tenths) => (int)((long)value * (1000 + tenths) / 1000);

        // an ability's mana cost, so many tenths of a percent less (more, below 0), to the nearest point
        public static int MpCost(int cost, int tenths) => Math.Max(0, (cost * (1000 - tenths) + 500) / 1000);
    }
}
