using System.Linq;
using Shared.crucible;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Duat, the Black Between: Part II (tools/build_duat.py; behaviors/Duat.cs and
    // DuatKeepers.cs): Kheperu, the Many-Formed, in his own universe. The Duat Heart on his dais
    // runs the run (DuatConductor): his show of force, then five rounds of a boss phase on the dais
    // (one of his patterns, 16% of his health) and a keeper on its own platform, which is one of his
    // trials: its own objective, three minutes (failed, everyone in the Duat is Unmade once more, a
    // fifth off every stat, and the third failure cancels the run). His first boss phase is the
    // Veil, fought in the shape he wore in the Black Between (the Mysterious One's), which falls
    // away after it; his second the Two Lights; his third the Narrow Way. Below a fifth, the
    // Unbound; at the end he doesn't die: he cracks, shows his last form for ten seconds and
    // leaves, and the sealed Rift to Part III stays. Pets do a tenth of what they do elsewhere, all
    // through the Duat.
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
                    // he comes as he was in the Black Between: the Mysterious One (alt texture 3)
                    new State("Dormant",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new SetAltTexture(3)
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
                            new TimedTransition(3500, "Force 5")
                        ),
                        // Pet Impairment (DuatConductor.PetRate)
                        new State("Force 5",
                            new Taunt(true, "And your little beasts? They are far from home. Here they can barely reach you.") { Bubble = false },
                            new TimedTransition(4000, "Rest")
                        )
                    ),
                    // while a keeper is fought, and between everything: out of reach
                    new State("Rest",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                    ),

                    // ---- his boss phases, one a round: each until he's down to the round's mark ----
                    // the Veil: the Unbound's pattern, fought while he still wears the shape he wore
                    // in the Black Between; its hanging shards harmless until they move
                    new State("Veiled",
                        new Taunt(true, "You know this face. You followed it all the way here.") { Bubble = false },
                        new HpToSwitch("Unveiling"),
                        new TwinSpiral(140, 9),
                        new HangField(700, 3, 5000, 3, 1, 2, 11),
                        new Shoot(0, 12, 30, projectileIndex: 6, fixedAngle: 0, rotateAngle: 11, coolDown: 1700),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 2200)
                    ),
                    // the veil falls: the Many-Formed from now on
                    new State("Unveiling",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DuatCue(CrucibleCues.VeilFalls),
                        new SetAltTexture(0),
                        new Flash(0xFFFFFFFF, 0.3, 8),
                        new Taunt(true, "That face was a veil, a shape I wore for your realm. This is the one I wear at home.") { Bubble = false },
                        new TimedTransition(3500, "Rest")
                    ),
                    // the Two Lights: his spiral and aimed shards, and now and then the two pools
                    // (TwoLights): stand in the one of the colour he glows, or burn
                    new State("Lights",
                        new HpToSwitch("Rest"),
                        new TwoLights(800),
                        new TwinSpiral(200, 7),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 3000)
                    ),
                    // the Narrow Way (NarrowWay): rings while they get ready; then the dais burns
                    // down to a way down its middle, he goes to its north end and fires its walls
                    // down it, the way winding from side to side, and wisps weaving down it
                    new State("Narrow",
                        new Taunt(true, "Let us see how well you follow.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new NarrowWay()
                    ),
                    // the Twin Spiral
                    new State("Spiral",
                        new Taunt(true, "Cyan holds. Lime returns. Learn it.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new TwinSpiral(180, 7),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 3000)
                    ),
                    // the Two Flames
                    new State("Flames",
                        new Taunt(true, "My flames have minds of their own. Mind them both.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new Spawn("Flame of Djet", 1, 1),
                        new Spawn("Flame of Neheh", 1, 1),
                        new RemoveEntitiesOnExit(40, "Flame of Djet", "Flame of Neheh"),
                        new Shoot(DuatSight, 3, 14, projectileIndex: 2, coolDown: 1400)
                    ),
                    // Djet, the Stillness
                    new State("Stillness",
                        new Taunt(true, "Djet. Everything stays where I put it... until it doesn't.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new HangField(500, 3, 6000, 3, 1, 1.5, 10),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 3200)
                    ),
                    // All My Shadows
                    new State("Shadows",
                        new Taunt(true, "What you fought before was my shadow. These are its shadows.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new SpawnRing("Shadow of the Many-Formed", 4, 9, 45, aroundSpawn: true),
                        new RemoveEntitiesOnExit(40, "Shadow of the Many-Formed"),
                        new TwinSpiral(260, 6),
                        new Starfall(Starfall.Area.Scatter, 13, 1.6, 320, 900, color: DCyan, throwColor: DLime, twoTone: true, origins: new[] { Kh })
                    ),
                    // the Many Forms, always the last round's: something of each
                    new State("Forms",
                        new Taunt(true, "You have learned four of my shapes. Now meet them together.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new TwinSpiral(220, 8),
                        new Starfall(Starfall.Area.Players, DuatSight, 1.5, 300, 1600, color: DLime, origins: new[] { Kh }),
                        new Shoot(0, 12, 30, projectileIndex: 5, fixedAngle: 0, rotateAngle: 13, coolDown: 1700),
                        new Shoot(DuatSight, 1, projectileIndex: 7, coolDown: 2800)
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

            // ---- the five keepers: each one a trial (DuatKeepers.cs) ----
            // the Warden of the Seal (the Broken Wall): its slams, aimed at the nearest and the
            // furthest, must strike its circling wardstones four times before three of them miss
            .Init("The Warden of the Seal", Keeper(
                new BossStats(160000, 70, 1.0, 0.35),
                "THE SEAL... HOLDS... NO LONGER.",
                new IStateChildren[] { new Shoot(0, 6, 60, projectileIndex: 2, fixedAngle: 0, rotateAngle: 11, coolDown: 900) },
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new WardenTrial()
            ))
            // the Weigher of Stars (the Hall of Weighing): the feather, then the heart, carried to it
            // along paths across the Lake of Fire
            .Init("The Weigher of Stars", Keeper(
                new BossStats(170000, 70, 1.0, 0.35),
                "Unweighed. Then you are found wanting.",
                new IStateChildren[]
                {
                    new Shoot(0, 8, 45, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 1000),
                    new Shoot(14, 1, projectileIndex: 2, coolDown: 1600),
                },
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new WeighingTrial()
            ))
            // the Mirror of the Ka (the Nebula Shoals): broken before the clock runs out, while what
            // hits your reflection across its line hits you
            .Init("The Mirror of the Ka", Keeper(
                new BossStats(150000, 70, 1.0, 0.35),
                "You never knew yourself at all.",
                new IStateChildren[] { new Shoot(0, 10, 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 1000) },
                new MirrorTrial()
            ))
            // the Hour Keeper (the Orrery): killed before its hours run out; its loops of shots turn
            // round it like a flower's petals, and each hour plays the last one backwards
            .Init("The Hour Keeper", Keeper(
                new BossStats(110000, 50, 1.0, 0.35),
                "Your hours are spent.",
                new IStateChildren[]
                {
                    new Shoot(0, 4, 90, projectileIndex: 0, fixedAngle: 0, rotateAngle: 3, coolDown: 150),
                    new Shoot(14, 1, projectileIndex: 2, coolDown: 1500),
                },
                new HourTrial()
            ))
            // the Starwright (the Forge of Stars): its marks held until they're forged into burning ash
            .Init("The Starwright", Keeper(
                new BossStats(170000, 80, 1.0, 0.35),
                "Not one of you could hold a mark. Useless.",
                new IStateChildren[]
                {
                    new Shoot(0, 8, 45, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 1000),
                    new Shoot(14, 1, projectileIndex: 1, coolDown: 1400),
                },
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new ForgeTrial()
            ))
            // the embers of the bridges and keepers
            .Init("Ember of Neheh",
                new State(
                    new Prioritize(new Follow(0.6, 12, 3), new Wander(0.4)),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 1000)
                )
            );

        // A keeper's states: out of reach until the first player reaches its platform; then it
        // fights, still out of reach, while the others come (`gather`: "Gather"); then its trial
        // (DuatConductor switches it to "Trial"); "Fall" when its trial is passed, "Leave" when
        // it's lost (saying `lostLine`), then gone (DuatConductor counts a keeper that falls as
        // passed). One spawned by hand, outside a run, starts its trial by itself as someone comes
        // near (KeeperAlone).
        private static State Keeper(IStateChildren stats, string lostLine, IStateChildren[] gather, params IStateChildren[] trial) =>
            new State(
                stats,
                new State("Waiting",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new KeeperAlone()
                ),
                new State("Gather", gather.Prepend<IStateChildren>(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)).ToArray()),
                new State("Trial", trial),
                new State("Fall",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xFFFFFFFF, 0.25, 5),
                    new TimedTransition(1500, "Gone")
                ),
                new State("Leave",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, lostLine) { Bubble = false },
                    new TimedTransition(1500, "Gone")
                ),
                new State("Gone", new KeeperGone())
            );
    }
}
