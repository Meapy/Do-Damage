using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    // Bullet ids are his XML's. The dragon killed second adds its shots, the third changes the shards', the first the room
    // (DraconisWorld.Nikao.cs). What the table cannot carry is NikaoBody (logic\behaviors\DraconisWorld.Nikao.cs).
    partial class BehaviorDb
    {
        private const double NikaoRange = NikaoBody.Range;

        private static Func<DraconisWorld, bool> NikaoSecond(LodDragon d) { return w => w.Second == d; }

        private static Func<DraconisWorld, bool> NikaoThird(LodDragon d) { return w => w.Third == d; }

        private static LodFightDef NikaoFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Nikao, WakeBelow = 0.95, WakeInvulnerableMs = 4000, OpeningMs = 2400, Reach = LodFight.RoomReach,
                DeathBelow = 0.10, DeathHp = 0.10, GoneMs = 3000
            };

            // the wake: Invulnerable 4.0 s, Armored 0.2 s; HP back to full at +1.4 s (NikaoBody); the line and the flood at +2.4 s
            var wake = new LodPhase
            {
                Name = "wake",
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.Wake);
                    w.Later(2400, w.NikaoFlood);
                }
            };
            wake.Windows.Add(new LodCondWindow { FromMs = 4000, ToMs = 4200, Effect = ConditionEffectIndex.Armored });
            def.Phases.Add(wake);

            // P1: Armor Broken the whole phase, at his spot; his volleys are NikaoBody's (0.8 s in), NikaoP1.
            var p1 = new LodPhase { Name = "P1", StartAfterMs = 4200, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P1) };
            p1.Windows.Add(new LodCondWindow { FromMs = 0, ToMs = int.MaxValue, Effect = ConditionEffectIndex.ArmorBroken });
            def.Phases.Add(p1);

            // t12: at 80% HP clamped to 80%, Invulnerable 2.0 s, at his spot
            def.Phases.Add(new LodPhase
            {
                Name = "t12", StartBelow = 0.80, SetHp = 0.80, InvulnerableMs = 2000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.T12)
            });

            // P2: after the player (NikaoBody), shooting from the tick he is hittable
            var p2 = new LodPhase { Name = "P2", StartAfterMs = 2000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P2) };
            p2.Volleys.Add(new LodVolley   // b0 rings of 10, 12 on each 0.6 s; the start angle varies (unknown): ours 0
            {
                Id = 0, Count = 10, Gap = 36, PeriodMs = 600, Aim = LodAim.Turn, Turn = 12, Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley   // b1 pairs 14 apart, four ways at 38/128/218/308, then 83/173/263/353
            {
                Id = 1, Count = 2, Gap = 14, PeriodMs = 1200, CycleMs = 2400, FromMs = 0, ToMs = 1200, Aim = LodAim.Fixed, Angle = 38,
                Also = new double[] { 90, 180, 270 }, Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 2, Gap = 14, PeriodMs = 1200, CycleMs = 2400, FromMs = 1200, ToMs = 2400, Aim = LodAim.Fixed, Angle = 83,
                Also = new double[] { 90, 180, 270 }, Range = NikaoRange
            });
            // Feargus second: b14 five 20 apart and three 15 apart the other way every 0.8 s; which side faces the player
            // varied (within ~15 deg).
            p2.Volleys.Add(new LodVolley { Id = 14, Count = 5, Gap = 20, PeriodMs = 800, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley { Id = 14, Count = 3, Gap = 15, PeriodMs = 800, Angle = 180, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange });
            // Pyyr second: b17 five 25 apart at the player every 1.2 s, 0.6 s later five 18 apart either side across
            p2.Volleys.Add(new LodVolley { Id = 17, Count = 5, Gap = 25, PeriodMs = 1200, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley
            {
                Id = 17, Count = 5, Gap = 18, PeriodMs = 1200, FromMs = 600, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley { Id = 16, Count = 5, Gap = 25, PeriodMs = 1200, If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley
            {
                Id = 16, Count = 5, Gap = 18, PeriodMs = 1200, FromMs = 600, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
            });
            def.Phases.Add(p2);

            // t23: under 55% (no clamp), Invulnerable 5.0 s, back to the middle at about 10 tiles a second;
            // the throws to the pools and the pools (DraconisWorld.NikaoPools)
            var t23 = new LodPhase
            {
                Name = "t23", StartBelow = 0.55, InvulnerableMs = 5000,
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.T23);
                    w.NikaoPools();
                }
            };
            t23.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            def.Phases.Add(t23);

            // P3: the dive cycle and each surfacing's volleys (NikaoBody, NikaoP3)
            def.Phases.Add(new LodPhase { Name = "P3", StartAfterMs = 5000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P3) });

            // P4: at 25% clamped to 25% (12187), a dive (Invincible 0.8 s, NikaoBody) and up at the middle, Invulnerable to the end;
            // the layout, and the four eggs thrown at 9.09 s to land on the ring's diagonals 1.6 s later (DraconisWorld.NikaoP4); the
            // Shot Spawners at 9.1 s
            var p4 = new LodPhase
            {
                Name = "P4", StartBelow = 0.25, SetHp = 0.25, Invulnerable = true,
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.P4);
                    w.NikaoP4();
                }
            };
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Nikao Shot Spawner 1", FromMs = 9100, At = new float[] { 0, 0 } });
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Nikao Shot Spawner 2", FromMs = 9100, At = new float[] { 0, 0 } });
            // Pyyr second, from 9.3 s: b13 pairs 14 apart both ways every 0.4 s, 20 back each time; b12
            // fours 90 apart every 1.6 s, + then x
            p4.Volleys.Add(new LodVolley
            {
                Id = 13, Count = 2, Gap = 14, PeriodMs = 400, FromMs = 9300, Aim = LodAim.Turn, Angle = 333, Turn = -20,
                Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p4.Volleys.Add(new LodVolley
            {
                Id = 12, Count = 4, Gap = 90, PeriodMs = 1600, FromMs = 9300, Aim = LodAim.Turn, Angle = 90, Turn = 45,
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            // Feargus second's b3 walls are NikaoBody's
            p4.Volleys.Add(new LodVolley
            {
                Id = 5, Count = 2, Gap = 14, PeriodMs = 400, FromMs = 9300, Aim = LodAim.Turn, Angle = 333, Turn = -20,
                Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
            });
            def.Phases.Add(p4);

            // P5: 3.2 s after the last shard dies (the second spawner goes 2.4 s after it: 0.8 s later); after the player, the circling
            // round the middle at radius 4.5, anticlockwise, about 275 deg in 3.2 s from 6.2 s
            var p5 = new LodPhase
            {
                Name = "P5", StartOnClear = true, ClearOf = new[] { "LOD Nikao Shot Spawner 1", "LOD Nikao Shot Spawner 2" },
                ClearFromMs = 9500, ClearDelayMs = 800, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P5)
            };
            p5.Moves.Add(new LodMoveStep { FromMs = 6200, ToMs = 9400, Move = LodMove.Circle, Radius = 4.5, Speed = -6.75 });
            // b1 threes 14 apart five ways, 36 on every 0.8 s from 36; again from 36 after the circling
            p5.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 3, Gap = 14, PeriodMs = 800, ToMs = 9400, Aim = LodAim.Turn, Angle = 36, Turn = 36,
                Also = new double[] { 72, 144, 216, 288 }, Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 3, Gap = 14, PeriodMs = 800, FromMs = 9400, Aim = LodAim.Turn, Angle = 36, Turn = 36,
                Also = new double[] { 72, 144, 216, 288 }, Range = NikaoRange
            });
            // b0 rings of 12, 10 on each: every 2.0 s chasing, 0.8 s circling
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 2000, ToMs = 6200, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 800, FromMs = 6200, ToMs = 9400, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 2000, FromMs = 9400, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            // Feargus second: b14 fours 12 apart both ways every 0.8 s, 45 off the player
            p5.Volleys.Add(new LodVolley
            {
                Id = 14, Count = 4, Gap = 12, PeriodMs = 800, Angle = 45, Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange
            });
            // Pyyr second: b17 five 16 apart at the player every 1.4 s, 0.8 s later sixes 10 apart either side across
            p5.Volleys.Add(new LodVolley { Id = 17, Count = 5, Gap = 16, PeriodMs = 1400, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange });
            p5.Volleys.Add(new LodVolley
            {
                Id = 17, Count = 6, Gap = 10, PeriodMs = 1400, FromMs = 800, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley
            {
                Id = 16, Count = 4, Gap = 12, PeriodMs = 800, Angle = 45, Also = new double[] { 90, 180, 270 }, If = NikaoSecond(LodDragon.Limoz),
                Range = NikaoRange
            });
            def.Phases.Add(p5);
            return def;
        }

        // P1, the clock 0.8 s after Armor Broken in a 2.6 s cycle (the Blue Storm at 0 is NikaoBody's): b4 wavy pairs at the
        // player at 0.8, 1.2 and 1.6 s, b1 fours 10 apart at 1.0 and 1.8 s
        private static LodVolley[] NikaoP1()
        {
            return new[]
            {
                new LodVolley { Id = 4, Count = 2, PeriodMs = 400, CycleMs = 2600, FromMs = 800, ToMs = 2000, Range = NikaoRange },
                new LodVolley { Id = 1, Count = 4, Gap = 10, PeriodMs = 800, CycleMs = 2600, FromMs = 1000, ToMs = 2600, Range = NikaoRange }
            };
        }

        // each P3 surfacing from its Armored tick to the dive: b19 spirals, two arms of pairs 4 apart, 15 on every 0.4 s; b6
        // five 16 apart at the player at 0.4 s, seven 20 apart at 1.4 s, four 15 apart at 2.2 s.
        private static LodVolley[] NikaoP3()
        {
            return new[]
            {
                new LodVolley { Id = 19, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Turn = 15, Also = new double[] { 180 }, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 5, Gap = 16, PeriodMs = 60000, FromMs = 400, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 7, Gap = 20, PeriodMs = 60000, FromMs = 1400, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 4, Gap = 15, PeriodMs = 60000, FromMs = 2200, Range = NikaoRange },
                // Feargus second: b7
                new LodVolley
                {
                    Id = 7, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange
                },
                // Pyyr second: b10
                new LodVolley
                {
                    Id = 10, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
                },
                new LodVolley
                {
                    Id = 9, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
                }
            };
        }

        private _ LairOfDraconisNikao = () => LodNikao(Behav(), false);
        private _ ElderLairOfDraconisNikao = () => LodNikao(Behav(), true);

        private static Ctor LodNikao(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("LOD Nikao the Azure Dragon"), new State(new LodFight(NikaoFight()), new NikaoBody(NikaoP1(), NikaoP3()), new NikaoLook(), new ScaleHP2(15)),
                new LootSet(LodNikaoLoot()), ElderLoot(0.01,
                    new TierLoot(12, ItemType.Weapon, 0.08), new TierLoot(13, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.08), new TierLoot(14, ItemType.Armor, 0.04),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Elder Draconis Key", 0.01),
                    new ItemLoot("Potion of Max Wisdom", 0.03), new ItemLoot("Robe of Silk Water", 0.02)))
            // P4's Shot Spawners at the middle; gone 1.2 and 2.4 s after the last shard (NikaoSpawnerEnd)
            .Init(E("LOD Nikao Shot Spawner 1"), new State(
                // b0 rings of 12, the first at 0, 10 on every 0.8 s
                new LodShots(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 800, Aim = LodAim.Turn, Turn = 10, Range = NikaoRange }),
                new NikaoSpawnerEnd(1200)))
            .Init(E("LOD Nikao Shot Spawner 2"), new State(
                new LodShots(
                    // b0 sevens 12 apart both ways every 0.8 s, on 135/315 twice then 45/225 twice; sixes 14 apart 0.4 s after the
                    // first of each, on 134/314 then 44/224
                    new LodVolley { Id = 0, Count = 7, Gap = 12, PeriodMs = 800, CycleMs = 3200, FromMs = 0, ToMs = 1600, Aim = LodAim.Fixed, Angle = 135, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 7, Gap = 12, PeriodMs = 800, CycleMs = 3200, FromMs = 1600, ToMs = 3200, Aim = LodAim.Fixed, Angle = 45, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 6, Gap = 14, PeriodMs = 1600, CycleMs = 3200, FromMs = 400, ToMs = 1600, Aim = LodAim.Fixed, Angle = 134, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 6, Gap = 14, PeriodMs = 1600, CycleMs = 3200, FromMs = 2000, ToMs = 3200, Aim = LodAim.Fixed, Angle = 44, Also = new double[] { 180 }, Range = NikaoRange }),
                new NikaoSpawnerEnd(2400)))
            .Init(E("LOD Blue Egg"), new State(new NikaoEgg()))
            // two per hatched egg: Invulnerable 1.0 s, about 3 tiles a second to 3-4 tiles from the player, one aimed shot:
            // b6 every ~0.8-1.0 s, after Limoz third b5 every ~0.6-0.8 s
            .Init(E("LOD Azure Soul Shard"), new State(
                new NikaoShardStart(),
                new Follow(0.6, 20, 3.5),
                new LodShots(
                    new LodVolley { Id = 6, PeriodMs = 900, If = w => w.Third == null, Range = NikaoRange },
                    new LodVolley { Id = 5, PeriodMs = 700, If = NikaoThird(LodDragon.Limoz), Range = NikaoRange },
                    new LodVolley { Id = 4, Count = 8, Gap = 45, PeriodMs = 1800, If = NikaoThird(LodDragon.Feargus), Range = NikaoRange },
                    new LodVolley { Id = 3, Count = 3, Gap = 15, PeriodMs = 900, If = NikaoThird(LodDragon.Pyyr), Range = NikaoRange })));
        }

        // his drops, which his soul brings to the hall (DraconisWorld.SoulToLoot)
        private static MobDrops[] LodNikaoLoot() => new MobDrops[] {
            new Threshold(0.01, LootTemplates.StrongerDrop()),
            new Threshold(0.01, new ItemLoot("Draconis Key", 0.01)),
            new Threshold(0.01,
                new ItemLoot("Potion of Wisdom", 1), new ItemLoot("Potion of Wisdom", 0.5),
                new ItemLoot("Large Blue Dragon Scale Cloth", 0.4), new ItemLoot("Small Blue Dragon Scale Cloth", 0.4)),
            new Threshold(0.02, new ItemLoot("Blue Dragon Gods Helm", 0.01)) };
    }
}
