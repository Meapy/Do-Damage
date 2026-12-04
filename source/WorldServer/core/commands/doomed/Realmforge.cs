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

        // A boss died in a realm (DamageCounter.Death): its event's Realmstone and core straight into
        // the forge storage of each player past RealmLines.Threshold of its health (their damage
        // and assists: the loot's credit), and Realm 2's quest monsters' chances of them. Returns
        // the line, if it was an event's.
        public static RealmLine Materials(Enemy enemy, System.Tuple<Player, int>[] credit)
        {
            if (enemy.World is not RealmWorld realm || credit == null || credit.Length == 0)
                return null;
            var id = enemy.ObjectDesc.IdName;
            var line = RealmLines.OfBoss(id);
            var stoneOnly = RealmLines.StoneOnly.Contains(id);
            var realm2 = realm is Realm2World;
            var questOnly = line == null && !stoneOnly && realm2 && enemy.ObjectDesc.Quest;
            if (line == null && !stoneOnly && !questOnly)
                return null;
            var bounty = line != null && RealmLines.Bounty(System.DateTime.UtcNow) == line;
            var empowered = line != null && realm.RealmManager != null && realm.RealmManager.EmpoweredKill(enemy);
            var need = enemy.MaxHealth * RealmLines.Threshold;
            var rand = System.Random.Shared;
            int Roll(double mean) => (int)mean + (rand.NextDouble() < mean - (int)mean ? 1 : 0);
            foreach (var share in credit)
            {
                var (player, dealt) = (share.Item1, share.Item2);
                if (player?.Client?.Account == null || dealt < need)
                    continue;
                int stone, cores = 0;
                string core = line?.Core;
                if (questOnly)
                {
                    stone = rand.NextDouble() < RealmLines.Realm2Stone ? 1 : 0;
                    if (rand.NextDouble() < RealmLines.Realm2Core)
                    {
                        core = RealmLines.All[rand.Next(RealmLines.All.Length)].Core;
                        cores = 1;
                    }
                }
                else if (stoneOnly)
                    stone = 1;
                else
                {
                    var (s, c) = RealmLines.PerKill(line, realm2, bounty, empowered);
                    stone = Roll(s);
                    cores = Roll(c);
                }
                var got = new List<string>();
                if (stone > 0 && ForgeStorage.Add(player, RealmLines.Realmstone, stone) is var a && a > 0)
                    got.Add($"{a} Realmstone");
                if (cores > 0 && core != null && ForgeStorage.Add(player, core, cores) is var b && b > 0)
                    got.Add($"{b} {Name(player.GameServer.Resources.GameData, core)}");
                if (got.Count > 0)
                    player.RealmLootFx(new WorldServer.core.structures.Position(enemy.X, enemy.Y), stone + cores, line);
                if (got.Count > 0)
                    player.SendInfo($"Into your forge storage: {string.Join(", ", got)}{Doubled(bounty, empowered)}.");
                if (line != null || stoneOnly)
                    realm.RealmManager?.EventHelped(player, core);
            }
            return line;
        }

        // what doubled the cores, said after them
        private static string Doubled(bool bounty, bool empowered) =>
            bounty && empowered ? " (today's bounty and Empowered: four times the cores)"
            : bounty ? " (today's bounty: double cores)"
            : empowered ? " (Empowered: double cores)" : "";

        // A realm closed: everyone still in it who helped with RealmLines.CacheEvents of its events
        // gets its cache, Realmstone and cores of the events they helped with.
        public static void CloseCaches(RealmWorld realm, Dictionary<int, List<string>> helped)
        {
            var rand = System.Random.Shared;
            foreach (var player in realm.Players.Values)
            {
                if (player.Client?.Account == null || !helped.TryGetValue(player.AccountId, out var events) || events.Count < RealmLines.CacheEvents)
                    continue;
                var cores = events.Where(c => c != null).ToList();
                ForgeStorage.Add(player, RealmLines.Realmstone, RealmLines.CacheStone);
                for (var i = 0; i < RealmLines.CacheCores && cores.Count > 0; i++)
                    ForgeStorage.Add(player, cores[rand.Next(cores.Count)], 1);
                player.SendInfo($"The realm's cache: {RealmLines.CacheStone} Realmstone{(cores.Count > 0 ? $" and {RealmLines.CacheCores} cores" : "")} into your forge storage, for the {events.Count} events you helped with.");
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
