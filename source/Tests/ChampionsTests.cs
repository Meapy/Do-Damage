using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.champions;
using Shared.database.leaderboard;
using Shared.pass;
using Shared.quests;
using Shared.resources;
using Xunit;

namespace Tests
{
    public class ChampionsTests
    {
        private static ChampionRanked C(int id, long value, long tiebreak = 0) =>
            new ChampionRanked { AccountId = id, Name = $"P{id}", Value = value, Tiebreak = tiebreak };

        [Fact]
        public void TiersAreFirstTheNextTwoAndTheRestOfTheTopTen()
        {
            Assert.Equal(-1, ChampionBoards.TierOf(0));
            Assert.Equal(0, ChampionBoards.TierOf(1));
            Assert.Equal(1, ChampionBoards.TierOf(2));
            Assert.Equal(1, ChampionBoards.TierOf(3));
            Assert.Equal(2, ChampionBoards.TierOf(4));
            Assert.Equal(2, ChampionBoards.TierOf(10));
            Assert.Equal(-1, ChampionBoards.TierOf(11));
        }

        [Fact]
        public void RanksByValueThenTiebreakThenOlderAccountAndSkipsNothing()
        {
            var ranked = ChampionBoards.Rank(new[] { C(5, 100), C(3, 100), C(9, 100, 7), C(1, 0), C(2, 250) });
            Assert.Equal(new[] { 2, 9, 3, 5 }, ranked.Select(r => r.AccountId));
            Assert.Equal(new[] { 1, 2, 3, 4 }, ranked.Select(r => r.Rank));
        }

        [Fact]
        public void OnlyTheTopTenHoldRewards()
        {
            var board = ChampionBoards.Rank(Enumerable.Range(1, 15).Select(i => C(i, 100 - i)));
            var boards = ChampionBoards.All.Select((_, i) => i == 0 ? board : new List<ChampionRanked>()).ToList();
            var holders = ChampionBoards.Holders(boards);
            Assert.Equal(10, holders.Count);
            Assert.Equal(1, holders[1].RankOn(ChampionTab.Fame));
            Assert.Equal(10, holders[10].RankOn(ChampionTab.Fame));
            Assert.False(holders.ContainsKey(11));
        }

        [Fact]
        public void EveryMemberOfAGroupHoldsItsPlace()
        {
            ChampionRanked Group(long wave, params int[] ids) => new ChampionRanked
            {
                AccountId = ids.Min(), Name = string.Join(", ", ids.Select(i => $"P{i}")), Value = wave,
                Members = ids.Select(i => C(i, wave)).ToList(),
            };
            var board = ChampionBoards.Rank(new[] { Group(20, 3, 4), Group(31, 1, 2), Group(25, 2, 5) });
            Assert.Equal(new[] { 31L, 25L, 20L }, board.Select(r => r.Value));
            Assert.True(board[0].Has("p2") && !board[0].Has("P3"));
            var boards = ChampionBoards.All.Select((_, i) => i == (int)ChampionTab.ArenaGroup ? board : new List<ChampionRanked>()).ToList();
            var holders = ChampionBoards.Holders(boards);
            Assert.Equal(5, holders.Count);
            Assert.Equal(1, holders[1].RankOn(ChampionTab.ArenaGroup));
            Assert.Equal(1, holders[2].RankOn(ChampionTab.ArenaGroup)); // in two groups: the better place
            Assert.Equal(2, holders[5].RankOn(ChampionTab.ArenaGroup));
            Assert.Equal(3, holders[4].RankOn(ChampionTab.ArenaGroup));
        }

        [Fact]
        public void PlacesRoundTripThroughRedis()
        {
            var p = ChampionPlaces.None.With(ChampionTab.Fame, 1).With(ChampionTab.WeeklyDungeons, 7);
            Assert.Equal("0:1,6:7", p.Encode());
            Assert.Equal(p, ChampionPlaces.Decode(p.Encode()));
            Assert.False(ChampionPlaces.Decode("").Any);
            // nonsense is ignored rather than thrown
            Assert.Equal(0, ChampionPlaces.Decode("x:1,99:2,3:-1").RankOn(ChampionTab.ArenaSolo));
        }

