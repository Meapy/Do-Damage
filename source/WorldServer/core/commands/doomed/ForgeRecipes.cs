using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Shared.resources;
using WorldServer.core;
using WorldServer.logic.loot;

namespace WorldServer.core.commands.doomed
{
    // Every recipe the Divine Forge knows: Doomed Realms' (DoomedEconomyData.Recipes), plus two of
    // each tiered item forging into the next tier up, for every slot type a class wears (rings by
    // their stat: two Rings of Attack make a Ring of Greater Attack). Tiered results cost at most
    // TieredCap fame, as the tier chains are there to save players trips, not to sink fame, and an
    // ability's two-for-one costs its tier's price whatever the Doomed Realms list says (every
    // ability kind then costs what the rings do); untiered results keep their Doomed Realms price up
    // to UntieredCap (it reached 10,000; the untiered weapons pass brought it down). Built from the game data on first use, so
    // new tiered items get recipes without a change here.
    //
    // The forge only makes what players can find: a recipe's result must be tradeable (not an
    // <Admin/> or Item.OpItems item, like the Crown), dropped by some monster (its loot or the
    // tier pools it rolls) or one of the ForgeOnly or Ascended items, and not a seasonal drop (SeasonalThreshold.Items,
    // Loot.WinterBossDrops: they come back each year without having been rebalanced), and its
    // ingredients tradeable.
    internal static class ForgeRecipes
    {
        public const int TieredCap = 1000;
        public const int UntieredCap = 1500;
        // every price but the tier chains' (TierFame, cheap on purpose), as forging is meant to be
        // common: half what the Doomed Realms list and the ForgeOnly recipes ask
        public const double PriceScale = 0.5;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // The fame for a tiered result by tier, on the weapons' 0-14 scale: next to nothing low down
        // (a T9 staff from two T8s is 60), half the old prices at the top (1,000 for a Sword of
        // Splendor). Starter gear can't be forged up (StarterItems).
        private static readonly int[] TierFame = { 0, 1, 2, 4, 6, 10, 15, 25, 40, 60, 125, 250, 400, 750, 1000 };
        // forging tiered gear counts for quests and goals from T10 on that scale (its price) up
        public static int CountedTierFame => TierFame[10];

