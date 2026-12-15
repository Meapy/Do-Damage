using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Parasite Chambers as Exalted Sanctum fights them (AGPL-3.0, as this repository; its
        // BehaviorDb.ParasiteChambers.cs, OryxInfested.cs and OryxInfestedHosts.cs, with
        // ParasiteFights.cs), laid out by ParasiteWorld; our health and loot.
        // - Barrels stand on their slots: walk into one and it rolls away from you and bursts
        //   where it stops or hits a monster, for about 1,000 damage, breaking armour round it
        //   (yours too) and opening any shield until its next phase. A new one stands there after.
        // - The three kinds of colony are shielded (they lose it to a barrel, and take it back at
        //   half health); each lights its room when it dies.
        // - The Nightmare Colony, in the wall, sleeps shielded until a barrel bursts on it
        //   (NightmareColonyFight).
        // - pD Blockades need no behaviour: destructible walls between the rooms.
        private _ ParasiteChambers = () => Behav()
        .Init("pD Barrel",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new RollingBarrel(speed: 7.5f, range: 7.5f, respawnMs: 2400, readyMs: 1800, flashMs: 1400, boom: "pD Barrel Explosion",
                    boomMs: 800, breaksPlayers: true, lateBlast: true)
                )
            )
        .Init("pD Boss",
            new State(
                new ScaleHP2(20),
                new NightmareColonyFight()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Life", 1),
                new ItemLoot("Potion of Mana", 1),
                new ItemLoot("pD Tome", 0.005),
                new ItemLoot("pD Scepter", 0.005),
                // (no pD Armor: an <Admin/> item, staff only)
                new ItemLoot("pD Spell", 0.005)
                )
            )
        .Init("pD Boss Support",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)
                )
            )

        #region The colonies
        .Init("pD Blob Colony",
            ParasiteColony(second => new IStateChildren[]
            {
                new Grenade(3, 150, 8, coolDown: second ? 1400 : 2000)
            },
                new ColonyPairs(5000, 4, 6, 15, "pD Blob", "pD Blob Guardian")),
            ParasiteColonyLoot()
            )
        .Init("pD Pterasite Colony",
            ParasiteColony(second => new IStateChildren[0],
                new Spawn("pD Pterasite", 2, 1, 999999)),
            ParasiteColonyLoot()
            )
        .Init("pD Swarm Colony",
            ParasiteColony(second => new IStateChildren[]
            {
                new Shoot(20, projectileIndex: 1, fixedAngle: 0, coolDown: 1000),
                new Shoot(20, projectileIndex: 3, fixedAngle: 0, coolDown: 1000, coolDownOffset: 200),
                new Shoot(20, projectileIndex: 4, fixedAngle: 90, coolDown: 2000, coolDownOffset: 200),
                new Shoot(20, 4, 3, projectileIndex: 2, coolDown: 1400, coolDownOffset: 200)
            }),
            ParasiteColonyLoot()
            )
        .Init("pD Blob",
            ParasiteBlob(0.37, 3,
                () => new IStateChildren[]
                {
                    new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2000),
                    new Shoot(15, projectileIndex: 0, coolDown: 2000, coolDownOffset: 1000)
                })
            )
        .Init("pD Blob Guardian",
            ParasiteBlob(0.31, 4,
                () => new IStateChildren[]
                {
                    new Shoot(15, 4, 50, projectileIndex: 0, coolDown: 2000),
                    new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2000, coolDownOffset: 1000)
                }),
            new ItemLoot("Health Potion", 0.02)
            )
        .Init("pD Blob Scout",
            new State(
                new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2200),
                new Prioritize(new Follow(EsWalk(0.68), 15, 2), new Wander(EsWalk(0.4)))
                )
            )
        // they guard their colony and drop bombs; orphaned, they wander off
        .Init("pD Pterasite",
            new State(
                new Shoot(12, 4, 90, projectileIndex: 0, coolDown: 1600),
                new DropObject("pD Pterasite Bomb", 6, 1600),
                new State("Guard",
                    new Prioritize(new Protect(EsWalk(0.62), "pD Pterasite Colony", 15, 6, 3), new Wander(EsWalk(0.62))),
                    new EntitiesNotExistsTransition(15, "Orphan", "pD Pterasite Colony")
                    ),
                new State("Orphan",
                    new Wander(EsWalk(0.62)),
                    new Decay(25700)
                    )
                )
            )
        .Init("pD Pterasite Bomb",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new State("Fuse", new TimedTransition(600, "Pop")),
                new State("Pop",
                    new Shoot(99, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                    new FungalSlam(2, 120, 0xff4040, 999999),
                    new TimedTransition(200, "Gone")
                    ),
                new State("Gone", new Suicide())
                )
            )
        #endregion

        #region The hosts
        .Init("pD Painling",
            new State(
                new State("Run", new Follow(EsWalk(1.15), 20, 0), new PlayerWithinTransition(1.5, "Flash")),
                new State("Flash", new Follow(EsWalk(1.15), 20, 0), new Flash(0xffff0000, 0.4, 6), new TimedTransition(200, "Still")),
                new State("Still", new TimedTransition(1000, "Burst")),
                new State("Burst",
                    new Shoot(99, 10, 36, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                    new BlastLeaving(2.4, 150, "pD Painling Explosion", 400),
                    new TimedTransition(200, "Gone")
                    ),
                new State("Gone", new Suicide())
                ),
            new ItemLoot("Magic Potion", 0.05)
            )
        .Init("pD Stalker",
            ParasiteHost(0.12, new Shoot(20, 2, 30, projectileIndex: 0, coolDown: 400)),
            new ItemLoot("Health Potion", 0.05)
            )
        .Init("pD Walker",
            ParasiteWalker(0.59, new Shoot(20, projectileIndex: 0, coolDown: 400)),
            new ItemLoot("Health Potion", 0.05)
            )
        .Init("pD Maw",
            ParasiteHost(0.37,
                new Shoot(20, 2, 0, projectileIndex: 0, coolDown: 800),
                new Shoot(20, 2, 0, projectileIndex: 1, coolDown: 800),
                new Shoot(3, 3, 20, projectileIndex: 2, coolDown: 800)),
            new ItemLoot("Health Potion", 0.05)
            )
        .Init("pD Tongue",
            ParasiteHost(0.62,
                new State("Spread",
                    new Shoot(20, 7, 30, projectileIndex: 0, coolDown: 1200),
                    new Shoot(20, 6, 30, projectileIndex: 0, coolDown: 1200, coolDownOffset: 600),
                    new TimedTransition(3000, "Aimed")
                    ),
                new State("Aimed",
                    new Shoot(20, 2, 40, projectileIndex: 0, coolDown: 800),
                    new Shoot(20, projectileIndex: 0, coolDown: 800, coolDownOffset: 400),
                    new TimedTransition(3200, "Spread")
                    )),
            new ItemLoot("Health Potion", 0.05)
            )
        .Init("pD Swords",
            new State(
                new Shoot(9, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(EsWalk(0.77), 10, 1), new Follow(EsWalk(0.37), 15, 1), new Wander(EsWalk(0.37)))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("pD Daggers",
            new State(
                new Shoot(9, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(EsWalk(0.86), 10, 4), new Follow(EsWalk(0.32), 15, 4), new Wander(EsWalk(0.32)))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("pD Katanas",
            new State(
                new Shoot(14, projectileIndex: 0, coolDown: 400),
                new Prioritize(new TangentChase(EsWalk(0.95), 10, 4, EsWalk(0.62), 15), new Wander(EsWalk(0.62)))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("pD Bows",
            new State(
                new Shoot(8, 3, 8, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(EsWalk(0.59), 8, 5), new Wander(EsWalk(0.37)))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("pD Staves",
            new State(
                new Shoot(18, 2, 0, projectileIndex: 0, coolDown: 200),
                new StayCloseToSpawn(EsWalk(0.37), 2),
                new Wander(EsWalk(0.37))
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("pD Wands",
            new State(
                new Shoot(12, projectileIndex: 0, coolDown: 400),
                new Prioritize(new StayBack(EsWalk(0.37), 10), new Follow(EsWalk(0.37), 15, 11), new Wander(EsWalk(0.37)))
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        #endregion

        #region The treasure room and the obstacles
        .Init("pD Blood Slurp",
            new State(
                new Shoot(10, 3, 9, projectileIndex: 0, coolDown: 1600),
                new Shoot(10, 6, 60, projectileIndex: 1, fixedAngle: 330, coolDown: 1600),
                new Shoot(10, 6, 60, projectileIndex: 1, fixedAngle: 0, coolDown: 1600, coolDownOffset: 400),
                new StayCloseToSpawn(EsWalk(0.1), 2),
                new Wander(EsWalk(0.1))
                ),
            new ItemLoot("Magic Potion", 0.1)
            )
        .Init("pD Infested Chest",
            new State(),
            new Threshold(0.01,
                new ItemLoot("Potion of Life", 0.5),
                new ItemLoot("Potion of Mana", 0.5),
                new ItemLoot("pD Tome", 0.004),
                new ItemLoot("pD Scepter", 0.004)
                )
            )
        // bursts when walked up to (or broken)
        .Init("pD Obstacle",
            new State(new ObstacleFuse())
            )
        .Init("pD Obstacle Explosion",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new RingOnce(0, 12, 30, 0, 15),
                new Decay(400)
                )
            );
        #endregion

        // shielded while it works; a barrel takes the shield, and it takes it back at half health
        private static State ParasiteColony(System.Func<bool, IStateChildren[]> work, params IStateChildren[] whole) =>
            new State(whole.Concat(new IStateChildren[]
            {
                new ColonyLights(),
                new State("Shield1", work(false).Concat(new IStateChildren[]
                {
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new HpLessTransition(0.5, "Shield2")
                }).ToArray()),
                new State("Shield2", work(true).Concat(new IStateChildren[]
                {
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                }).ToArray()),
            }).ToArray());

        private static State ParasiteHost(double speed, params IStateChildren[] fire) =>
            new State(fire.Concat(new IStateChildren[] { new Follow(EsWalk(speed), 20, 1), new Wander(EsWalk(0.2)) }).ToArray());

        // chases and blasts round itself, then circles
        private static State ParasiteWalker(double speed, params IStateChildren[] fire) =>
            new State(
                new State("Idle", new Wander(EsWalk(0.2)), new PlayerWithinTransition(20, "Chase")),
                new State("Fight",
                    new NoPlayerWithinTransition(20, "Idle"),
                    new State("Chase", fire.Concat(new IStateChildren[]
                    {
                        new Follow(EsWalk(speed), 20, 1), new Wander(EsWalk(0.2)), new FungalSlam(3, 110, 0xff4040, 400),
                        new TimedTransition(2000, "Circle")
                    }).ToArray()),
                    new State("Circle", fire.Concat(new IStateChildren[]
                    {
                        new CircleInPlace(EsWalk(speed), 1.4), new TimedTransition(3400, "Chase")
                    }).ToArray())));

        // round its colony while it lives, then after you
        private static State ParasiteBlob(double speed, double radius, System.Func<IStateChildren[]> fire) =>
            new State(
                new State("Circle", fire().Concat(new IStateChildren[]
                {
                    new Prioritize(new Protect(EsWalk(speed), "pD Blob Colony", 15, radius, 1.5), new Wander(EsWalk(speed))),
                    new EntitiesNotExistsTransition(15, "Chase", "pD Blob Colony")
                }).ToArray()),
                new State("Chase", fire().Concat(new IStateChildren[] { new Follow(EsWalk(speed), 15, 2) }).ToArray()));

        private static Threshold ParasiteColonyLoot() =>
            new Threshold(0.05,
                new ItemLoot("Potion of Vitality", 0.1)
                );
    }
}
