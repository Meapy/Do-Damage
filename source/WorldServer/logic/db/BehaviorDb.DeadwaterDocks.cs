using System.Linq;
using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Deadwater Docks as Exalted Sanctum remade them (AGPL-3.0, as this repository; its
    // BehaviorDb.DeadwaterDocks.cs): Jon Bilgewater fights on his ship and sinks it (DocksFights.cs,
    // DocksWorld), the crew fight as theirs do, the Calamity Crab walks the islands. Our loot.
    // Speeds are ours (theirs x: 1.11x + 0.148 for Follow, Wander, StayBack and the spawn keepers).
    partial class BehaviorDb
    {
        // Jon's shots, by projectile
        private const int JonCutlass = 0;
        private const int JonCannonball = 1;
        private const int JonCoinBronze = 2;
        private const int JonSpike = 3;
        private const int JonCoinSilver = 4;
        private const int JonSkull = 5;
        private const int JonCutlassSlow = 6;
        private const int JonCutlassMid = 7;
        private const int JonCutlassFast = 8;
        private const int JonCoinGold = 9;
        private const int JonSkullRed = 10;
        private const string Jon = "Jon Bilgewater the Pirate King";
        private static readonly string[] DocksOfficers = { "Deadwater Docks Admiral", "Deadwater Docks Captain", "Deadwater Docks Lieutenant" };

        // a two-second pause between his attacks: he flashes red and can't be hurt
        private static State JonSwitch(string name, string next) =>
            new State(name,
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(0xffff0000, 0.5, 4),
                new TimedTransition(2000, next));

        private static MobDrops[] DocksCrewLoot() => new MobDrops[]
        {
            new ItemLoot("Magic Potion", 0.1),
            new ItemLoot("Health Potion", 0.1)
        };

        private static MobDrops[] DocksBootyLoot(double colour) => new MobDrops[]
        {
            new Threshold(0.01,
                new ItemLoot("Potion of Speed", 0.6 * colour),
                new ItemLoot("Potion of Dexterity", 0.6 * colour),
                new ItemLoot("Pirate King's Cutlass", 0.005 * colour),
                new TierLoot(10, ItemType.Weapon, 0.1 * colour),
                new TierLoot(10, ItemType.Armor, 0.1 * colour),
                new TierLoot(4, ItemType.Ring, 0.1 * colour)
                )
        };

        // a booty chest: shut until the officers near it are dead, then it opens and can be broken
        private static State DocksBooty(bool pick) =>
            new State(new IStateChildren[] {
                pick ? new State("pick", new TimedRandomTransition(0, false, "sealed", "silver", "gold")) : null,
                pick ? new State("silver", new Transform("Bilgewater's Silver Booty")) : null,
                pick ? new State("gold", new Transform("Bilgewater's Gold Booty")) : null,
                new State("sealed",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new EntitiesNotExistsTransition(20, "opening", DocksOfficers)
                    ),
                new State("opening",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3080, "open")
                    ),
                new State("open")
                }.Where(c => c != null).ToArray());

        // Calamity (the big one, walking the islands) or Commotion: a red flash on waking, then turns
        // of spinning shots, a barrage and rings; staggered (stunned, armour broken) the first time
        // it's Exposed
        private static State DocksCrabFight(bool calamity) =>
            new State(
                new DocksSandOnDeath(),
                new State("idle",
                    calamity ? new DocksCrabPatrol(2.96) : new Wander(0.37),
                    new PlayerWithinTransition(10, "wake")
                    ),
                new State("wake",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffff0000, 0.333, 6),
                    new TimedTransition(2000, "spin")
                    ),
                new State("staggered",
                    new ConditionEffectBehavior(ConditionEffectIndex.Stunned),
                    new ConditionEffectBehavior(ConditionEffectIndex.Confused),
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    new Wander(0.37),
                    new TimedTransition(4000, "spin")
                    ),
                new State("fight", new IStateChildren[]
                    {
                        calamity ? new DocksCrabChase(5.9, 25, 3) : new Prioritize(new Follow(1.18, 25, 3), new Wander(0.59)),
                        calamity ? new DocksShipRefugeTransition(25, 1000, "idle") : null,
                        calamity ? new DocksFirstExposedTransition("staggered") : null,
                        new NoPlayerWithinTransition(25, "idle"),
                        new State("spin",
                            new Shoot(14, 5, 72, 9, fixedAngle: 0, rotateAngle: 12, coolDown: 400),
                            new Shoot(14, 5, 72, 8, fixedAngle: 36, rotateAngle: 12, coolDown: 400, coolDownOffset: 200),
                            new TimedTransition(7000, "barrage")
                            ),
                        new State("barrage",
                            new Shoot(14, 10, 36, 10, coolDown: 400),
                            new Shoot(14, 3, 18, 6, coolDown: 2000),
                            new Shoot(14, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1000),
                            new Shoot(14, 1, projectileIndex: 3, coolDown: 2000, coolDownOffset: 1000),
                            new Shoot(14, 1, projectileIndex: 4, coolDown: 2000, coolDownOffset: 1000),
                            new Shoot(14, 1, projectileIndex: 5, coolDown: 2000, coolDownOffset: 1000),
                            new TimedTransition(7000, "rings")
                            ),
                        new State("rings",
                            new Shoot(14, 4, 90, 11, coolDown: 400),
                            new Shoot(14, 6, 60, 12, coolDown: 500),
                            new TimedTransition(7000, "spin")
                            )
                    }.Where(c => c != null).ToArray())
                );

        private _ DeadwaterDocks = () => Behav()
        .Init(Jon,
            new State(
                new ScaleHP2(20),
                new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                new State("waiting",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(12, "greet")
                    ),
                new State("greet",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Avast! Are ye here to ruin me trades, or to loot me ship all by yerself?"),
                    new TimedTransition(3000, "phase 1")
                    ),
                new State("phase 1",
                    new Taunt(true, "It's down to the drink with ye either way! Har har harrr!"),
                    new HpLessTransition(0.8, "phase 2"),
                    new State("pick 1", new TimedRandomTransition(0, false, "1A", "1B")),
                    new State("1A",
                        new StayBack(0.59, 8),
                        new Shoot(14, 6, 25, JonCannonball, coolDown: 1600),
                        new Shoot(14, 7, 25, JonCannonball, coolDown: 1600, coolDownOffset: 800),
                        new TimedTransition(6000, "switch 1B")
                        ),
                    JonSwitch("switch 1B", "1B"),
                    new State("1B",
                        new DocksCircle(3.5, 6),
                        new Shoot(14, 4, 90, JonCoinBronze, coolDown: 600),
                        new Shoot(14, 1, projectileIndex: JonCutlass, coolDown: 200),
                        new TimedTransition(6000, "switch 1A")
                        ),
                    JonSwitch("switch 1A", "1A")
                    ),
                new State("phase 2",
                    new Taunt(true, "Arrrrrghhh, ye won't last in the crossing firepower of two men-o-war!"),
                    new Order(30, "Docks Bilgewater Cannon", "fire"),
                    new DocksSealExit(),
                    new DocksShipBreak(14, 0),
                    new ReturnToSpawn(0.81),
                    new HpLessTransition(0.6, "phase 3"),
                    new State("pick 2", new TimedRandomTransition(0, false, "2A", "2B")),
                    new State("2A",
                        new Shoot(14, 16, 22.5, JonCoinSilver, coolDown: 3030),
                        new Shoot(14, 3, 15, JonSkull, coolDown: 810),
                        new TimedTransition(6000, "switch 2B")
                        ),
                    JonSwitch("switch 2B", "2B"),
                    new State("2B",
                        new Shoot(14, 10, 36, JonSpike, fixedAngle: 0, rotateAngle: 18, coolDown: 600),
                        new TimedTransition(6000, "switch 2A")
                        ),
                    JonSwitch("switch 2A", "2A")
                    ),
                new State("phase 3",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Ahoy, Bartholomew! Treat this bilge rat like yer mates in the gibbet cages!"),
                    new Order(30, "Docks Bilgewater Cannon", "mix"),
                    new DocksReleaseParrots(3250, 2),
                    new DocksShipBreak(32, 40),
                    new ReturnToSpawn(0.81),
                    new State("3 wait", new TimedTransition(4000, "3A")),
                    new State("3A",
                        new Shoot(20, 1, projectileIndex: JonCannonball, coolDown: 400),
                        new EntityNotExistsTransition("Deadwater Docks Bartholomew", 40, "phase 4"),
                        new TimedTransition(5000, "3B")
                        ),
                    new State("3B",
                        new Shoot(12, 5, 20, JonCutlassSlow, coolDown: 3030),
                        new Shoot(12, 5, 20, JonCutlassMid, coolDown: 3030),
                        new Shoot(12, 5, 20, JonCutlassFast, coolDown: 3030),
                        new EntityNotExistsTransition("Deadwater Docks Bartholomew", 40, "phase 4"),
                        new TimedTransition(5000, "3A")
                        )
                    ),
                new State("phase 4",
                    new Taunt(true, "Scurvy dog! Look what ye did to me ship! Yer blasted pieces will be shark bait!"),
                    new DocksShipBreak(54, 47),
                    new HpLessTransition(1 / 3.0, "phase 5"),
                    new State("pick 4", new TimedRandomTransition(0, false, "4A", "4B", "4C")),
                    new State("4A",
                        new DocksCircle(3.5, 6),
                        new Shoot(20, 1, projectileIndex: JonCannonball, coolDown: 410),
                        new Shoot(14, 6, 25, JonCannonball, coolDown: 1210),
                        new TimedTransition(6000, "switch 4")
                        ),
                    new State("4B",
                        new ReturnToSpawn(0.81),
                        new Shoot(14, 16, 22.5, JonCoinGold, coolDown: 3010),
                        new Shoot(20, 1, projectileIndex: JonCutlass, coolDown: 400),
                        new TimedTransition(6000, "switch 4")
                        ),
                    new State("4C",
                        new Wander(0.7),
                        new StayCloseToSpawn(0.7, 8),
                        new Shoot(14, 5, 12, JonSkull, coolDown: 400),
                        new TimedTransition(6000, "switch 4")
                        ),
                    JonSwitch("switch 4", "pick 4")
                    ),
                new State("phase 5",
                    new Taunt(true, "Ye won't get away with this! Deadwater will hound ye across the seas for the rest of yer days, savvy?"),
                    new DocksShipBreak(0, -1),
                    new State("5 open",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "pick 5")
                        ),
                    new State("pick 5", new TimedRandomTransition(0, false, "switch 5A", "switch 5A", "switch 5A", "switch 5A", "special")),
                    JonSwitch("switch 5A", "5A"),
                    new State("5A",
                        new StayBack(0.59, 8),
                        new State("5A cannonballs",
                            new Shoot(14, 6, 30, JonCannonball, coolDown: 800),
                            new TimedTransition(2000, "5A spikes")
                            ),
                        new State("5A spikes",
                            new Shoot(14, 3, 30, JonSpike, coolDown: 810),
                            new TimedTransition(2000, "5A skulls")
                            ),
                        new State("5A skulls",
                            new Shoot(14, 4, 30, JonSkull, coolDown: 10000),
                            new TimedTransition(400, "switch 5")
                            )
                        ),
                    new State("special",
                        new Taunt(true, "Shiver me timbers! No landlubber will best the Pirate King!",
                            "Dreadstump was a DreadCHUMP! Yer no match for a real Pirate King!"),
                        new State("special start",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(5000, "special ring")
                            ),
                        new State("special ring",
                            new DocksCircle(5.2, 7),
                            new State("ring pick", new TimedRandomTransition(0, false, "ring cannonballs", "ring spikes", "ring skulls")),
                            new State("ring cannonballs",
                                new Shoot(14, 8, 45, JonCannonball, coolDown: 400),
                                new TimedTransition(800, "ring pick")
                                ),
                            new State("ring spikes",
                                new Shoot(14, 8, 45, JonSpike, coolDown: 400),
                                new TimedTransition(800, "ring pick")
                                ),
                            new State("ring skulls",
                                new Shoot(14, 8, 45, JonSkullRed, coolDown: 400),
                                new TimedTransition(800, "ring pick")
                                ),
                            new TimedTransition(8000, "special rest")
                            ),
                        new State("special rest",
                            new ConditionEffectBehavior(ConditionEffectIndex.Confused),
                            new Wander(0.37),
                            new TimedTransition(4000, "switch 5")
                            )
                        ),
                    JonSwitch("switch 5", "pick 5")
                    )
                ),
            new Threshold(0.01,
                new ItemLoot("Pirate King's Cutlass", 0.006),
                new ItemLoot("Deadwater Docks Key", 0.01, 0, 0.03)
                ),
            new Threshold(.005,
                LootTemplates.StrongerDrop()
                ),
            new Threshold(.005,
                new ItemLoot("Dallas's Pet Generator", 0.015),
                new ItemLoot("Potion of Mana", 0.5),
                new ItemLoot("Potion of Life", 0.5),
                new ItemLoot("Potion of Dexterity", 0.25),
                new ItemLoot("Potion of Speed", 0.25)
                )
            )
        .Init("Docks Bilgewater Cannon",
            new State(
                new EntityNotExistsTransition(Jon, 40, "quiet"),
                new State("quiet"),
                new State("fire", new DocksCannon(1600, -1, 40, 0)),
                new State("mix", new DocksCannon(1600, -1, 40, 0, 2, 3, 4))
                )
            )
        .Init("Docks Cannon",
            new State(new DocksCannon(800, -1, 35))
            )
        .Init("Deadwater Docks Bartholomew",
            new State(
                new Prioritize(
                    new Follow(1.0, 20, 2),
                    new Wander(0.48)
                    ),
                new Shoot(10, 4, 25, coolDown: 800)
                ),
            new ItemLoot("Potion of Dexterity", 0.1),
            new ItemLoot("Potion of Speed", 0.1)
            )
        .Init("Deadwater Docks Parrot",
            new State(
                new Prioritize(
                    new Orbit(4.07, 2.5, 20, "Deadwater Docks Bartholomew"),
                    new Follow(0.81, 20, 2),
                    new Wander(0.48)
                    ),
                new Shoot(10, coolDown: 1000)
                )
            )
        .Init("Parrot Cage",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible)
                )
            )
        .Init("Deadwater Docks Calamity Crab",
            DocksCrabFight(true),
            new Threshold(0.01,
                new ItemLoot("Potion of Dexterity", 0.3),
                new ItemLoot("Potion of Speed", 0.3),
                new ItemLoot("Potion of Life", 0.1),
                new ItemLoot("Pirate King's Cutlass", 0.005),
                new TierLoot(11, ItemType.Weapon, 0.05),
                new TierLoot(11, ItemType.Armor, 0.05)
                )
            )
        .Init("Deadwater Docks Commotion Crab",
            DocksCrabFight(false),
            new ItemLoot("Potion of Dexterity", 0.1),
            new ItemLoot("Potion of Speed", 0.1)
            )
        .Init("Bilgewater's Booty", DocksBooty(true), DocksBootyLoot(0.5))
        .Init("Bilgewater's Silver Booty", DocksBooty(false), DocksBootyLoot(0.75))
        .Init("Bilgewater's Gold Booty", DocksBooty(false), DocksBootyLoot(1))
        .Init("Deadwater Docks Brawler",
            new State(
                new Prioritize(new Follow(0.56, 10, 1), new Wander(0.43)),
                new Shoot(6, coolDown: 600)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Sailor",
            new State(
                new Prioritize(new Follow(0.57, 10, 2), new Wander(0.43)),
                new Shoot(8, coolDown: 600)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Doctor",
            new State(
                new Prioritize(new StayBack(0.40, 6), new Wander(0.37)),
                new Shoot(12, coolDown: 600),
                new HealGroup(8, "Deadwater Docks Pirates", coolDown: 5000)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Navigator",
            new State(
                new Prioritize(new Follow(1.26, 10, 2), new Wander(0.59)),
                new Shoot(8, 6, 60, coolDown: 1600)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Boatswain",
            new State(
                new Prioritize(new Follow(0.65, 10, 4), new Wander(0.48)),
                new Shoot(11, 3, 120, 0, fixedAngle: 0, rotateAngle: 15, coolDown: 600)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Helmsman",
            new State(
                new Prioritize(new Follow(0.50, 12, 5), new Wander(0.43)),
                new Shoot(13, coolDown: 1400),
                new Grenade(3.5, 120, range: 7, coolDown: 1420, effect: ConditionEffectIndex.Slowed, effectDuration: 3000, color: 0xff449cff)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Swashbuckler",
            new State(
                new Prioritize(new StayBack(0.20, 6), new Wander(0.20)),
                new State("bursts",
                    new Shoot(11, 4, 45, coolDown: 200),
                    new TimedTransition(600, "rings")
                    ),
                new State("rings",
                    new Shoot(11, 8, 45, coolDown: 800),
                    new TimedTransition(2400, "bursts")
                    )
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Sharpshooter",
            new State(
                new Prioritize(new StayBack(1.0, 6), new Wander(0.48)),
                new Shoot(15, coolDown: 1400)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Cook",
            new State(
                new Prioritize(new Follow(0.43, 12, 4), new Wander(0.37)),
                new Shoot(12, coolDown: 1200)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Buccaneer",
            new State(
                new Charge(6.0, 10, coolDown: 3000),
                new Shoot(10, 4, 90, coolDown: 1000)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Cutthroat",
            new State(
                new Prioritize(new Follow(0.28, 10, 5), new Wander(0.26)),
                new Shoot(14, 1, projectileIndex: 0, coolDown: 800),
                new Shoot(14, 1, projectileIndex: 1, coolDown: 800)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Raider",
            new State(
                new Prioritize(new Follow(0.48, 14, 7), new Wander(0.43)),
                new Shoot(14, coolDown: 200)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Shipwright",
            new State(
                new Prioritize(new StayBack(0.40, 6), new Wander(0.43)),
                new Shoot(14, coolDown: 400),
                new Shoot(14, 1, projectileIndex: 1, coolDown: 1000)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Veteran",
            new State(
                new Prioritize(new Follow(0.56, 10, 2), new Wander(0.43)),
                new Shoot(9, coolDown: 400)
                ),
            new TierLoot(10, ItemType.Weapon, 0.05),
            new ItemLoot("Magic Potion", 0.1),
            new ItemLoot("Health Potion", 0.1)
            )
        .Init("Deadwater Docks Watchman",
            new State(
                new Wander(0.16),
                new Shoot(14, 3, 8, coolDown: 1000)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Commander",
            new State(
                new Prioritize(new StayBack(0.56, 5), new Wander(0.43)),
                new Shoot(8, 5, 15, coolDown: 2000)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Cannoneer",
            new State(
                new Shoot(20, 1, projectileIndex: 0, coolDown: 1200),
                new Shoot(20, 1, projectileIndex: 1, coolDown: 1200, coolDownOffset: 600)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Captain",
            new State(
                new Prioritize(new Follow(0.40, 12, 3), new Wander(0.43)),
                new Shoot(15, 1, projectileIndex: 1, coolDown: 400),
                new Shoot(15, 1, projectileIndex: 0, coolDown: 200)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Lieutenant",
            new State(
                new Prioritize(new Follow(1.56, 12, 2), new Wander(0.59)),
                new Shoot(12, 3, 20, coolDown: 800),
                new DocksPulse(3, 120, 1630)
                ),
            DocksCrewLoot()
            )
        .Init("Deadwater Docks Admiral",
            new State(
                new Prioritize(new Follow(0.57, 12, 2), new Wander(0.43)),
                new State("wide",
                    new Shoot(11, 5, 30, 3, coolDown: 400),
                    new TimedTransition(4000, "rows")
                    ),
                new State("rows",
                    new Shoot(12, 3, 15, 0, coolDown: 1000),
                    new Shoot(12, 3, 15, 1, coolDown: 1000),
                    new Shoot(12, 3, 15, 2, coolDown: 1000),
                    new TimedTransition(4000, "wide")
                    )
                ),
            DocksCrewLoot()
            );

        private _ DeadwaterDocksMacaw = () => Behav()
        .Init("Deadwater Docks Macaw",
            new State(
                new Prioritize(
                    new Orbit(5.46, 4, 30, Jon),
                    new Wander(0.48)
                    ),
                new Shoot(10, coolDown: 1500)
                )
            );
    }
}