        // Items only the forge makes, which no monster drops (so they skip that rule), and items
        // with the same numbers swapping looks (the Dirk of Cronus and Phantasm Dirk; the Doom Bow,
        // Sun's Judgement and Bow of the Morning Star; the Thousand Shot and Sunny Side Bow; the Staff
        // of the Cosmic Whole and Frosty's Walking Stick; the Staff of Extreme Prejudice and Staff of
        // Iceblast; the Wand of the Bulwark and Eternal Snowflake Wand; the Wand of Evocation and
        // Winter's Breath Wand; the Demon Blade and Sword of Illumination; the Helm of the Juggernaut
        // and Helm of the Jack-o'-naut): result, fame, needs a Forge Amulet, ingredients.
        private static readonly (string Result, int Fame, bool Advanced, string[] Items)[] ForgeOnly =
        {
            ("Reforged Forgotten Crown", 3000, false, new[] { "The Forgotten Crown", "The Forgotten Crown" }),
            ("Reforged Dirk of Cronus", 3000, false, new[] { "Dirk of Cronus", "Dirk of Cronus" }),
            ("Dagger of the Terrible Talon", 200, false, new[] { "Obsidian Dagger", "Obsidian Dagger" }),
            ("Phantasm Dirk", 100, false, new[] { "Dirk of Cronus" }),
            ("Dirk of Cronus", 100, false, new[] { "Phantasm Dirk" }),
            ("Reforged Doom Bow", 3000, false, new[] { "Doom Bow", "Doom Bow" }),
            ("Sun's Judgement", 100, false, new[] { "Doom Bow" }),
            ("Doom Bow", 100, false, new[] { "Sun's Judgement" }),
            ("Bow of the Morning Star", 100, false, new[] { "Doom Bow" }),
            ("Doom Bow", 100, false, new[] { "Bow of the Morning Star" }),
            ("Sunny Side Bow", 100, false, new[] { "Thousand Shot" }),
            ("Thousand Shot", 100, false, new[] { "Sunny Side Bow" }),
            ("Frosty's Walking Stick", 100, false, new[] { "Staff of the Cosmic Whole" }),
            ("Staff of the Cosmic Whole", 100, false, new[] { "Frosty's Walking Stick" }),
            ("Staff of Iceblast", 100, false, new[] { "Staff of Extreme Prejudice" }),
            ("Staff of Extreme Prejudice", 100, false, new[] { "Staff of Iceblast" }),
            ("Reforged Crystal Wand", 3000, false, new[] { "Crystal Wand", "Crystal Wand" }),
            ("Eternal Snowflake Wand", 100, false, new[] { "Wand of the Bulwark" }),
            ("Wand of the Bulwark", 100, false, new[] { "Eternal Snowflake Wand" }),
            ("Winter's Breath Wand", 100, false, new[] { "Wand of Evocation" }),
            ("Wand of Evocation", 100, false, new[] { "Winter's Breath Wand" }),
            ("Sword of Illumination", 100, false, new[] { "Demon Blade" }),
            ("Demon Blade", 100, false, new[] { "Sword of Illumination" }),
            ("ST Spell", 1000, false, new[] { "Elemental Detonation Spell", "Elemental Detonation Spell" }),
            // The Machine's weapons, the second version
            ("K.I.D.D. Force 2.0", 3000, false, new[] { "K.I.D.D. Force", "K.I.D.D. Force" }),
            ("FFabulous FFlail", 3000, false, new[] { "MMace MMurderer", "MMace MMurderer" }),
            ("Groovy Mango", 3000, false, new[] { "Mister Mango", "Mister Mango" }),
            ("Baked Bow", 3000, false, new[] { "Butter Bow", "Butter Bow" }),
            ("Caduceus of Enlightened Chaos", 3000, false, new[] { "Caduceus of Current Craziness", "Caduceus of Current Craziness" }),
            ("Blade of Blooming", 3000, false, new[] { "Blade of Ages", "Blade of Ages" }),
            ("Helm of the Jack-o'-naut", 100, false, new[] { "Helm of the Juggernaut" }),
            ("Helm of the Juggernaut", 100, false, new[] { "Helm of the Jack-o'-naut" }),
        };

        // The look swaps above (one item forged into its twin, such as the Doom Bow and Sun's
        // Judgement): they make nothing new, so they don't count for quests or the community goal.
        // Only the swap itself: a Doom Bow forged from two Coral Bows still counts.
        private static readonly HashSet<string> Reskins = new HashSet<string>(
            ForgeOnly.Where(r => r.Items.Length == 1).Select(r => Key(r)));

        public static bool IsReskin((string Result, int Fame, bool Advanced, string[] Items) recipe) =>
            Reskins.Contains(Key(recipe));

        // Tiered items two of the tier below don't make: the T16 armours, forged from a T15 armour and an
        // Ascended Armor Shard (Ascended below). They still count for their slot's price scale.
        private static readonly HashSet<string> NotChained = new HashSet<string>
        {
            "Sphinx Leather Armor", "Armor of the Pyramid", "Robe of the Nile"
        };

