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
    // The Wyvern's arena: the first-killed dragon's hazard, laid as the Wyvern is born and left to its death (the gold floor
    // then covers it, WyvernDying).
    public partial class DraconisWorld
    {
        // the four quarters' middles
        private static readonly int[] QuarterX = { 120, 136, 120, 136 }, QuarterY = { 119, 119, 135, 135 };

        // a 7x7 X of 33 tiles, row by row
        private static readonly string[] WaterX =
        {
            "XX...XX",
            "XXX.XXX",
            ".XXXXX.",
            "..XXX..",
            ".XXXXX.",
            "XXX.XXX",
            "XX...XX"
        };

        /// <summary>The arena's boundary: LOD White Wall on every tile of the outer ring (x 111 and 145, y 110 and 144,
        /// corners too), never seen before, since the inner walls hid it, so the map (built from first sight before the
        /// stage) has neither wall nor ground there. WyvernDying turns these walls to gold.</summary>
        partial void WyvernRing()
        {
            ushort white = Type("LOD White Wall"), under = Ground("LOD Black Tile");
            for (int x = RingLeft; x <= RingRight; x++)
                for (int y = RingTop; y <= RingBottom; y++)
                {
                    if (x != RingLeft && x != RingRight && y != RingTop && y != RingBottom) continue;
                    if (Map[x, y].TileId == 0xff) SetGround(x, y, under);   // 0xff: no ground
                    PutObject(x, y, white);
                }
        }

        partial void WyvernArena()
        {
            if (!First.HasValue) return;
            switch (First.Value)
            {
                case LodDragon.Pyyr:
                    Pools(Ground("Lava"));
                    break;
                case LodDragon.Limoz:
                    RockBorder();
                    break;
                case LodDragon.Nikao:
                {
                    ushort water = Ground("LOD Water");
                    for (int q = 0; q < 4; q++)
                        for (int r = 0; r < 7; r++)
                            for (int c = 0; c < 7; c++)
                                if (WaterX[r][c] == 'X') SetGround(QuarterX[q] - 3 + c, QuarterY[q] - 3 + r, water);
                    break;
                }
                default:
                    MiasmaBand();
                    break;
            }
        }

        private void Pools(ushort ground)
        {
            for (int q = 0; q < 4; q++)
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++) SetGround(QuarterX[q] + dx, QuarterY[q] + dy, ground);
        }

        /// <summary>Limoz first, with four triangular sections pointing towards the center" (its screenshot: green-topped
        /// rocks in a straight row along the wall).</summary>
        private void RockBorder()
        {
            const int left = RingLeft + 1, top = RingTop + 1, right = RingRight - 1, bottom = RingBottom - 1;   // 112, 111, 144, 143
            const int wedge = 5;
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    int dx = Math.Min(x - left, right - x), dy = Math.Min(y - top, bottom - y);
                    if (dx == 0 || dy == 0 || Math.Abs(dx - dy) <= wedge - Math.Max(dx, dy)) LimozRock(x, y, "LOD Green Rock");
                }
        }

        private void MiasmaBand()
        {
            const int left = RingLeft + 1, top = RingTop + 1, right = RingRight - 1, bottom = RingBottom - 1;   // 112, 111, 144, 143
            ushort plain = Ground("LOD Miasma Ivory"), dark = Ground("LOD Miasma Ivory Dark");
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    bool cross = x == 128 || y == 127;
                    if (x == left || x == right || y == top || y == bottom) SetGround(x, y, plain);
                    else if (x == left + 1 || x == right - 1 || y == top + 1 || y == bottom - 1) SetGround(x, y, cross ? plain : dark);
                    else if (x == left + 2 || x == right - 2 || y == top + 2 || y == bottom - 2)
                    {
                        string edge;
                        if (x == left + 2 && y == top + 2) edge = "Inner BR";
                        else if (x == right - 2 && y == top + 2) edge = "Inner BL";
                        else if (x == left + 2 && y == bottom - 2) edge = "Inner TR";
                        else if (x == right - 2 && y == bottom - 2) edge = "Inner TL";
                        else edge = x == left + 2 ? "Right" : x == right - 2 ? "Left" : y == top + 2 ? "Down" : "Up";
                        if (cross && !edge.StartsWith("Inner")) edge += " Light";
                        SetGround(x, y, Ground("LOD Miasma Ivory " + edge));
                    }
                }
        }
    }
}
