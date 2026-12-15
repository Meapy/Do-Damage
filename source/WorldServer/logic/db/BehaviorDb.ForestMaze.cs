using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Forest Maze as Exalted Sanctum fights it (AGPL-3.0, as this repository; its
    // BehaviorDb.ForestMaze.cs). Mama Megamoth wakes when a player is near, trails stunning dust
    // and charges with her Mini Megamoths about her; at half health she turns invulnerable, calls
    // six more and waits on them; with them dead she lets out a ring of dust and then fights to
    // the end with turning shotguns. The minis heal the others. Our loot.
    partial class BehaviorDb
    {
        // Mama Megamoth's shots, by projectile
        private const int MothDustTrail = 0;
        private const int MothDustNova = 1;
        private const int MothShotgun = 2;

        private _ ForestMaze = () => Behav()
            .Init("Mama Megamoth",
                new State(
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new State("idle",
                        new PlayerWithinTransition(27, "fight")
                        ),
                    new State("fight",
                        new ShootRandomDirection(8, MothDustTrail, 200, 27),
                        new State("charge",
                            new KeepChildren("Mini Megamoth", 6, 12, 4600),
                            new Prioritize(
                                new Charge(EsTps(0.95), 10, 1000),
                                new StayCloseToSpawn(EsWalk(0.12), 7),
                                new Wander(EsWalk(0.12))
                                ),
                            new HpLessTransition(0.5, "heal")
                            ),
                        new State("heal",
                            new Flash(0xff4040ff, 0.4, 3),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new SpawnAt("Mini Megamoth", 0, 0),
                            new SpawnAt("Mini Megamoth", 0.3, 0),
                            new SpawnAt("Mini Megamoth", -0.3, 0),
                            new SpawnAt("Mini Megamoth", 0, 0.3),
                            new SpawnAt("Mini Megamoth", 0, -0.3),
                            new SpawnAt("Mini Megamoth", 0.3, 0.3),
                            new Prioritize(
                                new ReturnToSpawn(EsWalk(0.35)),
                                new Wander(EsWalk(0.35))
                                ),
                            new EntitiesNotExistsTransition(12, "nova", "Mini Megamoth")
                            ),
                        new State("nova",
                            new Flash(0xffff0000, 0.3, 3),
                            new Shoot(30, count: 60, shootAngle: 6, projectileIndex: MothDustNova, fixedAngle: 180, coolDown: 100000),
                            new TimedTransition(1000, "shotguns")
                            ),
                        new State("shotguns",
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: -16, turn: 45, coolDown: 1005),
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: -8, turn: 45, coolDown: 1005),
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: 0, turn: 45, coolDown: 1005),
                            new Prioritize(
                                new Charge(EsTps(0.95), 10, 3000),
                                new Follow(EsWalk(0.45), 20, 1),
                                new Wander(EsWalk(0.12))
                                )
                            )
                        )
                    ),
                new Threshold(0.03,
                    new ItemLoot("Scootaloo Generator", 0.01),
                    new ItemLoot("Forest Maze Key", 0.01)
                    )
            )
            .Init("Mini Megamoth",
                new State(
                    new State("roam",
                        new Prioritize(
                            new StayBack(EsWalk(0.43), 3),
                            new Follow(EsWalk(0.43), 9, 5),
                            new Wander(EsWalk(0.43))
                            ),
                        new Shoot(7, coolDown: 402),
                        new HealOthers(6, 10, 1000),
                        new EntityExistsTransition("Mama Megamoth", 12, "attend")
                        ),
                    new State("attend",
                        new ChooseRandom(
                            new Orbit(EsTps(0.9), 3, 14, "Mama Megamoth", 1.1, 1),
                            new Follow(EsWalk(0.9), 14, 1)
                            ),
                        new Shoot(7, coolDown: 402),
                        new HealOthers(6, 10, 1000),
                        new EntityNotExistsTransition("Mama Megamoth", 14, "roam")
                        )
                    )
            )
            .Init("Forest Goblin",
                new State(
                    new State("wander",
                        new Prioritize(
                            new Follow(EsWalk(0.37), 9, 3),
                            new Wander(EsWalk(0.37))
                            ),
                        new Shoot(8, coolDown: 801),
                        new TimedTransition(5000, "rush", true)
                        ),
                    new State("rush",
                        new Charge(EsTps(2.4), 10, 1200),
                        new Shoot(8, coolDown: 203),
                        new TimedTransition(1200, "wander")
                        )
                    )
            )
            .Init("Forest Goblin Mage",
                new State(
                    new Prioritize(
                        new StayBack(EsWalk(0.31), 4),
                        new Follow(EsWalk(0.31), 10, 6),
                        new Wander(EsWalk(0.31))
                        ),
                    new Shoot(9, count: 2, shootAngle: 9, coolDown: 804)
                    )
            )
            .Init("Armored Squirrel",
                new State(
                    new Prioritize(
                        new Follow(EsWalk(0.25), 9, 2),
                        new Wander(EsWalk(0.25))
                        ),
                    new Shoot(5, count: 2, shootAngle: 15, coolDown: 1050)
                    ),
                new ItemLoot("Squirrel Generator", 0.005)
            )
            .Init("Ultimate Squirrel",
                new State(
                    new Prioritize(
                        new Follow(EsWalk(0.24), 9, 3),
                        new Wander(EsWalk(0.24))
                        ),
                    new Shoot(7, coolDown: 804),
                    new Shoot(7, count: 2, shootAngle: 25, coolDown: 2009)
                    )
            );
    }
}
