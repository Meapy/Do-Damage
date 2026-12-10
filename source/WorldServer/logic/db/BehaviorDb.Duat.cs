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
    // trials: its own objective, against the clock (DuatConductor.TrialMsFor; failed, everyone
    // in the Duat is Unmade once more, a fifth off every stat, and the third failure cancels the
    // run). His first boss phase is the
    // Veil, fought in the shape he wore in the Black Between (the Mysterious One's), which falls
    // away after it; his second the Two Lights; his third the Narrow Way; his last, before the last
    // keeper, the Many Forms. After the last keeper, the Rebirth, and Dawn from 15%; at the end he
    // doesn't die: he cracks, shows his last form for ten seconds and leaves; the dais is put back,
    // and a Nexus portal and the Cosmic Anvil come (DuatConductor), with five Unstable Essence for
    // everyone. Pets do a tenth of what they do elsewhere, all
    // through the Duat.
    partial class BehaviorDb
    {
        // far enough to reach anyone on a platform from anywhere round it
        private const double DuatSight = 34;
        private const uint DCyan = 0xFF27C6E4;
        private const uint DLime = 0xFF97DE26;
        private const uint DGold = 0xFFF2C14E;
        private const string Kh = "Kheperu, the Many-Formed";
        // his and his keepers' health: one player faces 60% of it, each one after adds 45% (so
        // 1.05 for two, 1.5 for three, 1.95 for four, 3.75 for eight): shorter alone or in pairs,
        // a little longer in a crowd, than the usual all of it and 35% more each
        private const double DuatSolo = 0.6, DuatPerPlayer = 0.45;

        private _ Duat = () => Behav()
            .Init("Duat Heart",
                new State(new DuatConductor())
            )

            // ---- Kheperu, the Many-Formed ----
            .Init(Kh,
                new State(
                    new BossStats(792000, 120, 1.0, DuatPerPlayer, solo: DuatSolo),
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
                    // the Veil: his old finale's pattern, fought while he still wears the shape he wore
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
                    // (TwoLights): stand in the one of the colour he glows, or burn; he holds his
                    // fire from the pools' coming until the dais goes red-hot
                    new State("Lights",
                        new HpToSwitch("Rest"),
                        new TwoLights(400, aim: 7, aimEvery: 3000),
                        new TwinSpiral(200, 7)
                    ),
                    // the Narrow Way (NarrowWay): rings while they get ready; then the dais burns
                    // down to a way down its middle, he goes to its north end and fires its walls
                    // down it, the way winding from side to side, and wisps weaving down it;
                    // everyone Silenced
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
                    // the Two Flames (TwoFlames, DuatFlames.cs): his flames circling him, opposite ways
                    new State("Flames",
                        new Taunt(true, "My flames have minds of their own. Mind them both.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new TwoFlames(),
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
                    // the Many Forms (ManyForms, DuatForms.cs), always the last round's: he splits
                    // into four forms circling the dais, over a floor gone to void but for a ring
                    // round its middle and four petals, everyone Silenced
                    new State("Forms",
                        new Taunt(true, "You have learned four of my shapes. Now meet them together.") { Bubble = false },
                        new HpToSwitch("Rest"),
                        new ManyForms()
                    ),

                    // ---- the finale, after the last keeper: the Rebirth (Rebirth, DuatRebirth.cs):
                    // a tenth of his health back, his power escaping him, the chase and the rolled
                    // sun by turns; from 15%, Dawn ----
                    new State("Rebirth",
                        new HpLessTransition(0.03, "Ending"),
                        new Rebirth()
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
                                new TimedTransition(2500, "Unravelling")
                            )
                        ),
                        // his last form comes undone: the void in him swells, drawing the mist in
                        // and splitting with light (the Rust client's look 109), then pops (110)
                        new State("Unravelling",
                            new RelicLook(109, 6, 2600, 0xFFB040FF, detail: 32),
                            new ChangeSize(4, 300),
                            new Flash(0xFFB040FF, 0.13, 20),
                            new TimedTransition(2600, "Pop")
                        ),
                        new State("Pop",
                            new RelicLook(110, 10, 2600, 0xFFFF5AD0, detail: 32, shake: true),
                            new TimedTransition(150, "Gone")
                        ),
                        new State("Gone", new Suicide())
                    )
                )
            )

            // his forms in the Many Forms: ManyForms moves them and fires for them, and what hurts
            // one hurts him
            .Init("Form of the Many-Formed",
                new State(new State("Form"))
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
            // his two flames, let loose (the Two Flames, the Rebirth): he moves them and fires for
            // them (FlamePair, DuatFlames.cs)
            .Init("Flame of Djet",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                )
            )
            .Init("Flame of Neheh",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                )
            )

            // ---- the five keepers: each one a trial (DuatKeepers.cs) ----
            // the Warden of the Seal (the Broken Wall): its slams, each at one player it marks in
            // gold, must strike its circling wardstones four times before three of them miss
            .Init("The Warden of the Seal", Keeper(
                new BossStats(160000, 70, 1.0, DuatPerPlayer, solo: DuatSolo),
                "THE SEAL... HOLDS... NO LONGER.",
                new IStateChildren[] { new Shoot(0, 6, 60, projectileIndex: 2, fixedAngle: 0, rotateAngle: 11, coolDown: 900) },
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new WardenTrial()
            ))
            // the Weigher of Stars (the Hall of Weighing): the feather, then the heart, carried to it
            // along paths across the Lake of Fire, each followed by a Judgement, when it can be
            // struck (WeighingTrial keeps it out of reach otherwise)
            .Init("The Weigher of Stars", Keeper(
                new BossStats(170000, 70, 1.0, DuatPerPlayer, solo: DuatSolo),
                "Unweighed. Then you are found wanting.",
                new IStateChildren[]
                {
                    new Shoot(0, 8, 45, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 1000),
                    new Shoot(14, 1, projectileIndex: 2, coolDown: 1600),
                },
                new WeighingTrial()
            ))
            // the Mirror of the Ka (the Nebula Shoals): broken before the clock runs out, while what
            // hits your reflection across its line hits you; now and then out of reach, firing only
            // at the reflections
            .Init("The Mirror of the Ka", Keeper(
                new BossStats(262500, 70, 1.0, DuatPerPlayer, solo: DuatSolo),
                "You never knew yourself at all.",
                new IStateChildren[] { new Shoot(0, 10, 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 1000) },
                new MirrorTrial()
            ))
            // the Hour Keeper (the Orrery, smaller than the other arenas): killed before its hours run
            // out; its loops of shots turn round it like a flower's petals, turning back now and then,
            // and each hour runs the last one's kind backwards
            .Init("The Hour Keeper", Keeper(
                new BossStats(120000, 50, 1.0, DuatPerPlayer, solo: DuatSolo),
                "Your hours are spent.",
                new IStateChildren[]
                {
                    new Shoot(0, 4, 90, projectileIndex: 0, fixedAngle: 0, rotateAngle: 3, coolDown: 150),
                    new Shoot(14, 1, projectileIndex: 2, coolDown: 2400),
                },
                new HourTrial()
            ))
            // the Starwright (the Forge of Stars): its castings, four pools of star-metal poured three
            // at a time; stand in the one it keeps, three times of four
            .Init("The Starwright", Keeper(
                new BossStats(170000, 80, 1.0, DuatPerPlayer, solo: DuatSolo),
                "Not a casting worth the keeping. Useless.",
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
