using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Duat, the Black Between: Part II (tools/build_duat.py; behaviors/Duat.cs): Kheperu, the
    // Many-Formed, in his own universe. The Duat Heart on his dais runs the run (DuatConductor):
    // his show of force, then a keeper, a cycle, a keeper, ... (five keepers between his four
    // cycles, each in a random order), then the finale and his last form. Each cycle is a trial on
    // the dais (one pattern, until he has lost a tenth of his health), a survival on the trial
    // platform he names (he can't be hurt; an objective, the four survivals' own), and an open
    // stretch on that platform (another tenth: his armour broken and cursed if the objective was
    // met, else everyone in the Duat Unmade once more, a tenth off every stat). Below a fifth, the
    // finale; at the end he doesn't die: he cracks, shows his last form for ten seconds and leaves,
    // and the sealed Rift to Part III stays.
    partial class BehaviorDb
    {
        // far enough to reach anyone on a platform from anywhere round it
        private const double DuatSight = 34;
        private const uint DCyan = 0xFF27C6E4;
        private const uint DLime = 0xFF97DE26;
        private const uint DGold = 0xFFF2C14E;
        private const string Kh = "Kheperu, the Many-Formed";

        private _ Duat = () => Behav()
            .Init("Duat Heart",
                new State(new DuatConductor())
            )

            // ---- Kheperu, the Many-Formed ----
            .Init(Kh,
                new State(
                    new BossStats(720000, 120, 1.0, 0.35),
                    new State("Dormant",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                    ),
                    // his show of force: copies walk out of him while he speaks, fill the dais, and
                    // walk back into him at the end
                    new State("Force",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ShowOfForce(150, 9000),
                        new State("Force 1",
                            new Taunt(true, "So. You walked through the door Oryx spent an age keeping shut.") { Bubble = false },
                            new TimedTransition(4500, "Force 2")
                        ),
                        new State("Force 2",
                            new Taunt(true, "In your realm you met my shadow. You thought it was me.") { Bubble = false },
                            new TimedTransition(4500, "Force 3")
                        ),
                        new State("Force 3",
                            new Taunt(true, "I am not one thing. I am every shape I have ever taken.") { Bubble = false },
                            new TimedTransition(5000, "Force 4")
                        ),
                        new State("Force 4",
                            new Taunt(true, "...and I have taken a great many.") { Bubble = false },
                            new TimedTransition(3500, "Rest")
                        )
                    ),
                    // between everything: on the dais, out of reach
                    new State("Rest",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                    ),

                    // ---- the Blade: the Twin Spiral, then Oryx's Wardblade ----
                    new State("Blade Trial",
                        new Taunt(true, "Cyan holds. Lime returns. Learn it.") { Bubble = false },
                        new HpDropSwitch(0.1, "Blade Send"),
                        new TwinSpiral(180, 7),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 3000)
                    ),
                    new State("Blade Send",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(6000, "Blade Survive")
                    ),
                    new State("Blade Survive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatGoTo("Hover"),
                        new SurvivalToll(),
                        new WardbladeObjective(8000),
                        new TwinSpiral(150, 9),
                        new Starfall(Starfall.Area.Players, DuatSight, 1.5, 300, 1300, color: DLime, origins: new[] { Kh }),
                        new TimedTransition(16000, "Blade Judge")
                    ),
                    new State("Blade Judge", new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new Judge()),

                    // ---- the Scales: the Two Flames, then the Scales ----
                    new State("Scales Trial",
                        new Taunt(true, "My flames have minds of their own. Mind them both.") { Bubble = false },
                        new HpDropSwitch(0.1, "Scales Send"),
                        new Spawn("Flame of Djet", 1, 1),
                        new Spawn("Flame of Neheh", 1, 1),
                        new RemoveEntitiesOnExit(40, "Flame of Djet", "Flame of Neheh"),
                        new Shoot(DuatSight, 3, 14, projectileIndex: 2, coolDown: 1400)
                    ),
                    new State("Scales Send",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(6000, "Scales Survive")
                    ),
                    new State("Scales Survive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatGoTo("Hover"),
                        new SurvivalToll(),
                        new ScalesObjective(4000, 4),
                        new Shoot(0, 10, 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 11, coolDown: 1800),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 2600),
                        new TimedTransition(21000, "Scales Judge")
                    ),
                    new State("Scales Judge", new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new Judge()),

                    // ---- the Stones: Djet, the Stillness, then Oryx's Wardstones ----
                    new State("Stones Trial",
                        new Taunt(true, "Djet. Everything stays where I put it... until it doesn't.") { Bubble = false },
                        new HpDropSwitch(0.1, "Stones Send"),
                        new HangField(500, 3, 6000, 3, 1, 1.5, 10),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 3200)
                    ),
                    new State("Stones Send",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(6000, "Stones Survive")
                    ),
                    new State("Stones Survive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatGoTo("Hover"),
                        new SurvivalToll(),
                        new WardstoneObjective(3200, 3),
                        new HangField(800, 3, 4000, 3, 1, 3, 14),
                        new TimedTransition(20000, "Stones Judge")
                    ),
                    new State("Stones Judge", new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new Judge()),

                    // ---- the Echo: All My Shadows, then Oryx's Echo ----
                    new State("Echo Trial",
                        new Taunt(true, "What you fought before was my shadow. These are its shadows.") { Bubble = false },
                        new HpDropSwitch(0.1, "Echo Send"),
                        new SpawnRing("Shadow of the Many-Formed", 4, 9, 45, aroundSpawn: true),
                        new RemoveEntitiesOnExit(40, "Shadow of the Many-Formed"),
                        new TwinSpiral(260, 6),
                        new Starfall(Starfall.Area.Scatter, 13, 1.6, 320, 900, color: DCyan, throwColor: DLime, twoTone: true, origins: new[] { Kh })
                    ),
                    new State("Echo Send",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(6000, "Echo Survive")
                    ),
                    new State("Echo Survive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatGoTo("Hover"),
                        new SurvivalToll(),
                        new EchoObjective(12000),
                        new Starfall(Starfall.Area.Players, DuatSight, 1.6, 320, 900, color: DLime, throwColor: DCyan, twoTone: true, origins: new[] { Kh }),
                        new Shoot(0, 12, 30, projectileIndex: 5, fixedAngle: 0, rotateAngle: 13, coolDown: 1500),
                        new TimedTransition(22000, "Echo Judge")
                    ),
                    new State("Echo Judge", new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new Judge()),

                    // ---- the open stretch, on the platform where the survival was ----
                    new State("Open Won",
                        new DuatGoTo("Land"),
                        new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                        new ConditionEffectBehavior(ConditionEffectIndex.Curse),
                        new Flash(DGold, 0.4, 6),
                        new HpDropSwitch(0.1, "Return")
                    ),
                    new State("Open Lost",
                        new DuatGoTo("Land"),
                        new Shoot(0, 8, 45, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 2600),
                        new HpDropSwitch(0.1, "Return")
                    ),
                    new State("Return",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatGoTo("Dais"),
                        new TimedTransition(400, "Rest")
                    ),

                    // ---- the finale: his flames become one ----
                    new State("Unbound",
                        new HpLessTransition(0.03, "Ending"),
                        new State("Unbound Words",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Flash(0xFFFFFFFF, 0.3, 8),
                            new Taunt(true, "Then I stop holding back.") { Bubble = false },
                            new TimedTransition(2500, "Unbound Fight")
                        ),
                        new State("Unbound Fight",
                            new TwinSpiral(140, 9),
                            new HangField(700, 3, 5000, 3, 1, 2, 11),
                            new Shoot(0, 12, 30, projectileIndex: 6, fixedAngle: 0, rotateAngle: 11, coolDown: 1700),
                            new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 2200)
                        )
                    ),

                    // ---- the end: he cracks, shows his last form, and leaves ----
                    new State("Ending",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new State("Ending Crack",
                            new SetAltTexture(1),
                            new Flash(0xFFFFFFFF, 0.3, 10),
                            new Taunt(true, "Enough. You have broken my second shape. No one has done that before.") { Bubble = false },
                            new TimedTransition(4500, "Ending Ready")
                        ),
                        new State("Ending Ready",
                            new Taunt(true, "Then you are ready. Ready to meet my last form.") { Bubble = false },
                            new TimedTransition(3500, "Last Form")
                        ),
                        // his last form, for ten seconds
                        new State("Last Form",
                            new SetAltTexture(2),
                            new ChangeSize(40, 230),
                            new Flash(0xFFFFFFFF, 0.5, 4),
                            new State("Last Form 1",
                                new TimedTransition(3500, "Last Form 2")
                            ),
                            new State("Last Form 2",
                                new Taunt(true, "This is what waits beyond the Rift. Not a shadow. Not a shell. Me.") { Bubble = false },
                                new TimedTransition(4000, "Last Form 3")
                            ),
                            new State("Last Form 3",
                                new Taunt(true, "Come and find it.") { Bubble = false },
                                new TimedTransition(2500, "Leaving")
                            )
                        ),
                        new State("Leaving",
                            new SetAltTexture(0),
                            new ChangeSize(-40, 0),
                            new Flash(0xFFFFFFFF, 0.2, 8),
                            new TimedTransition(2500, "Gone")
                        ),
                        new State("Gone", new Suicide())
                    )
                )
            )

            // the copies of his show of force: they wander the dais, and walk back into him
            .Init("Copy of the Many-Formed",
                new State(
                    new State("Walk", new Prioritize(new StayCloseToSpawn(0.35, 11), new Wander(0.35))),
                    new State("Return", new ReturnInto(5))
                )
            )
            .Init("Copy of the Many-Formed (Lime)",
                new State(
                    new State("Walk", new Prioritize(new StayCloseToSpawn(0.35, 11), new Wander(0.35))),
                    new State("Return", new ReturnInto(5))
                )
            )
            // his shadows (All My Shadows): cyan copies at the points round the dais, firing
            .Init("Shadow of the Many-Formed",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Shoot(DuatSight, 3, 14, projectileIndex: 0, coolDown: 1600)
                )
            )
            // his two flames, let loose (the Two Flames): round him, opposite ways
            .Init("Flame of Djet",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Orbit(0.6, 6, 20, Kh, orbitClockwise: true),
                    new HangField(900, 2, 4500, 1, 0, 1, 5),
                    new Shoot(DuatSight, 1, projectileIndex: 0, coolDown: 1200)
                )
            )
            .Init("Flame of Neheh",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Orbit(0.6, 6, 20, Kh, orbitClockwise: false),
                    new Shoot(0, 3, 120, projectileIndex: 0, fixedAngle: 0, rotateAngle: 17, coolDown: 280)
                )
            )

            // ---- the five keepers ----
            // the Warden of the Seal (the Broken Wall): chained to four wardstones, untouchable while
            // they stand; then Oryx's gold and turquoise, bent by the Between
            .Init("The Warden of the Seal",
                new State(
                    new BossStats(160000, 70, 1.0, 0.35),
                    new State("Chain",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new SpawnRing("Warden's Wardstone", 4, 7, 45, aroundSpawn: true),
                        new TimedTransition(600, "Chained")
                    ),
                    new State("Chained",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Shoot(0, 16, 22.5, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 2000),
                        new Shoot(DuatSight, 1, projectileIndex: 2, coolDown: 900),
                        new EntityNotExistsTransition("Warden's Wardstone", 25, "Free")
                    ),
                    new State("Free",
                        new Taunt(true, "THE SEAL... IS... BROKEN.") { Bubble = false },
                        new Prioritize(new StayCloseToSpawn(0.4, 5), new Wander(0.3)),
                        new Shoot(0, 16, 22.5, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 1400),
                        new Shoot(DuatSight, 3, 14, projectileIndex: 1, coolDown: 1100),
                        new Shoot(DuatSight, 1, projectileIndex: 2, coolDown: 600),
                        new HpLessTransition(0.4, "Fury")
                    ),
                    new State("Fury",
                        new Prioritize(new StayCloseToSpawn(0.5, 6), new Wander(0.4)),
                        new Spawn("Ember of Neheh", 3, 0.5, coolDown: 9000),
                        new Shoot(0, 20, 18, projectileIndex: 0, fixedAngle: 0, rotateAngle: 11, coolDown: 1100),
                        new Shoot(DuatSight, 5, 12, projectileIndex: 1, coolDown: 1300),
                        new Shoot(DuatSight, 1, projectileIndex: 2, coolDown: 450)
                    )
                )
            )
            .Init("Warden's Wardstone",
                new State(
                    new Shoot(DuatSight, 1, projectileIndex: 0, coolDown: 1800)
                )
            )
            // the Weigher of Stars (the Hall of Weighing): its two pans by turns, cyan holding, lime
            // returning, and a burst from the pan as it tips each time
            .Init("The Weigher of Stars",
                new State(
                    new BossStats(170000, 70, 1.0, 0.35),
                    new State("Cyan",
                        new HangField(700, 3, 5000, 1, 0, 1.5, 9),
                        new Shoot(0, 10, 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 1800),
                        new TimedTransition(6000, "Tip Lime")
                    ),
                    new State("Tip Lime",
                        new Flash(DLime, 0.2, 3),
                        new Shoot(0, 24, 15, projectileIndex: 3, fixedAngle: 7, coolDown: 99999),
                        new TimedTransition(800, "Lime")
                    ),
                    new State("Lime",
                        new Shoot(0, 4, 90, projectileIndex: 2, fixedAngle: 0, rotateAngle: 19, coolDown: 260),
                        new Shoot(DuatSight, 1, projectileIndex: 3, coolDown: 1500),
                        new TimedTransition(6000, "Tip Cyan")
                    ),
                    new State("Tip Cyan",
                        new Flash(DCyan, 0.2, 3),
                        new Shoot(0, 24, 15, projectileIndex: 3, fixedAngle: 0, coolDown: 99999),
                        new TimedTransition(800, "Cyan")
                    )
                )
            )
            // Apepheth, the Coil Unending (the Nebula Shoals): it winds about the platform, its tail
            // leaving shards hanging where it went
            .Init("Apepheth, the Coil Unending",
                new State(
                    new BossStats(170000, 75, 1.0, 0.35),
                    new Prioritize(new StayCloseToSpawn(0.9, 9), new Wander(0.9)),
                    new Trail(1, 220),
                    new Shoot(DuatSight, 3, 12, projectileIndex: 0, coolDown: 900),
                    new State("Coil", new TimedTransition(7000, "Strike")),
                    new State("Strike",
                        new Shoot(0, 18, 20, projectileIndex: 0, fixedAngle: 0, coolDown: 99999),
                        new TimedTransition(500, "Coil")
                    )
                )
            )
            // the Hour Keeper (the Orrery): two hands turning round it; on the hour, a ring and the
            // planets falling where they will
            .Init("The Hour Keeper",
                new State(
                    new BossStats(170000, 75, 1.0, 0.35),
                    new ClockHands(2, 0, 34, 130),
                    new State("Hours",
                        new Shoot(DuatSight, 1, projectileIndex: 2, coolDown: 1600),
                        new TimedTransition(10000, "Strike")
                    ),
                    new State("Strike",
                        new Taunt(true, "The hour strikes.") { Bubble = false },
                        new Shoot(0, 30, 12, projectileIndex: 1, fixedAngle: 0, coolDown: 99999),
                        new Starfall(Starfall.Area.Scatter, 11, 1.8, 320, 99999, perVolley: 6, color: DGold),
                        new TimedTransition(1200, "Hours")
                    )
                )
            )
            // the Starwright (the Forge of Stars): its hammer comes down where the circle has filled,
            // stars flying out from the anvil
            .Init("The Starwright",
                new State(
                    new BossStats(170000, 80, 1.0, 0.35),
                    new Prioritize(new StayCloseToSpawn(0.4, 4), new Wander(0.3)),
                    new Starfall(Starfall.Area.Players, DuatSight, 1.8, 340, 1500, color: DLime,
                        effect: ConditionEffectIndex.Silenced, effectMs: 1500),
                    new Shoot(0, 12, 30, projectileIndex: 0, fixedAngle: 0, rotateAngle: 10, coolDown: 2200),
                    new Shoot(DuatSight, 3, 10, projectileIndex: 1, coolDown: 1200)
                )
            )
            // the embers of the bridges and keepers
            .Init("Ember of Neheh",
                new State(
                    new Prioritize(new Follow(0.6, 12, 3), new Wander(0.4)),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 1000)
                )
            );
    }
}
