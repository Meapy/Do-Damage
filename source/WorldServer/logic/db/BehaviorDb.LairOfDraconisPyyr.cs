using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    // The room (eggs, hazards, floods, the floor at the death) is DraconisWorld.Pyyr.cs, the shards' orbits and the fifth
    // phase's walk logic/behaviors/DraconisWorld.Pyyr.cs. The order's variants: the second-killed dragon's extra shots and
    // the third-killed's shard shots.
    partial class BehaviorDb
    {
        private static readonly double[] PyyrArms = { 90, 180, 270 };
        private static readonly double[] PyyrThree = { 120, 240 };
        private static readonly double[] PyyrBack = { 180 };

        private static readonly Func<DraconisWorld, bool> PyyrLimoz2 = w => w.Second == LodDragon.Limoz;
        private static readonly Func<DraconisWorld, bool> PyyrNikao2 = w => w.Second == LodDragon.Nikao;
        private static readonly Func<DraconisWorld, bool> PyyrFeargus2 = w => w.Second == LodDragon.Feargus;

        private static double PyyrMid(double first, int count, double gap)
        {
            return first + gap * (count - 1) / 2;
        }

        private const int PyyrOpeningMs = 1350;

        private static LodFightDef PyyrFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Pyyr, Reach = LodFight.RoomReach, // his volleys anywhere in the room
                // the last HP before the wake 0.951-0.960, and 0.967-0.969 did not wake it; the wake goes Armored to Invincible (the first
                // phase's), so no timed Invulnerable
                WakeBelow = 0.96,
                WakeInvulnerableMs = 0,
                OpeningMs = PyyrOpeningMs,  // 1.3-1.4 s after the wake
                DeathBelow = 0.07,          // the line at 0.055-0.070 ("about 7%")
                DeathHp = 1,                // Invincible at 48750 with the line
                GoneMs = 2000               // gone 1.96-2.04 s later, the Death Statue in its place
            };

            // p1: Invincible from the wake; the lava floods 3.6 s in
            def.Phases.Add(new LodPhase { Name = "p1", Invincible = true, OnEntry = (e, w) => w.PyyrFlood(3600, false) });

            // p1's stream from the wake +8.4 (8.37-8.45); the shards hatch from +9.4 on the ten Egg 1s
            var stream = new LodPhase { Name = "p1 stream", StartAfterMs = 8400, Invincible = true };
            PyyrStream(stream);
            stream.Volleys.AddRange(PyyrFloodExtras(0));
            PyyrHatch(stream, DraconisWorld.PyyrEgg1, 1000);
            def.Phases.Add(stream);

            // the last shard dead: the stream stops (0.0-0.2 s), the lava recedes 1.0 s later
            def.Phases.Add(new LodPhase
            {
                Name = "p1 end", StartOnClear = true, ClearOf = new[] { "LOD Crimson Soul Shard" }, ClearFromMs = 4800, Invincible = true,
                OnEntry = (e, w) => w.PyyrRecede(1000)
            });

            // t12 3.4 s after the last shard (3.39-3.46): Invulnerable 2.0 s lunging at the player at about 6 tiles a
            // second, then p2's chase at 5.0 tiles a second; the volleys keep one cadence from t12's start. p2's 2.2 s stops
            // are left out.
            var chase = new LodPhase { Name = "t12 p2", StartAfterMs = 3400, InvulnerableMs = 2000 };
            chase.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 2000, Move = LodMove.Charge, Speed = 6 });
            chase.Moves.Add(new LodMoveStep { FromMs = 2000, Move = LodMove.Follow, Speed = 5 });
            chase.Volleys.AddRange(PyyrChaseVolleys(0));
            def.Phases.Add(chase);

            // t23: HP clamped to 66%, Invulnerable 2.0 s, back to the middle at about 6 tiles a second; its volleys from
            // +0.8 through p3
            var centre = new LodPhase { Name = "t23 p3", StartBelow = 0.66, SetHp = 0.66, InvulnerableMs = 2000 };
            centre.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 6 });
            centre.Volleys.AddRange(PyyrCentreVolleys(800));
            def.Phases.Add(centre);

            // p4 under about 34%: HP set to 50%, Invincible, the flood again (+0.15) with the patches (+4.8); the ring
            // volley from +6.2, the shards from +6.8 on the Egg 2s (the first seen +6.6-7.2)
            var p4 = new LodPhase
            {
                Name = "p4", StartBelow = 0.34, SetHp = 0.5, Invincible = true, OnEntry = (e, w) => w.PyyrFlood(150, true)
            };
            p4.Volleys.Add(new LodVolley { Id = 0, Count = 8, Gap = 45, PeriodMs = 1210, FromMs = 6200, Aim = LodAim.Fixed, Angle = PyyrMid(270, 8, 45) });
            p4.Volleys.AddRange(PyyrFloodExtras(6200));
            PyyrHatch(p4, DraconisWorld.PyyrEgg2, 6800);
            def.Phases.Add(p4);

            // the volley stops with the last shard, a green Flashing of 0.2 s fifteen times on him 0.2 s after its death;
            // the lava stays through p5
            def.Phases.Add(new LodPhase
            {
                Name = "p4 end", StartOnClear = true, ClearOf = new[] { "LOD Crimson Soul Shard" }, ClearFromMs = 10600, Invincible = true,
                OnEntry = (e, w) => LodShot.Flash(e, 0.2f, 15, 0x0000FF00)
            });

            // p5 3.2 s after the last shard (3.19-3.23): the walk between the four spots (PyyrDiamond) to the death line
            def.Phases.Add(new LodPhase { Name = "p5", StartAfterMs = 3200, OnEntry = (e, w) => w.PyyrDiamondOn = true });
            return def;
        }

        // b19: four fans of four 8 apart, the arms 90 apart, every 0.2 s: held on the cross (the arms' first shots 74/164/254/344), 5
        // more a volley for 21 volleys, back to the cross; held, 5 less a volley for 21; a 10.6 s cycle. The holds are 1.2
        // and 1.0 s
        private static void PyyrStream(LodPhase p)
        {
            double cross = PyyrMid(74, 4, 8);
            int t = 0;
            foreach (int sign in new[] { 1, -1 })
            {
                int hold = sign > 0 ? 1200 : 1000;
                p.Volleys.Add(new LodVolley
                {
                    Id = 19, Count = 4, Gap = 8, PeriodMs = 200, FromMs = t, ToMs = t + hold, CycleMs = 10600, Aim = LodAim.Fixed, Angle = cross,
                    Also = PyyrArms
                });
                t += hold;
                for (int k = 1; k <= 21; k++, t += 200)
                    p.Volleys.Add(new LodVolley
                    {
                        Id = 19, Count = 4, Gap = 8, PeriodMs = 200, FromMs = t, ToMs = t + 200, CycleMs = 10600, Aim = LodAim.Fixed,
                        Angle = cross + sign * 5 * k, Also = PyyrArms
                    });
            }
        }

        // the second-killed's extras in the shard phases (p1 with the stream, p4 with b0)
        private static LodVolley[] PyyrFloodExtras(int from)
        {
            return new[]
            {
                // Limoz: b3 rings of eight, the first 202.5
                new LodVolley { Id = 3, Count = 8, Gap = 45, PeriodMs = 1210, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(202.5, 8, 45), If = PyyrLimoz2 },
                // Nikao: b2 two fans of seven 180 apart every 2.62 s, centred 0/180 then 90/270
                new LodVolley { Id = 2, Count = 7, Gap = 12, PeriodMs = 5240, FromMs = from, Aim = LodAim.Fixed, Angle = 0, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 2, Count = 7, Gap = 12, PeriodMs = 5240, FromMs = from + 2620, Aim = LodAim.Fixed, Angle = 90, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 1, Count = 7, Gap = 12, PeriodMs = 2620, FromMs = from, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        // t12 and p2, and p5 while moving: b5 three fans of three 120 apart, one on the player, every 0.8 s, and of two 0.4 s after;
        // the b4 ring every 3.22 s from the start
        private static LodVolley[] PyyrChaseVolleys(int from)
        {
            return new[]
            {
                new LodVolley { Id = 5, Count = 3, Gap = 20, PeriodMs = 800, FromMs = from, Also = PyyrThree },
                new LodVolley { Id = 5, Count = 2, Gap = 15, PeriodMs = 800, FromMs = from + 400, Also = PyyrThree },
                new LodVolley { Id = 4, Count = 16, Gap = 22.5, PeriodMs = 3220, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(270, 16, 22.5) },
                // Limoz: b10 four arms round the player (+-45, +-135), bursts of three 0.2 s apart every 1.43 s
                new LodVolley { Id = 10, Count = 4, Gap = 90, PeriodMs = 200, FromMs = from, ToMs = from + 600, CycleMs = 1430, If = PyyrLimoz2 },
                // Nikao: b9 rings of sixteen, the first 191.25, every 3.23 s
                new LodVolley { Id = 9, Count = 16, Gap = 22.5, PeriodMs = 3230, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(191.25, 16, 22.5), If = PyyrNikao2 },
                new LodVolley { Id = 8, Count = 16, Gap = 22.5, PeriodMs = 3230, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(191.25, 16, 22.5), If = PyyrFeargus2 }
            };
        }

        // t23 and p3, and p5 while stopped: b6 fans of five centred 45, 135, 225, 315 in turn every 0.4 s, b7 four arms one on the
        // player every 0.8 s
        private static LodVolley[] PyyrCentreVolleys(int from)
        {
            return new[]
            {
                new LodVolley { Id = 6, Count = 5, Gap = 20, PeriodMs = 400, FromMs = from, Aim = LodAim.Turn, Angle = 45, Turn = 90 },
                new LodVolley { Id = 7, Count = 4, Gap = 90, PeriodMs = 800, FromMs = from, Angle = 45 },
                // Limoz: b13 four arms turning 10 a volley, the first 190
                new LodVolley { Id = 13, Count = 4, Gap = 90, PeriodMs = 400, FromMs = from, Aim = LodAim.Turn, Angle = PyyrMid(190, 4, 90), Turn = 10, If = PyyrLimoz2 },
                // Nikao: b12 two fans of eight 180 apart, one on the player, every 1.62 s
                new LodVolley { Id = 12, Count = 8, Gap = 12, PeriodMs = 1620, FromMs = from, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 11, Count = 8, Gap = 12, PeriodMs = 1620, FromMs = from, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        // p5 while stopped: b6 as p3 and the Limoz b13.
        private static LodVolley[] PyyrStopVolleys()
        {
            return new[]
            {
                new LodVolley { Id = 6, Count = 5, Gap = 20, PeriodMs = 400, Aim = LodAim.Turn, Angle = 45, Turn = 90 },
                new LodVolley { Id = 13, Count = 4, Gap = 90, PeriodMs = 400, Aim = LodAim.Turn, Angle = PyyrMid(190, 4, 90), Turn = 10, If = PyyrLimoz2 },
                new LodVolley { Id = 12, Count = 8, Gap = 12, PeriodMs = 1620, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 11, Count = 8, Gap = 12, PeriodMs = 1620, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        // p5 while moving: as p2 (b5, b4 at each leg's Armored start and every 3.22 s, the Limoz b10); the nearest covered
        // (Limoz's p5 extras are its p2 ones), b9 as p2; Feargus's b8 so too.
        private static LodVolley[] PyyrMoveVolleys()
        {
            return PyyrChaseVolleys(0);
        }

        // ten shards hatch on the eggs from fromMs.
        private static void PyyrHatch(LodPhase p, float[] eggs, int fromMs)
        {
            var room = DraconisWorld.DragonOf(LodDragon.Pyyr);
            for (int i = 0; i < eggs.Length / 2; i++)
                p.Spawns.Add(new LodSpawnStep
                {
                    Name = "LOD Crimson Soul Shard", FromMs = fromMs + 400 * i,
                    At = new[] { eggs[2 * i] - room.RoomX, eggs[2 * i + 1] - room.RoomY }
                });
        }

        private _ LairOfDraconisPyyr = () => LodPyyr(Behav(), false);
        private _ ElderLairOfDraconisPyyr = () => LodPyyr(Behav(), true);

        private static Ctor LodPyyr(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("LOD Pyyr the Crimson Dragon"), new State(
                new LodFight(PyyrFight()),
                new LodWakeLook(PyyrOpeningMs, 0.2f, 15, 0x00FFFFFF),
                new PyyrDiamond(PyyrMoveVolleys(), PyyrStopVolleys()), new ScaleHP2(15)),
                new LootSet(LodPyyrLoot()), ElderLoot(0.01,
                    new TierLoot(12, ItemType.Weapon, 0.08), new TierLoot(13, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.08), new TierLoot(14, ItemType.Armor, 0.04),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Elder Draconis Key", 0.01),
                    new ItemLoot("Potion of Max Vitality", 0.03), new ItemLoot("Momento of the Fire Dragon", 0.02)))
            // one shot about at the player: b0 every 1.21 s, b1 every 1.81 s with Feargus third. Nikao or Limoz third: the
            // nearest covered (b0's cadence) with b2 / b3.
            .Init(E("LOD Crimson Soul Shard"), new State(
                new PyyrShard(),
                new LodShots(
                    new LodVolley { Id = 0, PeriodMs = 1210, If = w => w.Third != LodDragon.Feargus && w.Third != LodDragon.Nikao && w.Third != LodDragon.Limoz },
                    new LodVolley { Id = 1, PeriodMs = 1810, If = w => w.Third == LodDragon.Feargus },
                    new LodVolley { Id = 2, PeriodMs = 1210, If = w => w.Third == LodDragon.Nikao },
                    new LodVolley { Id = 3, PeriodMs = 1210, If = w => w.Third == LodDragon.Limoz })))
            // a Feargus-first room's tornadoes: wobbling within 0.6 tile, b0 LOD Black Spin at the player every 1.21 s
            // within its 7.5-tile reach
            .Init(E("LOD Shade Tornado"), new State(
                new Prioritize(new StayCloseToSpawn(0.2, 1), new Wander(0.1)),
                new LodShots(new LodVolley { Id = 0, PeriodMs = 1210, Range = 7.5 })));
        }

        // his drops, which his soul brings to the hall (DraconisWorld.SoulToLoot)
        private static MobDrops[] LodPyyrLoot() => new MobDrops[] {
            new Threshold(0.01, LootTemplates.StrongerDrop()),
            new Threshold(0.01, new ItemLoot("Draconis Key", 0.01)),
            new Threshold(0.01,
                new ItemLoot("Potion of Vitality", 1), new ItemLoot("Potion of Attack", 0.5),
                new ItemLoot("Large Red Dragon Scale Cloth", 0.4), new ItemLoot("Small Red Dragon Scale Cloth", 0.4)),
            new Threshold(0.02, new ItemLoot("Red Dragon Gods Helm", 0.01)) };
    }
}