        // The Ascended items (tools/build_ascended_items.py), placeholders nothing drops: each from an
        // item of the top tier Oryx the Ascended God drops of its kind and the Ascended shard of that
        // kind, taken from the forge storage (ForgeStorage.cs). A weapon or armour comes from its own
        // slot's item (the Enthroned Staff from a T15 staff, as the other weapons; it was the Enthroned
        // Spear, from his Elysian Staff); his own pieces (slot 0) from any of the tier and kind, or
        // (AscendedFrom) from the items named. All are named Enthroned, but for the T16 armours, each
        // from its slot's T15 armour. Not forged (the owner, 2026-11-05): the Enthroned Helm, for now,
        // and the Enthroned Ring of Wrath, the Ring of Grace now coming from his two gems instead.
        // The Enthroned Boots come from any ring at all (AnyTier, never an Ascended one) and two
        // shards (2026-11-06).
        // Result, the kind, tier and slot it's forged from, the shard and how many of it.
        private const string WeaponShard = "Ascended Weapon Shard", AbilityShard = "Ascended Ability Shard",
            ArmorShard = "Ascended Armor Shard", AccessoryShard = "Ascended Accessory Shard";
        private const int AscendedFame = 1000;
        private const int AnyTier = -2;
        private static readonly (string Result, ItemType Kind, int Tier, int Slot, string Shard, int Shards)[] Ascended =
        {
            ("Enthroned Sword", ItemType.Weapon, 15, 1, WeaponShard, 1),
            ("Enthroned Dagger", ItemType.Weapon, 15, 2, WeaponShard, 1),
            ("Enthroned Bow", ItemType.Weapon, 15, 3, WeaponShard, 1),
            ("Enthroned Wand", ItemType.Weapon, 15, 8, WeaponShard, 1),
            ("Enthroned Katana", ItemType.Weapon, 15, 24, WeaponShard, 1),
            ("Enthroned Dual Blades", ItemType.Weapon, 15, 36, WeaponShard, 1),
            ("Enthroned Fists", ItemType.Weapon, 15, 200, WeaponShard, 1),
            ("Enthroned Staff", ItemType.Weapon, 15, 17, WeaponShard, 1),
            ("Enthroned Hide", ItemType.Armor, 16, 6, ArmorShard, 1),
            ("Enthroned Plate", ItemType.Armor, 16, 7, ArmorShard, 1),
            ("Enthroned Robe", ItemType.Armor, 16, 14, ArmorShard, 1),
            ("Enthroned Boots", ItemType.Ring, AnyTier, 0, AccessoryShard, 2),
            ("Sphinx Leather Armor", ItemType.Armor, 15, 6, ArmorShard, 1),
            ("Armor of the Pyramid", ItemType.Armor, 15, 7, ArmorShard, 1),
            ("Robe of the Nile", ItemType.Armor, 15, 14, ArmorShard, 1),
        };
        // Ascended items from the items named: result, the ingredients (a shard as many times as it
        // takes). The Ring of Grace from both of his Ascended gems and three Ascended Accessory Shards.
        private static readonly (string Result, string[] Items)[] AscendedFrom =
        {
            ("Enthroned Ring of Grace", new[] { "Ascended Gem of Adoration", "Ascended Gem of Tenderness",
                AccessoryShard, AccessoryShard, AccessoryShard }),
        };

        // The Infernal potions (tools/build_infernal_potions.py): an Infernal shard and
        // InfernalPotionCost of the stat's potion from the potion storage (taken by
        // DoomedEconomy.Forge, not a socket each) make a potion that raises the stat past its class's
        // maximum, up to five potions' worth (Player.AEOvercapStat). The weapon shard's are attack
        // and dexterity, the ability shard's magic and wisdom, the armor shard's defense and vitality,
        // the accessory shard's life and speed.
        public const int InfernalPotionCost = 100;
        public const int InfernalPotionFame = 0;
        // the stat potions by stat index, as the potion storage keeps them
        public static readonly string[] StatPotions =
        {
            "Potion of Life", "Potion of Mana", "Potion of Attack", "Potion of Defense",
            "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom",
        };
        public static readonly (string Result, string Shard, int Stat)[] InfernalPotions =
        {
            ("Infernal Potion of Life", "Infernal Accessory Shard", 0),
            ("Infernal Potion of Mana", "Infernal Ability Shard", 1),
            ("Infernal Potion of Attack", "Infernal Weapon Shard", 2),
            ("Infernal Potion of Defense", "Infernal Armor Shard", 3),
            ("Infernal Potion of Speed", "Infernal Accessory Shard", 4),
            ("Infernal Potion of Dexterity", "Infernal Weapon Shard", 5),
            ("Infernal Potion of Vitality", "Infernal Armor Shard", 6),
            ("Infernal Potion of Wisdom", "Infernal Ability Shard", 7),
        };

        // The potion storage's stat a recipe's result also takes, if any.
        public static int? StoragePotionStat(string result)
        {
            foreach (var p in InfernalPotions)
                if (p.Result == result)
                    return p.Stat;
            return null;
        }

