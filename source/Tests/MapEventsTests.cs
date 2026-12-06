using System;
using System.IO;
using Shared;
using Shared.resources;
using Xunit;

namespace Tests
{
    // The seasons' maps (Shared/resources/MapEvents.cs): the Nexus islands at Christmas all
    // December, tools/build_nexus_christmas.py
    public class MapEventsTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0, int second = 0) =>
            new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc);

        [Fact]
        public void ChristmasAllDecemberEachYear()
        {
            Assert.Equal("", MapEvents.Current("", Utc(2026, 11, 30, 23, 59, 59)));
            Assert.Equal(MapEvents.Christmas, MapEvents.Current("", Utc(2026, 12, 1)));
            Assert.Equal(MapEvents.Christmas, MapEvents.Current("", Utc(2026, 12, 31, 23, 59, 59)));
            Assert.Equal("", MapEvents.Current("", Utc(2027, 1, 1)));
            Assert.Equal(MapEvents.Christmas, MapEvents.Current(null, Utc(2027, 12, 6)));
        }

        [Fact]
        public void TheSettingWinsAndNoneTurnsTheSeasonsOff()
        {
            Assert.Equal("Halloween", MapEvents.Current("Halloween", Utc(2026, 12, 6)));
            Assert.Equal("", MapEvents.Current(MapEvents.None, Utc(2026, 12, 6)));
        }

        [Fact]
        public void EventMapNamesTheCopy()
        {
            Assert.Equal("Exalt/Nexus Islands Christmas.jm", MapEvents.EventMap("Exalt/Nexus Islands.jm", MapEvents.Christmas));
            Assert.Null(MapEvents.EventMap("Exalt/Nexus Islands.jm", ""));
            Assert.Null(MapEvents.EventMap("generated", MapEvents.Christmas));
        }

        [Fact]
        public void TheNexusIslandsHaveAChristmasCopyOfEveryFloor()
        {
            var data = Res.Value.GameData;
            Assert.NotNull(data.GetWorldData("Exalt/Nexus Islands Christmas.jm"));
            for (var i = 1; data.GetWorldData($"Exalt/Nexus Islands {i}.jm") != null; i++)
                Assert.NotNull(data.GetWorldData($"Exalt/Nexus Islands Christmas {i}.jm"));
        }
    }
}