        [Fact]
        public void EachBoardGivesItsOwnReward()
        {
            // every reward comes from one board, but the Arena's and the Crucible's (both of each's
            // boards) and the loot boost (Fame, Account Fame and the two guild boards)
            Assert.Equal(ChampionBoards.All.Length - 5, ChampionBoards.All.Select(b => b.Reward).Distinct().Count());
            var p = ChampionPlaces.None.With(ChampionTab.WeeklyFame, 2).With(ChampionTab.ArenaSolo, 1).With(ChampionTab.ArenaGroup, 4);
            Assert.Equal(0.06, p.Experience, 10);
            Assert.Equal(0.20, p.ArenaFame, 10);
            Assert.Equal(0, p.Loot(true));
            Assert.Equal("+6% experience and fame", ChampionBoards.Of(ChampionTab.WeeklyFame).RewardText(1));
            Assert.Equal("Bronze glow", ChampionBoards.Of(ChampionTab.Stars).RewardText(2));
            // the Crucible's two boards add up, outside the boards' loot cap
            var c = ChampionPlaces.None.With(ChampionTab.CrucibleSolo, 1).With(ChampionTab.CrucibleGroup, 2).With(ChampionTab.Fame, 1);
            Assert.Equal(0.16, c.CrucibleLoot, 10);
            Assert.Equal(0.03, c.Loot(true), 10);
            Assert.Equal("+10% loot in the Crucible", ChampionBoards.Of(ChampionTab.CrucibleSolo).RewardText(0));
            Assert.Equal(ChampionTab.CrucibleGroup, ChampionBoards.ById("crucibleGroup").Tab);
        }

        [Fact]
        public void EveryMemberOfAGuildHoldsItsPlace()
        {
            var roster = new List<ChampionRanked>
            {
                new ChampionRanked { AccountId = 4, Name = "Ann" },
                new ChampionRanked { AccountId = 9, Name = "Bo" },
            };
            var guilds = ChampionBoards.Rank(new[]
            {
                new ChampionRanked { AccountId = 4, GuildId = 1, Name = "Lol", Value = 500, Roster = roster },
                new ChampionRanked { AccountId = 2, GuildId = 2, Name = "Other", Value = 900, Roster = new List<ChampionRanked> { new ChampionRanked { AccountId = 2, Name = "Cy" } } },
            });
            var boards = ChampionBoards.All.Select(_ => new List<ChampionRanked>()).ToList();
            boards[(int)ChampionTab.GuildLiving] = guilds;
            var holders = ChampionBoards.Holders(boards);
            Assert.Equal(2, holders[4].RankOn(ChampionTab.GuildLiving));
            Assert.Equal(2, holders[9].RankOn(ChampionTab.GuildLiving));
            Assert.Equal(1, holders[2].RankOn(ChampionTab.GuildLiving));
            Assert.Equal(0, holders[2].RankOn(ChampionTab.GuildDead));
            Assert.Equal(0.01, holders[9].Loot(false), 10);
            Assert.True(guilds[1].Has("bo"));
            Assert.False(guilds[1].Has("Lol"));
        }

        [Fact]
        public void DungeonLootOnlyCountsInDungeonsAndTheTotalIsCapped()
        {
            var p = ChampionPlaces.None.With(ChampionTab.Fame, 1).With(ChampionTab.WeeklyDungeons, 2);
            Assert.Equal(0.03, p.Loot(false), 10);
            // 3% + 2% in a dungeon, capped at 4%
            Assert.Equal(ChampionBoards.LootCap, p.Loot(true), 10);
            // the Legends' 1% stacks on top of the cap
            Assert.Equal(0.05, LootBoosts.Total(false, true, 0, 0, p.Loot(true)), 10);
        }

        [Fact]
        public void ColoursComeFromTheBestPlace()
        {
            Assert.Equal(ChampionBoards.Gold, ChampionPlaces.None.With(ChampionTab.Stars, 1).Glow);
            Assert.Equal(ChampionBoards.NameAmethyst, ChampionPlaces.None.With(ChampionTab.Achievements, 3).NameColor);
            Assert.Equal(ChampionBoards.Bronze, ChampionPlaces.None.With(ChampionTab.Stars, 9).Glow);
            Assert.Equal(0, ChampionPlaces.None.With(ChampionTab.Stars, 9).NameColor);
            Assert.Equal("Rose name in chat", ChampionBoards.Of(ChampionTab.Achievements).RewardText(2));
        }

