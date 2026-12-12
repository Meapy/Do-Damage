using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ OceanTrench = () => OceanTrenchBehaviours(Behav(), false);
        private _ ElderOceanTrench = () => OceanTrenchBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor OceanTrenchBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("Coral Gift"),  //credits to GhostMaree, ???
                new State(
                    new State("Texture1",
                        new SetAltTexture(1),
                        new TimedTransition(500, "Texture2")
                        ),
                    new State("Texture2",
                        new SetAltTexture(2),
                        new TimedTransition(500, "Texture0")
                        ),
                    new State("Texture0",
                        new SetAltTexture(0),
                        new TimedTransition(500, "Texture1")
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Coral Juice", 0.3),
                    new ItemLoot("Potion of Mana", 0.04),
                    new ItemLoot("Coral Bow", 0.01),
                    new ItemLoot("Coral Venom Trap", 0.01),
                    new ItemLoot("Coral Silk Armor", 0.04),
                    new ItemLoot("Coral Ring", 0.04)
                    ), Elder("Coral Gift"))

            .Init(E("Coral Bomb Big"),
                new State(
                    new State("Spawning",
                        new TossObject(N("Coral Bomb Small"), 1, angle: 30, coolDown: Cd(500)),
                        new TossObject(N("Coral Bomb Small"), 1, angle: 90, coolDown: Cd(500)),
                        new TossObject(N("Coral Bomb Small"), 1, angle: 150, coolDown: Cd(500)),
                        new TossObject(N("Coral Bomb Small"), 1, angle: 210, coolDown: Cd(500)),
                        new TossObject(N("Coral Bomb Small"), 1, angle: 270, coolDown: Cd(500)),
                        new TossObject(N("Coral Bomb Small"), 1, angle: 330, coolDown: Cd(500)),
                        new TimedTransition(500, "Attack")
                        ),
                    new State("Attack",
                        new Shoot(4.4, count: 5, fixedAngle: 0, shootAngle: 70),
                        new Suicide()
                        )
                    ), Elder("Coral Bomb Big"))
            .Init(E("Coral Bomb Small"),
                new State(
                    new Shoot(3.8, count: 5, fixedAngle: 0, shootAngle: 70),
                    new Suicide()
                    ), Elder("Coral Bomb Small"))
            .Init(E("Deep Sea Beast"),
                new State(
                    new ChangeSize(11, 100),
                    new Prioritize(
                        new StayCloseToSpawn(0.2, 2),
                        new Follow(0.2, acquireRange: 4, range: 1)
                        ),
                    new Shoot(1.8, count: 1, projectileIndex: 0, coolDown: Cd(1000)),
                    new Shoot(2.5, count: 1, projectileIndex: 1, coolDown: Cd(1000)),
                    new Shoot(3.3, count: 1, projectileIndex: 2, coolDown: Cd(1000)),
                    new Shoot(4.2, count: 1, projectileIndex: 3, coolDown: Cd(1000))
                    ), Elder("Deep Sea Beast"))
            .Init(E("Thessal the Mermaid Goddess"),
                new State(
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Ocean Trench Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    // the Elder version gains less health per extra player: its base is far higher
                    new ScaleHP2(elder ? 15 : 20),
                    new TransformOnDeath(N("Thessal the Mermaid Goddess Wounded"), probability: 0.1),
                    new TransformOnDeath(N("Thessal Dropper")),
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new State("Start",
                        new Prioritize(
                            new Wander(0.3),
                            new Follow(0.3, acquireRange: 10, range: 2)
                            ),
                        new EntityNotExistsTransition(N("Deep Sea Beast"), 20, "Spawning Deep"),
                        new HpLessTransition(1, "Attack1")
                        ),
                    new State("Main",
                        new Prioritize(
                            new Wander(0.3),
                            new Follow(0.3, acquireRange: 10, range: 2)
                            ),
                        new TimedTransition(0, "Attack1")
                        ),
                    new State("Main 2",
                        new Prioritize(
                            new Wander(0.3),
                            new Follow(0.3, acquireRange: 10, range: 2)
                            ),
                        new TimedTransition(0, "Attack2")
                        ),
                    new State("Spawning Bomb",
                        new TossObject(N("Coral Bomb Big"), angle: 45),
                        new TossObject(N("Coral Bomb Big"), angle: 135),
                        new TossObject(N("Coral Bomb Big"), angle: 225),
                        new TossObject(N("Coral Bomb Big"), angle: 315),
                        new TimedTransition(1000, "Main")
                        ),
                    new State("Spawning Bomb Attack2",
                        new TossObject(N("Coral Bomb Big"), angle: 45),
                        new TossObject(N("Coral Bomb Big"), angle: 135),
                        new TossObject(N("Coral Bomb Big"), angle: 225),
                        new TossObject(N("Coral Bomb Big"), angle: 315),
                        new TimedTransition(1000, "Attack2")
                        ),
                    new State("Spawning Deep",
                        new TossObject(N("Deep Sea Beast"), 14, angle: 0, coolDownOffset: 0),
                        new TossObject(N("Deep Sea Beast"), 14, angle: 90, coolDownOffset: 0),
                        new TossObject(N("Deep Sea Beast"), 14, angle: 180, coolDownOffset: 0),
                        new TossObject(N("Deep Sea Beast"), 14, angle: 270, coolDownOffset: 0),
                        new TimedTransition(1000, "Start")
                        ),
                    new State("Attack1",
                        new HpLessTransition(0.5, "Attack2"),
                        //new TimedTransition(3000, "Trident", randomized: true),
                        new TimedTransition(3000, "Yellow Wall", randomized: true),
                        new TimedTransition(3000, "Super Trident", randomized: true),
                        new TimedTransition(3000, "Thunder Swirl", randomized: true),
                        new TimedTransition(3000, "Spawning Bomb", randomized: true)
                        ),
                    new State("Thunder Swirl",
                        new Shoot(8.8, count: 8, shootAngle: 360 / 8, projectileIndex: 0),
                        new TimedTransition(500, "Thunder Swirl 2")
                        ),
                    new State("Thunder Swirl 2",
                        new Shoot(8.8, count: 8, shootAngle: 360 / 8, projectileIndex: 0),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(500, "Thunder Swirl 3")
                        ),
                    new State("Thunder Swirl 3",
                        new Shoot(8.8, count: 8, shootAngle: 360 / 8, projectileIndex: 0),
                        new TimedTransition(100, "Main")
                        ),
                    new State("Thunder Swirl Attack2",
                        new Shoot(8.8, count: 16, shootAngle: 360 / 16, projectileIndex: 0),
                        new TimedTransition(500, "Thunder Swirl 2 Attack2")
                        ),
                    new State("Thunder Swirl 2 Attack2",
                        new Shoot(8.8, count: 16, shootAngle: 360 / 16, projectileIndex: 0),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(500, "Thunder Swirl 3 Attack2")
                        ),
                    new State("Thunder Swirl 3 Attack2",
                        new Shoot(8.8, count: 16, shootAngle: 360 / 16, projectileIndex: 0),
                        new TimedTransition(100, "Main 2")
                        ),
                    //new State("Trident",
                    //new Shoot(21, count: 8, shootAngle: 360 / 4, projectileIndex: 1),
                    //new TimedTransition(100, "Start")
                    //),
                    new State("Super Trident",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 0),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 90),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 180),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 270),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(250, "Super Trident 2")
                        ),
                    new State("Super Trident 2",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 45),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 135),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 225),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 315),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(100, "Main")
                        ),
                    new State("Super Trident Attack2",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 0),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 90),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 180),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 270),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(250, "Super Trident 2 Attack2")
                        ),
                    new State("Super Trident 2 Attack2",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 45),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 135),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 225),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 315),
                        new TimedTransition(250, "Super Trident 3 Attack2")
                        ),
                    new State("Super Trident 3 Attack2",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 0),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 90),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 180),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 270),
                        new TossObject(N("Coral Bomb Big")),
                        new TimedTransition(250, "Super Trident 4 Attack2")
                        ),
                    new State("Super Trident 4 Attack2",
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 45),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 135),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 225),
                        new Shoot(21, count: 2, shootAngle: 25, projectileIndex: 2, angleOffset: 315),
                        new TimedTransition(100, "Main 2")
                        ),
                    new State("Yellow Wall",
                        new Flash(0xFFFF00, .1, 15),
                        new Prioritize(
                            new StayCloseToSpawn(0.3, 1)
                            ),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(500, "Yellow Wall 2")
                        ),
                    new State("Yellow Wall 2",
                        new Flash(0xFFFF00, .1, 15),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(500, "Yellow Wall 3")
                        ),
                    new State("Yellow Wall 3",
                        new Flash(0xFFFF00, .1, 15),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(100, "Main")
                        ),
                    new State("Yellow Wall Attack2",
                        new Flash(0xFFFF00, .1, 15),
                        new Prioritize(
                            new StayCloseToSpawn(0.3, 1)
                            ),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(500, "Yellow Wall 2 Attack2")
                        ),
                    new State("Yellow Wall 2 Attack2",
                        new Flash(0xFFFF00, .1, 15),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(500, "Yellow Wall 3 Attack2")
                        ),
                    new State("Yellow Wall 3 Attack2",
                        new Flash(0xFFFF00, .1, 15),
                        new Shoot(18, count: 30, fixedAngle: 6, projectileIndex: 3),
                        new TimedTransition(100, "Main 2")
                        ),
                    new State("Attack2",
                        //new TimedTransition(500, "Trident", randomized: true),
                        new TimedTransition(500, "Yellow Wall Attack2", randomized: true),
                        new TimedTransition(500, "Super Trident Attack2", randomized: true),
                        new TimedTransition(500, "Thunder Swirl Attack2", randomized: true),
                        new TimedTransition(500, "Spawning Bomb", randomized: true)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Coral Bow", 0.01),
                    new ItemLoot("Coral Venom Trap", 0.005),
                    new ItemLoot("Coral Silk Armor", 0.01),
                    new ItemLoot("Coral Ring", 0.01),
                    new ItemLoot("Ocean Trench Key", 0.01, 0, 0.03)
                    ),
                new Threshold(0.02,
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Potion of Wisdom", 0.5)
                    ),
                new Threshold(.005,
                    new ItemLoot("Lil' Thessal Generator", elder ? 0.02 : 0.01),
                    new ItemLoot("Sea Mare Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Shark Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Sea Horse Generator", elder ? 0.03 : 0.015)
                    ),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                ), Elder("Thessal the Mermaid Goddess"),
                ElderLoot(0.01, new ItemLoot("Elder Ocean Trench Key", 0.01)))
            .Init(E("Thessal Dropper"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new TransformOnDeath("Ocean Vent"),
                    new State("Idle",
                        new EntityNotExistsTransition(N("Thessal the Mermaid Goddess"), 100, "Suicide")
                        ),
                    new State("Suicide",
                        new Suicide()
                        )), Elder("Thessal Dropper"))
            .Init(E("Thessal the Mermaid Goddess Wounded"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    // the question's transitions live in its own state, so they end with it
                    new State("Question",
                        new Taunt("Is King Alexander alive?"),
                        new PlayerTextTransition("Prize", "He lives and reigns and conquers the world"),
                        new PlayerTextTransition("Prize", "He lives and reigns and conquers the world."),
                        new TimedTransition(12000, "Fail"),
                        new State("Texture1",
                            new SetAltTexture(1),
                            new TimedTransition(250, "Texture2")
                            ),
                        new State("Texture2",
                            new SetAltTexture(0),
                            new TimedTransition(250, "Texture1")
                            )
                        ),
                    new State("Prize",
                        new Taunt("Thank you kind sailor."),
                        new TossObject(N("Coral Gift"), range: 5, angle: 45),
                        new TossObject(N("Coral Gift"), range: 5, angle: 135),
                        new TossObject(N("Coral Gift"), range: 5, angle: 235),
                        new TimedTransition(0, "Suicide")
                        ),
                    // a wrong answer, or none, is punished: six seconds of tridents, walls and coral bombs
                    new State("Fail",
                        new Taunt("You speak LIES!!!"),
                        new TimedTransition(400, "Rage")
                        ),
                    new State("Rage",
                        new Shoot(15, count: 15, shootAngle: 24, projectileIndex: 3, fixedAngle: 0, coolDown: 1600),
                        new Shoot(15, count: 15, shootAngle: 24, projectileIndex: 0, fixedAngle: 12, coolDown: 1600, coolDownOffset: 800),
                        new Shoot(15, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 100, coolDown: 1200),
                        new Shoot(15, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 80, coolDown: 1200),
                        new Shoot(15, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 55, coolDown: 1200, coolDownOffset: 600),
                        new Shoot(15, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 35, coolDown: 1200, coolDownOffset: 600),
                        new TossObject(N("Coral Bomb Big"), 18, coolDown: 1600),
                        new TossObject(N("Coral Bomb Big"), 15, angle: 45, coolDown: 1000),
                        new TossObject(N("Coral Bomb Big"), 15, angle: 135, coolDown: 1000),
                        new TossObject(N("Coral Bomb Big"), 15, angle: 225, coolDown: 1000),
                        new TossObject(N("Coral Bomb Big"), 15, angle: 315, coolDown: 1000),
                        new TimedTransition(6000, "Suicide")
                        ),
                    new State("Suicide",
                        new Suicide()
                        )
                    ), Elder("Thessal the Mermaid Goddess Wounded"))
            .Init(E("Fishman Warrior"),
                new State(
                    new State("Start",
                        new Prioritize(
                            new Follow(0.6, acquireRange: 9, range: 2)
                            ),
                        new Orbit(1, 5, 9, target: null),
                        new Shoot(9, 3, projectileIndex: 0, shootAngle: 10, coolDown: Cd(500)),
                        new Shoot(9, count: 6, fixedAngle: 0, projectileIndex: 2, coolDown: Cd(2000)),
                        new NoPlayerWithinTransition(9, "Range Shoot")
                        ),
                    new State("Range Shoot",
                        new Prioritize(
                            new StayCloseToSpawn(0.2, 3),
                            new Wander(0.3)
                            ),
                        new Shoot(12, 1, projectileIndex: 1, coolDownOffset: 250),
                        new PlayerWithinTransition(9, "Start")
                        )), Elder("Fishman Warrior"))
            .Init(E("Fishman"),
                new State(
                    new Prioritize(
                        new Follow(0.7, acquireRange: 9, range: 1)
                        ),
                    new Shoot(9, count: 1, projectileIndex: 1, coolDown: Cd(2000)),
                    new Shoot(9, 1, projectileIndex: 0, coolDownOffset: 250),
                    new Shoot(9, 3, projectileIndex: 0, shootAngle: 10, coolDownOffset: 500)
                    ), Elder("Fishman"))
            .Init(E("Sea Mare"),
                new State(
                    new Charge(2.0, 8, 4000),
                    new Wander(0.4),
                    new State("Shoot 1",
                        new Shoot(9, count: 3, projectileIndex: 1, coolDown: Cd(500)),
                        new TimedTransition(5000, "Shoot 2")
                        ),
                    new State("Shoot 2",
                        new Shoot(10, count: 8, shootAngle: 10, projectileIndex: 0, coolDownOffset: 500),
                        new Shoot(10, count: 8, shootAngle: 10, angleOffset: 45, projectileIndex: 0, coolDownOffset: 1000),
                        new Shoot(10, count: 8, shootAngle: 10, angleOffset: 135, projectileIndex: 0, coolDownOffset: 1500),
                        new TimedTransition(3000, "Shoot 1")
                        )
                    ), Elder("Sea Mare"))
            .Init(E("Sea Horse"),
                new State(
                    new Orbit(0.2, 2, acquireRange: 10, target: N("Sea Mare")),
                    new Wander(0.2),
                    new State("Shoot 1",
                        new Shoot(9, count: 1, projectileIndex: 0, coolDownOffset: 250),
                        new Shoot(9, count: 2, shootAngle: 5, projectileIndex: 0, coolDownOffset: 500),
                        new Shoot(9, count: 3, shootAngle: 5, projectileIndex: 0, coolDownOffset: 750)
                        )
                    ), Elder("Sea Horse"))
            .Init(E("Giant Squid"),
                new State(
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(100)),
                    new Follow(0.8, acquireRange: 12, range: 1),
                    new State("Toss",
                        new TossObject(N("Ink Bubble")),
                        new TimedTransition(100, "Toss 2")
                        ),
                    new State("Toss 2",
                        new TossObject(N("Ink Bubble")),
                        new TimedTransition(100, "Attack 1")
                        ),
                    new State("Attack 1",
                        new Shoot(10, 4, shootAngle: 15, projectileIndex: 1, coolDown: Cd(250)),
                        new TimedTransition(20000, "Toss")
                        )
                    ), Elder("Giant Squid"))
            .Init(E("Ink Bubble"),
                new State(
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(100))
                    ), Elder("Ink Bubble"))
            .Init(E("Sea Slurp Home"),
                new State(
                    new Spawn(N("Grey Sea Slurp"), maxChildren: 8, initialSpawn: 0.5)
                    ), Elder("Sea Slurp Home"))
            .Init(E("Grey Sea Slurp"),
                new State(
                    new StayCloseToSpawn(0.5, 10),
                    new State("Shoot and Move",
                        new Prioritize(
                            new Follow(0.3, acquireRange: 10, range: 4),
                            new Wander(0.2)
                            ),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: Cd(300)),
                        new TimedTransition(900, "Wall Shoot")
                        ),
                    new State("Wall Shoot",
                        new Shoot(8, 6, projectileIndex: 1, fixedAngle: 2, coolDown: Cd(750)),
                        new TimedTransition(1500, "Shoot and Move")
                        )
                    ), new ItemLoot("Sea Slurp Generator", elder ? 0.015 : 0.01), Elder("Grey Sea Slurp"));
        }
        //.Init("Ocean Vent", new State(new RestoresBreathBehavior()));
    }
}
