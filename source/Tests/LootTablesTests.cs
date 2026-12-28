using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Shared.crucible;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.resurrection;
using WorldServer.logic;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    // tools/loot_tables.json, what the wiki's loot calculator (tools/wiki_loot.py) works from: every
    // monster's drops, the tier pools and the rules they're rolled by, as the server itself builds
    // them. The test fails when the game's loot no longer matches the file; write it again with
    //   BSK_WRITE_LOOT=1 dotnet test source/Tests --filter LootTables
    // BSK_LOOT_CHECK=<file> writes what the server's own functions make of every drop with a few
    // setups, for tools/check_loot.js to compare the calculator's with.
    [Collection("BehaviorDb")]
    public class LootTablesTests
    {
        private static readonly JsonSerializerOptions Plain = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        // The realm set pieces' chests stood empty: their lists were never kept, and a tier roll has no
        // item name to look up.
        [Fact]
        public void SetPieceChestsHoldWhatTheyList()
        {
            Assert.NotNull(Game.Value.Data);   // the tier pools
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            var chests = typeof(GameServer).Assembly.GetTypes()
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                .Where(f => f.FieldType == typeof(ChestLoot)).ToList();
            Assert.NotEmpty(chests);
            foreach (var field in chests)
            {
                var chest = (ChestLoot)field.GetValue(null);
                var held = Enumerable.Range(0, 200).Select(n => chest.CalculateItems(server, new Random(n), 3, 8).ToList()).ToList();
                Assert.All(held, items => Assert.InRange(items.Count, 0, 7));
                Assert.DoesNotContain(null, held.SelectMany(i => i));
                Assert.InRange(held.Average(i => i.Count), 1.5, 5);
            }

            var one = new ChestLoot(new TierLoot(5, ItemType.Weapon)).CalculateItems(server, new Random(1), 3, 8);
            Assert.Equal(5, Assert.Single(one).Tier);
        }

        private sealed class Row
        {
            public LootDef Def;
            public string Season;
            public bool Winter;
        }

        private static readonly Lazy<(XmlData Data, SortedDictionary<string, List<Row>> Loot, HashSet<string> Empowered, Dictionary<string, List<(Item Item, double Weight)>> Pools)> Game = new(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            typeof(GameServer).GetProperty(nameof(GameServer.BehaviorDb)).SetValue(server, db);
            Loot.Initialize(server);
            db.Initialize();
            Loot.InitializeUntieredPool(server);
            var data = res.GameData;

            // the bosses a relic raises: their relic, and their Empowered forms
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
            var byBoss = (IDictionary)typeof(BossResurrection).GetField("ByBoss", hidden | BindingFlags.Public).GetValue(null);
            var relicThreshold = (double)typeof(BossResurrection).GetField("_relicThreshold", hidden).GetValue(null);
            var empowered = new HashSet<string>();
            foreach (var info in byBoss.Values)
            {
                var type = (ushort)info.GetType().GetField("EmpoweredType").GetValue(info);
                empowered.Add(data.ObjectDescs[type].IdName);
            }

            var loot = new SortedDictionary<string, List<Row>>(StringComparer.Ordinal);
            foreach (var (type, def) in db.Definitions)
            {
                if (!data.ObjectDescs.TryGetValue(type, out var desc))
                    continue;
                var rows = new List<Row>();
                foreach (var drop in def.Item2 ?? new Loot())
                {
                    var defs = new List<LootDef>();
                    if (drop is SeasonalThreshold seasonal)
                        defs.AddRange(seasonal.Drops);
                    else
                        drop.Populate(defs);
                    rows.AddRange(defs.Select(d => new Row { Def = d, Season = (drop as SeasonalThreshold)?.Season }));
                }
                // Loot.ExtraLootTables
                if (desc.HealthBarBoss)
                    rows.AddRange(Loot.WinterBossDrops.Select(w => new Row { Def = new LootDef(w.Item, w.Chance, 0.01), Winter = true }));
                if (byBoss.Contains(type))
                    rows.Add(new Row { Def = new LootDef(BossResurrection.RelicId, BossResurrection.RelicChance(null, DateTime.UtcNow), relicThreshold) });
                // an item that isn't in the game's data never drops; nor does one with no chance
                rows.RemoveAll(r => r.Def.Item != null && !data.IdToObjectType.ContainsKey(r.Def.Item)
                    || r.Def.Probabilty <= 0 && r.Def.OnePlayer <= 0);
                if (rows.Count > 0)
                    loot[desc.IdName] = rows;
            }

            // the pools a tier drop picks from (the statics other tests may have filled too: once each)
            var pools = new Dictionary<string, List<(Item, double)>>();
            var items = (Dictionary<ItemType, Dictionary<int, List<Item>>>)typeof(Loot).GetField("Items", hidden).GetValue(null);
            foreach (var (kind, tiers) in items)
                foreach (var (tier, list) in tiers.Where(t => t.Key >= 0))
                    pools[$"{kind} {tier}"] = list.GroupBy(i => i.ObjectId).Select(g => g.Last())
                        .Select(i => (i, TierLoot.ExtraPoolItems.TryGetValue(i.ObjectId, out var e) ? e.Weight : 1)).ToList();
            pools["Untiered"] = (List<(Item, double)>)typeof(Loot).GetField("ChristmasUntieredItems", hidden).GetValue(null);
            return (data, loot, empowered, pools);
        });

        private static readonly double EmpoweredBoost = new Empowered(null, EmpoweredRole.Part).LootBoost;

        private static string PoolOf(LootDef d) => d.UntieredPool ? "Untiered" : d.ItemType != ItemType.None ? $"{d.ItemType} {d.Tier}" : null;

        private static Item ItemOf(string id) => Game.Value.Data.Items[Game.Value.Data.IdToObjectType[id]];

        private static bool IsPet(Item item) => Array.Exists(item.ActivateEffects, e => e.Effect == ActivateEffects.PermaPet);

        // "s" a stat potion, "p" a pet, "c" a Crucible champion's white bag, "r" the relic, "f" Realmforged, "u" untiered
        private static string Flags(Item i) => (ServerEvents.IsStatPotion(i.ObjectId) ? "s" : "") + (IsPet(i) ? "p" : "")
            + (CrucibleRules.IsWhiteBag(i.ObjectId) ? "c" : "") + (i.ObjectId == BossResurrection.RelicId ? "r" : "")
            + (i.Realmforged ? "f" : "") + (i.Tier < 0 ? "u" : "");

        private static string Text()
        {
            var (data, loot, empowered, pools) = Game.Value;
            var used = loot.Values.SelectMany(r => r).Select(r => PoolOf(r.Def)).Where(p => p != null).ToHashSet();
            var items = new SortedDictionary<string, Item>(StringComparer.Ordinal);
            foreach (var id in loot.Values.SelectMany(r => r).Select(r => r.Def.Item).Where(i => i != null))
                items[id] = ItemOf(id);
            foreach (var pool in used)
                if (pools.TryGetValue(pool, out var list))
                    foreach (var (item, _) in list)
                        items[item.ObjectId] = item;

            string J(object o) => JsonSerializer.Serialize(o, Plain);
            var s = new StringBuilder("{\n");
            s.Append("\"_\": \"Written by source/Tests/LootTablesTests.cs (BSK_WRITE_LOOT=1); don't edit\",\n");
            s.Append("\"rules\": ").Append(J(new SortedDictionary<string, object>
            {
                ["petDropRate"] = Loot.PetDropRate,
                ["arenaShare"] = WorldServer.core.worlds.impl.ArenaPools.LootRate,
                ["arenaPets"] = WorldServer.core.worlds.impl.ArenaPools.PetRate,
                ["maxedPotionRate"] = 0.5,
                ["maxPotions"] = Loot.MaxPotionStats,
                ["lootDrop"] = LootBoosts.LootDrop,
                ["legend"] = LootBoosts.Legend,
                ["championCap"] = Shared.champions.ChampionBoards.LootCap,
                ["guild"] = new[] { 1, 2, 3, 4 }.Select(l => Shared.database.guild.GuildHalls.BuffsOf(l).Loot).ToArray(),
                ["hardWhite"] = HardMode.WhiteBagMultiplier,
                ["hardRelic"] = HardMode.RelicMultiplier,
                ["assistShare"] = AssistCredit.MaxShare,
                ["empoweredBoost"] = EmpoweredBoost,
                ["empoweredForged"] = RealmLines.EmpoweredForged,
                ["realmThreshold"] = RealmLines.Threshold,
                ["bagRank"] = (int[])typeof(Loot).GetField("LOOT_BAG_WEIGHTS", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null),
            })).Append(",\n");
            // what a realm event's boss gives besides its loot (Realmforge.Materials): [item, how many a kill]
            s.Append("\"realm\": ").Append(J(new SortedDictionary<string, object>(RealmLines.All.SelectMany(l => l.Bosses.Select(b => (b, l)))
                .ToDictionary(p => p.b, p => (object)new object[]
                {
                    new object[] { RealmLines.Realmstone, Math.Round(RealmLines.PerKill(p.l, false).Stone, 6) },
                    new object[] { p.l.Core, Math.Round(RealmLines.PerKill(p.l, false).Cores, 6) },
                }), StringComparer.Ordinal))).Append(",\n");
            // the Arena's bosses, which drop half the items there (ArenaPools.LootHalvesItems)
            s.Append("\"arena\": ").Append(J(WorldServer.core.worlds.impl.ArenaRounds.AllBosses.Distinct().Where(loot.ContainsKey).OrderBy(b => b, StringComparer.Ordinal))).Append(",\n");
            s.Append("\"empowered\": ").Append(J(empowered.OrderBy(e => e, StringComparer.Ordinal))).Append(",\n");
            s.Append("\"items\": {\n").AppendJoin(",\n", items.Select(i => $"{J(i.Key)}: {J(new object[] { i.Value.BagType, Flags(i.Value) })}")).Append("\n},\n");
            s.Append("\"pools\": {\n").AppendJoin(",\n", used.Where(pools.ContainsKey).OrderBy(p => p, StringComparer.Ordinal).Select(p =>
                $"{J(p)}: {J(pools[p].OrderBy(i => i.Item.ObjectId, StringComparer.Ordinal).Select(i => new object[] { i.Item.ObjectId, i.Weight }))}")).Append("\n},\n");
            // Loot.WinterBossDrops, what every boss with a health bar drops too in January and May
            s.Append("\"winter\": ").Append(J(new { months = new[] { 1, 5 }, threshold = 0.01, loot = Loot.WinterBossDrops.Select(w => new object[] { w.Item, w.Chance }),
                bosses = loot.Where(m => m.Value.Any(r => r.Winter)).Select(m => m.Key) })).Append(",\n");
            // a drop: [item, or #pool, its chance, the share of the damage it needs, and what else there is to it]
            s.Append("\"monsters\": {\n").AppendJoin(",\n", loot.Select(m => $"{J(m.Key)}: {J(m.Value.Where(r => !r.Winter).Select(r =>
            {
                var row = new List<object> { r.Def.Item ?? "#" + PoolOf(r.Def), Math.Round(r.Def.Probabilty, 8), Math.Round(r.Def.Threshold, 8) };
                var more = new SortedDictionary<string, object>();
                if (r.Season != null) more["season"] = r.Season;
                if (r.Def.OnePlayer > 0) more["one"] = r.Def.OnePlayer;
                if (r.Def.SeasonalKey != null) more["repeat"] = r.Def.RepeatProbability;
                if (more.Count > 0) row.Add(more);
                return row;
            }))}")).Append("\n}\n}\n");
            return s.ToString();
        }

        private static string FileHere([CallerFilePath] string here = null) =>
            Path.Combine(Path.GetDirectoryName(here), "..", "..", "tools", "loot_tables.json");

        [Fact]
        public void TheWikisLootTablesAreTheGames()
        {
            var now = Text();
            var path = FileHere();
            if (Environment.GetEnvironmentVariable("BSK_WRITE_LOOT") == "1")
            {
                File.WriteAllText(path, now);
                return;
            }
            var then = File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n") : "";
            if (then == now)
                return;
            var old = then.Split('\n').ToHashSet();
            var changed = now.Split('\n').Where(l => !old.Contains(l)).Select(l => l.Length > 60 ? l[..60] + "..." : l).Take(8);
            Assert.Fail("The game's loot changed and tools/loot_tables.json (the wiki's loot calculator) didn't. Write it again: "
                + "BSK_WRITE_LOOT=1 dotnet test source/Tests --filter LootTables. Changed: " + string.Join(" | ", changed));
        }

        // every seasonal drop is in it whatever the month, and every pool a drop picks from has items
        [Fact]
        public void NothingIsLeftOut()
        {
            var (_, loot, _, pools) = Game.Value;
            var rows = loot.Values.SelectMany(r => r).ToList();
            var seasonal = rows.Where(r => r.Season != null).Select(r => r.Def.Item).ToHashSet();
            Assert.Empty(SeasonalThreshold.Items.Except(seasonal));
            Assert.Empty(rows.Select(r => PoolOf(r.Def)).Where(p => p != null).Distinct().Where(p => !pools.TryGetValue(p, out var l) || l.Count == 0));
        }

        // BSK_LOOT_CHECK=<file>: each drop's chance for a few players, put together from the server's
        // functions in the order Loot.Handle uses them
        [Fact]
        public void WriteTheChancesToCheck()
        {
            var path = Environment.GetEnvironmentVariable("BSK_LOOT_CHECK");
            if (string.IsNullOrEmpty(path))
                return;
            var (_, loot, empowered, pools) = Game.Value;
            var now = DateTime.UtcNow;
            var winter = new ServerEvent { name = "Test", start = now.AddDays(-1), end = now.AddDays(1), whiteChance = 1.5, relicChance = 1.5, potionChance = 2, crucibleWhiteChance = 2 };
            var setups = new (double Share, bool Potion, bool Legend, double Weekend, double Champion, int Guild, double Glow, bool Hard, bool Maxed, ServerEvent[] Events)[]
            {
                (1, false, false, 0, 0, 0, 0, false, false, null),
                (0.2, true, true, 0.3, 0.04, 4, 0, false, true, null),
                (0.03, false, false, 0.3, 0.02, 2, 0.75, true, false, new[] { winter }),
                (0.0049, true, false, 0, 0, 1, 0.25, true, true, new[] { winter }),
            };
            using var file = new StreamWriter(path);
            foreach (var (monster, rows) in loot)
                foreach (var r in rows)
                    file.WriteLine(monster + "\t" + (r.Winter ? "winter" : r.Def.Item ?? "#" + PoolOf(r.Def)) + "\t" + string.Join("\t", setups.Select(s =>
                    {
                        var share = Math.Round(s.Share, 4);
                        if (!(r.Def.Threshold < share))
                            return "0";
                        var boost = 1 + LootBoosts.Total(s.Potion, s.Legend, s.Weekend, 0, s.Champion, Shared.database.guild.GuildHalls.BuffsOf(s.Guild).Loot)
                            + share + s.Glow + (empowered.Contains(monster) ? EmpoweredBoost : 0);
                        double Of(Item item)
                        {
                            var own = item.ObjectId == BossResurrection.RelicId ? BossResurrection.RelicChance(s.Events, now) : r.Def.Probabilty;
                            own *= Loot.EventRate(item, s.Events, now) * Loot.MaxPotionRate(item.ObjectId, _ => s.Maxed);
                            if (s.Hard)
                                own *= HardModeRules.DropRate(item);
                            return Loot.Chance(own, boost, r.Def.Item != null && IsPet(item) ? Loot.PetDropRate : 1);
                        }
                        var pool = PoolOf(r.Def);
                        var chance = pool == null ? Of(ItemOf(r.Def.Item))
                            : pools[pool].Sum(i => Of(i.Item) * i.Weight) / pools[pool].Sum(i => i.Weight);
                        return chance.ToString("R", CultureInfo.InvariantCulture);
                    })));
        }
    }
}
