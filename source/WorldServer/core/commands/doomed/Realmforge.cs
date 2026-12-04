using System.Collections.Generic;
using System.Linq;
using Shared.database.character.inventory;
using Shared.database.leaderboard;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.impl.doomed;

namespace WorldServer.core.commands.doomed
{
    // The Realmforge, the Divine Forge's tab for the realm's signature lines (Shared/resources/
    // RealmLines.cs): it forges a line's UT from its event's core and Realmstone, the UT into its
    // Realmforged item in the form chosen, tempers that up to rank V, and switches its form. Every
    // material comes out of the forge storage (ForgeStorage.cs), which the realm's materials go
    // into as they're used, as the forge shards do. Nothing is random and nothing fails once paid.
    internal static class Realmforge
    {
        public const byte CraftUt = 0, CraftForged = 1, Temper = 2, Reform = 3;

        // Carries out one action (REALMFORGE): `type` the UT or Realmforged item to craft, `slot` the
        // inventory slot of the item it works on (the UT for a Realmforged, the Realmforged one to
        // temper or re-form), `form` the form chosen. Returns what went wrong, or null; `made` is
        // the item it made or changed.
        public static string Act(Player player, byte action, ushort type, byte slot, byte form, out ushort made)
        {
            made = 0;
            if (!DoomedEconomy.NearForge(player))
                return "Stand by the Divine Forge to use the Realmforge.";
            var data = player.GameServer.Resources.GameData;
            var inv = player.Inventory;
            var max = player.HasBackpack ? 20 : 12;
            switch (action)
            {
                case CraftUt:
                {
                    if (!data.Items.TryGetValue(type, out var ut) || RealmLines.OfItem(ut.ObjectId) is not { } line || line.Ut != ut.ObjectId)
                        return "The Realmforge doesn't make that.";
                    var free = Enumerable.Range(4, max - 4).FirstOrDefault(s => inv[s] == null, -1);
                    if (free < 0)
                        return "Your inventory is full: make room for it.";
                    var cost = Cost(line, RealmLines.UtCores, RealmLines.UtStone);
                    if (Missing(player, cost, RealmLines.UtFame) is { } missing)
                        return missing;
                    Pay(player, cost, RealmLines.UtFame);
                    inv[free] = ut;
                    inv.Data[free] = null;
                    made = ut.ObjectType;
                    Log(player, $"forged {ut.ObjectId}");
                    return null;
                }
                case CraftForged:
                {
                    if (!data.Items.TryGetValue(type, out var forged) || RealmLines.OfItem(forged.ObjectId) is not { } line || line.Forged != forged.ObjectId)
                        return "The Realmforge doesn't make that.";
                    if (slot >= max || inv[slot]?.ObjectId != line.Ut)
                        slot = (byte)Enumerable.Range(0, max).FirstOrDefault(s => inv[s]?.ObjectId == line.Ut, 255);
                    if (slot >= max)
                        return $"Bring a {Name(data, line.Ut)} in your inventory: it's forged from one.";
                    if (form > 1)
                        return "Choose one of its two forms.";
                    var cost = Cost(line, RealmLines.ForgedCores, RealmLines.ForgedStone);
                    if (Missing(player, cost, RealmLines.ForgedFame) is { } missing)
                        return missing;
                    Pay(player, cost, RealmLines.ForgedFame);
                    inv[slot] = forged;
                    inv.Data[slot] = new ItemData
                    {
                        ObjectId = forged.ObjectId,
                        Form = form == 1 ? 1 : null,
                        Forger = player.Name,
                    };
                    made = forged.ObjectType;
                    WeeklyStats.Count(DbWeeklyStats.Realmforged);
                    player.Stats.ReCalculateValues();
                    Log(player, $"forged {forged.ObjectId} ({line.FormNames[form]})");
                    return null;
                }
                case Temper:
                case Reform:
                {
                    if (slot >= max || inv[slot] is not { Realmforged: true } item || RealmLines.OfItem(item.ObjectId) is not { } line)
                        return "Choose a Realmforged item in your inventory.";
                    var itemData = inv.Data[slot] ?? new ItemData { ObjectId = item.ObjectId };
                    made = item.ObjectType;
                    if (action == Reform)
                    {
                        var cost = Cost(line, RealmLines.ReformCores, RealmLines.ReformStone);
                        if (Missing(player, cost, 0) is { } missing)
                            return missing;
                        Pay(player, cost, 0);
                        var copy = ItemData.CreateData(itemData.GetData());
                        copy.ObjectId ??= item.ObjectId;
                        copy.Form = itemData.FormIndex == 1 ? null : 1;
                        inv.Data[slot] = copy;
                        Log(player, $"re-formed {item.ObjectId} into {line.FormNames[copy.FormIndex]}");
                        return null;
                    }
                    var rank = itemData.TemperRank + 1;
                    if (rank > RealmLines.MaxTemper)
                        return "It's tempered as far as it goes.";
                    var (stone, cores, fame) = RealmLines.TemperCost(rank);
                    var temperCost = Cost(line, cores, stone);
                    if (RealmLines.TemperShard(rank, line) is { } shard)
                        temperCost[shard] = 1;
                    if (Missing(player, temperCost, fame) is { } short_)
                        return short_;
                    Pay(player, temperCost, fame);
                    var tempered = ItemData.CreateData(itemData.GetData());
                    tempered.ObjectId ??= item.ObjectId;
                    tempered.Temper = rank;
                    inv.Data[slot] = tempered;
                    WeeklyStats.Count(DbWeeklyStats.Tempered);
                    player.Stats.ReCalculateValues();
                    Log(player, $"tempered {item.ObjectId} to rank {rank}");
                    return null;
                }
            }
            return "The Realmforge doesn't know that.";
        }

