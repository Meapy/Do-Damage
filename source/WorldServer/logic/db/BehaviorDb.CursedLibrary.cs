using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Cursed Library's monsters, after Exalted Sanctum's (logic/db/BehaviorDb.CursedLibrary.cs
    // and CursedLibraryBosses.cs, AGPL-3.0, as this repository), its speeds turned into ours. Avalon's
    // and the Phantom's fights are LibraryFights.cs; the switches, the secret wall and the Realm Eye
    // are CursedLibraryWorld's. Where the Arena brings Avalon or the Phantom (ArenaRounds.cs), they
    // fight their older way ("arena").
    partial class BehaviorDb
    {
        private const string LibraryMaggot = "Library Maggot", LibraryDeholder = "Library Deholder", LibraryEye = "Library Eye of the Edified";

        private static MobDrops[] LibraryTiers() => new MobDrops[]
        {
            new Threshold(0.01,
                new TierLoot(6, ItemType.Weapon, 0.1),
                new TierLoot(5, ItemType.Armor, 0.1),
                new TierLoot(7, ItemType.Weapon, 0.05),
                new TierLoot(8, ItemType.Weapon, 0.025),
                new TierLoot(3, ItemType.Ability, 0.05),
                new TierLoot(4, ItemType.Ability, 0.025),
                new TierLoot(6, ItemType.Armor, 0.05),
                new TierLoot(7, ItemType.Armor, 0.05),
                new TierLoot(8, ItemType.Armor, 0.025),
                new TierLoot(3, ItemType.Ring, 0.05),
                new TierLoot(4, ItemType.Ring, 0.025),
                new ItemLoot("Potion of Defense", 0.1)
                )
        };

        // the Hand's three forms, each until it has lost another third of its health
        private static State HandForm(string name, int alt, params IStateChildren[] children)
        {
            var all = new IStateChildren[children.Length + 3];
            all[0] = new SetAltTexture(alt);
            all[1] = new HpLessOnceTransition(0.667, "shift 1");
            all[2] = new HpLessOnceTransition(0.333, "shift 2");
            children.CopyTo(all, 3);
            return new State(name, all);
        }

        private static State HandShift(string name) =>
            new State(name,
                new Flash(0x0000FF, 1, 3),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true, 2000),
                new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                new FreshRandomTransition("LibraryHand", 3, null, "rock", "paper", "scissors")
                );

        private _ CursedLibrary = () => Behav()
        .Init("Library Beholder",
            new State(
                new Prioritize(
                    new Follow(1.0, 10, 7),
                    new Wander(0.4)
                    ),
                new Shoot(12, count: 5, shootAngle: 72, projectileIndex: 0, coolDown: 800),
                new Shoot(12, projectileIndex: 1, predictive: 1, coolDown: 1010)
                ),
            LibraryTiers()
            )
        // asleep until someone comes near, then wakes its eye
        .Init(LibraryDeholder,
            new State(
                new TransformOnDeath(LibraryMaggot, 1, 6),
                new State("dormant",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Wander(0.3),
                    new PlayerWithinTransition(12, "awake")
                    ),
                new State("awake",
                    new Order(6, LibraryEye, "awake"),
                    new Prioritize(
                        new Follow(0.6, 12, 1, duration: 1000, coolDown: 1000),
                        new Wander(0.4)
                        ),
                    new Shoot(8, coolDown: 1210)
                    )
                ),
            new ItemLoot("Health Potion", 0.05)
            )
        // circles its Deholder, burning whoever is close, and dashes at players once awake
        .Init(LibraryEye,
            new State(
                new State("dormant",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Orbit(5, 2, 20, LibraryDeholder, 0, 0),
                    new EntityNotExistsTransition(LibraryDeholder, 20, "alone")
                    ),
                new State("awake",
                    new Pulse(1.3, 70, 200, color: 0xFFFF4040),
                    new State("paired",
                        new Prioritize(
                            new LibraryDash(9, 7, 1000, 1800),
                            new Orbit(5, 2, 20, LibraryDeholder, 0, 0)
                            ),
                        new EntityNotExistsTransition(LibraryDeholder, 20, "alone")
                        ),
                    new State("alone",
                        new Prioritize(
                            new LibraryDash(9, 7, 1000, 1400),
                            new Wander(0.6)
                            )
                        )
                    )
                ),
            new ItemLoot("Magic Potion", 0.05)
            )
        // a turning spiral; armoured while it drifts, then a leap at the nearest player
        .Init("Library Lips of the Lost",
            new State(
                new TransformOnDeath(LibraryMaggot, 1, 6),
                new State("idle",
                    new Wander(0.2),
                    new PlayerWithinTransition(9, "spiral")
                    ),
                new State("spiral",
                    new LibrarySpin(0, 1, 0, 285, 15, 200),
                    new State("first shot",
                        new Wander(0.3),
                        new TimedTransition(200, "armored")
                        ),
                    new State("armored",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Wander(0.3),
                        new TimedTransition(3600, "stand")
                        ),
                    new State("stand",
                        new TimedTransition(800, "jump")
                        ),
                    new State("jump",
                        new LibraryDash(5, 12, 600, 10000),
                        new TimedTransition(1200, "armored")
                        )
                    )
                ),
            new ItemLoot("Magic Potion", 0.05)
            )
        // rock, paper or scissors, a different one each time it loses a third of its health
        .Init("Library Hand of the Helpless",
            new State(
                new TransformOnDeath(LibraryMaggot, 1, 6),
                new State("idle",
                    new CircleSpot(0.32, -180),
                    new PlayerWithinTransition(9, "pick")
                    ),
                new State("pick",
                    new FreshRandomTransition("LibraryHand", 3, null, "rock", "paper", "scissors")
                    ),
                HandShift("shift 1"),
                HandShift("shift 2"),
                HandForm("rock", 0,
                    new CircleSpot(0.54, -180),
                    new ThicketBomb(2.3, 185, 0xFF9A9A9A, 1600, new Cooldown(1610, 0), range: 11)
                    ),
                HandForm("paper", 1,
                    new State("paper pick",
                        new FreshRandomTransition("LibraryPaper", 0, null, "paper v", "paper sweep")
                        ),
                    new State("paper v",
                        new Prioritize(
                            new Follow(1.5, 12, 2, duration: 400, coolDown: 800),
                            new Wander(0.2)
                            ),
                        new Shoot(11, projectileIndex: 1, coolDown: 1210),
                        new Shoot(11, count: 2, shootAngle: 15, projectileIndex: 2, coolDown: 1210),
                        new Shoot(11, count: 2, shootAngle: 30, projectileIndex: 3, coolDown: 1210)
                        ),
                    new State("paper sweep",
                        new Prioritize(
                            new Follow(1.5, 12, 2, duration: 400, coolDown: 600),
                            new Wander(0.5)
                            ),
                        new LibraryAimSweep(0, 11, 400, -40, -20, 0, 20, 40, 20, 0, -20)
                        )
                    ),
                HandForm("scissors", 2,
                    new State("spray",
                        new Shoot(11, count: 2, shootAngle: 11, projectileIndex: 5, coolDown: 2600),
                        new Shoot(11, count: 2, shootAngle: 11, projectileIndex: 6, coolDown: 2600, coolDownOffset: 200),
                        new Shoot(11, count: 2, shootAngle: 11, projectileIndex: 7, coolDown: 2600, coolDownOffset: 400),
                        new Shoot(11, count: 2, shootAngle: 11, projectileIndex: 8, coolDown: 2600, coolDownOffset: 600),
                        new TimedTransition(1400, "lunge")
                        ),
                    new State("lunge",
                        new LibraryDash(10, 12, 1000, 10000, toSpot: true),
                        new TimedTransition(1200, "spray")
                        )
                    )
                ),
            new ItemLoot("Health Potion", 0.05)
            )
        // what the Deholder, the Lips and the Hand leave behind: they scatter, then crawl after you
        .Init(LibraryMaggot,
            new State(
                new State("scatter",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true, 400),
                    new Wander(1.0),
                    new TimedTransition(400, "crawl")
                    ),
                new State("crawl",
                    new Prioritize(
                        new Follow(0.1, 12, 0),
                        new Wander(0.12)
                        ),
                    new Shoot(12, coolDown: 200)
                    )
                )
            )
        // fades from sight once hurt
        .Init("Library Poltergeist",
            new State(
                new Prioritize(
                    new Follow(1.5, 10, 3),
                    new Wander(0.8)
                    ),
                new Shoot(8, predictive: 1, coolDown: new Cooldown(700, 100)),
                new State("seen",
                    new HpLessTransition(0.65, "fade")
                    ),
                new State("fade",
                    new Flash(0x000000, 0.2, 5),
                    new LibraryPuff(0.8),
                    new TimedTransition(200, "fade 1")
                    ),
                new State("fade 1",
                    new SetAltTexture(1),
                    new TimedTransition(200, "fade 2")
                    ),
                new State("fade 2",
                    new SetAltTexture(2),
                    new TimedTransition(200, "fade 3")
                    ),
                new State("fade 3",
                    new SetAltTexture(3),
                    new TimedTransition(200, "unseen")
                    ),
                new State("unseen",
                    new SetAltTexture(4)
                    )
                ),
            new ItemLoot("Health Potion", 0.05)
            )
        .Init("Library Soulless Scribe",
            new State(
                new Prioritize(
                    new Follow(1.1, 12, 6),
                    new Wander(0.3)
                    ),
                new Shoot(9, coolDown: 200)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("Library Soulless Scholar",
            new State(
                new Prioritize(
                    new StayBack(0.8, 8),
                    new Follow(0.8, 12, 9),
                    new Wander(0.5)
                    ),
                new Shoot(10, count: 2, shootAngle: 0, coolDown: 1010)
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("Library Soulless Student",
            new State(
                new Prioritize(
                    new Follow(1.5, 12, 1),
                    new Wander(0.5)
                    ),
                new Shoot(8, count: 2, shootAngle: 7, coolDown: new Cooldown(1200, 600))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        // heals the monsters round it; below half health it grows and sprays crosses of pages
        .Init("Library Bookwyrm",
            new State(
                new LibraryHeal(10, 200, new Cooldown(500, 100)),
                new State("fight",
                    new Prioritize(
                        new Follow(1.0, 10, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(8, count: 3, shootAngle: 8, coolDown: 3200),
                    new HpLessTransition(0.5, "rage")
                    ),
                new State("rage",
                    new ChangeSize(4, 100),
                    new Prioritize(
                        new StayBack(1.5, 12),
                        new Wander(0.5)
                        ),
                    new State("north-south",
                        new Flash(0xFF0000, 0.1, 50),
                        new Shoot(0, count: 5, shootAngle: 8, fixedAngle: 90, coolDown: 10000),
                        new Shoot(0, count: 5, shootAngle: 8, fixedAngle: 270, coolDown: 10000),
                        new TimedTransition(1820, "east-west")
                        ),
                    new State("east-west",
                        new Flash(0xFF0000, 0.1, 50),
                        new Shoot(0, count: 5, shootAngle: 8, fixedAngle: 0, coolDown: 10000),
                        new Shoot(0, count: 5, shootAngle: 8, fixedAngle: 180, coolDown: 10000),
                        new TimedTransition(1820, "north-south")
                        )
                    )
                ),
            LibraryTiers()
            )
        .Init("Library Headless Specter",
            new State(
                new State("idle",
                    new PlayerWithinTransition(11, "phase 1")
                    ),
                new State("phase 1",
                    new Prioritize(
                        new Follow(0.7, 12, 1),
                        new Wander(0.5)
                        ),
                    new HpLessTransition(0.5, "phase 2"),
                    new State("nova 1",
                        new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 315, coolDown: 10000),
                        new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 1, fixedAngle: 0, coolDown: 10000),
                        new TimedTransition(1820, "nova 2")
                        ),
                    new State("nova 2",
                        new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 1, fixedAngle: 315, coolDown: 10000),
                        new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 0, coolDown: 10000),
                        new TimedTransition(1820, "nova 1")
                        )
                    ),
                new State("phase 2",
                    new Prioritize(
                        new Follow(1.1, 12, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(0, count: 12, shootAngle: 30, projectileIndex: 2, fixedAngle: 75, coolDown: 1820)
                    )
                ),
            new ItemLoot("Health Potion", 0.2),
            new ItemLoot("Magic Potion", 0.2),
            new Threshold(0.01, new ItemLoot("Ronin's Wakizashi", 0.005))
            )
        // thrown by Avalon, and soon going off (LibraryFights.cs, BookBombFuse)
        .Init("Library Book Bomb",
            new State(
                new BookBombFuse()
                )
            )
        // turns round Avalon while she flies between her squares
        .Init("Library Avalon Candle Helper",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new ShootTurning(30, 3, 120, 0, startAngle: 20, turn: 50, coolDown: 200),
                new State("where",
                    new InLibraryTransition("library", "arena")
                    ),
                new State("library"),
                new State("arena",
                    new Decay(8000)
                    )
                )
            )
        .Init("Library Avalon the Archivist",
            new State(
                new ScaleHP2(20),
                new State("where",
                    new InLibraryTransition("library", "arena")
                    ),
                new State("library",
                    new AvalonFight(),
                    new LibraryDeath()
                    ),
                new State("arena",
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new State("Idle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(9, "Wake")
                        ),
                    new State("Wake",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt("Stay back! You have no business here!"),
                        new TimedTransition(2000, "Lecture")
                        ),
                    new State("Lecture",
                        new StayCloseToSpawn(0.4, 5),
                        new Wander(0.3),
                        new Shoot(12, count: 3, shootAngle: 20, projectileIndex: 2, coolDown: 1500),
                        new Shoot(12, count: 1, projectileIndex: 1, predictive: 0.3, coolDown: 2500),
                        new HpLessTransition(0.6, "Candles")
                        ),
                    new State("Candles",
                        new Taunt("Let the candles light your way... out!"),
                        new StayCloseToSpawn(0.4, 5),
                        new Wander(0.3),
                        new TossObject("Library Avalon Candle Helper", 5, coolDown: 3000),
                        new Shoot(10, count: 3, shootAngle: 30, projectileIndex: 3, coolDown: 1200),
                        new Shoot(0, count: 8, shootAngle: 45, projectileIndex: 4, fixedAngle: 0, coolDown: 3000),
                        new HpLessTransition(0.3, "Final Chapter")
                        ),
                    new State("Final Chapter",
                        new Taunt("Your story ends here!"),
                        new Flash(0x9933FF, 0.5, 6),
                        new Follow(0.3, 12, 3),
                        new TossObject("Library Avalon Candle Helper", 5, coolDown: 2500),
                        new Shoot(0, count: 16, shootAngle: 22.5, projectileIndex: 1, fixedAngle: 0, coolDown: 3500),
                        new Shoot(12, count: 5, shootAngle: 12, projectileIndex: 2, coolDown: 1000)
                        )
                    )
                ),
            new Threshold(0.01,
                new ItemLoot("Josh's Pet Generator", 0.015),
                new ItemLoot("Potion of Attack", 1),
                new ItemLoot("Potion of Wisdom", 0.5),
                new ItemLoot("Mark of the Archivist", 0.02),
                new ItemLoot("Scholar's Seal", 0.01),
                new ItemLoot("Quill of the Last Archivist", 0.005)
                )
            );

        // The Corruption Phantom, which rises from the Realm Eye once Avalon is dead and every
        // corrupted switch pressed (CursedLibraryWorld), and its wisps.
        private _ CursedLibraryCorruption = () => Behav()
        .Init("Library Corruption Phantom",
            new State(
                new ScaleHP2(20),
                new State("where",
                    new InLibraryTransition("library", "arena")
                    ),
                new State("library",
                    new PhantomFight(),
                    new LibraryDeath()
                    ),
                new State("arena",
                    new State("Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt("The corruption spreads..."),
                        new Flash(0x6600CC, 0.5, 4),
                        new TimedTransition(2000, "Haunt")
                        ),
                    new State("Haunt",
                        new Follow(0.5, 12, 3),
                        new Wander(0.3),
                        new Shoot(10, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1500),
                        new Shoot(10, count: 2, shootAngle: 30, projectileIndex: 1, coolDown: 2500),
                        new HpLessTransition(0.5, "Wisps")
                        ),
                    new State("Wisps",
                        new Taunt("Rise, my wisps!"),
                        new Spawn("Library Corruption Phantom Wisp Charger", 1, 1),
                        new Spawn("Library Corruption Phantom Wisp Stalker", 1, 1),
                        new Spawn("Library Corruption Phantom Wisp Watcher", 1, 1),
                        new Spawn("Library Corruption Phantom Wisp Ravager", 1, 1),
                        new StayCloseToSpawn(0.5, 6),
                        new Wander(0.3),
                        new Shoot(10, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1200),
                        new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 45, coolDown: 4000)
                        )
                    )
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Wisdom", 1),
                new ItemLoot("Skull of Corrupted Souls", 0.01)
                )
            )
        .Init("Library Corruption Phantom Wisp Charger",
            new State(
                new WispGuard(),
                new Prioritize(
                    new Charge(9.6, 10, coolDown: 2400),
                    new Follow(0.57, 10, 1)
                    ),
                new Shoot(10, projectileIndex: 0, coolDown: 1210),
                new Shoot(10, projectileIndex: 1, coolDown: 4800, coolDownOffset: 2400)
                )
            )
        .Init("Library Corruption Phantom Wisp Stalker",
            new State(
                new WispGuard(),
                new Follow(0.9, 10, 2),
                new Shoot(10, count: 5, shootAngle: 72, coolDown: 1008)
                )
            )
        .Init("Library Corruption Phantom Wisp Watcher",
            new State(
                new WispGuard(),
                new Prioritize(
                    new StayBack(0.42, 4),
                    new Follow(0.42, 10, 5)
                    ),
                new Shoot(10, count: 2, shootAngle: 9, coolDown: 807)
                )
            )
        .Init("Library Corruption Phantom Wisp Ravager",
            new State(
                new WispGuard(),
                new Follow(0.4, 10, 1),
                new ShootTurning(10, 1, 0, 0, startAngle: 0, turn: 90, coolDown: 605)
                )
            );
    }
}
