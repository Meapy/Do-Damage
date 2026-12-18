using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Belladonna's Garden: the original's fight, stage by stage (the moves are BelladonnaFights.cs's,
        // the grove tools/build_garden.py's). She sleeps as a bud until she's hurt. No stage can be
        // skipped (KeepHealth); the two in which she can't be hurt end with her seeds and her buds.
        private _ Belladonna = () => Behav()
            .Init("vlntns Botany Bella",
                new State(
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new ScaleHP2(20),
                    new GardenWilts(),
                    new State("Asleep",
                        new KeepHealth(0.97),
                        new SetAltTexture(1),
                        new HpLessTransition(0.98, "Waking")
                        ),
                    new State("Waking",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Unfurl(3200, true, 1, 2, 3, 4, 4, 0),
                        new Flash(0xFF7FB0, 0.4, 7),
                        new Taunt("You dare terrorize my beautiful home!? Begone, insects!"),
                        new TimedTransition(3600, "Spinning")
                        ),

                    // 1: spinning behind spears and leaves, then still, with slow rings to walk through
                    new State("Thorns",
                        new KeepHealth(0.85),
                        new HpLessTransition(0.85, "Feeding"),
                        new State("Spinning",
                            new Twirl(1.5, 1400),
                            new Shoot(22, 4, 90, 0, fixedAngle: 0, rotateAngle: 17, coolDown: 420, coolDownOffset: 500),
                            new Shoot(22, 3, 14, 3, coolDown: 1700, coolDownOffset: 900),
                            new TimedTransition(6000, "Leaves and Petals")
                            ),
                        new State("Leaves and Petals",
                            new ReturnToSpawn(1.5),
                            new Shoot(22, 12, 30, 3, fixedAngle: 0, rotateAngle: 11, coolDown: 1800, coolDownOffset: 600),
                            new Shoot(22, 12, 30, 2, fixedAngle: 15, rotateAngle: 11, coolDown: 1800, coolDownOffset: 1500),
                            new TimedTransition(5600, "Spinning Again")
                            ),
                        new State("Spinning Again",
                            new Twirl(1.5, 1400),
                            new Shoot(22, 4, 90, 0, fixedAngle: 45, rotateAngle: -17, coolDown: 420, coolDownOffset: 300),
                            new Shoot(22, 3, 14, 3, coolDown: 1700, coolDownOffset: 900),
                            new TimedTransition(6000, "Berries")
                            ),
                        new State("Berries",
                            new ReturnToSpawn(1.5),
                            new Shoot(22, 16, 22.5, 1, fixedAngle: 0, rotateAngle: 11.25, coolDown: 1500, coolDownOffset: 600),
                            new TimedTransition(5600, "Spinning")
                            )
                        ),

                    // 2 and 3: her seeds' ring, first round her while she can be hurt, then the other way about
                    new State("Children",
                        new SeedRing(8, 12),
                        new ReturnToSpawn(1.5),
                        new State("Feeding",
                            new KeepHealth(0.7),
                            new Taunt("You will be as food to my children!"),
                            new BombPattern(6, new[] { 4.4 }, 1.8, 120, Garden.Berry, coolDown: 3000, turn: 30, coolDownOffset: 4200, maxRange: 24),
                            new HpLessTransition(0.7, "Young")
                            ),
                        new State("Young",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Taunt("Be consumed by my young!"),
                            new SeedsOpen(),
                            // four walls of spears: whoever is inside has a quarter of the ring
                            new Shoot(24, 4, 90, 0, fixedAngle: 45, coolDown: 260, coolDownOffset: 2000),
                            new BombPattern(4, new[] { 2.6, 5.2 }, 1.6, 120, Garden.Berry, coolDown: 2600, turn: 45, coolDownOffset: 3000, maxRange: 24),
                            new GuestsGone(4500, "Four Ways", Garden.Seed)
                            )
                        ),

                    // 4 and 5: flowers all over the garden, and her shots in turn; then she walks it
                    new State("Garden",
                        new GrowFlowers(9, 22, 8500),
                        new State("In Bloom",
                            new KeepHealth(0.52),
                            new HpLessTransition(0.52, "Walk"),
                            new State("Four Ways",
                                new Taunt("Roots, flowers, vines, destroy these villains!"),
                                new Shoot(24, 4, 90, 0, fixedAngle: -4, rotateAngle: 30, coolDown: 600, coolDownOffset: 500),
                                new Shoot(24, 4, 90, 0, fixedAngle: 4, rotateAngle: 30, coolDown: 600, coolDownOffset: 500),
                                new TimedTransition(3600, "Berry Spread")
                                ),
                            new State("Berry Spread",
                                new Shoot(24, 4, 90, 1, fixedAngle: 0, rotateAngle: 45, coolDown: 1200, coolDownOffset: 400),
                                new Shoot(24, 4, 90, 1, fixedAngle: 14, rotateAngle: 45, coolDown: 1200, coolDownOffset: 400),
                                new Shoot(24, 4, 90, 1, fixedAngle: -14, rotateAngle: 45, coolDown: 1200, coolDownOffset: 400),
                                new TimedTransition(3400, "Spear Fan")
                                ),
                            new State("Spear Fan",
                                new Shoot(24, 9, 13, 0, coolDown: 1500, coolDownOffset: 500),
                                new TimedTransition(3300, "Leaf Spread")
                                ),
                            new State("Leaf Spread",
                                new Shoot(24, 4, 90, 3, fixedAngle: 0, rotateAngle: 25, coolDown: 1000, coolDownOffset: 400),
                                new Shoot(24, 4, 90, 3, fixedAngle: 12, rotateAngle: 25, coolDown: 1000, coolDownOffset: 400),
                                new Shoot(24, 4, 90, 3, fixedAngle: -12, rotateAngle: 25, coolDown: 1000, coolDownOffset: 400),
                                new TimedTransition(3400, "Berry Fan")
                                ),
                            new State("Berry Fan",
                                new Shoot(24, 11, 12, 1, coolDown: 1700, coolDownOffset: 400),
                                new TimedTransition(3400, "More Ways")
                                ),
                            // (the first again, without its words)
                            new State("More Ways",
                                new Shoot(24, 4, 90, 0, fixedAngle: 41, rotateAngle: -30, coolDown: 600, coolDownOffset: 500),
                                new Shoot(24, 4, 90, 0, fixedAngle: 49, rotateAngle: -30, coolDown: 600, coolDownOffset: 500),
                                new TimedTransition(3600, "Berry Spread")
                                )
                            ),
                        new State("Walking",
                            new KeepHealth(0.36),
                            new HpLessTransition(0.36, "Locusts"),
                            new RoamGarden(2.6, 9),
                            new State("Walk",
                                new Taunt("You are nothing more than nutriment for my roots!"),
                                new TimedTransition(400, "Hunting")
                                ),
                            new State("Hunting",
                                new Shoot(18, 2, 9, 3, coolDown: 480, coolDownOffset: 400),
                                new Shoot(18, 5, 15, 0, coolDown: 1900, coolDownOffset: 1200),
                                new TimedTransition(6000, "Bark")
                                ),
                            new State("Bark",
                                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                                new Flash(0x3A62E0, 0.4, 4),
                                new Shoot(24, 20, 18, 1, fixedAngle: 0, rotateAngle: 9, coolDown: 1300, coolDownOffset: 700),
                                new TimedTransition(4800, "Hunting")
                                )
                            )
                        ),

                    // 6 to 8: her four buds, round her, then rooted in the beds; they must fall before she does
                    new State("Buds",
                        new BudGuard("Locusts", "My Children"),
                        new ReturnToSpawn(1.5),
                        new State("Locusts",
                            new KeepHealth(0.26),
                            new Taunt("My thorns will drive you away like the locusts you are!"),
                            new BombPattern(1, new[] { 0.0 }, 2, 120, Garden.Berry, coolDown: 1600, coolDownOffset: 1500, maxRange: 22, aimed: true),
                            new HpLessTransition(0.26, "Rooted")
                            ),
                        new State("Rooted",
                            new KeepHealth(0.16),
                            new Taunt("I will not be silenced, I will not be destroyed!"),
                            new Shoot(24, 10, 36, 4, fixedAngle: 0, rotateAngle: 18, coolDown: 2600, coolDownOffset: 2000),
                            new Shoot(24, 6, 60, 8, fixedAngle: 0, rotateAngle: 30, coolDown: 6000, coolDownOffset: 2600),
                            new Shoot(24, 6, 60, 9, fixedAngle: 30, rotateAngle: 30, coolDown: 6000, coolDownOffset: 5600),
                            new HpLessTransition(0.16, "My Children")
                            ),
                        new State("My Children",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                            new Taunt("My children... aid me..."),
                            new Shoot(24, 10, 36, 4, fixedAngle: 0, rotateAngle: 18, coolDown: 2600, coolDownOffset: 1500),
                            new Shoot(24, 5, 72, 8, fixedAngle: 0, rotateAngle: 36, coolDown: 7000, coolDownOffset: 2600),
                            // no dodging these: they only quiet
                            new Shoot(24, 24, 15, 10, fixedAngle: 0, coolDown: 14000, coolDownOffset: 1500),
                            new GuestsGone(1500, "Alone", Garden.Buds)
                            )
                        ),

                    // 9: at their throats, and at the very end everything at once
                    new State("Alone",
                        new KeepHealth(0.05),
                        new Taunt("YOU WILL NOT LEAVE HERE ALIVE!"),
                        new Flash(0xFF2F7F, 0.2, 8),
                        new Lunge(850, 1500),
                        new HpLessTransition(0.05, "Last Stand")
                        ),
                    new State("Last Stand",
                        new Taunt("If my garden must wilt, you shall wilt with it!"),
                        new Flash(0xFF2F7F, 0.2, 30),
                        new GrowFlowers(9, 22, 6000),
                        new RoamGarden(4.2, 10),
                        new BombPattern(6, new[] { 3.0, 6.0 }, 1.5, 110, Garden.Berry, coolDown: 1400, turn: 30, delayMs: 1000, coolDownOffset: 700, maxRange: 24)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Life", 0.3),
                    new ItemLoot("Cupid's Bow", 0.01),
                    new ItemLoot("Staff of Adoration", 0.01),
                    new ItemLoot("Wand of Budding Romance", 0.01),
                    new ItemLoot("Arbiter's Wrath", 0.005),
                    new ItemLoot("Perennial Cranium", 0.005),
                    new ItemLoot("Hanagasaku", 0.005),
                    new ItemLoot("Bashing Bride Skin", 0.004),
                    new ItemLoot("Eligible Bachelor Skin", 0.004),
                    new ItemLoot("Heartseeker Huntress Skin", 0.004),
                    new ItemLoot("Little Prince Rogue Skin", 0.004),
                    new ItemLoot("Sunflower Archer Skin", 0.004),
                    new ItemLoot("Valentine's Mystery Item", 0.05)
                    )
                )
            .Init("vlntns Red", GardenFlower())
            .Init("vlntns White", GardenFlower())
            .Init("vlntns Yellow", GardenFlower());

        // up out of the ground, five seconds of shots close round it, and down again
        private static State GardenFlower() =>
            new State(
                new State("Growing",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Unfurl(GrowFlowers.BloomMs, false, 1, 2, 3, 4, 5),
                    new TimedTransition(GrowFlowers.BloomMs, "Open")
                    ),
                new State("Open",
                    new SetAltTexture(6),
                    new Shoot(20, 6, 60, 0, fixedAngle: 0, rotateAngle: 30, coolDown: 850, coolDownOffset: 100),
                    new TimedTransition(4800, "Wilting")
                    ),
                new State("Wilting",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Unfurl(800, false, 5, 4, 3, 2, 1),
                    new Decay(850)
                    )
                );
    }
}
