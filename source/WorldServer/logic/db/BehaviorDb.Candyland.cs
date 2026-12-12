using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using WorldServer.logic.behaviors.@new.movements;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Candyland Hunting Grounds' monsters fight as Exalted Sanctum's do (its
        // BehaviorDb.Candyland.cs, AGPL-3.0, as this repository; speeds turned into ours), with our
        // loot. The world (core/worlds/impl/CandylandWorld.cs) places them, refills the glades and
        // calls the bosses; CandylandFights.cs holds the behaviours they need.
        private _ Candyland = () => Behav()
        .Init("Candy Gnome",
            new State(
                new State("Ini",
                    new Wander(speed: 0.4),
                    new PlayerWithinTransition(dist: 14, targetState: "Main", seeInvis: true)
                    ),
                new State("Main",
                    new Follow(speed: 1.4, acquireRange: 17, range: 6),
                    new TimedTransition(time: 1600, targetState: "Flee")
                    ),
                new State("Flee",
                    new PlayerWithinTransition(dist: 11, targetState: "RunAwayMed", seeInvis: true),
                    new PlayerWithinTransition(dist: 8, targetState: "RunAwayMedFast", seeInvis: true),
                    new PlayerWithinTransition(dist: 5, targetState: "RunAwayFast", seeInvis: true),
                    new PlayerWithinTransition(dist: 16, targetState: "RunAwaySlow", seeInvis: true)
                    ),
                new State("RunAwayFast",
                    new StayBack(speed: 1.9, distance: 30, entity: null),
                    new TimedRandomTransition(1000, false, "RunAwayMedFast", "RunAwayMed", "RunAwaySlow")
                    ),
                new State("RunAwayMedFast",
                    new StayBack(speed: 1.45, distance: 30, entity: null),
                    new TimedRandomTransition(1000, false, "RunAwayMed", "RunAwaySlow")
                    ),
                new State("RunAwayMed",
                    new StayBack(speed: 1.1, distance: 30, entity: null),
                    new TimedRandomTransition(1000, false, "RunAwayMedFast", "RunAwaySlow")
                    ),
                new State("RunAwaySlow",
                    new StayBack(speed: 0.8, distance: 30, entity: null),
                    new TimedRandomTransition(1000, false, "RunAwayMedFast", "RunAwayMed")
                    )
                ),
                new Threshold(0.01,
                    new ItemLoot(item: "Red Gumball", probability: 0.15),
                    new ItemLoot(item: "Purple Gumball", probability: 0.15),
                    new ItemLoot(item: "Blue Gumball", probability: 0.15),
                    new ItemLoot(item: "Green Gumball", probability: 0.15),
                    new ItemLoot(item: "Yellow Gumball", probability: 0.15)
                    )
            )
            .Init("MegaRototo",
                CandyBoss(
                    new State("bursts",
                        new Shoot(10, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1400),
                        new Shoot(10, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 1400),
                        new TimedTransition(4600, "breath"),
                        new HpLessTransition(0.667, "walk")
                        ),
                    new State("breath",
                        new Shoot(9.9, projectileIndex: 3, coolDown: 200),
                        new Shoot(9, 2, 16, projectileIndex: 2, coolDown: 400, coolDownOffset: 200),
                        new TimedTransition(6400, "bursts"),
                        new HpLessTransition(0.667, "walk")
                        ),
                    new State("walk",
                        new Prioritize(
                            new Follow(0.502, 15, 2),
                            new Wander(0.502)
                            ),
                        new TimedTransition(12000, "bursts again")
                        ),
                    new State("bursts again",
                        new Shoot(10, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1400),
                        new Shoot(10, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 1400),
                        new TimedTransition(4600, "breath again")
                        ),
                    new State("breath again",
                        new Shoot(9.9, projectileIndex: 3, coolDown: 200),
                        new Shoot(9, 2, 16, projectileIndex: 2, coolDown: 400, coolDownOffset: 200),
                        new TimedTransition(6400, "bursts again")
                        )
                    ),
                CandyBossLoot("Legacy Fairy Plate"),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(.005,
                    new ItemLoot("Cookie Generator", 0.01)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicPots()
                    ),
                new ItemLoot("Gummy Bear Generator", 0.01)
            )
            .Init("Spoiled Creampuff",
                CandyBoss(
                    new Prioritize(
                        new Charge(10.01, 9, coolDown: 4000),
                        new Follow(0.63, 15, 3),
                        new Wander(0.63)
                        ),
                    new CandyWobble(0, 16, 59, 1410),
                    new Shoot(6, 5, 12, projectileIndex: 1, coolDown: new Cooldown(2000, 400)),
                    new CandyKeepOne("Big Creampuff", 4800, 6000)
                    ),
                CandyBossLoot("Potion of Defense", "Potion of Attack", "Legacy Seal of the Enchanted Forest"),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(.005,
                    new ItemLoot("Cookie Generator", 0.01)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicPots()
                    ),
                new ItemLoot("Gummy Bear Generator", 0.01)
            )
            .Init("Desire Troll",
                CandyBoss(
                    new Prioritize(
                        new Follow(0.4, 15, 2),
                        new Wander(0.4)
                        ),
                    new Shoot(11.2, 3, 15, projectileIndex: 0, coolDown: 1410),
                    new Shoot(16, projectileIndex: 1, coolDown: new Cooldown(1600, 400)),
                    new Shoot(7, 5, 10, projectileIndex: 2, coolDown: 2000),
                    new Grenade(5, 200, 7.5, coolDown: 3000, color: 0xffff0000),
                    new Grenade(3, 160, 7.5, coolDown: 3000, color: 0xffff0000, coolDownOffset: 3200)
                    ),
                CandyBossLoot("Potion of Attack", "Potion of Wisdom", "Legacy Seal of the Enchanted Forest", "Mini Desire Troll Pet Stone"),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(.005,
                    new ItemLoot("Cookie Generator", 0.01)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicPots()
                    ),
                new ItemLoot("Gummy Bear Generator", 0.01)
            )

        .Init("Wishing Troll",
                new State(
                    new CandylandKill(),
                    new Prioritize(
                        new Follow(0.703, 12, 2),
                        new Wander(0.481)
                        ),
                    new Shoot(6, 3, 15, projectileIndex: 0, coolDown: 1410),
                    new Grenade(4, 150, 7.5, coolDown: 3000, color: 0xffff0000)
                    ))
            .Init("Swoll Fairy",
                CandyBoss(
                    new Prioritize(
                        new Follow(0.352, 15, 2),
                        new Wander(0.352)
                        ),
                    new Spawn("Fairy", maxChildren: 3, initialSpawn: 0, coolDown: 8000),
                    new State("ready",
                        new TimedRandomTransition(5800, false, "rings", "pairs")
                        ),
                    new State("rings",
                        new Shoot(15.4, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 1000),
                        new TimedTransition(4000, "rest")
                        ),
                    new State("rest",
                        new TimedTransition(2000, "rings 2")
                        ),
                    new State("rings 2",
                        new Shoot(15.4, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 1000),
                        new TimedTransition(4000, "rest 2")
                        ),
                    new State("rest 2",
                        new TimedTransition(2000, "pairs")
                        ),
                    new State("pairs",
                        new Shoot(15.3, 2, 30, projectileIndex: 0, coolDown: 600),
                        new CandyRun(2400, 3600, "rest 3")
                        ),
                    new State("rest 3",
                        new TimedTransition(2400, "rings")
                        )
                    ),
                CandyBossLoot("Potion of Defense", "Potion of Wisdom", "Legacy Fairy Plate"),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(.005,
                    new ItemLoot("Cookie Generator", 0.01)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicPots()
                    ),
                new ItemLoot("Valentine Generator", 0.005),
                new ItemLoot("Gummy Bear Generator", 0.01)
            )
        .Init("Unicorn",
             new State(
                    new CandylandKill(),
                    new State("wander",
                        new Wander(0.562),
                        new CandyWobble(0, 14, 52, 200),
                        new TimedTransition(3000, "charge")
                        ),
                    new State("charge",
                        new Charge(9.23, 12, coolDown: 2000),
                        new Shoot(6.5, 3, 10, projectileIndex: 1, coolDown: 400),
                        new TimedTransition(1200, "wander")
                        )
                    ))
         .Init("Spilled Icecream",
             new State(
                    new Prioritize(
                        new StayBack(0.703, 4),
                        new Wander(0.481)
                        ),
                    new Shoot(7, 3, 6, projectileIndex: 0, coolDown: 1410)
                    ))
            .Init("Gigacorn",
                CandyBoss(
                    new Prioritize(
                        new Charge(9.68, 10, coolDown: 5000),
                        new Follow(0.562, 15, 3),
                        new Wander(0.562)
                        ),
                    new State("horns",
                        new CandyWobble(0, 14, 52, 200),
                        new CandyRun(1200, 4400, "bricks")
                        ),
                    new State("bricks",
                        new Shoot(6.5, 3, 10, projectileIndex: 1, coolDown: 400),
                        new CandyRun(400, 1200, "horns")
                        )
                    ),
                CandyBossLoot("Potion of Attack", "Potion of Wisdom", "Legacy Pixie-Enchanted Sword"),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(.005,
                    new ItemLoot("Cookie Generator", 0.01)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicPots()
                    ),
                new ItemLoot("Gummy Bear Generator", 0.01)
            )
            .Init("Candyland Spawner",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("Ini",
                        new PlayerWithinTransition(dist: 16, targetState: "Start Wave")
                        ),
                    new State("Start Wave",
                        new Spawn(children: "Candyland Boss Spawner", maxChildren: 1, initialSpawn: 1, givesNoXp: true),
                        new SpawnGroup(group: "Candy Creature", maxChildren: 6, initialSpawn: 1, radius: 8),
                        new TimedTransition(time: 100, targetState: "Wait for Wave")
                        ),
                    new State("Wait for Wave",
                        new EntitiesNotExistsTransition(16, "Wait for Room Exit",
                            "Unicorn", "Hard Candy", "Beefy Fairy", "Fairy", "Wishing Troll",
                            "Spilled Icecream", "Big Creampuff", "Small Creampuff", "Tiny Rototo", "Rototo")
                        ),
                    new State("Wait for Room Exit",
                        new NoPlayerWithinTransition(dist: 16, targetState: "Wait for Boss Spawn")
                        ),
                    new State("Wait for Boss Spawn",
                        new TimedTransition(time: 1000, targetState: "Wait for Boss")
                        ),
                    new State("Wait for Boss",
                        new EntitiesNotExistsTransition(16, "Wait for Player",
                            "Spoiled Creampuff", "Gigacorn", "Desire Troll", "MegaRototo", "Swoll Fairy")
                        ),
                    new State("Wait for Player",
                        new PlayerWithinTransition(dist: 16, targetState: "Spawn Wave")
                        ),
                    new State("Spawn Wave",
                        new SpawnGroup(group: "Candy Creature", maxChildren: 6, initialSpawn: 1, radius: 8),
                        new TimedTransition(time: 100, targetState: "Wait for Wave")
                        )
                )
            )
            .Init("Candyland Boss Spawner",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)
                    ))

            .Init("Fairy",
                new State(
                    new Prioritize(
                        new Orbit(5.18, 4, 12),
                        new Wander(0.592)
                        ),
                    new State("one",
                        new Shoot(6, coolDown: 1000),
                        new CandyRun(1000, 3000, "two")
                        ),
                    new State("two",
                        new Shoot(6, 2, 30, coolDown: 1000),
                        new CandyRun(1000, 3000, "one")
                        )
                    ))
        .Init("Beefy Fairy",
                new State(
                    new CandylandKill(),
                    new Wander(0.346),
                    new Spawn("Fairy", maxChildren: 3, initialSpawn: 1, coolDown: 6000),
                    new State("rest",
                        new TimedTransition(3000, "beam")
                        ),
                    new State("beam",
                        new CandyWobble(0, 7.7, 52, 200, 2, 30),
                        new TimedTransition(2000, "rest")
                        )
                    ),
                new ItemLoot(item: "Fairy Ring", probability: 0.01)
            )
            .Init("Big Creampuff",
                new State(
                    new CandylandKill(),
                    new Shoot(12, projectileIndex: 0, coolDown: 1410),
                    new Shoot(6, 5, 12, projectileIndex: 1, coolDown: 810),
                    new Spawn("Small Creampuff", maxChildren: 3, initialSpawn: 0, coolDown: 7000),
                    new Prioritize(
                        new Charge(8.51, 10, coolDown: 3000),
                        new StayBack(0.703, 7)
                        )
                    ),
                new ItemLoot("Kirby Generator", 0.01)
            )
            .Init("Small Creampuff",
                new State(
                    new Shoot(4, 3, 12, projectileIndex: 1, coolDown: 1010),
                    new Prioritize(
                        new Charge(7.4, 7, coolDown: 3000),
                        new Wander(0.481)
                        )
                    ))
        .Init("Hard Candy",
                new State(
                    new Prioritize(
                        new StayBack(0.703, 6),
                        new Wander(0.481)
                        ),
                    new State("one",
                        new Shoot(12, projectileIndex: 0, coolDown: 1600),
                        new CandyRun(1600, 6400, "three")
                        ),
                    new State("three",
                        new Shoot(12, 3, 6, projectileIndex: 0, coolDown: 1600),
                        new TimedTransition(1600, "one")
                        )
                    ))
            .Init("Tiny Rototo",
                new State(
                    new Shoot(4, 4, 90, projectileIndex: 0, fixedAngle: 45, coolDown: 1410),
                    new Shoot(4, 4, 90, projectileIndex: 1, fixedAngle: 0, coolDown: 1410),
                    new Prioritize(
                        new Orbit(4.07, 2, 8, "Rototo", radiusVariance: 0.5),
                        new Charge(7.4, 6, coolDown: 3000),
                        new Wander(0.481)
                        )
                    ))
            .Init("Butterfly",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new Wander(0.278)
                    ))
            // the MegaRototo's kin: it keeps back until hurt, then fights; its death may bring the MegaRototo
            .Init("Rototo",
                new State(
                    new CandylandKill(),
                    new State("passive",
                        new StayBack(0.8, 4),
                        new HpLessTransition(0.667, "angry")
                        ),
                    new State("angry",
                        new Prioritize(
                            new Follow(0.8, 12, 1),
                            new Wander(0.481)
                            ),
                        new Shoot(8, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1410),
                        new Shoot(8, 4, 90, projectileIndex: 0, fixedAngle: 45, coolDown: 1410)
                        )
                    ),
                new ItemLoot("Red Gumball", 0.04),
                new ItemLoot("Purple Gumball", 0.04)
            )
            // it stands in its room and spills gumballs when broken (RealmEye, Gumball Machine)
            .Init("Gumball Machine",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.StasisImmune, true)
                ),
                new Threshold(0.01,
                    new ItemLoot(item: "Red Gumball", probability: 0.3),
                    new ItemLoot(item: "Purple Gumball", probability: 0.3),
                    new ItemLoot(item: "Blue Gumball", probability: 0.3),
                    new ItemLoot(item: "Green Gumball", probability: 0.3),
                    new ItemLoot(item: "Yellow Gumball", probability: 0.3),
                    new ItemLoot(item: "Rock Candy", probability: 0.1),
                    new ItemLoot(item: "Candy Ring", probability: 0.005)
                    )
            )
            // the final boss: it comes to the spawn once each of the five bosses has fallen
            // (CandylandWorld), stands still, wakes untouchable, then chases players with three arms
            // of happy magic; its death clears the dungeon and opens the Realm Portal
            .Init("Cupcake",
                new State(
                    new ScaleHP2(20),
                    new CandylandKill(),
                    new State("still",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new TimedTransition(10850, "waking")
                        ),
                    new State("waking",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Prioritize(
                            new Follow(0.562, 20, 1),
                            new Wander(0.562)
                            ),
                        new TimedTransition(5000, "fight")
                        ),
                    new State("fight",
                        new Prioritize(
                            new Charge(8.29, 9, coolDown: 4000),
                            new Follow(0.562, 20, 1),
                            new Wander(0.562)
                            ),
                        new CandyArms(1, 0, 3, 3, 25, 25, 1810, 1200)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Candy-Coated Armor", 0.015),
                    new ItemLoot("Candy Ring", 0.03),
                    new ItemLoot("Legacy Pixie-Enchanted Sword", 0.02),
                    new ItemLoot("Legacy Seal of the Enchanted Forest", 0.02),
                    new ItemLoot("Legacy Fairy Plate", 0.02),
                    new ItemLoot("Legacy Ring of Pure Wishes", 0.02),
                    new ItemLoot("Rock Candy", 0.3),
                    new ItemLoot("Red Gumball", 0.3),
                    new ItemLoot("Purple Gumball", 0.3),
                    new ItemLoot("Blue Gumball", 0.3),
                    new ItemLoot("Green Gumball", 0.3),
                    new ItemLoot("Yellow Gumball", 0.3),
                    new ItemLoot("Candy Key", 0.1, 0, 0.03),
                    new TierLoot(11, ItemType.Weapon, 0.12),
                    new TierLoot(12, ItemType.Armor, 0.12),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.1)
                    )
            )
        ;

        // a boss the Candyland calls (CandylandWorld): untouchable until it may fight (CandyArrival), then
        // its fight; its death counts towards the Cupcake
        private static State CandyBoss(params IStateChildren[] fight) =>
            new State(
                new CandylandKill(),
                new State("arrive",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new CandyArrival("fight")
                    ),
                new State("fight", fight)
                );

        // what every Candyland boss drops (RealmEye's drops table), with its own extras: its stat
        // potions at half, its piece of the Swoll Paladin set at 1%, or a pet stone
        private static Threshold CandyBossLoot(params string[] extras)
        {
            var loot = new System.Collections.Generic.List<MobDrops>
            {
                new ItemLoot("Candy-Coated Armor", 0.005),
                new ItemLoot("Candy Ring", 0.01),
                new ItemLoot("Legacy Ring of Pure Wishes", 0.01),
                new ItemLoot("Rock Candy", 0.15),
                new ItemLoot("Red Gumball", 0.15),
                new ItemLoot("Purple Gumball", 0.15),
                new ItemLoot("Blue Gumball", 0.15),
                new ItemLoot("Green Gumball", 0.15),
                new ItemLoot("Yellow Gumball", 0.15),
            };
            foreach (var item in extras)
                loot.Add(new ItemLoot(item, item.StartsWith("Potion of") ? 0.5 : item.EndsWith("Pet Stone") ? 0.005 : 0.01));
            return new Threshold(0.01, loot.ToArray());
        }
    }
}
