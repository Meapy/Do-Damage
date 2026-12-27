using System;
using System.IO;
using System.Linq;
using Shared;
using Shared.resources;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    public class ServerEventsTests
    {
        private static DateTime Utc(int month, int day, int hour = 0, int minute = 0, int second = 0) =>
            new DateTime(2026, month, day, hour, minute, second, DateTimeKind.Utc);

        private static ServerEvent[] SweetTreats() => new[]
        {
            new ServerEvent { name = "Halloween Sweet Treats", start = Utc(10, 30), end = Utc(11, 7), potionChance = 2, potionAmount = 2 }
        };

        [Fact]
        public void RunsFromItsStartUntilJustBeforeItsEnd()
        {
            var events = SweetTreats();
            Assert.Empty(ServerEvents.Active(events, Utc(10, 29, 23, 59, 59)));
            Assert.Single(ServerEvents.Active(events, Utc(10, 30)));
            Assert.Single(ServerEvents.Active(events, Utc(11, 6, 23, 59, 59)));
            Assert.Empty(ServerEvents.Active(events, Utc(11, 7)));
            Assert.Empty(ServerEvents.Active(events, Utc(12, 25)));
        }

        [Fact]
        public void DoublesPotionChanceAndAmountOnlyWhileItRuns()
        {
            var events = SweetTreats();
            Assert.Equal(2, ServerEvents.PotionChance(events, Utc(11, 1)));
            Assert.Equal(2, ServerEvents.PotionAmount(events, Utc(11, 1)));
            Assert.Equal(1, ServerEvents.PotionChance(events, Utc(11, 7)));
            Assert.Equal(1, ServerEvents.PotionAmount(events, Utc(11, 7)));
            Assert.Equal(1, ServerEvents.PotionChance(null, Utc(11, 1)));
            Assert.Equal(1, ServerEvents.PotionAmount(new ServerEvent[0], Utc(11, 1)));
        }

        [Fact]
        public void TheChanceIsCappedAndStacksWithTheBoosts()
        {
            var chance = ServerEvents.PotionChance(SweetTreats(), Utc(11, 1));
            // a 16% potion, with no boosts: 32%
            Assert.Equal(0.32, Loot.Chance(0.16 * chance, 1, 1), 10);
            // with a 30% weekend and the Legends' 1%: the event's 32% times 1.31
            Assert.Equal(0.32 * (1 + LootBoosts.Total(false, true, 0.3, 0)), Loot.Chance(0.16 * chance, 1 + LootBoosts.Total(false, true, 0.3, 0), 1), 10);
            // never past a sure drop, then halved in an arena
            Assert.Equal(1, Loot.Chance(0.8 * chance, 1.5, 1), 10);
            Assert.Equal(0.5, Loot.Chance(0.8 * chance, 1.5, 0.5), 10);
        }

        [Fact]
        public void CoversTheStatPotionsOnly()
        {
            foreach (var stat in ServerEvents.Stats)
            {
                Assert.True(ServerEvents.IsStatPotion($"Potion of {stat}"));
                Assert.True(ServerEvents.IsStatPotion($"Potion of {stat} (SB)"));
                Assert.True(ServerEvents.IsStatPotion($"Greater Potion of {stat}"));
                Assert.False(ServerEvents.IsStatPotion($"Potion of Max {stat}"));
                Assert.False(ServerEvents.IsStatPotion($"Candy of Extreme {stat}"));
            }
            Assert.False(ServerEvents.IsStatPotion("Potion of Health1"));
            Assert.False(ServerEvents.IsStatPotion(null));
        }

        [Fact]
        public void TellsPlayersWhatItDoesAndUntilWhen()
        {
            Assert.Equal("Halloween Sweet Treats: potions drop twice as often, and twice as many, until the end of 6 November (UTC)!",
                SweetTreats()[0].Message());
        }

        [Fact]
        public void OverlappingEventsMultiply()
        {
            var events = SweetTreats().Append(new ServerEvent { name = "x", start = Utc(11, 1), end = Utc(11, 2), potionChance = 1.5 }).ToArray();
            Assert.Equal(3, ServerEvents.PotionChance(events, Utc(11, 1, 12)), 10);
            Assert.Equal(2, ServerEvents.PotionAmount(events, Utc(11, 1, 12)));
        }

        [Fact]
        public void TheWorldServersConfigHasTheEventInUtc()
        {
            var config = ServerConfig.ReadJson(File.ReadAllText(Path.Combine(SourceDir(), "WorldServer", "wServer.json")));
            var e = config.serverSettings.events.Single(x => x.name == "Halloween Sweet Treats");
            Assert.Equal(Utc(10, 30), e.start);
            Assert.Equal(Utc(11, 7), e.end);
            Assert.Equal(DateTimeKind.Utc, e.start.Kind);
            Assert.Equal(DateTimeKind.Utc, e.end.Kind);
            Assert.Equal(2, e.potionChance);
            Assert.Equal(2, e.potionAmount);
            Assert.True(e.ActiveAt(Utc(11, 3)));
            Assert.False(e.ActiveAt(Utc(11, 7)));
        }

        [Fact]
        public void TheNecromanticHarvestDoublesTheRelicUntilTheEndOfNovember()
        {
            var config = ServerConfig.ReadJson(File.ReadAllText(Path.Combine(SourceDir(), "WorldServer", "wServer.json")));
            var events = config.serverSettings.events;
            var e = events.Single(x => x.name == "Necromantic Harvest");
            Assert.Equal(2, e.relicChance);
            Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), e.end);
            Assert.Equal(DateTimeKind.Utc, e.end.Kind);
            Assert.True(e.start <= Utc(11, 13));

            Assert.Equal(1, ServerEvents.RelicChance(events, Utc(11, 12)));
            Assert.Equal(2, ServerEvents.RelicChance(events, Utc(11, 13)));
            Assert.Equal(2, ServerEvents.RelicChance(events, Utc(11, 30, 23, 59, 59)));
            Assert.Equal(1, ServerEvents.RelicChance(events, Utc(12, 1)));
            // nothing else changes: the potions stay as they are
            Assert.Equal(1, ServerEvents.PotionChance(events, Utc(11, 20)));
            Assert.Equal(1, ServerEvents.RelicChance(SweetTreats(), Utc(11, 1)));
            Assert.Equal(1, ServerEvents.RelicChance(null, Utc(11, 20)));

            Assert.Equal($"{e.name}: Necromantic Relics drop twice as often from the Elder bosses, until the end of 30 November (UTC)!", e.Message());
        }

        [Fact]
        public void TwinAscentDoublesTheCruciblesClimbsForTwoWeeks()
        {
            var config = ServerConfig.ReadJson(File.ReadAllText(Path.Combine(SourceDir(), "WorldServer", "wServer.json")));
            var events = config.serverSettings.events;
            var e = events.Single(x => x.name == "Twin Ascent");
            Assert.Equal(2, e.crucibleClimbs);
            Assert.Equal(TimeSpan.FromDays(14), e.end - e.start);
            Assert.Equal(DateTimeKind.Utc, e.end.Kind);

            Assert.Equal(1, ServerEvents.CrucibleClimbs(events, Utc(11, 21, 23, 59, 59)));
            Assert.Equal(2, ServerEvents.CrucibleClimbs(events, Utc(11, 22)));
            Assert.Equal(2, ServerEvents.CrucibleClimbs(events, Utc(12, 5, 23, 59, 59)));
            Assert.Equal(1, ServerEvents.CrucibleClimbs(events, Utc(12, 6)));
            Assert.Equal(1, ServerEvents.CrucibleClimbs(null, Utc(11, 25)));
            // the champions' white bags twice as often, over the same days
            Assert.Equal(2, e.crucibleWhiteChance);
            Assert.Equal(1, ServerEvents.CrucibleWhiteChance(events, Utc(11, 21, 23, 59, 59)));
            Assert.Equal(2, ServerEvents.CrucibleWhiteChance(events, Utc(11, 22)));
            Assert.Equal(2, ServerEvents.CrucibleWhiteChance(events, Utc(12, 5, 23, 59, 59)));
            Assert.Equal(1, ServerEvents.CrucibleWhiteChance(events, Utc(12, 6)));
            Assert.Equal(1, ServerEvents.CrucibleWhiteChance(null, Utc(11, 25)));
            // nothing else changes
            Assert.Equal(1, ServerEvents.PotionChance(events, Utc(12, 3)));
            Assert.Equal(1, ServerEvents.RelicChance(events, Utc(12, 3)));

            Assert.Equal($"{e.name}: you may climb the Crucible twice as often each day, and its champions' white bags drop twice as often, until the end of 5 December (UTC)!", e.Message());
        }

        // Twin Ascent's climbs again over the New Year, without its white bags
        [Fact]
        public void SecondAscentDoublesTheCruciblesClimbsUntilTheNinthOfJanuary()
        {
            var config = ServerConfig.ReadJson(File.ReadAllText(Path.Combine(SourceDir(), "WorldServer", "wServer.json")));
            var events = config.serverSettings.events;
            var e = events.Single(x => x.name == "Second Ascent");
            Assert.Equal(1, ServerEvents.CrucibleClimbs(events, Utc(12, 25, 23, 59, 59)));
            Assert.Equal(2, ServerEvents.CrucibleClimbs(events, Utc(12, 26)));
            Assert.Equal(2, ServerEvents.CrucibleClimbs(events, new DateTime(2027, 1, 9, 23, 59, 59, DateTimeKind.Utc)));
            Assert.Equal(1, ServerEvents.CrucibleClimbs(events, new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc)));
            Assert.Equal(1, ServerEvents.CrucibleWhiteChance(events, Utc(12, 30)));
            Assert.Equal("Second Ascent: you may climb the Crucible twice as often each day, until the end of 9 January (UTC)!", e.Message());
        }

        // Every white bag and the Necromantic Relic 1.5 times as often, two weeks over the New Year
        [Fact]
        public void WhiteWinterRaisesWhiteBagsAndRelicsUntilTheTenthOfJanuary()
        {
            var config = ServerConfig.ReadJson(File.ReadAllText(Path.Combine(SourceDir(), "WorldServer", "wServer.json")));
            var events = config.serverSettings.events;
            var e = events.Single(x => x.name == "White Winter");
            var last = new DateTime(2027, 1, 10, 23, 59, 59, DateTimeKind.Utc);
            Assert.Equal(DateTimeKind.Utc, e.end.Kind);
            foreach (var chance in new Func<ServerEvent[], DateTime, double>[] { ServerEvents.WhiteChance, ServerEvents.RelicChance })
            {
                Assert.Equal(1, chance(events, Utc(12, 26, 23, 59, 59)));
                Assert.Equal(1.5, chance(events, Utc(12, 27)));
                Assert.Equal(1.5, chance(events, last));
                Assert.Equal(1, chance(events, last.AddSeconds(1)));
                Assert.Equal(1, chance(null, Utc(12, 30)));
            }
            Assert.Equal("White Winter: white bags drop 1.5 times as often, and Necromantic Relics drop 1.5 times as often from the Elder bosses, until the end of 10 January (UTC)!", e.Message());
        }

        // Which drops the events multiply: what's in a white bag by whiteChance, a Crucible champion's
        // by its own as well, stat potions by theirs, and the relic not here (it's in its own chance)
        [Fact]
        public void EachDropGetsItsOwnEventRate()
        {
            Item Drop(string id, int bag) => new Item(0x8C00, System.Xml.Linq.XElement.Parse(
                $"<Object type=\"0x8C00\" id=\"{id}\"><Class>Equipment</Class><Item /><SlotType>10</SlotType><BagType>{bag}</BagType></Object>"));
            var events = new[]
            {
                new ServerEvent { name = "x", start = Utc(12, 1), end = Utc(12, 9), whiteChance = 2, crucibleWhiteChance = 3, potionChance = 5, relicChance = 7 }
            };
            double Rate(Item item, int day = 5) => Loot.EventRate(item, events, Utc(12, day));
            Assert.Equal(2, Rate(Drop("A white bag's item", 6)));
            Assert.Equal(6, Rate(Drop("Nerissa's Tidepearl", 6)));
            Assert.Equal(5, Rate(Drop("Potion of Life", 5)));
            Assert.Equal(1, Rate(Drop("A cyan bag's item", 4)));
            Assert.Equal(1, Rate(Drop("Necromantic Relic", 9)));
            Assert.Equal(1, Rate(Drop("A white bag's item", 6), 9));
        }

        private static string SourceDir()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "betterSkillys.sln")))
                dir = dir.Parent;
            return dir.FullName;
        }
    }
}
