using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Secluded Thicket's three bosses, from Exalted Sanctum's BehaviorDb.SecludedThicket.cs
    // (AGPL-3.0, as this repository), their health and shots our own data's: Tezcacoatl and his six
    // Adult Basilisks, El Dorado and his three tribesmen, Xolotl and his storm. Doors, masks and
    // floors are SecludedThicketWorld's; the pieces the fights are made of, ThicketFights.cs.
    partial class BehaviorDb
    {
        // walking speeds below are in tiles a second: a fifth of that is what Follow, Wander,
        // StayCloseToSpawn and ReturnToSpawn take (Orbit takes it as it is)
        private static double Tiles(double aSecond) => aSecond / 5;

        private static State With(string name, IEnumerable<IStateChildren> first, params IStateChildren[] then) =>
            new State(name, first.Concat(then).ToArray());

        private static ConditionEffectBehavior Holds(ConditionEffectIndex effect) => new ConditionEffectBehavior(effect);

        private const ConditionEffectIndex Invincible = ConditionEffectIndex.Invincible, Invulnerable = ConditionEffectIndex.Invulnerable,
            Armored = ConditionEffectIndex.Armored;

        private static State Waits(string name, int ms, string next, ConditionEffectIndex effect) =>
            new State(name, Holds(effect), new TimedTransition(ms, next));

        private const string Adult1 = "Adult Basilisk", Adult2 = "Adult Basilisk 2", Adult3 = "Adult Basilisk 3", Adult4 = "Adult Basilisk 4",
            Adult5 = "Adult Basilisk 5", Adult6 = "Adult Basilisk 6", Tez = "Tezcacoatl the Great Basilisk", Xolotl = "Xolotl the Lightning God";
        private static readonly string[] Adults = { Adult1, Adult2, Adult3, Adult4, Adult5, Adult6 };
        private static readonly string[] Tribesmen = { "Bird Tribesman", "Insect Tribesman", "Demon Tribesman" };

        private _ SecludedThicket = () => Behav()
        .Init("Tezcacoatl the Great Basilisk",
            Tezcacoatl(),
            new Threshold(0.01,
                new ItemLoot("Doomed Nature Generator", 0.01),
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("Tezcacoatl's Tail", 0.025),
                new ItemLoot("Basilisk Hide Armor", 0.1),
                new ItemLoot("Staff of the Crystal Serpent", 0.02)
                )
            )
        // (his young, the Basilisk and its Baby, are in BehaviorDb.ForbiddenJungle.cs)
        .Init("Adult Basilisk", AdultBasilisk(1))
        .Init("Adult Basilisk 2", AdultBasilisk(2))
        .Init("Adult Basilisk 3", AdultBasilisk(3))
        .Init("Adult Basilisk 4", AdultBasilisk(4))
        .Init("Adult Basilisk 5", AdultBasilisk(5))
        .Init("Adult Basilisk 6", AdultBasilisk(6))

        .Init("El Dorado",
            ElDorado(),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("Cracked Crystal Skull", 0.005)
                )
            )
        .Init("Bird Tribesman", Tribesman("You disturb our ritual!", "I lay down my life for you, El Dorado!", 0xff001EE5, true, BirdFight(), BirdRage()))
        .Init("Insect Tribesman", Tribesman("You spit upon the gods!", "Oh great effigy, harness my strength in the afterlife!", 0xff65B200, false, InsectFight(), InsectRage()))
        .Init("Demon Tribesman", Tribesman("The gods have never forgotten your insult!", "The idol may use my powers!", 0xffBF0000, true, DemonFight(), DemonRage()))
        .Init("El Dorado Spirit",
            new State(
                Holds(Invincible),
                new Decay(1800),
                new State("drift", new Wander(Tiles(3.5)), new TimedTransition(600, "blink")),
                new State("blink", new Flash(0xff000000, 1, 1), new TimedTransition(1000, "skull")),
                new State("skull", new Shoot(20, 1, projectileIndex: 0, coolDown: 999999))
                )
            )
        .Init("Jungle Flame",
            new State(
                Holds(Invincible),
                new Decay(5200),
                new Shoot(1.2, 1, projectileIndex: 0, coolDown: 200)
                )
            )
        .Init("Bird Mask", new State(Holds(Invincible))).Init("Insect Mask", new State(Holds(Invincible))).Init("Demon Mask", new State(Holds(Invincible)))
        // (the masks in the walls: the number is the way into the room)
        .Init("ST B1", BirdShooter(33)).Init("ST B2", BirdShooter(147)).Init("ST B3", BirdShooter(327)).Init("ST B4", BirdShooter(213))
        .Init("ST I1", InsectShooter(90)).Init("ST I2", InsectShooter(0)).Init("ST I3", InsectShooter(180)).Init("ST I4", InsectShooter(270))
        .Init("ST D1", DemonShooter(90)).Init("ST D2", DemonShooter(90)).Init("ST D3", DemonShooter(90)).Init("ST D4", DemonShooter(90))
        .Init("ST D5", DemonShooter(180)).Init("ST D6", DemonShooter(180)).Init("ST D7", DemonShooter(0)).Init("ST D8", DemonShooter(0))
        .Init("ST D9", DemonShooter(270)).Init("ST D10", DemonShooter(270)).Init("ST D11", DemonShooter(270)).Init("ST D12", DemonShooter(270))

        .Init("Xolotl the Lightning God",
            LightningGod(),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("Potion of Life", 1),
                new ItemLoot("Mask of Lightning", 0.005),
                new ItemLoot("Lightning in a Bottle", 0.01)
                )
            )
        .Init("Lightning Totem", LightningTotem())
        .Init("Storm Generator",
            new State(
                Holds(Invincible),
                new State("quiet"),
                new State("swirl",
                    new Volleys(new[] { new Volley(0, 3, 4, 90, 12) }, loopMs: 200, loopTurn: 9)
                    )
                )
            )
        .Init("Lightning Target", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Chase, 6.5)))
        .Init("Lightning Target 2", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 7.2, radius: 9, turn: 45.8, roundXolotl: true)))
        .Init("Lightning Target 3", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Travel, 4.5, distance: 2, waitMs: 6000)))
        .Init("Lightning Target X", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 10, radius: 3, turn: -191, roundXolotl: true)))
        .Init("Lightning Target T", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 8.1, radius: 5, turn: -92.8)))
        .Init("Lightning Target N", CrosshairOut(270)).Init("Lightning Target E", CrosshairOut(0))
        .Init("Lightning Target S", CrosshairOut(90)).Init("Lightning Target W", CrosshairOut(180))
        .Init("Lightning Target NE", CrosshairOut(315)).Init("Lightning Target NW", CrosshairOut(225))
        .Init("Lightning Target SE", CrosshairOut(45)).Init("Lightning Target SW", CrosshairOut(135))
        .Init("Lightning Strike", new State(Holds(Invincible), new Decay(400)));

        // ---- Tezcacoatl --------------------------------------------------------------------------------

        // his breath: five shots, one behind another and each wider than the last
        private static IEnumerable<IStateChildren> Beams(int firstMs, int loopMs, params (int Count, double Gap)[] volleys) =>
            Enumerable.Range(0, 5).Select(id => (IStateChildren)new Volleys(
                volleys.Select((v, i) => new Volley(i == 0 ? 0 : loopMs, id, v.Count, v.Gap, null)).ToArray(), firstMs, loopMs));

        private static readonly double[] BoltWays = { 0, 180, 270, 90, 225, 45, 135, 315 };

        // one bolt after another, every way in turn
        private static Volleys Bolts(int id, int firstMs, int startAt = 0) =>
            new Volleys(Enumerable.Range(0, 8).Select(i => new Volley(i == 0 ? 0 : 200, id, 1, 0, BoltWays[(i + startAt) % 8])).ToArray(), firstMs, 200);

        // a wall of shields that turns a quarter round every third time
        private static Volleys Shields(int id, int count, double gap, double first) =>
            new Volleys(Enumerable.Range(0, 6).Select(i => new Volley(i == 0 ? 0 : 3000, id, count, gap, first + (i < 3 ? 0 : 90))).ToArray(), 1000, 3000);

        // his Adults, wherever they're up to, into the phase he's in
        private static IEnumerable<IStateChildren> AdultsTo(string state) => Adults.Select(a => (IStateChildren)new Order(40, a, state));

        private static State Tezcacoatl()
        {
            const uint Wake = 0xffFF4800;
            return new State(
                new ScaleHP2(20),
                new ThicketDeath(),
                new State("dormant",
                    Holds(Invincible),
                    new PlayerWithinTransition(10, "waiting")
                    ),
                new State("waiting",
                    Holds(Invincible),
                    new TimedTransition(10400, "wake")
                    ),
                new State("wake",
                    Holds(Invincible),
                    new Taunt("Hssss... who trespasses in my temple?"),
                    new Flash(Wake, 0.2, 15),
                    new TimedTransition(3000, "p1")
                    ),
                With("p1", Beams(600, 1200, (1, 0)),
                    new Follow(Tiles(2.25), 20, 1),
                    new Shoot(20, 2, 180, 6, coolDown: 1000),
                    new Shoot(20, 8, 45, 5, fixedAngle: 22.5, coolDown: 1400, coolDownOffset: 400),
                    new HpLessTransition(0.9, "p2"),
                    Waits("p1guard", 5200, "p1open", Invulnerable),
                    new State("p1open")
                    ),
                With("p2", AdultsTo("p2"),
                    new HoldHealth(0.9),
                    new Taunt("My brood will feast!"),
                    new BringIn(Adult1, Adult2, Adult3),
                    new HpLessTransition(0.75, "p3"),
                    new State("p2guard",
                        Holds(Invulnerable), Holds(Armored),
                        new TimedTransition(3200, "p2bolts")
                        ),
                    new State("p2bolts",
                        new Follow(Tiles(3.75), 20, 1),
                        Bolts(19, 0)
                        )
                    ),
                With("p3", AdultsTo("p3"),
                    new HoldHealth(0.75),
                    new BringIn(Adult4, Adult5, Adult6),
                    new Flash(Wake, 0.2, 15),
                    new ReturnToSpawn(Tiles(10), 0.1),
                    new HpLessTransition(0.62, "p4"),
                    new State("p3guard",
                        Holds(Invulnerable),
                        new Shoot(20, 10, 36, 7, fixedAngle: 18, coolDown: 999999, coolDownOffset: 3000),
                        new TimedTransition(3200, "p3teeth")
                        ),
                    new State("p3teeth",
                        new Shoot(20, 3, 15, 9, coolDown: 200)
                        )
                    ),
                With("p4", AdultsTo("p4"),
                    new HoldHealth(0.62),
                    new Flash(Wake, 0.2, 15),
                    new ReturnToSpawn(Tiles(10), 0.1),
                    new Shoot(20, 10, 36, 7, coolDown: 800, coolDownOffset: 800),
                    new HpLessTransition(0.55, "p5"),
                    Waits("p4guard", 3200, "p4rings", Invulnerable),
                    new State("p4rings",
                        Holds(ConditionEffectIndex.ArmorBroken),
                        new Volleys(new[] { new Volley(0, 20, 20, 18, 180), new Volley(400, 20, 20, 18, 189) }, loopMs: 400)
                        )
                    ),
                With("p5", AdultsTo("p5").Concat(Beams(0, 800, (1, 0), (2, 40))),
                    new HoldHealth(0.55),
                    new HpLessTransition(0.40, "p6"),
                    new State("p5guard",
                        Holds(Invulnerable),
                        new Wander(Tiles(1.8)),
                        new StayCloseToSpawn(Tiles(1.8), 1),
                        new TimedTransition(2000, "p5step")
                        ),
                    new State("p5step",
                        new Wander(Tiles(1.8)),
                        new StayCloseToSpawn(Tiles(1.8), 1),
                        new TimedTransition(2200, "p5chase")
                        ),
                    new State("p5chase",
                        new Follow(Tiles(7.0), 20, 1)
                        )
                    ),
                With("p6", AdultsTo("p6"),
                    new HoldHealth(0.40),
                    new Wander(Tiles(1.2)),
                    new StayCloseToSpawn(Tiles(3.0), 1),
                    Shields(10, 10, 13, 295),
                    Shields(10, 10, 13, 115),
                    Shields(11, 15, 8, 34),
                    Shields(11, 15, 8, 214),
                    new HpLessTransition(0.25, "p7"),
                    Waits("p6guard", 3200, "p6open", Invulnerable),
                    new State("p6open")
                    ),
                With("p7", AdultsTo("p7"),
                    new HoldHealth(0.25),
                    Holds(Invulnerable),
                    new ReturnToSpawn(Tiles(4.5), 0.1),
                    new ThicketBomb(3.5, 115, 0xffE90054, 1600, 1000, range: 20, minRange: 7.25, firstMs: 1000),
                    new Shoot(20, 10, 36, 7, coolDown: 1000, coolDownOffset: 2000),
                    new State("p7web", new TimedTransition(3500, "p7wait")),
                    new State("p7wait", new EntitiesNotExistsTransition(40, "p8", Adults))
                    ),
                With("p8", Beams(1000, 1000, (1, 0), (2, 40), (2, 80)),
                    new Taunt("The storm answers me!"),
                    new Flash(0xffFF0000, 1, 600),
                    new Shoot(20, 10, 36, 5, fixedAngle: 0, coolDown: 999999, coolDownOffset: 1000),
                    Bolts(19, 1200),
                    new State("p8guard",
                        Holds(Invulnerable),
                        new TimedTransition(3200, "p8open"),
                        new State("p8still", new TimedTransition(400, "p8run")),
                        new State("p8run", new Follow(Tiles(4.5), 30, 1))
                        ),
                    new State("p8open", new Follow(Tiles(4.5), 30, 1))
                    )
                );
        }

        private static readonly (float X, float Y)[] WebCorners = { (-5, -7), (5, -7), (-9, 0), (9, 0), (-5, 7), (5, 7) };
        private static readonly double[][] WebBeams =
        {
            new double[] { 0, 55, 120 }, new double[] { 180, 125, 60 }, new double[] { 0, 300, 60 },
            new double[] { 180, 240, 120 }, new double[] { 0, 305, 240 }, new double[] { 180, 235, 300 }
        };

        // One of his six. Unhurt beside him until he sends them to the corners of his web (p7), where
        // each has to fall. With no Tezcacoatl about (the Arena), "loose": on its own, and open to hurt.
        private static State AdultBasilisk(int n)
        {
            var i = n - 1;
            IStateChildren Alone() => new EntityNotExistsTransition(Tez, 40, "loose");
            return new State(
                new ScaleHP2(20),
                new State("p2",
                    Holds(Invulnerable), Alone(),
                    new Follow(Tiles(4.5), 20, 1),
                    new Shoot(2, 1, projectileIndex: 0, coolDown: 800)
                    ),
                new State("p3",
                    Holds(Invulnerable), Alone(),
                    new Orbit(3.5 + i, 6.5, 30, Tez, 0, 0, false),
                    new Shoot(10, 10, 36, 1, fixedAngle: 0, coolDown: 1100, coolDownOffset: 1000)
                    ),
                new State("p4",
                    Holds(Invulnerable), Alone(),
                    new State("p4circle",
                        new Orbit(3.5 + i, 6.5, 30, Tez, 0, 0, false),
                        new Shoot(10, 10, 36, 1, fixedAngle: 0, coolDown: 1100),
                        new TimedTransition(3200, "p4walk")
                        ),
                    new State("p4walk",
                        new Follow(Tiles(3.5), 20, 1),
                        new Shoot(10, 8, 45, 3, fixedAngle: 22.5, coolDown: 999999)
                        )
                    ),
                new State("p5",
                    Holds(Invulnerable), Alone(),
                    new Orbit(6.0, 1.5, 30, Tez, 0, 0, false),
                    Bolts(2, 0, i)
                    ),
                new State("p6",
                    Holds(Invulnerable), Alone(),
                    new Orbit(4.5 + 0.5 * i, 4.0 + 0.9 * i, 30, Tez, 0, 0, n % 2 != 0),
                    new Shoot(10, 1, projectileIndex: 8, fixedAngle: 90, coolDown: 2000)
                    ),
                new State("p7",
                    Alone(),
                    new ToBossSpot(Tez, WebCorners[i].X, WebCorners[i].Y, 8.5),
                    Waits("p7go", 3000, "p7web", Invulnerable),
                    With("p7web", WebBeams[i].Select((a, k) => (IStateChildren)new Shoot(30, 1, projectileIndex: 5 + k, fixedAngle: a, coolDown: 200)),
                        new Flash(0xff0000FF, 1.0, 120),
                        new Shoot(10, 8, 45, 3, fixedAngle: 22.5, coolDown: 1000),
                        new Shoot(12, 1, projectileIndex: 4, coolDown: 1100),
                        Waits("p7guard", 200, "p7armor", Invulnerable),
                        Waits("p7armor", 3000, "p7open", Armored),
                        new State("p7open")
                        )
                    ),
                new State("loose",
                    new Follow(0.6, 12, 2),
                    new Shoot(2, 1, projectileIndex: 0, coolDown: 700),
                    new Shoot(4, 3, 30, 1, coolDown: 1500),
                    new Shoot(10, 1, projectileIndex: 2, predictive: 0.3, coolDown: 1800),
                    new Shoot(8, 2, 20, 4, coolDown: 2000)
                    )
                );
        }

        // ---- El Dorado -----------------------------------------------------------------------------------

        // `ways` walls of spikes, the first at each of `firsts` in turn
        private static Volleys Spikes(int ways, int count, double[] firsts, int firstMs, int everyMs, bool loop) =>
            new Volleys(firsts.SelectMany((a, lap) => Enumerable.Range(0, ways)
                .Select(k => new Volley(k == 0 && lap > 0 ? everyMs : 0, 0, count, 5, a + 360.0 / ways * k))).ToArray(), firstMs, everyMs, loop: loop);

        // unhurt while one of his tribesmen fights for him
        private static State Tribe(string name, double share, string next, IStateChildren more = null) => new State(name,
            new HoldHealth(share),
            Holds(Invulnerable),
            new DoradoSummon(),
            more,
            new State(name + "throw", new TimedTransition(2000, name + "fight")),
            new State(name + "fight",
                new Shoot(20, 10, 36, 7, coolDown: 600),
                new Flash(0xff000000, 1.0, 999),
                new EntitiesNotExistsTransition(40, next, Tribesmen)
                )
            );

        // the floor marked red, over and over
        private static State Marks(string name, bool threeQuarters) => new State(name,
            Waits(name + "calm", 2000, name + "mark", Invulnerable),
            new State(name + "mark",
                new DoradoMark(threeQuarters),
                new TimedTransition(4600, name + "after"),
                Waits(name + "guard", 200, name + "armor", Invulnerable),
                Waits(name + "armor", 2400, name + "open", Armored),
                new State(name + "open")
                ),
            new State(name + "after", new TimedTransition(2000, name + "calm"))
            );

        private static State ElDorado() => new State(
            new ScaleHP2(20),
            new ThicketDeath(),
            new State("dormant",
                Holds(Invincible),
                new PlayerWithinTransition(8.5, "waking")
                ),
            Waits("waking", 1810, "blink", Invincible),
            new State("blink",
                Holds(Invincible),
                new Flash(0xff000000, 7.0, 1),
                new ThicketMoment(ThicketMoment.Moment.DoradoWakes),
                new TimedTransition(7210, "p1")
                ),
            new State("p1",
                Spikes(3, 18, new double[] { 15, 345, 315 }, 400, 1610, true),
                new HpLessTransition(0.8, "t1"),
                Waits("p1guard", 3030, "p1open", Invulnerable),
                new State("p1open")
                ),
            Tribe("t1", 0.8, "p2"),
            new State("p2",
                new HoldHealth(0.8),
                new Shoot(20, 2, 0, 6, coolDown: 1200),
                new BringEvery("El Dorado Spirit", 2000),
                new HpLessTransition(0.6, "t2"),
                Marks("p2z", false)
                ),
            Tribe("t2", 0.6, "p3", new BringEvery("El Dorado Spirit", 2000)),
            new State("p3",
                new Shoot(20, 2, 0, 6, coolDown: 1200),
                new ThrowIn("Jungle Flame", 1600, 1600),
                new HpLessTransition(0.4, "t3"),
                Marks("p3z", true)
                ),
            Tribe("t3", 0.4, "p4", new ThrowIn("Jungle Flame", 1600, 1400)),
            new State("p4",
                new BringEvery("El Dorado Spirit", 1000),
                new ThrowIn("Jungle Flame", 1600, 2400),
                new State("p4spikes",
                    Spikes(4, 13, new double[] { 330, 15, 330 }, 800, 1800, false),
                    new ThicketBomb(2.5, 45, 0xff8A2BE2, 1600, 800, range: 20),
                    new TimedTransition(6220, "p4pause"),
                    Waits("p4guard", 200, "p4open", Invulnerable),
                    new State("p4open")
                    ),
                Waits("p4pause", 1810, "p4mark", Invulnerable),
                new State("p4mark",
                    new DoradoMark(false, true),
                    new TimedTransition(4600, "p4spikes"),
                    Waits("p4mguard", 200, "p4marmor", Invulnerable),
                    Waits("p4marmor", 2400, "p4mopen", Armored),
                    new State("p4mopen")
                    )
                )
            );

        // one of El Dorado's three: grows out of its mask, fights, and rages below 27%
        private static State Tribesman(string hello, string rageLine, uint colour, bool stunImmune, State fight, State rage) => new State(
            new ScaleHP2(20),
            new ThicketDeath(),
            stunImmune ? Holds(ConditionEffectIndex.StunImmune) : null,
            new State("arrive",
                Holds(Invulnerable),
                new Grow(200, 1, 60, 100),
                new State("arrive0", new SetAltTexture(1), new TimedTransition(800, "arrive1")),
                new State("arrive1", new Taunt(hello), new TimedTransition(200, "arrive2")),
                new State("arrive2", new SetAltTexture(0), new TimedTransition(2000, "fight"))
                ),
            new State("fight",
                new HpLessTransition(0.27, "rage"),
                Waits("fightguard", 1000, fight.Name, Invulnerable),
                fight
                ),
            new State("rage",
                new Flash(colour, 1, 999),
                new Taunt(rageLine),
                new Grow(200, 100, 110, 120, 130, 140),
                Waits("rageguard", 2000, rage.Name, Invulnerable),
                rage
                )
            );

        private static Volleys BirdRings(int firstMs, params double[] firsts) =>
            new Volleys(firsts.Select((a, i) => new Volley(i == 0 ? 0 : 200, 1, 5, 72, a)).ToArray(), firstMs, 200);

        // from corner to corner of the temple, rings of bolts in each
        private static State BirdFight()
        {
            var corners = new[] { (51.5f, 61.5f), (77.5f, 61.5f), (77.5f, 77.5f), (51.5f, 77.5f) };
            string[] names = { "NW", "NE", "SE", "SW" };
            int[] legMs = { 3100, 1900, 3100, 1900 };
            var states = new List<IStateChildren>
            {
                new State("birdfirst",
                    Holds(Armored),
                    new MoveTo((float)Tiles(6.5), corners[0].Item1, corners[0].Item2),
                    new Shoot(20, 1, projectileIndex: 0, coolDown: 800),
                    new TimedTransition(2500, "atNW")
                    )
            };
            for (var i = 0; i < 4; i++)
            {
                var n = (i + 1) % 4;
                states.Add(new State("at" + names[i], BirdRings(500, 264, 224, 272, 256, 248, 216, 280, 240, 232), new TimedTransition(3600, "go" + names[n])));
                states.Add(new State("go" + names[n],
                    Holds(Armored),
                    new MoveTo((float)Tiles(8.5), corners[n].Item1, corners[n].Item2),
                    new Shoot(20, 1, projectileIndex: 0, coolDown: 800),
                    new TimedTransition(legMs[n], "at" + names[n])
                    ));
            }
            return new State("bird", states.ToArray());
        }

        private static State BirdRage() => new State("birdrage",
            new Follow(Tiles(8.0), 30, 1),
            new Shoot(20, 1, projectileIndex: 0, coolDown: 600),
            BirdRings(0, 264, 224, 272, 256, 248, 216)
            );

        private static State InsectFight() => new State("insect",
            new BreathingOrbit("El Dorado", 1.45, 5.2, 4800, 8.4, 140),
            // one spike, then two, up to a whole ring of nine
            new Volleys(Enumerable.Range(1, 9).Select(n => new Volley(n == 1 ? 0 : 400, 0, n, 40, null)).ToArray(), loopMs: 400),
            new Shoot(20, 1, projectileIndex: 1, coolDown: 1400, coolDownOffset: 400),
            Waits("insectarmor", 3000, "insectopen", Armored),
            new State("insectopen")
            );

        private static State InsectRage() => new State("insectrage",
            new State("insectdash",
                Holds(Armored),
                new Follow(Tiles(10), 30, 4),
                new Shoot(20, 1, projectileIndex: 1, coolDown: 600),
                new TimedTransition(600, "insectstand")
                ),
            new State("insectstand",
                new Shoot(20, 9, 40, 0, coolDown: 400),
                new Shoot(20, 1, projectileIndex: 1, coolDown: 600),
                new TimedTransition(2000, "insectdash")
                )
            );

        private static State DemonFight() => new State("demon",
            new State("demonchase",
                new Follow(Tiles(6.5), 30, 1),
                new Shoot(20, 4, 13, 0, coolDown: 400),
                new TimedTransition(6000, "demoncircle")
                ),
            new State("demoncircle",
                Holds(Armored),
                new Orbit(5.9, 1.96, 30, "El Dorado", 0, 0, true),
                new Shoot(20, 1, projectileIndex: 1, coolDown: 200),
                new TimedTransition(5000, "demonchase")
                )
            );

        private static State DemonRage() => new State("demonrage",
            new Follow(Tiles(8.0), 30, 1),
            new Shoot(20, 1, projectileIndex: 1, coolDown: 1000),
            new Shoot(20, 4, 13, 0, coolDown: 1200, coolDownOffset: 600),
            new Shoot(20, 2, 65, 0, coolDown: 1200),
            new Shoot(20, 2, 39, 0, coolDown: 1200)
            );

        private static State Shooter(IStateChildren fire) => new State(Holds(Invincible), new State("idle"), new State("fire", fire));

        private static State BirdShooter(double angle) => Shooter(new Volleys(
            new[] { new Volley(0, 0, 1, 0, angle), new Volley(200, 0, 1, 0, angle), new Volley(200, 0, 1, 0, angle) }, loopMs: 1400));

        private static State InsectShooter(double inward) => Shooter(new Volleys(
            new[] { new Volley(0, 0, 4, 45, inward - 67.5), new Volley(1000, 0, 5, 45, inward - 90) }, loopMs: 1000));

        private static State DemonShooter(double inward) => Shooter(new Shoot(30, 1, projectileIndex: 0, fixedAngle: inward, coolDown: 200));

        // ---- Xolotl --------------------------------------------------------------------------------------

        private static State Crosshair(LightningCrosshair how) => new State(Holds(Invincible), how);

        private static State CrosshairOut(double angle) =>
            Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Travel, 5.0, angle, distance: 8, waitMs: 2000, trigger: 0));

        // `ways` fans of shots, an eighth of a turn on each time
        private static Volleys Fans(int ways, int count, int everyMs, double first) =>
            new Volleys(Enumerable.Range(0, ways).Select(i => new Volley(0, 0, count, 9, first + 360.0 / ways * i)).ToArray(), 0, everyMs, 45);

        private static Volleys Rings(int count, int everyMs, int firstMs)
        {
            var gap = 360.0 / count;
            return new Volleys(new[] { new Volley(0, 2, count, gap, 180), new Volley(everyMs, 2, count, gap, 180 + gap / 2) }, firstMs, everyMs);
        }

        private static IEnumerable<Volley> Balls(int volleys, int count, int afterMs) =>
            Enumerable.Range(0, volleys).Select(i => new Volley(i == 0 ? afterMs : 200, 1, count, count == 4 ? 15 : 13, null));

        private static readonly string[] XolotlBoasts =
        {
            "Your feeble attacks cannot hurt a god!", "Nothing you do can touch me!", "I am invincible with the storm on my side!",
            "Laughable! Is that all the strength you can muster?", "Only an attack far beyond your comprehension could harm me as I now am!",
            "Nothing short of a lightning strike could penetrate my defenses!"
        };

        // his looks, by name
        private const int Raised = 1, Crackling = 2;
        private static Looks Stormy() => new Looks(200, Crackling, Raised);
        private static Looks Dancing() => new Looks(200, 3, 4, 5, 6);
        private static Looks Spent() => new Looks(400, 7, 8);
        private static Looks Electrified() => new Looks(200, 9, 10);

        // twenty seconds that can only be lived through (p8 holds him Invincible)
        private static State Storm(string name, string huff) => new State(name,
            Fans(4, 3, 1000, 351),
            new Shoot(25, 1, projectileIndex: 3, coolDown: 1200),
            new ThicketBomb(3.7, 140, 0xffFFFF00, 1000, 600, effect: ConditionEffectIndex.Sick, effectMs: 4000,
                offsets: new[] { (10.96f, 10.96f), (-10.96f, 10.96f), (-10.96f, -10.96f), (10.96f, -10.96f) }),
            new ThicketBomb(2.5, 140, 0xffFFFF00, 400, 600, range: 25, minRange: 10.8, all: true, effect: ConditionEffectIndex.Sick, effectMs: 4000),
            new TauntCowards(10.8, "Face me, you coward!", "You cannot hope to escape the storm!", "Hiding back there will do you no good, fool!"),
            new TimedTransition(20050, huff),
            new State(name + "0", new TimedTransition(200, name + "1")),
            new State(name + "1",
                Stormy(),
                new Order(30, "Storm Generator", "swirl"),
                new Shoot(25, 1, projectileIndex: 1, coolDown: 600),
                new LightningTargets(null, 3600)
                )
            );

        // out of breath: lightning striking him now is what kills him (LightningCrosshair)
        private static State Huff(string name, string next, params string[] boasts) => new State(name,
            new Order(30, "Storm Generator", "quiet"),
            Spent(),
            new State(name + "a",
                new Taunt("Huff... huff..."),
                new Flash(0xff0000FF, 1.0, 12),
                new LightningTargets("Lightning Target", 3000),
                new TimedTransition(12040, name + "b")
                ),
            new State(name + "b",
                new Taunt(boasts),
                new Flash(0xffFF0000, 0.2, 20),
                new LightningTargets("Lightning Target", 3000, 1960),
                new TimedTransition(4000, next)
                )
            );

        private static State LightningGod() => new State(
            new ScaleHP2(20),
            new ThicketDeath(),
            new DropPortalOnDeath("Realm Portal", 1.0),
            new State("dormant",
                Holds(Invincible),
                new PlayerWithinTransition(15, "stirs")
                ),
            new State("stirs",
                Holds(Invincible),
                new Flash(0xffFF4800, 1.0, 4),
                new TimedTransition(4000, "hello")
                ),
            new State("hello",
                Holds(Invincible),
                new Taunt("You have made a great mistake killing Mixcoatl. Now you shall be my next sacrifice!"),
                new Flash(0xffFF4800, 0.2, 15),
                new ThicketMoment(ThicketMoment.Moment.XolotlWakes),
                new TimedTransition(3000, "p1")
                ),
            new State("p1",
                new HpLessTransition(0.9, "p2"),
                new State("p1gun",
                    new Wander(Tiles(1.8)),
                    new StayCloseToSpawn(Tiles(1.8), 1),
                    Fans(2, 5, 400, 342),
                    new TimedTransition(4000, "p1chase"),
                    Waits("p1gunguard", 2200, "p1gunopen", Invulnerable),
                    new State("p1gunopen")
                    ),
                new State("p1chase",
                    new Follow(Tiles(4.5), 30, 1),
                    new Volleys(Balls(7, 1, 0).Concat(Balls(5, 2, 200)).ToArray(), loopMs: 200),
                    new TimedTransition(4000, "p1gun"),
                    Waits("p1chaseguard", 1000, "p1chaseopen", Invulnerable),
                    new State("p1chaseopen")
                    )
                ),
            // his chant, until the first bolt has struck
            new State("p2",
                new Taunt("Eltak Xifls'TOh Audraxas Qualtinero!"),
                new ThicketMoment(ThicketMoment.Moment.XolotlChants),
                Holds(Invulnerable),
                new ReturnToSpawn(Tiles(15), 0.1),
                new State("p2a", new TimedTransition(1000, "p2b")),
                new State("p2b", new BringIn("Lightning Target"), new TimedTransition(200, "p2c")),
                new State("p2c", new SetAltTexture(Raised), new Flash(0xffFFFF00, 0.5, 20), new TimedTransition(200, "p2d")),
                new State("p2d", Stormy(), new TimedTransition(2000, "p2e")),
                new State("p2e", new SetAltTexture(0), new EntityNotExistsTransition("Lightning Target", 40, "p2f")),
                new State("p2f", new Taunt("Gwuh huh huh! Now you fear the power you are up against!"), new TimedTransition(3000, "p3"))
                ),
            new State("p3",
                new Taunt("I will avenge the Masked Party God!", "You killed my acolytes, and I shall return the favor!",
                    "You destroyed the idol, now I will strike you down!", "You have slain a great beast, but you will fall before me!"),
                new Wander(Tiles(1.8)),
                new StayCloseToSpawn(Tiles(1.8), 2),
                Fans(4, 5, 1000, 342),
                new Volleys(new[]
                {
                    new Volley(0, 1, 1, 0, null), new Volley(400, 1, 1, 0, null), new Volley(400, 1, 1, 0, null),
                    new Volley(200, 1, 2, 13, null), new Volley(400, 1, 2, 13, null), new Volley(400, 1, 2, 13, null)
                }, 200, 200),
                new LightningTargets("Lightning Target", 5000),
                new HpLessTransition(0.7, "p4"),
                Waits("p3guard", 2200, "p3open", Invulnerable),
                new State("p3open")
                ),
            new State("p4",
                new Taunt("Oryx does not take kindly to intruders in his castle. He has offered quite the bounty for your charred corpses!"),
                new LightningTargets("Lightning Target 2", 4000),
                new HpLessTransition(0.5, "p5"),
                new State("p4a",
                    new Follow(Tiles(7.5), 30, 1),
                    new Shoot(25, 1, projectileIndex: 1, coolDown: 200),
                    new Shoot(25, 4, 15, 1, coolDown: 600, coolDownOffset: 400),
                    new ThicketBomb(5.0, 50, 0xffFFA500, 1000, 1200, range: 7, minRange: 3, effect: ConditionEffectIndex.Slowed, effectMs: 1600),
                    new HpLessTransition(0.65, "p4b"),
                    Waits("p4aguard", 2200, "p4aopen", Invulnerable),
                    new State("p4aopen")
                    ),
                new State("p4b",
                    new ReturnToSpawn(Tiles(15), 0.1),
                    Rings(20, 600, 800),
                    new ThicketBomb(1.6, 120, 0xffFF0000, 800, 600, range: 6.5, minRange: 2, firstMs: 800),
                    Waits("p4bguard", 1000, "p4bbroken", Invulnerable),
                    new State("p4bbroken", Holds(ConditionEffectIndex.ArmorBroken))
                    )
                ),
            new State("p5",
                new Taunt("Mixcoatl's ritual awakens the great power of the totems!"),
                new LightningTargets("Lightning Target 3", 5000),
                new HpLessTransition(0.3, "p6"),
                new State("p5still", Holds(Invulnerable), new ReturnToSpawn(Tiles(15), 0.1), new TimedTransition(1000, "p5dance")),
                new State("p5dance",
                    Holds(Invulnerable),
                    new ReturnToSpawn(Tiles(15), 0.1),
                    Dancing(),
                    new Order(30, "Lightning Totem", "awake"),
                    new TimedTransition(4000, "p5open")
                    ),
                new State("p5open",
                    new SetAltTexture(0),
                    new Wander(Tiles(1.8)),
                    new StayCloseToSpawn(Tiles(1.8), 2),
                    Fans(4, 5, 800, 342),
                    new TimedTransition(6800, "p5break")
                    ),
                new State("p5break",
                    new ReturnToSpawn(Tiles(15), 0.1),
                    new Flash(0xffFF0000, 0.2, 5),
                    Rings(20, 800, 1000),
                    new TimedTransition(5000, "p5open"),
                    Waits("p5breakguard", 1000, "p5broken", Invulnerable),
                    new State("p5broken", Holds(ConditionEffectIndex.ArmorBroken))
                    )
                ),
            new State("p6",
                new SetAltTexture(0),
                new Taunt("Static electricity permeates the air!"),
                new Order(30, "Lightning Totem", "field"),
                Rings(10, 1000, 800),
                new LightningTargets("Lightning Target X", 1000),
                new HpLessTransition(0.1, "p7"),
                new State("p6inner",
                    new Orbit(5.0, 5.5, 30, "Storm Generator", 0, 0, true),
                    new TimedTransition(5600, "p6outer"),
                    new State("p6guard", Holds(Invulnerable), Holds(Armored), new TimedTransition(2000, "p6open")),
                    new State("p6open")
                    ),
                new State("p6outer",
                    new Orbit(7.0, 11.5, 30, "Storm Generator", 0, 0, true),
                    Waits("p6outerarmor", 2000, "p6outeropen", Armored),
                    new State("p6outeropen")
                    )
                ),
            // until the four totems are broken
            new State("p7",
                new HoldHealth(0.1),
                new Taunt("Your brittle armor cannot withstand the might of the storm!"),
                Holds(Invulnerable),
                new ReturnToSpawn(Tiles(5.0), 0.1),
                new Order(30, "Lightning Totem", "brittle"),
                Dancing(),
                new Volleys(Balls(7, 1, 0).Concat(Balls(5, 2, 800)).Concat(Balls(5, 4, 1000)).ToArray(), 200, 1200),
                new State("p7a", new TimedTransition(1000, "p7b")),
                new State("p7b", new EntitiesNotExistsTransition(40, "p8", "Lightning Totem"))
                ),
            new State("p8",
                Holds(Invincible),
                new State("roar",
                    new Taunt("The roar of thunder shall be the last sound you hear!"),
                    new SetAltTexture(Raised),
                    new ThicketMoment(ThicketMoment.Moment.TheStorm),
                    new TimedTransition(1410, "storm1")
                    ),
                Storm("storm1", "huff1"),
                Huff("huff1", "storm2", XolotlBoasts[0], XolotlBoasts[1], XolotlBoasts[2]),
                Storm("storm2", "huff2"),
                Huff("huff2", "storm3", XolotlBoasts[3], XolotlBoasts[4]),
                Storm("storm3", "huff3"),
                Huff("huff3", "storm4", XolotlBoasts[5]),
                Storm("storm4", "huff4"),
                Huff("huff4", "storm4", XolotlBoasts)
                ),
            new State("struck",
                Holds(Invincible),
                new Taunt("GYAAAAACK!", "BYOOOOORT!", "GAZOOOORT!"),
                new Flash(0xffFFFFFF, 0.1, 16),
                Electrified(),
                new State("struck1", new TimedTransition(1800, "struck2")),
                new State("struck2", new Shoot(30, 60, 6, 4, fixedAngle: 0, coolDown: 999999), new TimedTransition(200, "struck3")),
                new State("struck3", new Suicide())
                )
            );

        // The four round Xolotl, there once El Dorado has fallen: asleep, then shooting whoever comes
        // near and throwing bombs further out, then a field of shots, and last of all brittle.
        private static State LightningTotem() => new State(
            new ScaleHP2(20),
            new ThicketDeath(),
            new State("idle", Holds(Invincible)),
            new State("awake",
                Holds(Invincible),
                new State("awakedance",
                    new Shoot(6, 1, projectileIndex: 1, coolDown: 1000),
                    new ThicketBomb(3.0, 55, 0xffFFC538, 1600, 900, range: 9.4, minRange: 5, effect: ConditionEffectIndex.Silenced, effectMs: 4000),
                    new TimedTransition(4000, "awakeafter")
                    ),
                new State("awakeafter",
                    new Shoot(6, 1, projectileIndex: 1, coolDown: 600),
                    new ThicketBomb(3.0, 75, 0xffFFC538, 1600, 1700, range: 9.4, minRange: 5, effect: ConditionEffectIndex.Silenced, effectMs: 4000)
                    )
                ),
            new State("field",
                Holds(Invincible),
                new Volleys(new[] { new Volley(0, 0, 6, 60, 180), new Volley(1000, 0, 6, 60, 210) }, 200, 1000)
                ),
            new State("brittle",
                new Flash(0xff0000FF, 1.0, 3),
                new Volleys(new[]
                {
                    new Volley(0, 0, 5, 72, 216), new Volley(600, 0, 5, 72, 252), new Volley(600, 0, 5, 72, 216), new Volley(600, 0, 5, 72, 252)
                }, loopMs: 2200),
                new Shoot(6, 1, projectileIndex: 1, coolDown: 1200, coolDownOffset: 200),
                new LightningTargets("Lightning Target T", 3000, 3000, true),
                Waits("brittlearmor", 3200, "brittleopen", Armored),
                new State("brittleopen")
                )
            );
    }
}
