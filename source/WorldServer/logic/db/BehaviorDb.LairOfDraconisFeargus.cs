using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    // Feargus the Obsidian Dragon. Times are ms from the wake or a phase's start; ids are Feargus's projectiles. The dragon
    // killed second adds its shots, the third changes the minions' shots. The room's floor, miasma and winds are
    // DraconisWorld.Feargus.cs; the minions' moves logic/behaviors/DraconisWorld.Feargus.cs.
    partial class BehaviorDb
    {
        // anywhere in the room.
        private const double FgRange = LodFight.RoomReach;

        private static LodVolley FgV(int id, int count, double gap, int periodMs, int fromMs, int toMs, LodAim aim, double angle = 0,
            double turn = 0, int cycleMs = 0, Func<DraconisWorld, bool> when = null, double[] also = null)
        {
            return new LodVolley
            {
                Id = id, Count = count, Gap = gap, PeriodMs = periodMs, FromMs = fromMs, ToMs = toMs, Aim = aim, Angle = angle, Turn = turn,
                CycleMs = cycleMs, If = when, Also = also, Range = FgRange
            };
        }

        private static readonly double[] FgBack = { 180 }, FgSides = { -80 };

        // the dragon killed second
        private static bool FgNikao2(DraconisWorld w) { return w.Second == LodDragon.Nikao; }
        private static bool FgLimoz2(DraconisWorld w) { return w.Second == LodDragon.Limoz; }
        private static bool FgPyyr2(DraconisWorld w) { return w.Second == LodDragon.Pyyr; }

        private static LodFightDef FeargusFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Feargus, Reach = LodFight.RoomReach,
                WakeInvulnerableMs = 8070, // 8.00-8.15 s
                DeathBelow = 0.05, DeathHp = 1, GoneMs = 2000
            };

            // the wake: Invulnerable 8.07 s from the wake; the first cycle, Ram and shots 5.05 s into it
            def.Phases.Add(new LodPhase { Name = "wake" });

            // P1: six volleys of 3 1.21 s apart, one cycle 7.25 s; a Ram every 2.0 s
            var p1 = new LodPhase { Name = "p1", StartAfterMs = 5050 };
            const int c1 = 7250;
            p1.Volleys.Add(FgV(3, 5, 45, c1, 0, 600, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 3, 15, c1, 1210, 1810, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 3, 10, c1, 2420, 3020, LodAim.Aimed, 40, cycleMs: c1, also: FgSides));
            p1.Volleys.Add(FgV(3, 12, 30, c1, 3630, 4230, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 5, 20, c1, 4840, 5440, LodAim.Aimed, cycleMs: c1, also: FgBack));
            p1.Volleys.Add(FgV(3, 5, 20, c1, 6050, 6650, LodAim.Aimed, 90, cycleMs: c1, also: FgBack));
            // Nikao second: a three-arm spiral from 10, 10 on each 0.2 s
            p1.Volleys.Add(FgV(6, 3, 120, 200, 0, int.MaxValue, LodAim.Turn, 10, 10, when: FgNikao2));
            // Limoz second: eight 45 apart round 337 every 1.0 s; three 120 apart every 0.6 s round a multiple of 45
            p1.Volleys.Add(FgV(10, 8, 45, 1000, 0, int.MaxValue, LodAim.Fixed, 337, when: FgLimoz2));
            p1.Volleys.Add(FgV(9, 3, 120, 600, 0, int.MaxValue, LodAim.Random, 0, 45, when: FgLimoz2));
            p1.Volleys.Add(FgV(7, 8, 45, 1000, 0, int.MaxValue, LodAim.Fixed, 337, when: FgPyyr2));
            p1.Volleys.Add(FgV(8, 3, 120, 600, 0, int.MaxValue, LodAim.Random, 0, 45, when: FgPyyr2));
            p1.Spawns.Add(new LodSpawnStep { Name = "LOD Shade of Feargus Ram", FromMs = 0, PeriodMs = 2000 });
            def.Phases.Add(p1);

            // T12 (66 %): set to 0.66 and Invulnerable 8.02-8.13 s; the Rams go and the four Shades come 3.05 s in; P2's shots from 5.0 s
            var t12 = new LodPhase
            {
                Name = "t12", StartBelow = 0.66, SetHp = 0.66, InvulnerableMs = 8050,
                RemoveOnEntry = new[] { "LOD Shade of Feargus Ram" }, RemoveAfterMs = 3050
            };
            foreach (var shade in new[] { "LOD Shade of Feargus N", "LOD Shade of Feargus E", "LOD Shade of Feargus S", "LOD Shade of Feargus W" })
                t12.Spawns.Add(new LodSpawnStep { Name = shade, FromMs = 3050, At = new[] { 0f, 0f } });
            FgP2Shots(t12, 5000, 5000, 10, 5000);
            def.Phases.Add(t12);

            // P2: the same shots, their rhythm carried on from T12 (the Black Spin's count too: 10, 20, 30 in T12, 40 on in P2)
            var p2 = new LodPhase { Name = "p2", StartAfterMs = 8050 };
            FgP2Shots(p2, 150, 1180, 40, 0);
            def.Phases.Add(p2);

            // P3 (33 %): set to 0.33, Invincible through it; the Shades go and the eight Shards wake. A 9.25 s cycle: his
            // smoke from 0 (SetAlt7 to SetAlt3, 0.2 s apart, then SetAlt2, his invisible picture), size 0 at 1.2 s, gone 2.83 s circling the
            // player at 9 tiles (140 degrees a second); at 4.03 s up at size 60, at 4.23 s size 180 and the smoke back the other way
            // (SetAlt3 to SetAlt7), plain at 5.23 s. From 4.03 s he walks straight toward where the player stood as he came back and on past
            // her (within 5 degrees; 13.8-14.5 tiles by 9.0 s), firing from 5.23 s along the way
            var p3 = new LodPhase
            {
                Name = "p3", StartBelow = 0.33, SetHp = 0.33, Invincible = true,
                RemoveOnEntry = new[] { "LOD Shade of Feargus N", "LOD Shade of Feargus E", "LOD Shade of Feargus S", "LOD Shade of Feargus W" },
                OnEntry = (e, w) => w.FeargusShardsWake()
            };
            const int c3 = 9250;
            for (int k = 0; k < 6; k++)
            {
                p3.Styles.Add(new LodStyleStep { AtMs = 200 * k, CycleMs = c3, Style = "SetAlt" + (7 - k) });
                p3.Styles.Add(new LodStyleStep { AtMs = 4230 + 200 * k, CycleMs = c3, Style = k < 5 ? "SetAlt" + (3 + k) : "", Size = k == 0 ? 180 : -1 });
            }
            p3.Styles.Add(new LodStyleStep { AtMs = 4030, CycleMs = c3, Size = 60 });
            p3.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 1200, CycleMs = c3, Move = LodMove.Stay });
            p3.Moves.Add(new LodMoveStep { FromMs = 1200, ToMs = 4030, CycleMs = c3, Move = LodMove.CirclePlayer, Radius = 9, Speed = 140, Vanish = true });
            // 2.85 tiles a second; kept on the room's floor.
            p3.Moves.Add(new LodMoveStep { FromMs = 4030, ToMs = c3, CycleMs = c3, Move = LodMove.Dash, Speed = 2.85, Radius = 15.5 });
            // 21 volleys 0.2 s apart from 5.23 s: Black Bullets one, then pairs 20, 40... 100, 80... 20 apart round his
            // heading, every 2.0 s
            for (int k = 0; k < 10; k++)
                p3.Volleys.Add(FgV(3, k == 0 ? 1 : 2, 20 * (k <= 5 ? k : 10 - k), 2000, 5230 + 200 * k, c3, LodAim.Heading, cycleMs: c3));
            for (int k = 0; k < 20; k++)
            {
                // Nikao second: a four-arm spiral from 55, 10 on each volley, from 55 again each walk
                p3.Volleys.Add(FgV(5, 4, 90, c3, 5230 + 200 * k, 5430 + 200 * k, LodAim.Fixed, 55 + 10 * k, cycleMs: c3, when: FgNikao2));
            }
            // Limoz second: ten 36 apart round 72 every 0.6 s through the walk
            p3.Volleys.Add(FgV(9, 10, 36, 600, 5230, c3, LodAim.Fixed, 72, cycleMs: c3, when: FgLimoz2));
            p3.Volleys.Add(FgV(8, 5, 15, 600, 5230, c3, LodAim.Aimed, cycleMs: c3, when: FgPyyr2));
            def.Phases.Add(p3);

            // T34: 0.2 s after the last Shard dies; set back to 0.33, Invulnerable, walks home at 4 tiles a second while the
            // floor changes and the miasma is laid (the world's); P4 starts 8.22 s in. Not expressed: a Feargus gone when
            // the last Shard dies ends P3 0.9-1.0 s after he is back
            var t34 = new LodPhase
            {
                Name = "t34", StartOnClear = true, ClearOf = new[] { "LOD Obsidian Soul Shard" }, ClearDelayMs = 200,
                SetHp = 0.33, Invulnerable = true, OnEntry = (e, w) => w.FeargusArena()
            };
            t34.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 4 });
            def.Phases.Add(t34);

            // P4: a 14.1 s cycle: out and round the room's middle at 9 tiles (31.6 degrees a second, the angle falling) to
            // 7.0 s, then after the player at 2 tiles a second; Invulnerable 0-3 and 7-10 s. The winds start (the world's)
            var p4 = new LodPhase { Name = "p4", StartAfterMs = 8220, OnEntry = (e, w) => w.FeargusWindOn = true };
            const int c4 = 14100;
            p4.Windows.Add(new LodCondWindow { FromMs = 0, ToMs = 3000, CycleMs = c4 });
            p4.Windows.Add(new LodCondWindow { FromMs = 7000, ToMs = 10000, CycleMs = c4 });
            p4.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 7000, CycleMs = c4, Move = LodMove.Circle, Radius = 9, Speed = -4.96 });
            p4.Moves.Add(new LodMoveStep { FromMs = 7000, ToMs = c4, CycleMs = c4, Move = LodMove.Follow, Speed = 2 });
            for (int k = 0; k < 21; k++)
            {
                // 0-4.0 s: Black Bullet pairs 10 apart at opposite angles, from 5 and 185, 10 on each 0.2 s, from 5 again each cycle
                p4.Volleys.Add(FgV(3, 2, 10, c4, 200 * k, 200 * k + 200, LodAim.Fixed, 5 + 10 * k, cycleMs: c4, also: FgBack));
                // Nikao second: the same spiral of Blue Blasts 90 on (275 and 95)
                p4.Volleys.Add(FgV(6, 2, 10, c4, 200 * k, 200 * k + 200, LodAim.Fixed, 275 + 10 * k, cycleMs: c4, when: FgNikao2, also: FgBack));
            }
            p4.Volleys.Add(FgV(8, 5, 15, 800, 0, 4100, LodAim.Aimed, cycleMs: c4, when: FgPyyr2));
            // 4.0 and 5.6 s: eighteen Black Shots 61 apart at the player (a star)
            p4.Volleys.Add(FgV(2, 18, 61, 1600, 4000, 5700, LodAim.Aimed, cycleMs: c4));
            // 7.0, 8.4, 9.85 s: fives 15 apart, 90 either side of the player, then at her and away, then 90 either side again
            p4.Volleys.Add(FgV(3, 5, 15, c4, 7000, 7500, LodAim.Aimed, 90, cycleMs: c4, also: FgBack));
            p4.Volleys.Add(FgV(3, 5, 15, c4, 8400, 8900, LodAim.Aimed, 0, cycleMs: c4, also: FgBack));
            p4.Volleys.Add(FgV(3, 5, 15, c4, 9850, 10350, LodAim.Aimed, 90, cycleMs: c4, also: FgBack));
            // 11.0-14.0 s: five Black Rays 72 apart, one at the player, every 0.6 s; a Black Spin at 148, 206, 264 and 322, one a second
            p4.Volleys.Add(FgV(0, 5, 72, 600, 11000, c4, LodAim.Aimed, cycleMs: c4));
            for (int k = 0; k < 4; k++)
                p4.Volleys.Add(FgV(1, 1, 0, c4, 11000 + 1000 * k, 11500 + 1000 * k, LodAim.Fixed, 148 + 58 * k, cycleMs: c4));
            // Nikao second: eight Blue Fireballs 45 apart round 68 at 5.0, 6.6, 11.1, 12.8 s; Blue Blast pairs 10 apart at the
            // player every 0.6 s from 7.2 to 10.8 s
            foreach (int at in new[] { 5000, 6600, 11100, 12800 })
                p4.Volleys.Add(FgV(5, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgNikao2));
            p4.Volleys.Add(FgV(6, 2, 10, 600, 7200, 10900, LodAim.Aimed, cycleMs: c4, when: FgNikao2));
            foreach (int at in new[] { 5000, 6600, 11100, 12800 })
                p4.Volleys.Add(FgV(7, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgPyyr2));
            p4.Volleys.Add(FgV(8, 2, 10, 600, 7200, 10900, LodAim.Aimed, cycleMs: c4, when: FgPyyr2));
            // Limoz second: Green Spine pairs 180 apart every 0.4 s to 4.0 s, their middles wandering; eight Green Spin
            // Balls 45 apart round 68 at 4.9, 6.5, 11.9, 13.5 s; Green Spine pairs 10 apart at the player every 0.6 s from
            // 7.1 to 10.7 s
            p4.Volleys.Add(FgV(10, 2, 180, 400, 0, 4100, LodAim.Random, 0, 1, cycleMs: c4, when: FgLimoz2));
            foreach (int at in new[] { 4900, 6500, 11900, 13500 })
                p4.Volleys.Add(FgV(9, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgLimoz2));
            p4.Volleys.Add(FgV(10, 2, 10, 600, 7100, 10800, LodAim.Aimed, cycleMs: c4, when: FgLimoz2));
            def.Phases.Add(p4);
            return def;
        }

        // P2's shots (T12 from 5.0 s, P2 on): a Black Ray at the player every 0.8 s; a Black Spin every 1.41 s, 10 on each time
        private static void FgP2Shots(LodPhase phase, int rayFrom, int spinFrom, double spinStart, int extraFrom)
        {
            phase.Volleys.Add(FgV(0, 1, 0, 800, rayFrom, int.MaxValue, LodAim.Aimed));
            phase.Volleys.Add(FgV(1, 1, 0, 1410, spinFrom, int.MaxValue, LodAim.Turn, spinStart, 10));
            // Nikao second: a two-arm spiral of Blue Blasts, 6 on each 0.2 s
            phase.Volleys.Add(FgV(6, 2, 180, 200, extraFrom, int.MaxValue, LodAim.Turn, 0, 6, when: FgNikao2));
            phase.Volleys.Add(FgV(7, 2, 10, 600, extraFrom, int.MaxValue, LodAim.Aimed, when: FgPyyr2));
            // Limoz second: a ring of twelve Green Spines every 2.0 s.
            phase.Volleys.Add(FgV(10, 12, 30, 2000, extraFrom, int.MaxValue, LodAim.Random, 0, 1, when: FgLimoz2));
        }

        // a Shade N/E/S/W's stream: one every 0.2 s at its own compass angle from 2.15 s after it comes (T12 +5.2 s). Black
        // Bullet (id 0); the dragon killed third's colour instead: Pyyr Red Small Fireball, the nearest covered (Pyyr
        // third's timing).
        private static LodShots FgShadeShots(double angle)
        {
            return new LodShots(
                FgV(0, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == null),
                FgV(3, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Pyyr),
                FgV(1, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Nikao),
                FgV(2, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Limoz));
        }

        // an Obsidian Soul Shard's shots from 0.2 s after it wakes (P3 +1.4 s), every 0.6-0.8 s: three Black Shots 20 apart
        // at the player (id 0); the third's colour in pairs 10 apart: Pyyr Red Small Fireball, the nearest covered (Pyyr
        // third's pairs).
        private static LodVolley[] FgShardShots()
        {
            return new[]
            {
                FgV(0, 3, 20, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == null),
                FgV(1, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Pyyr),
                FgV(2, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Nikao),
                FgV(3, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Limoz)
            };
        }

        private _ LairOfDraconisFeargus = () => LodFeargus(Behav(), false);
        private _ ElderLairOfDraconisFeargus = () => LodFeargus(Behav(), true);

        private static Ctor LodFeargus(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("LOD Feargus the Obsidian Dragon"), new State(new LodFight(FeargusFight()), new LodFeargusLook(), new LodFeargusDeathWalk(), new ScaleHP2(15)),
                new LootSet(LodFeargusLoot()), ElderLoot(0.01,
                    new TierLoot(12, ItemType.Weapon, 0.08), new TierLoot(13, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.08), new TierLoot(14, ItemType.Armor, 0.04),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Elder Draconis Key", 0.01),
                    new ItemLoot("Potion of Max Dexterity", 0.03), new ItemLoot("Lightning Bow", 0.02),
                    new ItemLoot("Celestial Blade", 0.005), new ItemLoot("Ray Katana", 0.02),
                    new ItemLoot("Doku No Ken", 0.02), new ItemLoot("Midnight Star", 0.02)))
            .Init(E("LOD Shade of Feargus Ram"), new State(new LodFeargusRam()))
            .Init(E("LOD Shade of Feargus N"), new State(new LodFeargusShade(270), FgShadeShots(270)))
            .Init(E("LOD Shade of Feargus E"), new State(new LodFeargusShade(0), FgShadeShots(0)))
            .Init(E("LOD Shade of Feargus S"), new State(new LodFeargusShade(90), FgShadeShots(90)))
            .Init(E("LOD Shade of Feargus W"), new State(new LodFeargusShade(180), FgShadeShots(180)))
            .Init(E("LOD Obsidian Soul Shard"), new State(new LodFeargusShard(FgShardShots())))
            // the winds: only the first-killed dragon's fires in P4, its wall's bullet straight into the room (W 0, N 90, S 270, E 180)
            .Init(E("LOD Feargus Wind N"), new State(new LodFeargusWind(null, 90, true)))
            .Init(E("LOD Feargus Wind W"), new State(new LodFeargusWind(LodDragon.Pyyr, 0, false)))
            .Init(E("LOD Feargus Wind S"), new State(new LodFeargusWind(LodDragon.Nikao, 270, true)))
            .Init(E("LOD Feargus Wind E"), new State(new LodFeargusWind(LodDragon.Limoz, 180, false)));
        }

        // his drops, which his soul brings to the hall (DraconisWorld.SoulToLoot)
        private static MobDrops[] LodFeargusLoot() => new MobDrops[] {
            new Threshold(0.01, LootTemplates.StrongerDrop()),
            new Threshold(0.01, new ItemLoot("Draconis Key", 0.01)),
            new Threshold(0.01,
                new ItemLoot("Potion of Dexterity", 1), new ItemLoot("Potion of Dexterity", 0.5),
                new ItemLoot("Large Midnight Dragon Scale Cloth", 0.4), new ItemLoot("Small Midnight Dragon Scale Cloth", 0.4)),
            new Threshold(0.02, new ItemLoot("Black Dragon Gods Blade", 0.01)) };
    }
}
