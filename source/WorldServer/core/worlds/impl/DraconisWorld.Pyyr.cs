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
    // Pyyr's room: the eggs, the first-killed dragon's
    // hazard, the lava floods and the floor put back at the death. Offsets are from the centre tile 81,127; the floor is x 65-97,
    // y 111-143. The fight is BehaviorDb.LairOfDraconisPyyr.cs.
    public partial class DraconisWorld
    {
        // the eggs, ten clusters along the room's edge, each one Egg 1 (a first-phase shard hatches on it), one Egg 2 (a
        // fourth-phase shard) and two to four fakes.
        internal static readonly float[] PyyrEgg1 =
        {
            67.5f, 118.5f, 67.5f, 127.5f, 68.5f, 137.5f, 72.5f, 113.5f, 75.5f, 141.5f, 81.5f, 112.5f, 82.5f, 140.5f, 91.5f, 117.5f,
            93.5f, 137.5f, 95.5f, 127.5f
        };

        internal static readonly float[] PyyrEgg2 =
        {
            67.5f, 128.5f, 67.5f, 138.5f, 68.5f, 119.5f, 72.5f, 114.5f, 76.5f, 141.5f, 80.5f, 113.5f, 83.5f, 140.5f, 90.5f, 116.5f,
            92.5f, 138.5f, 95.5f, 126.5f
        };

        private static readonly float[] PyyrEggFake =
        {
            66.5f, 118.5f, 66.5f, 119.5f, 66.5f, 128.5f, 67.5f, 117.5f, 67.5f, 126.5f, 67.5f, 137.5f, 68.5f, 127.5f, 68.5f, 138.5f,
            71.5f, 113.5f, 71.5f, 115.5f, 73.5f, 112.5f, 74.5f, 141.5f, 75.5f, 140.5f, 75.5f, 142.5f, 76.5f, 142.5f, 79.5f, 114.5f,
            80.5f, 112.5f, 81.5f, 113.5f, 83.5f, 139.5f, 83.5f, 141.5f, 84.5f, 139.5f, 84.5f, 140.5f, 90.5f, 117.5f, 91.5f, 115.5f,
            91.5f, 116.5f, 92.5f, 137.5f, 93.5f, 138.5f, 94.5f, 137.5f, 95.5f, 128.5f, 95.5f, 129.5f, 96.5f, 128.5f
        };

        // the fourth phase's fifth step: four patches on the ring's diagonals (NW 6, NE 5, SW 6, SE 5).
        private static readonly int[] PyyrPatches =
        {
            -4, -7, -4, -6, -4, -5, -4, -4, -3, -4, -5, -6,
            5, -5, 6, -7, 6, -6, 6, -5, 7, -7,
            -7, 7, -6, 5, -6, 6, -6, 7, -5, 5, -5, 6,
            4, 3, 5, 3, 5, 4, 6, 4, 6, 5
        };

        private static readonly int[] PyyrDeathFlips = { -5, 4, 6, -8 };

        // a Limoz-first room's 44 Green Rocks: on the west a line of five at dx -11 and an arrowhead of six at the ring's inner edge,
        // the same turned to the north, east and south
        private static readonly int[] PyyrRocksWest = { -11, -2, -11, -1, -11, 0, -11, 1, -11, 2, -6, -1, -6, 1, -7, -1, -7, 0, -7, 1, -8, 0 };

        // a Feargus-first room's four Shade Tornadoes, each wobbling within 0.6 of its place
        private static readonly float[] PyyrTornadoes = { 89.6f, 118.3f, 90.1f, 136.2f, 73.2f, 119.5f, 72.7f, 137.2f };

        private const int PyyrCx = 81, PyyrCy = 127;

        internal bool PyyrDiamondOn;

        // the ring platform: 7 <= |dx|+|dy| <= 14 inside |dx|, |dy| <= 11 (300 tiles, an octagon with a diamond hole of radius 6)
        private static bool PyyrRing(int dx, int dy)
        {
            int a = Math.Abs(dx), b = Math.Abs(dy);
            return a + b >= 7 && a + b <= 14 && a <= 11 && b <= 11;
        }

        // a tile off the ring floods in one of four steps, two fronts closing on the ring
        private static int PyyrStep(int dx, int dy)
        {
            int a = Math.Abs(dx), b = Math.Abs(dy), sum = a + b, max = Math.Max(a, b);
            if (sum <= 6) return sum <= 2 ? 1 : sum == 3 ? 2 : sum <= 5 ? 3 : 4;
            if (max == 16 || sum >= 28) return 1;
            if (max == 15 || sum >= 24) return 2;
            if (max >= 13 || sum >= 18) return 3;
            return 4;
        }

        private void PyyrGround(int dx, int dy, ushort ground)
        {
            int x = PyyrCx + dx, y = PyyrCy + dy;
            if (Map[x, y].ObjType != 0) return;
            SetGround(x, y, ground);
        }

        private void PyyrFloodStep(int step, ushort ground)
        {
            for (int dx = -16; dx <= 16; dx++)
                for (int dy = -16; dy <= 16; dy++)
                    if (!PyyrRing(dx, dy) && PyyrStep(dx, dy) == step) PyyrGround(dx, dy, ground);
        }

        private void PyyrRingBack()
        {
            ushort red = Ground("LOD Red Tile");
            for (int dx = -11; dx <= 11; dx++)
                for (int dy = -11; dy <= 11; dy++)
                    if (PyyrRing(dx, dy)) PyyrGround(dx, dy, red);
        }

        /// <summary>A flood: every tile off the ring turns to Pyyr Lava in four steps 1.2 s apart from startMs (the wake +3.6 s, the
        /// fourth phase +0.1-0.2 s); with patches, the fifth step 4.8 s into the fourth phase.</summary>
        internal void PyyrFlood(int startMs, bool patches)
        {
            ushort lava = Ground("Pyyr Lava");
            for (int step = 1; step <= 4; step++)
            {
                int s = step;
                Later(startMs + (s - 1) * 1200, () => PyyrFloodStep(s, lava));
            }
            if (!patches) return;
            Later(4800, () =>
            {
                for (int i = 0; i < PyyrPatches.Length; i += 2) PyyrGround(PyyrPatches[i], PyyrPatches[i + 1], lava);
            });
        }

        /// <summary>The first phase's end: the lava recedes in the reverse order, four steps 0.6 s apart from startMs.</summary>
        internal void PyyrRecede(int startMs)
        {
            ushort red = Ground("LOD Red Tile");
            for (int step = 4; step >= 1; step--)
            {
                int s = step;
                Later(startMs + (4 - s) * 600, () => PyyrFloodStep(s, red));
            }
        }

        partial void PyyrBirth()
        {
            PyyrDiamondOn = false;
            for (int i = 0; i < PyyrEgg1.Length; i += 2) Add("LOD Red Egg 1", PyyrEgg1[i], PyyrEgg1[i + 1]);
            for (int i = 0; i < PyyrEgg2.Length; i += 2) Add("LOD Red Egg 2", PyyrEgg2[i], PyyrEgg2[i + 1]);
            for (int i = 0; i < PyyrEggFake.Length; i += 2) Add("LOD Red Egg Fake", PyyrEggFake[i], PyyrEggFake[i + 1]);
            // the first-killed dragon's hazard, there from the room's entry; Pyyr first: plain floor
            switch (First)
            {
                case LodDragon.Feargus:
                    for (int i = 0; i < PyyrTornadoes.Length; i += 2) Add("LOD Shade Tornado", PyyrTornadoes[i], PyyrTornadoes[i + 1]);
                    break;
                case LodDragon.Nikao:
                {
                    // all 300 ring tiles are LOD Ashes; the floods leave them
                    ushort ashes = Ground("LOD Ashes");
                    for (int dx = -11; dx <= 11; dx++)
                        for (int dy = -11; dy <= 11; dy++)
                            if (PyyrRing(dx, dy)) PyyrGround(dx, dy, ashes);
                    break;
                }
                case LodDragon.Limoz:
                {
                    ushort rock = Type("LOD Green Rock");
                    for (int i = 0; i < PyyrRocksWest.Length; i += 2)
                    {
                        int dx = PyyrRocksWest[i], dy = PyyrRocksWest[i + 1];
                        PyyrRock(dx, dy, rock);
                        PyyrRock(-dy, dx, rock);
                        PyyrRock(-dx, -dy, rock);
                        PyyrRock(dy, -dx, rock);
                    }
                    break;
                }
            }
        }

        private void PyyrRock(int dx, int dy, ushort type) => PutObject(PyyrCx + dx, PyyrCy + dy, type);

        partial void PyyrDeathLine()
        {
            PyyrDiamondOn = false;
            // 0.8 s after the line the floor comes back in the reverse order, 0.6 s apart; the two ring tiles flip to lava in
            // the first step, and the ring (the patches, a Nikao-first room's Ashes) is Red Tile again by the third
            ushort red = Ground("LOD Red Tile"), lava = Ground("Pyyr Lava");
            Later(800, () =>
            {
                PyyrFloodStep(4, red);
                for (int i = 0; i < PyyrDeathFlips.Length; i += 2) PyyrGround(PyyrDeathFlips[i], PyyrDeathFlips[i + 1], lava);
            });
            Later(1400, () => PyyrFloodStep(3, red));
            Later(2000, () =>
            {
                PyyrFloodStep(2, red);
                PyyrRingBack();
            });
            Later(2600, () => PyyrFloodStep(1, red));
        }

        partial void PyyrDeath()
        {
            var statue = DeathStatueNow;
            PyyrSlide(statue);
            // the 3x3 White Tile under the statue's last place 2.8-3.0 s after it appears
            Later(2900, () =>
            {
                if (statue == null) return;
                ushort white = Ground("LOD White Tile");
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++) SetGround((int)statue.X + x, (int)statue.Y + y, white);
            });
            Later(1500, () => RemoveAll("LOD Shade Tornado"));
        }

        // the Death Statue slides to the middle 1.5 tiles every 0.2 s while a whole step does not pass it (it ended on 81.5,127.5 from
        // the W stop and on 81.5,126.5 from the N)
        private void PyyrSlide(Entity statue)
        {
            Later(200, () =>
            {
                if (!Here(statue)) return;
                var d = Of(LodDragon.Pyyr);
                double dx = d.RoomX - statue.X, dy = d.RoomY - statue.Y, len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1.49) return;
                statue.Move(statue.X + (float)(dx / len * 1.5), statue.Y + (float)(dy / len * 1.5));
                PyyrSlide(statue);
            });
        }
    }
}
