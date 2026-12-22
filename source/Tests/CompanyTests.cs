using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.quests;
using Shared.resources;
using WorldServer.core.adventurers;
using Xunit;
using static WorldServer.core.adventurers.GuideRules;

namespace Tests
{
    /// <summary>The Lantern Company (core/adventurers): what the NPC adventurers may do, and how they guide a new player.</summary>
    public class CompanyTests
    {
        private static readonly Lazy<Resources> Res = new(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));
        private static readonly QuestData Quests = QuestData.Load(Path.Combine(AppContext.BaseDirectory, "resources", "data", "quests.json"));
        private static readonly string[] Steps = { "gear", "level10", "level20", "nexus", "vault", "gods", "sprite", "elder", "raise", "lantern" };

        [Fact]
        public void FewerAdventurersTheMorePlayers()
        {
            Assert.Equal(new[] { 5, 5, 3, 3, 2, 2, 0, 0 }, new[] { 0, 4, 5, 9, 10, 19, 20, 80 }.Select(CompanyRules.InRealm));
        }

        [Fact]
        public void AMonsterAPlayerWantsIsThePlayers()
        {
            Assert.True(CompanyRules.MayFight(false, 1000, 0, 20));
            Assert.False(CompanyRules.MayFight(false, 1000, 1, 20));
            Assert.False(CompanyRules.MayFight(false, 1000, 0, CompanyRules.Hands));
            Assert.False(CompanyRules.MayFight(true, 1000, 0, 20));
            Assert.InRange(CompanyRules.FightSeconds(50), 12, 14);
            Assert.Equal(45, CompanyRules.FightSeconds(100000));
        }

        // two of the party firing at once still take their time over a monster
        [Fact]
        public void AMonsterLastsAWhile()
        {
            for (var who = 0; who < Company.Names.Length; who++)
                foreach (var health in new[] { 200, 1000, 20000 })
                {
                    var seconds = health / (float)CompanyRules.Hit(health, Company.Cadence(who)) * Company.Cadence(who);
                    Assert.InRange(seconds, CompanyRules.FightSeconds(health) * 0.75f, CompanyRules.FightSeconds(health) + 1);
                }
        }

        // the party fights an event and never takes it: half of it at most, over minutes, however many they are
        [Fact]
        public void AnEventsKillIsAPlayers()
        {
            foreach (var max in new[] { 1, 7, 40000, 900000 })
                Assert.True(CompanyRules.EventFloor(max) * 2 >= max);
            foreach (var party in new[] { 2, 3, 5 })
            {
                const int Max = 60000;
                var aSecond = Enumerable.Range(0, party).Sum(who => CompanyRules.EventHit(Max, Company.Cadence(who), party) / Company.Cadence(who));
                Assert.InRange((Max - CompanyRules.EventFloor(Max)) / aSecond, 200, 300);
            }
        }

        // a player isn't long in the realm before they meet the party, wherever its events are
        [Fact]
        public void TheyComeWhereThePlayersAre()
        {
            Assert.InRange(CompanyRules.WalkSeconds(800, true), 1, 20);
            Assert.True(CompanyRules.WalkSeconds(800, false) > 120);
            Assert.Equal(CompanyRules.WalkSeconds(20, false), CompanyRules.WalkSeconds(20, true));
            Assert.True(CompanyRules.JoinAfterS < CompanyRules.MeetFirstS && CompanyRules.MeetFirstS < CompanyRules.MeetAgainS);
        }

        [Fact]
        public void EveryoneHasALineForTheRoad()
        {
            for (var who = 0; who < Company.Names.Length; who++)
                Assert.All(CompanyLines.Of(who, CompanyLines.When.Go), l => Assert.Contains("a Cube God", string.Format(l, "a Cube God")));
        }

        [Fact]
        public void TheirKillsNeverCloseARealm()
        {
            Assert.True(CompanyRules.KillCounts(0, 3, 13));
            Assert.False(CompanyRules.KillCounts(CompanyRules.MostKills, 3, 13));
            Assert.False(CompanyRules.KillCounts(0, 13, 13));
        }

        [Fact]
        public void TheyFinishOnlyARealmNobodyTouched()
        {
            const long Empty = CompanyRules.EmptyForMs, Every = CompanyRules.EventEveryMs;
            Assert.True(CompanyRules.MayTakeEvent(0, Empty, Every, 12, false, 12, 13));
            // someone there, or there just now
            Assert.False(CompanyRules.MayTakeEvent(1, Empty, Every, 0, false, 0, 13));
            Assert.False(CompanyRules.MayTakeEvent(0, Empty - 1, Every, 0, false, 0, 13));
            Assert.False(CompanyRules.MayTakeEvent(0, Empty, Every - 1, 0, false, 0, 13));
            // one players helped with: a few of its events, never its close
            Assert.True(CompanyRules.MayTakeEvent(0, Empty, Every, 0, true, 5, 13));
            Assert.False(CompanyRules.MayTakeEvent(0, Empty, Every, CompanyRules.MostEventsHelped, true, 5, 13));
            Assert.False(CompanyRules.MayTakeEvent(0, Empty, Every, 0, true, 12, 13));
        }