        // ---- the materials ----

        // A boss died in a realm (DamageCounter.Death): only the 15 lines' event bosses
        // (RealmLines.OfBoss; not the Lucky gods, nor other quest monsters, nor a copy a behaviour
        // spawned) drop their event's Realmstone and core, as items in the own loot bag of each
        // player past RealmLines.Threshold of its health (their damage and assists: the loot's
        // credit). Used, they go into the forge storage (ForgeStorage.Store). Returns the line, if
        // it was an event's.
        public static RealmLine Materials(Enemy enemy, System.Tuple<Player, int>[] credit)
        {
            if (enemy.World is not RealmWorld realm || credit == null || credit.Length == 0 || enemy.SpawnedByBehavior)
                return null;
            var line = RealmLines.OfBoss(enemy.ObjectDesc.IdName);
            if (line == null)
                return null;
            var bounty = RealmLines.Bounty(System.DateTime.UtcNow) == line;
            var empowered = realm.RealmManager != null && realm.RealmManager.EmpoweredKill(enemy);
            var data = enemy.GameServer.Resources.GameData;
            Item ItemOf(string id) => data.IdToObjectType.TryGetValue(id, out var t) && data.Items.TryGetValue(t, out var it) ? it : null;
            var stoneItem = ItemOf(RealmLines.Realmstone);
            var coreItem = ItemOf(line.Core);
            var need = enemy.MaxHealth * RealmLines.Threshold;
            var rand = System.Random.Shared;
            int Roll(double mean) => (int)mean + (rand.NextDouble() < mean - (int)mean ? 1 : 0);
            foreach (var share in credit)
            {
                var (player, dealt) = (share.Item1, share.Item2);
                if (player?.Client?.Account == null || dealt < need)
                    continue;
                var (s, c) = RealmLines.PerKill(line, bounty, empowered);
                int stone = Roll(s), cores = Roll(c);
                var drops = new List<Item>();
                for (var n = 0; n < stone && stoneItem != null; n++)
                    drops.Add(stoneItem);
                for (var n = 0; n < cores && coreItem != null; n++)
                    drops.Add(coreItem);
                // in the bag, without a word (the bag shows what came)
                WorldServer.logic.loot.Loot.DropOwn(enemy, player, drops);
                realm.RealmManager?.EventHelped(player, line.Core);
                if (empowered)
                    player.Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.EmpoweredKill) { Name = enemy.ObjectDesc.IdName });
            }
            return line;
        }

        // A realm closed: everyone still in it who helped with its events gets its cache, by how
        // many (RealmLines.CloseCache): a core of each event (a starter event's, one of the realm's
        // lines at random) and Infernal and Ascended forge shards of random kinds.
        public static void CloseCaches(RealmWorld realm, Dictionary<int, List<string>> helped)
        {
            var rand = System.Random.Shared;
            string[] kinds = { "Weapon", "Ability", "Armor", "Accessory" };
            foreach (var player in realm.Players.Values)
            {
                if (player.Client?.Account == null || !helped.TryGetValue(player.AccountId, out var kills))
                    continue;
                var events = RealmLines.HelpedEvents(kills);
                if (events.Count == 0)
                    continue;
                var (cores, infernal, ascended) = RealmLines.CloseCache(events.Count);
                var given = new Dictionary<string, int>();
                void Give(string id)
                {
                    given.TryGetValue(id, out var n);
                    given[id] = n + 1;
                }
                for (var i = 0; i < cores; i++)
                    Give(events[i] ?? RealmLines.All[rand.Next(RealmLines.All.Length)].Core);
                for (var i = 0; i < infernal; i++)
                    Give($"Infernal {kinds[rand.Next(kinds.Length)]} Shard");
                for (var i = 0; i < ascended; i++)
                    Give($"Ascended {kinds[rand.Next(kinds.Length)]} Shard");
                foreach (var g in given)
                    ForgeStorage.Add(player, g.Key, g.Value);
                var shards = infernal + ascended == 0 ? ""
                    : $", {(infernal > 0 ? $"{infernal} Infernal" : "")}{(infernal > 0 && ascended > 0 ? " and " : "")}{(ascended > 0 ? $"{ascended} Ascended" : "")} shard{(infernal + ascended == 1 ? "" : "s")}";
                player.SendInfo($"The realm's cache: {cores} core{(cores == 1 ? "" : "s")}{shards} into your forge storage, for the {events.Count} event{(events.Count == 1 ? "" : "s")} you helped with.");
                Log(player, $"close cache for {events.Count} events: {string.Join(", ", given.Select(g => $"{g.Value} {g.Key}"))}");
            }
        }

        // the materials a recipe takes from the forge storage
        public static Dictionary<string, int> Cost(RealmLine line, int cores, int stone)
        {
            var cost = new Dictionary<string, int>();
            if (cores > 0)
                cost[line.Core] = cores;
            if (stone > 0)
                cost[RealmLines.Realmstone] = stone;
            return cost;
        }

        private static string Missing(Player player, Dictionary<string, int> cost, int fame)
        {
            var counts = ForgeStorage.Counts(player);
            var data = player.GameServer.Resources.GameData;
            var short_ = cost.Where(c => ForgeStorage.Index(c.Key) < 0 || counts[ForgeStorage.Index(c.Key)] < c.Value)
                .Select(c => $"{c.Value - (ForgeStorage.Index(c.Key) < 0 ? 0 : counts[ForgeStorage.Index(c.Key)])} more {Name(data, c.Key)}")
                .ToList();
            if (short_.Count > 0)
                return $"Your forge storage needs {string.Join(", ", short_)}.";
            if (player.CurrentFame < fame)
                return $"You need {fame} fame.";
            return null;
        }

        private static void Pay(Player player, Dictionary<string, int> cost, int fame)
        {
            ForgeStorage.Take(player, cost);
            if (fame <= 0)
                return;
            // taken at once, so a second forge before the database answers can't spend it again
            player.CurrentFame -= fame;
            DoomedWorlds.GiveFame(player, -fame, source: "realmforge");
        }

        private static string Name(Shared.resources.XmlData data, string id) =>
            data.IdToObjectType.TryGetValue(id, out var t) && data.Items.TryGetValue(t, out var item) ? item.DisplayName : id;

        private static void Log(Player player, string what) =>
            WorldServer.utils.StaticLogger.Instance.Info($"Realmforge: <{player.Name} {player.AccountId}> {what}");
    }
}
