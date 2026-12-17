using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Woodland Labyrinth, fought as Exalted Sanctum fights it (its
    // logic/db/BehaviorDb.WoodlandLabyrinth.cs, AGPL-3.0, as this repository), with our loot. Its
    // speeds are tiles a second (W, BehaviorDb.MagicWoods.cs). The Epic Larva dies into the Mammoth
    // Megamoth, and that into the Murderous Megamoth, whose death ends it (WoodlandNextForm); the
    // Swarm Tree waits in the treasure room. What they do is in WoodlandFights.cs.
    partial class BehaviorDb
    {
        // a cooldown longer than the state: one volley
        private const int Once = 100000;

        private _ Woodland = () => Behav()
            .Init("Woodland Paralyze Turret",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("burst",
                        new ShootTurning(30, 4, 90, 0, startAngle: 315, turn: 45, coolDown: 200),
                        new TimedTransition(800, "rest")
                        ),
                    new State("rest", new TimedTransition(3200, "burst"))
                    )
            )
            .Init("Woodland Silence Turret",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("burst",
                        new Shoot(30, 4, 8, coolDown: 200),
                        new Shoot(30, 4, 8, angleOffset: 120, coolDown: 200),
                        new Shoot(30, 4, 8, angleOffset: 240, coolDown: 200),
                        new TimedTransition(1200, "rest")
                        ),
                    new State("rest", new TimedTransition(3600, "burst"))
                    )
            )
            .Init("Woodland Weakness Turret",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("burst",
                        new ShootTurning(30, 2, 180, 0, startAngle: 195, turn: 16, coolDown: 200),
                        new ShootTurning(30, 2, 180, 0, startAngle: 345, turn: -16, coolDown: 200),
                        new TimedTransition(1200, "rest")
                        ),
                    new State("rest", new TimedTransition(3100, "burst"))
                    )
            )
            .Init("Woodland Goblin",
                new State(
                    new Prioritize(new Follow(W(2.83), 12, 1), new Wander(W(1.5))),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 2000),
                    new Shoot(12, 1, projectileIndex: 1, coolDownOffset: 200, coolDown: 2000),
                    new Shoot(12, 1, projectileIndex: 2, coolDownOffset: 400, coolDown: 2000)
                    )
            )
            .Init("Woodland Goblin Mage",
                new State(
                    new Prioritize(new StayBack(W(2.46), 5), new Follow(W(2.46), 12, 6), new Wander(W(1.5))),
                    new Shoot(10, 2, 9, coolDown: 800)
                    )
            )
            .Init("Wooland Armor Squirrel",
                new State(
                    new Prioritize(new Charge(8.1, 8, 2000), new Follow(W(4.21), 10, 2), new Wander(W(2))),
                    new Shoot(8, 3, 30, 0, coolDown: 1200),
                    new Shoot(8, 1, projectileIndex: 1, coolDownOffset: 600, coolDown: 1400)
                    )
            )
            .Init("Woodland Ultimate Squirrel",
                new State(
                    new Prioritize(new Follow(W(2.12), 10, 3), new Wander(W(1.2))),
                    new Shoot(9, 1, coolDown: 800),
                    new Shoot(9, 2, 25, coolDownOffset: 400, coolDown: 2000)
                    )
            )
            .Init("Woodland Butterfly", new State(new Wander(W(4))))
            // in a room it heals the others; by the Mammoth or the Murderous Megamoth it circles them,
            // and dying under the latter comes back a Guardian
            .Init("Woodland Mini Megamoth",
                new State(
                    new EvolveOnDeath("Woodland Guardian Megamoth", "Murderous Megamoth"),
                    new Shoot(8, 1, coolDown: 800),
                    new State("room",
                        new Prioritize(new StayBack(W(3.17), 3), new Follow(W(3.17), 10, 5), new Wander(W(2))),
                        new HealOthers(6, 500, 4000),
                        new EntityExistsTransition("Epic Mama Megamoth", 20, "attend"),
                        new EntityExistsTransition("Murderous Megamoth", 20, "attend")
                        ),
                    new State("attend",
                        new Prioritize(new Orbit(3.17, 4, 20, "Epic Mama Megamoth", 0.5, 1, alsoTarget: "Murderous Megamoth"), new Wander(W(2)))
                        )
                    ),
                new Threshold(0.5,
                    new ItemLoot("Magic Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)
                    )
            )
            .Init("Woodland Guardian Megamoth",
                new State(
                    new Prioritize(new Orbit(2.88, 4, 20, "Murderous Megamoth", 0.5, 1), new Follow(W(2.88), 10, 4), new Wander(W(2))),
                    new Shoot(10, 1, coolDown: 800)
                    )
            )
            .Init("Mini Larva",
                new State(
                    new EvolveOnDeath("Woodland Mini Megamoth", "Epic Mama Megamoth", "Murderous Megamoth"),
                    new Prioritize(new Follow(W(3.51), 12, 2), new Wander(W(2))),
                    new Shoot(8, 4, 75, 0, coolDown: 800),
                    new Shoot(8, 8, 45, 1, fixedAngle: 270, coolDownOffset: 400, coolDown: 800)
                    ),
                new Threshold(0.5,
                    new ItemLoot("Health Potion", 0.01),
                    new ItemLoot("Magic Potion", 0.01)
                    )
            )

            .Init("Epic Larva",
                new State(
                    new ScaleHP2(20),
                    new WoodlandNextForm("Epic Mama Megamoth"),
                    new State("asleep",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(9, "wake")
                        ),
                    new State("wake",
                        new SpawnAt("Mini Larva", -2, 1),
                        new SpawnAt("Mini Larva", 0, -1.5),
                        new SpawnAt("Mini Larva", -2, -1.3),
                        new SpawnAt("Mini Larva", -0.4, -1.2),
                        new TimedTransition(200, "attack")
                        ),
                    new State("attack",
                        new Prioritize(new Follow(W(2.7), 25, 1), new Wander(W(1))),
                        new HpLessTransition(1.0 / 3, "puke"),
                        new State("radial",
                            new Shoot(12, 6, 60, 1, coolDown: Once),
                            new Shoot(12, 4, 90, 1, angleOffset: -20, coolDownOffset: 1200, coolDown: Once),
                            new Shoot(12, 4, 90, 1, coolDownOffset: 1200, coolDown: Once),
                            new Shoot(12, 4, 90, 1, angleOffset: 20, coolDownOffset: 1200, coolDown: Once),
                            new TimedTransition(2000, "spiral")
                            ),
                        new State("spiral",
                            new ShootTurning(20, 3, 120, 2, startAngle: 140, turn: -10, coolDown: 200),
                            new Shoot(12, 3, 30, 1, coolDownOffset: 600, coolDown: 1200),
                            new TimedTransition(6000, "radial")
                            )
                        ),
                    new State("puke",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Flash(0xEBF725, 0.2, 10),
                        new ReturnToSpawn(W(4), 0.2),
                        new TimedTransition(1400, "throw")
                        ),
                    new State("throw",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new LarvaPuke(),
                        new TimedTransition(3200, "after")
                        ),
                    new State("after",
                        new Prioritize(new Follow(W(2.7), 25, 1), new Wander(W(1))),
                        new State("radial2",
                            new Shoot(12, 6, 60, 1, coolDown: Once),
                            new Shoot(12, 4, 90, 1, angleOffset: -20, coolDownOffset: 1200, coolDown: Once),
                            new Shoot(12, 4, 90, 1, coolDownOffset: 1200, coolDown: Once),
                            new Shoot(12, 4, 90, 1, angleOffset: 20, coolDownOffset: 1200, coolDown: Once),
                            new TimedTransition(2000, "spiral2")
                            ),
                        new State("spiral2",
                            new ShootTurning(20, 3, 120, 2, startAngle: 140, turn: -10, coolDown: 200),
                            new Shoot(12, 3, 30, 1, coolDownOffset: 600, coolDown: 1200),
                            new TimedTransition(6000, "radial2")
                            )
                        )
                    )
            )
            .Init("Epic Mama Megamoth",
                new State(
                    new ScaleHP2(20),
                    new WoodlandNextForm("Murderous Megamoth"),
                    new State("rising",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Flash(0xF7253D, 0.2, 15),
                        new ReturnToSpawn(W(4), 0.2),
                        new TimedTransition(3000, "fight")
                        ),
                    new State("fight",
                        new KeepChildren("Mini Larva", 5, 12, 10000),
                        new HpLessTransition(0.5, "special"),
                        new State("corners",
                            new SpawnCorners(W(2.9), 9),
                            new Shoot(20, 1, projectileIndex: 1, fixedAngle: 270, coolDown: 400),
                            new Shoot(14, 2, 0, 2, coolDownOffset: 3000, coolDown: Once),
                            new Shoot(14, 2, 0, 3, coolDownOffset: 3200, coolDown: Once),
                            new Shoot(14, 2, 0, 4, coolDownOffset: 3400, coolDown: Once),
                            new Shoot(14, 2, 0, 5, coolDownOffset: 3600, coolDown: Once),
                            new Shoot(14, 2, 0, 6, coolDownOffset: 3800, coolDown: Once),
                            new Shoot(14, 2, 0, 7, coolDownOffset: 4000, coolDown: Once),
                            new Shoot(14, 2, 0, 2, coolDownOffset: 4400, coolDown: Once),
                            new Shoot(14, 2, 0, 3, coolDownOffset: 4600, coolDown: Once),
                            new Shoot(14, 2, 0, 4, coolDownOffset: 4800, coolDown: Once),
                            new Shoot(14, 2, 0, 5, coolDownOffset: 5000, coolDown: Once),
                            new Shoot(14, 2, 0, 6, coolDownOffset: 5200, coolDown: Once),
                            new Shoot(14, 2, 0, 7, coolDownOffset: 5400, coolDown: Once),
                            new TimedTransition(6000, "circle")
                            ),
                        new State("circle",
                            new CircleSpawn(W(2.9), 8),
                            new ShootTurning(20, 3, 15, 0, startAngle: 51, turn: -8, coolDown: 400),
                            new ShootTurning(20, 3, 15, 0, startAngle: 227, turn: -8, coolDown: 400),
                            new TimedTransition(6000, "corners")
                            )
                        ),
                    new State("special",
                        new Flash(0xF7253D, 0.2, 8),
                        new ReturnToSpawn(W(4), 0.2),
                        new TimedTransition(2000, "fans")
                        ),
                    new State("fans",
                        new MammothFans(),
                        new TimedTransition(7200, "after")
                        ),
                    new State("after",
                        new KeepChildren("Mini Larva", 5, 12, 10000),
                        new State("circle2",
                            new CircleSpawn(W(2.9), 8),
                            new ShootTurning(20, 3, 15, 0, startAngle: 51, turn: -8, coolDown: 400),
                            new ShootTurning(20, 3, 15, 0, startAngle: 227, turn: -8, coolDown: 400),
                            new TimedTransition(6000, "corners2")
                            ),
                        new State("corners2",
                            new SpawnCorners(W(2.9), 9),
                            new Shoot(20, 1, projectileIndex: 1, fixedAngle: 270, coolDown: 400),
                            new Shoot(14, 2, 0, 2, coolDownOffset: 3000, coolDown: Once),
                            new Shoot(14, 2, 0, 3, coolDownOffset: 3200, coolDown: Once),
                            new Shoot(14, 2, 0, 4, coolDownOffset: 3400, coolDown: Once),
                            new Shoot(14, 2, 0, 5, coolDownOffset: 3600, coolDown: Once),
                            new Shoot(14, 2, 0, 6, coolDownOffset: 3800, coolDown: Once),
                            new Shoot(14, 2, 0, 7, coolDownOffset: 4000, coolDown: Once),
                            new TimedTransition(6000, "circle2")
                            )
                        )
                    )
            )
            .Init("Murderous Megamoth",
                new State(
                    new ScaleHP(10000, 0, true, 15, 1),
                    new WoodlandClear(),
                    new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                    new State("rising",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Flash(0xF7253D, 0.2, 15),
                        new ReturnToSpawn(W(4), 0.2),
                        new TimedTransition(3000, "fight")
                        ),
                    new State("fight",
                        new KeepChildren("Mini Larva", 7, 12, 6000),
                        new HpRandomLessTransition(0.2, 0.65, "special"),
                        new State("lunges",
                            new Prioritize(
                                new Charge(10, 12, 1000),
                                new Wander(W(0.7))
                                ),
                            new ShootTurning(20, 3, 8, 5, startAngle: 0, turn: 45, coolDown: 1000),
                            new ShootTurning(20, 3, 8, 5, startAngle: 90, turn: 45, coolDown: 1000),
                            new ShootTurning(20, 3, 8, 5, startAngle: 180, turn: 45, coolDown: 1000),
                            new ShootTurning(20, 3, 8, 5, startAngle: 270, turn: 45, coolDown: 1000),
                            new Shoot(20, 1, projectileIndex: 4, coolDown: 1400),
                            new TimedTransition(6000, "circle")
                            ),
                        new State("circle",
                            new CircleSpawn(W(3), 8),
                            new Shoot(20, 3, 15, 0, coolDown: 1000),
                            new ShootTurning(20, 2, 180, 2, startAngle: 90, coolDown: 200),
                            new ShootTurning(20, 2, 180, 3, startAngle: 90, coolDownOffset: 100, coolDown: 200),
                            new TimedTransition(6000, "lunges")
                            )
                        ),
                    new State("special",
                        new Flash(0xF7253D, 0.2, 8),
                        new ReturnToSpawn(W(10), 0.2),
                        new TimedTransition(1800, "leaves")
                        ),
                    new State("leaves",
                        new CircleSpawn(W(5.8), 5, false),
                        new Shoot(20, 6, 60, 1, coolDown: 600),
                        new TimedTransition(8000, "after")
                        ),
                    new State("after",
                        new KeepChildren("Mini Larva", 7, 12, 6000),
                        new Prioritize(
                            new Charge(10, 12, 1000),
                            new Wander(W(0.7))
                            ),
                        new ShootTurning(20, 3, 8, 5, startAngle: 0, turn: 45, coolDown: 1000),
                        new ShootTurning(20, 3, 8, 5, startAngle: 90, turn: 45, coolDown: 1000),
                        new ShootTurning(20, 3, 8, 5, startAngle: 180, turn: 45, coolDown: 1000),
                        new ShootTurning(20, 3, 8, 5, startAngle: 270, turn: 45, coolDown: 1000),
                        new Shoot(20, 1, projectileIndex: 4, coolDown: 1400)
                        )
                    ),
                new Threshold(0.01,
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.07),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.07),
                    new TierLoot(5, ItemType.Ability, 0.07),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(5, ItemType.Ring, 0.07),
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Life", 1),
                    new ItemLoot("Leaf Bow", 0.01),
                    new ItemLoot("Woodland Labyrinth Key", 0.01, 0, 0.03)
                    ),
                new ItemLoot("Lil' Megamoth Generator", 0.01)
            )
            // in the treasure room, harmless until struck
            .Init("Woodland Swarm Tree",
                new State(
                    new ScaleHP2(20),
                    new TransformOnDeath("Woodland Mini Megamoth", 6, 6),
                    new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                    new State("dormant", new HpLessTransition(0.99999, "fight")),
                    new State("fight",
                        new SwarmBombs(20),
                        new SwarmStars(),
                        new Shoot(3, 8, 45, 3, coolDown: 1000)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Speed Sprout", 0.3),
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Life", 0.2),
                    new ItemLoot("Leaf Bow", 0.01)
                    )
            );
    }
}
