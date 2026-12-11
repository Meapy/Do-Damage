using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.worlds.impl;
using Xunit;

namespace Tests
{
    // The Arena's Season 3 stages (ArenaStages, ArenaStager) on its floating ring (Arena Sky.jm).
    // BSK_STAGE_DUMP=<folder> writes each stage as text (.: floor, *: accent, ~: lava, w: deep
    // water, s: shallows, i: ice, P: pillar, space: sky), quicker to look at than a run in game.
    public class ArenaSeason3Tests
    {
        private static readonly Lazy<XmlData> Data = new(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // the ring's floor in the map, as offsets from its middle: what joins the middle within
        // ArenaStages.OwnRadius (DoomedBattleArena.MakeMorph); and the terrace's ground beyond
        private static readonly Lazy<HashSet<(int, int)>> RingFloor = new(() =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "Arena Sky.jm");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            var (w, h) = (root.GetProperty("width").GetInt32(), root.GetProperty("height").GetInt32());
            var dict = root.GetProperty("dict").EnumerateArray().Select(e => e.TryGetProperty("ground", out var g) ? g.GetString() : null).ToArray();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(root.GetProperty("data").GetString())), CompressionMode.Decompress);
            using var buf = new MemoryStream();
            z.CopyTo(buf);
            var bytes = buf.ToArray();
            string GroundAt(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? null : dict[(bytes[(y * w + x) * 2] << 8) | bytes[(y * w + x) * 2 + 1]];
            // the middle: between the Oryx Doors (as DoomedBattleArena.FindGates)
            var (mx, my) = (62, 66);
            var owned = new HashSet<(int, int)> { (0, 0) };
            var todo = new Queue<(int, int)>(owned);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (ArenaStages.Owned(q.Item1, q.Item2) && !owned.Contains(q) && GroundAt(mx + q.Item1, my + q.Item2) != null)
                    {
                        owned.Add(q);
                        todo.Enqueue(q);
                    }
            }
            Terrace = q => GroundAt(mx + q.Item1, my + q.Item2) != null;
            return owned;
        });

        private static Func<(int, int), bool> Terrace;

        private static bool Walkable(XmlData data, Dictionary<(int, int), WorldServer.logic.behaviors.ArenaForms.Look> layout, (int, int) k, bool hurtingToo = false)
        {
            if (!layout.TryGetValue(k, out var look) || look.Obj != null)
                return false;
            var tile = data.Tiles[data.IdToTileType[look.Ground]];
            return !tile.NoWalk && (hurtingToo || !tile.Damaging);
        }

        public static IEnumerable<object[]> Stages => ArenaStages.All.Select(s => new object[] { s });

        [Theory]
        [MemberData(nameof(Stages))]
        public void NothingOpensToTheSky(ArenaStage stage)
        {
            var layout = ArenaStages.Layout(stage);
            var holes = RingFloor.Value.Where(k => !layout.ContainsKey(k)).ToList();
            Assert.True(holes.Count == 0, $"{stage}: {holes.Count} squares left to the sky, as {holes.FirstOrDefault()}");
        }

        [Theory]
        [MemberData(nameof(Stages))]
        public void ItsGroundsAndPillarsAreInTheGame(ArenaStage stage)
        {
            var data = Data.Value;
            foreach (var look in ArenaStages.Layout(stage).Values)
            {
                Assert.True(data.IdToTileType.ContainsKey(look.Ground), $"{stage}: no ground {look.Ground}");
                if (look.Obj != null)
                    Assert.True(data.IdToObjectType.ContainsKey(look.Obj), $"{stage}: no object {look.Obj}");
            }
        }

        [Theory]
        [MemberData(nameof(Stages))]
        public void ItKeepsTheDaisAndWhatStandsOnIt(ArenaStage stage)
        {
            var data = Data.Value;
            var layout = ArenaStages.Layout(stage);
            for (var dy = -6; dy <= 6; dy++)
                for (var dx = -6; dx <= 6; dx++)
                    if (Math.Sqrt(dx * dx + dy * dy) <= ArenaStages.DaisRadius && !Walkable(data, layout, (dx, dy)))
                        Assert.Fail($"{stage}: the dais's square {dx},{dy} isn't plain floor");
            // the chests (ArenaPools.ChestOffset south of the middle, a square either side)
            Assert.True(Walkable(data, layout, (-1, ArenaPools.ChestOffset)) && Walkable(data, layout, (1, ArenaPools.ChestOffset)));
        }

        [Theory]
        [MemberData(nameof(Stages))]
        public void ItLiesOnTheRingsFloorAndLeavesRoomToFight(ArenaStage stage)
        {
            var data = Data.Value;
            var layout = ArenaStages.Layout(stage);
            var ring = RingFloor.Value;
            var outside = layout.Keys.Where(k => !ring.Contains(k)).ToList();
            if (outside.Count > 0)
                Assert.Fail($"{stage}: {outside.Count} squares off the ring's floor, as {outside[0]}");
            // monsters spawn within 22 of the middle (DoomedBattleArena.SpawnRadius) on floor that doesn't hurt
            var spawnable = layout.Keys.Count(k => k.Item1 * k.Item1 + k.Item2 * k.Item2 <= 22 * 22 && Walkable(data, layout, k));
            Assert.True(spawnable >= 250, $"{stage}: only {spawnable} squares to spawn on");
            // the Oryxes beside the middle (BesideMiddle, 8 squares out) stand on floor within 2 of it
            foreach (var (sx, sy) in new[] { (-8, 0), (8, 0), (0, -8), (0, 8) })
                Assert.True(layout.Keys.Any(k => Math.Abs(k.Item1 - sx) <= 2 && Math.Abs(k.Item2 - sy) <= 2 && Walkable(data, layout, k)),
                    $"{stage}: no floor near {sx},{sy}");
        }

        [Theory]
        [MemberData(nameof(Stages))]
        public void ItsCausewaysMeetTheGateways(ArenaStage stage)
        {
            var layout = ArenaStages.Layout(stage);
            _ = RingFloor.Value;
            var edge = (int)ArenaStages.OwnRadius;
            foreach (var (ux, uy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                Assert.True(Walkable(Data.Value, layout, (ux * edge, uy * edge)), $"{stage}: no causeway out to the gateway at {ux * edge},{uy * edge}");
                Assert.True(Terrace((ux * (edge + 1), uy * (edge + 1))), $"the map has no way on past {ux * edge},{uy * edge}");
            }
        }

        [Fact]
        public void StagesComeInDifferentSizes()
        {
            // how far out each stage's own shape reaches (its causeways and the lava aside)
            var sizes = ArenaStages.All.Select(s => ArenaStages.Layout(s).Where(kv => kv.Value.Ground != ArenaStages.Fill && (Math.Abs(kv.Key.Item1) > ArenaStages.CausewayHalf && Math.Abs(kv.Key.Item2) > ArenaStages.CausewayHalf))
                .Max(kv => Math.Sqrt(kv.Key.Item1 * kv.Key.Item1 + kv.Key.Item2 * kv.Key.Item2))).ToList();
            Assert.True(sizes.Max() - sizes.Min() >= 8, string.Join(", ", sizes));
        }

        [Fact]
        public void StagesGetHarderAndDontRepeatTooSoon()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var stager = new ArenaStager(new Random(seed));
                Assert.Equal(ArenaStage.ProvingGround, stager.ForWave(1));
                Assert.Equal(ArenaStage.ProvingGround, stager.ForWave(10));
                var stages = Enumerable.Range(0, 12).Select(stager.Stage).ToList();
                for (var i = 1; i < stages.Count; i++)
                {
                    var tier = ArenaStages.Tier(stages[i]);
                    var first = ArenaStages.FirstWave(i);
                    var want = first <= 30 ? new[] { 1 } : first <= 50 ? new[] { 2 } : first <= 70 ? new[] { 3 } : new[] { 2, 3 };
                    if (!want.Contains(tier))
                        Assert.Fail($"seed {seed}: waves {first}+ drew {stages[i]} (tier {tier})");
                    if (stages[i] == stages[i - 1])
                        Assert.Fail($"seed {seed}: {stages[i]} twice running at waves {first}");
                }
                // waves 11 to 30 are two of tier 1's three, never the same twice
                Assert.NotEqual(stages[1], stages[2]);
                Assert.Equal(stages[1], stager.ForWave(11));
                Assert.Equal(stages[1], stager.ForWave(20));
                Assert.Equal(stages[2], stager.ForWave(21));
            }
        }

        [Fact]
        public void StagesAreFoundByName()
        {
            Assert.Equal(ArenaStage.MoltenCross, ArenaStages.Parse("molten cross"));
            Assert.Equal(ArenaStage.MoltenCross, ArenaStages.Parse("MoltenCross"));
            Assert.Equal(ArenaStage.ProvingGround, ArenaStages.Parse("The Proving Ground"));
            Assert.Equal(ArenaStage.ShatteredCrown, ArenaStages.Parse("crown"));
            Assert.Null(ArenaStages.Parse("nothing"));
        }

        [Fact]
        public void DumpStages()
        {
            var folder = Environment.GetEnvironmentVariable("BSK_STAGE_DUMP");
            if (string.IsNullOrEmpty(folder))
                return;
            Directory.CreateDirectory(folder);
            var data = Data.Value;
            foreach (var stage in ArenaStages.All)
            {
                var layout = ArenaStages.Layout(stage);
                var sb = new StringBuilder();
                var r = ArenaStages.MorphReach;
                for (var dy = -r; dy <= r; dy++)
                {
                    for (var dx = -r; dx <= r; dx++)
                    {
                        if (!layout.TryGetValue((dx, dy), out var look)) { sb.Append(' '); continue; }
                        var tile = data.Tiles[data.IdToTileType[look.Ground]];
                        sb.Append(look.Obj != null ? 'P' : look.Ground.Contains("Lava") ? '~' : look.Ground == "Deep Tide" ? 'w'
                            : look.Ground.Contains("Shallows") ? 's' : look.Ground.Contains("Ice") ? 'i'
                            : look.Ground.Contains("Sigil") || look.Ground.Contains("Numeral") || look.Ground.Contains("Inlay") || look.Ground == "Cooling Slag" || look.Ground == "Coral Isle" ? '*'
                            : tile.Damaging ? '!' : '.');
                    }
                    sb.AppendLine();
                }
                File.WriteAllText(Path.Combine(folder, stage + ".txt"), sb.ToString());
            }
        }
    }
}
