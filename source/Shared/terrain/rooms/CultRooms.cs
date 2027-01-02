namespace Shared.terrain.rooms
{
    // The Cultist Hideout's two rooms, from Exalted Sanctum's (realm/worlds/CultistHideoutPrefabs.cs, AGPL-3.0,
    // as this repository); CultLayout stamps them at the ends of its corridors. A piece is a letter a square
    // (LostHallsRooms.Piece).
    public static class CultRooms
    {
        /// <summary>The pentagram's room, and the corridor into it from the south. The star's middle is (21, 21).</summary>
        public static readonly LostHallsRooms.Piece BossRoom = new LostHallsRooms.Piece("BossRoom",
            new[]
            {
                "|", "|LH Cult Wall", "LH Cult Main Tile|", "LH Cult Main Tile|", "LH Cult Main Tile|LH Pent 1", "LH Cult Main Tile|LH Pent 2",
                "LH Cult Main Tile|LH Pent 3", "LH Cult Main Tile|LH Pent 4", "LH Cult Main Tile|LH Pent 5", "LH Cult Main Tile|LH Pent 6",
                "LH Cult Main Tile|LH Pent 7", "LH Cult Main Tile|LH Pent 8", "LH Cult Main Tile|LH Pent 9", "LH Cult Main Tile|LH Pent 10",
                "LH Cult Main Tile|LH Pent 11", "LH Cult Main Tile|LH Pent 12", "LH Cult Main Tile|LH Pent 13", "LH Cult Main Tile|LH Pent 14",
                "LH Cult Main Tile|LH Pent 15", "LH Cult Main Tile|LH Pent 16", "LH Cult Main Tile|LH Pent 17", "LH Cult Main Tile|LH Pent 18",
                "LH Cult Main Tile|LH Pent 19", "LH Cult Main Tile|LH Pent 20", "LH Cult Main Tile|LH Pent 21", "LH Cult Main Tile|LH Pent 23",
                "LH Cult Main Tile|LH Pent 24", "LH Cult Main Tile|LH Pent 25", "LH Cult Main Tile|LH Pent 26", "LH Cult Main Tile|LH Pent 27",
                "LH Cult Main Tile|LH Pent 28", "LH Cult Main Tile|LH Pent 29", "LH Cult Main Tile|LH Pent 30", "LH Cult Main Tile|LH Pent 31",
                "LH Cult Main Tile|LH Pent 32", "LH Cult Main Tile|LH Pent 33", "LH Cult Main Tile|LH Pent 34", "LH Cult Main Tile|LH Pent 35",
                "LH Cult Main Tile|LH Pent 36", "LH Cult Main Tile|LH Pent 37", "LH Cult Main Tile|LH Pent 38", "LH Cult Main Tile|LH Pent 39",
                "LH Cult Main Tile|LH Pent 40", "LH Cult Main Tile|LH Pent 41", "LH Cult Main Tile|LH Pent 42", "LH Cult Main Tile|LH Pent 43",
                "LH Cult Main Tile|LH Pent 44", "LH Cult Main Tile|LH Pent 45", "LH Cult Main Tile|LH Pent 46", "LH Cult Main Tile|LH Pent 47",
                "LH Cult Main Tile|LH Pent 48", "LH Cult Main Tile|LH Pent 49",
            },
            new[]
            {
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBAAAAABBBBBBBBBBBBBBBBBBBBBBBAAAAABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBAAAAABBBBBBBBBBBBBBBBBBBBBBBAAAAABBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCCCCCCCCCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCCDEFGHCCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCIJKCLMNCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCOPQRSTUCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCVWXCYZabBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCcdefghiCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCjklmnopCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCCqrstuvCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBCCCwxyCCCBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBAAAAABBBBBBBBBBBBBBBBBBBBBBBAAAAABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBA...ABBBBBBBBBBBBBBBBBBBBBBBA...ABBBBA",
                "ABBBBAAAAABBBBBBBBBBBBBBBBBBBBBBBAAAAABBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAABBBBBBBAAAAAAAAAAAAAAAAAA",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
                ".................ABBBBBBBA.................",
            });

        /// <summary>Two graves behind a passage in a corridor's north wall: its bottom row stands on that wall.</summary>
        public static readonly LostHallsRooms.Piece LoreRoom = new LostHallsRooms.Piece("LoreRoom",
            new[]
            {
                "|", "|LH Cult Wall", "LH Cult Main Tile|", "LH Cult Main Tile|LH Cult Prop9", "LH Cult Main Tile|LH Cult Prop8",
                "LH Cult Main Tile|LH Cult Prop6", "LH Cult Bloody Tile|", "Grey Dirt|Holloween Gravestone", "LH Cult Main Tile|LH Cult Prop1",
                "LH Cult Main Tile|LH Big Candle", "Grey Dirt|", "LH Cult Main Tile|LH Cult Prop3", "LH Cult Main Tile|LH Small Candle",
                "LH Cult Main Tile|LH Cult Prop4", "LH Cult Top Tile H|",
            },
            new[]
            {
                "AAAAAAAAAAAA",
                "ABBBBCBBBDBA",
                "AEBBBBBBBBFA",
                "ABBGBHBIGBBA",
                "ABBJBBBBJBBA",
                "ABKBLBBBBBBA",
                "ABBBBBBBBBMA",
                "AAAAANNAAAAA",
                "....ABBA....",
                "....ABBA....",
                "....ABBA....",
                "....ANNA....",
                "AAAAABBAAAAA",
            });
    }
}
