#region

using Shared.resources;
using System;
using System.Linq;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

#endregion

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Six states: down on the floor to the right, the middle and the left in turn, raining fire at each
        // for five seconds and drawing back up between them.
        private static State[] ShaitanSweep(int n, double leaveAt, string leaveFor, bool bare, int middleWait, string then) => [
            new State("" + n,
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new TimedTransition(0, "" + (n + 1))
                ),
            ShaitanRain(n + 1, leaveAt, leaveFor, bare, "" + (n + 2)),
            new State("" + (n + 2),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(1),
                new MoveTo(0.8f, 32.5f, 36),
                new TimedTransition(middleWait, "" + (n + 3))
                ),
            ShaitanRain(n + 3, leaveAt, leaveFor, bare, "" + (n + 4)),
            new State("" + (n + 4),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(1),
                new MoveTo(0.8f, 27.5f, 36),
                new TimedTransition(2000, "" + (n + 5))
                ),
            ShaitanRain(n + 5, leaveAt, leaveFor, bare, then)
            ];

        private static State ShaitanRain(int n, double leaveAt, string leaveFor, bool bare, string then) => new("" + n, [
            new HpLessTransition(leaveAt, leaveFor),
            new SetAltTexture(0),
            .. bare ? new IStateChildren[] { new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken) } : new IStateChildren[0],
            new Shoot(8, 7, 15, 0, predictive: 1, coolDown: 1000),
            new TimedTransition(5000, then)
            ]);

        // Five states: back up out of reach while its two hands fight, until both are dead.
        private static State[] ShaitanHands(int n, string then) => [
            new State("" + n,
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new ReturnToSpawn(0.8),
                new TimedTransition(2000, "" + (n + 1))
                ),
            new State("" + (n + 1),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new OrderOnce(999, "md1 Right Hand spawner", "1"),
                new OrderOnce(999, "md1 Left Hand spawner", "1"),
                new EntityExistsTransition("md1 Right Hand of Shaitan", 999, "" + (n + 2))
                ),
            new State("" + (n + 2),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new EntityExistsTransition("md1 Left Hand of Shaitan", 999, "" + (n + 3))
                ),
            new State("" + (n + 3),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new OrderOnce(999, "md1 Right Hand of Shaitan", "TEST"),
                new OrderOnce(999, "md1 Left Hand of Shaitan", "TEST"),
                new TimedTransition(0, "" + (n + 4))
                ),
            new State("" + (n + 4),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Shoot(9 + 1 / 2, 1, projectileIndex: 0, coolDown: 1000),
                new EntitiesNotExistsTransition(999, then, "md1 Right Hand of Shaitan", "md1 Left Hand of Shaitan")
                )
            ];

        // Four states: the smashing hands, the creepy heads (thrown at these angles) and the lava, then down to the right.
        private static State[] ShaitanLava(int n, string says, params double[] heads) => [
            new State("" + n, [
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(0),
                new ReturnToSpawn(0.8),
                .. says != null ? new IStateChildren[] { new Taunt(says) } : new IStateChildren[0],
                new Shoot(9 + 1 / 2, 1, projectileIndex: 0, coolDown: 1000),
                new State("" + (n + 1), [
                    new OrderOnce(999, "md1 Governor", "1"),
                    new OrderOnce(999, "md1 Right Hand spawner", "2"),
                    new OrderOnce(999, "md1 Left Hand spawner", "2"),
                    .. heads.Select(angle => new TossObject("md1 CreepyHead", 5, angle)),
                    new TimedTransition(0, "" + (n + 2))
                    ]),
                new State("" + (n + 2),
                    new TossObject("md1 Lava Makers", 14, coolDown: 500),
                    new TimedTransition(5500, "" + (n + 3))
                    )
                ]),
            new State("" + (n + 3),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(1),
                new OrderOnce(999, "md1 Governor", "1"),
                new MoveTo(0.8f, 37.5f, 36),
                new TimedTransition(2000, "" + (n + 4))
                )
            ];

        // the arena is Aurusenth's map: the head sits over the lava at (32.5, 33.5) and comes down
        // to the floor at the MoveTo points below it
        private _ LairofShaitan = () => Behav()
            .Init("md1 Head of Shaitan",
                new State([
                    new ScaleHP2(40, 3, 15),
                    new State("1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new State("2",
                            new PlayerWithinTransition(4, "3", true)
                            ),
                        new State("3",
                            new OrderOnce(999, "md1 Right Hand of Shaitan", "2"),
                            new OrderOnce(999, "md1 Left Hand of Shaitan", "2"),
                            new TimedTransition(0, "4")
                            )
                        ),
                    new State("4",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(25, 250),
                        new State("nothin"),
                        new State("5",
                            new Shoot(9 + 1 / 2, 1, projectileIndex: 0, coolDown: 1000),
                            new EntitiesNotExistsTransition(999, "6", "md1 Right Hand of Shaitan", "md1 Left Hand of Shaitan")
                            ),
                        new State("6",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new SetAltTexture(1),
                            new OrderOnce(999, "md1 Governor", "1"),
                            new MoveTo(0.8f, 37.5f, 36),
                            new TimedTransition(2000, "7")
                            )
                        ),
                    .. ShaitanSweep(7, 0.8, "18", false, 2000, "13"),
                    .. ShaitanHands(13, "5"),
                    // Phase 2
                    .. ShaitanLava(18, "Let loose the fists of war!", 90),
                    .. ShaitanSweep(22, 0.6, "43", false, 2000, "28"),
                    .. ShaitanHands(28, "33"),
                    .. ShaitanLava(33, null, 90),
                    .. ShaitanSweep(37, 0.6, "43", false, 2000, "28"),
                    // Phase 3
                    .. ShaitanLava(43, "YOUR ARE BEGINNING TO UPSET ME. ENJOY A FAST DEATH!", 65, 105),
                    .. ShaitanSweep(47, 0.4, "68", true, 2000, "53"),
                    .. ShaitanHands(53, "58"),
                    .. ShaitanLava(58, null, 65, 105),
                    .. ShaitanSweep(62, 0.4, "68", true, 5000, "53"),
                    // Phase 4
                    .. ShaitanLava(68, "BE CONSUMED BY FLAMES!", 65, 90, 105),
                    .. ShaitanSweep(72, 0.2, "94", true, 2000, "78"),
                    .. ShaitanHands(78, "83"),
                    .. ShaitanLava(83, null, 65, 90, 105),
                    .. ShaitanSweep(87, 0.2, "94", true, 5000, "79"),
                    new State("94",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        // it dies on the floor, where its loot can be picked up
                        new MoveTo(0.8f, 32.5f, 36),
                        new Taunt(true, "THE MAD GOD SHALL KNOW OF THESE TRANSGRESSIONS!"),
                        new TimedTransition(2000, "95")
                        ),
                    new State("95",
                        new Shoot(999, 5, 72, 0, 0, 0),
                        new Suicide()
                        )
                    ]),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Large Flame Cloth", 0.1),
                    new ItemLoot("Small Flame Cloth", 0.1),
                    new ItemLoot("Large Crossbox Cloth", 0.1),
                    new ItemLoot("Small Crossbox Cloth", 0.1),
                    new ItemLoot("Large Heavy Chainmail Cloth", 0.1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Lunar's Phoenix Generator", 0.015),
                    new ItemLoot("Skull of Endless Torment", 0.005)
                    ))
            // once the head is dead: the way out, on the floor rather than in the lava where the head
            // dies (the head drops its loot itself)
            .Init("md1 LeftHandSmash",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new State("1",
                        new EntityNotExistsTransition("md1 Head of Shaitan", 999, "2")
                        ),
                    new State("2",
                        new TimedTransition(2000, "3")
                        ),
                    new State("3",
                        new Suicide()
                        )
                    )
            )
            .Init("md1 Governor",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("x"),
                    new State("1",
                        new Spawn("md1 CreepyHands", 2, 0),
                        new TimedTransition(1000, "x")
                        )
                    )
            )
            .Init("md1 CreepyHands",
                new State(
                    new Follow(0.5, 10, 2),
                    new Wander(0.2),
                    new Shoot(4, 6, 60, 0, coolDown: 1500)
                    )
            )
            .Init("md1 Right Smashing Hand",
                new State(
                    new Follow(2, 15, 0),
                    new PlayerWithinTransition(2, "2"),
                    new State("1"),
                    new State("2",
                        new Shoot(999, 10, 36, 0, 0),
                        new Suicide()
                        )
                    )
            )
            .Init("md1 Left Smashing Hand",
                new State(
                    new Follow(2, 15, 0),
                    new PlayerWithinTransition(2, "2"),
                    new State("1"),
                    new State("2",
                        new Shoot(999, 10, 36, 0, 0),
                        new Suicide()
                        )
                    )
            )
            .Init("md1 Lava Makers",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("1",
                        new GroundTransform("Hot Lava"),
                        new TimedTransition(5000, "2")
                        ),
                    // leaving "1" puts back the ground that was there
                    new State("2",
                        new Suicide()
                        )
                    )
            )
            .Init("md1 CreepyHead",
                new State(
                    new Follow(0.2, 15, 4),
                    new Shoot(6, 2, 10, 0, coolDown: 400)
                    )
            )
            .Init("md1 Right Hand spawner",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("x"),
                    new State("1",
                        new Spawn("md1 Right Hand of Shaitan", 1, 0),
                        new TimedTransition(1000, "x")
                        ),
                    new State("2",
                        new Spawn("md1 Right Smashing Hand", 1, 0),
                        new TimedTransition(2000, "3")
                        ),
                    new State("3",
                        new Spawn("md1 Right Smashing Hand", 1, 0),
                        new TimedTransition(2000, "x")
                        )
                    )
            )
            .Init("md1 Left Hand spawner",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("x"),
                    new State("1",
                        new Spawn("md1 Left Hand of Shaitan", 1, 0),
                        new TimedTransition(1000, "x")
                        ),
                    new State("2",
                        new Spawn("md1 Left Smashing Hand", 1, 0),
                        new TimedTransition(2000, "3")
                        ),
                    new State("3",
                        new Spawn("md1 Left Smashing Hand", 1, 0),
                        new TimedTransition(2000, "x")
                        )
                    )
            )
            .Init("md1 Right Hand of Shaitan",
                new State(
                    new State("1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible)
                        ),
                    new State("2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(20, 200),
                        new TimedTransition(7000, "3")
                        ),
                    new State("3",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Hah. Weakings. This will be slightly enjoyable.", "You are in the presence of demi-god, motral", "What hath the keepers brought Shaitan?", "You disturb an ancient evil...", "You think it wise to use such cheap tricks?", "You make a foolish mistake, mortal."),
                        new State("4",
                            new SetAltTexture(1),
                            new Spawn("md1 Right Hand spawner", 1, 0),
                            new TimedTransition(400, "5")
                            ),
                        new State("5",
                            new SetAltTexture(2),
                            new TimedTransition(400, "6")
                            ),
                        new State("6",
                            new SetAltTexture(1),
                            new TimedTransition(400, "7")
                            ),
                        new State("7",
                            new SetAltTexture(2),
                            new TimedTransition(400, "8")
                            ),
                        new State("8",
                            new SetAltTexture(1),
                            new TimedTransition(400, "9")
                            ),
                        new State("9",
                            new SetAltTexture(2),
                            new TimedTransition(400, "10")
                            ),
                        new State("10",
                            new SetAltTexture(1),
                            new TimedTransition(400, "11")
                            ),
                        new State("11",
                            new SetAltTexture(2),
                            new TimedTransition(400, "12")
                            ),
                        new State("12",
                            new OrderOnce(999, "md1 Left Hand of Shaitan", "3"),
                            new TimedTransition(0, "13")
                            ),
                        new State("13",
                            new SetAltTexture(0)
                            )
                        ),
                        new State("14",//unset conditional effect
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new OrderOnce(999, "md1 Head of Shaitan", "5"),
                            new TimedTransition(0, "15")
                            ),
                        new State("TEST",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                            new TimedTransition(0, "15")
                            ),
                        new State("15",
                            new Shoot(999, 6, 25, 0, 45, coolDown: 500),
                            new TimedTransition(4000, "16")
                            ),
                        new State("16",
                            new Follow(0.8, 99, 1),
                            new Shoot(999, 6, 60, 2, 0, 25, coolDown: 750),
                            new TimedTransition(2000, "17")
                            ),
                        new State("17",
                            new Taunt(true, "Hah. Weakings. This will be slightly enjoyable.", "You are in the presence of demi-god, motral", "What hath the keepers brought Shaitan?", "You disturb an ancient evil...", "You think it wise to use such cheap tricks?", "You make a foolish mistake, mortal."),
                            new ReturnToSpawn(0.8),
                            new Flash(0xFF0000, .2, 12),
                            new State("18",
                                new SetAltTexture(1),
                                new TimedTransition(400, "19")
                                ),
                            new State("19",
                                new SetAltTexture(2),
                                new TimedTransition(400, "20")
                                ),
                            new State("20",
                                new SetAltTexture(1),
                                new TimedTransition(400, "21")
                                ),
                            new State("21",
                                new SetAltTexture(2),
                                new TimedTransition(400, "22")
                                ),
                            new State("22",
                                new SetAltTexture(0),
                                new TimedTransition(0, "15")
                                )
                            )
                        )
                    )
            .Init("md1 Left Hand of Shaitan",
                new State(
                    new State("1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible)
                        ),
                    new State("2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(20, 200)
                        ),
                    new State("3",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt(true, "Yes, little mortals. Meet your doom at the hands of SHAITAN!", "My firey fingers of frustrating flame force foes to fumble, fall, and fail!", "You think it wise to use such cheap tricks?", "You make a foolish mistake, mortal."),
                        new State("4",
                            new SetAltTexture(1),
                            new Spawn("md1 Left Hand spawner", 1, 0),
                            new TimedTransition(400, "5")
                            ),
                        new State("5",
                            new SetAltTexture(2),
                            new TimedTransition(400, "6")
                            ),
                        new State("6",
                            new SetAltTexture(1),
                            new TimedTransition(400, "7")
                            ),
                        new State("7",
                            new SetAltTexture(2),
                            new TimedTransition(400, "8")
                            ),
                        new State("8",
                            new SetAltTexture(1),
                            new TimedTransition(400, "9")
                            ),
                        new State("9",
                            new SetAltTexture(2),
                            new TimedTransition(400, "10")
                            ),
                        new State("10",
                            new SetAltTexture(1),
                            new TimedTransition(400, "11")
                            ),
                        new State("11",
                            new SetAltTexture(2),
                            new TimedTransition(400, "12")
                            ),
                        new State("12",
                            new OrderOnce(999, "md1 Right Hand of Shaitan", "14"),
                            new TimedTransition(0, "13")
                            )
                        ),
                        new State("TEST",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                            new TimedTransition(0, "13")
                            ),
                        new State("13",
                            new SetAltTexture(0),
                            new Shoot(999, 6, 25, 0, 135, coolDown: 500),
                            new TimedTransition(4000, "14")
                            ),
                        new State("14",
                            new Follow(0.8, 99, 1),
                            new Shoot(999, 6, 60, 2, 0, 25, coolDown: 750),
                            new TimedTransition(2000, "15")
                            ),
                        new State("15",
                           new Taunt(true, "Yes, little mortals. Meet your doom at the hands of SHAITAN!", "My firey fingers of frustrating flame force foes to fumble, fall, and fail!", "You think it wise to use such cheap tricks?", "You make a foolish mistake, mortal."),
                            new ReturnToSpawn(0.8),
                            new Flash(0xFF0000, .2, 12),
                            new State("16",
                                new SetAltTexture(1),
                                new TimedTransition(400, "17")
                                ),
                            new State("17",
                                new SetAltTexture(2),
                                new TimedTransition(400, "18")
                                ),
                            new State("18",
                                new SetAltTexture(1),
                                new TimedTransition(400, "19")
                                ),
                            new State("19",
                                new SetAltTexture(2),
                                new TimedTransition(400, "13")
                                )
                            )
                        )
                    );
    }
}