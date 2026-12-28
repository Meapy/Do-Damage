using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // Realm 2's monsters (tools/build_realm2.py draws them and writes their XML; the projectile
    // indices here are its MOBS lists). For each event land, two to four monsters as strong as the
    // gods, a few small ones that only come with them (Cubelets, Eye Swarmers, Scarabs, Worker
    // Bees...; they give experience as any monster does, though Spawn's don't by default), and two quests: the monsters drop as the gods do, the quests better, with one of
    // the easier dungeons of their land's kind now and then (its event drops the harder one).
    partial class BehaviorDb
    {
        // keeps to its patch, comes for players near it, otherwise wanders
        private static Prioritize R2Walk(double speed = 0.8, double acquire = 9, double range = 3) =>
            new Prioritize(new StayCloseToSpawn(speed, 16), new Follow(speed, acquire, range), new Wander(speed * 0.5));

        // keeps its distance from players, shooting from there
        private static Prioritize R2Keep(double speed, double distance) =>
            new Prioritize(new StayCloseToSpawn(speed, 16), new StayBack(speed, distance), new Follow(speed, 11, distance + 1), new Wander(speed * 0.4));

        // extra: what else it drops, such as its pet
        private static MobDrops[] R2Mob(string potion, params MobDrops[] extra) => new MobDrops[]
        {
            new Threshold(0.01, LootTemplates.MountainDrop()),
            new Threshold(0.01, new ItemLoot(potion, 0.025)),
        }.Concat(extra).ToArray();

        private static MobDrops[] R2Quest(string potionA, string potionB, params MobDrops[] extra) => new MobDrops[]
        {
            new Threshold(0.025,
                new TierLoot(10, ItemType.Weapon, 0.08), new TierLoot(11, ItemType.Weapon, 0.04),
                new TierLoot(11, ItemType.Armor, 0.08), new TierLoot(12, ItemType.Armor, 0.04),
                new TierLoot(4, ItemType.Ability, 0.08), new TierLoot(5, ItemType.Ability, 0.04),
                new TierLoot(4, ItemType.Ring, 0.08), new TierLoot(5, ItemType.Ring, 0.04)),
            new Threshold(0.025,
                new ItemLoot(potionA, 0.15), new ItemLoot(potionB, 0.15),
                new ItemLoot("Potion of Life", 0.01), new ItemLoot("Potion of Mana", 0.01)),
        }.Concat(extra).ToArray();

        // a little monster's quip now and then, over its head only (not in chat), to whoever is near
        private static Taunt R2Quip(params string[] lines) => new Taunt(0.2, new Cooldown(10000, 5000), lines) { Chat = false };

        private _ Realm2 = () => Behav()
        // ---------------------------------------------------------------- the Cubic Expanse
        .Init("R2 Cubelet",
            new State(
                R2Quip("WE LOVE ICE CUBE!", "Today was a good day!", "It's hip to be square!", "I'm not a box, I'm a lifestyle.", "Cube life!"),
                new Prioritize(new StayCloseToSpawn(1.2, 16), new Swirl(1.2, 3, 9), new Wander(0.6)),
                new Shoot(8, 3, shootAngle: 15, coolDown: 900)
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Prism Sentinel",
            new State(
                new Prioritize(new StayCloseToSpawn(0.4, 12), new Wander(0.3)),
                new Shoot(10, 8, projectileIndex: 0, fixedAngle: 0, rotateAngle: 11, coolDown: 1200),
                new Shoot(9, projectileIndex: 1, predictive: 0.6, coolDown: 1800)
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Shard Walker",
            new State(
                new State("Close",
                    R2Walk(1.0),
                    new Shoot(8, 3, shootAngle: 12, coolDown: 1000),
                    new TimedTransition(3500, "Rush")
                    ),
                new State("Rush",
                    new Charge(2.2, 9, coolDown: 400),
                    new Shoot(6, 5, shootAngle: 20, coolDown: 600),
                    new TimedTransition(1500, "Close")
                    )
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Cube Overseer",
            new State(
                // its marks fall on a square's corners
                new BombPattern(4, new[] { 4.2 }, 1.3, 85, 0xFF8D4FE0, new Cooldown(3600, 600), startAngle: 45, turn: 45, delayMs: 1100, coolDownOffset: 1500),
                R2Keep(0.6, 6),
                new Shoot(11, 4, shootAngle: 90, fixedAngle: 45, rotateAngle: 15, coolDown: 1100),
                new Shoot(11, predictive: 0.5, coolDown: 1500),
                new Spawn("R2 Cubelet", maxChildren: 3, initialSpawn: 0, coolDown: 7000, givesNoXp: false)
                ),
            R2Mob("Potion of Wisdom"))
        // ---------------------------------------------------------------- the Watching Dark
        .Init("R2 Floating Eye",
            new State(
                new Prioritize(new StayCloseToSpawn(0.6, 16), new Orbit(0.6, 5, 10), new Wander(0.4)),
                new Shoot(10, 2, shootAngle: 10, predictive: 0.4, coolDown: 900)
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Eye Swarmer",
            new State(
                R2Quip("I've got my eye on you!", "Don't blink!", "Eye eye, captain!", "Look at me when I'm swarming you!"),
                new Prioritize(new StayCloseToSpawn(1.4, 16), new Swirl(1.4, 2.5, 9), new Wander(0.8)),
                new Shoot(7, coolDown: 500)
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Gazer",
            new State(
                // where it stares goes dark
                new BombPattern(1, new[] { 0.0 }, 1.8, 70, 0xFFB030E0, new Cooldown(4200, 800), delayMs: 1100, effect: ConditionEffectIndex.Darkness, effectMs: 2500, coolDownOffset: 1500, aimed: true),
                R2Walk(0.6, 10, 6),
                new Shoot(12, 5, shootAngle: 72, projectileIndex: 0, predictive: 0.5, coolDown: 900),
                new Shoot(10, projectileIndex: 1, predictive: 1, coolDown: 3000),
                new Reproduce("R2 Eye Swarmer", densityMax: 3, densityRadius: 6, coolDown: 5000)
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Watcher Stalk",
            new State(
                new Shoot(11, projectileIndex: 0, predictive: 0.8, coolDown: 650),
                new Shoot(9, 3, shootAngle: 25, projectileIndex: 1, coolDown: 2600)
                ),
            R2Mob("Potion of Attack"))
        // ---------------------------------------------------------------- the Lost Lands
        .Init("R2 Lost Sentry",
            new State(
                new State("March",
                    R2Walk(0.9, 10, 1.5),
                    new Shoot(3, 2, shootAngle: 20, projectileIndex: 0, coolDown: 500),
                    new Shoot(9, 3, shootAngle: 15, projectileIndex: 1, coolDown: 1400),
                    new TimedTransition(4000, "Lunge")
                    ),
                new State("Lunge",
                    new Charge(2.5, 9, coolDown: 600),
                    new Shoot(4, 3, shootAngle: 25, projectileIndex: 0, coolDown: 400),
                    new TimedTransition(1200, "March")
                    )
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Forsaken Archer",
            new State(
                R2Keep(0.8, 7),
                new Shoot(13, projectileIndex: 0, predictive: 0.9, coolDown: 800),
                new Shoot(13, 3, shootAngle: 12, projectileIndex: 0, coolDown: 2400, coolDownOffset: 1200)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Wailing Wraith",
            new State(
                new Prioritize(new StayCloseToSpawn(0.8, 16), new Orbit(0.9, 4, 10), new Wander(0.5)),
                new Shoot(9, 4, shootAngle: 90, rotateAngle: 20, coolDown: 700)
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Ruin Golem",
            new State(
                // every so often it stamps, and the flagstones jump round it
                new BombPattern(6, new[] { 3.2 }, 1.3, 90, 0xFF5AD0D8, new Cooldown(4600, 800), turn: 30, delayMs: 1100, coolDownOffset: 2000),
                R2Walk(0.4, 9, 2),
                new Shoot(10, 6, shootAngle: 60, coolDown: 1800),
                new Shoot(10, 2, shootAngle: 10, predictive: 0.4, coolDown: 1200)
                ),
            R2Mob("Potion of Defense"))
        // ---------------------------------------------------------------- the Tidepools
        .Init("R2 Hermit Brute",
            new State(
                R2Walk(0.5, 9, 2),
                new Shoot(10, 3, shootAngle: 18, predictive: 0.3, coolDown: 1100),
                new Shoot(10, 6, shootAngle: 60, coolDown: 2400)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Tide Snapper",
            new State(
                new State("Scuttle",
                    new Prioritize(new StayCloseToSpawn(1.0, 16), new Follow(1.1, 9, 4), new Wander(0.7)),
                    new Shoot(9, 2, shootAngle: 30, coolDown: 1200),
                    new TimedTransition(3000, "Snap")
                    ),
                new State("Snap",
                    new Charge(2.6, 8, coolDown: 500),
                    new Shoot(6, 4, shootAngle: 90, coolDown: 500),
                    new TimedTransition(1000, "Scuttle")
                    )
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Barnacle Turret",
            new State(
                new Shoot(10, 6, shootAngle: 60, rotateAngle: 15, coolDown: 900),
                new Shoot(10, predictive: 0.6, coolDown: 1300)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Kelp Lurker",
            new State(
                // its weed takes hold of the ground round it
                new BombPattern(5, new[] { 2.6 }, 1.3, 70, 0xFF38B878, new Cooldown(4200, 800), turn: 36, delayMs: 1100, effect: ConditionEffectIndex.Slowed, effectMs: 1500, coolDownOffset: 1500),
                R2Keep(0.6, 5),
                new Shoot(11, 3, shootAngle: 35, predictive: 0.3, coolDown: 1500)
                ),
            R2Mob("Potion of Vitality"))
        // ---------------------------------------------------------------- the Wreck Coast
        .Init("R2 Drowned Buccaneer",
            new State(
                R2Walk(0.9, 10, 1.5),
                new Shoot(3, 2, shootAngle: 15, projectileIndex: 0, coolDown: 450),
                new Shoot(9, projectileIndex: 1, predictive: 0.5, coolDown: 1500)
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Spectral Gull",
            new State(
                R2Quip("MINE! MINE! MINE!", "Arrr... I mean, CAW!", "Got any chips?", "Seen my body anywhere?"),
                new Prioritize(new StayCloseToSpawn(1.4, 16), new Buzz(1.6, 1.5, 300), new Follow(1.4, 10, 2), new Wander(1)),
                new Shoot(7, 3, shootAngle: 20, coolDown: 800)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Bone Gunner",
            new State(
                // a powder keg, thrown over arm
                new Grenade(1.8, 90, 9, coolDown: new Cooldown(3800, 800), color: 0xFFFF9030, coolDownOffset: 1200),
                R2Keep(0.6, 7),
                new Shoot(12, predictive: 0.8, coolDown: 1400),
                new Grenade(2.5, 110, 8, coolDown: 3000, color: 0x3a3a3a)
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Wreck Wraith",
            new State(
                new Prioritize(new StayCloseToSpawn(0.8, 16), new Orbit(0.8, 5, 10), new Wander(0.5)),
                new Shoot(10, 3, shootAngle: 120, rotateAngle: 17, coolDown: 600)
                ),
            R2Mob("Potion of Speed"))
        // a little ghost ship in the coast's shallows (RealmManager puts them on its water): drifts
        // about its patch, a cannon at whoever comes near and now and then a broadside both ways
        .Init("R2 Phantom Sloop",
            new State(
                R2Quip("All hands... no hands!", "Batten down the... wait, where's my hull?", "Yo ho, yo ho, a ghost's life for me!"),
                new Prioritize(new StayCloseToSpawn(0.4, 4), new Wander(0.3)),
                new Shoot(11, 2, shootAngle: 10, projectileIndex: 0, predictive: 0.4, coolDown: 1600),
                new Shoot(9, 3, shootAngle: 12, projectileIndex: 1, fixedAngle: 90, coolDown: 3200, coolDownOffset: 800),
                new Shoot(9, 3, shootAngle: 12, projectileIndex: 1, fixedAngle: 270, coolDown: 3200, coolDownOffset: 800)
                ),
            R2Mob("Potion of Dexterity"))
        // ---------------------------------------------------------------- the Sunken Tombs
        .Init("R2 Scarab",
            new State(
                R2Quip("Rolling, rolling, rolling...", "I'm a scarab, not a scare-ab!", "Dung it again!", "Have you seen my ball?"),
                new Prioritize(new StayCloseToSpawn(1.3, 16), new Swirl(1.3, 2, 9), new Wander(0.8)),
                new Shoot(7, 2, shootAngle: 30, coolDown: 600)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Tomb Mummy",
            new State(
                R2Walk(0.5, 9, 2),
                new Shoot(10, 3, shootAngle: 20, coolDown: 1200),
                new Shoot(10, predictive: 0.5, coolDown: 2000)
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Jackal Guard",
            new State(
                new State("Watch",
                    R2Walk(0.9, 10, 4),
                    new Shoot(12, 2, shootAngle: 8, predictive: 0.8, coolDown: 900),
                    new TimedTransition(3500, "Pounce")
                    ),
                new State("Pounce",
                    new Charge(2.4, 10, coolDown: 500),
                    new Shoot(6, 3, shootAngle: 20, coolDown: 400),
                    new TimedTransition(1200, "Watch")
                    )
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Sun Obelisk",
            new State(
                // a sundial's hand of marks goes round it
                new BombPattern(2, new[] { 2.0, 3.8, 5.6 }, 1.1, 85, 0xFFF8B030, 1600, turn: 25, delayMs: 1200),
                new Shoot(11, 4, shootAngle: 90, fixedAngle: 0, rotateAngle: 10, coolDown: 400)
                ),
            R2Mob("Potion of Vitality"))
        // ---------------------------------------------------------------- the Bonefields
        .Init("R2 Bone Flayer",
            new State(
                R2Walk(0.9, 10, 2),
                new Shoot(8, 3, shootAngle: 15, coolDown: 800)
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Skull Wisp",
            new State(
                R2Quip("I've got a bone to pick with you!", "No body loves me...", "Skull-duggery!", "I'm dead serious!"),
                new Prioritize(new StayCloseToSpawn(1.1, 16), new Orbit(1.1, 3.5, 10), new Wander(0.6)),
                new Shoot(10, predictive: 0.5, coolDown: 700)
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Blood Imp",
            new State(
                new Prioritize(new StayCloseToSpawn(1.2, 16), new Buzz(1.4, 1.2, 500), new Follow(1.2, 9, 2), new Wander(0.8)),
                new Shoot(8, 2, shootAngle: 20, coolDown: 600)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Shrine Cultist",
            new State(
                // mends the flayers it prays for
                new HealEntity(7, "R2 Bone Flayer", 60, 2000),
                R2Keep(0.6, 6),
                new Shoot(11, 3, shootAngle: 25, predictive: 0.3, coolDown: 1300),
                new Grenade(2, 90, 7, coolDown: 3200, color: 0xE06010),
                new HealGroup(8, "Realm 2 skull", coolDown: 4000, healAmount: 300)
                ),
            R2Mob("Potion of Attack"))
        // ---------------------------------------------------------------- the Jade Garden
        .Init("R2 Komainu",
            new State(
                new State("Guard",
                    new Prioritize(new StayCloseToSpawn(0.6, 10), new Follow(0.7, 8, 3), new Wander(0.3)),
                    new Shoot(9, 3, shootAngle: 20, coolDown: 1100),
                    new TimedTransition(4000, "Leap")
                    ),
                new State("Leap",
                    new Charge(2.4, 9, coolDown: 600),
                    new Shoot(6, 6, shootAngle: 60, coolDown: 600),
                    new TimedTransition(1200, "Guard")
                    )
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Oni Mask",
            new State(
                new Prioritize(new StayCloseToSpawn(0.8, 16), new Orbit(0.8, 4.5, 10), new Wander(0.5)),
                new Shoot(10, 5, shootAngle: 14, predictive: 0.2, coolDown: 1400)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Kitsune Spirit",
            new State(
                // a fox is never quite where it was
                new ThiefBlink(new Cooldown(5000, 1500), 3, 6, 14, 9),
                R2Keep(1.0, 6),
                new Shoot(11, 3, shootAngle: 40, projectileIndex: 0, rotateAngle: 20, coolDown: 700),
                new Shoot(11, projectileIndex: 1, predictive: 0.7, coolDown: 1200)
                ),
            R2Mob("Potion of Speed", new ItemLoot("Kitsune Spirit Generator", 0.00125)))
        .Init("R2 Lantern Wisp",
            new State(
                R2Quip("Lighten up!", "Feeling lit!", "Don't blow me out!", "I'm a bright little spirit!"),
                new Prioritize(new StayCloseToSpawn(0.7, 16), new Follow(0.7, 9, 4), new Wander(0.5)),
                new Shoot(9, 6, shootAngle: 60, rotateAngle: 10, coolDown: 1000)
                ),
            R2Mob("Potion of Wisdom", new ItemLoot("Lantern Wisp Generator", 0.00125)))
        // ---------------------------------------------------------------- the Dragon's Roost
        .Init("R2 Drakeling",
            new State(
                new Prioritize(new StayCloseToSpawn(1.0, 16), new Orbit(1.0, 4, 10), new Wander(0.6)),
                new Shoot(10, 2, shootAngle: 12, predictive: 0.5, coolDown: 800)
                ),
            R2Mob("Potion of Attack"))
        // a kobold who hoards for the dragons (the id is the caldera's salamander it was)
        .Init("R2 Magma Salamander",
            new State(
                R2Quip("MINE! All shiny is MINE!", "Big wyrm says no touching!", "You no take gold!", "Kobold count coins. One, two... many!"),
                R2Walk(0.8, 9, 3),
                new Shoot(10, 3, shootAngle: 15, coolDown: 1000),
                new Grenade(2, 100, 7, coolDown: 3500, color: 0xFF7010)
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Ember Wyrm",
            new State(
                new Prioritize(new StayCloseToSpawn(0.9, 16), new Orbit(0.9, 6, 11), new Wander(0.6)),
                new Shoot(12, 3, shootAngle: 25, predictive: 0.3, coolDown: 1200)
                ),
            R2Mob("Potion of Attack", new ItemLoot("Ember Wyrmling Generator", 0.00125)))
        // a mimic among the gold (the id is the caldera's golem it was): a chest until someone
        // comes close, then it snaps awake and gives chase
        .Init("R2 Obsidian Golem",
            new State(
                // cracks run out from its feet
                new BombPattern(4, new[] { 2.0, 3.6, 5.2 }, 1.1, 90, 0xFFFF6010, new Cooldown(4800, 800), turn: 45, delayMs: 1200, coolDownOffset: 2000),
                new State("Lurk",
                    new PlayerWithinTransition(4, "Snap")
                    ),
                new State("Snap",
                    new Taunt(0.5, "SURPRISE!", "Not a chest. NOT A CHEST!", "Finders keepers? No: finders EATEN!") { Chat = false },
                    R2Walk(0.6, 12, 1.5),
                    new Shoot(10, 8, shootAngle: 45, coolDown: 2000),
                    new Shoot(10, predictive: 0.6, coolDown: 1400)
                    )
                ),
            R2Mob("Potion of Defense"))
        // ---------------------------------------------------------------- the Forgotten Kingdom
        .Init("R2 Shattered Knight",
            new State(
                R2Walk(0.8, 10, 1.5),
                new Shoot(5, 3, shootAngle: 25, projectileIndex: 0, coolDown: 900),
                new Shoot(3, projectileIndex: 1, coolDown: 400)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Forgotten Mage",
            new State(
                R2Keep(0.7, 7),
                new Shoot(12, 2, shootAngle: 10, projectileIndex: 0, predictive: 0.6, coolDown: 900),
                new Shoot(10, 6, shootAngle: 60, projectileIndex: 1, coolDown: 2200)
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Stone Gargoyle",
            new State(
                // it comes down hard
                new Starfall(Starfall.Area.Host, 9, 2.4, 95, new Cooldown(4800, 800), color: 0xFF7090B8, fillMs: 1200, coolDownOffset: 2000),
                new State("Perch",
                    new Prioritize(new StayCloseToSpawn(0.5, 10), new Wander(0.2)),
                    new Shoot(10, 2, shootAngle: 15, coolDown: 1200),
                    new PlayerWithinTransition(6, "Dive")
                    ),
                new State("Dive",
                    new Charge(2.6, 10, coolDown: 700),
                    new Shoot(8, 4, shootAngle: 90, rotateAngle: 45, coolDown: 500),
                    new TimedTransition(3000, "Perch")
                    )
                ),
            R2Mob("Potion of Defense", new ItemLoot("Gargoyle Generator", 0.00125)))
        .Init("R2 Soul Lantern",
            new State(
                R2Quip("Long live the king! ...wait.", "Who turned out the lights?", "I used to be somebody.", "This kingdom had a lovely gift shop."),
                new Prioritize(new StayCloseToSpawn(0.6, 16), new Orbit(0.6, 5, 10), new Wander(0.4)),
                new Shoot(11, 8, projectileIndex: 0, rotateAngle: 12, coolDown: 1400)
                ),
            R2Mob("Potion of Wisdom"))
        // ---------------------------------------------------------------- the Honey Meadow
        .Init("R2 Worker Bee",
            new State(
                R2Quip("Mind your own beeswax!", "I work for the Queen and I don't even get dental!", "Bee-ware!", "Buzz off!"),
                new Prioritize(new StayCloseToSpawn(1.4, 16), new Buzz(1.6, 1, 400), new Swirl(1.4, 2.5, 9), new Wander(0.9)),
                new Shoot(7, coolDown: 450)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Hornet Drone",
            new State(
                new State("Hover",
                    new Prioritize(new StayCloseToSpawn(1.2, 16), new Orbit(1.2, 4, 10), new Wander(0.8)),
                    new Shoot(9, 2, shootAngle: 10, predictive: 0.5, coolDown: 700),
                    new TimedTransition(3000, "Sting")
                    ),
                new State("Sting",
                    new Charge(3, 9, coolDown: 400),
                    new Shoot(5, 3, shootAngle: 15, coolDown: 300),
                    new TimedTransition(900, "Hover")
                    )
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Honey Slime",
            new State(
                // spits honey that sticks
                new BombPattern(1, new[] { 0.0 }, 1.6, 60, 0xFFFFC040, new Cooldown(3800, 800), delayMs: 1100, effect: ConditionEffectIndex.Slowed, effectMs: 1800, coolDownOffset: 1200, aimed: true),
                R2Walk(0.4, 8, 2),
                new Shoot(9, 5, shootAngle: 72, coolDown: 1600),
                new Spawn("R2 Pollen Sprite", maxChildren: 2, initialSpawn: 0, coolDown: 8000, givesNoXp: false)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Pollen Sprite",
            new State(
                R2Quip("Achoo!", "Sorry about your allergies!", "Flower power!", "Bless me!"),
                new Prioritize(new StayCloseToSpawn(0.8, 16), new Orbit(0.8, 3, 9), new Wander(0.6)),
                new Shoot(9, 4, shootAngle: 90, rotateAngle: 25, coolDown: 900)
                ),
            R2Mob("Potion of Dexterity"))
        ;
    }
}