        // Every name colour a player can wear in chat (the achievement ranks', the Realm Pass's,
        // the Achievements board's, and the default, admin and ghost ones) looks unlike every
        // other: CIE76 distance in Lab, 15 apart at least, the champions' 25.
        [Fact]
        public void NameColoursInChatDontLookAlike()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "resources", "data");
            var named = new List<(string Name, int Rgb)> { ("default", 0x00FF00), ("admin", 0xF52476), ("ghost", 0x8FA3E8) };
            named.AddRange(QuestData.Load(Path.Combine(dir, "quests.json")).Ranks.Where(r => r.ColorValue != 0).Select(r => ($"rank {r.Name}", r.ColorValue)));
            named.AddRange(PassData.Load(Path.Combine(dir, "pass.json")).Colors.Select(c => ($"pass {c.Name}", c.ColorValue)));
            var champions = ChampionBoards.Of(ChampionTab.Achievements).Values.Select((v, t) => ($"champion {ChampionBoards.TierNameTint(t)}", (int)v)).ToList();
            named.AddRange(champions);
            for (var i = 0; i < named.Count; i++)
                for (var j = i + 1; j < named.Count; j++)
                {
                    var need = champions.Contains(named[i]) || champions.Contains(named[j]) ? 25 : 15;
                    var d = LabDistance(named[i].Rgb, named[j].Rgb);
                    if (d < need)
                        Assert.Fail($"{named[i].Name} {named[i].Rgb:X6} and {named[j].Name} {named[j].Rgb:X6} look alike in chat ({d:0.0} apart, want {need})");
                }
        }

        private static double LabDistance(int a, int b)
        {
            var (l1, a1, b1) = Lab(a);
            var (l2, a2, b2) = Lab(b);
            return Math.Sqrt((l1 - l2) * (l1 - l2) + (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2));
        }

        private static (double L, double A, double B) Lab(int rgb)
        {
            static double Lin(int c) { var v = c / 255.0; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
            static double F(double t) => t > 216.0 / 24389 ? Math.Cbrt(t) : (24389.0 / 27 * t + 16) / 116;
            double r = Lin((rgb >> 16) & 255), g = Lin((rgb >> 8) & 255), bl = Lin(rgb & 255);
            var x = F((0.4124 * r + 0.3576 * g + 0.1805 * bl) / 0.95047);
            var y = F(0.2126 * r + 0.7152 * g + 0.0722 * bl);
            var z = F((0.0193 * r + 0.1192 * g + 0.9505 * bl) / 1.08883);
            return (116 * y - 16, 500 * (x - y), 200 * (y - z));
        }

        [Fact]
        public void StarsFollowTheClassFameGoals()
        {
            Assert.Equal(0, ChampionSweep.StarsFor(19));
            Assert.Equal(1, ChampionSweep.StarsFor(20));
            Assert.Equal(3, ChampionSweep.StarsFor(799));
            Assert.Equal(5, ChampionSweep.StarsFor(5000));
        }

        [Fact]
        public void DescribesEveryBoardHeld()
        {
            var lines = ChampionPlaces.None.With(ChampionTab.Fame, 4).With(ChampionTab.ArenaGroup, 2).Describe().ToList();
            Assert.Equal(new[] { "#4 on Fame: +1% loot", "#2 on Arena Group: +10% fame from Arena waves" }, lines);
        }

        [Fact]
        public void NameColourIsTheChampionsUnlessTheChosenOneIsPicked()
        {
            Assert.Equal(ChampionBoards.Gold, LookChoice.NameColor(LookChoice.NameAuto, ChampionBoards.Gold, 0x123456));
            Assert.Equal(0x123456, LookChoice.NameColor(LookChoice.NameAuto, 0, 0x123456));
            Assert.Equal(0x123456, LookChoice.NameColor(LookChoice.NameChosen, ChampionBoards.Gold, 0x123456));
            Assert.Equal(0, LookChoice.NameColor(LookChoice.NameChosen, ChampionBoards.Gold, 0));
        }

        [Fact]
        public void GlowFollowsTheChoiceAndFallsBackWhenItsSourceIsGone()
        {
            const int own = 0x00FF00, champ = ChampionBoards.Silver;
            Assert.Equal(own, LookChoice.Glow(LookChoice.GlowAuto, own, champ, true));
            Assert.Equal(champ, LookChoice.Glow(LookChoice.GlowAuto, 0, champ, true));
            Assert.Equal(LookChoice.LegendGlow, LookChoice.Glow(LookChoice.GlowAuto, 0, 0, true));
            Assert.Equal(champ, LookChoice.Glow(LookChoice.GlowChampion, own, champ, true));
            Assert.Equal(LookChoice.LegendGlow, LookChoice.Glow(LookChoice.GlowLegend, own, champ, true));
            Assert.Equal(0, LookChoice.Glow(LookChoice.GlowNone, own, champ, true));
            // the champion's place lost: the usual order
            Assert.Equal(LookChoice.LegendGlow, LookChoice.Glow(LookChoice.GlowChampion, 0, 0, true));
            Assert.Equal(champ, LookChoice.Glow(LookChoice.GlowLegend, 0, champ, false));
            Assert.Equal(LookChoice.GlowLegend, LookChoice.GlowNamed("legend"));
            Assert.Equal(-1, LookChoice.GlowNamed("rainbow"));
        }

        [Fact]
        public void ArenaFirstsGlowHotPink()
        {
            const int own = 0x00FF00, champ = ChampionBoards.Silver;
            var one = new[] { 1 };
            Assert.Equal(0xFF69B4, LookChoice.ArenaGlow);
            Assert.Equal(LookChoice.ArenaGlow, LookChoice.Glow(LookChoice.GlowArena, own, champ, true, one));
            // automatic: their own and a champion's first, then the Arena's over the Legends'
            Assert.Equal(own, LookChoice.Glow(LookChoice.GlowAuto, own, champ, true, one));
            Assert.Equal(champ, LookChoice.Glow(LookChoice.GlowAuto, 0, champ, true, one));
            Assert.Equal(LookChoice.ArenaGlow, LookChoice.Glow(LookChoice.GlowAuto, 0, 0, true, one));
            // not a #1: the usual order
            Assert.Equal(LookChoice.LegendGlow, LookChoice.Glow(LookChoice.GlowArena, 0, 0, true, null));
            Assert.Equal(LookChoice.GlowArena, LookChoice.GlowNamed("arena"));
        }

        [Fact]
        public void EachEndedArenaSeasonHasItsGlow()
        {
            var colours = new System.Collections.Generic.HashSet<int> { LookChoice.LegendGlow, ChampionBoards.Gold };
            foreach (var s in ArenaFirsts.Ended)
            {
                Assert.NotEqual(0, ArenaFirsts.Glow(s.Number));
                Assert.True(colours.Add(ArenaFirsts.Glow(s.Number)), $"Season {s.Number}'s glow is taken");
                Assert.Equal(LookChoice.GlowArenaOf(s.Number), LookChoice.GlowNamed(s.Number == 1 ? "arena" : "arena" + s.Number));
                Assert.Equal(s.Number, LookChoice.ArenaSeasonOf(LookChoice.GlowArenaOf(s.Number)));
            }
            Assert.Contains(ArenaFirsts.Ended, s => s.Number == 2);
            // Season 2's own glow, chosen; one not held falls back to the usual order
            var both = new[] { 1, 2 };
            Assert.Equal(ArenaFirsts.Glow(2), LookChoice.Glow(LookChoice.GlowArenaOf(2), 0x00FF00, 0, true, both));
            Assert.Equal(ArenaFirsts.Glow(1), LookChoice.Glow(LookChoice.GlowArenaOf(1), 0, 0, true, both));
            Assert.Equal(ArenaFirsts.Glow(1), LookChoice.Glow(LookChoice.GlowArenaOf(2), 0, 0, true, new[] { 1 }));
            // automatic: the newest season's they hold
            Assert.Equal(ArenaFirsts.Glow(2), LookChoice.Glow(LookChoice.GlowAuto, 0, 0, true, both));
            Assert.Equal(-1, LookChoice.GlowNamed("arenax"));
        }
    }
}
