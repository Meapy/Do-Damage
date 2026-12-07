using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Shared;
using Shared.resources;
using Xunit;

namespace Tests
{
    // The Records' Death fame (FameStats.Expected): what a death would pay now, every bonus listed
    // met or not, summed as a death sums them; the Oryx chains' bonuses; and the bonuses that ask
    // for dungeons, events and maxed stats.
    public class DeathFameTests
    {
        private static readonly ushort[] Nothing = { 0xffff, 0xffff, 0xffff, 0xffff };
        private static readonly CharacterModel Lowly = new CharacterModel { Id = 5, Level = 10 };

        private static FameBonusLine Line(FameStats stats, string name, CharacterModel? character = null)
            => stats.Expected(new XmlData(), character ?? Lowly, 1000, Nothing, 99999).Lines.Single(l => l.Name == name);

        [Fact]
        public void EveryBonusIsListedMetOrNotAndTheyAddUp()
        {
            // a maxed level 20 that never teleported, nothing worn, no best fame before
            var stats = new FameStats { Shots = 100, ShotsThatDamage = 60, PotionsDrunk = 3, SpecialAbilityUses = 5, MonsterKills = 10 };
            var (total, lines) = stats.Expected(new XmlData(), new CharacterModel { Id = 1, Level = 20, Maxed = 8 }, 1000, Nothing, null);

            var met = lines.Where(l => l.Met).Select(l => l.Name).ToArray();
            Assert.Equal(new[] { "Boots on the Ground", "Maxed", "Friend of the Cubes", "Accurate", "Sharpshooter", "First Born" }.OrderBy(n => n), met.OrderBy(n => n));
            Assert.Contains(lines, l => l.Name == "Chain Breaker" && !l.Met && l.Amount == 0);
            Assert.Contains(lines, l => l.Name == "Well Equipped" && !l.Met);
            Assert.All(lines.Where(l => !l.Met), l => Assert.Equal(0, l.Amount));
            Assert.Equal(1000 + lines.Sum(l => l.Amount), total);
            // each on the fame and the bonuses before it: a quarter of 1000, then a tenth of 1250
            Assert.Equal(250, lines.Single(l => l.Name == "Boots on the Ground").Amount);
            Assert.Equal(125, lines.Single(l => l.Name == "Maxed").Amount);
        }

        [Fact]
        public void TheOldOddBonusesAreGone()
        {
            var names = FameStats.AllBonuses.Select(b => b.Name).ToArray();
            foreach (var gone in new[] { "Ancestor", "Pacifist", "Thirsty", "Mundane" })
                Assert.DoesNotContain(gone, names);
            Assert.Equal(names.Length, names.Distinct().Count());
        }

        [Fact]
        public void FirstBornNeedsToBeatTheBestFameBefore()
        {
            var stats = new FameStats { Teleports = 1, PotionsDrunk = 1, ShotsThatDamage = 1, Shots = 100 };
            Assert.True(stats.Expected(new XmlData(), Lowly, 500, Nothing, 400).Lines.Single(l => l.Name == "First Born").Met);
            var (total, lines) = stats.Expected(new XmlData(), Lowly, 500, Nothing, 900);
            Assert.False(lines.Single(l => l.Name == "First Born").Met);
            Assert.Equal(500, total);
        }

        [Fact]
        public void OryxChainsCountAndKeep()
        {
            var stats = new FameStats { Teleports = 1, ChainsCompleted = 1 };
            Assert.Equal(100, Line(stats, "Chain Breaker").Amount);
            Assert.False(Line(stats, "Bane of the Mad God").Met);
            Assert.EndsWith("(1/5)", Line(stats, "Bane of the Mad God").Description);

            stats.ChainsCompleted = 5;
            var kept = FameStats.Read(stats.Write());
            Assert.Equal(5, kept.ChainsCompleted);
            Assert.True(Line(kept, "Bane of the Mad God").Met);
            // a character from before the count starts at none
            Assert.Equal(0, FameStats.Read(new FameStats { MonsterKills = 3 }.Write().Take(25 * 5).ToArray()).ChainsCompleted);
        }

