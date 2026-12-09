using System;

namespace Shared.resources
{
    // Which event's maps play now: a world whose map "<map>.jm" has an event copy "<map> <event>.jm"
    // (and its floors, "<map> <event> 1.jm" and up) plays that copy while the event is on
    // (World.LoadMapFromData). serverSettings.mapEvent names one by hand; empty, the seasons decide
    // (`Seasons`), each year again; "none" turns them off.
    public static class MapEvents
    {
        public const string Christmas = "Christmas";
        public const string None = "none";

        // (event, month, UTC): Christmas all December (tools/build_nexus_christmas.py, the Nexus
        // islands snowed in), back to the islands as they are on 1 January.
        private static readonly (string Event, int Month)[] Seasons = { (Christmas, 12) };

        public static string Current(string configured, DateTime utcNow)
        {
            if (configured == None)
                return "";
            if (!string.IsNullOrEmpty(configured))
                return configured;
            foreach (var (name, month) in Seasons)
                if (utcNow.Month == month)
                    return name;
            return "";
        }

        // "<map> <event>.jm" for "<map>.jm", or null for an empty event or a map that isn't a .jm
        public static string EventMap(string map, string mapEvent) =>
            string.IsNullOrEmpty(mapEvent) || map == null || !map.EndsWith(".jm") ? null : $"{map[..^3]} {mapEvent}.jm";
    }
}
