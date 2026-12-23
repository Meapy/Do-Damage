using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    // The table holds his volleys, HP, conditions and the shards he drops; his shields, throws, chase and the fourth phase's
    // volleys are LimozControl (logic\behaviors\DraconisWorld.Limoz.cs). The dragon killed second adds its shots, the third
    // changes the shards'.
    partial class BehaviorDb
    {
        private _ LairOfDraconisLimoz = () => LodLimoz(Behav(), false);
        private _ ElderLairOfDraconisLimoz = () => LodLimoz(Behav(), true);

        private static Ctor LodLimoz(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("LOD Limoz the Veridian Dragon"), new State(new LodFight(LimozFight()), new LodWakeLook(1420), new LimozControl(), new ScaleHP2(15)),
                new LootSet(LodLimozLoot()), ElderLoot(0.01,
                    new TierLoot(12, ItemType.Weapon, 0.08), new TierLoot(13, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.08), new TierLoot(14, ItemType.Armor, 0.04),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Elder Draconis Key", 0.01),
                    new ItemLoot("Potion of Max Speed", 0.03), new ItemLoot("Armor of the Leaf", 0.02)))
            // the shields are moved and fired by the dragon (LimozControl)
            .Init(E("LOD Abundant Shield Projectile"), new State(new LimozShieldShot()))
            .Init(E("LOD Limoz Shot Spawner"), new State(new LimozSpawner()))
            // wandering near where it came
            .Init(E("LOD Veridian Soul Shard"), new State(
                new LimozShard(),
                new Prioritize(new StayCloseToSpawn(0.4, 6), new Wander(0.4)),
                new LodShots(LimozShardShots())));
        }

        private static LodVolley[] LimozShardShots()
        {
            // two Green Bullets 10 apart at the player every 1.31 s; the third killed swaps them: Nikao two Blue Blasts 8
            // apart every 1.58 s
            return new[]
            {
                new LodVolley { Id = 3, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == null },
                new LodVolley { Id = 2, Count = 2, Gap = 8, PeriodMs = 1580, If = w => w.Third == LodDragon.Nikao },
                new LodVolley { Id = 1, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == LodDragon.Feargus },
                new LodVolley { Id = 4, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == LodDragon.Pyyr }
            };
        }

        private static LodVolley LimozV(int id, int count, double gap, int periodMs, int fromMs, LodAim aim, double angle, double turn,
            params double[] also)
        {
            // his volleys reach the whole room
            return new LodVolley
            {
                Id = id, Count = count, Gap = gap, PeriodMs = periodMs, FromMs = fromMs, Aim = aim, Angle = angle, Turn = turn,
                Also = also.Length > 0 ? also : null, Range = LodFight.RoomReach //
            };
        }

        private static LodFightDef LimozFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Limoz, Reach = LodFight.RoomReach,
                WakeBelow = 0.95,          // last Armored 0.956-0.960, first after 0.944-0.949
                WakeInvulnerableMs = 0,    // P1 is Invulnerable whole
                OpeningMs = 2420,          // HP reset 1.41-1.43 s after the wake, the line 1.0 s later
                DeathBelow = 0.10,
                DeathHp = 0.10,            // 4,875
                GoneMs = 3000              // 2.96-3.00 s
            };

            // P1, shields: Invulnerable; 8 shields thrown 1.0 s after the line (LimozControl); 1 s after they land, two fans of three Green
            // Spin Balls 180 apart every 1.21 s from 51, 24 on a volley; the second killed adds its own turned 90
            var p1 = new LodPhase { Name = "shields", Invulnerable = true, OnEntry = (e, w) => w.LimozEnter(1) };
            p1.Volleys.Add(LimozV(8, 3, 18, 1210, 6420, LodAim.Turn, 51, 24, 180));
            p1.Volleys.Add(LimozExtra(LimozV(9, 3, 18, 1210, 6420, LodAim.Turn, 141, 24, 180), LodDragon.Feargus));
            p1.Volleys.Add(LimozExtra(LimozV(11, 3, 18, 1210, 6420, LodAim.Turn, 141, 24, 180), LodDragon.Pyyr));
            p1.Volleys.Add(LimozExtra(LimozV(10, 10, 36, 1210, 6420, LodAim.Turn, 141, 12), LodDragon.Nikao));
            def.Phases.Add(p1);

            // P2, the chase: once four shields are gone (LimozControl; P1 is Invulnerable, so only /lod hp gets there by health); from the growth cue, Invulnerable 4.0 s more; from 2.0 s the attacks, three shards 1.0 s apart,
            // the chase and the throws (LimozControl)
            var p2 = new LodPhase { Name = "chase", StartWhen = w => w.LimozShieldsDown, StartBelow = 0.99, SetHp = 1, InvulnerableMs = 4000, OnEntry = (e, w) => w.LimozEnter(2) };
            // a ring of ten from 282, 12 on a volley, every 0.82 s, paused through the throws
            p2.Volleys.Add(LimozCycle(LimozV(0, 10, 36, 820, 2000, LodAim.Turn, 282, 12), 7500, 10000));
            // three fans of five Green Spines 120 apart, one at her, every 1.42 s
            p2.Volleys.Add(LimozV(2, 5, 16, 1420, 2000, LodAim.Aimed, 0, 0, 120, 240));
            // Feargus: two Black Bullets either side of her and their opposite every 0.4 s, 60 apart, then 20, 60, 40
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 60, 800, 2000, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 20, 1600, 2400, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 40, 1600, 3200, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            // Pyyr: four Red Big Fireballs 90 apart every 1.0 s, + then x
            p2.Volleys.Add(LimozExtra(LimozV(7, 4, 90, 1000, 2000, LodAim.Turn, 0, 45), LodDragon.Pyyr));
            p2.Volleys.Add(LimozExtra(LimozV(6, 10, 36, 1000, 2000, LodAim.Turn, 0, 12), LodDragon.Nikao));
            p2.Spawns.Add(new LodSpawnStep { Name = "LOD Veridian Soul Shard", FromMs = 2000, PeriodMs = 1000, ToMs = 5000, CycleMs = 10000 });
            def.Phases.Add(p2);

            // P3, the shards: at 2/3 HP set to 75 %, Invulnerable until 1.2 s after the last shard dies (LimozControl), home at
            // 10 tiles/s; the shards alive go 1.0 s in; 2.0 s in the Shot Spawner and 8 shields to radius 12; two shards at him 1.0,
            // 1.8 and 2.7 s after they land; from 5.0 s a five-arm spiral of Green Balls and a half-ring of Green Spin Balls
            var p3 = new LodPhase
            {
                Name = "shards", StartBelow = 2.0 / 3, SetHp = 0.75, Invulnerable = true, RemoveOnEntry = new[] { "LOD Veridian Soul Shard" }, RemoveAfterMs = 1000,
                OnEntry = (e, w) => w.LimozEnter(3)
            };
            p3.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p3.Volleys.Add(LimozV(4, 5, 72, 400, 5000, LodAim.Turn, 314, 8));
            p3.Volleys.Add(LimozV(1, 10, 20, 2020, 5000, LodAim.Turn, 320, -120));
            p3.Spawns.Add(new LodSpawnStep { Name = "LOD Limoz Shot Spawner", FromMs = 2000, At = new[] { 0f, 0f } });
            foreach (int ms in new[] { 5000, 5800, 6700 })
                p3.Spawns.Add(new LodSpawnStep { Name = "LOD Veridian Soul Shard", FromMs = ms, Count = 2 });
            def.Phases.Add(p3);

            // P4, the tight shields: at 50 % set to 50 %, Invulnerable 6.0 s; the shields, the second Shot Spawner and his volleys are
            // LimozControl's (the ring and the excursions' arrows and boulders)
            var p4 = new LodPhase { Name = "tight shields", StartBelow = 0.5, SetHp = 0.5, InvulnerableMs = 6000, OnEntry = (e, w) => w.LimozEnter(4) };
            p4.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Limoz Shot Spawner", FromMs = 2000, At = new[] { 0f, 0f } });
            def.Phases.Add(p4);

            // P5, the far shields: under 30 % set to 25 %, Invulnerable 2.0 s, Invulnerable and Armored 7.06 s, then
            // Armored; the Shot Spawner goes; the 8 shields are LimozControl's; from 4.1 s four fans of five Green Balls
            // every 1.41 s, x then +; the second killed adds four of its own the other way
            var p5 = new LodPhase
            {
                Name = "far shields", StartBelow = 0.30, SetHp = 0.25, InvulnerableMs = 9060, RemoveOnEntry = new[] { "LOD Limoz Shot Spawner" },
                OnEntry = (e, w) => w.LimozEnter(5)
            };
            p5.Windows.Add(new LodCondWindow { FromMs = 2000, ToMs = int.MaxValue, Effect = ConditionEffectIndex.Armored });
            p5.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p5.Volleys.Add(LimozV(3, 4, 90, 1410, 4100, LodAim.Turn, 45, 45, -20, -10, 10, 20));
            p5.Volleys.Add(LimozExtra(LimozV(9, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Feargus));
            p5.Volleys.Add(LimozExtra(LimozV(11, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Pyyr));
            p5.Volleys.Add(LimozExtra(LimozV(10, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Nikao));
            def.Phases.Add(p5);
            return def;
        }

        private static LodVolley LimozExtra(LodVolley v, LodDragon second)
        {
            v.If = w => w.Second == second;
            return v;
        }

        private static LodVolley LimozCycle(LodVolley v, int toMs, int cycleMs)
        {
            v.ToMs = toMs;
            v.CycleMs = cycleMs;
            return v;
        }

        // his drops, which his soul brings to the hall (DraconisWorld.SoulToLoot)
        private static MobDrops[] LodLimozLoot() => new MobDrops[] {
            new Threshold(0.01, LootTemplates.StrongerDrop()),
            new Threshold(0.01, new ItemLoot("Draconis Key", 0.01)),
            new Threshold(0.01,
                new ItemLoot("Potion of Speed", 1), new ItemLoot("Potion of Defense", 0.5),
                new ItemLoot("Large Green Dragon Scale Cloth", 0.4), new ItemLoot("Small Green Dragon Scale Cloth", 0.4)),
            new Threshold(0.02, new ItemLoot("Green Dragon Gods Helm", 0.01)) };
    }
}