        [Fact]
        public void DungeonSetsNeedEveryOneAndSayWhatsLeft()
        {
            var stats = new FameStats { Teleports = 1 };
            foreach (var d in FameStats.SpelunkerDungeons.Skip(1))
                stats.MarkCleared(d);
            var line = Line(stats, "Spelunker");
            Assert.False(line.Met);
            var need = FameStats.SpelunkerDungeons.Length;
            Assert.StartsWith($"Cleared every one of the realm's lesser dungeons past the classic ten ({need - 1}/{need})\nStill to clear: ", line.Description);
            Assert.EndsWith(FameStats.SpelunkerDungeons[0], line.Description);

            stats.MarkCleared(FameStats.SpelunkerDungeons[0]);
            var kept = FameStats.Read(stats.Write());
            Assert.True(Line(kept, "Spelunker").Met);
            Assert.DoesNotContain("\n", Line(kept, "Spelunker").Description);
            // the others are kept apart
            Assert.False(Line(kept, "Pathfinder").Met);
            Assert.False(Line(kept, "Elder Tunnel Rat").Met);

            // the classic ten go by their counts, as characters from before kept them
            var classic = new FameStats
            {
                PirateCavesCompleted = 1, UndeadLairsCompleted = 2, AbyssOfDemonsCompleted = 1, SnakePitsCompleted = 1,
                SpiderDensCompleted = 1, SpriteWorldsCompleted = 1, TombsCompleted = 1, TrenchesCompleted = 1,
                JunglesCompleted = 1, ManorsCompleted = 0,
            };
            Assert.EndsWith("Still to clear: Manor of the Immortals", Line(classic, "Tunnel Rat").Description);
            classic.ManorsCompleted = 1;
            Assert.True(Line(classic, "Tunnel Rat").Met);
        }

        [Fact]
        public void EveryTrackedDungeonKeepsItsOwnBit()
        {
            var tracked = FameStats.TrackedDungeons;
            for (var i = 0; i < tracked.Count; i++)
            {
                var stats = new FameStats();
                stats.MarkCleared(tracked[i]);
                var kept = FameStats.Read(stats.Write());
                Assert.Equal(new[] { tracked[i] }, tracked.Where(kept.HasCleared).ToArray());
            }
        }

        [Fact]
        public void EveryDungeonABonusAsksForIsARealDungeon()
        {
            // the worlds that are dungeons, as QuestTracker.DungeonCleared names them (their ids)
            var dir = Path.Combine(AppContext.BaseDirectory, "resources", "xml");
            var dungeons = new HashSet<string>();
            foreach (var file in Directory.GetFiles(dir, "*.xml", SearchOption.AllDirectories))
            {
                XDocument doc;
                try { doc = XDocument.Load(file); }
                catch { continue; }
                foreach (var w in doc.Descendants("World").Where(w => w.Element("Dungeon") != null))
                    dungeons.Add((string)w.Attribute("id"));
            }
            var sets = FameStats.AllBonuses.Where(b => b.Dungeons != null).ToArray();
            Assert.Equal(6, sets.Length);
            var tracked = FameStats.TrackedDungeons.ToHashSet();
            Assert.Equal(FameStats.TrackedDungeons.Count, tracked.Count);
            foreach (var b in sets)
                foreach (var d in b.Dungeons)
                {
                    Assert.True(dungeons.Contains(d), $"{b.Name}: {d} isn't a dungeon");
                    Assert.True(b.Name == "Tunnel Rat" || tracked.Contains(d), $"{b.Name}: {d} isn't tracked");
                }
            // no dungeon in two sets
            var all = sets.SelectMany(b => b.Dungeons).ToArray();
            Assert.Equal(all.Length, all.Distinct().Count());
        }

        [Fact]
        public void ElderClearsEventsAndMaxedStatsCount()
        {
            var stats = new FameStats { Teleports = 1, ElderDungeonsCompleted = FameStats.ElderDelverClears - 1, EventBossesHelped = FameStats.EventHunterBosses };
            Assert.False(Line(stats, "Elder Delver").Met);
            Assert.EndsWith($"({FameStats.ElderDelverClears - 1}/{FameStats.ElderDelverClears})", Line(stats, "Elder Delver").Description);
            Assert.True(Line(stats, "Event Hunter").Met);
            stats.ElderDungeonsCompleted++;
            var kept = FameStats.Read(stats.Write());
            Assert.True(Line(kept, "Elder Delver").Met);
            Assert.Equal(FameStats.EventHunterBosses, kept.EventBossesHelped);

            Assert.False(Line(stats, "Maxed", new CharacterModel { Id = 5, Level = 20, Maxed = 7 }).Met);
            Assert.EndsWith("(7/8)", Line(stats, "Maxed", new CharacterModel { Id = 5, Level = 20, Maxed = 7 }).Description);
            Assert.True(Line(stats, "Maxed", new CharacterModel { Id = 5, Level = 20, Maxed = 8 }).Met);
        }

        [Fact]
        public void ANewerServersRecordsArePassedOver()
        {
            // an id this server doesn't know, then one it does: the unknown one's count is skipped whole
            var bytes = new FameStats { ChainsCompleted = 3 }.Write().ToList();
            bytes.InsertRange(0, new byte[] { 200, 0, 0, 0, 26 });
            Assert.Equal(3, FameStats.Read(bytes.ToArray()).ChainsCompleted);
        }
    }
}
