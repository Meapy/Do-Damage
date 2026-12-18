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
    // Nikao's room: the six shrinking eggs and the
    // Helper at his birth, the flood with his opening line, the pools at t23, the P4 layout, and the floor put back at his death. The
    // hazard ground is the first-killed dragon's: LOD Water with none, LOD Really Hot Water after Pyyr, LOD Icey Ice
    // after Feargus, LOD Mud after Limoz. The fight is
    // BehaviorDb.LairOfDraconisNikao.cs and logic\behaviors\DraconisWorld.Nikao.cs.
    public partial class DraconisWorld
    {
        // the room's floor inside its walls and its middle tile
        private const int NkLeft = 112, NkTop = 65, NkRight = 144, NkBottom = 97, NkX = 128, NkY = 81;

        private readonly List<float[]> nikaoPools = new List<float[]>(); // the seven pools' middles (t23)
        private Entity nikaoHelper;
        private int nikaoBirth;                                          // a new number each birth, so an old fight's jobs stop

        // P4's last layout, rows y 65 to 81, x 112 to 144; 82-97 mirror 80-65. F floor, H hazard: a hazard disc of radius 7
        // with a floor plus under him, a floor ring at 8-11, hazard outside, the corners' floor triangles joined to the ring
        // by diagonal strips
        private static readonly string[] NikaoP4Rows =
        {
            "FFFFFHHHHHHHHHHHHHHHHHHHHHHHFFFFF",
            "FFFFFFHHHHHHHHHHHHHHHHHHHHHFFFFFF",
            "FFFFFFFHHHHHHHHHHHHHHHHHHHFFFFFFF",
            "FFFFFFFFHHHHHHHHHHHHHHHHHFFFFFFFF",
            "FFFFFFFFFHHHHHHHHHHHHHHHFFFFFFFFF",
            "HFFFFFFFFFHHHFFFFFFFHHHFFFFFFFFFH",
            "HHFFFFFFFFFFFFFFFFFFFFFFFFFFFFFHH",
            "HHHFFFFFFFFFFFFFFFFFFFFFFFFFFFHHH",
            "HHHHFFFFFFFFFFFFFFFFFFFFFFFFFHHHH",
            "HHHHHFFFFFFFFFHHHHHFFFFFFFFFHHHHH",
            "HHHHHHFFFFFFHHHHHHHHHFFFFFFHHHHHH",
            "HHHHHHFFFFFHHHHHHHHHHHFFFFFHHHHHH",
            "HHHHHHFFFFHHHHHHHHHHHHHFFFFHHHHHH",
            "HHHHHFFFFFHHHHHHHHHHHHHFFFFFHHHHH",
            "HHHHHFFFFHHHHHHHHHHHHHHHFFFFHHHHH",
            "HHHHHFFFFHHHHHHHFHHHHHHHFFFFHHHHH",
            "HHHHHFFFFHHHHHHFFFHHHHHHFFFFHHHHH"
        };

        private ushort NikaoHazard()
        {
            if (First == LodDragon.Pyyr) return Ground("LOD Really Hot Water");
            if (First == LodDragon.Feargus) return Ground("LOD Icey Ice");
            if (First == LodDragon.Limoz) return Ground("LOD Mud");
            return Ground("LOD Water");
        }

        private bool NikaoP4Hazard(int x, int y)
        {
            int row = y <= NkY ? y - NkTop : 2 * NkY - y - NkTop;
            return NikaoP4Rows[row][x - NkLeft] == 'H';
        }

        // the opening flood's border: 3 wide on every side, the inner corners cut (5 then 4 tiles on the rows and columns beside it)
        private static bool NikaoBorder(int x, int y)
        {
            int dx = Math.Min(x - NkLeft, NkRight - x), dy = Math.Min(y - NkTop, NkBottom - y);
            return dx < 3 || dy < 3 || dx + dy <= 7;
        }

        private static int NikaoManhattan(int x, int y) { return Math.Abs(x - NkX) + Math.Abs(y - NkY); }

        partial void NikaoBirth()
        {
            nikaoBirth++;
            nikaoPools.Clear();
            // the Helper with the player (+0 to +2.6 s; its style is P4's), at the room's middle
            nikaoHelper = Add("LOD Nikao Helper", NkX + 0.5f, NkY + 0.5f);
            // six Blue Eggs within 0.25 s of the teleporter: Invincible, SetAlt1, size 140 down 11 every 0.2 s to 0 in 2.6 s, gone at
            // 2.7 s; no shots
            float[] at = { 119.5f, 81.5f, 137.5f, 81.5f, 123.5f, 74.5f, 133.5f, 74.5f, 123.5f, 88.5f, 133.5f, 88.5f };
            for (int i = 0; i < at.Length; i += 2)
            {
                var egg = Add("LOD Blue Egg", at[i], at[i + 1]);
                egg.SetCondition(ConditionEffectIndex.Invincible, true);
                egg.Look("SetAlt1");
                for (int k = 1; k <= 13; k++)
                {
                    int size = Math.Max(0, 140 - 11 * k);
                    Later(200 * k, () =>
                    {
                        egg.Size = size;
                    });
                }
                Later(2700, () => Remove(egg));
            }
        }

        /// <summary>With the opening line (wake +2.4 s): the border and a diamond of radius 3 round the middle, about 396
        /// tiles.</summary>
        internal void NikaoFlood()
        {
            ushort h = NikaoHazard();
            for (int x = NkLeft; x <= NkRight; x++)
                for (int y = NkTop; y <= NkBottom; y++)
                    if (NikaoBorder(x, y) || NikaoManhattan(x, y) <= 3) SetGround(x, y, h);
        }

        /// <summary>t23: +2.0 s the diamond shrinks to the middle 3x3; +3.0 s an orange Flashing on him and seven yellow throws from him
        /// to the pools' middles, landing in 1.0 s; +4.0 s the middles of the seven pools; +4.6 s each
        /// pool as a 3x3. The border stays.</summary>
        internal void NikaoPools()
        {
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile");
            Later(3000, () =>
            {
                NikaoPlacePools();
                var nikao = CurrentDragon;
                if (!Here(nikao)) return;
                NikaoFlash(nikao, 0.5f, 4, 0xFC6600);
                foreach (var p in nikaoPools) NikaoThrow(nikao, p[0], p[1], 0xFFC600, 1.0f);
            });
            Later(2000, () =>
            {
                for (int x = NkX - 3; x <= NkX + 3; x++)
                    for (int y = NkY - 3; y <= NkY + 3; y++)
                        if (NikaoManhattan(x, y) <= 3 && (Math.Abs(x - NkX) > 1 || Math.Abs(y - NkY) > 1)) SetGround(x, y, floor);
            });
            Later(4000, () =>
            {
                if (nikaoPools.Count == 0) NikaoPlacePools();
                foreach (var p in nikaoPools) SetGround((int)p[0], (int)p[1], h);
                NikaoSurface(NkX + 0.5f, NkY + 0.5f); // he is in the middle one
            });
            Later(4600, () =>
            {
                foreach (var p in nikaoPools)
                    for (int x = -1; x <= 1; x++)
                        for (int y = -1; y <= 1; y++) SetGround((int)p[0] + x, (int)p[1] + y, h);
            });
        }

        /// <summary>Seven pool middles at random.</summary>
        private void NikaoPlacePools()
        {
            nikaoPools.Clear();
            var rand = Random.Shared;
            for (int tries = 0; tries < 2000 && nikaoPools.Count < 7; tries++)
            {
                int x = rand.Next(117, 140), y = rand.Next(71, 93);
                if (Math.Max(Math.Abs(x - NkX), Math.Abs(y - NkY)) < 4) continue;
                if (nikaoPools.Any(p => Math.Max(Math.Abs(x - (int)p[0]), Math.Abs(y - (int)p[1])) < 5)) continue;
                nikaoPools.Add(new[] { x + 0.5f, y + 0.5f });
            }
        }

        private void NikaoThrow(Entity nikao, float x, float y, uint colour, float seconds) =>
            Thrown(nikao, null, colour, nikao.X, nikao.Y, x, y, (int)(seconds * 1000));

        private static void NikaoFlash(Entity nikao, float period, int times, uint colour) => LodShot.Flash(nikao, period, times, colour);

        /// <summary>Where he may surface in P3: the seven pools and the middle.</summary>
        internal List<float[]> NikaoSpots()
        {
            var spots = new List<float[]>(nikaoPools);
            spots.Add(new[] { NkX + 0.5f, NkY + 0.5f });
            return spots;
        }

        /// <summary>A surfacing: after Feargus the pool's plus of 5 tiles turns to LOD Water; the rest stays ice.</summary>
        internal void NikaoSurface(float px, float py)
        {
            if (First != LodDragon.Feargus) return;
            ushort water = Ground("LOD Water");
            int x = (int)px, y = (int)py;
            SetGround(x, y, water);
            SetGround(x - 1, y, water);
            SetGround(x + 1, y, water);
            SetGround(x, y - 1, water);
            SetGround(x, y + 1, water);
        }

        /// <summary>P4 from its dive: +2.0 s the pools and the middle back to floor (the middle's corners stay); +2.8 s the
        /// inner diamond; +5.3 s the disc; +8.1 s the outer layout. The Helper shows the first-killed dragon's circle from
        /// +4.0 to +9.1 s. A blue Flashing on him at +4.0 s; at +9.09 s he throws the four Blue Eggs (light blue, 1.6 s) to
        /// 10,10 off the middle on each diagonal, and each egg comes as its throw lands.</summary>
        internal void NikaoP4()
        {
            var nikao = CurrentDragon;
            int birth = nikaoBirth;
            Later(4000, () => { if (Here(nikao) && birth == nikaoBirth) NikaoFlash(nikao, 3, 1, 0x0000FF); });
            Later(9090, () =>
            {
                if (!Here(nikao) || birth != nikaoBirth || NikaoBody.Of(nikao) != NikaoMode.P4) return;
                foreach (var d in new[] { -10f, 10f })
                    foreach (var e in new[] { -10f, 10f })
                    {
                        float x = NkX + 0.5f + e, y = NkY + 0.5f + d;
                        NikaoThrow(nikao, x, y, 0x68DEFF, 1.6f);
                        Later(1600, () => { if (Here(nikao) && birth == nikaoBirth && NikaoBody.Of(nikao) == NikaoMode.P4) Add("LOD Blue Egg", x, y); });
                    }
            });
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile"), water = Ground("LOD Water");
            Action<Func<int, int, bool>> layout = part =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                        if (part(x, y)) SetGround(x, y, NikaoP4Hazard(x, y) ? h : floor);
            };
            Later(2000, () =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                    {
                        if (NikaoBorder(x, y)) continue;
                        ushort g = Map[x, y].TileId;
                        if (g == h || g == water) SetGround(x, y, floor);
                    }
                layout((x, y) => Math.Abs(x - NkX) <= 1 && Math.Abs(y - NkY) <= 1);
            });
            Later(2800, () => layout((x, y) => NikaoManhattan(x, y) <= 3));
            Later(5300, () => layout((x, y) => (x - NkX) * (x - NkX) + (y - NkY) * (y - NkY) <= 56));
            Later(8100, () => layout((x, y) => true));
            string circle = First == LodDragon.Feargus ? "SetAlt1" : First == LodDragon.Limoz ? "SetAlt3" : First == LodDragon.Pyyr ? "SetAlt4" : "SetAlt2";
            Later(4000, () => { if (nikaoHelper != null) nikaoHelper.Look(circle); });
            Later(9100, () => { if (nikaoHelper != null) nikaoHelper.Look(""); });
        }

        partial void NikaoDeathLine()
        {
            var nikao = CurrentDragon;
            if (nikao != null) NikaoBody.Set(nikao, NikaoMode.Dying);
            // +2.2 s every hazard tile back to floor
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile"), water = Ground("LOD Water");
            Later(2200, () =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                    {
                        ushort g = Map[x, y].TileId;
                        if (g == h || g == water) SetGround(x, y, floor);
                    }
            });
            // the eggs shrink from 180 to 0 in about 2.6 s and go 0.2 s before his removal
            ushort eggType = Type("LOD Blue Egg");
            foreach (var egg in Enemies.Values.Where(en => en.ObjectType == eggType).ToList())
            {
                var en = egg;
                for (int k = 1; k <= 13; k++)
                {
                    int size = Math.Max(0, 180 - 14 * k);
                    Later(200 * k, () =>
                    {
                        en.Size = size;
                    });
                }
                Later(2800, () => Remove(en));
            }
        }

        partial void NikaoDeath()
        {
            // the Death Statue steps SetAlt1 to SetAlt4 0.2 s apart from +2.4 s; at the fourth the middle 3x3 turns LOD
            // White Tile
            var statue = DeathStatueNow;
            for (int i = 1; i <= 4; i++)
            {
                string style = "SetAlt" + i;
                Later(2400 + 200 * (i - 1), () => { if (Here(statue)) statue.Look(style); });
            }
            Later(3000, () =>
            {
                ushort white = Ground("LOD White Tile");
                for (int x = NkX - 1; x <= NkX + 1; x++)
                    for (int y = NkY - 1; y <= NkY + 1; y++) SetGround(x, y, white);
            });
            // the Helper 4.0-4.3 s after his removal
            var helper = nikaoHelper;
            nikaoHelper = null;
            Later(4000, () => Remove(helper));
            RemoveAll("LOD Nikao Shot Spawner 1", "LOD Nikao Shot Spawner 2", "LOD Azure Soul Shard");
        }
    }
}
