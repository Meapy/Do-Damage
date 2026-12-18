using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using Stage = WorldServer.core.worlds.impl.InterregnumWorld.Stage;

namespace WorldServer.logic
{
    // The Hidden Interregnum, from Exalted Sanctum (AGPL-3.0, as this repository), which timed the fight from a
    // run of the original; times are ms from the state's entry. Black Blade Ozuchi alone, then Izel with him,
    // then Pirate Queen Ramm and Nefret while Ozuchi, Izel and two gates spin round the room, then all four; their
    // health marks move the fight on (InterregnumWorld.Stage). Then the Wanderer: four named attacks with his talk
    // between, until his last point of health; a last speech, full health, and the finale with its four rings of
    // gates and his swords. The behaviours are InterregnumFights.cs's.
    partial class BehaviorDb
    {
        private static void IntSetStage(Entity h, Stage stage) => Interregnum.World(h)?.Reach(stage);

        private static IEnumerable<IntStep> IntStyles(int first, params string[] styles) =>
            styles.Select((s, i) => new IntStep(first + 200 * i, (h, t) => Interregnum.Style(h, s)));

        // a spawner's or portal's opening: SetAlt1 to SetAlt5, 0.2 s apart; its closing: SetAlt4 to SetAlt1, then SetAlt2 as it goes
        private static readonly string[] IntOpen = { "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4", "SetAlt5" };
        private static readonly string[] IntClose = { "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1" };

        private static IEnumerable<IntStep> IntCloseAndGo(int first)
        {
            foreach (var s in IntStyles(first, IntClose)) yield return s;
            yield return new IntStep(first + 800, (h, t) =>
            {
                Interregnum.Style(h, "SetAlt2");
                if (h.World != null) h.World.LeaveWorld(h);
            });
        }

        // the finale's three mercs: every 1.4 s a ring of ten Purple Magic, the first at 295 and 25 degrees on each time
        private static IntEvery IntFinaleRings(int first)
        {
            return new IntEvery(first, 1400, (h, t, k) => Interregnum.Volley(h, t, 1, 10, 36, 295 + 25 * k, turning: true));
        }

        private static readonly string[] IntWandererHelpers =
        {
            "Wanderer Gate", "Wanderer Shadow Gate", "Wanderer Shadow", "Wanderer Sword Landed",
            "Wanderer Ring Gate"
        };

        private static void IntClearHelpers(Entity h)
        {
            foreach (var id in IntWandererHelpers)
                foreach (var e in Interregnum.Alive(h, id)) h.World.LeaveWorld(e);
        }

        // the Wanderer's daggers in Ram Through: every 0.6 s six each of his ids 26, 28 and 29, each at an angle of its own
        private static void IntDaggers(Entity h, TickTime t)
        {
            foreach (var id in new[] { 26, 28, 29 })
                for (int i = 0; i < 6; i++) Interregnum.Volley(h, t, id, 1, 0, Interregnum.Rand.NextDouble() * 360);
        }

        // Dodge this!'s axe fans: 3.4 s ahead harmless Energy Spinners in the same shape (ids 53 to 65 and 75), then the axes (40 to 52
        // and 0): the fan's pairs round 180 and the cross of id 0 / 75 from eight spots a tile round him
        private static readonly double[][] DodgeFan =
        {
            new double[] { 180 }, new double[] { 180 }, new[] { 158.2, 201.8 }, new[] { 170.5, 189.5 }, new[] { 168.7, 191.3 },
            new[] { 171.9, 188.1 }, new[] { 172.9, 187.1 }, new[] { 173.7, 186.3 }, new[] { 174.3, 185.7 }, new[] { 174.8, 185.2 },
            new[] { 175.2, 184.8 }, new[] { 175.6, 184.4 }, new double[] { 180 }
        };

        private static void IntDodgeFan(Entity h, TickTime t, int firstId, int crossId)
        {
            for (int i = 0; i < DodgeFan.Length; i++)
                foreach (var a in DodgeFan[i]) Interregnum.Volley(h, t, firstId + i, 4, 90, a);
            foreach (var deg in new[] { 45, 90, 0, 315, 135, 180, 270, 225 })
            {
                double r = deg * Math.PI / 180;
                Interregnum.Volley(h, t, crossId, 4, 90, 225,
                    new Position { X = h.X + (float)Math.Cos(r), Y = h.Y + (float)Math.Sin(r) });
            }
        }

        // the finale's swords: thrown (1.6 s in the air) to nine spots (A: 5 tiles out at 0, 120, 240 and 11 out every 60) or five
        // (B: 8 out every 72); each lands 1.66 s after the throw (WandererSwordLanded)
        private static readonly double[][] SwordsA =
        {
            new double[] { 5, 0 }, new double[] { 5, 120 }, new double[] { 5, 240 }, new double[] { 11, 0 }, new double[] { 11, 120 },
            new double[] { 11, 240 }, new double[] { 11, 60 }, new double[] { 11, 180 }, new double[] { 11, 300 }
        };
        private static readonly double[][] SwordsB =
        {
            new double[] { 8, 0 }, new double[] { 8, 72 }, new double[] { 8, 288 }, new double[] { 8, 144 }, new double[] { 8, 216 }
        };

