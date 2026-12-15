using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Nest, the Killer Bee Queen's hive, reached from the realm's Killer Bee Nest
    // (RealmManager.OpenHive) or with The Nest Key, after Exalted Sanctum's (its
    // logic/db/BehaviorDb.TheNest.cs, AGPL-3.0, as this repository). Its map is laid out anew each
    // visit (NestWorld, NestLayout). The rooms hold Soldier Bees, Killer Bees, Mini Killer Bee
    // Nests, larvae and eggs; the Queen fights in eight phases, flooding her room, and the
    // Beekeeper waits in his laboratory at the end of a branch. The bosses', the Soldier Bees' and
    // the hives' fights are in NestFights.cs. Speeds: ES's x moves 5.55x + 0.74 tiles a second;
    // Follow and Wander here take a fifth of the tiles a second, Orbit tiles a second.
    partial class BehaviorDb
    {
        private _ Nest = () => Behav()
        #region The rooms
        .Init("EH Large Yellow Bee", new State(new SoldierBee('Y')), NestSoldierLoot("Yellow"))
        .Init("EH Large Red Bee", new State(new SoldierBee('R')), NestSoldierLoot("Red"))
        .Init("EH Large Blue Bee", new State(new SoldierBee('B')), NestSoldierLoot("Blue"))
        // Killer Bees: they hop out where they're born, then chase and sting
        .Init("EH Fat Bees", NestKillerBee(1400), new ItemLoot("EH Royal Jelly", 0.01))
        .Init("EH Red Fat Bees", NestKillerBee(1200), new ItemLoot("EH Royal Jelly", 0.01))
        .Init("EH Blue Fat Bees", NestKillerBee(1200), new ItemLoot("EH Royal Jelly", 0.01))
        // a Soldier Bee's angry bees: a spread of three a while, then Killer Bees
        .Init("EH Queen Blue Bees",
            new State(
                new Prioritize(new Follow(1.2, 12, 1), new Wander(0.6)),
                new Shoot(10, count: 3, shootAngle: 90, projectileIndex: 0, coolDown: 2500),
                new State("angry", new TimedTransition(4800, "calm")),
                new State("calm", new Transform("EH Blue Fat Bees"))
                )
            )
        .Init("EH Queen Yellow Bees",
            new State(
                new Prioritize(new Follow(1.2, 12, 1), new Wander(0.6)),
                new Shoot(10, count: 3, shootAngle: 90, projectileIndex: 0, coolDown: 2500),
                new State("angry", new TimedTransition(2800, "calm")),
                new State("calm", new Transform("EH Fat Bees"))
                )
            )
        // workers: quick, stinging whoever they touch
        .Init("EH Small Bees",
            new State(
                new Prioritize(new Follow(1.48, 10, 0), new Wander(0.6)),
                NestHop(),
                new Shoot(100, projectileIndex: 0, fixedAngle: 0, coolDown: 1000)
                )
            )
        // Mini Killer Bee Nests: workers and Killer Bees while players are near, armour-breaking
        // bombs, rings; below 66% a swarm and armour, below 20% a spiral. Broken, they leave their
        // remains (where a raging Soldier Bee can still heal) and a few workers.
        .Init("EH Mini Hive",
            new State(
                new TransformOnDeath("EH Fake Hive"),
                new TransformOnDeath("EH Small Bees", 1, 3),
                new NestBrood(2, 3, 2000, 16, 9, "EH Small Bees"),
                new NestBrood(1, 1, 5000, 16, 4, "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees"),
                new Grenade(2, 50, range: 12, coolDown: 4000, effect: ConditionEffectIndex.ArmorBroken, effectDuration: 3000),
                new State("calm",
                    new Shoot(18, count: 1, projectileIndex: 1, coolDown: 2000),
                    new Shoot(18, count: 9, shootAngle: 22.5, projectileIndex: 0, coolDown: 10000, coolDownOffset: 5200),
                    new HpLessTransition(0.66, "swarm")
                    ),
                new State("angry",
                    new State("swarm",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new NestBrood(3, 3, 1, 30, 12, "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees"),
                        new TimedTransition(1500, "armored")
                        ),
                    new State("armored",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(18, count: 3, shootAngle: 9, projectileIndex: 1, coolDown: 2000),
                        new Shoot(18, count: 18, shootAngle: 22.5, projectileIndex: 0, coolDown: 2000),
                        new HpLessTransition(0.20, "swarm2")
                        )
                    ),
                new State("furious",
                    new State("swarm2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new NestBrood(3, 3, 1, 30, 12, "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees"),
                        new TimedTransition(1500, "spiral")
                        ),
                    new State("spiral",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new ConditionEffectBehavior(ConditionEffectIndex.StunImmune, true),
                        new Shoot(18, count: 5, shootAngle: 9, projectileIndex: 1, coolDown: 2000),
                        new Shoot(18, count: 18, shootAngle: 22.5, projectileIndex: 0, coolDown: 2000),
                        new Shoot(18, count: 10, shootAngle: 36, projectileIndex: 2, coolDown: 400)
                        )
                    )
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 0.3),
                new ItemLoot("EH Royal Jelly", 0.08)
                )
            )
        // larvae hop out of their eggs and chase, in rings of their colour
        .Init("EH Yellow Maggots", NestLarva())
        .Init("EH Red Maggots", NestLarva())
        .Init("EH Blue Maggots", NestLarva())
        // an egg breaks at the first hit, into larvae of each colour
        .Init("EH Maggot Egg1", NestEgg())
        .Init("EH Maggot Egg2", NestEgg())
        .Init("EH Maggot Egg3", NestEgg())
        #endregion

        #region The Killer Bee Queen
        .Init("EH King Bee",
            new State(
                new ScaleHP2(20),
                new KingBeeFight()
                ),
            new Threshold(0.01,
                new ItemLoot("Greater Potion of Dexterity", 1),
                new ItemLoot("Greater Potion of Life", 0.5),
                new ItemLoot("Potion of Dexterity", 1),
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("EH Queen's Stinger Dagger", 0.005),
                new ItemLoot("EH Hivemaster Helm", 0.005),
                new ItemLoot("EH Royal Jelly", 0.3),
                new ItemLoot("Killer Bee Queen Pet Stone", 0.005),
                new ItemLoot("The Nest Key", 0.1, 0, 0.03),
                new TierLoot(12, ItemType.Weapon, 0.15),
                new TierLoot(13, ItemType.Weapon, 0.06),
                new TierLoot(12, ItemType.Armor, 0.15),
                new TierLoot(13, ItemType.Armor, 0.06),
                new TierLoot(6, ItemType.Ability, 0.1),
                new TierLoot(6, ItemType.Ring, 0.1)
                )
            )
        // her hives (phase 6): break one below 90% before they hatch
        .Init("EH Queen Blue Hive", new State(new QueenHive()))
        .Init("EH Queen Red Hive", new State(new QueenHive()))
        .Init("EH Queen Yellow Hive", new State(new QueenHive()))
        // a hive's shell, raining its colour down till she dies
        .Init("EH QBH Corpse", NestShell())
        .Init("EH QRH Corpse", NestShell())
        .Init("EH QYH Corpse", NestShell())
        // her Adolescent Beehemoths: armoured, hatching for 3.4 s, healing themselves as they're
        // hurt, guarding her and healing her (NestFights) and bursting when she dies
        .Init("EH QLB Yellow", NestBeehemoth(), new ItemLoot("EH Yellow Bee Armor", 0.01), new Threshold(0.01, new ItemLoot("Potion of Dexterity", 0.15)))
        .Init("EH QLB Red", NestBeehemoth(), new ItemLoot("EH Red Bee Armor", 0.01), new Threshold(0.01, new ItemLoot("Potion of Dexterity", 0.15)))
        .Init("EH QLB Blue", NestBeehemoth(), new ItemLoot("EH Blue Bee Armor", 0.01), new Threshold(0.01, new ItemLoot("Potion of Dexterity", 0.15)))
        #endregion

        #region The Beekeeper
        .Init("EH Beekeeper",
            new State(
                new ScaleHP2(20),
                new BeekeeperFight()
                ),
            new Threshold(0.01,
                new ItemLoot("Greater Potion of Dexterity", 1),
                new ItemLoot("Greater Potion of Defense", 0.5),
                new ItemLoot("Potion of Dexterity", 1),
                new ItemLoot("EH Royal Jelly", 0.5),
                new ItemLoot("EH Yellow Bee Armor", 0.02),
                new ItemLoot("EH Red Bee Armor", 0.02),
                new ItemLoot("EH Blue Bee Armor", 0.02),
                new TierLoot(12, ItemType.Weapon, 0.2),
                new TierLoot(12, ItemType.Armor, 0.2),
                new TierLoot(6, ItemType.Ability, 0.12),
                new TierLoot(6, ItemType.Ring, 0.12)
                )
            )
        // his flames burn (armour-breaking) whoever stands in them, then go out
        .Init("EH Beekeeper Flame",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                new Decay(10200)
                )
            )
        .Init("EH Beekeeper Flame Short",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                new Decay(5200)
                )
            )
        // his bullet spawner (phase 3): lava bombs east and west for 7 s
        .Init("EH Secret Bullet Spawner",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 1, fixedAngle: 0, coolDown: 1400),
                new Shoot(100, projectileIndex: 1, fixedAngle: 180, coolDown: 1400),
                new Decay(7000)
                )
            )
        // his Experimental Soldier Bees: untouchable, round him with turning spreads and rings
        .Init("EH SLBY", NestExperimental())
        .Init("EH SLBR", NestExperimental())
        .Init("EH SLBB", NestExperimental())
        // his Killer Bees heal him while they live (NestFights)
        .Init("EH Secret Fat Bees", NestSecretBee(), new ItemLoot("EH Royal Jelly", 0.01))
        .Init("EH Secret Red Fat Bees", NestSecretBee(), new ItemLoot("EH Royal Jelly", 0.01))
        .Init("EH Secret Blue Fat Bees", NestSecretBee(), new ItemLoot("EH Royal Jelly", 0.01))
        #endregion
        ;

        private static Threshold NestSoldierLoot(string colour) =>
            new Threshold(0.01,
                new ItemLoot("Potion of Dexterity", 0.3),
                new ItemLoot("EH Royal Jelly", 0.1),
                new ItemLoot($"Large {colour} Bee Cloth", 0.03),
                new ItemLoot($"Small {colour} Bee Cloth", 0.03),
                new ItemLoot($"EH {colour} Bee Armor", 0.004)
                );

        private static NestScatter NestHop() => new NestScatter(200, 200, 6, 1000);

        private static State NestKillerBee(int coolDown) =>
            new State(
                new Prioritize(new Follow(1.2, 12, 1), new Wander(0.6)),
                NestHop(),
                new Shoot(9, projectileIndex: 0, coolDown: coolDown)
                );

        private static State NestSecretBee() =>
            new State(
                new Prioritize(new Follow(1.2, 16, 1), new Wander(0.6)),
                new Shoot(10, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 1200)
                );

        private static State NestLarva() =>
            new State(
                new Prioritize(new Follow(1.52, 10, 0), new Wander(0.6)),
                new NestScatter(200, 500, 4, 1000),
                new Shoot(8, count: 5, shootAngle: 72, projectileIndex: 0, fixedAngle: 360, coolDown: 600),
                new State("young",
                    new Shoot(8, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 315, coolDown: 600, coolDownOffset: 800),
                    new TimedTransition(1600, "grown")
                    ),
                new State("grown")
                );

        private static State NestEgg() =>
            new State(
                new TransformOnDeath("EH Blue Maggots", 1, 3),
                new TransformOnDeath("EH Red Maggots", 1, 3),
                new TransformOnDeath("EH Yellow Maggots", 1, 3),
                new State("whole", new HpLessTransition(0.99999, "broken")),
                new State("broken", new Suicide())
                );

        private static State NestShell() =>
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new Shoot(100, count: 15, shootAngle: 24, projectileIndex: 0, fixedAngle: 90, coolDownOffset: 1200, coolDown: 600)
                );

        private static State NestBeehemoth() =>
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                new NestSelfHeal(7500, 0.75, 0.5, 0.25),
                new State("hatching",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3400, "fighting")
                    ),
                new State("fighting",
                    new Prioritize(new Orbit(3.4, 4, 20, "EH King Bee"), new Wander(0.4)),
                    new Shoot(14, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 2200),
                    new Shoot(14, count: 3, shootAngle: 10, projectileIndex: 1, coolDown: 2000, coolDownOffset: 1000)
                    )
                );

        private static State NestExperimental() =>
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                new Orbit(4, 3, 20, "EH Beekeeper"),
                new ShootTurning(16, 3, 120, 0, startAngle: 0, turn: -6, coolDown: 800),
                new ShootTurning(16, 3, 120, 0, startAngle: 60, turn: -6, coolDown: 800),
                new Shoot(16, count: 4, shootAngle: 90, projectileIndex: 1, coolDown: 2000),
                new Shoot(16, count: 6, shootAngle: 60, projectileIndex: 2, fixedAngle: 0, coolDown: 3000)
                );
    }
}