        private static (string Result, int Fame, bool Advanced, string[] Items)[] _all;
        private static readonly object Lock = new object();

        public static (string Result, int Fame, bool Advanced, string[] Items)[] All(GameServer server)
        {
            if (_all != null)
                return _all;
            lock (Lock)
                return _all ??= Build(server);
        }

        private static (string Result, int Fame, bool Advanced, string[] Items)[] Build(GameServer server)
        {
            var data = server.Resources.GameData;
            var items = data.Items.Values.Where(i => !i.Untradeable).GroupBy(i => i.ObjectId).ToDictionary(g => g.Key, g => g.First());
            var dropped = Dropped(server);
            // what /gear hands out: never an ingredient, so starter gear can't be forged up the tiers
            var starter = GearCommand.StarterItems(data);
            var seasonal = new HashSet<string>(SeasonalThreshold.Items.Concat(Loot.WinterBossDrops.Select(d => d.Item)));
            bool Tiered(string id) => items.TryGetValue(id, out var i) && i.Tier >= 0;
            var forgeOnly = new HashSet<string>(ForgeOnly.Select(r => r.Result).Concat(Ascended.Select(a => a.Result))
                .Concat(AscendedFrom.Select(a => a.Result)).Concat(InfernalPotions.Select(p => p.Result)));
            // (the advanced recipes needed the Forge Amulet, which is gone)
            bool Allowed((string Result, int Fame, bool Advanced, string[] Items) r) =>
                !r.Advanced && items.ContainsKey(r.Result)
                && (dropped.Contains(r.Result) || forgeOnly.Contains(r.Result))
                && !seasonal.Contains(r.Result) && r.Items.All(items.ContainsKey) && !r.Items.Any(starter.Contains);

            var slots = new HashSet<int>(data.Classes.Values.Where(c => c.SlotTypes != null).SelectMany(c => c.SlotTypes.Take(4)));
            slots.Remove(0);
            // each slot's items by tier, and the fame for each tier it can forge: the price scale runs
            // to the top of the unbroken chain from the lowest tier
            var chains = new Dictionary<int, (Dictionary<int, List<Item>> ByTier, Dictionary<int, int> Fame)>();
            var weaponSlots = new HashSet<int>(TierLoot.GetSlotTypes(ItemType.Weapon));
            foreach (var slot in slots)
            {
                var byTier = items.Values.Where(i => i.SlotType == slot && i.Tier >= 0)
                    .GroupBy(i => i.Tier).ToDictionary(g => g.Key, g => g.OrderBy(i => i.ObjectType).ToList());
                if (byTier.Count == 0)
                    continue;
                var top = byTier.Keys.Min();
                while (byTier.ContainsKey(top + 1))
                    top++;
                // the weapons' scale still ends at T14, as it did before their T15s: those cost the top price
                var scaleTop = weaponSlots.Contains(slot) ? Math.Min(top, 14) : top;
                var fames = new Dictionary<int, int>();
                foreach (var tier in byTier.Keys.Where(t => t <= top && byTier.ContainsKey(t - 1)))
                {
                    var scaled = (int)Math.Round(tier * 14.0 / Math.Max(scaleTop, 1));
                    fames[tier] = Math.Min(TierFame[Math.Clamp(scaled, 1, TierFame.Length - 1)], TieredCap);
                }
                chains[slot] = (byTier, fames);
            }

            // Any two of the tier below the Doomed Realms list has costs its tier's price on the scale, as
            // the chains this file makes do: the list's own prices went up and down from tier to tier,
            // and were far dearer low down.
            int? ChainFame((string Result, int Fame, bool Advanced, string[] Items) r)
            {
                if (!items.TryGetValue(r.Result, out var res) || res.Tier < 1
                    || r.Items.Length != 2 || r.Items[0] != r.Items[1] || !items.TryGetValue(r.Items[0], out var from)
                    || from.SlotType != res.SlotType || from.Tier != res.Tier - 1
                    || !chains.TryGetValue(res.SlotType, out var chain) || !chain.Fame.TryGetValue(res.Tier, out var fame))
                    return null;
                return fame;
            }

            var recipes = DoomedEconomyData.Recipes
                .Select(r => ChainFame(r) is int fame ? (r.Result, fame, r.Advanced, r.Items)
                    : (r.Result, Math.Min(Scaled(r.Fame), Tiered(r.Result) ? TieredCap : UntieredCap), r.Advanced, r.Items))
                .Concat(ForgeOnly.Select(r => (r.Result, Scaled(r.Fame), r.Advanced, r.Items)))
                .ToList();
            var known = new HashSet<string>(recipes.Select(Key));

            foreach (var (slot, (byTier, fames)) in chains)
            {
                foreach (var (tier, results) in byTier)
                {
                    if (!fames.TryGetValue(tier, out var fame))
                        continue;
                    var below = byTier[tier - 1];
                    foreach (var result in results.Where(i => !NotChained.Contains(i.ObjectId)))
                    {
                        var from = Below(result, below);
                        var r = (result.ObjectId, fame, false, new[] { from.ObjectId, from.ObjectId });
                        if (known.Add(Key(r)))
                            recipes.Add(r);
                    }
                }
            }
            foreach (var (result, kind, tier, slot, shard, shards) in Ascended)
            {
                var kinds = TierLoot.GetSlotTypes(kind);
                var from = items.Values.Where(i => (tier == AnyTier ? !i.Ascended : i.Tier == tier)
                        && (slot == 0 ? kinds.Contains(i.SlotType) : i.SlotType == slot))
                    .OrderBy(i => i.ObjectType);
                foreach (var f in from)
                {
                    var r = (result, AscendedFame, false, new[] { f.ObjectId }.Concat(Enumerable.Repeat(shard, shards)).ToArray());
                    if (known.Add(Key(r)))
                        recipes.Add(r);
                }
            }
            foreach (var (result, ingredients) in AscendedFrom)
            {
                var r = (result, AscendedFame, false, ingredients);
                if (known.Add(Key(r)))
                    recipes.Add(r);
            }
            foreach (var (result, shard, _) in InfernalPotions)
            {
                var r = (result, InfernalPotionFame, false, new[] { shard });
                if (known.Add(Key(r)))
                    recipes.Add(r);
            }

            var left = recipes.Where(r => !Allowed(r)).Select(r => r.Result).Distinct().OrderBy(r => r).ToList();
            var all = recipes.Where(Allowed).ToArray();
            Log.Info($"Forge: {all.Length} recipes; left out {left.Count} results that are OP, seasonal or dropped by nothing: {string.Join(", ", left)}");
            return all;
        }

