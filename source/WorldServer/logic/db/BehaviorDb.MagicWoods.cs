using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Magic Woods' fairies and the Fountain Spirit, fought as Exalted Sanctum fights them (its
    // logic/db/BehaviorDb.MagicWoods.cs, AGPL-3.0, as this repository), with our health and loot.
    // Its speeds are tiles a second: W() for our walking moves (a fifth of that), as is for Orbit
    // and Charge. The behaviours of its own are MagicWoodsFights.cs; the layout MagicWoodsWorld's.
    partial class BehaviorDb
    {
        private static double W(double tilesPerSecond) => tilesPerSecond / 5;

        private const int Wake = 12;

        private static State MwChaser(double tps, double range, params IStateChildren[] attacks) =>
            new State(new IStateChildren[] { new Prioritize(new Follow(W(tps), Wake, range), new Wander(W(tps) / 2)) }.Concat(attacks).ToArray());

        private static State MwKeeper(double tps, double distance, params IStateChildren[] attacks) =>
            new State(new IStateChildren[] { new Prioritize(new StayBack(W(tps), distance), new StayCloseToSpawn(W(tps) / 2, 3)) }.Concat(attacks).ToArray());

        private static State MwCircler(double tps, params IStateChildren[] attacks) =>
            new State(new IStateChildren[] { new Prioritize(new StayCloseToSpawn(W(tps), 2), new Wander(W(tps))) }.Concat(attacks).ToArray());

        // charges the nearest player, a blast all round it as it lands
        private static State MwDasher(double radius, int damage, int period) =>
            new State(
                new Prioritize(new Charge(15, Wake, period), new Wander(W(2.83))),
                new MwPulse(radius, damage, period)
                );

        // comes after a player and bursts beside them, flashing first if `flashes`
        private static State MwPopper(double tps, double near, int count, int flashes) =>
            new State(
                new State("chase",
                    new Prioritize(new Follow(W(tps), Wake, 0), new Wander(W(tps) / 2)),
                    new PlayerWithinTransition(near, flashes > 0 ? "flash" : "pop")
                    ),
                new State("flash",
                    new Flash(0xff4800, 0.2, flashes),
                    new TimedTransition(200 * flashes, "pop")
                    ),
                new State("pop",
                    new Shoot(10, count: count, shootAngle: 360.0 / count, projectileIndex: 0, coolDown: 10000),
                    new TimedTransition(100, "gone")
                    ),
                new State("gone", new Suicide())
                );

        // circles a player shooting, then stops (or circles, `movesInRings`) for rings of boomerangs
        private static State MwBoomeranger(double tps, int ring, int ringGap, bool movesInRings) =>
            new State(
                new State("chase",
                    new Prioritize(new Orbit(tps, 3, Wake), new Follow(W(tps), Wake, 3)),
                    new Shoot(Wake, projectileIndex: 0, coolDown: 803),
                    new TimedTransition(3000, "rings")
                    ),
                new State("rings",
                    movesInRings ? new Prioritize(new Orbit(tps, 3, Wake), new Wander(W(tps) / 2)) : new StayCloseToSpawn(W(1.3), 30),
                    new Shoot(32, count: ring, shootAngle: ringGap, projectileIndex: 1, coolDown: 1002),
                    new TimedTransition(8000, "chase")
                    )
                );

        private _ MagicWoods = () => Behav()
            // The Fountain Spirit sleeps under her fountain's top, unharmed, until a player comes
            // near; she greets them, and the first blow wakes her. The four small fountains round
            // her send out fairies while she lives. Behind her shut, then armoured, fountain she
            // throws water four ways; at seven eighths of her health she rises from it (its pieces
            // gone), growing and healing, then fights by turns: rings, darting, blasts, chasing,
            // mystical shots, resting between them.
            .Init("MW Fountain Spirit",
                new State(
                    new ScaleHP2(20),
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new State("hidden",
                        new MwCover("MW Big Fountain Top"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(16, "greeting")
                        ),
                    new State("greeting",
                        new Taunt("Ah, so you are the guest I have felt the presence of! Strike my flowing waters and I shall richly reward you!"),
                        new DamageTakenTransition(1, "fountain")
                        ),
                    new State("awake",
                        new MwFountainSpawns(new Cooldown(5000, 1000), 3, 12),
                        new State("fountain",
                            new Taunt("In an eternity with US!"),
                            new MwStarLob(10, 4.5, 85, 1600, 2000, 30),
                            new State("shut",
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                                new TimedTransition(1000, "armored")
                                ),
                            new State("armored",
                                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                                new HpLessTransition(0.875, "emerge")
                                )
                            ),
                        new State("fight",
                            new State("emerge",
                                new Flash(0x88d4fe, 0.2, 20),
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new MwClearTiles(4, "MW Big Fountain Top", "MW Fountain Inner", "AN BFoRpl"),
                                new MwGrow(60, 10, 200, 150),
                                new MwHeal(1000, 600),
                                new TimedTransition(3800, "emerge rest")
                                ),
                            new State("emerge rest",
                                new Flash(0x88d4fe, 0.2, 20),
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(4100, "choose")
                                ),
                            new State("choose",
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new TimedRandomTransition(0, false, "rings", "darting", "blasts", "chase", "mystical")
                                ),
                            new State("rings",
                                new ShootTurning(30, 8, 45, 2, turn: 11.25, coolDown: 400),
                                new Shoot(20, projectileIndex: 3, predictive: 1, coolDown: 1000),
                                new TimedTransition(10000, "rest")
                                ),
                            new State("darting",
                                new Prioritize(new Orbit(5, 4, 20), new Follow(W(5), 20, 4)),
                                new Shoot(20, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1408),
                                new TimedTransition(10000, "rest")
                                ),
                            new State("blasts",
                                new Shoot(20, count: 4, shootAngle: 20, projectileIndex: 7, coolDown: 1210),
                                new ShootTurning(30, 9, 40, 8, startAngle: 200, turn: 20, coolDown: 2828),
                                new TimedTransition(10000, "rest")
                                ),
                            new State("chase",
                                new Prioritize(new Follow(W(6), 20, 1), new Wander(W(3))),
                                new Shoot(20, count: 5, shootAngle: 12, projectileIndex: 1, coolDown: 1000),
                                new TimedTransition(10000, "rest")
                                ),
                            new State("mystical",
                                new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 4, coolDown: 600),
                                new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 5, coolDown: 600, coolDownOffset: 200),
                                new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 6, coolDown: 600, coolDownOffset: 400),
                                new Shoot(4, count: 3, shootAngle: 10, projectileIndex: 9, coolDown: 800),
                                new TimedTransition(10000, "rest")
                                ),
                            new State("rest",
                                new Flash(0x88d4fe, 0.2, 20),
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new ReturnToSpawn(W(5)),
                                new TimedTransition(4000, "choose")
                                )
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Dexterity", 1),
                    new ItemLoot("Potion of Speed", 0.5),
                    new ItemLoot("Magic Woods Key", 0.1, 0, 0.03),
                    new ItemLoot("Shield of Flowing Clarity", 0.005),
                    new ItemLoot("Spirit Staff", 0.01),
                    new ItemLoot("Fountain Child Pet Stone", 0.005),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.08)
                    )
            )

            // lesser fairies
            .Init("MW Gharr", MwChaser(5.0, 1, new Shoot(12, projectileIndex: 0, coolDown: 400)))
            .Init("MW Iatho", MwDasher(1, 50, 2810))
            .Init("MW Ril", MwBoomeranger(3.54, 6, 60, false))
            .Init("MW Zhiar", MwKeeper(7.5, 5, new MwConeShoot(12, 2, 20, 0, new Cooldown(1100, 300))))
            .Init("MW Orothi", MwPopper(5.0, 2.5, 6, 0))
            .Init("MW Uoro", new State(new Wander(W(10)), new Shoot(10, count: 3, shootAngle: 25, projectileIndex: 0, coolDown: 5200)))
            .Init("MW Drac", new State(new Wander(W(3.5)), new Shoot(8, count: 5, shootAngle: 72, projectileIndex: 0, coolDown: 3500)))
            .Init("MW Seus", MwChaser(4.0, 2,
                new Shoot(10, projectileIndex: 0, coolDown: 1200),
                new Shoot(2.5, projectileIndex: 1, coolDown: 1200)))
            .Init("MW Serl", new State(
                new Prioritize(new Swirl(W(7), 4, Wake), new Wander(W(4))),
                new Shoot(12, projectileIndex: 0, coolDown: 802)))
            .Init("MW Sek", new State(
                new State("still", new PlayerWithinTransition(Wake, "chase")),
                new State("chase",
                    new Follow(W(7), 30, 0),
                    new Shoot(1.5, projectileIndex: 0, coolDown: 200))))
            .Init("MW Lorz", new State(
                new Prioritize(new Follow(W(6.5), Wake, 3), new Wander(W(3))),
                new State("one", new Shoot(8, projectileIndex: 0, coolDown: 10000), new TimedTransition(801, "two")),
                new State("two", new Shoot(8, count: 2, shootAngle: 40, projectileIndex: 0, coolDown: 10000), new TimedTransition(801, "one"))))
            .Init("MW Tal", MwCircler(3.5, new MwLob(2, 45, 1600, 10, MwFight.Yellow, new Cooldown(700, 150))))
            .Init("MW Radph", new State(
                new Prioritize(new Orbit(5.4, 1.5, 10, "MW Vorv"), new Wander(W(2))),
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new MwHeal(40, 3000, 8, "MW Vorv", "MW Eango")))
            .Init("MW Issz", new State(
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new State("guard",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Orbit(3.55, 2.5, 12, "MW Utanu"),
                    new EntityNotExistsTransition("MW Utanu", 12, "free")
                    ),
                new State("free",
                    new Prioritize(
                        new Orbit(3.55, 2, 6, "MW Deyst"),
                        new Follow(W(3.55), Wake, 0),
                        new Wander(W(2))))))
            .Init("MW Lauk", MwChaser(5.5, 2, new Shoot(6, count: 3, shootAngle: 10, projectileIndex: 0, predictive: 1, coolDown: 1000)))

            // standard fairies
            .Init("MW Tiar", MwChaser(3.5, 1, new Shoot(11, projectileIndex: 0, coolDown: 1003)))
            .Init("MW SayIt", MwDasher(3, 70, 3410))
            .Init("MW Laen", MwBoomeranger(7.5, 5, 72, false))
            .Init("MW Rilr", MwKeeper(2.5, 5.5, new MwConeShoot(11, 3, 20, 0, new Cooldown(1500, 300))))
            .Init("MW Risrr", MwPopper(6.0, 2.5, 8, 2))
            .Init("MW Ehoni", new State(new Wander(W(6.5)), new Shoot(11, count: 5, shootAngle: 25, projectileIndex: 0, coolDown: 5218)))
            .Init("MW Odaru", new State(new Wander(W(3.5)), new Shoot(9, count: 7, shootAngle: 51, projectileIndex: 0, coolDown: new Cooldown(3500, 300))))
            .Init("MW Yimi", new State(
                new Prioritize(new Follow(W(2.07), Wake, 6), new StayCloseToSpawn(W(1), 3)),
                new Shoot(11, count: 2, shootAngle: 9, projectileIndex: 0, coolDown: 804)))
            .Init("MW Scheev", new State(
                new State("charge",
                    new Prioritize(new Follow(W(6.5), Wake, 1), new Wander(W(3))),
                    new Shoot(9, projectileIndex: 0, coolDown: 802),
                    new TimedTransition(4000, "armored")),
                new State("armored",
                    new Flash(0x0adec5, 0.3, 10),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new StayCloseToSpawn(W(3), 2),
                    new TimedTransition(3000, "charge"))))
            .Init("MW Iawa", MwChaser(4.0, 0, new Shoot(2, count: 6, shootAngle: 60, projectileIndex: 0, coolDown: 1664)))
            .Init("MW Eati", MwChaser(6.4, 1,
                new Shoot(7, count: 2, shootAngle: 11, projectileIndex: 0, coolDown: 1807),
                new Shoot(7, count: 2, shootAngle: 11, projectileIndex: 1, coolDown: 1807)))
            .Init("MW Vorck", MwCircler(2.5, new MwLob(4, 75, 1600, 10, MwFight.Yellow, 4417)))
            .Init("MW Eango", new State(
                new Prioritize(new Orbit(2.7, 2.5, 10, "MW Vorv"), new Wander(W(1.5))),
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new MwHeal(50, 5000, 8, "MW Vorv")))
            .Init("MW Deyst", new State(
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new State("guard",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Orbit(3.9, 4, 12, "MW Utanu"),
                    new EntityNotExistsTransition("MW Utanu", 12, "free")),
                new State("free",
                    new Prioritize(new Follow(W(3.9), Wake, 0), new Wander(W(2))))))
            .Init("MW Yangu", new State(
                new StayCloseToSpawn(W(2.83), 2),
                new Shoot(8, count: 2, shootAngle: 10, projectileIndex: 0, predictive: 1, coolDown: 1500),
                new TransformOnDeath("MW Lauk", 2, 3)))

            // greater fairies
            .Init("MW Itani", MwChaser(2.0, 1, new Shoot(12, projectileIndex: 0, coolDown: 1609)))
            .Init("MW Eendi", MwDasher(5, 80, 4008))
            .Init("MW Oeti", MwBoomeranger(5.0, 4, 90, true))
            .Init("MW Queq", MwKeeper(2.5, 6.5, new MwConeShoot(11, 4, 20, 0, new Cooldown(2100, 500))))
            .Init("MW Rayr", MwPopper(7.0, 2.5, 8, 4))
            .Init("MW Darq", new State(new Wander(W(3.5)), new Shoot(8, count: 7, shootAngle: 25, projectileIndex: 0, coolDown: 5218)))
            .Init("MW Idrae", MwChaser(1.5, 5, new Shoot(8, count: 9, shootAngle: 40, projectileIndex: 0, coolDown: 3844)))
            .Init("MW Oshyu", new State(
                new Prioritize(new Orbit(5, 3, Wake), new Follow(W(5), Wake, 3)),
                new Shoot(16, count: 5, shootAngle: 72, projectileIndex: 0, coolDown: 601)))
            .Init("MW Iri", MwCircler(1.5, new MwLob(6, 105, 1600, 10, MwFight.Yellow, 5000)))
            .Init("MW Vorv", new State(
                new State("still", new PlayerWithinTransition(Wake, "charge")),
                new State("charge",
                    new Prioritize(new Follow(W(6.5), 20, 1), new Wander(W(2))),
                    new Shoot(8, projectileIndex: 1, coolDown: 201),
                    new Shoot(8, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 401))))
            .Init("MW Utanu", new State(
                new Prioritize(new StayBack(W(1.5), 5), new StayCloseToSpawn(W(0.7), 3)),
                new MwConeShoot(5, 5, 8, 0, 1500)))
            .Init("MW Urake", new State(
                new StayCloseToSpawn(W(1.41), 2),
                new Shoot(8, projectileIndex: 0, predictive: 1, coolDown: 2000),
                new TransformOnDeath("MW Yangu", 3, 4)))
            .Init("MW Oalei", new State(
                new State("fight",
                    new Prioritize(new Follow(W(5), Wake, 3), new Wander(W(2))),
                    new Shoot(10, projectileIndex: 0, coolDown: 1002),
                    new HpLessTransition(0.5, "split")),
                new State("split",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Spawn("MW Yimi", 2, 1, 100000),
                    new Spawn("MW Seus", 2, 1, 100000),
                    new TimedTransition(4000, "late")),
                new State("late",
                    new Prioritize(new Follow(W(5), Wake, 3), new Wander(W(2))),
                    new Shoot(10, projectileIndex: 0, coolDown: 1002))))
            .Init("MW Eashy", new State(
                new BackAndForth(W(4), 4),
                new Shoot(9, projectileIndex: 0, coolDown: 1029),
                new Spawn("MW Sek", 6, 0.5, 6000)));
    }
}
