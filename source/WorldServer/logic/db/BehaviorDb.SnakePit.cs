using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Stheno's shots, by projectile
        private const int SthenoDagger = 0;
        private const int SthenoEyes = 1;

        private _ SnakePit = () => SnakePitBehaviours(Behav(), false);
        private _ ElderSnakePit = () => SnakePitBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor SnakePitBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("Stheno the Snake Queen"),
                new State(
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Snake Pit Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    new ScaleHP2(20),
                    // Exalted Sanctum's fight (AGPL-3.0): she wakes when a player comes, then in
                    // turn: daggers fanned at you with bombs lobbed on you; a rest, untouchable,
                    // tossing out her swarm; bombs in a diamond and a square round her; another
                    // rest; a turning ring of eyes with bombs; a rest; and round again.
                    new State("Waiting Player",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(13, "wake")
                        ),
                    new State("fight",
                        new Prioritize(
                            new StayCloseToSpawn(EsWalk(0.35), 1),
                            new Wander(EsWalk(0.35))
                            ),
                        new State("wake",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Taunt("Tssss..."),
                            new TimedTransition(3050, "phase 1")
                            ),
                        new State("phase 1",
                            new Shoot(15, 2, 80, SthenoDagger, coolDown: Cd(615)),
                            new Shoot(15, 4, 90, SthenoDagger, coolDown: Cd(615)),
                            new Grenade(2.7, 100, 15, coolDown: Cd(1010)),
                            new TimedTransition(10000, "rest 1")
                            ),
                        new State("rest 1",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TossObject(N("Stheno Swarm"), 3, coolDown: 700),
                            new TimedTransition(2100, "phase 2")
                            ),
                        new State("phase 2",
                            new State("diamond",
                                new Grenade(2.7, 100, 4, 0, 100000),
                                new Grenade(2.7, 100, 4, 90, 100000),
                                new Grenade(2.7, 100, 4, 180, 100000),
                                new Grenade(2.7, 100, 4, 270, 100000),
                                new Grenade(2.7, 100, 8, 45, 100000),
                                new Grenade(2.7, 100, 8, 135, 100000),
                                new Grenade(2.7, 100, 8, 225, 100000),
                                new Grenade(2.7, 100, 8, 315, 100000),
                                new TimedTransition(1400, "square")
                                ),
                            new State("square",
                                new Grenade(2.7, 100, 5.7, 45, 100000),
                                new Grenade(2.7, 100, 5.7, 135, 100000),
                                new Grenade(2.7, 100, 5.7, 225, 100000),
                                new Grenade(2.7, 100, 5.7, 315, 100000),
                                new Grenade(2.7, 100, 8, 0, 100000),
                                new Grenade(2.7, 100, 8, 90, 100000),
                                new Grenade(2.7, 100, 8, 180, 100000),
                                new Grenade(2.7, 100, 8, 270, 100000),
                                new TimedTransition(1400, "diamond")
                                ),
                            new TimedTransition(9800, "rest 2")
                            ),
                        new State("rest 2",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TossObject(N("Stheno Swarm"), 3, coolDown: 700),
                            new TimedTransition(2100, "phase 3")
                            ),
                        new State("phase 3",
                            new ShootTurning(15, 6, 60, SthenoEyes, startAngle: 0, turn: 12, coolDown: Cd(200)),
                            new Grenade(2.7, 100, 15, coolDown: Cd(1500)),
                            new TimedTransition(10000, "rest 3")
                            ),
                        new State("rest 3",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TossObject(N("Stheno Swarm"), 3, coolDown: 700),
                            new TimedTransition(2100, "phase 1")
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Stheno Generator", elder ? 0.02 : 0.01),
                    new ItemLoot("Great Coil Snake Generator", elder ? 0.015 : 0.01),
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Snake Pit Key", 0.1),
                    new ItemLoot("Wand of the Bulwark", 0.005),
                    new ItemLoot("Snake Skin Armor", 0.1),
                    new ItemLoot("Snake Skin Shield", 0.1),
                    new ItemLoot("Snake Eye Ring", 0.1),
                    new TierLoot(10, ItemType.Weapon, 0.07),
                    new TierLoot(9, ItemType.Armor, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(11, ItemType.Armor, 0.07)
                    ), Elder("Stheno the Snake Queen"),
                ElderLoot(0.01, new ItemLoot("Elder Snake Pit Key", 0.1)))
            .Init(E("Stheno Swarm"),
                new State(
                    new State("Protect",
                        new Prioritize(
                            new Protect(0.3, N("Stheno the Snake Queen")),
                            new Wander(0.3)
                            ),
                        new Shoot(10, coolDown: new Cooldown(750, 250))
                        ),
                    new State("Despawn",
                        new Suicide()
                        )
                    ), Elder("Stheno Swarm"))
            .Init(E("Stheno Pet"),
                new State(
                    new State("Protect",
                        new Shoot(25, coolDown: Cd(1000)),
                        new State("Protect",
                            new EntityNotExistsTransition(N("Stheno the Snake Queen"), 100, "Wander")
                            ),
                        new State("Wander",
                            new Prioritize(
                                new Wander(0.3)
                                )
                            )
                        )
                    ), Elder("Stheno Pet"))
            .Init(E("Pit Snake"),
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(1),
                        new Wander(0.3)
                        ),
                    new Shoot(20, coolDown: Cd(1000))
                    ), Elder("Pit Snake"))
            .Init(E("Pit Viper"),
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(1),
                        new Wander(0.3)
                        ),
                    new Shoot(20, coolDown: Cd(1000))
                    ), new ItemLoot("Crystal Bone Ring", 0.01), Elder("Pit Viper"))
            .Init(E("Yellow Python"),
                new State(
                    new Prioritize(
                        new Follow(1, 10, 1),
                        new StayCloseToSpawn(1),
                        new Wander(0.3)
                        ),
                    new Shoot(20, coolDown: Cd(1000))
                    ),
                new ItemLoot("Snake Oil", 0.1),
                new ItemLoot("Ring of Speed", 0.1),
                new ItemLoot("Ring of Vitality", 0.1), Elder("Yellow Python"))
            .Init(E("Brown Python"),
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(1),
                        new Wander(0.3)
                        ),
                    new Shoot(20, coolDown: Cd(1000))
                    ),
                new ItemLoot("Snake Oil", 0.1),
                new ItemLoot("Leather Armor", 0.1),
                new ItemLoot("Ring of Wisdom", 0.1), Elder("Brown Python"))
            .Init(E("Fire Python"),
                new State(
                    new Prioritize(
                        new Follow(1, 10, 1, coolDown: Cd(2000)),
                        new Wander(0.3)
                        ),
                    new Shoot(15, count: 3, shootAngle: 5, coolDown: Cd(1000))
                    ),
                new ItemLoot("Snake Oil", 0.1),
                new ItemLoot("Fire Bow", 0.1),
                new ItemLoot("Fire Nova Spell", 0.1), Elder("Fire Python"))
            .Init(E("Greater Pit Snake"),
                new State(
                    new Prioritize(
                        new Follow(1, 10, 5),
                        new Wander(0.3)
                        ),
                    new Shoot(15, count: 3, shootAngle: 5, coolDown: Cd(1000))
                    ),
                new ItemLoot("Snake Oil", 0.1),
                new ItemLoot("Glass Sword", 0.1),
                new ItemLoot("Avenger Staff", 0.1),
                new ItemLoot("Wand of Dark Magic", 0.1), Elder("Greater Pit Snake"))
            .Init(E("Greater Pit Viper"),
                new State(
                    new Prioritize(
                        new Follow(1, 10, 5),
                        new Wander(0.3)
                        ),
                    new Shoot(15, coolDown: Cd(300))
                    ),
                new ItemLoot("Snake Oil", 0.1),
                new Threshold(0.1,
                    new ItemLoot("Ring of Greater Attack", 0.1),
                    new ItemLoot("Ring of Greater Health", 0.1)
                    ), Elder("Greater Pit Viper"))
            .Init(E("Snakepit Guard"),
                new State(
                    new ChangeSize(100, 100),
                    new Shoot(25, count: 3, shootAngle: 25, projectileIndex: 0, coolDown: new Cooldown(1000, 200)),
                    new Shoot(10, count: 6, projectileIndex: 1, coolDown: Cd(1000)),
                    new State("Phase 1",
                        new Prioritize(
                            new StayCloseToSpawn(0.2, 4),
                            new Wander(0.2)
                            ),
                        new HpLessTransition(0.6, "Phase 2")
                        ),
                    new State("Phase 2",
                        new Prioritize(
                            new Follow(0.2, acquireRange: 10, range: 3),
                            new Wander(0.2)
                            ),
                        new Shoot(15, count: 3, projectileIndex: 2, coolDown: Cd(2000))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 1)
                    ),
                new Threshold(0.03,
                    new ItemLoot("Wand of the Bulwark", 0.01),
                    new ItemLoot("Snake Skin Armor", 0.1),
                    new ItemLoot("Snake Skin Shield", 0.1),
                    new ItemLoot("Snake Eye Ring", 0.1),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Armor, 0.3),
                    new TierLoot(9, ItemType.Armor, 0.2),
                    new TierLoot(10, ItemType.Armor, 0.1)
                    ), Elder("Snakepit Guard"))
            .Init(E("Snakepit Dart Thrower"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("Idle"),
                    new State("Protect the Guard",
                        // bleeding darts east and west across the room while the Guard fights
                        new Shoot(20, count: 2, shootAngle: 180, fixedAngle: 90, coolDown: new Cooldown(3000, 1500)),
                        new EntityNotExistsTransition(N("Snakepit Guard"), 40, "Idle")
                        )
                    ), Elder("Snakepit Dart Thrower"))
            .Init(E("Snakepit Button"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("Idle",
                        new PlayerWithinTransition(0.5, "Order")
                        ),
                    new State("Order",
                        new Order(15, N("Snakepit Guard Spawner"), "Spawn the Guard"),
                        new SetAltTexture(1),
                        new TimedTransition(0, "I am out")
                        ),
                    new State("I am out")
                    ), Elder("Snakepit Button"))
            .Init(E("Snakepit Guard Spawner"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("Idle"),
                    new State("Spawn the Guard",
                        new Spawn(N("Snakepit Guard"), maxChildren: 1, initialSpawn: 1),
                        new TimedTransition(500, "Wake the Darts")
                        ),
                    // once the Guard stands, or the darts see none and go back to sleep
                    new State("Wake the Darts",
                        new Order(15, N("Snakepit Dart Thrower"), "Protect the Guard"),
                        new TimedTransition(0, "Idle")
                        )
                    ), Elder("Snakepit Guard Spawner"))
            .Init(E("Snake Grate"),
                new State(
                    new State("Idle",
                        new EntityNotExistsTransition(N("Pit Snake"), 5, "Spawn Pit Snake"),
                        new EntityNotExistsTransition(N("Pit Viper"), 5, "Spawn Pit Viper")
                        ),
                    new State("Spawn Pit Snake",
                        new Spawn(N("Pit Snake"), 1, 1),
                        new TimedTransition(2000, "Idle")
                        ),
                    new State("Spawn Pit Viper",
                        new Spawn(N("Pit Viper"), 1, 1),
                        new TimedTransition(2000, "Idle")
                        )
                    ), Elder("Snake Grate"));
        }
    }
}
