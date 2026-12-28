using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using Pipelines.Sockets.Unofficial.Buffers;
using StackExchange.Redis;
using Shared;
using Shared.database.character.inventory;
using Shared.logger;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic.doomed;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.loot
{
    // what a realm set piece's chest holds (core/setpieces)
    public class ChestLoot
    {
        private readonly MobDrops[] _drops;

        public ChestLoot(params MobDrops[] drops) => _drops = drops;

        public IEnumerable<Item> CalculateItems(GameServer core, Random random, int min, int max)
        {
            var consideration = new List<LootDef>();
            foreach (var i in _drops)
                i.Populate(consideration);

            var retCount = random.Next(min, max);

            foreach (var i in consideration)
            {
                if (random.NextDouble() < i.Probabilty)
                {
                    yield return i.Item == null
                        ? Loot.Pick(Loot.GetItems(i.ItemType, i.Tier))
                        : core.Resources.GameData.Items[core.Resources.GameData.IdToObjectType[i.Item]];
                    retCount--;
                }

                if (retCount == 0)
                    yield break;
            }
        }
    }

    public class Loot : List<MobDrops>
    {
        #region Utils

        public static bool DropsInSoulboundBag(ItemType type, int tier)
        {
            if (type == ItemType.Ring)
                if (tier >= 2)
                    return true;
            if (type == ItemType.Ability)
                if (tier > 2)
                    return true;
            return tier > 6;
        }

        // slotType
        // tier
        // item
        private static Dictionary<ItemType, Dictionary<int, List<Item>>> Items = new Dictionary<ItemType, Dictionary<int, List<Item>>>();
        private static List<(Item Item, double Weight)> ChristmasUntieredItems;
        private static readonly object ChristmasUntieredItemsLock = new object();

        // a pool's item, each as likely as the others but TierLoot.ExtraPoolItems at their weight
        internal static Item Pick(List<Item> items)
        {
            double Weight(Item i) => TierLoot.ExtraPoolItems.TryGetValue(i.ObjectId, out var e) ? e.Weight : 1;
            var r = Random.Shared.NextDouble() * items.Sum(Weight);
            foreach (var i in items)
                if ((r -= Weight(i)) < 0)
                    return i;
            return items[^1];
        }

        public static List<Item> GetItems(ItemType itemType, int tier)
        {
            if (Items.TryGetValue(itemType, out var keyValuePairs))
                if (keyValuePairs.TryGetValue(tier, out var items))
                    return items;
            return null;
        }

        public static void Initialize(GameServer gameServer)
        {
            // get all tiers

            var allItems = gameServer.Resources.GameData.Items;
            var doomedItems = new List<(Item Item, ItemType Type)>();
            foreach (var item in allItems.Values)
            {
                // The items in DoomedRealms.xml (types 0xD000-0xDFFF) stay out of
                // the random tier drops, apart from the tiered gear of the Doomed Realms classes, whose
                // slots nothing else fills: a T3 ability drop can be a Mechanic's T3 turret, and the few
                // TierLoot.DoomedPoolItems. Items whose slot type isn't a loot category stay out too.
                if (TierLoot.ExtraPoolItems.TryGetValue(item.ObjectId, out var extra) && TierLoot.TryGetItemType(item.SlotType, out var extraType))
                {
                    if (!Items.TryGetValue(extraType, out var tiers))
                        Items[extraType] = tiers = new Dictionary<int, List<Item>>();
                    if (!tiers.TryGetValue(extra.Tier, out var pool))
                        tiers[extra.Tier] = pool = new List<Item>();
                    pool.Add(item);
                    continue;
                }
                var doomed = item.ObjectType >= 0xD000 && item.ObjectType <= 0xDFFF;
                if (doomed && (!TierLoot.DoomedClassSlots.Contains(item.SlotType) || item.Tier < 0)
                    && !TierLoot.DoomedPoolItems.Contains(item.ObjectId))
                    continue;
                if (!TierLoot.TryGetItemType(item.SlotType, out var itemType))
                    continue;
                if (!Items.TryGetValue(itemType, out var dict))
                    Items[itemType] = dict = new Dictionary<int, List<Item>>();
                if (!dict.TryGetValue(item.Tier, out var items))
                    Items[itemType][item.Tier] = items = new List<Item>();
                items.Add(item);
                if (doomed)
                    doomedItems.Add((item, itemType));
            }

            // Doomed Realms gave its gear plainer bags than betterSkillys gives the same tier: a Doomed
            // item drops in the best bag of the betterSkillys items of its kind and tier. Only those
            // really of the tier: an untiered item placed in its pool (ExtraPoolItems, the ST Spell
            // among the T6 abilities) would make every Doomed item of the tier drop in a white bag.
            foreach (var (item, itemType) in doomedItems)
            {
                var bag = Items[itemType][item.Tier]
                    .Where(i => (i.ObjectType < 0xD000 || i.ObjectType > 0xDFFF) && i.Tier == item.Tier)
                    .Select(i => i.BagType).DefaultIfEmpty(item.BagType)
                    .OrderBy(b => LOOT_BAG_WEIGHTS[b]).Last();
                if (LOOT_BAG_WEIGHTS[bag] > LOOT_BAG_WEIGHTS[item.BagType])
                    item.BagType = bag;
            }

            //GetSlotTypes

            Items = Items.OrderBy(_ => _.Key).ToDictionary(_ => _.Key, _ => _.Value);
        }

        public static void InitializeUntieredPool(GameServer gameServer)
        {
            lock (ChristmasUntieredItemsLock)
            {
                var rareItems = new HashSet<string>();
                foreach (var behavior in gameServer.BehaviorDb.Definitions.Values)
                    if (behavior.Item2 != null)
                        AddRareItems(behavior.Item2, rareItems);
                foreach (var makeDrops in DoomedExtraLoot.Extra.Values)
                    AddRareItems(makeDrops(), rareItems);
                foreach (var (item, chance) in WinterBossDrops)
                    if (chance > 0 && chance <= 0.005)
                        rareItems.Add(item);

                ChristmasUntieredItems = gameServer.Resources.GameData.Items.Values
                    .Where(item => item.Tier < 0 && !item.TypeOfConsumable && !item.Untradeable
                        && TierLoot.TryGetItemType(item.SlotType, out var itemType)
                        && itemType != ItemType.Potion)
                    .Select(item => (Item: item, Weight: rareItems.Contains(item.ObjectId) ? 0.5 : 1))
                    .ToList();
                if (ChristmasUntieredItems.Count == 0)
                    throw new InvalidOperationException("Christmas Oryx's untiered loot pool is empty.");
                Log.Info($"Christmas Oryx's UT pool: {ChristmasUntieredItems.Count} equippable untiered items.");
            }
        }

        private static void AddRareItems(IEnumerable<MobDrops> drops, ISet<string> rareItems)
        {
            foreach (var drop in drops)
            {
                var definitions = new List<LootDef>();
                drop.Populate(definitions);
                foreach (var definition in definitions)
                    if (definition.Item != null && definition.Probabilty > 0 && definition.Probabilty <= 0.005)
                        rareItems.Add(definition.Item);
            }
        }

        private static Item PickUntieredItem()
        {
            var totalWeight = ChristmasUntieredItems.Sum(entry => entry.Weight);
            var selection = Random.Shared.NextDouble() * totalWeight;
            foreach (var entry in ChristmasUntieredItems)
                if ((selection -= entry.Weight) < 0)
                    return entry.Item;
            return ChristmasUntieredItems[^1].Item;
        }
        // What bosses drop in January and May besides their own loot (ExtraLootTables); seasonal, so
        // the forge never makes them (ForgeRecipes)
        public static readonly (string Item, double Chance)[] WinterBossDrops =
        {
            ("Frost Citadel Armor", 0.004),
            ("Frost Drake Hide Armor", 0.004),
            ("Frost Elementalist Robe", 0.004),
            ("Scepter of Sainthood", 0.002),
            ("Snowbound Orb", 0.002),
            ("Pathfinder's Helm", 0.002),
            ("Coalbearing Quiver", 0.002),
            ("Skull of Krampus", 0.002),
            ("Vigil Spell", 0.002),
            ("Greedsnatcher Trap", 0.002),
            ("Resounding Shield", 0.002),
            ("Ornamental Prism", 0.002),
            ("Nativity Tome", 0.002),
            ("Holly Poison", 0.002),
            ("Cloak of Winter", 0.002),
            ("Advent Seal", 0.002),
            ("Ilex Star", 0.002),
            ("Icicle Launcher", 0.003),
            ("Winter's Breath Wand", 0.003),
            ("Frosty's Walking Stick", 0.003),
            ("Frost Lich's Finger", 0.003),
            ("Saint Nicolas' Blade", 0.003),
            ("Yuki", 0.003),
        };

        private List<LootDef> ExtraLootTables(List<LootDef> list, Enemy enemy)
        {
            var gameData = enemy.GameServer.Resources.GameData;
            var xmlitem = gameData.Items;
            var itemtoid = gameData.IdToObjectType;

            if ((enemy.PaysFor ?? enemy).ObjectDesc.HealthBarBoss == true)
            {
                if (TimeOfYear.CurrentMonth == TimeOfYear.Month.May ||
                    TimeOfYear.CurrentMonth == TimeOfYear.Month.January)
                {
                    foreach (var (item, chance) in WinterBossDrops)
                        list.Add(new LootDef(item, chance, 0.01));
                }
            }
            /*if (NexusWorld.GetCurrentMonth == 5 ||
                NexusWorld.GetCurrentMonth == 6 ||
                NexusWorld.GetCurrentMonth == 7) */
				
			/* if (NexusWorld.GetCurrentMonth == 10 || 
				NexusWorld.GetCurrentMonth == 11 ||)*/

            /*if (enemy.Rare)
            if (enemy.Epic)
            if (enemy.Legendary)*/

            // the Elder dungeons' bosses drop the Necromantic Relic (core/resurrection)
            core.resurrection.BossResurrection.AddRelicDrop(enemy.PaysFor ?? enemy, list);
            return list;
        }

        #endregion Utils

        public Loot(params MobDrops[] drops) => AddRange(drops);

        // A drop's chance: its own times the boosts, at most sure, times the world's LootRate for a
        // monster that isn't a boss. The rate comes last so that in an arena (0.5) every drop is half
        // as likely as anywhere else with the same boosts, a sure drop included (a 50% chance there).
        public static double Chance(double probability, double boost, double worldRate) =>
            Math.Min(1, probability * boost) * worldRate;

        // What the timed events running now (ServerEvents) multiply an item's own chance by, before the
        // boosts. The Necromantic Relic's is already in its chance (BossResurrection.AddRelicDrop).
        public static double EventRate(Item item, ServerEvent[] events, DateTime utcNow)
        {
            if (ServerEvents.IsStatPotion(item.ObjectId))
                return ServerEvents.PotionChance(events, utcNow);
            if (item.BagType != WhiteBag)
                return 1;
            var white = ServerEvents.WhiteChance(events, utcNow);
            return Shared.crucible.CrucibleRules.IsWhiteBag(item.ObjectId)
                ? white * ServerEvents.CrucibleWhiteChance(events, utcNow)
                : white;
        }

        // the stat (its index) each Potion of Max maxes. Life's and Mana's aren't here: they drop as
        // often whether it's maxed or not
        public static readonly Dictionary<string, int> MaxPotionStats = new Dictionary<string, int>
        {
            ["Potion of Max Attack"] = 2,
            ["Potion of Max Defense"] = 3,
            ["Potion of Max Speed"] = 4,
            ["Potion of Max Dexterity"] = 5,
            ["Potion of Max Vitality"] = 6,
            ["Potion of Max Wisdom"] = 7,
        };

        // a Potion of Max drops half as often for a character whose stat is at its highest already
        public static double MaxPotionRate(string item, Func<int, bool> maxed) =>
            item != null && MaxPotionStats.TryGetValue(item, out var stat) && maxed(stat) ? 0.5 : 1;

        // a boss's drops under a LootRate: that share of them, rounded up, picked at random
        public static List<Item> KeepShare(List<Item> drops, double share)
        {
            var keep = (int)Math.Ceiling(drops.Count * share - 1e-9);
            return drops.OrderBy(_ => Random.Shared.Next()).Take(keep).ToList();
        }

        public void Handle(Enemy enemy, TickTime time)
        {
            if (enemy.SpawnedByBehavior)
                return;

            var possDrops = new List<LootDef>();
            ExtraLootTables(possDrops, enemy);
            foreach (var i in this)
                i.Populate(possDrops);

            var pubDrops = new List<Item>();
            // half in the arenas: for a boss, half the items it rolls (Oryx 3, 4 and 5 at half the
            // chance too); for any other, half the chance
            var worldRate = enemy.World?.LootRate ?? 1;
            var share = worldRate < 1 && ArenaPools.LootHalvesItems(enemy) ? worldRate : 1;
            var rate = share < 1 ? ArenaPools.BossChanceRate(enemy, worldRate) : worldRate;

            foreach (var i in possDrops)
            {
                if (i.ItemType == ItemType.None)
                {
                    // we treat item names as soulbound never public loot
                    continue;
                }

                if (DropsInSoulboundBag(i.ItemType, i.Tier))
                    continue;
                
                var chance = Random.Shared.NextDouble();
                if (i.Threshold <= 0 && chance < Chance(i.Probabilty, 1, rate))
                {
                    var items = GetItems(i.ItemType, i.Tier);
                    var chosenTieredItem = Pick(items);
                    pubDrops.Add(chosenTieredItem);
                }
            }

            if (share < 1)
                pubDrops = KeepShare(pubDrops, share);
            if(pubDrops.Count > 0)
                ProcessPublic(pubDrops, enemy);

            // the hitters and the players who helped them (assist credit), each for their part
            var playersAvaliable = enemy.DamageCounter.GetLootCredit();
            if (playersAvaliable == null)
                return;

            // OnePlayerLoot: one roll for the kill, and the item to one of those past its threshold
            var lucky = new Dictionary<LootDef, Player>();
            foreach (var i in possDrops)
            {
                if (i.OnePlayer <= 0 || Random.Shared.NextDouble() >= Chance(i.OnePlayer, 1, rate * PetRate(enemy, i, worldRate)))
                    continue;
                var eligible = playersAvaliable.Where(t => t.Item1?.World != null && t.Item1.Client != null
                    && i.Threshold < Math.Round(t.Item2 / (double)enemy.DamageCounter.TotalDamage, 4)).ToArray();
                if (eligible.Length > 0)
                    lucky[i] = eligible[Random.Shared.Next(eligible.Length)].Item1;
            }

            var events = enemy.GameServer.Configuration.serverSettings.events;
            var potionAmount = ServerEvents.PotionAmount(events, DateTime.UtcNow);

            var privDrops = new Dictionary<Player, IList<Item>>();
            var shares = new Dictionary<Player, double>();
            // an Empowered realm event's kill (RealmManager.Empowered.cs): its line's Realmforged item
            // RealmLines.EmpoweredForged times as likely, without the Empowered loot boost on top
            var empoweredKill = enemy.World is WorldServer.core.worlds.impl.RealmWorld realm && realm.RealmManager != null
                && realm.RealmManager.EmpoweredKill(enemy);
            foreach (var tupPlayer in playersAvaliable)
            {
                var player = tupPlayer.Item1;
                if (player == null || player.World == null || player.Client == null)
                    continue;

                double enemyBoost = 0;
                if (enemy.IsRare) enemyBoost = .25;
                if (enemy.IsEpic) enemyBoost = .5;
                if (enemy.IsLegendary) enemyBoost = .75;
                enemyBoost += enemy.LootBoost;

                var dmgBoost = Math.Round(tupPlayer.Item2 / (double)enemy.DamageCounter.TotalDamage, 4);
                // only on weekends, as /boosts and the login message say (it applied every day)
                var wkndBoost = player.World.isWeekend ? player.Client.GameServer.Configuration.serverSettings.wkndBoost : 0;
                var eventBoost = player.Client.GameServer.Configuration.serverSettings.lootEvent;
                // the Hall of Champions' boards (in dungeons, the Weekly Dungeons board's too)
                var champion = player.Champion.Loot(!(player.World is RealmWorld));
                var boosts = LootBoosts.Total(player.LDBoostTime > 0, player.IsLegend, wkndBoost, eventBoost, champion, player.GuildBuffs.Loot);
                // the Hall of Champions' Crucible boards, on the Crucible's monsters (outside the boards' cap)
                if (player.World is WorldServer.core.worlds.impl.crucible.CrucibleWorld)
                    boosts += player.Champion.CrucibleLoot;
                var totalBoost = 1 + (boosts + dmgBoost + enemyBoost);
                // the Arena's Golden Idol: this player's loot as in a Golden wave, in full
                var full = player.ArenaFullLoot;
                var myRate = full ? 1 : rate;
                var myShare = full ? 1 : share;
                var myWorldRate = full ? 1 : worldRate;

                var gameData = enemy.GameServer.Resources.GameData;

                var drops = new List<Item>();
                foreach (var i in possDrops)
                {
                    var c = Random.Shared.NextDouble();

                    if (i.Threshold >= 0 && i.Threshold < Math.Round(tupPlayer.Item2 / (double)enemy.DamageCounter.TotalDamage, 4))
                    {
                        Item item = null;
                        if (i.ItemType != ItemType.None)
                        {
                            var items = GetItems(i.ItemType, i.Tier);
                            if (items != null)
                                item = Pick(items);
                        }
                        else if (i.UntieredPool)
                        {
                            item = PickUntieredItem();
                        }
                        else
                        {
                            if (!gameData.IdToObjectType.TryGetValue(i.Item, out var type))
                                continue;
                            if (!gameData.Items.TryGetValue(type, out item))
                                continue;
                        }

                        if (item == null)
                        {
                            player.SendError($"There was a error calculating the item roll for item: {i.Item}, please report this [#1]");
                            continue;
                        }

                        // a stat potion during an event (ServerEvents): its own chance and its amount
                        // multiplied, the boosts on top as for any drop; a white bag item's chance too
                        var potion = ServerEvents.IsStatPotion(item.ObjectId);
                        var seasonalDropKey = i.SeasonalKey == null ? null : SeasonalDropKey(enemy, player, i);
                        var itemChance = seasonalDropKey != null
                            && player.Client.GameServer.Database.Conn.KeyExists(seasonalDropKey)
                                ? i.RepeatProbability
                                : i.Probabilty;
                        var own = itemChance * EventRate(item, events, DateTime.UtcNow);
                        own *= MaxPotionRate(item.ObjectId, player.IsStatMaxed);
                        // Hard Mode: a white bag's item twice as likely, the Necromantic Relic 1.5 times
                        if (player.IsHardMode)
                            own *= core.HardModeRules.DropRate(item);
                        var forged = empoweredKill && item.Realmforged;
                        var probability = Chance(forged ? own * Shared.resources.RealmLines.EmpoweredForged : own,
                            forged ? totalBoost - enemy.LootBoost : totalBoost, myRate * PetRate(enemy, i, myWorldRate));

                        if (c >= probability && !(lucky.TryGetValue(i, out var luckyOne) && luckyOne == player))
                            continue;

                        if (seasonalDropKey != null)
                            player.Client.GameServer.Database.Conn.StringSet(
                                seasonalDropKey, 1, TimeSpan.FromDays(400), When.NotExists);

                        for (var n = potion ? potionAmount : 1; n > 0; n--)
                            drops.Add(item);
                    }
                }

                privDrops[player] = myShare < 1 ? KeepShare(drops, myShare) : drops;
                shares[player] = dmgBoost;
            }

            foreach (var priv in privDrops)
            {
                if (priv.Value.Count > 0)
                {
                    ProcessSoulbound(enemy, priv.Value, enemy.GameServer, shares[priv.Key], priv.Key);
                }
            }
        }

        private static string SeasonalDropKey(Enemy enemy, Player player, LootDef loot)
        {
            var seasonYear = enemy.World?.StageBossSeasonYear ?? DateTime.UtcNow.Year;
            return $"seasonal-drop:{loot.SeasonalKey}:{seasonYear}:{player.AccountId}";
        }

        // every pet (an item with a PermaPet activate, its generator) drops at this much of the
        // chance its monster's loot gives it, wherever it drops (tools/wiki_data.py reads this)
        public const double PetDropRate = 0.5;

        // a pet's generator drops at PetDropRate of its written chance, and under a LootRate (the
        // arenas) at ArenaPools.PetRate of that again; 1 for anything else
        private static double PetRate(Enemy enemy, LootDef def, double worldRate)
        {
            if (def.ItemType != ItemType.None || def.Item == null)
                return 1;
            var gameData = enemy.GameServer.Resources.GameData;
            if (!gameData.IdToObjectType.TryGetValue(def.Item, out var type) || !gameData.Items.TryGetValue(type, out var item))
                return 1;
            if (!Array.Exists(item.ActivateEffects, e => e.Effect == ActivateEffects.PermaPet))
                return 1;
            return worldRate < 1 ? PetDropRate * ArenaPools.PetRate : PetDropRate;
        }

        private static void ProcessPublic(IEnumerable<Item> drops, Enemy enemy)
        {
            var hitters = enemy.DamageCounter.GetHitters();

            var bag = GetBagType(drops, false);

            if (!enemy.GameServer.Resources.GameData.IdToObjectType.TryGetValue(bag, out var bagType))
            {
                Log.Error($"Unable to identify bag type: {bag}");
                return;
            }

            var idx = 0;
            var items = new Item[8];

            var ownerIds = Array.Empty<int>();
            foreach (var i in drops)
            {
                items[idx] = i;
                idx++;
                if (idx == 8)
                {
                    DropBag(enemy, ownerIds, bagType, items, false);
                    idx = 0;
                    items = new Item[8];
                    bagType = 0;
                }
            }

            if (idx > 0)
                DropBag(enemy, ownerIds, bagType, items, false);
        }

        private const int WhiteBag = 6;
        private static readonly int[] LOOT_BAG_WEIGHTS = [0, 1, 2, 3, 4, 5, 9, 6, 7, 8];

        // shiny: one of them is Shiny, so it's a white bag at least
        public static string GetBagType(IEnumerable<Item> loots, bool boosted, bool shiny = false)
        {
            var bagType = shiny ? WhiteBag : 0;
            foreach (var item in loots)
                bagType = LOOT_BAG_WEIGHTS[item.BagType] <= LOOT_BAG_WEIGHTS[bagType] ? bagType : item.BagType;

            var bag = $"Loot Bag {bagType}";
            if (boosted)
                bag += " Boost";
            return bag;
        }

        /// <summary>These items in the player's own bag where the enemy fell (the realm events'
        /// materials, Realmforge.Materials).</summary>
        public static void DropOwn(Enemy enemy, Player player, IList<Item> items)
        {
            if (items.Count > 0 && player?.Client != null)
                ProcessSoulbound(enemy, items, enemy.GameServer, 0, player);
        }

        private static void ProcessSoulbound(Enemy enemy, IEnumerable<Item> loots, GameServer gameServer, double share, params Player[] owners)
        {
            var player = owners[0] ?? null;
            var idx = 0;

            var boosted = owners.Length == 1 && player.LDBoostTime > 0;
            // a Hard Mode character's loot: its alone (HardModeRules)
            var bagChar = owners.Length == 1 && player != null ? HardModeRules.BagCharFor(player) : 0;
            // the untiered items among it that come out Shiny (ShinyDrops)
            var drops = loots.Select(i => (Item: i, Shiny: owners.Length == 1 ? ShinyDrops.Roll(player, i) : null)).ToList();
            var bag = GetBagType(drops.Select(d => d.Item), boosted, drops.Any(d => d.Shiny != null));

            if (!enemy.GameServer.Resources.GameData.IdToObjectType.TryGetValue(bag, out var bagType))
            {
                Log.Error($"Unable to identify bag type: {bag}");
                return;
            }

            var items = new Item[8];
            var datas = new ItemData[8];
            foreach (var (i, shiny) in drops)
            {
                if (player != null && (i.BagType == WhiteBag || shiny != null))
                    ShinyDrops.Announce(player, i, shiny, share, enemy.DamageCounter.AssistedBy(player));

                items[idx] = i;
                datas[idx] = shiny;
                idx++;

                if (idx == 8)
                {
                    DropBag(enemy, owners.Select(x => x.AccountId).ToArray(), bagType, items, boosted, bagChar, datas);
                    items = new Item[8];
                    datas = new ItemData[8];
                    idx = 0;
                }
            }

            if (idx > 0)
                DropBag(enemy, owners.Select(x => x.AccountId).ToArray(), bagType, items, boosted, bagChar, datas);
        }

        private static void DropBag(Enemy enemy, int[] owners, ushort bagType, Item[] items, bool boosted, int bagChar = 0, ItemData[] datas = null)
        {
            var container = new Container(enemy.GameServer, bagType, 120000, true);
            for (int j = 0; j < 8; j++)
            {
                if (items[j] != null && items[j].Quantity > 0 && items[j].QuantityLimit > 0)
                    container.Inventory.Data[j] = new ItemData()
                    {
                        Stack = items[j].Quantity,
                        MaxStack = items[j].QuantityLimit
                    };
                else if (datas?[j] != null)
                    container.Inventory.Data[j] = datas[j];
                container.Inventory[j] = items[j];
            }

            container.BagOwners = owners;
            container.BagChar = bagChar;
            container.Move(enemy.X + (float)((Random.Shared.NextDouble() * 2 - 1) * 0.5), enemy.Y + (float)((Random.Shared.NextDouble() * 2 - 1) * 0.5));
            container.Z = enemy.Z;
            enemy.World.EnterWorld(container);
        }
    }

    public class LootDef
    {
        public string Item;
        public double Probabilty;
        public double Threshold;
        public int Tier;
        public ItemType ItemType;
        public double OnePlayer;        // OnePlayerLoot: one player's sure chance
        public double RepeatProbability = -1;
        public string SeasonalKey;
        public bool UntieredPool;

        public LootDef(string item, double probabilty, double threshold, int tier = -1, ItemType itemType = ItemType.None)
        {
            Item = item;
            Probabilty = probabilty;
            Threshold = threshold;
            Tier = tier;
            ItemType = itemType;
        }
    }
}
