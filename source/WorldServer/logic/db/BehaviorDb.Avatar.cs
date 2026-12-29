using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using WorldServer.logic.behaviors.@new.movements;
namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private const float fixedAngle_RingAttack2 = 22.5f;

        // One of the Avatar's rounds: stars, five spirals and a breath, over and over until its health
        // falls to `hp` and `next` begins. From the second round on it opens with a taunt, and goes
        // round again from `again`, which is the same without it.
        private static State[] AvatarRound(string after, double hp, string next, string taunt = null, string again = null)
        {
            HpLessTransition Next() => new(hp, next);
            State Stars(string name, string opening) => new(name,
                [
                    .. opening == null ? Array.Empty<IStateChildren>() : [new Taunt(opening)],
                    new Taunt("BURN!!"),
                    Next(),
                    new SetAltTexture(0),
                    new Shoot(20, 3, 10, 0, 160),
                    new Shoot(20, 4, 10, 0, 180, coolDownOffset: 200),
                    new Shoot(20, 3, 10, 0, 200, coolDownOffset: 400),
                    new Shoot(20, 3, 10, 0, 260, coolDownOffset: 600),
                    new Shoot(20, 5, 10, 0, 280, coolDownOffset: 800),
                    new Shoot(20, 3, 10, 0, 300, coolDownOffset: 1000),
                    new Shoot(20, 3, 10, 0, 0, coolDownOffset: 1200),
                    new Shoot(20, 4, 10, 0, 20, coolDownOffset: 1400),
                    new Shoot(20, 3, 10, 0, 40, coolDownOffset: 1600),
                    new TimedTransition(1600, "spiral" + after)
                ]);

            List<State> round =
            [
                Stars("stars" + after, taunt),
                new State("spiral" + after,
                    [
                        new Taunt("HAHAHAHAHAHA!"),
                        new Taunt("LEAVE THE PLACE!"),
                        Next(),
                        .. AvatarSpiral(1, 60, 10, 0, 200, 400, 600, 800, 1000, 1200, 1400, 1600),
                        .. new[] { 150, 210, 250, 330, 30, 90 }.Select(angle => new Shoot(20, 1, 0, 1, angle, coolDownOffset: 2000)),
                        new TimedTransition(2000, "spiral2" + after)
                    ]),
                new State("spiral2" + after,
                    [
                        Next(),
                        .. AvatarSpiral(0, 120, -10, 0, 200, 400, 600, 800, 1000),
                        .. new[] { 60, 120, 180, 240, 300 }.Select(angle => new Shoot(20, 1, 0, 0, angle, coolDownOffset: 1200)),
                        new TimedTransition(1400, "spiral3" + after)
                    ]),
                new State("spiral3" + after,
                    [Next(), .. AvatarSpiral(0, 60, 10, 0, 400, 600, 800, 1000, 1200, 1600), new TimedTransition(1200, "spiral4" + after)]),
                new State("spiral4" + after,
                    [Next(), .. AvatarSpiral(1, 120, -10, 0, 200, 400, 600, 800, 1000, 1200, 1600), new TimedTransition(1600, "spiral5" + after)]),
                new State("spiral5" + after,
                    [Next(), .. AvatarSpiral(1, 60, 10, 0, 200, 400, 600, 800, 1000, 1200), new TimedTransition(1200, "idle" + after)]),
                new State("idle" + after,
                    new Taunt("Foolish whelps...leave me be..."),
                    new SetAltTexture(0),
                    new Flash(0xfFF0000, 0.5, 9000001),
                    new TimedTransition(3000, again ?? "stars" + after)
                    ),
            ];
            if (again != null)
                round.Add(Stars(again, null));
            return [.. round];
        }

        // six arms of shots, turned `step` degrees at each of `times` (ms)
        private static IEnumerable<Shoot> AvatarSpiral(int shot, int first, int step, params int[] times) =>
            times.SelectMany((at, turn) => Enumerable.Range(0, 6).Select(arm =>
                new Shoot(20, 1, 0, shot, (first + turn * step + arm * 60) % 360, coolDownOffset: at)));

        private _ Avatar = () => Behav()
            .Init("shtrs Defense System",
                // its arena, pillars and blobomb makers come with it: the ShtrsDefenseSystem set piece,
                // Aurusenth's "Shtrs Defense System.jm", in every realm and for the realm event
                new State([
                    new ScaleHP2(30),
                    new DropPortalOnDeath("The Shatters", probability: 1, timeout: 70),
                    .. AvatarRound("", .8, "Shadows"),
                    new State("Shadows",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new State("Shadows dance",
                            new Taunt("Be consumed by shadow!"),
                            new TossObject("shtrs shadowmans", 5, 0, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 45, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 90, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 135, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 180, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 225, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 270, coolDown: 100000, coolDownOffset: 1900),
                            new TossObject("shtrs shadowmans", 5, 315, coolDown: 100000, coolDownOffset: 1900),
                            new TimedTransition(4000, "Shadows attack")
                            ),
                        new State("Shadows attack",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new EntityNotExistsTransition("shtrs shadowmans", 100, "stars after shadows")
                            )
                        ),
                    .. AvatarRound(" after shadows", .6, "Eyes", "You show some strangth, but your coniction is lacking.",
                        again: "stars after shadows 2"),
                    new State("Eyes",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new State("eyes...",
                           new Taunt("EYE see you!"),
                           new Spawn("shtrs eyeswarmer", 5, 1, coolDown: 10000),
                           new EntityNotExistsTransition("shtrs eyeswarmer", 10, "stars after eyes")
                           )
                        ),
                    .. AvatarRound(" after eyes", .4, "blobombs do boom!", "Do not test me whelps!!",
                        again: "stars after eyess"),
                    new State("blobombs do boom!",
                        new State(
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new State("BOOM BOOM BOOM",
                                new Taunt("You shall be food for the ether. Blobs, attack!"),
                                new OrderOnce(20, "shtrs blobomb maker", "Spawn"),
                                new TimedTransition(12000, "stars after blo")
                                )
                            )
                        ),
                    .. AvatarRound(" after blo", .2, "Pillars", "I WILL NOT FALL!",
                        again: "stars after bloo"),
                    new State("Pillars",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new State("Pillars activated!",
                            new Taunt("ACTIVATING PILLARS DEFENSES."),
                            new Order(30, "shtrs Pillar 1", "PROTECT"),
                            new Order(30, "shtrs Pillar 2", "PROTECT"),
                            new Order(30, "shtrs Pillar 3", "PROTECT"),
                            new Order(30, "shtrs Pillar 4", "PROTECT"),
                            new TimedTransition(1000, ":D")
                            ),
                        new State(":D",
                            new EntitiesNotExistsTransition(30, "stars after pillars", "shtrs Pillar 1", "shtrs Pillar 2", "shtrs Pillar 3", "shtrs Pillar 4")
                            )
                        ),
                    .. AvatarRound(" after pillars", .05, "Die", "Destroying me will only serve to bring you closer to death.",
                        again: "stars after pillarss"),
                    new State("Die",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new State("die die",
                            new Taunt("YOU KNOW NOT WHAT YOU HAVE DONE!"),
                            new TimedTransition(4000, "suicide")
                            ),
                        new State("suicide",
                            new Suicide()
                            )
                        )
                    ]),
                // the realm's signature line: its UT and Realmforged item (tools/build_realm_lines.py)
                new Threshold(0.005,
                    new ItemLoot("Defense System Turret", 0.005),
                    new ItemLoot("Realmforged Defense System Turret", 0.0005)
                    ),
                new Threshold(0.03,
                    new ItemLoot("Tablet of the King's Avatar", 0.005)
                    ),
                new Threshold(0.005,
                    new ItemLoot("Potion of Defense", .1),
                    new ItemLoot("Potion of Attack", .1),
                    new ItemLoot("Potion of Speed", .1),
                    new ItemLoot("Potion of Vitality", .1),
                    new ItemLoot("Potion of Wisdom", .1),
                    new ItemLoot("Potion of Dexterity", .1),
                    new ItemLoot("Potion of Life", .1),
                    new ItemLoot("Potion of Mana", .1)
                ),
                new Threshold(0.005,
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.025),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.025),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(13, ItemType.Armor, 0.025),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.025)
                )
            )
            .Init("shtrs shadowmans",
                new State(
                    new HealSelf(coolDown: 3000, amount: 500),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new State("shoot1",
                        new Shoot(20, 1, 0, 0, 0),
                        new Shoot(20, 1, 0, 0, 90),
                        new Shoot(20, 1, 0, 0, 180),
                        new Shoot(20, 1, 0, 0, 270),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 1000),
                        new TimedTransition(2000, "shoot2")
                        ),
                    new State("shoot2",
                        new Shoot(20, 1, 0, 0, 45),
                        new Shoot(20, 1, 0, 0, 135),
                        new Shoot(20, 1, 0, 0, 225),
                        new Shoot(20, 1, 0, 0, 315),
                        new TimedTransition(2000, "shoot1")
                        )
                    )
                        )
            .Init("shtrs eyeswarmer",
                new State(
                    new State("shoot",
                        new Orbit(1.0, 2, 5, "shtrs Defense System"),
                        new Shoot(20, 1, projectileIndex: 0, coolDown: 5000)
                        )
                    )
            )

            .Init("shtrs Pillar 1",
                new State(
                    new State("idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                        ),
                    new State("PROTECT",
                        new Taunt("PROTECT THE AVATAR!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 1000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 4000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 7000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 10000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 13000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 25000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDownOffset: 1000, coolDown: 3000),
                        new TimedTransition(10000, "preparing")
                        ),
                    new State("preparing",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Flash(0x0D00FF, 0.4, 10),
                        new TimedTransition(35000, "PROTECT2")
                        ),
                    new State("PROTECT2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 1000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 4000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 7000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 10000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 13000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 25000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1000),
                        new TimedTransition(25000, "preparing")
                    )
                    )
            )
            .Init("shtrs Pillar 2",
                new State(
                    new State("idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                        ),
                    new State("PROTECT",
                        new Taunt("PROTECT THE AVATAR!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 11000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 14000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 17000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 20000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 23000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 26000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 29000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 32000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 35000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 11000),
                        new TimedTransition(10000, "preparing")
                        ),
                    new State("preparing",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Flash(0x0D00FF, 0.4, 10),
                        new TimedTransition(30000, "PROTECT2")
                        ),
                    new State("PROTECT2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 1000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 4000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 7000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 10000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 13000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 25000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1000),
                        new TimedTransition(25000, "preparing")
                    )
                    )
                    )
            .Init("shtrs Pillar 3",
                new State(
                    new State("idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                        ),
                    new State("PROTECT",
                        new Taunt("PROTECT THE AVATAR!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 6000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 9000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 12000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 15000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 18000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 21000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 24000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 27000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 30000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 6000),
                        new TimedTransition(10000, "preparing")
                        ),
                    new State("preparing",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Flash(0x0D00FF, 0.4, 10),
                        new TimedTransition(35000, "PROTECT2")
                        ),
                    new State("PROTECT2",
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 1000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 4000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 7000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 10000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 13000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 25000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1000),
                        new TimedTransition(25000, "preparing")
                    )
                    )
                    )
            .Init("shtrs Pillar 4",
                new State(
                    new State("idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                        ),
                    new State("PROTECT",
                        new Taunt("PROTECT THE AVATAR!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 25000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 28000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 31000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 34000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 37000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 40000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 16000),
                        new TimedTransition(10000, "preparing")
                        ),
                    new State("preparing",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Flash(0x0D00FF, 0.4, 10),
                        new TimedTransition(30000, "PROTECT2")
                        ),
                    new State("PROTECT2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 1000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 4000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 7000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 10000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 13000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 16000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 19000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2 * 2, coolDownOffset: 22000),
                        new Shoot(20, count: 10, projectileIndex: 0, fixedAngle: fixedAngle_RingAttack2, coolDownOffset: 25000),
                        new Shoot(10, 1, 20, angleOffset: 0 / 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 11000),
                        new TimedTransition(25000, "preparing")
        )
                    )
            );
    }
}