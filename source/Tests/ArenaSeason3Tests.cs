using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.impl.doomed;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // The Arena's Season 3 stages (ArenaStages, ArenaStager) on its ring (Arena Sky.jm), each
    // checked over many draws (seeds). BSK_STAGE_DUMP=<folder> writes three draws of each stage as
    // text (.: floor, *: accent, ~: lava, w: deep water, s: shallows, i: ice, o: pool, P: pillar),
    // quicker to look at than a run in game.
    public class ArenaSeason3Tests
    {
        private const int Draws = 24;

        private static readonly Lazy<XmlData> Data = new(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // the map's grounds and what stands on them, by offset from its middle (between the Oryx
        // Doors, as DoomedBattleArena.FindGates)
        private static readonly Lazy<Dictionary<(int, int), (string Ground, string Obj)>> Map = new(() =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "Arena Sky.jm");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            var (w, h) = (root.GetProperty("width").GetInt32(), root.GetProperty("height").GetInt32());
            var dict = root.GetProperty("dict").EnumerateArray().Select(e => (e.TryGetProperty("ground", out var g) ? g.GetString() : null,
                e.TryGetProperty("objs", out var o) ? o[0].GetProperty("id").GetString() : null)).ToArray();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(root.GetProperty("data").GetString())), CompressionMode.Decompress);
            using var buf = new MemoryStream();
            z.CopyTo(buf);
            var bytes = buf.ToArray();
            var (mx, my) = (62, 66);
            var map = new Dictionary<(int, int), (string, string)>();
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    map[(x - mx, y - my)] = dict[(bytes[(y * w + x) * 2] << 8) | bytes[(y * w + x) * 2 + 1]];
            return map;
        });

        // the ring's floor in the map, as offsets from its middle: what joins the middle within
        // ArenaStages.OwnRadius (DoomedBattleArena.MakeMorph)
        private static readonly Lazy<HashSet<(int, int)>> RingFloor = new(() =>
        {
            var owned = new HashSet<(int, int)> { (0, 0) };
            var todo = new Queue<(int, int)>(owned);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (ArenaStages.Owned(q.Item1, q.Item2) && !owned.Contains(q) && Map.Value.TryGetValue(q, out var t) && t.Ground != null)
                    {
                        owned.Add(q);
                        todo.Enqueue(q);
                    }
            }
            return owned;
        });

        private static bool Walkable(XmlData data, Dictionary<(int, int), ArenaForms.Look> layout, (int, int) k)
        {
            if (!layout.TryGetValue(k, out var look) || look.Obj != null)
                return false;
            var tile = data.Tiles[data.IdToTileType[look.Ground]];
            return !tile.NoWalk && !tile.Damaging;
        }

        // how much of the fighting room (within the spawn radius, 22, outside the dais) can be stood
        // on without burning, sinking or being blocked
        private static double FootingShare(XmlData data, Dictionary<(int, int), ArenaForms.Look> layout)
        {
            var room = layout.Keys.Where(k => k.Item1 * k.Item1 + k.Item2 * k.Item2 <= 22 * 22
                && k.Item1 * k.Item1 + k.Item2 * k.Item2 > ArenaStages.DaisRadius * ArenaStages.DaisRadius).ToList();
            return room.Count(k => Walkable(data, layout, k)) / (double)room.Count;
        }

        // how much of the stage's floor monsters can reach from the middle without setting foot in
        // lava (they keep off it but wade the deep water: DoomedBattleArena.Lava.cs)
        private static double MonsterReach(XmlData data, Dictionary<(int, int), ArenaForms.Look> layout)
        {
            bool Walkable(XmlData data, Dictionary<(int, int), ArenaForms.Look> layout, (int, int) k)
            {
                if (!layout.TryGetValue(k, out var look) || look.Obj != null)
                    return false;
                var tile = data.Tiles[data.IdToTileType[look.Ground]];
                return !tile.NoWalk && !DoomedBattleArena.Burns(tile);
            }
            var seen = new HashSet<(int, int)> { (0, 0) };
            var todo = new Queue<(int, int)>(seen);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (Walkable(data, layout, q) && seen.Add(q))
                        todo.Enqueue(q);
            }
            return seen.Count / (double)layout.Keys.Count(k => Walkable(data, layout, k));
        }

        public static IEnumerable<object[]> Stages => ArenaStages.All.Select(s => new object[] { s });

        private static IEnumerable<(int Seed, Dictionary<(int, int), ArenaForms.Look> Layout)> DrawsOf(ArenaStage stage) =>
            Enumerable.Range(0, Draws).Select(seed => (seed * 7919 + 13, ArenaStages.Layout(stage, seed * 7919 + 13)));

        [Theory]
        [MemberData(nameof(Stages))]
        public void EveryDrawIsSound(ArenaStage stage)
        {
            var data = Data.Value;
            var ring = RingFloor.Value;
            foreach (var (seed, layout) in DrawsOf(stage))
            {
                // every ground and object is in the game
                foreach (var look in layout.Values)
                {
                    if (!data.IdToTileType.ContainsKey(look.Ground))
                        Assert.Fail($"{stage}:{seed}: no ground {look.Ground}");
                    if (look.Obj != null && !data.IdToObjectType.ContainsKey(look.Obj))
                        Assert.Fail($"{stage}:{seed}: no object {look.Obj}");
                }
                // on the ring's floor, all of it, nothing left to the sky
                var outside = layout.Keys.FirstOrDefault(k => !ring.Contains(k), (99, 99));
                if (outside != (99, 99))
                    Assert.Fail($"{stage}:{seed}: {outside} is off the ring's floor");
                var hole = ring.FirstOrDefault(k => !layout.ContainsKey(k), (99, 99));
                if (hole != (99, 99))
                    Assert.Fail($"{stage}:{seed}: {hole} is left to the sky");
                // the dais solid and bare, the chests' squares on it
                for (var dy = -6; dy <= 6; dy++)
                    for (var dx = -6; dx <= 6; dx++)
                        if (Math.Sqrt(dx * dx + dy * dy) <= ArenaStages.DaisRadius && !Walkable(data, layout, (dx, dy)))
                            Assert.Fail($"{stage}:{seed}: the dais's square {dx},{dy} isn't plain floor");
                if (!Walkable(data, layout, (-1, ArenaPools.ChestOffset)) || !Walkable(data, layout, (1, ArenaPools.ChestOffset)))
                    Assert.Fail($"{stage}:{seed}: the chests have no floor");
                // room to fight: monsters spawn within 22 of the middle (DoomedBattleArena.SpawnRadius)
                var spawnable = layout.Keys.Count(k => k.Item1 * k.Item1 + k.Item2 * k.Item2 <= 22 * 22 && Walkable(data, layout, k));
                if (spawnable < 250)
                    Assert.Fail($"{stage}:{seed}: only {spawnable} squares to spawn on");
                // a stage is about the wave, not the footing: nearly half the fighting room stands
                // firm (in tier 3, the stages of little floor, two fifths)
                var share = FootingShare(data, layout);
                var least = ArenaStages.Tier(stage) >= 3 ? 0.4 : 0.45;
                if (share < least)
                    Assert.Fail($"{stage}:{seed}: only {share:P0} of the fighting room is floor");
                // and monsters, who keep off the lava, can get nearly everywhere on it
                var reach = MonsterReach(data, layout);
                if (reach < 0.95)
                    Assert.Fail($"{stage}:{seed}: monsters reach only {reach:P0} of the floor");
                // the Oryxes beside the middle (BesideMiddle, 8 squares out) stand on floor within 2 of it
                foreach (var (sx, sy) in new[] { (-8, 0), (8, 0), (0, -8), (0, 8) })
                    if (!layout.Keys.Any(k => Math.Abs(k.Item1 - sx) <= 2 && Math.Abs(k.Item2 - sy) <= 2 && Walkable(data, layout, k)))
                        Assert.Fail($"{stage}:{seed}: no floor near {sx},{sy}");
            }
        }

        // The corner towers' floors lie past the lava: monsters that counted them as the ring's
        // floor fled the lava onto them and stayed there, out of the fight.
        [Fact]
        public void TheCornerTowersAreNoPartOfTheRing()
        {
            var data = Data.Value;
            bool Blocks(string obj) => obj != null && data.ObjectDescs[data.IdToObjectType[obj]] is var d
                && (d.FullOccupy || d.OccupySquare || d.EnemyOccupySquare);
            var towers = new[] { (-25, -25), (25, -25), (-25, 25), (25, 25) };
            var forms = ArenaStages.All.SelectMany(s => DrawsOf(s).Take(8).Select(d => (Name: $"{s}:{d.Seed}", d.Layout)))
                .Prepend((Name: "the Proving Ground", Layout: new Dictionary<(int, int), ArenaForms.Look>()));
            foreach (var (name, layout) in forms)
            {
                (string Ground, string Obj) At(IntPoint p) =>
                    layout.TryGetValue((p.X, p.Y), out var look) ? (look.Ground, look.Obj) : Map.Value[(p.X, p.Y)];
                bool Burns(IntPoint p) => DoomedBattleArena.Burns(data.Tiles[data.IdToTileType[At(p).Ground]]);
                // within the walls, lava and all (the gateways' outer ends aside)
                var all = Map.Value.Keys.Where(k => Math.Abs(k.Item1) <= 34 && Math.Abs(k.Item2) <= 34)
                    .Select(k => new IntPoint(k.Item1, k.Item2))
                    .Where(p => At(p).Ground != null && !Blocks(At(p).Obj) && !data.Tiles[data.IdToTileType[At(p).Ground]].NoWalk).ToHashSet();
                var inside = DoomedBattleArena.Joined(new IntPoint(0, 0), all, _ => false);
                var ground = DoomedBattleArena.Joined(new IntPoint(0, 0), inside, Burns);
                foreach (var (tx, ty) in towers)
                    for (var dy = -2; dy <= 2; dy++)
                        for (var dx = -2; dx <= 2; dx++)
                        {
                            var p = new IntPoint(tx + dx, ty + dy);
                            if (inside.Contains(p) && !Burns(p) && ground.Contains(p))
                                Assert.Fail($"{name}: the tower's square {p.X},{p.Y} counts as the ring's floor");
                        }
                // they're there to flee to: inside the walls, and firm
                if (!towers.All(t => Enumerable.Range(-2, 5).Any(d => inside.Contains(new IntPoint(t.Item1 + d, t.Item2 + 1))
                        && !Burns(new IntPoint(t.Item1 + d, t.Item2 + 1)))))
                    Assert.Fail($"{name}: a corner tower has no floor inside the walls");
                if (ground.Count < 250)
                    Assert.Fail($"{name}: only {ground.Count} squares of floor");
            }
        }

        // how far out the stage's floor reaches (the lava aside)
        private static double Reach(Dictionary<(int, int), ArenaForms.Look> layout) =>
            layout.Where(kv => kv.Value.Ground != ArenaStages.Fill).Max(kv => Math.Sqrt(kv.Key.Item1 * kv.Key.Item1 + kv.Key.Item2 * kv.Key.Item2));

        [Theory]
        [MemberData(nameof(Stages))]
        public void NoTwoDrawsAlike(ArenaStage stage)
        {
            var shapes = DrawsOf(stage).Take(8)
                .Select(d => string.Join(";", d.Layout.OrderBy(kv => kv.Key).Select(kv => kv.Value.Ground + kv.Value.Obj)))
                .Distinct().Count();
            Assert.True(shapes == 8, $"{stage}: only {shapes} of 8 draws differ");
        }

        [Fact]
        public void StagesComeInDifferentSizes()
        {
            var sizes = ArenaStages.All.Select(s => DrawsOf(s).Take(4).Average(d => Reach(d.Layout))).ToList();
            Assert.True(sizes.Max() - sizes.Min() >= 8, string.Join(", ", sizes));
        }

        [Fact]
        public void EachTierHasSevenStages()
        {
            foreach (var tier in new[] { 1, 2, 3 })
                Assert.Equal(7, ArenaStages.All.Count(s => ArenaStages.Tier(s) == tier));
            Assert.All(ArenaStages.All, s => Assert.False(string.IsNullOrEmpty(ArenaStages.Title(s)) || string.IsNullOrEmpty(ArenaStages.Hint(s))));
        }

        [Fact]
        public void StagesGetHarderAndDontRepeatTooSoon()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var stager = new ArenaStager(new Random(seed));
                Assert.Equal(ArenaStage.ProvingGround, stager.ForWave(1));
                Assert.Equal(ArenaStage.ProvingGround, stager.ForWave(10));
                Assert.Null(stager.Form(0));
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
                    Assert.NotNull(ArenaStages.LayoutOf(stager.Form(i)));
                    Assert.NotEmpty(ArenaStages.LayoutOf(stager.Form(i)));
                }
                Assert.NotEqual(stages[1], stages[2]);
                Assert.Equal(stages[1], stager.ForWave(11));
                Assert.Equal(stages[1], stager.ForWave(20));
                Assert.Equal(stages[2], stager.ForWave(21));
                // an admin's pick is drawn anew each time
                var before = stager.Form(3);
                stager.Set(3, stager.Stage(3));
                Assert.NotEqual(before, stager.Form(3));
            }
        }

        [Fact]
        public void StagesAreFoundByName()
        {
            Assert.Equal(ArenaStage.MoltenCross, ArenaStages.Parse("molten cross"));
            Assert.Equal(ArenaStage.MoltenCross, ArenaStages.Parse("MoltenCross"));
            Assert.Equal(ArenaStage.ProvingGround, ArenaStages.Parse("The Proving Ground"));
            Assert.Equal(ArenaStage.ShatteredCrown, ArenaStages.Parse("crown"));
            Assert.Equal(ArenaStage.Archipelago, ArenaStages.Parse("archipelago"));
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
            var summary = new StringBuilder();
            foreach (var stage in ArenaStages.All)
            {
                var shares = DrawsOf(stage).Select(d => FootingShare(data, d.Layout)).ToList();
                var reach = DrawsOf(stage).Select(d => MonsterReach(data, d.Layout)).ToList();
                summary.AppendLine($"{stage,-16} tier {ArenaStages.Tier(stage)}  floor {shares.Average():P0} (least {shares.Min():P0})  monsters reach {reach.Min():P0} at the least");
                var sb = new StringBuilder();
                foreach (var (seed, layout) in DrawsOf(stage).Take(3))
                {
                    sb.AppendLine($"== {stage}:{seed}  floor {FootingShare(data, layout):P0}");
                    var r = ArenaStages.MorphReach;
                    for (var dy = -r; dy <= r; dy++)
                    {
                        for (var dx = -r; dx <= r; dx++)
                        {
                            if (!layout.TryGetValue((dx, dy), out var look)) { sb.Append(' '); continue; }
                            var g = look.Ground;
                            sb.Append(look.Obj != null ? 'P' : g == ArenaStages.Fill || g.Contains("Lava") || g == "Molten Grate" ? '~'
                                : g == "Deep Tide" ? 'w' : g == "Deep Pool" ? 'o' : g.Contains("Shallows") ? 's' : g.Contains("Ice") ? 'i'
                                : g.Contains("Sigil") || g.Contains("Numeral") || g.Contains("Inlay") || g == "Cooling Slag" || g == "Coral Isle" ? '*'
                                : '.');
                        }
                        sb.AppendLine();
                    }
                }
                File.WriteAllText(Path.Combine(folder, stage + ".txt"), sb.ToString());
            }
            File.WriteAllText(Path.Combine(folder, "summary.txt"), summary.ToString());
        }
    }
}
