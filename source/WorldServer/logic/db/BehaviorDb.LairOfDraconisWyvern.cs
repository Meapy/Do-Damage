using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using Lod = WorldServer.core.worlds.impl.DraconisWorld;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic
{
    // The hall does the stage (DraconisWorld.Hall.cs: its birth, lines, the Ivory Statues, the barriers' souls, the gold,
    // the portal); the arena is DraconisWorld.Wyvern.cs, the helpers logic\behaviors\DraconisWorld.Wyvern.cs. Nine phases
    // between the 10 % marks.
    partial class BehaviorDb
    {
        private static readonly string[] LodIvorySouls =
            { "LOD Ivory Pyyr Soul", "LOD Ivory Nikao Soul", "LOD Ivory Limoz Soul", "LOD Ivory Feargus Soul" };

        private static readonly string[] LodOrbs =
            { "LOD Red Dragon Orb", "LOD Blue Dragon Orb", "LOD Green Dragon Orb", "LOD Black Dragon Orb", "LOD White Dragon Orb" };

        private static Func<Lod, bool> LodSecond(LodDragon d) { return w => w.Second == d; }

        // roaming (P1-P4, P8, P9): the whole room at about 5 tiles a second, 2-18 tiles from the player.
        private static void LodWyvernRoam(LodPhase p, int fromMs = 0)
        {
            if (fromMs > 0) p.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = fromMs, Move = LodMove.Stay });
            p.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 2000, CycleMs = 4000, Move = LodMove.Charge, Speed = 5 });
            p.Moves.Add(new LodMoveStep { FromMs = 2000, ToMs = 4000, CycleMs = 4000, Move = LodMove.Charge, Speed = 5 });
        }

        // on the altar square (P5-P7 and both barriers; P4 and P8 until toMs, then their roam): there within about 1 s of the mark
        //
        private static void LodWyvernAltar(LodPhase p, int toMs = int.MaxValue)
        {
            p.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 20, ToMs = toMs });
        }

        // P1, P3, P4 (and the barrier at 80 %): ten of b0 20 apart every 1.41 s.
        private static void LodWyvernFirst(LodPhase p, int fromMs)
        {
            p.Volleys.Add(new LodVolley { Id = 0, Count = 10, Gap = 20, PeriodMs = 1410, FromMs = fromMs });
            p.Volleys.Add(new LodVolley { Id = 5, Count = 5, Gap = 25, PeriodMs = 1410, FromMs = fromMs, If = LodSecond(LodDragon.Feargus) });
            // the first bullet at 270 in every volley
            p.Volleys.Add(new LodVolley { Id = 8, Count = 8, Gap = 45, PeriodMs = 2430, FromMs = fromMs, Aim = LodAim.Fixed, Angle = 270 + 157.5,
                If = LodSecond(LodDragon.Pyyr) });
            p.Volleys.Add(new LodVolley { Id = 7, Count = 4, Gap = 10, PeriodMs = 600, FromMs = fromMs, Aim = LodAim.Turn, Turn = 100,
                If = LodSecond(LodDragon.Limoz) });
            p.Volleys.Add(new LodVolley { Id = 6, Count = 10, Gap = 20, PeriodMs = 1410, FromMs = fromMs, If = LodSecond(LodDragon.Nikao) });
        }

        // P7 (and the barrier at 40 %): b3 five 72 apart every 0.4 s turning 8
        private static void LodWyvernSeventh(LodPhase p)
        {
            p.Volleys.Add(new LodVolley { Id = 3, Count = 5, Gap = 72, PeriodMs = 400, Aim = LodAim.Turn, Turn = 8 });
            // four pairs 10 apart, 90 apart, the cross turning about 15
            p.Volleys.Add(new LodVolley { Id = 9, Count = 2, Gap = 10, PeriodMs = 1000, Aim = LodAim.Turn, Turn = 15, Also = new double[] { 90, 180, 270 },
                If = LodSecond(LodDragon.Feargus) });
            p.Volleys.Add(new LodVolley { Id = 27, Count = 4, Gap = 90, PeriodMs = 1000, Aim = LodAim.Turn, Turn = 45, If = LodSecond(LodDragon.Pyyr) });
            p.Volleys.Add(new LodVolley { Id = 22, Count = 10, Gap = 20, PeriodMs = 2000, Aim = LodAim.Turn, Turn = -90, If = LodSecond(LodDragon.Limoz) });
            p.Volleys.Add(new LodVolley { Id = 10, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Nikao) });
            p.Volleys.Add(new LodVolley { Id = 18, Count = 4, Gap = 10, PeriodMs = 1000, If = LodSecond(LodDragon.Nikao) });
        }

        // a barrier (80 and 40 %): 1.4 s after the mark the three souls thrown from the Wyvern to the guard statues
        private static void LodWyvernBarrier(Enemy e, Lod w)
        {
            w.Later(1400, () =>
            {
                if (e.World != w) return;
                foreach (var d in Lod.Dragons)
                    if (!(w.Fourth.HasValue && w.Fourth.Value == d.Kind)) LodWyvern.ThrowPicture(w, e, d.IvorySoul, d.StatueX, d.StatueY);
                w.RaiseBarrier();
            });
        }

        // the barrier falls when no guard keeps its soul: hittable 0.0-0.4 s after the last; the souls land 3.0 s in
        private static LodPhase LodBarrierDown(string name)
        {
            return new LodPhase { Name = name, StartOnClear = true, ClearOf = LodIvorySouls, ClearFromMs = 3500, ClearDelayMs = 200 };
        }

        private static LodFightDef LodWyvernDef()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Pyyr,  // unused for the Wyvern (its middle is the altar)
                Dormant = false,
                Wyvern = true,
                WakeInvulnerableMs = 9800,  // hittable at +9.8-9.9 s
                DeathBelow = LodWyvern.DeathBelow,
                DeathLine = "You may have beaten me this time, but I will find a way to leave this place! And on that day, you will suffer greatly...",
                DeathInvulnerableMs = 4100,
                DeathInvincibleMs = 2200
            };

            // P1 100-90 %: firing from +6.8 s, still Invulnerable; it leaves the altar then too
            var p1 = new LodPhase { Name = "P1" };
            LodWyvernFirst(p1, 6800);
            LodWyvernRoam(p1, 6800);
            def.Phases.Add(p1);

            // P2 90-80 %: Invulnerable 4.0 s; a five-armed star of b2 threes 16 apart every 0.8 s, turning 20
            var p2 = new LodPhase { Name = "P2", StartBelow = 0.9, SetHp = 0.9, InvulnerableMs = 4000 };
            p2.Volleys.Add(new LodVolley { Id = 2, Count = 3, Gap = 16, PeriodMs = 800, Aim = LodAim.Turn, Turn = 20, Also = new double[] { 72, 144, 216, 288 } });
            p2.Volleys.Add(new LodVolley { Id = 9, Count = 4, Gap = 12, PeriodMs = 600, Aim = LodAim.Turn, Turn = 180, If = LodSecond(LodDragon.Feargus) });
            p2.Volleys.Add(new LodVolley { Id = 12, Count = 5, Gap = 16, PeriodMs = 1440, If = LodSecond(LodDragon.Pyyr) });
            // never aimed, turning 180; 0.8 s after the aimed fan
            p2.Volleys.Add(new LodVolley { Id = 12, Count = 6, Gap = 10, PeriodMs = 1430, FromMs = 800, Aim = LodAim.Turn, Turn = 180,
                If = LodSecond(LodDragon.Pyyr) });
            // Limoz's: b10 rings of twelve turning 10 every 2.0 s (Nikao's own P5 rings).
            p2.Volleys.Add(new LodVolley { Id = 10, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Nikao) });
            LodWyvernRoam(p2);
            def.Phases.Add(p2);

            // 80 %: the first barrier, Invulnerable until it falls; P1's volleys go on, on the altar
            var b1 = new LodPhase
            {
                Name = "barrier 1", StartBelow = 0.8, SetHp = 0.8, Invulnerable = true, Say = "The elements are mine to control!", SayMs = 1400,
                OnEntry = LodWyvernBarrier
            };
            LodWyvernFirst(b1, 0);
            LodWyvernAltar(b1);
            def.Phases.Add(b1);

            // P3 80-70 %
            var p3 = LodBarrierDown("P3");
            p3.Say = "My elemental barrier has vanished, what have you done?!";
            LodWyvernFirst(p3, 0);
            LodWyvernRoam(p3);
            def.Phases.Add(p3);

            // P4 70-60 %: Invulnerable 6.45 s; 3.0 s in the four Mirror Wyverns thrown from the altar to the corners. On the
            // altar 0.4-1.4 s after the mark and off it 3.6 s in, 0.6 s after the throw
            var p4 = new LodPhase
            {
                Name = "P4", StartBelow = 0.7, SetHp = 0.7, InvulnerableMs = 6450,
                OnEntry = (e, w) => w.Later(3000, () =>
                {
                    if (e.World != w) return;
                    const float k = 7.778f;
                    float[] at = { k, k, -k, k, -k, -k, k, -k };
                    for (int i = 0; i < 4; i++)
                        LodWyvern.Throw(w, e, "LOD Mirror Wyvern", e.X, e.Y,
                            Lod.AltarX + at[2 * i], Lod.AltarY + at[2 * i + 1], EffectType.Throw);
                })
            };
            LodWyvernFirst(p4, 0);
            LodWyvernAltar(p4, 3600);
            LodWyvernRoam(p4);
            def.Phases.Add(p4);

            // P5 60-50 %: Invulnerable 6.0-6.1 s; on the altar; b1 at the player every 0.8 s
            var p5 = new LodPhase { Name = "P5", StartBelow = 0.6, SetHp = 0.6, InvulnerableMs = 6050 };
            p5.Volleys.Add(new LodVolley { Id = 1, PeriodMs = 800 });
            p5.Volleys.Add(new LodVolley { Id = 17, PeriodMs = 1410, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Feargus) });
            p5.Volleys.Add(new LodVolley { Id = 20, Count = 2, Gap = 30, PeriodMs = 800, Aim = LodAim.Turn, Turn = 180, If = LodSecond(LodDragon.Pyyr) });
            p5.Volleys.Add(new LodVolley { Id = 19, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Limoz) });
            p5.Volleys.Add(new LodVolley { Id = 18, Count = 2, Gap = 180, PeriodMs = 400, Aim = LodAim.Turn, Turn = 15, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p5);
            def.Phases.Add(p5);

            // P6 50-40 %: Invulnerable 4.0 s; the second-killed's ring of 24 every 7.0 s, its first bullet at 270.
            var p6 = new LodPhase { Name = "P6", StartBelow = 0.5, SetHp = 0.5, InvulnerableMs = 4000 };
            p6.Volleys.Add(new LodVolley { Id = 23, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Feargus) });
            p6.Volleys.Add(new LodVolley { Id = 26, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Pyyr) });
            p6.Volleys.Add(new LodVolley { Id = 25, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Limoz) });
            p6.Volleys.Add(new LodVolley { Id = 24, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p6);
            def.Phases.Add(p6);

            // 40 %: the Mirror Wyverns gone, the second barrier
            var b2 = new LodPhase
            {
                Name = "barrier 2", StartBelow = 0.4, SetHp = 0.4, Invulnerable = true, RemoveOnEntry = new[] { "LOD Mirror Wyvern" },
                Say = "So you wish to fight your fate? Alright then, I will not hold back any longer.", SayMs = 1400, OnEntry = LodWyvernBarrier
            };
            LodWyvernSeventh(b2);
            LodWyvernAltar(b2);
            def.Phases.Add(b2);

            // P7 40-30 %, on the altar
            var p7 = LodBarrierDown("P7");
            LodWyvernSeventh(p7);
            LodWyvernAltar(p7);
            def.Phases.Add(p7);

            // P8 30-20 %: Invulnerable 6.2 s; 3.0 s in four Dragon Orbs of the third-killed thrown from the altar to the
            // altar's diagonals 9.9 tiles each way. It stays on the altar to 3.4 s in, 0.4 s after the throw, then roams
            var p8 = new LodPhase
            {
                Name = "P8", StartBelow = 0.3, SetHp = 0.3, InvulnerableMs = 6200, Say = "Behold the glory of my true powers!",
                OnEntry = (e, w) => w.Later(3000, () =>
                {
                    if (e.World != w || !w.Third.HasValue) return;
                    string orb = "LOD " + Lod.Dragons[(int)w.Third.Value].Element + " Dragon Orb";
                    const float k = 9.899f;
                    float[] at = { k, k, -k, k, -k, -k, k, -k };
                    for (int i = 0; i < 4; i++)
                        LodWyvern.Throw(w, e, orb, e.X, e.Y,
                            Lod.AltarX + at[2 * i], Lod.AltarY + at[2 * i + 1], (EffectType)16);
                })
            };
            p8.Volleys.Add(new LodVolley { Id = 0, PeriodMs = 410 });
            p8.Volleys.Add(new LodVolley { Id = 21, Count = 8, Gap = 45, PeriodMs = 3000, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Feargus) });
            p8.Volleys.Add(new LodVolley { Id = 20, Count = 5, Gap = 20, PeriodMs = 3000, If = LodSecond(LodDragon.Pyyr) });
            p8.Volleys.Add(new LodVolley { Id = 11, Count = 4, Gap = 15, PeriodMs = 3300, If = LodSecond(LodDragon.Limoz) });
            p8.Volleys.Add(new LodVolley { Id = 18, Count = 3, Gap = 10, PeriodMs = 3000, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p8, 3400);
            LodWyvernRoam(p8);
            def.Phases.Add(p8);

            // P9 20-5 %: Invulnerable 4.0 s; every 0.8 s three volleys 120 apart, one at the player, b4 twos 15 apart and threes 20 apart
            // in turn
            var p9 = new LodPhase { Name = "P9", StartBelow = 0.2, SetHp = 0.2, InvulnerableMs = 4000 };
            p9.Volleys.Add(new LodVolley { Id = 4, Count = 2, Gap = 15, PeriodMs = 800, FromMs = 0, ToMs = 800, CycleMs = 1600, Also = new double[] { 120, 240 } });
            p9.Volleys.Add(new LodVolley { Id = 4, Count = 3, Gap = 20, PeriodMs = 800, FromMs = 800, ToMs = 1600, CycleMs = 1600, Also = new double[] { 120, 240 } });
            p9.Volleys.Add(new LodVolley { Id = 13, Count = 2, Gap = 15, PeriodMs = 800, Aim = LodAim.Fixed, Also = new double[] { 120, 240 }, If = LodSecond(LodDragon.Feargus) });
            p9.Volleys.Add(new LodVolley { Id = 16, Count = 16, Gap = 22.5, PeriodMs = 3150, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Pyyr) });
            p9.Volleys.Add(new LodVolley { Id = 15, Count = 4, Gap = 90, PeriodMs = 225, If = LodSecond(LodDragon.Limoz) });
            p9.Volleys.Add(new LodVolley { Id = 14, Count = 16, Gap = 22.5, PeriodMs = 3150, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Nikao) });
            LodWyvernRoam(p9);
            def.Phases.Add(p9);

            // 5 %: the HP stops on the mark, the Dragon Orbs go; then it took hits on, and its death line came 1.0-2.0 s
            // later (at 4.4, 4.2, 3.6 %). The table's death is by HP share: the share brought down to the line 1.5 s after
            // the mark.
            var last = new LodPhase
            {
                Name = "5 %", StartBelow = 0.05, SetHp = 0.05, RemoveOnEntry = LodOrbs,
                OnEntry = (e, w) => w.Later(1500, () =>
                {
                    int line = (int)Math.Floor(e.MaxHealth * LodWyvern.DeathBelow);
                    if (e.World != w || e.Health <= line) return;
                    e.Health = line;
                })
            };
            last.Moves.Add(new LodMoveStep { Move = LodMove.Stay });
            def.Phases.Add(last);
            return def;
        }

        // the support statue's three 8 s parts in its 24 s cycle
        private static LodVolley[] LodSupport(LodDragon d)
        {
            switch (d)
            {
                case LodDragon.Limoz:
                    return new[]
                    {
                        new LodVolley { Id = 0, Count = 4, Gap = 15, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 8, Gap = 10, PeriodMs = 1210, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 90 },
                        new LodVolley { Id = 2, Count = 4, Gap = 90, PeriodMs = 600, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
                case LodDragon.Nikao:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 4, Gap = 20, PeriodMs = 2620, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 90 },
                        // turn 0 (18 every few volleys)
                        new LodVolley { Id = 2, Count = 4, Gap = 90, PeriodMs = 200, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Fixed }
                    };
                case LodDragon.Feargus:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        // the ring alternately 22.5 off
                        new LodVolley { Id = 1, Count = 8, Gap = 45, PeriodMs = 1230, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 22.5 },
                        new LodVolley { Id = 2, Count = 3, Gap = 120, PeriodMs = 400, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
                default:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 8, Gap = 45, PeriodMs = 1230, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 22.5 },
                        new LodVolley { Id = 2, Count = 3, Gap = 120, PeriodMs = 400, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
            }
        }

        private static State LodOrb(params LodVolley[] volleys)
        {
            // Invulnerable throughout and still; the Wyvern removes them at 5 %
            return new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true), new LodShots(volleys));
        }

        // its drops
        private static MobDrops[] LodWyvernLoot() => new MobDrops[] {
            new Threshold(0.01,
                new TierLoot(4, ItemType.Ability, 0.125),
                new TierLoot(12, ItemType.Weapon, 0.03125), new TierLoot(13, ItemType.Armor, 0.03125),
                new ItemLoot("Large Ivory Dragon Scale Cloth", 0.4), new ItemLoot("Small Ivory Dragon Scale Cloth", 0.4),
                new TierLoot(2, ItemType.Potion)) };

        // the Elder Wyvern consumed the four dragons' powers: their Elder drops, and better gear
        private static MobDrops[] LodElderWyvernLoot() => new MobDrops[] {
            new Threshold(0.01,
                new TierLoot(13, ItemType.Weapon, 0.06), new TierLoot(14, ItemType.Armor, 0.06),
                new TierLoot(6, ItemType.Ability, 0.08), new TierLoot(6, ItemType.Ring, 0.08),
                new ItemLoot("Potion of Max Life", 0.0125), new ItemLoot("Potion of Max Mana", 0.025),
                new ItemLoot("Robe of Silk Water", 0.015), new ItemLoot("Momento of the Fire Dragon", 0.015),
                new ItemLoot("Armor of the Leaf", 0.015), new ItemLoot("Lightning Bow", 0.015),
                new ItemLoot("Elder Ivory Wyvern Key", 0.01)) };

        private static State LodWyvernState(params IStateChildren[] more) => new State(new IStateChildren[] {
            new LodFight(LodWyvernDef()), new LodWyvernParallel(), new LodWyvernLook(), new ScaleHP2(15) }.Concat(more).ToArray());

        // (the Elder one under a name of its own: ids are read whatever their case, and the Arena's is
        // "Elder lod Ivory Wyvern"). The regular Wyvern leads to the Elder one half the time.
        private _ IvoryWyverns = () => Behav()
            .Init("Elder Ivory Wyvern", LodWyvernState(), new LootSet(LodWyvernLoot()), new LootSet(LodElderWyvernLoot()))
            .Init("LOD Ivory Wyvern", LodWyvernState(new DropPortalOnDeath("Elder Ivory Wyvern Portal", 0.5, xAdjustment: 3, timeout: 120)),
                LodWyvernLoot());

        private _ LairOfDraconisWyvern = () => LodWyvernStage(Behav(), false);
        private _ ElderLairOfDraconisWyvern = () => LodWyvernStage(Behav(), true);

        private static Ctor LodWyvernStage(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            return db
            // the barriers' souls circle their guard statues
            .Init(E("LOD Ivory Pyyr Soul"), new State(new LodIvoryOrbit()))
            .Init(E("LOD Ivory Nikao Soul"), new State(new LodIvoryOrbit()))
            .Init(E("LOD Ivory Limoz Soul"), new State(new LodIvoryOrbit()))
            .Init(E("LOD Ivory Feargus Soul"), new State(new LodIvoryOrbit()))
            .Init(E("LOD Mirror Wyvern"), new State(new LodMirrorWyvern()))
            // the guards: b0 fives 25 apart about every 1.4 s while hittable, partly aimed
            .Init(E("LOD Pyyr Ivory Statue"), new State(new LodIvoryGuard()))
            .Init(E("LOD Nikao Ivory Statue"), new State(new LodIvoryGuard()))
            .Init(E("LOD Limoz Ivory Statue"), new State(new LodIvoryGuard()))
            .Init(E("LOD Feargus Ivory Statue"), new State(new LodIvoryGuard()))
            .Init(E("LOD Pyyr Ivory Support Statue"), new State(new LodIvorySupport(LodSupport(LodDragon.Pyyr))))
            .Init(E("LOD Nikao Ivory Support Statue"), new State(new LodIvorySupport(LodSupport(LodDragon.Nikao))))
            .Init(E("LOD Limoz Ivory Support Statue"), new State(new LodIvorySupport(LodSupport(LodDragon.Limoz))))
            .Init(E("LOD Feargus Ivory Support Statue"), new State(new LodIvorySupport(LodSupport(LodDragon.Feargus))))
            // the third-killed's orbs.
            .Init(E("LOD Blue Dragon Orb"), LodOrb(new LodVolley { Id = 0, Count = 2, Gap = 180, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }))
            .Init(E("LOD Green Dragon Orb"), LodOrb(new LodVolley { Id = 0, Count = 4, Gap = 90, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }))
            .Init(E("LOD Red Dragon Orb"), LodOrb(new LodVolley { Id = 0, Count = 8, Gap = 45, PeriodMs = 1250, Aim = LodAim.Turn, Turn = 22.5 }))
            // Feargus third: the nearest covered (the Green orb's fours, whose ball flies alike) with its b0 Black Bullet.
            // The White orb belongs to no order (the third is always one of the four) and is left out
            .Init(E("LOD Black Dragon Orb"), LodOrb(new LodVolley { Id = 0, Count = 4, Gap = 90, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }));
        }
    }
}
