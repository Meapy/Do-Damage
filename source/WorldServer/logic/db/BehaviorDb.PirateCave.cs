#region

using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

#endregion

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Dreadstump's shots, by projectile: his cutlass, the cannonball he eats, his pistol shot
        // and the cannons' balls
        private const int DreadBlade = 0;
        private const int DreadCannonball = 1;
        private const int DreadShot = 2;
        private const int DreadBroadside = 3;

        private _ PirateCave = () => PirateCaveBehaviours(Behav(), false);
        private _ ElderPirateCave = () => PirateCaveBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor PirateCaveBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("Dreadstump the Pirate King"),
                new State(
                    new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Pirate Cave Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    // Exalted Sanctum's fight (AGPL-3.0): asleep and untouchable until a player
                    // comes near; he keeps away, then circles with his cutlass and shot and eats
                    // cannonballs; below 35% he takes to his mast (his spawn point: there is no ship
                    // here) and calls the cannons (Broadsides), which fire across his room to the
                    // end; below 25% he insults you between volleys, armoured.
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Prioritize(
                            new StayCloseToSpawn(EsWalk(0.2), 2),
                            new Wander(EsWalk(0.01))
                            ),
                        new PlayerWithinTransition(8, "waking")
                        ),
                    new State("waking",
                        new TimedTransition(2800, "keep away")
                        ),
                    new State("keep away",
                        new Taunt("Hah! I'll drink my rum out of your skull!", "Hah! I'll cut ye into parrot crackers!"),
                        new Prioritize(
                            new StayBack(EsWalk(0.5), 7),
                            new Wander(EsWalk(0.3))
                            ),
                        new Shoot(14, projectileIndex: DreadBlade, coolDownOffset: 1, coolDown: Cd(600)),
                        new HpLessTransition(0.85, "circling")
                        ),
                    new State("circling",
                        new Taunt("Arrrr..."),
                        new Prioritize(
                            new Orbit(EsTps(0.5), 5, 14, speedVariance: 0.3, radiusVariance: 0.5),
                            new Wander(EsWalk(0.3))
                            ),
                        new HpLessTransition(0.35, "to the mast"),
                        new State("cutlass and shot",
                            new Shoot(14, projectileIndex: DreadShot, coolDownOffset: 1, coolDown: Cd(2000)),
                            new Shoot(14, projectileIndex: DreadBlade, coolDownOffset: 600, coolDown: Cd(1000)),
                            new TimedTransition(5000, "eat cannonballs")
                            ),
                        new State("eat cannonballs",
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new Flash(0xffff0000, 0.2, 9),
                            new Taunt("Eat cannonballs!"),
                            new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 1800, coolDown: 10000),
                            new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 2400, coolDown: 10000),
                            new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 3000, coolDown: 10000),
                            new Shoot(14, projectileIndex: DreadShot, coolDownOffset: 4000, coolDown: 10000),
                            new TimedTransition(4200, "cutlass and shot")
                            )
                        ),
                    new State("to the mast",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt("I'll turn you into a hearth-rug!", "Ye trifle with the strongest fleet on the high seas!"),
                        new CircleSpawn(EsWalk(0.77), 3),
                        new TimedTransition(3200, "fire the cannons")
                        ),
                    new State("cannons",
                        new Broadsides(DreadBroadside, 3, 4, new Cooldown(Cd(2800), 800)),
                        new State("fire the cannons",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Taunt("Fire the cannons!"),
                            new CircleSpawn(EsWalk(0.3), 3.5),
                            new TimedTransition(2000, "at the mast")
                            ),
                        new State("at the mast",
                            new CircleSpawn(EsWalk(0.3), 3.5),
                            new Shoot(14, count: 2, shootAngle: 9, projectileIndex: DreadBlade, coolDownOffset: 1, coolDown: Cd(1000)),
                            new Shoot(14, count: 3, shootAngle: 15, projectileIndex: DreadShot, coolDownOffset: 1, coolDown: Cd(2400)),
                            new HpLessTransition(0.25, "insult")
                            ),
                        new State("last stand",
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new CircleSpawn(EsWalk(0.3), 3.5),
                            new State("insult",
                                new Flash(0xffff0000, 0.2, 8),
                                new Taunt("Macrocephalic baboon!", "Antediluvian jobbernowl!", "Ten thousand thundering typhoons!", "You odd-toed ungulate!", "Blue-blistering barnacles!"),
                                new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 1600, coolDown: 10000),
                                new Shoot(14, count: 3, shootAngle: 12, projectileIndex: DreadShot, coolDownOffset: 1600, coolDown: 10000),
                                new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 2400, coolDown: 10000),
                                new Shoot(14, count: 3, shootAngle: 12, projectileIndex: DreadShot, coolDownOffset: 2400, coolDown: 10000),
                                new Shoot(14, projectileIndex: DreadCannonball, coolDownOffset: 3200, coolDown: 10000),
                                new Shoot(14, count: 3, shootAngle: 12, projectileIndex: DreadShot, coolDownOffset: 3200, coolDown: 10000),
                                new TimedTransition(4200, "broadsides")
                                ),
                            new State("broadsides",
                                new Shoot(14, count: 2, shootAngle: 9, projectileIndex: DreadBlade, coolDownOffset: 1, coolDown: Cd(1000)),
                                new Shoot(14, count: 3, shootAngle: 15, projectileIndex: DreadShot, coolDownOffset: 1, coolDown: Cd(2400)),
                                new TimedTransition(5000, "insult")
                                )
                            )
                        )
                    ),
                new Threshold(0.03,
                    new ItemLoot("Monkey Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Pirate Cave Key", 0.01)
                    ),
                new TierLoot(4, ItemType.Weapon, 0.01),
                new TierLoot(3, ItemType.Weapon, 0.05),
                new TierLoot(2, ItemType.Weapon, 0.15),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(2, ItemType.Armor, 0.1),
                new TierLoot(3, ItemType.Armor, 0.05),
                new TierLoot(4, ItemType.Armor, 0.01),
                new TierLoot(1, ItemType.Ring, 0.1),
                // the lowest tiers, which nothing else here dropped: the T0 ring (the Ring of Minor
                // Defense), T2 abilities and rings, and the Spiral Shuriken and Firebrand Staff more often
                new TierLoot(0, ItemType.Ring, 0.2),
                new TierLoot(2, ItemType.Ability, 0.15),
                new TierLoot(2, ItemType.Ring, 0.05),
                new ItemLoot("Spiral Shuriken", 0.04),
                new ItemLoot("Firebrand Staff", 0.04),
                new ItemLoot("Pirate Rum", 0.01), Elder("Dreadstump the Pirate King"),
                ElderLoot(0.03, new ItemLoot("Elder Pirate Cave Key", 0.01)),
                // the Elder dungeon's Potion of Max
                ElderLoot(0.01, new ItemLoot("Potion of Max Attack", 0.025)))
            .Init(E("Pirate Lieutenant"),
                new State(
                    new Prioritize(
                        new Protect(0.4, N("Dreadstump the Pirate King"), protectionRange: 6),
                        new Wander(0.5),
                        new Follow(1, 6, 1, -1, 0)
                        ),
                    new Shoot(radius: 7, projectileIndex: 0, predictive: 1, coolDown: Cd(1500))
                    ),
                new TierLoot(3, ItemType.Weapon, 0.05),
                new TierLoot(2, ItemType.Weapon, 0.15),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new TierLoot(2, ItemType.Ability, 0.08),
                new TierLoot(0, ItemType.Ring, 0.05),
                new ItemLoot("Pirate Rum", 0.01), Elder("Pirate Lieutenant"))
            .Init(E("Pirate Captain"),
                new State(
                    new Prioritize(
                        new Protect(0.4, N("Dreadstump the Pirate King"), protectionRange: 6),
                        new Wander(0.5),
                        new Follow(1, 6, 1, -1, 0)
                        ),
                    new Shoot(radius: 7, projectileIndex: 0, predictive: 1, coolDown: Cd(1500))
                    ),
                new TierLoot(3, ItemType.Weapon, 0.05),
                new TierLoot(2, ItemType.Weapon, 0.15),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new TierLoot(2, ItemType.Ability, 0.08),
                new TierLoot(0, ItemType.Ring, 0.05),
                new ItemLoot("Pirate Rum", 0.01) //swiggity
                , Elder("Pirate Captain"))
            .Init(E("Pirate Commander"),
                new State(
                    new Prioritize(
                        new Protect(0.4, N("Dreadstump the Pirate King"), protectionRange: 6),
                        new Wander(0.5)
                        ),
                    new Shoot(radius: 7, projectileIndex: 0, predictive: 1, coolDown: Cd(1500))
                    ),
                new TierLoot(3, ItemType.Weapon, 0.05),
                new TierLoot(2, ItemType.Weapon, 0.15),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new TierLoot(2, ItemType.Ability, 0.08),
                new TierLoot(0, ItemType.Ring, 0.05),
                new ItemLoot("Pirate Rum", 0.01) //swooty
                , Elder("Pirate Commander"))
            .Init(E("Cave Pirate Brawler"),
                new State(
                    new State("that",
                        new Follow(1, 6, 1, -1, 0),
                        new Wander(0.3),
                        new Shoot(radius: 5, count: 1, projectileIndex: 0, coolDown: Cd(1000))
                        )
                    ),
                new ItemLoot("Magic Potion", 0.2), new TierLoot(0, ItemType.Ring, 0.05), Elder("Cave Pirate Brawler"))
            .Init(E("Cave Pirate Sailor"),
                new State(
                    new State("booty",
                        new Wander(0.4),
                        new Follow(0.8, 6, 1, -1, 0),
                        new Shoot(radius: 5, count: 1, projectileIndex: 0, coolDown: Cd(1000))
                        )
                    ),
                new ItemLoot("Magic Potion", 0.2), new TierLoot(0, ItemType.Ring, 0.05), Elder("Cave Pirate Sailor"))
            .Init(E("Cave Pirate Cabin Boy"),
                new State(
                    new Prioritize(
                        new Wander(0.5)
                        )
                    ),
                new TierLoot(1, ItemType.Weapon, 0.4), new TierLoot(0, ItemType.Weapon, 0.15), Elder("Cave Pirate Cabin Boy"))
            .Init(E("Cave Pirate Macaw"),
                new State(
                    new Prioritize(
                        new Wander(0.5)
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2), new TierLoot(0, ItemType.Ability, 0.1), Elder("Cave Pirate Macaw"))
            .Init(E("Cave Pirate Moll"),
                new State(
                    new Prioritize(
                        new Wander(0.1)
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2), new TierLoot(0, ItemType.Ability, 0.1), Elder("Cave Pirate Moll"))
            .Init(E("Cave Pirate Monkey"),
                new State(
                    new Prioritize(
                        new Wander(0.1)
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2), new TierLoot(0, ItemType.Ability, 0.1), Elder("Cave Pirate Monkey"))
            .Init(E("Cave Pirate Parrot"),
                new State(
                    new Prioritize(
                        new Wander(0.1)
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2), new TierLoot(0, ItemType.Ability, 0.1), Elder("Cave Pirate Parrot"))
            .Init(E("Cave Pirate Hunchback"),
                new State(
                    new Prioritize(
                        new Wander(0.5)
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2), new TierLoot(0, ItemType.Ability, 0.1), Elder("Cave Pirate Hunchback"))
            .Init(E("Cave Pirate Veteran"),
                new State(
                    new State("woot",
                        new Follow(1, 6, 1, -1, 0),
                        new Wander(0.4),
                        new Shoot(radius: 5, count: 1, projectileIndex: 0, coolDown: Cd(1000))
                        )
                    ),
                new ItemLoot("Magic Potion", 0.2), new TierLoot(0, ItemType.Ring, 0.05), Elder("Cave Pirate Veteran"))
            .Init(E("Pirate Admiral"),
                new State(
                    new Prioritize(
                        new Protect(0.4, N("Dreadstump the Pirate King"), protectionRange: 6),
                        new Wander(0.5),
                        new Follow(1, 6, 1, -1, 0)
                        ),
                    new Shoot(radius: 7, projectileIndex: 0, predictive: 1, coolDown: Cd(1500))
                    ),
                new TierLoot(3, ItemType.Weapon, 0.05),
                new TierLoot(2, ItemType.Weapon, 0.15),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(2, ItemType.Armor, 0.1),
                new TierLoot(1, ItemType.Ring, 0.1),
                new TierLoot(2, ItemType.Ability, 0.08),
                new TierLoot(0, ItemType.Ring, 0.05),
                new ItemLoot("Pirate Rum", 0.01) //coming for that booty
                , Elder("Pirate Admiral"));
        }
    }
}