        private static int Scaled(int fame) => fame <= 0 ? 0 : Math.Max(1, (int)Math.Round(fame * PriceScale));

        // Every item some monster can drop: the named drops in its loot and every item of the tier
        // pools it rolls (Loot.GetItems).
        private static HashSet<string> Dropped(GameServer server)
        {
            var defs = new List<LootDef>();
            foreach (var def in server.BehaviorDb.Definitions.Values)
                if (def.Item2 != null)
                    foreach (var drop in def.Item2)
                        drop.Populate(defs);
            var dropped = new HashSet<string>();
            var pools = new Loot();
            foreach (var d in defs)
            {
                if (d.Item != null)
                    dropped.Add(d.Item);
                else if (pools.GetItems(d.ItemType, d.Tier) is { } pool)
                    dropped.UnionWith(pool.Select(i => i.ObjectId));
            }
            return dropped;
        }

        // The item a tier down that forges into `result`: the only one, or the one whose name ends
        // the same (rings by stat, a staff for a staff), else the oldest.
        private static Item Below(Item result, List<Item> below)
        {
            if (below.Count == 1)
                return below[0];
            var last = LastWord(result.ObjectId);
            return below.FirstOrDefault(i => LastWord(i.ObjectId) == last) ?? below[0];
        }

        private static string LastWord(string id) => id.Substring(id.LastIndexOf(' ') + 1);

        private static string Key((string Result, int Fame, bool Advanced, string[] Items) r) =>
            r.Result + "=" + string.Join("+", r.Items.OrderBy(i => i, StringComparer.Ordinal));
    }
}
