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
            Assert.Equal(new[] { 5, 5, 4, 4, 3, 3, 0, 0 }, new[] { 0, 4, 5, 9, 10, 19, 20, 80 }.Select(CompanyRules.InRealm));
            foreach (var chain in new[] { false, true })
            {
                var by = Enumerable.Range(1, 30).Select(n => CompanyRules.InDungeon(n, chain)).ToArray();
                Assert.Equal(by.OrderByDescending(n => n), by);
                Assert.Equal(0, by[^1]);
                Assert.Equal(0, CompanyRules.ForHelp(30, chain));
                Assert.InRange(CompanyRules.ForHelp(1, chain), by[0], Company.Names.Length);
            }
            Assert.True(CompanyRules.InDungeon(1, true) > CompanyRules.InDungeon(1, false));
        }

        [Fact]
        public void AMonsterAPlayerWantsIsThePlayers()
        {
            // nobody's: theirs; a player by it who hasn't hit it yet: the rest is theirs; one a player hit pays the player
            Assert.Equal(0, CompanyRules.Floor(1000, false, 20));
            Assert.Equal(250, CompanyRules.Floor(1000, false, CompanyRules.Hands));
            Assert.Equal(1, CompanyRules.Floor(1, false, 1));
            Assert.Equal(0, CompanyRules.Floor(1000, true, 1));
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

        // the party fights an event or a boss and never takes it, over minutes, however many they are
        [Fact]
        public void AnEventsKillIsAPlayers()
        {
            foreach (var max in new[] { 1, 7, 40000, 900000 })
            {
                Assert.True(CompanyRules.EventFloor(max, false) * 2 >= max);
                Assert.True(CompanyRules.EventFloor(max, true) * 4 >= max);
                Assert.True(CompanyRules.BossFloor(max) * 4 >= max);
            }
            foreach (var party in new[] { 2, 3, 5 })
            {
                const int Max = 60000;
                float ASecond(Func<float, int> hit) => Enumerable.Range(0, party).Sum(who => hit(Company.Cadence(who)) / Company.Cadence(who));
                Assert.InRange((Max - CompanyRules.EventFloor(Max, false)) / ASecond(c => CompanyRules.EventHit(Max, c, party, false)), 200, 300);
                Assert.InRange((Max - CompanyRules.EventFloor(Max, true)) / ASecond(c => CompanyRules.EventHit(Max, c, party, true)), 150, 220);
                Assert.InRange((Max - CompanyRules.BossFloor(Max)) / ASecond(c => CompanyRules.BossHit(Max, c, party)), 180, 280);
            }
        }

        [Fact]
        public void TheyAnswerAHelloAndNotEveryWord()
        {
            Assert.Equal(CompanyLines.When.Greet, CompanyLines.Answers("Hello!"));
            Assert.Equal(CompanyLines.When.Thanks, CompanyLines.Answers("ty oda"));
            Assert.Null(CompanyLines.Answers("anyone selling a potion of defense, hi"));
            Assert.Null(CompanyLines.Answers("behind you"));
            Assert.Null(CompanyLines.Answers(""));
        }

        // Oda is a help, not a second priest: a slow fight's worth, never a tank's
        [Fact]
        public void WhatTheyDoForPlayersIsALittle()
        {
            foreach (var max in new[] { 100, 670, 1200 })
                Assert.InRange(CompanyRules.Heals(max) / CompanyRules.HealEveryS / max, 0.005, 0.04);
            Assert.True(CompanyRules.ShoutMs / 1000f < CompanyRules.ShoutEveryS / 3);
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
        }

        // eight of them beat the raised Limon (45,000 health) in under a minute of the time he can be hurt, and three deal with what he sends after the player
        [Fact]
        public void TheCompanyBeatsTheRaisedLimonWithThem()
        {
            const int Max = 45000;
            var hits = Max / (float)RaisedHit(Max);
            Assert.InRange(hits / Company.Names.Length * RaisedEveryS, 20, 60);
            Assert.Equal(3, Enumerable.Range(0, Company.Names.Length).Count(Guards));
            Assert.True(Guarded(540, Max));         // a Wailing Soul
            Assert.False(Guarded(200000, Max));     // his elements
            Assert.True(ShoutMs > ShoutEveryS * 1000);
            Assert.True(Heals(700, true) / HealEveryS(true) > 2 * Heals(700, false) / HealEveryS(false));
        }

        [Fact]
        public void NobodyDiesInTheirOwnElderSpriteWorld()
        {
            foreach (var place in Enum.GetValues<Place>())
            {
                Assert.Equal(place == Place.Elder, Undying(place, false));
                Assert.False(Undying(place, true));
            }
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
