using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    // Limoz's room: its rocks and hazard ground as the
    // first-killed dragon leaves them, all there at his birth and never re-sent; the 3x3 under him goes white 3.0 s after the Death
    // Statue. His fight is BehaviorDb.LairOfDraconisLimoz.cs and logic\behaviors\DraconisWorld.Limoz.cs, which read his phase here.
    public partial class DraconisWorld
    {
        // the phase his table has entered (1-5; 0 dormant, 9 the death line) and when, on the world's clock; true through a P4 excursion
        internal int LimozPhase;
        internal double LimozAt;
        internal bool LimozExcursion;
        // four of the first phase's shields are gone: the chase starts
        internal bool LimozShieldsDown;

        internal void LimozEnter(int phase)
        {
            LimozPhase = phase;
            LimozAt = Clock;
            if (phase != 4) LimozExcursion = false;
        }

        /// <summary>The tick's time for what his fight fires later (a shield's last ring).</summary>
        internal TickTime LimozNow { get { return now; } }

        // the floor x 158-190, y 111-143; a corner triangle is rows of 7, 5, 3, 2, 2, 1, 1 from each corner (84 rocks in all)
        private const int LimozLeft = 158, LimozTop = 111, LimozRight = 190, LimozBottom = 143;
        private static readonly int[] LimozRows = { 7, 5, 3, 2, 2, 1, 1 };

        // the twelve rocks inside; with Pyyr first the first six of these are Volcanic, the rest stay green
        private static readonly int[] LimozSingles = { 163, 138, 167, 126, 179, 121, 181, 129, 184, 116, 184, 139, 163, 120, 170, 115, 171, 142, 174, 122, 175, 134, 187, 126 };
        // Nikao first: nine Blue Rocks and three green ones inside instead
        private static readonly int[] LimozBlue = { 162, 140, 163, 132, 166, 116, 166, 126, 174, 120, 174, 135, 180, 116, 180, 138, 185, 129 };
        private static readonly int[] LimozGreenWithNikao = { 178, 125, 185, 139, 186, 120 };
        // Nikao's water beyond the corners, their rim and the Blue Rocks: the streams through the room, row: x ranges
        private const string LimozStreams =
            "112:182-183 113:182-183 114:181-182 115:166,180-182 116:165,167,179,181 117:165-166,176-180 118:163-165,174-178 119:163-164,173-176 " +
            "120:163-164,173,175 121:163-164,174 122:163-165 123:164-165 124:164-166,190 125:165-166,188-190 126:165,167,187-190 127:166,186-189 " +
            "128:185-187 129:184,186 130:185 131:162-163 132:162,164 133:163-169 134:165-174 135:168-173,175 136:174 137:180 138:179,181 " +
            "139:162,180-182 140:161,163,181-182 141:181-183 142:182-183 143:182";
        // Feargus first: 74 Black Rock Tops (T) and 74 Bots (B), the row and x 158-190
        private static readonly string[] LimozBlack =
        {
            "111 TTTTTTTB.................BTTTBTTB", "112 BTBTTBB...................BBTTBTT", "113 TBTBB.......................BBTBT",
            "114 TTB.........T.................BTT", "115 BTB.........B..............T..BTB", "116 TB........................B....BT",
            "117 TB.............................BT", "118 B...............................B", "119 .....T...........................",
            "120 .....B................T..........", "121 .................T...B...........", "122 ................B................",
            "125 ..........T...................T..", "126 .........B...................B...", "128 ........................T........",
            "129 .......................B.........", "133 ..................T..............", "134 .................B...............",
            "136 T...............................B", "137 BT....T........................BT", "138 BT...B.........................BT",
            "139 BTT.......................BT..BTB", "140 TBT...........................BTB", "141 BTBTT.......................BTBBT",
            "142 TBBBBTT......BT...........BTTBTBB", "143 BTBTBTBT.................BTBBTBBT"
        };

        private static IEnumerable<int[]> LimozCorners()
        {
            for (int i = 0; i < LimozRows.Length; i++)
                for (int j = 0; j < LimozRows[i]; j++)
                {
                    yield return new[] { LimozLeft + j, LimozTop + i };
                    yield return new[] { LimozRight - j, LimozTop + i };
                    yield return new[] { LimozLeft + j, LimozBottom - i };
                    yield return new[] { LimozRight - j, LimozBottom - i };
                }
        }

        private static bool LimozFloor(int x, int y) { return x >= LimozLeft && x <= LimozRight && y >= LimozTop && y <= LimozBottom; }

        // the corners' rim: every floor tile beside a corner rock, up, down or across (40)
        private static IEnumerable<int[]> LimozRim()
        {
            var corners = new HashSet<long>();
            foreach (var c in LimozCorners()) corners.Add(c[0] * 1000L + c[1]);
            var seen = new HashSet<long>();
            int[][] ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            foreach (var c in LimozCorners())
                foreach (var d in ways)
                {
                    int x = c[0] + d[0], y = c[1] + d[1];
                    long k = x * 1000L + y;
                    if (LimozFloor(x, y) && !corners.Contains(k) && seen.Add(k)) yield return new[] { x, y };
                }
        }

        private void LimozRock(int x, int y, string id) => PutObject(x, y, Type(id));

        partial void LimozBirth()
        {
            LimozPhase = 0;
            LimozAt = Clock;
            LimozExcursion = false;
            LimozShieldsDown = false;
            switch (First)
            {
                case LodDragon.Pyyr:
                {
                    // 90 Volcanic Rocks and 6 green; Pyyr Lava under the corners, round them and in a plus round each inner
                    // Volcanic Rock
                    ushort lava = Ground("Pyyr Lava");
                    foreach (var c in LimozCorners())
                    {
                        LimozRock(c[0], c[1], "LOD Volcanic Rock");
                        SetGround(c[0], c[1], lava);
                    }
                    foreach (var c in LimozRim()) SetGround(c[0], c[1], lava);
                    for (int i = 0; i < LimozSingles.Length; i += 2)
                    {
                        int x = LimozSingles[i], y = LimozSingles[i + 1];
                        if (i >= 12)
                        {
                            LimozRock(x, y, "LOD Green Rock");
                            continue;
                        }
                        LimozRock(x, y, "LOD Volcanic Rock");
                        SetGround(x, y, lava);
                        SetGround(x + 1, y, lava);
                        SetGround(x - 1, y, lava);
                        SetGround(x, y + 1, lava);
                        SetGround(x, y - 1, lava);
                    }
                    break;
                }
                case LodDragon.Nikao:
                {
                    // 93 Blue Rocks and 3 green; LOD Water under the corners and the inner Blue Rocks, round the corners and
                    // in the streams
                    ushort water = Ground("LOD Water");
                    foreach (var c in LimozCorners())
                    {
                        LimozRock(c[0], c[1], "LOD Blue Rock");
                        SetGround(c[0], c[1], water);
                    }
                    foreach (var c in LimozRim())
                        if (c[0] != 186 || c[1] != 141) SetGround(c[0], c[1], water);
                    for (int i = 0; i < LimozBlue.Length; i += 2)
                    {
                        LimozRock(LimozBlue[i], LimozBlue[i + 1], "LOD Blue Rock");
                        SetGround(LimozBlue[i], LimozBlue[i + 1], water);
                    }
                    for (int i = 0; i < LimozGreenWithNikao.Length; i += 2) LimozRock(LimozGreenWithNikao[i], LimozGreenWithNikao[i + 1], "LOD Green Rock");
                    foreach (var row in LimozStreams.Split(' '))
                    {
                        var parts = row.Split(':');
                        int y = int.Parse(parts[0]);
                        foreach (var span in parts[1].Split(','))
                        {
                            var ends = span.Split('-');
                            int from = int.Parse(ends[0]), to = int.Parse(ends[ends.Length - 1]);
                            for (int x = from; x <= to; x++) SetGround(x, y, water);
                        }
                    }
                    break;
                }
                case LodDragon.Feargus:
                    // 148 Black Rocks, every one of the 96 places among them; no hazard ground
                    foreach (var row in LimozBlack)
                    {
                        int y = int.Parse(row.Substring(0, 3));
                        for (int i = 4; i < row.Length; i++)
                        {
                            if (row[i] == 'T') LimozRock(LimozLeft + i - 4, y, "LOD Black Rock Top");
                            else if (row[i] == 'B') LimozRock(LimozLeft + i - 4, y, "LOD Black Rock Bot");
                        }
                    }
                    break;
                default:
                    // Limoz first: 96 Green Rocks on the green floor
                    foreach (var c in LimozCorners()) LimozRock(c[0], c[1], "LOD Green Rock");
                    for (int i = 0; i < LimozSingles.Length; i += 2) LimozRock(LimozSingles[i], LimozSingles[i + 1], "LOD Green Rock");
                    break;
            }
        }

        partial void LimozDeathLine()
        {
            // the shields and the size go in the fight (LimozControl's phase 9); no ground changes at the line
            LimozEnter(9);
        }

        partial void LimozDeath()
        {
            RemoveAll("LOD Veridian Soul Shard", "LOD Abundant Shield Projectile", "LOD Limoz Shot Spawner");
            // 3.0 s after the Death Statue the 3x3 under him turns from LOD Green Tile to LOD White Tile
            Later(3000, () =>
            {
                ushort white = Ground("LOD White Tile");
                var d = DragonOf(LodDragon.Limoz);
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++) SetGround((int) d.RoomX + x, (int) d.RoomY + y, white);
            });
        }
    }
}
