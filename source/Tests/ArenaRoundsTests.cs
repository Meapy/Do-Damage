using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Shared.database.leaderboard;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic;
using Xunit;

namespace Tests
{
    // The Arena's rounds (ArenaRounds, ArenaPlanner) and its leaderboard (ArenaSeasons, DbArenaRuns).
    [Collection("BehaviorDb")]
    public class ArenaRoundsTests
    {
        private static readonly Lazy<(XmlData Data, HashSet<ushort> Defined)> Game = new Lazy<(XmlData, HashSet<ushort>)>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res.GameData, db.Definitions.Keys.ToHashSet());
        });

        [Fact]
        public void EveryMonsterIsAnEnemyWithABehaviour()
        {
            var (data, defined) = Game.Value;
            var missing = new List<string>();
            foreach (var name in ArenaRounds.AllMonsters)
            {
                if (!data.IdToObjectType.TryGetValue(name, out var type))
                    missing.Add(name + " (no object)");
                else if (!defined.Contains(type))
                    missing.Add(name + " (no behaviour)");
                else if (!data.ObjectDescs[type].Enemy)
                    missing.Add(name + " (not an enemy)");
            }
            Assert.True(missing.Count == 0, string.Join("; ", missing));
        }

        // An Elite, Horde or Throwback wave's Rare, Epic and Legendary monsters are bigger, but never
        // so big that they hide the ring (an 80 pixel boss at Size 56 once came at 250).
        [Fact]
        public void GradedMonstersGrowInProportion()
        {
            var data = Game.Value.Data;
            foreach (var name in ArenaRounds.AllBosses.Concat(ArenaRounds.AllMonsters).Distinct())
            {
                var d = data.ObjectDescs[data.IdToObjectType[name]];
                var last = 0;
                for (var rank = 1; rank <= 3; rank++)
                {
                    var growth = Enemy.GradeGrowth(d.MaxSize, d.RollSize, rank);
                    Assert.True(growth <= d.MaxSize * 0.75, $"{name}: Size {d.MaxSize}, rank {rank} adds {growth}");
                    // (the ones hidden at Size 0 or 1 stay so)
                    Assert.True(d.MaxSize < 4 ? growth == 0 : growth > last, $"{name}: Size {d.MaxSize}, rank {rank} adds {growth}");
                    last = growth;
                }
            }
        }

        [Fact]
        public void EveryEmpoweredBossCanBeRaised()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "data", "resurrection.json");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var raisable = doc.RootElement.GetProperty("bosses").EnumerateArray().Select(b => b.GetProperty("boss").GetString()).ToHashSet();
            foreach (var (boss, tier) in ArenaRounds.EmpoweredPool)
            {
                Assert.Contains(boss, raisable);
                Assert.InRange(tier, ArenaRounds.TierOf(ArenaRounds.EmpoweredFromWave), 6);
            }
            // the Forgotten King's rising rebuilds the floor round him: never in the ring
            Assert.DoesNotContain(ArenaRounds.EmpoweredPool, e => e.Boss.Contains("Forgotten King"));
        }

        [Fact]
        public void EveryTierHasItsEncounters()
        {
            for (var tier = 1; tier <= ArenaRounds.TierFrom.Length; tier++)
                Assert.True(ArenaRounds.OfTier(tier).Length >= 8, $"tier {tier}");
            Assert.Equal(ArenaRounds.Encounters.Length, ArenaRounds.Encounters.Select(e => e.Name).Distinct().Count());
            // a showdown for every tenth wave's tier
            foreach (var wave in new[] { 10, 20, 30, 40 })
                Assert.Contains(ArenaRounds.Showdowns, s => s.Tier == ArenaRounds.TierOf(wave));
            Assert.All(ArenaRounds.Encounters.Concat(ArenaRounds.Showdowns), e =>
            {
                Assert.NotEmpty(e.Bosses);
                Assert.NotEmpty(e.Minions);
            });
        }

        [Fact]
        public void TiersAndCapsRise()
        {
            Assert.Equal(1, ArenaRounds.TierOf(1));
            Assert.Equal(2, ArenaRounds.TierOf(5));
            Assert.Equal(3, ArenaRounds.TierOf(10));
            Assert.Equal(4, ArenaRounds.TierOf(24));
            Assert.Equal(5, ArenaRounds.TierOf(25));
            Assert.Equal(6, ArenaRounds.TierOf(35));
            Assert.Equal(6, ArenaRounds.TierOf(77));
            var caps = Enumerable.Range(1, 80).Select(ArenaRounds.HealthCap).ToList();
            for (var i = 1; i < caps.Count; i++)
                Assert.InRange(caps[i] / (double)caps[i - 1], 1.001, 1.2); // every wave more, none a leap
            Assert.Equal(new[] { 1, 2, 2, 3, 3, 4 }, new[] { 1, 5, 16, 17, 34, 35 }.Select(ArenaRounds.BossCount));
            Assert.Equal(0, ArenaRounds.EmpoweredChance(11));
            Assert.InRange(ArenaRounds.EmpoweredChance(12), 0.01, 0.05);
            Assert.InRange(ArenaRounds.EmpoweredChance(90), 0.05, 0.08);
            Assert.Equal(1, ArenaRounds.TwistChance(45));
        }

        // A hundred waves, many times over: the rounds keep to their rules.
        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        [InlineData(42)]
        [InlineData(1234)]
        public void PlannedRoundsKeepTheirRules(int seed)
        {
            var planner = new ArenaPlanner(new Random(seed));
            ArenaRound before = null;
            for (var wave = 1; wave <= 100; wave++)
            {
                var r = planner.Round(wave);
                Assert.Equal(wave, r.Wave);
                Assert.False(string.IsNullOrWhiteSpace(r.Title));
                Assert.Equal(ArenaRounds.IsShowdown(wave), r.Format == ArenaFormat.Showdown);
                if (before != null && r.Format != ArenaFormat.Standard)
                    Assert.NotEqual(before.Format, r.Format);
                if (before != null && r.Twist != ArenaTwist.None)
                    Assert.NotEqual(before.Twist, r.Twist);
                if (wave < ArenaRounds.TwistFromWave)
                    Assert.Equal(ArenaTwist.None, r.Twist);
                if (wave >= ArenaRounds.AlwaysTwistFromWave)
                    Assert.NotEqual(ArenaTwist.None, r.Twist);
                // Axiom comes at wave 50 and 100, and in no other round
                Assert.Equal(ArenaRounds.IsCrown(wave), r.AllBosses.Contains(ArenaRounds.Crown));
                // the pickups' twists (Season 3): not before pickups can be rare, no Drought in a showdown
                if (wave < ArenaRounds.PickupTwistsFromWave)
                    Assert.True(r.Twist is not (ArenaTwist.Overflow or ArenaTwist.Drought), $"wave {wave}: {r.Twist}");
                if (r.Format == ArenaFormat.Showdown)
                    Assert.NotEqual(ArenaTwist.Drought, r.Twist);
                // a horde has no boss, a boss rush brings three one after another, any other round a boss at least
                switch (r.Format)
                {
                    case ArenaFormat.Horde:
                        Assert.Empty(r.AllBosses);
                        Assert.NotEmpty(planner.Minions(r, 1));
                        break;
                    case ArenaFormat.BossRush:
                        Assert.Empty(r.Bosses);
                        Assert.InRange(r.Relay.Count, 3, ArenaRounds.BossCount(wave) + 2);
                        Assert.Equal(r.Relay.Count, r.Relay.Distinct().Count());
                        Assert.Empty(planner.Minions(r, 3));
                        break;
                    case ArenaFormat.Clash:
                        Assert.Equal(ArenaRounds.BossCount(wave) + 1, r.Bosses.Count);
                        Assert.False(r.Bosses.All(ArenaPools.IsOryx));
                        break;
                    default:
                        // as many as the wave brings, one more in a Showdown; Axiom comes alone
                        Assert.True(r.Bosses.Count >= (ArenaRounds.IsCrown(wave) ? 1
                            : ArenaRounds.BossCount(wave) + (r.Format == ArenaFormat.Showdown ? 1 : 0)), $"wave {wave}: {r.Bosses.Count}");
                        break;
                }
                Assert.True(r.Bosses.Count(ArenaPools.IsOryx) <= 1);
                Assert.Equal(r.Bosses.Count, r.Bosses.Distinct().Count());
                Assert.InRange(planner.Minions(r, 8).Length, 0, ArenaRounds.MaxMinions);
                before = r;
            }
        }

        // the first rounds of each tier come from a shuffled pile: no encounter twice before the
        // others have come
        [Fact]
        public void APileDealsEveryEncounterOnce()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var planner = new ArenaPlanner(new Random(seed));
                var titles = new List<string>();
                // waves 1-4 are tier 1: standard or horde rounds, a title each from the pile
                for (var wave = 1; wave <= 4; wave++)
                    titles.Add(planner.Round(wave).Title);
                Assert.Equal(titles.Count, titles.Distinct().Count());
            }
        }

        [Fact]
        public void TheSameSeedPlansTheSameRounds()
        {
            var a = new ArenaPlanner(new Random(99));
            var b = new ArenaPlanner(new Random(99));
            for (var wave = 1; wave <= 60; wave++)
                Assert.Equal(a.Round(wave).Title, b.Round(wave).Title);
        }

        [Fact]
        public void EmpoweredBossesComeRarelyAndApart()
        {
            var planner = new ArenaPlanner(new Random(5));
            var risen = 0;
            var last = -100;
            for (var game = 0; game < 200; game++)
            {
                last = -100;
                for (var wave = 1; wave <= 40; wave++)
                {
                    var boss = planner.Empowered(wave, last);
                    if (boss == null)
                        continue;
                    Assert.True(wave >= ArenaRounds.EmpoweredFromWave);
                    Assert.False(ArenaRounds.IsShowdown(wave));
                    Assert.True(wave - last >= ArenaRounds.EmpoweredGap);
                    Assert.Contains(boss, ArenaRounds.EmpoweredFor(ArenaRounds.TierOf(wave)));
                    last = wave;
                    risen++;
                }
            }
            // about one in a run to wave 40 or so: rare, but it happens
            Assert.InRange(risen, 60, 400);
        }

        [Fact]
        public void SeasonsKeepSeasonOne()
        {
            Assert.Equal("doomed.arenaLeaderboard", ArenaSeasons.Get(1).Key);
            Assert.Equal(DbArenaRuns.Key, ArenaSeasons.Get(1).Key);
            Assert.Equal(3, ArenaSeasons.Current.Number);
            Assert.Equal(ArenaSeasons.All.Length, ArenaSeasons.All.Select(s => s.Key).Distinct().Count());
            Assert.NotEqual(ArenaSeasons.Get(1).Key, ArenaSeasons.Current.Key);
            Assert.Equal(1, ArenaSeasons.Parse("1").Number);
            Assert.Equal(ArenaSeasons.Current, ArenaSeasons.Parse(null));
            Assert.Equal(ArenaSeasons.Current, ArenaSeasons.Parse("99"));
        }

        [Fact]
        public void RunsOfEverySeasonParse()
        {
            // before times were kept
            var old = DbArenaRuns.Parse("1700000000000|Ann, Bo", 12);
            Assert.Equal((12, -1, 1700000000000L), (old.Wave, old.Seconds, old.Time));
            Assert.Equal(new[] { "Ann", "Bo" }, old.Players);
            // Season 1
            var s1 = DbArenaRuns.Parse("1760000000000|754|Battle Arena|Cy", DbArenaRuns.Score(23, 754));
            Assert.Equal((23, 754, "Arena", 0, ""), (s1.Wave, s1.Seconds, s1.Arena, s1.Empowered, s1.FellTo));
            Assert.True(s1.Solo);
            // Season 2
            var s2 = DbArenaRuns.Parse("2|1770000000000|1999|2|The Shatters: the Bridge|Di, Ed, Fy", DbArenaRuns.Score(34, 1999));
            Assert.Equal((34, 1999, 1770000000000L, 2, "The Shatters: the Bridge"), (s2.Wave, s2.Seconds, s2.Time, s2.Empowered, s2.FellTo));
            Assert.Equal(new[] { "Di", "Ed", "Fy" }, s2.Players);
            Assert.False(s2.Solo);
            // the quicker of two runs to the same wave ranks first
            Assert.True(DbArenaRuns.Score(20, 600) > DbArenaRuns.Score(20, 601));
            Assert.True(DbArenaRuns.Score(21, 99999) > DbArenaRuns.Score(20, 1));
        }
    }
}
