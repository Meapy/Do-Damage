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
        private _ DavyJones = () => DavyJonesBehaviours(Behav(), false);
        private _ ElderDavyJones = () => DavyJonesBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor DavyJonesBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("Davy Jones"),
                new State(
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Davy Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    new ScaleHP2(20),
                    new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                    // hidden until a player comes near; then he chases, walks with his pirates
                    // while lanterns are lit, and can be hurt only with every lantern by him lit
                    // (LockerFights.cs)
                    new DavyFight(N("Ghost Lanturn On"), N("Ghost Lanturn Off"), N("Ghost Pirate Sr"), elder ? 0.75 : 1)
                    ),
                new Threshold(0.03,
                    new ItemLoot("Spirit Dagger", 0.006),
                    new ItemLoot("Spectral Cloth Armor", 0.01),
                    new ItemLoot("Captain's Ring", 0.01),
                    new ItemLoot("Ghostly Prism", 0.01),
                    new ItemLoot("Dead Man's Handshake", elder ? 0.006 : 0.004)
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Lil' Davy Jones Generator", elder ? 0.02 : 0.01),
                    new ItemLoot("Davy's Key", 0.009, 0, 0.03),
                    new ItemLoot("Ruby Gemstone", 0.02),
                    new ItemLoot("Golden Chalice", 0.025),
                    new ItemLoot("Pearl Necklace", 0.035)
                    ), Elder("Davy Jones"),
                ElderLoot(0.005, new ItemLoot("Elder Davy Key", 0.009)),
                // the Elder dungeon's Potion of Max
                ElderLoot(0.01, new ItemLoot("Potion of Max Wisdom", 0.025)))
            // a dark lantern mends itself; below a tenth of its health it lights
            .Init(E("Ghost Lanturn Off"),
                new State(
                    new LanternMend(N("Ghost Lanturn On"), elder ? 110 : 80),
                    // one finished off at once lights all the same
                    new TransformOnDeath(N("Ghost Lanturn On"))
                    ), Elder("Ghost Lanturn Off"))
            // a lit lantern can't be hurt; after 23 s it goes dark again while any by it is dark
            .Init(E("Ghost Lanturn On"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new State("lit",
                        new TimedTransition(23200, "check")
                        ),
                    new State("check",
                        new EntityExistsTransition(N("Ghost Lanturn Off"), 30, "dark")
                        ),
                    new State("dark",
                        new Transform(N("Ghost Lanturn Off"))
                        )
                    ), Elder("Ghost Lanturn On"))
            // the pirates Davy calls: they rise out of the deck, and fight harder once he is below half
            .Init(E("Ghost Pirate Sr"),
                new State(
                    new State("wait",
                        new PirateRise(),
                        new RisenTransition("fight")
                        ),
                    new State("fight",
                        new Follow(0.62, 12, 1),
                        new Shoot(6, count: 2, shootAngle: 20, coolDown: Cd(1000)),
                        // the regular pirates fight for the Elder Davy too
                        new OtherHpLessTransition(0.5, "fight3", "Davy Jones", "Elder Davy Jones"),
                        new EntitiesNotExistsTransition(80, "gone", "Davy Jones", "Elder Davy Jones")
                        ),
                    new State("fight3",
                        new Follow(0.62, 12, 1),
                        new Shoot(6, count: 3, shootAngle: 20, coolDown: Cd(800)),
                        new EntitiesNotExistsTransition(80, "gone", "Davy Jones", "Elder Davy Jones")
                        ),
                    new State("gone",
                        new Suicide()
                        )
                    ))
            // a lost soul chases the nearest player and bursts beside them; it can't be hurt
            .Init(E("Lost Soul"),
                new State(
                    new State("chase",
                        new Follow(0.6, 12, 0),
                        new PlayerWithinTransition(1, "burst")
                        ),
                    new State("burst",
                        new Shoot(3, count: 6, shootAngle: 60, fixedAngle: 0, coolDown: 10000),
                        new Suicide()
                        )
                    ), Elder("Lost Soul"))
            .Init(E("Ghost of Roger"),
                new State(
                    // lost souls rise round him, up to six
                    new Spawn(N("Lost Soul"), 6, 0.5, Cd(1500)),
                    // drifts after players, firing Roger Blasts in bursts of three
                    new State("Fight",
                        new Prioritize(
                            new Follow(0.25, acquireRange: 10, range: 1, coolDown: Cd(200)),
                            new Wander(0.15)
                            ),
                        new State("Burst",
                            new Shoot(10, predictive: 0.2, coolDown: Cd(1000)),
                            new Shoot(10, predictive: 0.5, coolDown: Cd(1000), coolDownOffset: 200),
                            new Shoot(10, predictive: 0.8, coolDown: Cd(1000), coolDownOffset: 400),
                            new TimedTransition(600, "Wait")
                            ),
                        new State("Wait",
                            new TimedTransition(800, "Burst")
                            ),
                        new HpLessTransition(0.4, "Fight Two")
                        ),
                    // below 40%: Violent Spirits join, and he charges with Skull Bolts
                    new State("Fight Two",
                        new Spawn(N("Violent Spirit"), 2, 0, 2000),
                        new State("Burst Two",
                            new Prioritize(
                                new Charge(0.5, 10, coolDown: Cd(4000)),
                                new Follow(0.25, acquireRange: 8, range: 1, coolDown: Cd(1000)),
                                new Wander(0.15)
                                ),
                            new Shoot(10, predictive: 0.2, coolDown: Cd(1000)),
                            new Shoot(10, predictive: 0.5, coolDown: Cd(1000), coolDownOffset: 200),
                            new Shoot(10, predictive: 0.8, coolDown: Cd(1000), coolDownOffset: 400),
                            new TimedTransition(800, "Wait Two")
                            ),
                        new State("Wait Two",
                            new TimedTransition(200, "Charging")
                            ),
                        new State("Charging",
                            new Charge(0.9, 11, coolDown: Cd(3000)),
                            new Shoot(10, count: 5, shootAngle: 10, projectileIndex: 1, predictive: 0.2, coolDown: Cd(400), coolDownOffset: 400),
                            new TimedTransition(1400, "Burst Two")
                            )
                        )
                    ), Elder("Ghost of Roger"))
            .Init(E("Purple Key"),
                new State(
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(1, "Cycle")
                        ),
                    new State("Cycle",
                        new RemoveObject("GhostShip PurpleDoor Lf", 200),
                        new RemoveObject("GhostShip PurpleDoor Rt", 200),
                        new Taunt(true, "Purple Key has been found!"),
                        new Suicide()
                        )
                    ), Elder("Purple Key"))
            .Init(E("Red Key"),
                new State(
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(1, "Cycle")
                        ),
                    new State("Cycle",
                        new RemoveObject("GhostShip RedDoor Lf", 200),
                        new RemoveObject("GhostShip RedDoor Rt", 200),
                        new Taunt(true, "Red Key has been found!"),
                        new Suicide()

                        )
                    ), Elder("Red Key"))
            .Init(E("Green Key"),
                new State(
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(1, "Cycle")
                        ),
                    new State("Cycle",
                        new RemoveObject("GhostShip GreenDoor Lf", 200),
                        new RemoveObject("GhostShip GreenDoor Rt", 200),
                        new Taunt(true, "Green Key has been found!"),
                        new Suicide()
                        )
                    ), Elder("Green Key"))
            .Init(E("Yellow Key"),
                new State(
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(1, "Cycle")
                        ),
                    new State("Cycle",
                        new Taunt(true, "Yellow Key has been found!"),
                        new RemoveObjectOnDeath("GhostShip YellowDoor Lf", 200),
                        new RemoveObjectOnDeath("GhostShip YellowDoor Rt", 200),
                        new Suicide()
                        )
                    ), Elder("Yellow Key"))
            // hidden all over the ship: each wakes at random while a player is near, in a puff
            // of mist, and one killed comes back once later (LockerFights.cs)
            .Init(E("Lil' Ghost Pirate"),
                new State(
                    new ComesBack(),
                    new State("dormant",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new SleeperWake("rise")
                        ),
                    new State("rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new SmokeRise(110),
                        new TimedTransition(1200, "fight")
                        ),
                    new State("fight",
                        new Follow(0.55, 10, 1),
                        new Shoot(2.2, coolDown: Cd(200))
                        )
                    ), Elder("Lil' Ghost Pirate"))
            // armoured and still until a player comes within reach, then it lunges
            .Init(E("Zombie Pirate Sr"),
                new State(
                    new State("idle",
                        new SetAltTexture(1),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new PlayerWithinTransition(2.3, "attack")
                        ),
                    new State("attack",
                        new SetAltTexture(0),
                        new Follow(0.9, 10, 1),
                        new Shoot(4.5, count: 2, shootAngle: 13, coolDown: Cd(400)),
                        new NoPlayerWithinTransition(4.5, "idle")
                        )
                    ), Elder("Zombie Pirate Sr"))
            .Init(E("Zombie Pirate Jr"),
                new State(
                    new Prioritize(
                        new Follow(0.35, 10, 1),
                        new Wander(0.3)
                        ),
                    new Shoot(7.1, count: 3, shootAngle: 11, coolDown: Cd(800))
                    ), Elder("Zombie Pirate Jr"))
            .Init(E("Captain Summoner"),
                new State(
                    new State("Default",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible)
                        )
                    ), Elder("Captain Summoner"))
            .Init(E("GhostShip Rat"),
                new State(
                    new Prioritize(
                        new Follow(0.56, 10, 1),
                        new Wander(0.3)
                        ),
                    new Shoot(3, coolDown: Cd(1200)),
                    new Shoot(3, coolDown: Cd(1200), coolDownOffset: 200)
                    ), Elder("GhostShip Rat"))
            // killed, one comes back once its spot has been quiet for five seconds
            .Init(E("Violent Spirit"),
                new State(
                    new ComesBack(),
                    new State("start",
                        new DormantTransition(120, "dormant"),
                        new TimedTransition(0, "fight")
                        ),
                    new State("dormant",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new DormantWake(120, "rise")
                        ),
                    new State("rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new TimedTransition(800, "fight")
                        ),
                    new State("fight",
                        new Prioritize(
                            new Charge(2.4, 8, coolDown: Cd(2000)),
                            new Follow(0.56, 10, 1)
                            ),
                        new Shoot(2.4, count: 3, shootAngle: 5, coolDown: Cd(400))
                        )
                    ), Elder("Violent Spirit"))
            .Init(E("School of Ghostfish"),
                new State(
                    new Wander(0.45),
                    new StayCloseToSpawn(0.45, 5),
                    new Shoot(6.2, count: 6, shootAngle: 60, coolDown: Cd(1200))
                    ), Elder("School of Ghostfish"))
            // the Locker's hidden riches: about one room in seven holds one (terrain/LockerLayout.cs);
            // low on health it spills lost souls
            .Init(E("Sunken Treasure"),
                new State(
                    new State("whole",
                        new Flash(0xFF6075A0, 2, 1),
                        new HpLessTransition(0.375, "spill")
                        ),
                    new State("spill",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Spawn(N("Lost Soul"), 12, 0, Cd(600))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Wisdom", 0.4),
                    new ItemLoot("Potion of Attack", 0.25),
                    new ItemLoot("Spirit Dagger", 0.006),
                    new ItemLoot("Ghostly Prism", 0.006),
                    new ItemLoot("Spectral Cloth Armor", 0.006),
                    new ItemLoot("Captain's Ring", 0.006),
                    new ItemLoot("Ruby Gemstone", 0.02),
                    new ItemLoot("Golden Chalice", 0.025),
                    new ItemLoot("Pearl Necklace", 0.035)
                    ),
                new Threshold(0.01,
                    LootTemplates.BasicDrop()
                    ));
        }
    }
}
