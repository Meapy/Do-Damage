using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The quests of Realm 2's lands, two a land, each in its lair (Realm2EventPainter.MakeLairs). Their
    // art and XML are tools/build_realm2.py's (the projectile indices here are its MOBS lists). Each
    // waits for company, has one idea of its own that its phases come back to, changes about half way
    // and makes a last stand. What lands on the ground is marked at least a second before. Ideas from
    // the biomes of Exalted Sanctum's realm (AGPL-3.0) are said where they're used.
    partial class BehaviorDb
    {
        // asleep in its lair till somebody comes near; it says one of `lines` when they do, then `first`
        private static State R2Waiting(string first, params string[] lines) =>
            new State("Waiting",
                new Prioritize(new ReturnToSpawn(0.6), new Wander(0.1)),
                new PlayerWithinTransition(11, "Roused"),
                new State("Asleep"),
                R2Roused(first, lines)
                );

        private static State R2Roused(string first, string[] lines) =>
            new State("Roused",
                new Taunt(1.0, lines),
                new Flash(0xFFFFFF, 0.2, 4),
                new TimedTransition(900, first)
                );

        // keeps to its lair, coming at players / keeping off them / circling them
        private static Prioritize R2Hunt(double speed, double near = 2.5) =>
            new Prioritize(new StayCloseToSpawn(speed * 1.2, 11), new Follow(speed, 13, near), new Wander(speed * 0.4));

        private static Prioritize R2Shy(double speed, double distance = 6) =>
            new Prioritize(new StayCloseToSpawn(speed * 1.2, 10), new StayBack(speed, distance), new Follow(speed, 13, distance + 2), new Wander(speed * 0.4));

        private static Prioritize R2Round(double speed, double radius = 5) =>
            new Prioritize(new StayCloseToSpawn(speed * 1.2, 12), new Orbit(speed, radius, 14), new Wander(speed * 0.5));

        private static Prioritize R2Still() => new Prioritize(new ReturnToSpawn(0.9), new Wander(0.15));

        // rings of marks one after another, 350 ms apart: from the middle out, or (reversed) closing in
        private static BombPattern R2Wave(int step, int count, double range, double radius, int damage, uint color, int every, double turn = 0) =>
            new BombPattern(count, new[] { range }, radius, damage, color, coolDown: every, coolDownOffset: 300 + step * 350, turn: turn, startAngle: step * 11, delayMs: 1100);

        private _ Realm2Quests = () => Behav()
        // ---------------------------------------------------------------- the Cubic Expanse
        // the Tesseract thinks in squares: its marks fall on the corners of one square after another
        .Init("R2 Tesseract",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Turning", "A SHAPE STANDS IN MY SHAPE.", "YOU HAVE ONLY THREE SIDES. PITIFUL."),
                new State("Whole",
                    new HpLessTransition(0.5, "Folding in"),
                    new State("Turning",
                        R2Still(),
                        new ShootTurning(14, 4, 90, 0, turn: 9, coolDown: 280),
                        new Shoot(12, 3, shootAngle: 14, projectileIndex: 2, predictive: 0.4, coolDown: 1500),
                        new TimedTransition(6000, "Corners")
                        ),
                    new State("Corners",
                        R2Hunt(0.7, 4),
                        new BombPattern(4, new[] { 3.0, 6.0, 9.0 }, 1.7, 120, 0xFF8D4FE0, coolDown: 1500, startAngle: 45, turn: 45, delayMs: 1100),
                        new Shoot(12, 8, projectileIndex: 1, coolDown: 1800),
                        new TimedTransition(5200, "Turning")
                        )
                    ),
                new State("Folding in",
                    new Taunt("I FOLD. WHAT IS INSIDE ME COMES OUT."),
                    R2Shielded(),
                    R2Still(),
                    new Flash(0x8D4FE0, 0.3, 10),
                    new SpawnRing("R2 Prism Sentinel", 2, 4),
                    new BombPattern(4, new[] { 3.0, 6.0 }, 1.7, 110, 0xFF8D4FE0, coolDown: 1700, turn: 45, delayMs: 1200),
                    new TimedTransition(5000, "Unfolded")
                    ),
                new State("Unfolded",
                    new Taunt("THE FOURTH SIDE OPENS!"),
                    R2Hunt(0.6, 4),
                    new ShootTurning(14, 4, 90, 0, turn: 13, coolDown: 260),
                    new ShootTurning(14, 4, 90, 0, startAngle: 45, turn: -13, coolDown: 520),
                    new Shoot(12, 5, shootAngle: 12, projectileIndex: 2, predictive: 0.5, coolDown: 1400),
                    new BombPattern(4, new[] { 4.0, 8.0 }, 1.7, 120, 0xFF8D4FE0, coolDown: 2600, startAngle: 45, turn: 45, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Mad Lab Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Dexterity"))
        // the Warden sends out walls with a gap to stand in, then comes through after them
        .Init("R2 Hypercube Warden",
            new State(
                R2Waiting("Walls left", "HALT. THIS SQUARE IS TAKEN.", "NONE PASS THE CUBE."),
                new State("Shield up",
                    new HpLessTransition(0.4, "Shield down"),
                    new State("Walls left",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Hunt(0.4, 6),
                        new ShootFormation(14, 1, R2Wall(4, 2), 2, coolDown: 1900),
                        new ShootFormation(14, 1, R2Wall(4, -2), 2, coolDown: 1900, coolDownOffset: 950),
                        new Shoot(12, 2, shootAngle: 30, projectileIndex: 1, coolDown: 1100),
                        new TimedTransition(6200, "Ram")
                        ),
                    new State("Ram",
                        new Flash(0x5FC6E0, 0.2, 4),
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(2.8, 13, coolDown: 1300)),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 1300, coolDownOffset: 600),
                        new TimedTransition(4000, "Walls left")
                        )
                    ),
                new State("Shield down",
                    new Taunt("SHIELD: GONE. WARDEN: STILL HERE."),
                    R2Hunt(0.7, 4),
                    new ShootFormation(14, 4, R2Wall(2, 0), 2, fixedAngle: 0, rotateAngle: 45, coolDown: 1700),
                    new Shoot(12, 5, shootAngle: 12, projectileIndex: 1, predictive: 0.4, coolDown: 900),
                    new BombPattern(1, new[] { 0.0 }, 2.2, 130, 0xFF5FC6E0, coolDown: 2200, delayMs: 1100, aimed: true)
                    ),
                new DropPortalOnDeath("Mad Lab Portal", 0.3)
                ),
            R2Quest("Potion of Dexterity", "Potion of Wisdom"))

        // ---------------------------------------------------------------- the Watching Dark
        // the Eye draws its star on the ground; shut, it can't be hurt, and others look for it
        .Init("R2 Eye of the Pentagram",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Open", "Ah. You came to be seen."),
                new State("Watching",
                    new HpLessTransition(0.4, "Weeping blood"),
                    new State("Open",
                        R2Still(),
                        new ShootTurning(14, 5, 72, 0, turn: 8, coolDown: 320),
                        new Shoot(11, projectileIndex: 2, predictive: 0.6, coolDown: 900),
                        new TimedTransition(5500, "The star")
                        ),
                    new State("The star",
                        R2Still(),
                        new BombPattern(5, new[] { 2.5, 4.5, 6.5, 8.5 }, 1.4, 120, 0xFFFF4030, coolDown: 1800, startAngle: -90, turn: 36, delayMs: 1200),
                        new Shoot(13, 2, shootAngle: 24, projectileIndex: 1, coolDown: 1600),
                        new TimedTransition(5400, "Shut")
                        ),
                    new State("Shut",
                        new Taunt(0.5, "My little ones will look for me.", "I can see you with my eyes closed.") { Chat = false },
                        R2Shielded(),
                        new KeepMinions("R2 Eye Swarmer", 4, 4500),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 1200),
                        new TimedTransition(2600, "Open")
                        )
                    ),
                new State("Weeping blood",
                    new Taunt("I SEE ALL OF YOU. I SEE HOW IT ENDS."),
                    new Flash(0xFF4030, 0.3, 6),
                    R2Hunt(0.5, 5),
                    new ShootTurning(14, 5, 72, 0, turn: 11, coolDown: 300),
                    new ShootTurning(14, 5, 72, 0, startAngle: 36, turn: -11, coolDown: 600),
                    new Shoot(11, 2, shootAngle: 10, projectileIndex: 2, predictive: 0.6, coolDown: 800),
                    new BombPattern(5, new[] { 3.0, 6.0 }, 1.5, 120, 0xFFFF4030, coolDown: 2600, startAngle: -90, turn: 36, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Cursed Library Portal", 0.3)
                ),
            R2Quest("Potion of Attack", "Potion of Wisdom"))
        // the Elder Watcher's gaze sweeps from side to side; its stalks look everywhere else
        .Init("R2 Elder Watcher",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Gaze", "Let me look at you. Let me look and look.", "I was old when the dark was young."),
                new State("Lidded",
                    new HpLessTransition(0.5, "Every eye"),
                    new State("Gaze",
                        R2Hunt(0.4, 6),
                        new ShootTurning(14, 3, 9, 2, startAngle: -40, turn: 10, coolDown: 260, aimed: true),
                        new Shoot(13, 6, projectileIndex: 0, rotateAngle: 10, coolDown: 1500),
                        new TimedTransition(2300, "Gaze back")
                        ),
                    new State("Gaze back",
                        R2Hunt(0.4, 6),
                        new ShootTurning(14, 3, 9, 2, startAngle: 40, turn: -10, coolDown: 260, aimed: true),
                        new Shoot(13, 6, projectileIndex: 0, rotateAngle: 10, coolDown: 1500),
                        new TimedTransition(2300, "Blinking")
                        ),
                    new State("Blinking",
                        R2Shy(0.6, 6),
                        new Shoot(13, 3, shootAngle: 25, projectileIndex: 1, coolDown: 1400),
                        new KeepMinions("R2 Floating Eye", 3, 1750),
                        new BombPattern(1, new[] { 0.0 }, 2.2, 120, 0xFFB030E0, coolDown: 1200, delayMs: 1100, aimed: true),
                        new TimedTransition(3600, "Gaze")
                        )
                    ),
                new State("Every eye",
                    new Taunt("EVERY EYE. EVERY EYE ON YOU."),
                    new Flash(0xE060FF, 0.3, 6),
                    R2Hunt(0.5, 5),
                    new ShootTurning(14, 5, 72, 2, turn: 14, coolDown: 380),
                    new Shoot(13, 8, projectileIndex: 0, rotateAngle: 22, coolDown: 1700),
                    new Shoot(13, 3, shootAngle: 16, projectileIndex: 1, predictive: 0.4, coolDown: 2400),
                    new BombPattern(3, new[] { 4.0, 7.0 }, 1.8, 120, 0xFFB030E0, coolDown: 2300, turn: 25, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Cursed Library Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Attack"))

        // ---------------------------------------------------------------- the Lost Lands
        // the Captain still gives his orders: a spear drill in lanes, then a guard round him to be broken
        .Init("R2 Sentry Captain",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Drill", "Who goes there? Nobody has gone there in a thousand years."),
                new State("On duty",
                    new HpLessTransition(0.5, "Call the guard"),
                    new State("Drill",
                        R2Hunt(0.7, 4),
                        new ShootFormation(14, 1, new[] { 1.5, 0, 0.5, -1.0, 0.5, 1.0, -0.5, -2.0, -0.5, 2.0 }, 2, coolDown: 1200),
                        new Shoot(4, 3, shootAngle: 30, projectileIndex: 0, coolDown: 700),
                        new TimedTransition(5000, "About face")
                        ),
                    new State("About face",
                        R2Still(),
                        new ShootFormation(14, 4, new[] { 0, -0.7, 0, 0.7, 1.0, 0 }, 1, fixedAngle: 0, rotateAngle: 22.5, coolDown: 620),
                        new TimedTransition(4400, "Drill")
                        )
                    ),
                new State("Call the guard",
                    new Taunt("Sentries, to me! SHIELDS!"),
                    R2Shielded(),
                    R2Still(),
                    new SpawnRing("R2 Lost Sentry", 4, 3),
                    new ShootFormation(14, 4, new[] { 0, -0.7, 0, 0.7 }, 1, fixedAngle: 45, rotateAngle: 45, coolDown: 1300),
                    new TimedTransition(1500, "Guarded")
                    ),
                new State("Guarded",
                    R2Shielded(),
                    R2Still(),
                    new ShootFormation(14, 4, new[] { 0, -0.7, 0, 0.7 }, 1, fixedAngle: 0, rotateAngle: 45, coolDown: 1300),
                    new EntitiesNotExistsTransition(13, "Alone again", "R2 Lost Sentry"),
                    new TimedTransition(16000, "Alone again")
                    ),
                new State("Alone again",
                    new Taunt("Relieved of duty, every one. I am NOT."),
                    new Flash(0x5AA6B8, 0.3, 5),
                    R2Hunt(0.9, 2.5),
                    new Shoot(4, 5, shootAngle: 24, projectileIndex: 0, coolDown: 600),
                    new ShootFormation(14, 1, new[] { 1.5, 0, 0.5, -1.0, 0.5, 1.0, -0.5, -2.0, -0.5, 2.0 }, 2, coolDown: 1000),
                    new BombPattern(8, new[] { 5.0 }, 1.6, 120, 0xFF5AD0D8, coolDown: 2600, turn: 22.5, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Haunted Cemetery Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Vitality"))
        // the Warlord's flail: a long swing with a tail of shots, then the head comes down
        .Init("R2 Forgotten Warlord",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Swing", "You know my name? ...No. No one does."),
                new State("Warring",
                    new HpLessTransition(0.35, "Last stand"),
                    new State("Swing",
                        R2Hunt(0.6, 4),
                        new ShootTurning(12, 2, 180, 1, turn: 24, coolDown: 220),
                        new Shoot(13, 3, shootAngle: 20, projectileIndex: 0, predictive: 0.4, coolDown: 1400),
                        new TimedTransition(4800, "Slam")
                        ),
                    new State("Slam",
                        new Flash(0xC060FF, 0.25, 4),
                        R2Hunt(0.4, 3),
                        new BombPattern(1, new[] { 0.0 }, 2.8, 150, 0xFFC060FF, coolDown: 1500, delayMs: 1100, aimed: true),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1500, coolDownOffset: 1100),
                        new TimedTransition(4600, "Whirl")
                        ),
                    new State("Whirl",
                        new Prioritize(new StayCloseToSpawn(1.4, 12), new Follow(1.15, 13, 1), new Wander(0.5)),
                        new Shoot(10, 6, projectileIndex: 1, rotateAngle: 22, coolDown: 520),
                        new TimedTransition(3000, "Swing")
                        )
                    ),
                new State("Last stand",
                    new Taunt("The lands forget. I DO NOT."),
                    new Flash(0xC060FF, 0.3, 8),
                    R2Hunt(0.8, 3),
                    new ShootTurning(12, 3, 120, 1, turn: 21, coolDown: 300),
                    new Shoot(13, 10, projectileIndex: 0, rotateAngle: 9, coolDown: 1300),
                    new BombPattern(1, new[] { 0.0 }, 2.8, 150, 0xFFC060FF, coolDown: 2400, delayMs: 1100, aimed: true),
                    new KeepMinions("R2 Lost Sentry", 2, 6000)
                    ),
                new DropPortalOnDeath("Haunted Cemetery Portal", 0.3)
                ),
            R2Quest("Potion of Vitality", "Potion of Defense"))

        // ---------------------------------------------------------------- the Tidepools
        // a crab that hides in its tower of a shell and spins, until the shell won't take any more
        .Init("R2 Shellback Champion",
            new State(
                R2Waiting("Spinning shell", "*a claw bigger than you are taps the sand*"),
                new State("Shelled",
                    new HpLessTransition(0.4, "Shell cracked"),
                    new State("Spinning shell",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Prioritize(new StayCloseToSpawn(1.1, 10), new Swirl(0.8, 5, 13), new Wander(0.5)),
                        new ShootTurning(13, 4, 90, 2, turn: 31, coolDown: 480),
                        new Shoot(13, 8, projectileIndex: 0, rotateAngle: 12, coolDown: 1200),
                        new TimedTransition(5000, "Big claw")
                        ),
                    new State("Big claw",
                        new Flash(0xE07858, 0.25, 3),
                        R2Hunt(0.9, 2),
                        new Shoot(12, 3, shootAngle: 14, projectileIndex: 1, predictive: 0.5, coolDown: 650),
                        new BombPattern(1, new[] { 0.0 }, 2.0, 130, 0xFF38B8B4, coolDown: 1400, delayMs: 1000, aimed: true),
                        new TimedTransition(4500, "High tide")
                        ),
                    // the tide comes in from outside, and goes out again (the Coral Reefs')
                    new State("High tide",
                        R2Still(),
                        R2Wave(0, 14, 8.5, 1.5, 110, 0xFF38B8B4, 3000, 8),
                        R2Wave(1, 10, 6, 1.5, 110, 0xFF38B8B4, 3000, 8),
                        R2Wave(2, 6, 3.4, 1.5, 110, 0xFF38B8B4, 3000, 8),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 1500, coolDownOffset: 2000),
                        new TimedTransition(4400, "Spinning shell")
                        )
                    ),
                new State("Shell cracked",
                    new Taunt("*CRACK*"),
                    new Flash(0xFFB878, 0.25, 8),
                    R2Hunt(1.0, 2),
                    new Shoot(12, 5, shootAngle: 13, projectileIndex: 1, predictive: 0.4, coolDown: 700),
                    new ShootTurning(13, 4, 90, 2, turn: 31, coolDown: 600),
                    new BombPattern(1, new[] { 0.0 }, 2.0, 130, 0xFF38B8B4, coolDown: 1300, delayMs: 1000, aimed: true)
                    ),
                new DropPortalOnDeath("Beachzone Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Vitality"))
        // an old snapper: still as a rock, then not
        .Init("R2 Ancient Snapper",
            new State(
                R2Waiting("Like a rock", "*the rock opens one eye*"),
                new State("Patient",
                    new HpLessTransition(0.45, "Awake at last"),
                    new State("Like a rock",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Shoot(13, 12, projectileIndex: 2, rotateAngle: 15, coolDown: 1500),
                        new Shoot(12, 2, shootAngle: 40, projectileIndex: 0, predictive: 0.4, coolDown: 1100),
                        new TimedTransition(4500, "Snap")
                        ),
                    new State("Snap",
                        new Flash(0xF0F4C8, 0.15, 3),
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.2, 13, coolDown: 1000)),
                        new Shoot(5, 5, shootAngle: 22, projectileIndex: 0, coolDown: 600),
                        new TimedTransition(3200, "Undertow")
                        ),
                    new State("Undertow",
                        R2Hunt(0.5, 4),
                        new BombPattern(3, new[] { 2.5, 5.0, 7.5 }, 1.6, 120, 0xFF1C7C8C, coolDown: 1300, turn: 20, delayMs: 1100),
                        new Shoot(12, 5, shootAngle: 72, projectileIndex: 1, rotateAngle: 18, coolDown: 900),
                        new TimedTransition(4200, "Like a rock")
                        )
                    ),
                new State("Awake at last",
                    new Taunt("*it has eaten ships. It remembers how*"),
                    new Flash(0xB0C88C, 0.25, 6),
                    new State("Snapping",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.4, 13, coolDown: 800)),
                        new Shoot(6, 6, projectileIndex: 0, coolDown: 700),
                        new Shoot(13, 8, projectileIndex: 1, rotateAngle: 22, coolDown: 1200),
                        new TimedTransition(3000, "Breathing")
                        ),
                    new State("Breathing",
                        R2Hunt(0.4, 4),
                        new Shoot(13, 14, projectileIndex: 2, rotateAngle: 13, coolDown: 1300),
                        new BombPattern(3, new[] { 2.5, 5.0, 7.5 }, 1.6, 120, 0xFF1C7C8C, coolDown: 1300, turn: 20, delayMs: 1100),
                        new TimedTransition(2800, "Snapping")
                        )
                    ),
                new DropPortalOnDeath("Beachzone Portal", 0.3)
                ),
            R2Quest("Potion of Vitality", "Potion of Defense"))

        // ---------------------------------------------------------------- the Wreck Coast
        // the Quartermaster throws the stores at you; his guns fire along the shore from both sides
        .Init("R2 Phantom Quartermaster",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Inventory", "One hundred kegs of shot. Ninety-nine, in a moment."),
                new State("Counting",
                    new HpLessTransition(0.4, "Everything must go"),
                    new State("Inventory",
                        R2Shy(0.6, 5),
                        new BombPattern(1, new[] { 0.0 }, 2.4, 140, 0xFFFF9030, coolDown: 1600, delayMs: 1000, aimed: true),
                        new Shoot(13, 4, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 1100),
                        new TimedTransition(5500, "Broadside")
                        ),
                    new State("Broadside",
                        new Taunt(0.6, "Fire the cannons!", "Starboard! Port! The other port!"),
                        R2Still(),
                        new ShootFormation(14, 2, R2Wall(4, 2), 1, fixedAngle: 0, coolDown: 2200),
                        new ShootFormation(14, 2, R2Wall(4, -2), 1, fixedAngle: 90, coolDown: 2200, coolDownOffset: 1100),
                        new Shoot(13, 3, shootAngle: 25, projectileIndex: 2, coolDown: 1200),
                        new TimedTransition(5500, "All hands")
                        ),
                    new State("All hands",
                        R2Shy(0.7, 6),
                        new KeepMinions("R2 Drowned Buccaneer", 2, 4500),
                        new KeepMinions("R2 Spectral Gull", 2, 4500),
                        new Shoot(13, 8, projectileIndex: 0, rotateAngle: 20, coolDown: 1200),
                        new TimedTransition(3600, "Inventory")
                        )
                    ),
                new State("Everything must go",
                    new Taunt("Then take it! TAKE THE LOT!"),
                    new Flash(0x50D8AC, 0.25, 6),
                    R2Shy(0.8, 4),
                    new BombPattern(6, new[] { 3.5, 6.5 }, 1.8, 130, 0xFFFF9030, coolDown: 2200, turn: 30, delayMs: 1200),
                    new ShootFormation(14, 2, R2Wall(3, 0), 1, fixedAngle: 0, rotateAngle: 90, coolDown: 1900),
                    new Shoot(13, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 1100)
                    ),
                new DropPortalOnDeath("Pirate Cave Portal", 0.3),
                new DropPortalOnDeath("Interregnum Portal", 0.12, xAdjustment: 2)
                ),
            R2Quest("Potion of Dexterity", "Potion of Speed"))
        // the Kraken lays its arms along the ground, six of them, and draws them round
        .Init("R2 Abyssal Kraken",
            new State(
                R2Waiting("Arms", "*the fog has arms*"),
                new State("Deep",
                    new HpLessTransition(0.4, "Frenzy"),
                    new State("Arms",
                        R2Still(),
                        new BombPattern(6, new[] { 2.4, 4.4, 6.4, 8.4 }, 1.3, 130, 0xFF984090, coolDown: 1700, turn: 20, delayMs: 1200),
                        new Shoot(13, 2, shootAngle: 20, projectileIndex: 0, predictive: 0.4, coolDown: 1300),
                        new TimedTransition(5600, "Ink")
                        ),
                    new State("Ink",
                        new Prioritize(new StayCloseToSpawn(1.0, 9), new Swirl(0.9, 5, 13), new Wander(0.4)),
                        new ShootTurning(13, 3, projectileIndex: 1, coolDown: 170, scatter: true),
                        new ConditionAura(6, ConditionEffectIndex.Darkness, 1500, 1000),
                        new TimedTransition(3600, "Maelstrom")
                        ),
                    new State("Maelstrom",
                        R2Still(),
                        new Flash(0x3AC080, 0.3, 4),
                        new ShootTurning(14, 6, 60, 2, turn: 10, coolDown: 380),
                        new Shoot(13, 16, projectileIndex: 1, coolDown: 2200, coolDownOffset: 1000),
                        new TimedTransition(5000, "Arms")
                        )
                    ),
                new State("Frenzy",
                    new Taunt("The deep takes everything back."),
                    new Flash(0xFFD0DC, 0.25, 6),
                    R2Hunt(0.5, 4),
                    new ShootTurning(14, 5, 72, 2, turn: 12, coolDown: 330),
                    new BombPattern(6, new[] { 2.4, 4.4, 6.4, 8.4 }, 1.3, 130, 0xFF984090, coolDown: 2300, turn: 20, delayMs: 1200),
                    new Shoot(13, 3, shootAngle: 15, projectileIndex: 0, predictive: 0.5, coolDown: 1300)
                    ),
                new DropPortalOnDeath("Pirate Cave Portal", 0.3)
                ),
            R2Quest("Potion of Speed", "Potion of Dexterity", new ItemLoot("Abyssal Krakenling Generator", 0.0025)))

        // ---------------------------------------------------------------- the Sunken Tombs
        // the Pharaoh rules by the sun's hours: morning's rays, noon's judgement, then no sun at all
        .Init("R2 Tomb Sentinel",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Morning", "Who disturbs the tomb? Kneel, and I may only bury you."),
                new State("Reign",
                    new HpLessTransition(0.4, "Sunset"),
                    new State("Morning",
                        R2Hunt(0.45, 5),
                        new ShootTurning(14, 4, 90, 0, turn: 8, coolDown: 320),
                        new ShootFormation(13, 1, new[] { 0, 0, -0.6, -0.8, -0.6, 0.8 }, 1, coolDown: 1100),
                        new TimedTransition(5500, "Crook and flail")
                        ),
                    new State("Crook and flail",
                        R2Hunt(0.9, 2.5),
                        new Shoot(12, 3, shootAngle: 22, projectileIndex: 1, coolDown: 800),
                        new Shoot(12, 4, shootAngle: 16, projectileIndex: 2, coolDown: 800, coolDownOffset: 400),
                        new TimedTransition(4000, "Noon")
                        ),
                    new State("Noon",
                        new Taunt(0.6, "Noon. Let the sun weigh you.", "Ra sees you. Ra is NOT impressed."),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Still(),
                        new Flash(0xF8D048, 0.3, 5),
                        new Starfall(Starfall.Area.Players, 13, 2.4, 130, new Cooldown(1100, 200), color: 0xFFF8B030, fillMs: 1100),
                        new Shoot(14, 14, projectileIndex: 0, rotateAngle: 13, coolDown: 1300),
                        new KeepMinions("R2 Scarab", 4, 1500),
                        new TimedTransition(4500, "Morning")
                        )
                    ),
                new State("Sunset",
                    new Taunt("The sun goes down. It goes down WITH YOU."),
                    new Flash(0xE06018, 0.3, 6),
                    R2Hunt(0.6, 4),
                    new ShootTurning(14, 4, 90, 0, turn: 11, coolDown: 320),
                    new ShootTurning(14, 4, 90, 2, startAngle: 45, turn: -11, coolDown: 480),
                    new Shoot(12, 3, shootAngle: 18, projectileIndex: 1, predictive: 0.3, coolDown: 1300),
                    new BombPattern(8, new[] { 5.5 }, 1.7, 120, 0xFFF8B030, coolDown: 2500, turn: 22.5, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Ancient Ruins Portal", 0.3),
                new DropPortalOnDeath("Interregnum Portal", 0.12, xAdjustment: 2)
                ),
            R2Quest("Potion of Vitality", "Potion of Speed"))
        // the Scourge digs in, follows under the sand where nothing reaches it, and comes up
        .Init("R2 Sand Scourge",
            new State(
                R2Waiting("Circling", "*something clicks under the sand. And again, closer*"),
                new State("Hunting",
                    new HpLessTransition(0.4, "Venom"),
                    new State("Circling",
                        R2Round(1.0, 6),
                        new Shoot(12, 6, shootAngle: 10, projectileIndex: 0, predictive: 0.3, coolDown: 1000),
                        new Shoot(12, projectileIndex: 2, predictive: 0.6, coolDown: 1300),
                        new TimedTransition(4800, "Digging in")
                        ),
                    new State("Digging in",
                        R2Shielded(),
                        new Flash(0xC87C24, 0.15, 8),
                        new Prioritize(new StayCloseToSpawn(1.6, 12), new Follow(1.2, 14, 0.5), new Wander(0.5)),
                        new BombPattern(1, new[] { 0.0 }, 1.5, 110, 0xFFC87C24, coolDown: 600, delayMs: 1000, aimed: true),
                        new TimedTransition(2600, "Coming up")
                        ),
                    new State("Coming up",
                        new Starfall(Starfall.Area.Host, 13, 3.2, 150, 9000, color: 0xFFF4B848, fillMs: 1100),
                        new Shoot(13, 14, projectileIndex: 1, coolDown: 9000, coolDownOffset: 1150),
                        new Shoot(13, 14, projectileIndex: 0, coolDown: 9000, coolDownOffset: 1500),
                        new TimedTransition(2400, "Circling")
                        )
                    ),
                new State("Venom",
                    new Taunt("*its sting lights up like a lamp*"),
                    new Flash(0xA0FF40, 0.25, 8),
                    new State("Lashing",
                        R2Round(1.2, 5),
                        new ShootTurning(13, 3, 12, 2, startAngle: -30, turn: 12, coolDown: 320, aimed: true),
                        new Shoot(12, 8, projectileIndex: 0, rotateAngle: 22, coolDown: 1100),
                        new TimedTransition(1900, "Stinging")
                        ),
                    new State("Stinging",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.0, 13, coolDown: 800)),
                        new Shoot(8, 5, shootAngle: 20, projectileIndex: 2, coolDown: 800),
                        new BombPattern(6, new[] { 3.5 }, 1.5, 120, 0xFFA0FF40, coolDown: 1500, turn: 30, delayMs: 1000),
                        new TimedTransition(2800, "Lashing")
                        )
                    ),
                new DropPortalOnDeath("Ancient Ruins Portal", 0.3)
                ),
            R2Quest("Potion of Speed", "Potion of Vitality"))

        // ---------------------------------------------------------------- the Bonefields
        // the Keeper's fires spread out from him in rings; his wisps keep him whole
        .Init("R2 Shrine Keeper",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Rite", "The shrine is hungry. How good of you to come."),
                new State("Keeping",
                    new HpLessTransition(0.35, "The shrine's hunger"),
                    new State("Rite",
                        R2Shy(0.5, 6),
                        new Shoot(13, 5, shootAngle: 15, projectileIndex: 0, predictive: 0.3, coolDown: 1200),
                        new ShootTurning(13, 4, 90, 1, turn: 17, coolDown: 480),
                        new KeepMinions("R2 Skull Wisp", 3, 2000),
                        new TimedTransition(6000, "Pyre")
                        ),
                    new State("Pyre",
                        new Taunt(0.5, "Burn, and be useful!", "More bones! MORE!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Still(),
                        new Flash(0xFFC040, 0.25, 8),
                        R2Wave(0, 6, 2.6, 1.6, 130, 0xFFE06010, 2400, 15),
                        R2Wave(1, 10, 5.2, 1.6, 130, 0xFFE06010, 2400, 15),
                        R2Wave(2, 14, 7.8, 1.6, 130, 0xFFE06010, 2400, 15),
                        new Shoot(13, 6, projectileIndex: 2, rotateAngle: 25, coolDown: 700),
                        new TimedTransition(4800, "Rite")
                        )
                    ),
                new State("The shrine's hunger",
                    new Taunt("The shrine wants more bones! MINE, if it must!"),
                    new Flash(0xFF5020, 0.25, 8),
                    R2Hunt(0.6, 4),
                    new ShootTurning(13, 6, 60, 1, turn: 15, coolDown: 480),
                    new Shoot(13, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 1100),
                    R2Wave(0, 8, 3.5, 1.6, 130, 0xFFE06010, 2800, 22),
                    R2Wave(1, 12, 7, 1.6, 130, 0xFFE06010, 2800, 15)
                    ),
                new DropPortalOnDeath("Undead Lair Portal", 0.3)
                ),
            R2Quest("Potion of Attack", "Potion of Defense"))
        // the Fiend feeds when it's hurt: hit it hard then, or it gets the health back
        .Init("R2 Marrow Fiend",
            new State(
                R2Waiting("Stalking", "*it counts your ribs, out loud*"),
                new State("Hungry",
                    new HpLessTransition(0.5, "Feeding"),
                    new State("Stalking",
                        R2Hunt(0.8, 3),
                        new Shoot(11, 4, shootAngle: 12, projectileIndex: 0, coolDown: 900),
                        new Shoot(12, 6, projectileIndex: 2, rotateAngle: 30, coolDown: 1700),
                        new TimedTransition(4000, "Rending")
                        ),
                    new State("Rending",
                        new Flash(0xE04030, 0.15, 4),
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.0, 13, coolDown: 750)),
                        new Shoot(5, 5, shootAngle: 24, projectileIndex: 1, coolDown: 600),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 1300),
                        new TimedTransition(3000, "Stalking")
                        )
                    ),
                new State("Feeding",
                    new Taunt("*it cracks a bone and drinks*"),
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    R2Still(),
                    new Flash(0x60E060, 0.3, 10),
                    new HealSelf(1000, 250),
                    new ShootTurning(13, 5, 72, 2, turn: 14, coolDown: 520),
                    new TimedTransition(5000, "Starved")
                    ),
                new State("Starved",
                    new Taunt("*NOT ENOUGH*"),
                    new Flash(0xE04030, 0.2, 8),
                    new State("Scythes",
                        R2Round(1.1, 3),
                        new ShootTurning(12, 4, 90, 1, turn: 26, coolDown: 330),
                        new Shoot(12, 5, shootAngle: 14, projectileIndex: 0, predictive: 0.3, coolDown: 1000),
                        new TimedTransition(3200, "Leaping")
                        ),
                    new State("Leaping",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.4, 13, coolDown: 650)),
                        new Shoot(13, 12, projectileIndex: 2, coolDown: 1000),
                        new BombPattern(1, new[] { 0.0 }, 2.0, 130, 0xFFE04030, coolDown: 1200, delayMs: 1000, aimed: true),
                        new TimedTransition(2600, "Scythes")
                        )
                    ),
                new DropPortalOnDeath("Undead Lair Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Attack"))

        // ---------------------------------------------------------------- the Jade Garden
        // the Oni counts to three with his club: two swings and the one that shakes the ground
        .Init("R2 Oni Warlord",
            new State(
                R2Waiting("One, two", "Ha! Little ones! Do you count? I count to THREE!"),
                new State("Merry",
                    new HpLessTransition(0.4, "Drunk with rage"),
                    new State("One, two",
                        R2Hunt(0.9, 2),
                        new Shoot(12, 5, shootAngle: 13, projectileIndex: 1, coolDown: 9000, coolDownOffset: 300),
                        new Shoot(12, 6, shootAngle: 13, projectileIndex: 1, coolDown: 9000, coolDownOffset: 1000),
                        new Shoot(12, 3, shootAngle: 10, projectileIndex: 0, predictive: 0.4, coolDown: 700),
                        new TimedTransition(1700, "THREE")
                        ),
                    new State("THREE",
                        new Flash(0xFF5A6A, 0.15, 4),
                        new BombPattern(1, new[] { 0.0 }, 3.0, 150, 0xFFFF5A3A, coolDown: 9000, delayMs: 1000, aimed: true),
                        new Shoot(13, 14, projectileIndex: 2, coolDown: 9000, coolDownOffset: 1050),
                        new Shoot(13, 14, projectileIndex: 2, angleOffset: 13, coolDown: 9000, coolDownOffset: 1400),
                        new TimedTransition(1900, "One, two")
                        )
                    ),
                new State("Drunk with rage",
                    new Taunt("RAAAARGH! NO MORE COUNTING!"),
                    new Flash(0xFF5A6A, 0.2, 8),
                    new State("Whirling",
                        new Prioritize(new StayCloseToSpawn(1.5, 12), new Follow(1.3, 13, 1), new Wander(0.6)),
                        new ShootTurning(12, 3, 120, 1, turn: 25, coolDown: 260),
                        new Shoot(13, 8, projectileIndex: 0, rotateAngle: 18, coolDown: 1000),
                        new TimedTransition(3600, "Pounding")
                        ),
                    new State("Pounding",
                        R2Still(),
                        R2Wave(0, 6, 2.8, 1.8, 140, 0xFFFF5A3A, 2000, 20),
                        R2Wave(1, 10, 5.6, 1.8, 140, 0xFFFF5A3A, 2000, 20),
                        new ShootTurning(13, 4, projectileIndex: 2, coolDown: 420, scatter: true),
                        new TimedTransition(3800, "Whirling")
                        )
                    ),
                new DropPortalOnDeath("Magic Woods Portal", 0.3),
                // the realm's jungle temples (and their Great Coil Snakes) aren't in Realm 2
                new DropPortalOnDeath("Forbidden Jungle Portal", 0.25, xAdjustment: 2),
                new DropPortalOnDeath("Interregnum Portal", 0.12, xAdjustment: -2)
                ),
            R2Quest("Potion of Speed", "Potion of Wisdom", new ItemLoot("Oni Warlord Generator", 0.00125)))
        // the Golem is slow, and the garden moves round it: stone in lanes, then a quake
        .Init("R2 Jade Golem",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Standing", "*moss falls off a fist*"),
                new State("Carved",
                    new HpLessTransition(0.4, "Gold seams"),
                    new State("Standing",
                        R2Hunt(0.35, 3),
                        new ShootFormation(14, 4, R2Wall(1, 9), 2, fixedAngle: 0, rotateAngle: 30, coolDown: 1300),
                        new Shoot(11, 3, shootAngle: 15, projectileIndex: 1, predictive: 0.4, coolDown: 1000),
                        new TimedTransition(5600, "Quake")
                        ),
                    new State("Quake",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Still(),
                        new Flash(0x90F0C0, 0.3, 5),
                        R2Wave(0, 5, 2.4, 1.6, 130, 0xFF44BC80, 2600, 30),
                        R2Wave(1, 9, 4.8, 1.6, 130, 0xFF44BC80, 2600, 20),
                        R2Wave(2, 13, 7.2, 1.6, 130, 0xFF44BC80, 2600, 14),
                        new KeepMinions("R2 Lantern Wisp", 2, 1500),
                        new TimedTransition(5200, "Standing")
                        )
                    ),
                new State("Gold seams",
                    new Taunt("*the gold that mends it starts to glow*"),
                    new Flash(0xF8D048, 0.3, 8),
                    R2Hunt(0.55, 2.5),
                    new ShootTurning(14, 6, 60, 0, turn: 11, coolDown: 600),
                    new ShootFormation(14, 2, R2Wall(2, 9), 2, coolDown: 1700),
                    new BombPattern(1, new[] { 0.0 }, 2.6, 140, 0xFFF8D048, coolDown: 1900, delayMs: 1100, aimed: true)
                    ),
                new DropPortalOnDeath("Magic Woods Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Speed", new ItemLoot("Jade Golem Generator", 0.00125)))

        // ---------------------------------------------------------------- the Dragon's Roost
        // the Matriarch strafes, lands to breathe across you, and calls her young
        .Init("R2 Wyrm Matriarch",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Strafing", "You smell like somebody who touches eggs."),
                new State("Aloft",
                    new HpLessTransition(0.4, "Inferno"),
                    new State("Strafing",
                        R2Round(1.1, 7),
                        new Grenade(2.2, 130, 12, coolDown: 1000, color: 0xFFFF7010),
                        new Shoot(13, 3, shootAngle: 20, projectileIndex: 0, predictive: 0.3, coolDown: 1200),
                        new TimedTransition(5000, "Breathing left")
                        ),
                    new State("Breathing left",
                        new Flash(0xFF7010, 0.25, 3),
                        R2Still(),
                        new ShootTurning(14, 4, 8, 0, startAngle: -55, turn: 9, coolDown: 210, coolDownOffset: 700, aimed: true),
                        new TimedTransition(3300, "Breathing right")
                        ),
                    new State("Breathing right",
                        R2Still(),
                        new ShootTurning(14, 4, 8, 0, startAngle: 55, turn: -9, coolDown: 210, coolDownOffset: 300, aimed: true),
                        new TimedTransition(2900, "Nesting")
                        ),
                    new State("Nesting",
                        new Taunt(0.6, "Children! Dinner has come to us!"),
                        R2Round(0.7, 5),
                        new KeepMinions("R2 Drakeling", 3, 4500),
                        new Shoot(13, 12, projectileIndex: 2, rotateAngle: 15, coolDown: 1200),
                        new TimedTransition(3000, "Strafing")
                        )
                    ),
                new State("Inferno",
                    new Taunt("My brood will feast on ASHES!"),
                    new Flash(0xFFD048, 0.25, 8),
                    R2Round(1.0, 5),
                    new ShootTurning(13, 5, 72, 1, turn: 16, coolDown: 380),
                    new Shoot(13, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.3, coolDown: 1200),
                    new Grenade(2.2, 130, 12, coolDown: 1200, color: 0xFFFF7010),
                    new Shoot(13, 12, projectileIndex: 2, rotateAngle: 15, coolDown: 2600)
                    ),
                new DropPortalOnDeath("Treasure Cave Portal", 0.3)
                ),
            R2Quest("Potion of Attack", "Potion of Dexterity", new ItemLoot("Ember Matriarch Generator", 0.0025)))
        // the Drake stamps and the mountain opens: fissures run out from him, then he burns
        .Init("R2 Elder Drake",
            new State(
                R2Waiting("Prowling", "I was here before the mountain. I will be here after YOU."),
                new State("Cooling",
                    new HpLessTransition(0.4, "Molten"),
                    new State("Prowling",
                        R2Hunt(0.6, 4),
                        new Shoot(12, 3, shootAngle: 22, projectileIndex: 0, coolDown: 1100),
                        new Shoot(12, 4, shootAngle: 9, projectileIndex: 1, predictive: 0.4, coolDown: 1100, coolDownOffset: 500),
                        new TimedTransition(5000, "Fissures")
                        ),
                    new State("Fissures",
                        new Taunt(0.5, "Grrraaah!", "Open! OPEN!"),
                        R2Still(),
                        new BombPattern(4, new[] { 2.2, 4.0, 5.8, 7.6, 9.4 }, 1.3, 140, 0xFFFF6010, coolDown: 1700, turn: 22.5, delayMs: 1200),
                        new Shoot(13, 10, projectileIndex: 2, rotateAngle: 18, coolDown: 1400),
                        new TimedTransition(5300, "Prowling")
                        )
                    ),
                new State("Molten",
                    new Taunt("NOW I AM WARM."),
                    new Flash(0xFFD060, 0.25, 8),
                    R2Hunt(0.8, 3),
                    new ShootTurning(13, 4, 90, 0, turn: 19, coolDown: 420),
                    new Shoot(12, 5, shootAngle: 11, projectileIndex: 1, predictive: 0.3, coolDown: 1000),
                    new Starfall(Starfall.Area.Scatter, 9, 1.7, 130, new Cooldown(700, 200), color: 0xFFFF6010, fillMs: 1200),
                    new BombPattern(4, new[] { 2.2, 4.0, 5.8, 7.6 }, 1.3, 140, 0xFFFF6010, coolDown: 3000, turn: 22.5, delayMs: 1200)
                    ),
                new DropPortalOnDeath("Treasure Cave Portal", 0.3)
                ),
            R2Quest("Potion of Dexterity", "Potion of Attack"))

        // ---------------------------------------------------------------- the Forgotten Kingdom
        // the Archmage reads from a different book each time, and steps away between them
        .Init("R2 Forgotten Archmage",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("The violet book", "Shh. I have nearly finished the chapter."),
                new State("Reading",
                    new HpLessTransition(0.4, "Every book at once"),
                    new ThiefBlink(new Cooldown(5200, 800), 4, 8, 9, 10),
                    new State("The violet book",
                        R2Shy(0.5, 6),
                        new ShootTurning(14, 3, 120, 0, turn: 11, coolDown: 230),
                        new TimedTransition(4800, "The red book")
                        ),
                    new State("The red book",
                        new Taunt(0.5, "Chapter two: fire.") { Chat = false },
                        R2Shy(0.5, 6),
                        new Starfall(Starfall.Area.Players, 13, 2.2, 130, new Cooldown(1000, 200), color: 0xFFFF6040, fillMs: 1100),
                        new Shoot(13, 4, shootAngle: 14, projectileIndex: 0, predictive: 0.4, coolDown: 1200),
                        new TimedTransition(4800, "The blue book")
                        ),
                    new State("The blue book",
                        new Taunt(0.5, "Chapter three: silence.") { Chat = false },
                        R2Shy(0.5, 6),
                        new ShootFormation(14, 3, R2Wall(2, 0), 2, coolDown: 1500, rotateAngle: 20),
                        new Shoot(12, 2, shootAngle: 12, projectileIndex: 1, predictive: 0.5, coolDown: 1500),
                        new KeepMinions("R2 Soul Lantern", 2, 1500),
                        new TimedTransition(4800, "The violet book")
                        )
                    ),
                new State("Every book at once",
                    new Taunt("Remember the kingdom... in PIECES!"),
                    new Flash(0x90F8FF, 0.25, 8),
                    R2Hunt(0.4, 5),
                    new ShootTurning(14, 3, 120, 0, turn: 14, coolDown: 260),
                    new ShootTurning(14, 3, 120, 0, startAngle: 60, turn: -14, coolDown: 390),
                    new Starfall(Starfall.Area.Players, 13, 2.2, 130, new Cooldown(1900, 300), color: 0xFFFF6040, fillMs: 1100),
                    new Shoot(13, 12, projectileIndex: 2, coolDown: 2800)
                    ),
                new DropPortalOnDeath("Manor of the Immortals Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Defense"))
        // the Champion's sword lights up a lane before he cuts down it
        .Init("R2 King's Champion",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Salute", "There is no king. There is still a champion."),
                new State("Dueling",
                    new HpLessTransition(0.45, "The king's oath"),
                    new State("Salute",
                        R2Hunt(0.8, 2),
                        new Shoot(8, 5, shootAngle: 18, projectileIndex: 0, coolDown: 1100),
                        new Shoot(4, 3, shootAngle: 15, projectileIndex: 1, coolDown: 500),
                        new TimedTransition(4200, "Kingsblade")
                        ),
                    new State("Kingsblade",
                        new Flash(0xFFD24A, 0.2, 5),
                        R2Hunt(0.4, 4),
                        new ShootFormation(14, 4, new[] { 0, 0, 1.1, 0, 2.2, 0, 3.3, 0 }, 2, fixedAngle: 0, rotateAngle: 15, coolDown: 650),
                        new BombPattern(1, new[] { 0.0 }, 2.0, 130, 0xFFFFD24A, coolDown: 1500, delayMs: 1000, aimed: true),
                        new TimedTransition(4600, "Salute")
                        )
                    ),
                new State("The king's oath",
                    new Taunt("For the Forgotten King! RISE, all of you!"),
                    R2Shielded(),
                    R2Still(),
                    new SpawnRing("R2 Shattered Knight", 3, 4),
                    new Shoot(13, 12, projectileIndex: 0, coolDown: 1500),
                    new TimedTransition(1500, "Oathbound")
                    ),
                new State("Oathbound",
                    R2Shielded(),
                    R2Still(),
                    new Shoot(13, 12, projectileIndex: 0, rotateAngle: 15, coolDown: 1500),
                    new EntitiesNotExistsTransition(13, "Last of the kingdom", "R2 Shattered Knight"),
                    new TimedTransition(15000, "Last of the kingdom")
                    ),
                new State("Last of the kingdom",
                    new Taunt("Then I am the kingdom."),
                    new Flash(0xFFF8D0, 0.25, 8),
                    R2Hunt(0.9, 2.5),
                    new ShootFormation(14, 4, new[] { 0, 0, 1.1, 0, 2.2, 0, 3.3, 0 }, 2, fixedAngle: 0, rotateAngle: 17, coolDown: 600),
                    new Shoot(8, 5, shootAngle: 18, projectileIndex: 0, coolDown: 1000),
                    new BombPattern(6, new[] { 4.0 }, 1.6, 130, 0xFFFFD24A, coolDown: 2200, turn: 30, delayMs: 1000)
                    ),
                new DropPortalOnDeath("Manor of the Immortals Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Wisdom"))

        // ---------------------------------------------------------------- the Honey Meadow
        // the Guard's lance: straight through you and out the other side, a hedge of stings behind him
        .Init("R2 Royal Guard Bee",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("On guard", "Halt! Name, flower and busyness!"),
                new State("Buzzing",
                    new HpLessTransition(0.4, "For the hive"),
                    new State("On guard",
                        R2Round(1.0, 6),
                        new Shoot(12, 2, shootAngle: 30, projectileIndex: 0, predictive: 0.3, coolDown: 1100),
                        new Shoot(11, 5, shootAngle: 10, projectileIndex: 1, coolDown: 900),
                        new TimedTransition(4200, "Lance")
                        ),
                    new State("Lance",
                        new Flash(0xF8C030, 0.15, 3),
                        new TimedTransition(600, "Through")
                        ),
                    new State("Through",
                        new DashAcross(4, 650, 2, 110),
                        new TimedTransition(1100, "Lance again")
                        ),
                    new State("Lance again",
                        new Flash(0xF8C030, 0.15, 3),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 9000),
                        new TimedTransition(700, "Through again")
                        ),
                    new State("Through again",
                        new DashAcross(4, 650, 2, 110),
                        new TimedTransition(1100, "Muster")
                        ),
                    new State("Muster",
                        R2Still(),
                        new KeepMinions("R2 Worker Bee", 4, 2000),
                        new ShootTurning(13, 6, 60, 2, turn: 12, coolDown: 500),
                        new TimedTransition(3000, "On guard")
                        )
                    ),
                new State("For the hive",
                    new Taunt("FOR THE HIVE! FOR THE QUEEN! FOR THE HONEY!"),
                    new Flash(0xFFD040, 0.2, 8),
                    new State("Furious lance",
                        new DashAcross(5, 600, 2, 90),
                        new Shoot(13, 8, projectileIndex: 0, coolDown: 9000, coolDownOffset: 700),
                        new TimedTransition(1400, "Furious guard")
                        ),
                    new State("Furious guard",
                        R2Round(1.3, 4),
                        new ShootTurning(13, 5, 72, 2, turn: 14, coolDown: 360),
                        new Shoot(11, 5, shootAngle: 11, projectileIndex: 1, coolDown: 800),
                        new TimedTransition(2200, "Furious lance")
                        )
                    ),
                new DropPortalOnDeath("Forest Maze Portal", 0.3),
                new DropPortalOnDeath("Belladonna's Garden Portal", 0.2, xAdjustment: 2)
                ),
            R2Quest("Potion of Speed", "Potion of Dexterity"))
        // the Queen builds: her marks make a comb, cell by cell, and her drones come out of it
        .Init("R2 Hornet Queen",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Court", "One does not simply WALK into one's hive."),
                new State("Holding court",
                    new HpLessTransition(0.4, "Fury"),
                    new State("Court",
                        R2Round(0.7, 5),
                        new ShootTurning(13, 3, 120, 0, turn: 13, coolDown: 480),
                        new Shoot(11, 4, shootAngle: 10, projectileIndex: 1, predictive: 0.4, coolDown: 1000),
                        new TimedTransition(5200, "Building")
                        ),
                    new State("Building",
                        R2Still(),
                        new BombPattern(6, new[] { 3.4 }, 1.6, 120, 0xFFFFC040, coolDown: 2600, delayMs: 1100),
                        new BombPattern(6, new[] { 6.8 }, 1.6, 120, 0xFFFFC040, coolDown: 2600, coolDownOffset: 400, delayMs: 1100),
                        new BombPattern(6, new[] { 5.9 }, 1.6, 120, 0xFFFFC040, coolDown: 2600, coolDownOffset: 800, startAngle: 30, delayMs: 1100),
                        new ShootTurning(13, 6, 60, 2, turn: 9, coolDown: 600),
                        new TimedTransition(5200, "Swarm")
                        ),
                    new State("Swarm",
                        new Taunt(0.6, "Bzzzz... protect your queen!", "Drones! EARN YOUR HONEY!"),
                        R2Round(0.9, 6),
                        new KeepMinions("R2 Hornet Drone", 2, 4500),
                        new KeepMinions("R2 Worker Bee", 4, 1500),
                        new Shoot(13, 12, projectileIndex: 1, coolDown: 1200),
                        new TimedTransition(3200, "Court")
                        )
                    ),
                new State("Fury",
                    new Taunt("You have broken my comb. I shall break YOU."),
                    new Flash(0xE04020, 0.25, 8),
                    R2Hunt(0.9, 3),
                    new ShootTurning(13, 3, 120, 0, turn: 17, coolDown: 360),
                    new ShootTurning(13, 4, 90, 2, turn: -13, coolDown: 420),
                    new Shoot(11, 6, shootAngle: 10, projectileIndex: 1, predictive: 0.3, coolDown: 1000),
                    new BombPattern(6, new[] { 3.4, 6.8 }, 1.6, 120, 0xFFFFC040, coolDown: 2800, turn: 30, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Forest Maze Portal", 0.3),
                new DropPortalOnDeath("Belladonna's Garden Portal", 0.2, xAdjustment: 2)
                ),
            R2Quest("Potion of Dexterity", "Potion of Speed"))

        // ---------------------------------------------------------------- the Thieves' Bazaar
        // the Bandit King is never where you swung: smoke, then both blades
        .Init("R2 Bandit King",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Two blades", "Welcome to my bazaar! Everything is for sale. Except me. And that's a LIE."),
                new State("Dealing",
                    new HpLessTransition(0.35, "Not the crown"),
                    new State("Two blades",
                        R2Hunt(0.8, 3),
                        new ShootTurning(12, 3, 10, 0, startAngle: -35, turn: 35, coolDown: 450, aimed: true),
                        new Shoot(11, 8, projectileIndex: 1, rotateAngle: 15, coolDown: 1300),
                        new TimedTransition(1350, "Two blades back")
                        ),
                    new State("Two blades back",
                        R2Hunt(0.8, 3),
                        new ShootTurning(12, 3, 10, 0, startAngle: 35, turn: -35, coolDown: 450, aimed: true),
                        new ShootTurning(12, 4, 90, 1, turn: 20, coolDown: 400),
                        new TimedTransition(2600, "Smoke")
                        ),
                    new State("Smoke",
                        new Taunt(0.5, "Catch me, and it's half price!", "Behind you! No? Try again!") { Chat = false },
                        new ThiefBlink(900, 4, 8, 10, 14, warnMs: 600),
                        new Shoot(12, 8, projectileIndex: 2, coolDown: 1500, coolDownOffset: 700),
                        new Starfall(Starfall.Area.Players, 12, 1.8, 120, new Cooldown(900, 200), color: 0xFFD8A020, fillMs: 1000),
                        new TimedTransition(4400, "Raid")
                        ),
                    new State("Raid",
                        new Taunt(0.5, "Stand and deliver!", "Your gold or your life!"),
                        new Flash(0xD8A020, 0.2, 3),
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(2.9, 13, coolDown: 800)),
                        new Shoot(8, 8, projectileIndex: 0, coolDown: 800),
                        new KeepMinions("R2 Cutpurse", 2, 6000),
                        new TimedTransition(2800, "Two blades")
                        )
                    ),
                new State("Not the crown",
                    new Taunt("You'll not take my crown! I stole it FAIR AND SQUARE!"),
                    new Flash(0xF03048, 0.2, 8),
                    R2Hunt(1.0, 2),
                    new ThiefBlink(4200, 4, 7, 10, 14, warnMs: 600),
                    new Shoot(11, 4, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 750),
                    new ShootTurning(12, 5, 72, 1, turn: 13, coolDown: 480),
                    new Shoot(12, 10, projectileIndex: 2, coolDown: 2000)
                    ),
                new DropPortalOnDeath("Pirate Cave Portal", 0.3)
                ),
            R2Quest("Potion of Speed", "Potion of Dexterity"))
        // the Effigy pays you back: coins out of the sky, and a hand of fire from each side
        .Init("R2 Gilded Effigy",
            new State(
                R2Waiting("Four hands", "Put it back.", "The gold knows whose hands these are."),
                new State("Weighing",
                    new HpLessTransition(0.4, "Debt"),
                    new State("Four hands",
                        R2Hunt(0.35, 5),
                        new ShootFormation(14, 4, new[] { 0, -0.5, 0, 0.5 }, 1, fixedAngle: 45, rotateAngle: 10, coolDown: 420),
                        new Shoot(12, 2, shootAngle: 16, projectileIndex: 0, predictive: 0.4, coolDown: 1500),
                        new TimedTransition(5200, "Rain of gold")
                        ),
                    new State("Rain of gold",
                        new Taunt(0.6, "You wanted gold? HAVE GOLD.", "Your greed is weighed... and found wanting."),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Still(),
                        new Flash(0xF8D860, 0.3, 5),
                        new Starfall(Starfall.Area.Scatter, 9, 1.6, 120, new Cooldown(650, 100), perVolley: 3, color: 0xFFFFD24A, fillMs: 1200),
                        new Starfall(Starfall.Area.Players, 13, 1.8, 120, new Cooldown(1500, 300), color: 0xFFFFD24A, fillMs: 1200),
                        new Shoot(13, 10, projectileIndex: 2, rotateAngle: 18, coolDown: 1200),
                        new TimedTransition(5000, "Four hands")
                        )
                    ),
                new State("Debt",
                    new Taunt("EVERY COIN. I WILL HAVE EVERY COIN."),
                    new Flash(0xFF4020, 0.25, 8),
                    R2Hunt(0.55, 3),
                    new ShootFormation(14, 4, new[] { 0, -0.5, 0, 0.5 }, 1, fixedAngle: 45, rotateAngle: 13, coolDown: 380),
                    new Shoot(13, 6, projectileIndex: 0, rotateAngle: 30, coolDown: 1500),
                    new Starfall(Starfall.Area.Players, 13, 1.8, 120, new Cooldown(1300, 300), color: 0xFFFFD24A, fillMs: 1200)
                    ),
                new DropPortalOnDeath("Pirate Cave Portal", 0.3)
                ),
            R2Quest("Potion of Dexterity", "Potion of Speed"))

        // ---------------------------------------------------------------- the Starfall Crater
        // the Prism splits its light: a rainbow, one colour beside the next, swept across you
        .Init("R2 Star Prism",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("White light", "*the light leans toward you*"),
                new State("Whole light",
                    new HpLessTransition(0.45, "Shattered"),
                    new State("White light",
                        R2Still(),
                        new ShootTurning(14, 3, 120, 0, turn: 14, coolDown: 300),
                        new Shoot(12, 4, shootAngle: 10, projectileIndex: 1, predictive: 0.4, coolDown: 1200),
                        new TimedTransition(4600, "Rainbow")
                        ),
                    new State("Rainbow",
                        new Flash(0xEFFCFF, 0.2, 4),
                        R2Still(),
                        new ShootTurning(14, 1, projectileIndex: 2, startAngle: -50, turn: 9, coolDown: 200, coolDownOffset: 600, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 3, startAngle: -40, turn: 9, coolDown: 200, coolDownOffset: 600, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 4, startAngle: -30, turn: 9, coolDown: 200, coolDownOffset: 600, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 5, startAngle: -20, turn: 9, coolDown: 200, coolDownOffset: 600, aimed: true),
                        new TimedTransition(3000, "Rainbow back")
                        ),
                    new State("Rainbow back",
                        R2Still(),
                        new ShootTurning(14, 1, projectileIndex: 5, startAngle: 50, turn: -9, coolDown: 200, coolDownOffset: 300, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 4, startAngle: 40, turn: -9, coolDown: 200, coolDownOffset: 300, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 3, startAngle: 30, turn: -9, coolDown: 200, coolDownOffset: 300, aimed: true),
                        new ShootTurning(14, 1, projectileIndex: 2, startAngle: 20, turn: -9, coolDown: 200, coolDownOffset: 300, aimed: true),
                        new TimedTransition(2700, "White light")
                        )
                    ),
                new State("Shattered",
                    new Taunt("*it breaks, and every piece is a colour*"),
                    R2Shielded(),
                    new Flash(0xFFFFFF, 0.15, 8),
                    new SpawnRing("R2 Star Mote", 4, 4),
                    new Shoot(14, 24, projectileIndex: 0, coolDown: 9000, coolDownOffset: 600),
                    new TimedTransition(2000, "All colours")
                    ),
                new State("All colours",
                    R2Hunt(0.4, 5),
                    new ShootTurning(14, 2, 180, 2, startAngle: 0, turn: 13, coolDown: 320),
                    new ShootTurning(14, 2, 180, 3, startAngle: 45, turn: 13, coolDown: 320),
                    new ShootTurning(14, 2, 180, 4, startAngle: 90, turn: 13, coolDown: 320),
                    new ShootTurning(14, 2, 180, 5, startAngle: 135, turn: 13, coolDown: 320),
                    new Shoot(12, 5, shootAngle: 10, projectileIndex: 1, predictive: 0.3, coolDown: 1400),
                    new BombPattern(6, new[] { 5.0 }, 1.7, 120, 0xFFC8C0FF, coolDown: 2600, turn: 30, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Ice Cave Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Attack"))
        // the Wraith falls again and again: three streaks across you, then the impact
        .Init("R2 Comet Wraith",
            new State(
                R2Waiting("Orbiting", "I fell for a thousand years. I have not stopped."),
                new State("Falling",
                    new HpLessTransition(0.4, "Burning up"),
                    new State("Orbiting",
                        R2Round(0.9, 6),
                        new Shoot(12, 3, shootAngle: 15, projectileIndex: 0, predictive: 0.4, coolDown: 1100),
                        new ShootTurning(12, 2, 180, 1, turn: 19, coolDown: 280),
                        new TimedTransition(4500, "First streak")
                        ),
                    new State("First streak",
                        new Taunt(0.4, "Burn across the sky with me!"),
                        new Flash(0x58C0FF, 0.15, 3),
                        new TimedTransition(600, "Streaking")
                        ),
                    new State("Streaking",
                        new DashAcross(5, 600, 2, 100),
                        new TimedTransition(1000, "Second streak")
                        ),
                    new State("Second streak",
                        new DashAcross(5, 600, 2, 100),
                        new TimedTransition(1000, "Third streak")
                        ),
                    new State("Third streak",
                        new DashAcross(5, 600, 2, 100),
                        new TimedTransition(900, "Impact")
                        ),
                    new State("Impact",
                        new Starfall(Starfall.Area.Host, 13, 3.6, 150, 9000, color: 0xFF58C0FF, fillMs: 1200),
                        new Shoot(13, 16, projectileIndex: 0, coolDown: 9000, coolDownOffset: 1250),
                        new Shoot(13, 16, projectileIndex: 1, angleOffset: 11, coolDown: 9000, coolDownOffset: 1600),
                        new TimedTransition(2400, "Orbiting")
                        )
                    ),
                new State("Burning up",
                    new Taunt("The ground! At last, THE GROUND!"),
                    new Flash(0xB8F0FF, 0.2, 8),
                    new State("Burning",
                        R2Round(1.1, 5),
                        new ShootTurning(12, 3, 120, 1, turn: 17, coolDown: 260),
                        new Starfall(Starfall.Area.Players, 12, 2, 120, new Cooldown(1000, 200), color: 0xFFFFB040, fillMs: 1100),
                        new Shoot(12, 5, shootAngle: 13, projectileIndex: 0, predictive: 0.3, coolDown: 1200),
                        new TimedTransition(3600, "Burning streak")
                        ),
                    new State("Burning streak",
                        new DashAcross(5, 600, 2, 80),
                        new Shoot(13, 12, projectileIndex: 0, coolDown: 9000, coolDownOffset: 650),
                        new TimedTransition(1200, "Burning")
                        )
                    ),
                new DropPortalOnDeath("Ice Cave Portal", 0.3)
                ),
            R2Quest("Potion of Attack", "Potion of Wisdom"))

        // ---------------------------------------------------------------- the Blightwood
        // the Horror is the whole wood: its roots come up in curling lines, its spores come down
        .Init("R2 Mycelial Horror",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Roots", "We felt you step on us. We felt EVERY step."),
                new State("Rooted",
                    new HpLessTransition(0.4, "Everywhere"),
                    new State("Roots",
                        R2Still(),
                        new BombPattern(5, new[] { 2.4 }, 1.4, 130, 0xFF8AE040, coolDown: 2400, turn: 15, delayMs: 1100),
                        new BombPattern(5, new[] { 4.6 }, 1.4, 130, 0xFF8AE040, coolDown: 2400, coolDownOffset: 300, startAngle: 16, turn: 15, delayMs: 1100),
                        new BombPattern(5, new[] { 6.8 }, 1.4, 130, 0xFF8AE040, coolDown: 2400, coolDownOffset: 600, startAngle: 32, turn: 15, delayMs: 1100),
                        new BombPattern(5, new[] { 9.0 }, 1.4, 130, 0xFF8AE040, coolDown: 2400, coolDownOffset: 900, startAngle: 48, turn: 15, delayMs: 1100),
                        new Shoot(12, 3, shootAngle: 14, projectileIndex: 0, predictive: 0.3, coolDown: 1400),
                        new TimedTransition(5600, "Spores")
                        ),
                    new State("Spores",
                        R2Hunt(0.35, 4),
                        new ShootTurning(13, 5, 72, 1, turn: 13, coolDown: 620),
                        new Starfall(Starfall.Area.Players, 13, 2.6, 100, new Cooldown(1600, 300), color: 0xFFE864A8, fillMs: 1200,
                            effect: ConditionEffectIndex.Sick, effectMs: 2500),
                        new KeepMinions("R2 Spore Puff", 3, 1500),
                        new TimedTransition(5000, "Roots")
                        )
                    ),
                new State("Everywhere",
                    new Taunt("We are many. We are one. WE ARE EVERYWHERE."),
                    new Flash(0x8AE040, 0.25, 8),
                    R2Hunt(0.45, 3),
                    new ShootTurning(13, 4, 90, 2, turn: 12, coolDown: 380),
                    new ShootTurning(13, 3, 120, 1, turn: -17, coolDown: 760),
                    new BombPattern(5, new[] { 2.4, 4.6 }, 1.4, 130, 0xFF8AE040, coolDown: 2600, turn: 20, delayMs: 1100),
                    new BombPattern(5, new[] { 6.8, 9.0 }, 1.4, 130, 0xFF8AE040, coolDown: 2600, coolDownOffset: 500, startAngle: 30, turn: 20, delayMs: 1100)
                    ),
                new DropPortalOnDeath("Toxic Sewers Portal", 0.3)
                ),
            R2Quest("Potion of Vitality", "Potion of Defense"))
        // the Rotcap grows fairy rings: stand inside one or outside it, never on it
        .Init("R2 Rotcap Elder",
            new State(
                R2Waiting("Muttering", "Eh? Speak up. I've moss in my ears."),
                new State("Grumbling",
                    new HpLessTransition(0.4, "Grandfather's temper"),
                    new State("Muttering",
                        R2Hunt(0.45, 4),
                        new Shoot(12, 3, shootAngle: 26, projectileIndex: 0, predictive: 0.3, coolDown: 1200),
                        new ShootTurning(12, 6, 60, 2, turn: 14, coolDown: 900),
                        new TimedTransition(4800, "Small ring")
                        ),
                    new State("Small ring",
                        R2Still(),
                        new BombPattern(10, new[] { 3.4 }, 1.5, 130, 0xFFF07838, coolDown: 9000, delayMs: 1200),
                        new Shoot(13, 8, projectileIndex: 1, rotateAngle: 22, coolDown: 1400),
                        new TimedTransition(1700, "Great ring")
                        ),
                    new State("Great ring",
                        new BombPattern(18, new[] { 6.6 }, 1.5, 130, 0xFFF07838, coolDown: 9000, delayMs: 1200),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1200),
                        new TimedTransition(1700, "Ring and ring")
                        ),
                    new State("Ring and ring",
                        new Taunt(0.4, "Round and round the old stump goes!") { Chat = false },
                        new BombPattern(6, new[] { 2.0 }, 1.5, 130, 0xFFF07838, coolDown: 9000, delayMs: 1200),
                        new BombPattern(14, new[] { 5.2 }, 1.5, 130, 0xFFF07838, coolDown: 9000, delayMs: 1200),
                        new BombPattern(22, new[] { 8.6 }, 1.5, 130, 0xFFF07838, coolDown: 9000, delayMs: 1200),
                        new TimedTransition(2000, "Muttering")
                        )
                    ),
                new State("Grandfather's temper",
                    new Taunt("OFF my lawn! Back to the SOIL with you!"),
                    new Flash(0xE0FF70, 0.25, 8),
                    R2Hunt(0.8, 2.5),
                    new Shoot(12, 5, shootAngle: 18, projectileIndex: 0, coolDown: 1100),
                    new ShootTurning(12, 5, 72, 2, turn: 15, coolDown: 520),
                    new BombPattern(10, new[] { 3.6 }, 1.5, 130, 0xFFF07838, coolDown: 3000, delayMs: 1200),
                    new BombPattern(18, new[] { 7.0 }, 1.5, 130, 0xFFF07838, coolDown: 3000, coolDownOffset: 1500, delayMs: 1200)
                    ),
                new DropPortalOnDeath("Toxic Sewers Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Vitality"))

        // ---------------------------------------------------------------- the Frozen Barrow
        // the Colossus throws the barrow at you in rows, then brings his fist down and it all jumps
        .Init("R2 Barrow Colossus",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Standing guard", "The barrow holds. I hold it."),
                new State("Frozen",
                    new HpLessTransition(0.4, "Calving"),
                    new State("Standing guard",
                        R2Hunt(0.4, 4),
                        new ShootFormation(14, 1, new[] { 0, -1.6, 0.6, 0, 0, 1.6 }, 0, coolDown: 1700),
                        new Shoot(13, 10, projectileIndex: 1, rotateAngle: 18, coolDown: 1700, coolDownOffset: 850),
                        new TimedTransition(5200, "Fist")
                        ),
                    new State("Fist",
                        new Taunt(0.4, "DOWN.", "Lie down. The ground is soft enough."),
                        new Flash(0x9AB4D4, 0.2, 5),
                        R2Hunt(0.3, 3),
                        new BombPattern(1, new[] { 0.0 }, 3.0, 150, 0xFF78C8E8, coolDown: 1900, delayMs: 1100, aimed: true),
                        new BombPattern(8, new[] { 5.5 }, 1.5, 120, 0xFF78C8E8, coolDown: 1900, coolDownOffset: 700, turn: 22.5, delayMs: 1100),
                        new Shoot(13, 12, projectileIndex: 2, coolDown: 1900, coolDownOffset: 1200),
                        new TimedTransition(5800, "Standing guard")
                        )
                    ),
                new State("Calving",
                    new Taunt("The glacier breaks. Let it bury you!"),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Flash(0xC8F4FF, 0.25, 8),
                    R2Hunt(0.5, 2.5),
                    new ShootFormation(14, 1, new[] { 0, -1.6, 0.6, 0, 0, 1.6 }, 0, coolDown: 1700),
                    new ShootTurning(14, 4, 90, 2, turn: 13, coolDown: 380),
                    new Starfall(Starfall.Area.Scatter, 9, 1.8, 130, new Cooldown(900, 200), perVolley: 2, color: 0xFF78C8E8, fillMs: 1200),
                    new KeepMinions("R2 Barrow Mummy", 2, 6000)
                    ),
                new DropPortalOnDeath("Ice Cave Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Vitality"))
        // the Packmother hunts as a pack does: round, in, away; then a whiteout with her wolves in it
        .Init("R2 Frostfang Packmother",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Circling", "*a growl, low enough to feel through your boots*"),
                new State("Hunting",
                    new HpLessTransition(0.5, "The pack's howl"),
                    new State("Circling",
                        R2Round(0.95, 5.5),
                        new Shoot(12, 3, shootAngle: 14, projectileIndex: 1, predictive: 0.4, coolDown: 1100),
                        new Shoot(12, 6, projectileIndex: 2, rotateAngle: 30, coolDown: 1500),
                        new TimedTransition(3600, "Pouncing")
                        ),
                    new State("Pouncing",
                        new Flash(0x9FE8FF, 0.15, 3),
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.2, 13, coolDown: 900)),
                        new Shoot(3, 4, shootAngle: 18, projectileIndex: 0, coolDown: 400),
                        new TimedTransition(2400, "Breath of ice")
                        ),
                    new State("Breath of ice",
                        R2Shy(0.9, 5),
                        new ShootTurning(13, 3, 9, 1, startAngle: -27, turn: 9, coolDown: 250, aimed: true),
                        new TimedTransition(1800, "Circling")
                        )
                    ),
                new State("The pack's howl",
                    new Taunt("*a howl that rattles the ice. It is answered*"),
                    R2Shielded(),
                    R2Still(),
                    new SpawnRing("R2 Frostfang Wolf", 3, 5),
                    new Shoot(13, 14, projectileIndex: 1, coolDown: 9000, coolDownOffset: 400),
                    new TimedTransition(1800, "Whiteout")
                    ),
                new State("Whiteout",
                    new Flash(0xF0FCFF, 0.3, 8),
                    new State("In the snow",
                        R2Round(1.2, 5),
                        new ShootTurning(13, 4, 90, 2, turn: 17, coolDown: 360),
                        new BombPattern(6, new[] { 3.0, 7.0 }, 1.5, 120, 0xFFA4DCF4, coolDown: 2000, turn: 30, delayMs: 1100),
                        new TimedTransition(3400, "Out of the snow")
                        ),
                    new State("Out of the snow",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.5, 13, coolDown: 750)),
                        new Shoot(3, 5, shootAngle: 16, projectileIndex: 0, coolDown: 400),
                        new Shoot(13, 10, projectileIndex: 1, coolDown: 1200),
                        new TimedTransition(2600, "In the snow")
                        )
                    ),
                new DropPortalOnDeath("Ice Cave Portal", 0.3)
                ),
            R2Quest("Potion of Speed", "Potion of Dexterity"));
    }
}
