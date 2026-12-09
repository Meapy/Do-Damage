using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Elder Undead Lair's and the Elder Abyss's bosses fight as the heroic dungeons' do (Exalted
    // Sanctum's Heroic Undead Lair and Infernal Abyss, AGPL-3.0), on top of what they did: phases
    // that open behind a shield, helpers that guard or circle them, and a last stand. The regular
    // dungeons keep their own fights (BehaviorDb.UndeadLair.cs, BehaviorDb.Abyss.cs build both).
    // The Empowered forms (core/resurrection) take these too, and the Arena's season 2 fights them.
    partial class BehaviorDb
    {
        internal const string SeptaviusOrb = "Spirit Orb of Septavius";

        private static readonly string[] SeptaviusGuards =
        {
            "Elder Lair Ghost Archer", "Elder Lair Ghost Knight", "Elder Lair Ghost Mage",
            "Elder Lair Ghost Paladin", "Elder Lair Ghost Rogue", "Elder Lair Ghost Warrior",
        };

        private static readonly string[] SeptaviusSummons =
        {
            "Elder Ghost Warrior of Septavius", "Elder Ghost Mage of Septavius", "Elder Ghost Rogue of Septavius",
        };

        // Septavius's shots (DoomedRealms.xml): 0 a quick white bolt, 1 a quieting boomerang, 2 a
        // confusing star, 4 a big slow orb, 5 a white bolt
        private const int SepBolt = 0, SepBoomerang = 1, SepStar = 2, SepOrb = 4, SepShot = 5;
        private const uint SoulBlue = 0x4F94CD;

        // Waits behind his guards, nine ghost heroes, spiralling while they live. Then four
        // spirit orbs rise round him and he fights in five phases, each opened by a shield, the orbs
        // shooting with him: (to 80%) twin spirals, (to 65%) rings of orbs and rings of soul bombs,
        // (to 45%) bursts and spirals by turns, (at 45%) invincible until his ghosts are dead, (to
        // 25%) crosses, rings and soul bombs thrown at you, and the rest of the way armoured and
        // chasing you with fans of stars.
        private static State HeroicSeptavius() => new State(
            new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
            new State("hs waiting",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new PlayerWithinTransition(14, "hs guards")
                ),
            new State("hs guards",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(0x00FF00, 0.25, 8),
                new Spawn("Elder Lair Ghost Archer", 1, 1),
                new Spawn("Elder Lair Ghost Knight", 2, 1),
                new Spawn("Elder Lair Ghost Mage", 1, 1),
                new Spawn("Elder Lair Ghost Paladin", 1, 1),
                new Spawn("Elder Lair Ghost Rogue", 2, 1),
                new Spawn("Elder Lair Ghost Warrior", 2, 1),
                new ShootTurning(20, 3, projectileIndex: SepBolt, startAngle: -105, turn: 15, coolDown: 400, unseen: true),
                new Shoot(20, 5, 20, projectileIndex: SepShot, predictive: 1, coolDown: 1400, coolDownOffset: 1000),
                new EntitiesNotExistsTransition(30, "hs rise 1", SeptaviusGuards),
                new TimedTransition(60000, "hs rise 1")
                ),
            new State("hs rise 1",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(SoulBlue, 0.2, 10),
                new Spawn(SeptaviusOrb, 4, 1),
                new TimedTransition(3000, "hs b shield")
                ),
            new State("hs b",
                new Order(30, SeptaviusOrb, "orb b"),
                new ShootTurning(25, 4, projectileIndex: SepBolt, startAngle: -173, turn: 7, coolDown: 250),
                new ShootTurning(25, 4, projectileIndex: SepShot, randomEach: true, coolDown: 700, coolDownOffset: 100),
                new HpLessTransition(0.8, "hs rise 2"),
                new State("hs b shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2000, "hs b open")
                    ),
                new State("hs b open")
                ),
            new State("hs rise 2",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(SoulBlue, 0.2, 10),
                new TimedTransition(2000, "hs c")
                ),
            new State("hs c",
                new Order(30, SeptaviusOrb, "orb c"),
                new ShootTurning(25, 12, projectileIndex: SepOrb, startAngle: -75, turn: 15, coolDown: 3000, coolDownOffset: 1000),
                new BombPattern(6, new[] { 4.0, 7.0 }, 2, 150, SoulBlue, 3600, turn: 30, coolDownOffset: 2000),
                new Shoot(20, 3, 15, projectileIndex: SepShot, coolDown: 1200),
                new HpLessTransition(0.65, "hs rise 3")
                ),
            new State("hs rise 3",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(SoulBlue, 0.2, 5),
                new TimedTransition(1000, "hs d")
                ),
            new State("hs third",
                new HpLessTransition(0.45, "hs rise 4"),
                new State("hs d",
                    new Order(30, SeptaviusOrb, "orb d"),
                    new ShootTurning(25, 8, projectileIndex: SepOrb, startAngle: -22.5, turn: 22.5, coolDown: 600),
                    new Shoot(25, 4, 90, projectileIndex: SepShot, angleOffset: 45, coolDown: 600, coolDownOffset: 300),
                    new TimedTransition(7500, "hs g")
                    ),
                new State("hs g",
                    new Order(30, SeptaviusOrb, "orb g"),
                    new ShootTurning(25, 8, projectileIndex: SepBoomerang, startAngle: -80, turn: 10, coolDown: 200),
                    new TimedTransition(7500, "hs d")
                    )
                ),
            new State("hs fourth",
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new Order(30, SeptaviusOrb, "orb e"),
                new Shoot(25, 4, 90, projectileIndex: SepShot, angleOffset: 45, coolDown: 1000, coolDownOffset: 2000),
                new State("hs rise 4",
                    new Flash(SoulBlue, 0.2, 10),
                    new TimedTransition(2000, "hs summon")
                    ),
                new State("hs summon",
                    new Spawn("Elder Ghost Warrior of Septavius", 3, 1),
                    new Spawn("Elder Ghost Mage of Septavius", 2, 1),
                    new Spawn("Elder Ghost Rogue of Septavius", 2, 1),
                    new TimedTransition(400, "hs guarded")
                    ),
                new State("hs guarded",
                    new EntitiesNotExistsTransition(30, "hs e", SeptaviusSummons),
                    new TimedTransition(45000, "hs e")
                    )
                ),
            new State("hs e",
                new Order(30, SeptaviusOrb, "orb e"),
                new Shoot(25, 4, 90, projectileIndex: SepShot, angleOffset: 45, coolDown: 800),
                new ShootTurning(25, 4, projectileIndex: SepBolt, startAngle: 45, turn: -27.5, coolDown: 200),
                new Shoot(25, 12, 30, projectileIndex: SepOrb, fixedAngle: 0, coolDown: 3000),
                new Shoot(25, 12, 30, projectileIndex: SepOrb, fixedAngle: 15, coolDown: 3000, coolDownOffset: 400),
                new BombPattern(1, new[] { 0.0 }, 2.5, 180, SoulBlue, 2200, delayMs: 1300, aimed: true, coolDownOffset: 1000),
                new HpLessTransition(0.25, "hs rise 5")
                ),
            new State("hs rise 5",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Order(30, SeptaviusOrb, "orb f"),
                new Flash(SoulBlue, 0.2, 15),
                new Shoot(25, 6, 60, projectileIndex: SepStar, fixedAngle: 30, coolDown: 99999, coolDownOffset: 2000),
                new TimedTransition(3000, "hs f1")
                ),
            new State("hs last",
                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                new Follow(0.5, 20, 3),
                new State("hs f1",
                    new Shoot(25, 3, 18, projectileIndex: SepStar, coolDown: 1200),
                    new Shoot(25, 2, 110, projectileIndex: SepShot, coolDown: 1200),
                    new TimedTransition(3600, "hs f2")
                    ),
                new State("hs f2",
                    new Shoot(25, 12, 30, projectileIndex: SepOrb, fixedAngle: 0, coolDown: 99999),
                    new ShootTurning(25, 5, projectileIndex: SepBolt, startAngle: -18, turn: 36, coolDown: 300),
                    new TimedTransition(2400, "hs f3")
                    ),
                new State("hs f3",
                    new Shoot(25, 2, 180, projectileIndex: SepBoomerang, coolDown: 400),
                    new Shoot(25, 3, 18, projectileIndex: SepShot, coolDown: 400),
                    new TimedTransition(4000, "hs f rest")
                    ),
                new State("hs f rest",
                    new TimedTransition(1200, "hs f1")
                    )
                )
            );

        // The spirit orbs: four round Septavius (or the Empowered form that raised them), shooting as
        // he orders through his phases, and fading when he dies.
        private static State SpiritOrb() => new State(
            new State("orb alive",
                new OrbitSlots(0.9, 5, 4),
                new OnParentDeathTransition("orb gone"),
                new State("orb idle"),
                new State("orb b", new Shoot(25, 3, 15, projectileIndex: 0, coolDown: 1400)),
                new State("orb c",
                    new Shoot(25, 3, 20, projectileIndex: 1, coolDown: 2800),
                    new Shoot(25, 2, 30, projectileIndex: 0, coolDown: 2800, coolDownOffset: 1400)),
                new State("orb d",
                    new Shoot(25, 5, 25, projectileIndex: 1, coolDown: 3200),
                    new Shoot(25, 4, 25, projectileIndex: 0, coolDown: 3200, coolDownOffset: 1600)),
                new State("orb g", new Shoot(25, 2, 9, projectileIndex: 0, coolDown: 2000)),
                new State("orb e", new Shoot(25, 1, projectileIndex: 0, coolDown: 800)),
                new State("orb f", new Shoot(25, 1, projectileIndex: 0, coolDown: 400))
                ),
            new State("orb gone",
                new Decay(1200)
                )
            );

        // The Elder Lair's traps light up before they go off, as the heroic lair's do: the burst
        // trap fires two rings a moment apart, the blast trap a short spiral.
        private static State HeroicTrap(bool spiral) => new State(
            new State("trap armed",
                new PlayerWithinTransition(3, "trap lit")
                ),
            new State("trap lit",
                new Flash(0xFF4400, 0.1, 4),
                new TimedTransition(400, "trap fire")
                ),
            spiral
                ? new State("trap fire",
                    new ShootTurning(25, 2, 180, projectileIndex: 0, startAngle: 298, turn: 28, coolDown: 200, unseen: true),
                    new TimedTransition(2000, "trap spent"))
                : new State("trap fire",
                    new Shoot(8.4, 12, 30, projectileIndex: 0, fixedAngle: 0),
                    new Shoot(8.4, 12, 30, projectileIndex: 0, fixedAngle: 15, coolDownOffset: 300),
                    new TimedTransition(500, "trap spent")),
            new State("trap spent",
                new Suicide()
                )
            );

        // Malphas's shots (DoomedRealms.xml): 0 a white bolt, 2 a huge slow orb, 3 and 4 weakening
        // shields; 1 (650 damage) is left out
        private const int MalBolt = 0, MalOrb = 2, MalShield = 3, MalSpear = 4;
        private const uint Lava = 0xFF4400;

        // Asleep until you come near, then four phases, each opened by a shield and growing him:
        // (to 75%) armoured at home in a ring of six protectors, with rotating fans and spears; (to
        // 50%) pacing a circle round his room, either aiming fans of shields or spinning them; (to
        // 25%) three hounds loosed, rings of lava bombs, and either spirals from his place or great
        // orbs as he wanders; (the rest) circling and dashing across his room through its middle,
        // leaving walls of bolts, with lava thrown at you.
        private static State HeroicMalphas() => new State(
            new DropPortalOnDeath("Realm Portal", 100),
            new ScaleHP2(30),
            new State("hm asleep",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new PlayerWithinTransition(11, "hm p1 shield", seeInvis: true)
                ),
            new State("hm p1",
                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                new StayCloseToSpawn(0.5, 2),
                new Spawn("Elder Malphas Protector", 6, 1),
                new ShootTurning(12, 3, projectileIndex: MalBolt, startAngle: 300, turn: 12, coolDown: 1600, coolDownOffset: 600),
                new Shoot(12, 1, projectileIndex: MalShield, coolDown: 1800, coolDownOffset: 800),
                new Shoot(12, 2, 9, projectileIndex: MalSpear, coolDown: 1800, coolDownOffset: 1400),
                new HpLessTransition(0.75, "hm p2 shield"),
                new State("hm p1 shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xFF0000, 1, 1),
                    new TimedTransition(3200, "hm p1 open")
                    ),
                new State("hm p1 open")
                ),
            new State("hm p2",
                new ChangeSize(5, 170),
                new CircleSpawn(0.9, 5.5),
                new HpLessTransition(0.5, "hm p3 shield"),
                new State("hm p2 shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedRandomTransition(3200, false, "hm p2 a", "hm p2 b")
                    ),
                new State("hm p2 a",
                    new Shoot(12, 4, 20, projectileIndex: MalShield, coolDown: 1600, coolDownOffset: 400),
                    new Shoot(12, 4, 20, projectileIndex: MalBolt, coolDown: 1600, coolDownOffset: 600)
                    ),
                new State("hm p2 b",
                    new ShootTurning(12, 3, projectileIndex: MalSpear, startAngle: 260, turn: 20, coolDown: 1400, coolDownOffset: 400),
                    new ShootTurning(12, 3, projectileIndex: MalBolt, startAngle: 320, turn: 20, coolDown: 1400, coolDownOffset: 800)
                    )
                ),
            new State("hm p3",
                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                new ChangeSize(5, 190),
                new Spawn(MalphasHound, 3, 1),
                new BombPattern(6, new[] { 4.0, 8.0 }, 2, 160, Lava, 3200, turn: 30, coolDownOffset: 1000),
                new HpLessTransition(0.25, "hm p4 shield"),
                new State("hm p3 shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xFF0000, 1, 1),
                    new TimedRandomTransition(3200, false, "hm p3 a", "hm p3 b")
                    ),
                new State("hm p3 a",
                    new StayCloseToSpawn(0.8, 1),
                    new ShootTurning(14, 16, projectileIndex: MalBolt, turn: 11.25, coolDown: 2000),
                    new Shoot(12, 4, 90, projectileIndex: MalShield, coolDown: 1600, coolDownOffset: 1000)
                    ),
                new State("hm p3 b",
                    new StayCloseToSpawn(0.5, 4),
                    new Wander(0.3),
                    new ShootTurning(14, 4, projectileIndex: MalOrb, turn: 15, coolDown: 2600),
                    new Shoot(12, 3, 15, projectileIndex: MalSpear, coolDown: 1300)
                    )
                ),
            new State("hm p4",
                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                new ChangeSize(5, 210),
                new BombPattern(1, new[] { 0.0 }, 2.5, 180, Lava, 2500, delayMs: 1300, aimed: true),
                new State("hm p4 shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xFF0000, 1, 1),
                    new TimedTransition(1200, "hm circle")
                    ),
                new State("hm circle",
                    new CircleSpawn(1.5, 7.5),
                    new Shoot(12, 2, 12, projectileIndex: MalBolt, coolDown: 700),
                    new TimedTransition(3300, "hm dash")
                    ),
                new State("hm dash",
                    new Flash(0xFF0000, 0.2, 2),
                    new DashAcross(9.5, 2000, MalBolt),
                    new TimedTransition(2400, "hm circle")
                    )
                )
            );

        // ---- The heroic lair's and abyss's other monsters, for the Elder dungeons. The maps stay as
        // they are: some of their monsters come as these instead (BecomeSome, in the builders).

        internal const string LivingArmor = "Elder Living Armor";
        internal const string LivingSkeleton = "Elder Living Skeleton";
        internal const string SpectralSkeleton = "Elder Spectral Skeleton";
        internal const string BoomerangTrap = "Elder Lair Boomerang Trap";
        internal const string SilenceTrap = "Elder Lair Silence Trap";
        internal const string SpiralTrap = "Elder Lair Spiral Trap";
        internal const string SplitTrap = "Elder Lair Split Trap";
        internal const string MalphasHound = "Elder Malphas Hound";
        internal const string RedDemon = "Elder Red Demon of the Abyss";
        internal const string Magus = "Elder Magus of the Abyss";
        internal const string Sorceress = "Elder Sorceress of the Abyss";

        // A suit of armour or a heap of bones until someone comes near, then it rises (its alt
        // textures 1, 2 and 3: still, stirring, standing) and fights: a fan of three slashes, each
        // slower than the last, so they arrive one after another.
        private static State RisingFighter(double wake, int riseMs, double speed, int coolDown) => new State(
            new State("rise still",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(1),
                new PlayerWithinTransition(wake, "rise stir")
                ),
            new State("rise stir",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(2),
                new Flash(0xB8A8FF, 0.15, 3),
                new TimedTransition(riseMs / 2, "rise stand")
                ),
            new State("rise stand",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(3),
                new TimedTransition(riseMs / 2, "rise fight")
                ),
            new State("rise fight",
                new SetAltTexture(0),
                new Prioritize(
                    new Follow(speed, 12, 2),
                    new Wander(0.3)
                    ),
                new Shoot(12, 3, 18, projectileIndex: 0, coolDown: coolDown),
                new Shoot(12, 3, 18, projectileIndex: 1, coolDown: coolDown),
                new Shoot(12, 3, 18, projectileIndex: 2, coolDown: coolDown)
                )
            );

        private static State ElderLivingArmor() => RisingFighter(6, 1800, 0.6, 1200);
        private static State ElderLivingSkeleton() => RisingFighter(4.2, 1000, 0.75, 1400);

        // One side of a square of bones, flying out from the skeleton: shots along a line, the
        // ones further from its middle faster (projectiles 1 to 6, 40 / cos of their angle), so the
        // line stays straight; four sides at once make a square that grows.
        private static IStateChildren[] BoneSquare(double middle, int offset, int period)
        {
            var off = new[] { 11.31, 21.80, 30.96, 38.66 };
            var list = new System.Collections.Generic.List<IStateChildren>
            {
                new Shoot(25, 4, 90, projectileIndex: 1, fixedAngle: middle, coolDownOffset: offset, coolDown: period),
            };
            for (var i = 0; i < off.Length; i++)
            {
                list.Add(new Shoot(25, 4, 90, projectileIndex: 2 + i, fixedAngle: middle - off[i], coolDownOffset: offset, coolDown: period));
                list.Add(new Shoot(25, 4, 90, projectileIndex: 2 + i, fixedAngle: middle + off[i], coolDownOffset: offset, coolDown: period));
            }
            list.Add(new Shoot(25, 4, 90, projectileIndex: 6, fixedAngle: middle + 45, coolDownOffset: offset, coolDown: period));
            return list.ToArray();
        }

        // The Elder Lair's miniboss: a heap of glowing bones (alt 1) that rises when you come near
        // (alt 2) and throws squares of bones, one turned 45 degrees from the next, with a spiral of
        // spectral bones turning round it; at half health it shields, and comes back faster.
        private static State ElderSpectralSkeleton()
        {
            State Fight(string name, int period, string next)
            {
                var children = BoneSquare(0, 1, period).Concat(BoneSquare(45, period / 2, period)).ToList();
                children.Add(new ShootTurning(9, 4, 90, projectileIndex: 7, startAngle: -113, turn: -7.5, coolDown: period / 12));
                if (next != null)
                    children.Add(new HpLessTransition(0.5, next));
                return new State(name, children.ToArray());
            }
            return new State(
                new State("ss asleep",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new SetAltTexture(1),
                    new PlayerWithinTransition(9, "ss wake")
                    ),
                new State("ss wake",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new SetAltTexture(2),
                    new Flash(0x9FF4FF, 0.2, 10),
                    new TimedTransition(2000, "ss first")
                    ),
                new State("ss fight",
                    new SetAltTexture(0),
                    Fight("ss first", 2400, "ss half"),
                    new State("ss half",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Flash(0x9FF4FF, 0.2, 10),
                        new TimedTransition(2000, "ss again")
                        ),
                    Fight("ss again", 1800, null)
                    )
                );
        }

        // The Elder Lair's new traps: dark until someone steps near (alt 0), then lit (alt 1) for
        // a moment before they fire and go
        private static State ElderTrap(int fireMs, params IStateChildren[] fire) => new State(
            new State("et armed",
                new PlayerWithinTransition(4, "et lit")
                ),
            new State("et lit",
                new SetAltTexture(1),
                new Flash(0xFFFFFF, 0.1, 4),
                new TimedTransition(400, "et fire")
                ),
            new State("et fire", fire.Append(new TimedTransition(fireMs, "et spent")).ToArray()),
            new State("et spent",
                new Suicide()
                )
            );

        // eight boomerangs that go out and come back
        private static State BoomerangTrapFight() =>
            ElderTrap(300, new Shoot(10, 8, 45, projectileIndex: 0, fixedAngle: 157.5));

        // ten silencing bolts
        private static State SilenceTrapFight() =>
            ElderTrap(300, new Shoot(10, 10, 36, projectileIndex: 0, fixedAngle: 162));

        // two arms of a spiral, turning for two seconds
        private static State SpiralTrapFight() =>
            ElderTrap(2000, new ShootTurning(25, 2, 180, projectileIndex: 0, startAngle: 298, turn: 28, coolDown: 200, unseen: true));

        // a pair, then pairs either side of it, turning a quarter
        private static State SplitTrapFight() =>
            ElderTrap(1200,
                new ShootTurning(25, 2, 180, projectileIndex: 0, startAngle: 315, turn: 90, coolDown: 600, unseen: true),
                new ShootTurning(25, 2, 30, projectileIndex: 0, startAngle: 285, turn: 90, coolDown: 600, coolDownOffset: 200, unseen: true),
                new ShootTurning(25, 2, 30, projectileIndex: 0, startAngle: 105, turn: 90, coolDown: 600, coolDownOffset: 200, unseen: true));

        // Malphas's hounds: run you down snapping wavy flames, and go with him
        private static State ElderMalphasHound() => new State(
            new State("hound hunt",
                new OnParentDeathTransition("hound gone"),
                new Prioritize(
                    new Follow(1.1, 20, 1),
                    new Wander(0.4)
                    ),
                new Shoot(6, 1, projectileIndex: 0, coolDown: 400)
                ),
            new State("hound gone",
                new Suicide()
                )
            );

        // keeps its distance, a fan of five fireballs and a slow drifting bolt between
        private static State ElderRedDemon() => new State(
            new Prioritize(
                new Follow(0.7, 12, 4),
                new Wander(0.35)
                ),
            new Shoot(12, 5, 5, projectileIndex: 0, coolDown: 1200, coolDownOffset: 400),
            new Shoot(12, 1, projectileIndex: 1, coolDown: 800, coolDownOffset: 200)
            );

        // a spray of little flames, then three waves of great slow fire bolts, wider each time
        private static State ElderMagus() => new State(
            new Prioritize(
                new Follow(0.4, 10, 5),
                new Wander(0.25)
                ),
            new State("magus spray",
                new Shoot(10, 5, 12, projectileIndex: 1, coolDown: 200),
                new TimedTransition(1400, "magus bolts")
                ),
            new State("magus bolts",
                new Shoot(12, 1, projectileIndex: 0, coolDown: 1400),
                new Shoot(12, 2, 20, projectileIndex: 0, coolDown: 1400, coolDownOffset: 200),
                new Shoot(12, 2, 40, projectileIndex: 0, coolDown: 1400, coolDownOffset: 400),
                new TimedTransition(5600, "magus spray")
                )
            );

        // stands her ground: blasts of three and two, then a three-armed spiral
        private static State ElderSorceress() => new State(
            new State("sorc blasts",
                new Shoot(12, 3, 15, projectileIndex: 0, coolDown: 800),
                new Shoot(12, 2, 15, projectileIndex: 0, coolDown: 800, coolDownOffset: 400),
                new TimedTransition(2400, "sorc spiral")
                ),
            new State("sorc spiral",
                new ShootTurning(12, 3, 120, projectileIndex: 1, turn: 22, coolDown: 200),
                new TimedTransition(1200, "sorc blasts")
                )
            );
    }
}