        [Fact]
        public void SomeoneIsThereForEveryStep()
        {
            Assert.Equal(Steps, Quests.Newcomer.Select(s => s.Id));
            foreach (var step in Steps)
            {
                // in the Nexus, but the step that's only to come back to it
                Assert.Equal(step != "nexus", With(step, Place.Nexus, true, false).Length > 0);
                Assert.Empty(With(step, Place.Elsewhere, true, false).Where(w => w != Company.Oda));
            }
            Assert.Equal(8, With("lantern", Place.Nexus, true, false).Distinct().Count());
            Assert.Equal(8, With("raise", Place.Elder, true, true).Distinct().Count());
            Assert.Equal(new[] { Company.Morrow, Company.Oda }, With("raise", Place.Elder, true, false));
            // the hunter in the realm, whichever level it's for
            Assert.Equal(new[] { Company.Kestrel }, With("level10", Place.Realm, false, false));
            // a new character on a late step: the way up first
            Assert.Equal(new[] { Company.Kestrel }, With("elder", Place.Realm, false, false));
            Assert.Equal(new[] { Company.Morrow }, With("elder", Place.Nexus, false, false));
        }

        [Fact]
        public void EveryStepHasItsWords()
        {
            var data = Quests;
            Assert.Equal(data.GuideLines.Count, data.GuideLines.Select(l => l.Id).Distinct().Count());
            foreach (var step in Steps)
                foreach (var moment in new[] { "open", "nudge", "done" })
                    Assert.False(string.IsNullOrEmpty(data.GuideLine(step + "." + moment)?.Text), step + "." + moment);
            foreach (var id in new[] { "warn", "death", "level", "rescue", "raise.fight", "level20.portal", "level20.realm" })
                Assert.NotNull(data.GuideLine(id));
            Assert.All(data.GuideLines.Where(l => !string.IsNullOrEmpty(l.Who)), l => Assert.Contains(l.Who, Company.Names));
        }

        [Fact]
        public void AGuideLeavesTheKillToThePlayer()
        {
            // to a third of its health, never past it
            var health = 100;
            for (var i = 0; i < 100; i++)
                health -= Wears(1, false, false, health, 100);
            Assert.Equal(WearFloor(100), health);
            Assert.Equal(34, health);
            Assert.Equal(0, Wears(WearBelowLevel, false, false, 100, 100));
            Assert.Equal(0, Wears(1, true, false, 100, 100));
            Assert.Equal(0, Wears(1, false, true, 100, 100));
            // the raised Limon: a third of him between them all
            const int Max = 300000;
            var taken = 0;
            for (var i = 0; i < 5000; i++)
                taken += RaisedHit(Max, taken);
            Assert.Equal(Max / 3, taken);
        }

        [Fact]
        public void AGuideWaitsAndComesBack()
        {
            Assert.Equal(Walk.On, Lead(4));
            Assert.Equal(Walk.Wait, Lead(10));
            Assert.Equal(Walk.Back, Lead(20));
            Assert.False(Reminds(59, 0));
            Assert.True(Reminds(60, 0));
            Assert.False(Reminds(60, 1));
            Assert.True(Reminds(180, 1));
            Assert.False(Reminds(100000, 2));
        }

        [Fact]
        public void TwoRescuesAndNoneForHardMode()
        {
            var had = new List<string>();
            Assert.Equal("realm", Rescue("level20", Place.Realm, false, had));
            Assert.Null(Rescue("level20", Place.Realm, true, had));
            Assert.Null(Rescue("level20", Place.Elsewhere, false, had));
            Assert.Null(Rescue("gods", Place.Realm, false, had));
            had.Add("realm");
            Assert.Null(Rescue("level20", Place.Realm, false, had));
            Assert.Equal("sprites", Rescue("elder", Place.Elder, false, had));
            had.Add("sprites");
            Assert.Null(Rescue("raise", Place.Elder, false, had));
        }

        // what they give can't be sold, traded or won
        [Fact]
        public void TheirGiftsArentForOthers()
        {
            var items = Res.Value.GameData.Items.Values.ToDictionary(i => i.ObjectId, i => i, StringComparer.Ordinal);
            foreach (var id in new[] { "Company Lantern Generator", "Morrow's Relic", "Dorrin's Potion of Max Defense" })
            {
                Assert.True(items[id].Untradeable, id);
                Assert.True(items[id].Soulbound, id);
            }
        }

        [Fact]
        public void EveryoneInTheCompanyExists()
        {
            foreach (var name in Company.Names)
            {
                Assert.True(Res.Value.GameData.IdToObjectType.ContainsKey("Company " + name), name);
                Assert.True(Res.Value.GameData.IdToObjectType.ContainsKey("Company Guide " + name), name);
            }
        }
    }
}