        private static void IntThrowSwords(Entity h, double[][] layout)
        {
            foreach (var s in layout)
            {
                double a = s[1] * Math.PI / 180;
                var at = Interregnum.At(h, s[0] * Math.Cos(a), s[0] * Math.Sin(a));
                Interregnum.ThrowObject(h, at, 2.25, "Wanderer Sword Thrown", 0xFF5050, 1600);
                h.World.StartNewTimer(1660, (w, t) =>
                {
                    if (h.World == w && !h.Dead) Interregnum.SpawnAt(h, "Wanderer Sword Landed", at.X, at.Y);
                });
            }
        }

        private static IEnumerable<IntStep> IntQuiet(int first, int count)
        {
            return IntStep.Every(first, 1000, count, (h, t, k) => Interregnum.QuietRing(h));
        }

        private static IEnumerable<IntStep> IntCond(int ms, ConditionEffectIndex effect, bool on)
        {
            return IntStep.At(ms, (h, t) => Interregnum.SetCond(h, effect, on));
        }

        private _ HiddenInterregnumFight = () => Behav()
            // the gates the four come through, each put into the state it serves. The middle one is there from
            // the start: it opens 3.7 s after the first player comes, and again for the Wanderer. Two more bring
            // Ramm (east) and Nefret (west), then spin with Ozuchi and Izel until the four fight together
            .Init("Interregnum Gate",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("idle"),
                    new State("middle",
                        new State("wait",
                            new IntWhen(h => h.World.Players.Count > 0, "warm")
                            ),
                        new State("warm",
                            new TimedTransition(3700, "open")
                            ),
                        new State("open",
                            new IntTimeline(0,
                                IntStyles(0, IntOpen),
                                IntStep.At(1630, (h, t) =>
                                {
                                    var c = Interregnum.Centre(h);
                                    Interregnum.Arrive(h, "Black Blade Ozuchi", "Ozuchi", 2700, c.X, c.Y);
                                    IntSetStage(h, Stage.Ozuchi);
                                }),
                                IntStyles(3040, "SetAlt5", "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                                ),
                            new IntWhen(h => Interregnum.World(h)?.Fight == Stage.MercsDown && !Interregnum.Alive(h, "Black Blade Ozuchi").Any(), "wanderer")
                            ),
                        new State("wanderer",
                            new IntTimeline(0,
                                IntStyles(200, IntOpen),
                                IntStep.At(800, (h, t) => Interregnum.Flash(h, 0.2f, 7)),
                                IntStep.At(3810, (h, t) =>
                                {
                                    Interregnum.Spawn(h, "The Wanderer", 0, 0);
                                    IntSetStage(h, Stage.Wanderer);
                                }),
                                IntStyles(6220, "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                                )
                            )
                        ),
                    new State("izel",
                        new IntTimeline(0,
                            IntStyles(200, IntOpen),
                            IntStep.At(1810, (h, t) => Interregnum.Arrive(h, "Izel the Grand Shaman", "Izel", 3200, h.X, h.Y)),
                            IntCloseAndGo(3410)
                            )
                        ),
                    IntSpinner("ramm", "Pirate Queen Ramm", "Ramm", 3300),
                    IntSpinner("nefret", "Nefret the Pharaoh", "Nefret", 4600)
                    )
            )

            // Black Blade Ozuchi: three lines, Invulnerable; then his first part (a 9-spike fan every 2 s, a pair of Big Pink Stars every
            // 0.2 s, two bursts of circling spinners); under 66% he calls Izel, holds 66% and fires Wind Spirals until Izel is under 30%;
            // under 33% the spin with Ramm and Nefret; the finale at the middle, open once the other three are under 5%
            .Init("Black Blade Ozuchi",
                new State(
                    new ScaleHP2(20),
                    new LastPoint(),
                    new State("intro",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0,
                            IntStep.At(2800, (h, t) => Interregnum.Say(h, "You've arrived, have you finally decided to accept your fate and end Oryx's tyranny?")),
                            IntStep.At(7000, (h, t) => Interregnum.Say(h, "Are you so blinded by selfishness that you cannot see the bigger picture? We will be vindicated!")),
                            IntStep.At(11000, (h, t) => Interregnum.Say(h, "ENOUGH! I will cut you down where you stand."))
                            ),
                        new TimedTransition(13500, "attack")
                        ),
                    new State("attack",
                        new IntEvery(0, 2000, (h, t, k) => Interregnum.Volley(h, t, 25, 9, 30, 330)),
                        new IntEvery(0, 200, (h, t, k) => Interregnum.Volley(h, t, 47, 2, 180, 180)),
                        // the bursts of spinners that fly out, then circle: a 5 s block, again every 12 s
                        new IntTimeline(12000,
                            IntStep.Every(2000, 200, 6, (h, t, k) =>
                            {
                                foreach (var id in new[] { 35, 36, 49, 50, 41, 42, 43, 44, 45, 46 }) Interregnum.Volley(h, t, id, 2, 180, 0);
                            }),
                            IntStep.Every(2200, 200, 4, (h, t, k) =>
                            {
                                foreach (var id in new[] { 37, 48 }) Interregnum.Volley(h, t, id, 2, 180, 0);
                            }),
                            IntStep.Every(4000, 200, 6, (h, t, k) =>
                            {
                                foreach (var id in new[] { 37, 48, 49, 50, 41, 42, 43, 44, 45, 46 }) Interregnum.Volley(h, t, id, 2, 180, 0);
                            })
                            ),
                        new State("guard",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(5200, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.66, "called")
                            ),
                        // under 66%: Invulnerable at once, still firing 2 s, then the spawner
                        new State("called",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2010, "izel")
                            )
                        ),
                    new State("izel",
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.Spawn(h, "Interregnum Gate", 2.5, 0, "izel");
                                IntSetStage(h, Stage.Izel);
                            }),
                            IntStyles(200, ""),
                            IntStep.At(4610, (h, t) => Interregnum.SetShare(h, 0.66))
                            ),
                        new IntEvery(4410, 2200, (h, t, k) => Interregnum.Volley(h, t, 38, 8, 15, 82.5 + 45 * k, turning: true)),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => Interregnum.World(h) == null || !Interregnum.World(h).IzelDown),
                        new IntWhen(h => Interregnum.World(h) != null && Interregnum.World(h).IzelDown && Interregnum.HpShare(h) < 0.33, "rotation")
                        ),
                    new State("rotation",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetShare(h, 0.33);
                                Interregnum.Spawn(h, "Interregnum Gate", 12, 0, "ramm");
                                Interregnum.Spawn(h, "Interregnum Gate", -12, 0, "nefret");
                                IntSetStage(h, Stage.RammNefret);
                            })
                            ),
                        new IntMoveTo(0, 12, 5, 200),
                        new IntRotationSpin(40, 6630, 9040),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    new State("finale",
                        new IntMoveTo(0, 0, 5, 400),
                        new IntTimeline(0,
                            IntStep.At(1810, (h, t) =>
                            {
                                Interregnum.Flash(h, 0.2f, 7);
                                Interregnum.Throw(h, Interregnum.At(h, 8, 0), 1.2, 0xFFC600, 1600);
                                Interregnum.Throw(h, Interregnum.At(h, -8, 0), 1.2, 0xFFC600, 1600);
                            }),
                            IntStep.At(3420, (h, t) =>
                            {
                                Interregnum.Spawn(h, "Interregnum Blood Gate", -8, 0);
                                Interregnum.Spawn(h, "Interregnum Blood Gate", 8, 0);
                            }),
                            IntStep.At(4030, (h, t) => Interregnum.SetShare(h, 0.5))
                            ),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => Interregnum.World(h) == null || Interregnum.World(h).FinaleDown.Count < 3),
                        new IntWhen(h => Interregnum.World(h) != null && Interregnum.World(h).FinaleDown.Count >= 3 && Interregnum.Spent(h), "despawn")
                        ),
                    new State("despawn",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, IntStep.At(0, (h, t) =>
                        {
                            Interregnum.Depart(h, "Ozuchi", 5500);
                            IntSetStage(h, Stage.MercsDown);
                        })),
                        new TimedTransition(5630, "die")
                        ),
                    new State("die", new Suicide())
                    ),
                IntMercLoot("Gilded Chain Scythe", "Storied Blades")
            )

            // Izel the Grand Shaman: 2.5 tiles round the middle with her Morningstar crosses and the lightning rings; under 30% she holds
            // (Ozuchi opens) and fights on; then the spin, and the finale's walk from the north anchor
            .Init("Izel the Grand Shaman",
                new State(
                    new ScaleHP2(20),
                    new LastPoint(),
                    new State("spawn",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3200, "fight")
                        ),
                    new State("fight",
                        new IzelCircle(),
                        new State("pre",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(200, "lightning")
                            ),
                        new State("lightning",
                            new IzelLightning(),
                            new State("open",
                                new HpLessTransition(0.30, "held")
                                ),
                            new State("held",
                                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                                new IntTimeline(0, IntStep.At(0, (h, t) => { if (Interregnum.World(h) != null) Interregnum.World(h).IzelDown = true; }))
                                )
                            ),
                        new IntStageTransition(Stage.RammNefret, "rotation")
                        ),
                    new State("rotation",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, IntStep.At(0, (h, t) => Interregnum.SetShare(h, 0.30))),
                        new IntMoveTo(0, -12, 5, 200),
                        new IntRotationSpin(5, 6630, 9040),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    IntFinaleState("A", 0, -8, 0, 4030, 7430, 8230),
                    IntDespawn("Izel", 4000)
                    ),
                IntMercLoot("Obsidian Macuahuitl", "Storm Caller")
            )

            // Pirate Queen Ramm: to the middle at 10 tiles a second, her whirl (a blast of 100 a tile and a bit round her, every
            // second) and the bombs; Invulnerable until Nefret is under 30%; under 30% herself the finale begins
            .Init("Pirate Queen Ramm",
                new State(
                    new ScaleHP2(20),
                    new LastPoint(),
                    new State("fight",
                        new Whirl("Ramm Spins", 4600),
                        new IntEvery(4820, 1000, (h, t, k) =>
                            Interregnum.Blast(h, new Position(h.X, h.Y), 1.3f, 100, ConditionEffectIndex.Nothing, 0, 0xFF3030, true)),
                        new IntMoveTo(0, 0, 10, 3820),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => Interregnum.World(h) == null || !Interregnum.World(h).NefretDown),
                        new State("warm",
                            new TimedTransition(4820, "bombs")
                            ),
                        new State("bombs",
                            new RammBombs()
                            ),
                        new IntWhen(h => Interregnum.World(h) != null && Interregnum.World(h).NefretDown && Interregnum.HpShare(h) < 0.30, "finale")
                        ),
                    IntFinaleState("B", -5, 6, 1, 3820, 7230, 8030, true),
                    IntDespawn("Ramm", 4300)
                    ),
                IntMercLoot("Pirate's Sidearms", "Rusted Barrel")
            )

            // Nefret the Pharaoh: 6 tiles round the middle at 5 a second with a pair of Flaming Skulls every 0.2 s turning 15 degrees;
            // under 30% she holds (Ramm opens) and fights on until the finale
            .Init("Nefret the Pharaoh",
                new State(
                    new ScaleHP2(20),
                    new LastPoint(),
                    new State("fight",
                        new IntEvery(4620, 200, (h, t, k) => Interregnum.Volley(h, t, 3, 2, 180, 105 + 15 * k, turning: true)),
                        new IntOrbit(6, 5, 1, 5020),
                        new State("guard",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(4820, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.30, "held")
                            ),
                        new State("held",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new IntTimeline(0, IntStep.At(0, (h, t) => { if (Interregnum.World(h) != null) Interregnum.World(h).NefretDown = true; }))
                            ),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    IntFinaleState("C", 5, 6, 2, 4030, 7430, 8230),
                    IntDespawn("Nefret", 4000)
                    ),
                IntMercLoot("Ritual Khopesh", "Royal Sekhem")
            )

            // the two portals Ozuchi calls at the finale, 8 tiles east and west: open over 0.8 s, then a ring of eleven Red Magic every 3.6 s
            // at a random angle while bobbing round a circle of 0.65 tiles at 2 a second
            .Init("Interregnum Blood Gate",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("live",
                        new IntTimeline(0, IntStyles(200, IntOpen)),
                        new IntEvery(1210, 3610, (h, t, k) => Interregnum.Volley(h, t, 0, 11, 360.0 / 11, Interregnum.Rand.NextDouble() * 360)),
                        new IntOrbit(0.65, 2, 1, 1610, new Position { X = -0.42f, Y = 0 }),
                        new IntStageTransition(Stage.MercsDown, "close")
                        ),
                    new State("close",
                        new IntTimeline(0, IntCloseAndGo(200))
                        )
                    )
            )

            // the Wanderer
            .Init("The Wanderer",
                new State(
                    new ScaleHP2(20),
                    new LastPoint(),
                    new State("arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0,
                            IntStep.At(4010, (h, t) => Interregnum.Say(h, "So you wish to stop us? Why?")),
                            IntStep.At(6430, (h, t) => Interregnum.Say(h, "Do we not share the same goals?")),
                            IntStep.At(8830, (h, t) => Interregnum.Say(h, "No matter, I will not let you get in our way!"))
                            ),
                        new TimedTransition(10440, "dodge")
                        ),
                    new State("cycle",
                        new IntWhen(h => Interregnum.Spent(h), "beaten"),
                        // Dodge this!: daggers every 0.8 s in two sweeps each way, a dagger cross every 2.4 s turning 22.5, the axe fans
                        // each named attack starts on the middle: he walks back there at 10 tiles a second
                        new State("dodge",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) =>
                                {
                                    Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                                    Interregnum.Say(h, "Dodge this!");
                                    Interregnum.Flash(h, 0.2f, 20);
                                }),
                                IntQuiet(4210, 10),
                                IntStep.Every(4210, 2400, 5, (h, t, k) => Interregnum.Volley(h, t, 73, 4, 90, 202.5 + 22.5 * k, turning: true)),
                                IntStep.Every(4210, 800, 13, (h, t, k) =>
                                {
                                    int j = k / 2;
                                    Interregnum.Volley(h, t, 66, 4, 90, k % 2 == 0 ? 232 + 17 * j : 225 - 25 * j, turning: true);
                                    Interregnum.Volley(h, t, 67, 4, 90, k % 2 == 0 ? 213 - 17 * j : 220 + 25 * j, turning: true);
                                }),
                                IntStep.At(4410, (h, t) => IntDodgeFan(h, t, 53, 75)),
                                IntStep.At(7820, (h, t) => IntDodgeFan(h, t, 40, 0)),
                                IntCond(8420, ConditionEffectIndex.Invulnerable, false),
                                IntCond(14030, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new TimedTransition(15830, "talk2")
                            ),
                        new State("talk2",
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "I have been watching you, you heroes have repeatedly done the impossible, you have felled the Mad God countless times.")),
                                IntStep.At(2410, (h, t) => Interregnum.Say(h, "But what has any of it achieved?")),
                                IntStep.At(4830, (h, t) => Interregnum.Say(h, "He always returns..."))
                                ),
                            new TimedTransition(7430, "ram")
                            ),
                        // Ram Through!: four shadow portals on the diagonals 13 out, dagger storms, his charges at the players, the shadows
                        new State("ram",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "Ram Through!")),
                                IntQuiet(0, 19),
                                IntStep.At(2410, (h, t) =>
                                {
                                    foreach (var d in new[] { -1, 1 })
                                        foreach (var e in new[] { -1, 1 }) Interregnum.Spawn(h, "Wanderer Shadow Gate", 9.19 * d, 9.19 * e, "ram");
                                }),
                                IntStep.At(2610, (h, t) => Interregnum.Flash(h, 0.4f, 3)),
                                IntStep.Every(3810, 600, 5, (h, t, k) => IntDaggers(h, t)),
                                IntCond(4010, ConditionEffectIndex.Invulnerable, false),
                                IntCond(4010, ConditionEffectIndex.Armored, true),
                                IntCond(6810, ConditionEffectIndex.Armored, false),
                                IntCond(6810, ConditionEffectIndex.Invulnerable, true),
                                IntCond(8820, ConditionEffectIndex.Invulnerable, false),
                                IntCond(13830, ConditionEffectIndex.Invulnerable, true),
                                IntStep.Every(15840, 600, 5, (h, t, k) => IntDaggers(h, t)),
                                IntCond(16040, ConditionEffectIndex.Invulnerable, false),
                                IntCond(16040, ConditionEffectIndex.Armored, true),
                                IntCond(18840, ConditionEffectIndex.Armored, false),
                                IntCond(18840, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new State("ramWait",
                                new TimedTransition(7020, "ramCharge")
                                ),
                            new State("ramCharge",
                                new WandererCharge(),
                                new TimedTransition(6810, "ramBack")
                                ),
                            new State("ramBack",
                                new IntMoveTo(0, 0, 10)
                                ),
                            new TimedTransition(20850, "talk3")
                            ),
                        new State("talk3",
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "You are all merely an inconvenience to him.")),
                                IntStep.At(2400, (h, t) => Interregnum.Say(h, "You can never truly defeat him, and no matter how legendary your heroes are, they all eventually find their end.")),
                                IntStep.At(4880, (h, t) => Interregnum.Say(h, "I have seen it, again and again.")),
                                IntStep.At(7280, (h, t) => Interregnum.Say(h, "I am not willing to witness it any longer."))
                                ),
                            new TimedTransition(8680, "flurry")
                            ),
                        // Sword Flurry!: four portals 12.5 out circling, his spinning axes, sword crosses and blue rings
                        new State("flurry",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) =>
                                {
                                    Interregnum.Say(h, "Sword Flurry!");
                                    Interregnum.Flash(h, 0.2f, 20);
                                }),
                                IntStep.At(2400, (h, t) =>
                                {
                                    Interregnum.Spawn(h, "Wanderer Gate", 0, 12.5, "flurry");
                                    Interregnum.Spawn(h, "Wanderer Gate", -12.5, 0, "flurry");
                                    Interregnum.Spawn(h, "Wanderer Gate", 0, -12.5, "flurry");
                                    Interregnum.Spawn(h, "Wanderer Gate", 12.5, 0, "flurry");
                                }),
                                IntQuiet(2400, 13),
                                IntStep.Every(3610, 200, 56, (h, t, k) => Interregnum.Volley(h, t, 2, 3, 120, 245 + 5 * k, turning: true)),
                                IntStep.Every(3810, 600, 6, (h, t, k) => Interregnum.Volley(h, t, 1, 3, 120, 300)),
                                IntStep.Every(11440, 600, 6, (h, t, k) => Interregnum.Volley(h, t, 1, 3, 120, 300)),
                                IntStep.Every(4610, 1810, 6, (h, t, k) => Interregnum.Volley(h, t, 33, 10, 36, 185 + 5 * k, turning: true)),
                                IntCond(6820, ConditionEffectIndex.Invulnerable, false),
                                IntCond(14850, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new TimedTransition(16650, "talk4")
                            ),
                        new State("talk4",
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "What do you not understand, do you truly believe this endless cycle will result in your victory?")),
                                IntStep.At(3620, (h, t) => Interregnum.Say(h, "Can you not see that this is the only way?"))
                                ),
                            new TimedTransition(9050, "shade")
                            ),
                        // Shadestep!: shadow portals 14 out on the four sides, spinner portals on the corners; he walks after the players
                        // firing growing fans at the nearest, for 13.5 s; then Dodge this! again
                        new State("shade",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "Shadestep!")),
                                IntStep.At(2410, (h, t) =>
                                {
                                    Interregnum.Spawn(h, "Wanderer Shadow Gate", 0, 14, "shade");
                                    Interregnum.Spawn(h, "Wanderer Shadow Gate", -14, 0, "shade");
                                    Interregnum.Spawn(h, "Wanderer Shadow Gate", 0, -14, "shade");
                                    Interregnum.Spawn(h, "Wanderer Shadow Gate", 14, 0, "shade");
                                    Interregnum.Spawn(h, "Wanderer Gate", -10.61, 9.61, "shade");
                                    Interregnum.Spawn(h, "Wanderer Gate", -10.61, -9.61, "shade");
                                    Interregnum.Spawn(h, "Wanderer Gate", 9.61, -10.61, "shade");
                                    Interregnum.Spawn(h, "Wanderer Gate", 9.61, 10.61, "shade");
                                }),
                                IntStep.At(2610, (h, t) => Interregnum.Flash(h, 0.4f, 3)),
                                IntQuiet(3610, 10),
                                IntStep.Every(3610, 800, 5, (h, t, k) => IntShadeFan(h, t, 3 + 2 * k)),
                                IntStep.Every(8620, 800, 5, (h, t, k) => IntShadeFan(h, t, 3 + 2 * k)),
                                IntCond(3810, ConditionEffectIndex.Invulnerable, false),
                                IntCond(3810, ConditionEffectIndex.Armored, true),
                                IntCond(13300, ConditionEffectIndex.Armored, false),
                                IntCond(13300, ConditionEffectIndex.Invulnerable, true),
                                IntStep.At(13400, (h, t) => IntClearHelpers(h))
                                ),
                            new State("shadeWait",
                                new TimedTransition(4010, "shadeWalk")
                                ),
                            new State("shadeWalk",
                                new WandererStalk(),
                                new TimedTransition(9200, "shadeBack")
                                ),
                            new State("shadeBack",
                                new IntMoveTo(0, 0, 10)
                                ),
                            new TimedTransition(13500, "dodge")
                            )
                        ),
                    // at 1 HP: back to the middle, his last talk, full health and Invulnerable a second after the last line, the finale
                    new State("beaten",
                        new IntMoveTo(0, 0, 10),
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetCond(h, ConditionEffectIndex.Armored, false);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, false);
                            }),
                            IntStep.At(200, (h, t) => Interregnum.Say(h, "You are stronger than I, more determined than I.")),
                            IntStep.At(1000, (h, t) => IntClearHelpers(h)),
                            IntStep.At(2810, (h, t) => Interregnum.Say(h, "Perhaps you will find a way to free the realm yourselves...")),
                            IntStep.At(5810, (h, t) => Interregnum.Say(h, "No...")),
                            IntStep.At(8620, (h, t) => Interregnum.Say(h, "I have countless others depending on my success.")),
                            IntStep.At(10600, (h, t) =>
                            {
                                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                                Interregnum.SetShare(h, 1);
                            })
                            ),
                        new TimedTransition(11020, "finale")
                        ),
                    new State("finale",
                        new IntWhen(Interregnum.Spent, "dying"),
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) => Interregnum.Say(h, "I will not let you take this from us!")),
                            IntStep.At(5030, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double a = i * Math.PI / 2, b = a + Math.PI / 4;
                                    Interregnum.Spawn(h, "Wanderer Ring Gate", 3 * Math.Cos(a), 3 * Math.Sin(a), "ring1");
                                    Interregnum.Spawn(h, "Wanderer Ring Gate", 12 * Math.Cos(b), 12 * Math.Sin(b), "ring4");
                                }
                            }),
                            IntStep.At(9040, (h, t) => IntThrowSwords(h, SwordsA)),
                            IntQuiet(9040, 5),
                            IntCond(9240, ConditionEffectIndex.Invulnerable, false),
                            IntStep.At(13310, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double b = i * Math.PI / 2 + Math.PI / 4;
                                    Interregnum.Spawn(h, "Wanderer Ring Gate", 6 * Math.Cos(b), 6 * Math.Sin(b), "ring2");
                                }
                            }),
                            IntCond(13510, ConditionEffectIndex.Invulnerable, true),
                            IntStep.At(22730, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double a = i * Math.PI / 2;
                                    Interregnum.Spawn(h, "Wanderer Ring Gate", 9 * Math.Cos(a), 9 * Math.Sin(a), "ring3");
                                }
                            })
                            ),
                        new State("finaleStart",
                            new TimedTransition(17310, "finaleLoop")
                            ),
                        // from his second sword throw on, the same 19.5 s over and over
                        new State("finaleLoop",
                            new IntTimeline(19460,
                                IntStep.At(0, (h, t) => IntThrowSwords(h, SwordsA)),
                                IntQuiet(0, 6),
                                IntCond(210, ConditionEffectIndex.Invulnerable, false),
                                IntStep.At(5020, (h, t) => IntThrowSwords(h, SwordsB)),
                                IntCond(5620, ConditionEffectIndex.Invulnerable, true),
                                IntQuiet(9420, 7),
                                IntCond(9620, ConditionEffectIndex.Invulnerable, false),
                                IntStep.At(10630, (h, t) => IntThrowSwords(h, SwordsA)),
                                IntStep.Every(15440, 200, 20, (h, t, k) => Interregnum.Volley(h, t, 2, 3, 120, 245 + 5 * k, turning: true)),
                                IntCond(15640, ConditionEffectIndex.Invulnerable, true)
                                )
                            )
                        ),
                    new State("dying",
                        new IntTimeline(0, IntStep.At(0, (h, t) =>
                        {
                            IntSetStage(h, Stage.Done);
                            Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                        })),
                        new TimedTransition(400, "dead")
                        ),
                    new State("dead",
                        new IntTimeline(0, IntStep.At(0, (h, t) =>
                        {
                            IntClearHelpers(h);
                        })),
                        new Suicide()
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Life", 0.6),
                    new ItemLoot("Potion of Mana", 0.6),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new TierLoot(12, ItemType.Weapon, 0.06), new TierLoot(13, ItemType.Weapon, 0.03),
                    new TierLoot(13, ItemType.Armor, 0.06), new TierLoot(14, ItemType.Armor, 0.02),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Frangible Longbow", 0.01),
                    new ItemLoot("Huntsman's Volley", 0.01),
                    new ItemLoot("Sunken Fire Opal Ring", 0.008),
                    new ItemLoot("Faded Heart Scarab", 0.008),
                    new ItemLoot("Fractured Hannya", 0.008),
                    new ItemLoot("Gilded Chain Scythe", 0.005),
                    new ItemLoot("Obsidian Macuahuitl", 0.005),
                    new ItemLoot("Pirate's Sidearms", 0.005),
                    new ItemLoot("Ritual Khopesh", 0.005),
                    new ItemLoot("Royal Sekhem", 0.005),
                    new ItemLoot("Hidden Interregnum Key", 0.02))
            )

            // the Wanderer's helpers: each is spawned and put straight into the state of the attack it serves (Interregnum.Spawn)
            .Init("Wanderer Shadow Gate",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("idle"),
                    // Ram Through: open at 2.2 s, a shadow at 3.0, 8.0 and 13.0 s, closing from 16.8 s
                    new State("ram",
                        new IntTimeline(0,
                            IntStyles(2200, IntOpen),
                            IntStep.Every(3000, 5015, 3, (h, t, k) =>
                            {
                                var s = Interregnum.SpawnAt(h, "Wanderer Shadow", h.X, h.Y);
                                if (s != null) Interregnum.Switch(s, "dash");
                            }),
                            IntCloseAndGo(16830)
                            )
                        ),
                    // Shadestep: every 5.02 s from 2.2 s open, a shadow, close
                    new State("shade",
                        new State("shadeWait", new TimedTransition(2200, "shadeLoop")),
                        new State("shadeLoop",
                            new IntTimeline(5020,
                                IntStyles(0, IntOpen),
                                IntStep.At(810, (h, t) =>
                                {
                                    var s = Interregnum.SpawnAt(h, "Wanderer Shadow", h.X, h.Y);
                                    // the north and east ones' shadows go at 0.8 s, the south and west ones' at 1.0
                                    double a = Interregnum.Polar(h);
                                    if (s != null) Interregnum.Switch(s, Math.Cos(a * Math.PI / 180) > 0.5 || Math.Sin(a * Math.PI / 180) < -0.5 ? "fan" : "fanLong");
                                }),
                                IntStyles(1610, "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                                )
                            )
                        )
                    )
            )
            .Init("Wanderer Shadow",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("idle"),
                    new State("dash", new ShadowDash()),
                    new State("fan", new ShadowFan(800)),
                    new State("fanLong", new ShadowFan(1000))
                    )
            )
            .Init("Wanderer Gate",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("idle"),
                    // Sword Flurry: open over 0.8 s from 0.2 s; from 1.41 s round the room the other way at 4 tiles a second, a fan of five
                    // Portal Bolts every 0.4 s at its angle round the middle - 30, the arrows every 1.2 s; closing at 12.65 s
                    new State("flurry",
                        new IntTimeline(0, IntStyles(200, IntOpen), IntCloseAndGo(12650)),
                        new State("flurryWait", new TimedTransition(1410, "flurrySpin")),
                        new State("flurrySpin",
                            new IntOrbit(12.5, 4, -1),
                            new IntTimeline(0,
                                IntStep.Every(0, 400, 28, (h, t, k) => Interregnum.VolleyHere(h, t, 2, 5, 15, Interregnum.Polar(h) - 30))),
                            new PortalArrows(0, 10840),
                            new TimedTransition(10850, "flurryStill")
                            ),
                        new State("flurryStill")
                        ),
                    // Shadestep: open, then from 1.4 s a ring of sixteen Portal Spinners every 1.2 s, at 275 and 5 degrees on each time
                    new State("shade",
                        new IntTimeline(0,
                            IntStyles(200, IntOpen),
                            IntStep.Every(1400, 1200, 20, (h, t, k) => Interregnum.Volley(h, t, 0, 16, 22.5, 275 + 5 * k, turning: true)))
                        )
                    )
            )
            // the finale's rings: 4 portals each, 3 (ring 1), 6 (ring 2), 9 (ring 3) and 12 (ring 4) tiles out, open over 0.8 s, circling at
            // 4 tiles a second from 1.4 s (rings 1 and 3 one way, 2 and 4 the other); a white pulse 0.4 s before each cross of arrows,
            // every 2.8 s from 2.0 s (ring 4 from 3.0 s), from 225 (rings 1 and 4) or 270 degrees on by 45; ring 1 also an arrow at the middle
            .Init("Wanderer Ring Gate",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("idle"),
                    IntFinaleRing("ring1", 3, -1, 2000, 225, true),
                    IntFinaleRing("ring2", 6, 1, 2000, 270, false),
                    IntFinaleRing("ring3", 9, -1, 2000, 270, false),
                    IntFinaleRing("ring4", 12, 1, 3010, 225, false)
                    )
            )
            .Init("Wanderer Sword Landed", new State(new WandererSwordLanded()));

        private static State IntFinaleRing(string name, double radius, int dir, int firstMs, double start, bool atMiddle) =>
            new State(name,
                new IntTimeline(0, IntStyles(200, IntOpen)),
                new IntOrbit(radius, 4, dir, 1400),
                new FinaleRingShots(firstMs, start, atMiddle)
                );

        private static void IntShadeFan(Entity h, TickTime t, int count)
        {
            var p = Interregnum.NearestPlayer(h);
            double aim = p != null ? Interregnum.AngleTo(h, p) : 90;
            Interregnum.Volley(h, t, 9, count, 20, aim - 20 * (count - 1) / 2.0);
        }

        // a gate that brings one of them, then spins round the room with Ozuchi and Izel, 0.2 s ahead of them
        private static State IntSpinner(string name, string merc, string picture, int ms) =>
            new State(name,
                new State(name + "Spin",
                    new IntTimeline(0,
                        IntStyles(200, IntOpen),
                        IntStep.At(1810, (h, t) => Interregnum.Arrive(h, merc, picture, ms, h.X, h.Y))
                        ),
                    new IntRotationSpin(1, 6430, 8820),
                    new IntStageTransition(Stage.Finale, name + "Close")
                    ),
                new State(name + "Close",
                    new IntTimeline(0, IntCloseAndGo(410))
                    )
                );

        /// <summary>A merc's finale (Izel, Ramm, Nefret; Ramm's fall below 30% brings it on for all): to its anchor at 5 tiles a
        /// second from 0.4 s, its HP set to 30% and its rings of Purple Magic from ringMs, the walk between the anchors from walkMs, Invulnerable until openMs; under 5% it holds Invulnerable
        /// (the three held open Ozuchi).</summary>
        private static State IntFinaleState(string name, double ax, double ay, int slot, int ringMs, int walkMs, int openMs, bool bringsFinale = false)
        {
            return new State("finale",
                new IntTimeline(0, IntStep.At(0, (h, t) => { if (bringsFinale) IntSetStage(h, Stage.Finale); })),
                new IntMoveTo(ax, ay, 5, 400),
                new IntTimeline(0,
                    IntStep.At(4030, (h, t) => Interregnum.SetShare(h, 0.30))
                    ),
                IntFinaleRings(ringMs),
                new IntAnchorWalk(slot, walkMs),
                new State("finaleGuard",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(openMs, "finaleOpen")
                    ),
                new State("finaleOpen",
                    new HpLessTransition(0.05, "finaleHeld")
                    ),
                new State("finaleHeld",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new IntTimeline(0, IntStep.At(0, (h, t) => { if (Interregnum.World(h) != null) Interregnum.World(h).FinaleDown.Add(name); }))
                    ),
                new IntStageTransition(Stage.MercsDown, "despawn")
                );
        }

        /// <summary>The mercs' end with Ozuchi's last HP: the picture of their going, gone 4.0 s later with their loot.</summary>
        private static State IntDespawn(string picture, int ms)
        {
            return new State(
                new State("despawn",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new IntTimeline(0, IntStep.At(0, (h, t) => Interregnum.Depart(h, picture, ms))),
                    new TimedTransition(4010, "die")
                    ),
                new State("die", new Suicide())
                );
        }

        /// <summary>What each of the four leaves: its own things, the Syndicate's attires and a share of the usual.</summary>
        private static Threshold IntMercLoot(params string[] own) =>
            new Threshold(0.01, new MobDrops[]
            {
                new TierLoot(11, ItemType.Weapon, 0.06), new TierLoot(12, ItemType.Weapon, 0.03),
                new TierLoot(12, ItemType.Armor, 0.05), new TierLoot(5, ItemType.Ability, 0.08),
                new TierLoot(5, ItemType.Ring, 0.08), new ItemLoot("Potion of Attack", 0.15),
                new ItemLoot("Potion of Vitality", 0.25), new ItemLoot("Potion of Speed", 0.25),
                new ItemLoot("Heavy Syndicate Attire", 0.004), new ItemLoot("Light Syndicate Attire", 0.004),
                new ItemLoot("Mystic Syndicate Attire", 0.004)
            }.Concat(own.Select(id => (MobDrops)new ItemLoot(id, 0.01))).ToArray());
    }
}
