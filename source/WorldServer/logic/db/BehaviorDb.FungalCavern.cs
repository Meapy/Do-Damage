using System;
using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Fungal Cavern (RealmEye): break 25 of the Cavern Crystals around the caves to power the
        // Dwarf Miner's drill; it then drills through the wall to the round chamber at the north-east
        // while six mushroom war bands pour out of the alcoves beside it, and behind the wall waits the
        // Crystal Worm Mother. The map places the crystals, the drill, its wall and the Mother
        // (2026-11-13). The leaders of the six mushroom families drop the tribes' gear; the Mother
        // drops the dungeon's best.
        private _ FungalCavern = () => Behav()
        #region The mushroom war bands and the cave crawlers
        // as Exalted Sanctum fights them (AGPL-3.0, as this repository; its
        // BehaviorDb.FungalCavern.cs, with FungalFights.cs); our health and loot
        .Init("GC Mushroom Slammer Melee",
            new State(
                new Prioritize(new Follow(Gc(4.0), 12, 0.3), new Wander(Gc(1.0))),
                new FungalSlam(2.0, 200, FungalOrange, 1600),
                new FungalSlam(2.5, 160, FungalAmber, 1600, 400),
                new FungalSlam(3.0, 120, FungalGold, 1600, 800)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Slammer Mage",
            new State(
                new Prioritize(new Follow(Gc(2.5), 12, 3), new Wander(Gc(1.0))),
                new FungalLob(3, 150, FungalGold, -3.0, 1.5, 1800, 0),
                new FungalLob(3, 100, FungalOrange, 0, 0, 1800, 600),
                new FungalLob(3, 150, FungalAmber, 2.1, 0, 1800, 1200)
                ),
            new ItemLoot("Magic Potion", 0.05)
            )
        .Init("GC Mushroom Circler Melee",
            new State(
                new Prioritize(new StayBack(Gc(2.15), 3), new Follow(Gc(2.15), 13, 6), new Wander(Gc(2.15))),
                new Shoot(12.4, 2, 12, 2, coolDown: 2400),
                new FungalDash(8.25, 3.3, 2400, 0, 12.4),
                new Shoot(12.4, 3, 8, 0, coolDownOffset: 1200, coolDown: 2400)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Circler Mage",
            new State(
                new State("Ring",
                    new Swirl(Gc(2.75), 1.1, 23, false),
                    new ShootTurning(23, 5, 72, 0, turn: 76, coolDown: 600),
                    new TimedTransition(2400, "Keep")
                    ),
                new State("Keep",
                    new Prioritize(new StayBack(Gc(2.75), 10), new Follow(Gc(7.0), 20, 13)),
                    new Shoot(13, 5, 30, 0, coolDown: 800),
                    new TimedTransition(5400, "Ring")
                    )
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("GC Mushroom Passive Melee",
            new State(
                new Prioritize(new Follow(Gc(4.25), 11.5, 1), new Wander(Gc(2.0))),
                new FungalBurst(0, 3, 15, 5, 200, 90, 3200, 0, 9, true)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Passive Mage",
            new State(
                new Prioritize(new StayBack(Gc(1.5), 6), new Follow(Gc(1.5), 12, 8), new Wander(Gc(1.0))),
                new Shoot(12, 2, 40, 0, coolDown: 1600),
                new Shoot(12, 2, 40, 1, coolDown: 1600),
                new Shoot(12, 2, 40, 2, coolDown: 1600),
                new Shoot(12, 2, 40, 3, coolDown: 1600),
                new Shoot(12, 2, 40, 4, coolDown: 1600)
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("GC Mushroom Coward Melee",
            new State(
                new State("In", new Follow(Gc(4.0), 12, 4), new PlayerWithinTransition(5, "Burst")),
                new State("Burst",
                    new Shoot(8, 6, 12, 2, coolDown: 9999),
                    new Shoot(8, 4, 15, 1, coolDownOffset: 400, coolDown: 9999),
                    new Shoot(8, 3, 20, 0, coolDownOffset: 800, coolDown: 9999),
                    new TimedTransition(1000, "Off")
                    ),
                new State("Off", new StayBack(Gc(4.0), 10), new TimedTransition(1500, "Wait")),
                new State("Wait", new TimedTransition(3500, "In"))
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Coward Mage",
            new State(
                new Prioritize(new StayBack(Gc(1.0), 8), new Follow(Gc(1.0), 14, 8)),
                new Shoot(13.6, 1, 0, 0, coolDown: 400),
                new Shoot(13.6, 5, 18, 1, coolDown: 1000)
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("GC Mushroom Charger Melee",
            new State(
                new Prioritize(new Follow(Gc(5.75), 10, 1), new Wander(Gc(2.0))),
                new Shoot(8, 1, 0, 0, coolDown: 1000),
                new Shoot(8, 2, 20, 1, coolDown: 1000),
                new Shoot(8, 2, 40, 2, coolDown: 1000)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Charger Mage",
            new State(
                new Wander(Gc(1.0)),
                new FungalFlash(FungalRed, 0.2, 2, 1800),
                new FungalLine(0, 4, 0.5, 1800, 400, 11.7),
                new FungalDash(10, 6.75, 1800, 1000, 11.7)
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        .Init("GC Mushroom Spiral Melee",
            new State(
                new Prioritize(new Follow(Gc(3.5), 12, 1), new Wander(Gc(1.0))),
                new ShootTurning(10, 1, 0, 0, turn: 30, coolDown: 150)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Mushroom Spiral Mage",
            new State(
                new Wander(Gc(1.0)),
                new ShootTurning(10, 3, 120, 1, turn: 12, coolDown: 300),
                new ShootTurning(10, 3, 120, 0, turn: -20, coolDown: 900)
                ),
            new ItemLoot("Magic Potion", 0.03)
            )
        // theirs also fires a projectile 0 it doesn't have
        .Init("GC Cavecrawler Bat",
            new State(
                new Prioritize(new Follow(Gc(3.0), 12, 1), new Wander(Gc(1.5))),
                new Shoot(12, 1, 0, 1, coolDown: 800)
                ),
            new ItemLoot("Health Potion", 0.03)
            )
        .Init("GC Cavecrawler Webslinger",
            new State(
                new State("Threads", new Wander(Gc(1.0)), new Shoot(12, 3, 60, 0, coolDown: 600), new TimedTransition(6000, "Flash")),
                new State("Flash", new FungalFlash(FungalRed, 0.2, 1, 9999), new TimedTransition(200, "Lunge")),
                new State("Lunge",
                    new FungalDash(8.8, 5.3, 9999, 0, 12),
                    new ShootTurning(12, 3, 60, 1, startAngle: -40, turn: -40, coolDown: 200),
                    new TimedTransition(2200, "Threads")
                    )
                ),
            new ItemLoot("Magic Potion", 0.05)
            )
        #endregion

        #region The mushroom families' leaders
        // each turns, untouchable, at a share of its health ("Shift") and fights on harder; a big
        // hit lifts it back to that share first (TheatreHold), so it doesn't skip the turn
        // Mushroom Berserker (green): lunges, then rages with rings
        .Init("GC Mushroom Charger Leader",
            new State(
                new State("Lunging",
                    new FungalFlash(FungalRed, 0.25, 4, 2400),
                    new FungalDash(6.8, 4, 2400, 1000, 12),
                    new Shoot(12, 2, 60, 0, coolDownOffset: 1000, coolDown: 2400),
                    new Shoot(12, 3, 15, 1, coolDownOffset: 1400, coolDown: 2400),
                    new HpLessTransition(0.5, "Shift")
                    ),
                FungalShift(2000, "Rage", 0.5),
                new State("Rage",
                    new FungalFlash(FungalRed, 0.2, 2, 1200),
                    new Shoot(12, 12, 30, 2, coolDownOffset: 400, coolDown: 1200),
                    new Shoot(12, 2, 60, 0, coolDownOffset: 400, coolDown: 2400),
                    new FungalDash(6.8, 4, 1200, 800, 12)
                    )
                ),
            MushroomLeaderLoot()
            )
        // Mushroom Chieftain (brown): turning rings, then chases with blasts and slams
        .Init("GC Mushroom Slammer Leader",
            new State(
                new State("Calm",
                    new Prioritize(new StayCloseToSpawn(Gc(1.25), 1), new Wander(Gc(1.25))),
                    new ShootTurning(26, 4, 90, 1, turn: 22.5, coolDown: 600),
                    new ShootTurning(26, 5, 72, 3, turn: -36, coolDown: 800),
                    new Shoot(12, 5, 40, 2, coolDown: 1200),
                    new HpLessTransition(0.5, "Shift")
                    ),
                FungalShift(400, "Rage", 0.5),
                new State("Rage",
                    new Prioritize(new Follow(Gc(4.0), 14, 0.5), new Wander(Gc(1.0))),
                    new State("Three", new Shoot(14, 3, 18, 0, coolDown: 9999), new TimedTransition(400, "Four")),
                    new State("Four", new Shoot(14, 4, 18, 0, coolDown: 9999), new TimedTransition(400, "Five")),
                    new State("Five", new Shoot(14, 5, 18, 0, coolDown: 9999), new TimedTransition(800, "Slams")),
                    new State("Slams",
                        new FungalSlam(2, 300, FungalOrange, 9999),
                        new FungalSlam(3, 300, FungalOrange, 9999, 400),
                        new FungalSlam(4, 300, FungalOrange, 9999, 800),
                        new TimedTransition(1200, "Three")
                        )
                    )
                ),
            MushroomLeaderLoot()
            )
        // Mushroom Keeper (red): a fan that opens and closes, then runs you down and blasts
        .Init("GC Mushroom Circler Leader",
            new State(
                new State("Calm",
                    new Follow(Gc(0.75), 16, 1),
                    new FungalSwing(0, 4, new double[] { 56, 56, 48, 40, 32, 24, 16, 8, 0, 0, 8, 16, 24, 32, 40, 48 }, 400),
                    new ShootTurning(27, 3, 120, 1, turn: 40, coolDown: 1600),
                    new HpLessTransition(0.6, "Shift")
                    ),
                FungalShift(2000, "Charge", 0.6),
                new State("Charge",
                    new ShootTurning(27, 3, 120, 1, turn: 40, coolDown: 1600),
                    new State("Run", new Follow(Gc(8.0), 16, 0.7), new TimedTransition(2600, "Blast")),
                    new State("Blast",
                        new FungalFlash(FungalRed, 0.4, 1, 9999),
                        new FungalSlam(3.5, 200, FungalRed, 9999, 400),
                        new FungalSlam(3.5, 200, FungalRed, 9999, 1000),
                        new TimedTransition(1200, "Run")
                        )
                    )
                ),
            MushroomLeaderLoot()
            )
        // Mushroom Guardian (blue): a slow-turning spray that speeds up
        .Init("GC Mushroom Passive Leader",
            new State(
                new Follow(Gc(0.9), 11, 1),
                new State("Calm",
                    new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 400),
                    new Shoot(12, 3, 120, 1, coolDown: 1600),
                    new HpLessTransition(0.4, "Shift")
                    ),
                FungalShift(2000, "Fast", 0.4, new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 200)),
                new State("Fast",
                    new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 200),
                    new Shoot(12, 3, 120, 1, coolDown: 1200)
                    )
                ),
            MushroomLeaderLoot()
            )
        // Mushroom Sorcerer (yellow): keeps away; rings growing and shrinking, then a spiral and waves
        .Init("GC Mushroom Coward Leader",
            new State(
                new Prioritize(new StayBack(Gc(1.0), 8), new Follow(Gc(1.0), 14, 8)),
                new State("Rings",
                    new State("R6", new Shoot(12, 6, 60, 0, coolDown: 800), new TimedTransition(1600, "R9")),
                    new State("R9", new Shoot(12, 9, 40, 0, coolDown: 800), new TimedTransition(1600, "R12")),
                    new State("R12", new Shoot(12, 12, 30, 0, coolDown: 800), new TimedTransition(1600, "R9b")),
                    new State("R9b", new Shoot(12, 9, 40, 0, coolDown: 800), new TimedTransition(1600, "R6")),
                    new HpLessTransition(0.5, "Shift")
                    ),
                FungalShift(1500, "Spiral", 0.5, new ShootTurning(12, 8, 45, 1, turn: 15, coolDown: 300)),
                new State("Spiral", new ShootTurning(12, 8, 45, 2, turn: 15, coolDown: 300), new TimedTransition(2400, "Waves")),
                new State("Waves",
                    new Shoot(12, 3, 15, 3, coolDown: 1200),
                    new Shoot(12, 3, 15, 4, angleOffset: 40, coolDownOffset: 400, coolDown: 1200),
                    new Shoot(12, 3, 15, 5, angleOffset: -40, coolDownOffset: 800, coolDown: 1200)
                    )
                ),
            MushroomLeaderLoot()
            )
        // Mushroom Shaman (purple): a turning barrage, then three spirals
        .Init("GC Mushroom Spiral Leader",
            new State(
                new State("Barrage", new ShootTurning(12, 4, 90, 1, turn: 17, coolDown: 300), new HpLessTransition(0.5, "Shift")),
                FungalShift(1500, "Swirl", 0.5),
                new State("Swirl",
                    new ShootTurning(12, 6, 60, 3, turn: 10, coolDown: 800),
                    new ShootTurning(12, 6, 60, 4, startAngle: 20, turn: 10, coolDown: 800),
                    new ShootTurning(12, 6, 60, 5, startAngle: 40, turn: 10, coolDown: 800)
                    )
                ),
            MushroomLeaderLoot()
            )
        #endregion

        #region The worms
        .Init("GC Red Worm",
            new State(
                new StayCloseToSpawn(0.5, 8),
                new Wander(0.5),
                new Shoot(8, count: 1, projectileIndex: 0, coolDown: 1500),
                new Shoot(0, count: 4, shootAngle: 90, projectileIndex: 1, fixedAngle: 45, coolDown: 2500)
                ),
            new ItemLoot("Health Potion", 0.1)
            )
        // the map places loose worm segments; they act as turrets
        .Init("GC Red Worm Body",
            new State(
                new Shoot(6, count: 1, projectileIndex: 0, coolDown: 2000)
                )
            )
        .Init("GC Red Worm Tail",
            new State(
                new Shoot(6, count: 1, projectileIndex: 0, coolDown: 2000)
                )
            )
        #endregion

        #region The Cavern Crystals and the drill
        // 20 broken power the drill (RealmEye; fewer if the layout kept fewer); each bursts into
        // quieting shards
        .Init("GC Crystal",
            new State(
                new CountOnDeath("Cavern Crystals"),
                new TransformOnDeath("GC Destroyed Crystal Explo")
                ),
            new Threshold(0.01,
                new ItemLoot("Ring of Decades", 0.003),
                new ItemLoot("Greater Potion of Wisdom", 0.05)
                )
            )
        .Init("GC Destroyed Crystal Explo",
            new State(
                new State("Burst",
                    new Shoot(0, count: 12, shootAngle: 30, projectileIndex: 0, fixedAngle: 0, coolDown: 9999),
                    new TimedTransition(300, "Gone")
                    ),
                new State("Gone",
                    new Decay(0)
                    )
                )
            )
        // the drill before the wall, in the drill room (tools/dungeon_placements.py): it shows its
        // charge in five steps up to 20 crystals, and once full drills for 40 s while war bands come
        // out round the room, then breaks the wall (OpenGate)
        .Init("GC Drill Charge",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                new State("Charge0",
                    new WorldCountTransition("Cavern Crystals", Crystals, "Charge1", "GC Crystal", 0.2)
                    ),
                new State("Charge1",
                    new SetAltTexture(1),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Charge2", "GC Crystal", 0.4)
                    ),
                new State("Charge2",
                    new SetAltTexture(2),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Charge3", "GC Crystal", 0.6)
                    ),
                new State("Charge3",
                    new SetAltTexture(3),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Charge4", "GC Crystal", 0.8)
                    ),
                new State("Charge4",
                    new SetAltTexture(4),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Drilling", "GC Crystal", 1.0)
                    ),
                Drilling(),
                new State("Break",
                    new OpenGate("GC Drill Wall", 4),
                    new TimedTransition(1000, "Done")
                    ),
                new State("Done")
                )
            )
        // the Dwarf Miner beside it tells the players how it goes
        .Init("GC Drill Dwarf",
            new State(
                new State("Wait",
                    new PlayerWithinTransition(8, "Ask")
                    ),
                new State("Ask",
                    new Taunt("My drill needs power! Break the Cavern Crystals in these caves and she'll cut through that wall."),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Halfway", "GC Crystal", 0.5)
                    ),
                new State("Halfway",
                    new Taunt(true, "The drill's charging up nicely. Keep breaking those crystals!"),
                    new WorldCountTransition("Cavern Crystals", Crystals, "Go", "GC Crystal")
                    ),
                new State("Go",
                    new Taunt(true, "That's the lot! Stand back, she's starting up... and here come the mushrooms!"),
                    new TimedTransition(41000, "Open")
                    ),
                new State("Open",
                    new Taunt(true, "We're through! Whatever's in there, it's all yours."),
                    new TimedTransition(100, "Done")
                    ),
                new State("Done")
                )
            )
        #endregion

        #region The Crystal Worm Mother (RealmEye: a head, 15 body segments of which some are cracked
        // weak points, and a tail; seven phases, with her mate and her young in between)
        .Init("GC Boss",
            new State(
                new ScaleHP2(20),
                new SpawnWorm(1.3f, 0, WormMotherBody),
                // the second part of the Abandoned Mineshaft opens where she falls (RealmEye)
                new DropPortalOnDeath("Crystal Cave Portal", 1.0, xAdjustment: 2),
                new State("Idle",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new CircleArena(0.5, 11),
                    new PlayerWithinTransition(12, "P1")
                    ),
                // her cracked segments are all that can be hurt
                new State("P1",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The Crystal Worm Mother uncoils, her cracked segments glowing."),
                    new Order(40, "GC Boss Body", "Armored"),
                    new Order(40, "GC Boss Body Weakpoint", "Exposed"),
                    new Follow(0.35, 30, 3),
                    new Shoot(30, count: 5, shootAngle: 14, projectileIndex: 0, coolDown: 1500),
                    new EntitiesNotExistsTransition(40, "P1 Open", "GC Boss Body Weakpoint")
                    ),
                // Crystallised Water floods in from the chamber's edges at each turn of the fight
                new State("P1 Open",
                    new FloodArena("GC Worm Goop", 15.5),
                    new Follow(0.4, 30, 3),
                    new Shoot(30, count: 5, shootAngle: 14, projectileIndex: 0, coolDown: 1200),
                    new Shoot(30, count: 3, shootAngle: 20, projectileIndex: 1, coolDown: 1200, coolDownOffset: 600),
                    new HpLessTransition(0.8, "P2")
                    ),
                // she circles; two segments must break before her head is open again
                RingPhase("P2", 2, 1, "P2 Open"),
                new State("P2 Open",
                    new FloodArena("GC Worm Goop", 14.5),
                    new Order(40, "GC Boss Body", "Armored"),
                    new Follow(0.45, 30, 3),
                    new Shoot(30, count: 5, shootAngle: 14, projectileIndex: 0, coolDown: 1200),
                    new HpLessTransition(0.6, "P3")
                    ),
                // the Crystal Worm Father comes up in the middle; she can't be hurt while he fights
                new State("P3",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The ground shakes as the Crystal Worm Father rises!"),
                    new Order(40, "GC Boss Body", "Silent"),
                    new SpawnAtArenaCentre("GC Boss Support"),
                    new CircleArena(0.9, 11),
                    new Shoot(30, count: 2, shootAngle: 10, projectileIndex: 1, coolDown: 1600),
                    new State("P3 Father",
                        new TimedTransition(2000, "P3 Wait")
                        ),
                    new State("P3 Wait",
                        new EntitiesNotExistsTransition(60, "P3 Rest", "GC Boss Support")
                        )
                    ),
                new State("P3 Rest",
                    new FloodArena("GC Worm Goop", 13.5),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new CircleArena(0.6, 11),
                    new TimedTransition(3000, "P3 Ring")
                    ),
                RingPhase("P3 Ring", 4, 2, "P3 Open"),
                new State("P3 Open",
                    new Order(40, "GC Boss Body", "Armored"),
                    new Follow(0.5, 30, 3),
                    new Shoot(30, count: 6, shootAngle: 12, projectileIndex: 0, coolDown: 1100),
                    new HpLessTransition(0.4, "P4")
                    ),
                // the Crystal Worm Child: a worm of its own, its head open once its body is broken
                new State("P4",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "A Crystal Worm Child bursts from the floor!"),
                    new Order(40, "GC Boss Body", "Silent"),
                    new SpawnAtArenaCentre("GC Boss Child"),
                    new CircleArena(0.9, 11),
                    new Shoot(30, count: 3, shootAngle: 10, projectileIndex: 1, coolDown: 1600),
                    new State("P4 Child",
                        new TimedTransition(2000, "P4 Wait")
                        ),
                    new State("P4 Wait",
                        new EntitiesNotExistsTransition(60, "P4 Rest", "GC Boss Child")
                        )
                    ),
                new State("P4 Rest",
                    new FloodArena("GC Worm Goop", 12.5),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new CircleArena(0.6, 11),
                    new TimedTransition(3000, "P4 Ring")
                    ),
                RingPhase("P4 Ring", 4, 3, "P4 Open"),
                new State("P4 Open",
                    new Order(40, "GC Boss Body", "Armored"),
                    new Follow(0.55, 30, 3),
                    new Shoot(30, count: 6, shootAngle: 12, projectileIndex: 0, coolDown: 1000),
                    new HpLessTransition(0.2, "P5")
                    ),
                // fast round the shrinking arena, throwing yellow shards that come back, while every
                // segment left fires hard: all must break
                new State("P5",
                    new FloodArena("GC Worm Goop", 11.5),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Order(40, "GC Boss Body", "Frenzy"),
                    new CircleArena(1.5, 10),
                    new Shoot(30, count: 1, projectileIndex: 2, coolDown: 700),
                    new EntitiesNotExistsTransition(60, "P6", "GC Boss Body", "GC Boss Body Weakpoint")
                    ),
                // only her tail can be hurt now; she lobs red bombs and shotguns of red shards
                new State("P6",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Order(40, "GC Boss Tail", "Exposed"),
                    new Follow(0.5, 30, 2),
                    new Grenade(4, 125, range: 8, coolDown: 2000, color: 0xFF0000),
                    new Shoot(30, count: 3, shootAngle: 18, projectileIndex: 3, coolDown: 1600),
                    new Shoot(30, count: 3, shootAngle: 18, projectileIndex: 4, coolDown: 1600, coolDownOffset: 200),
                    new Shoot(30, count: 3, shootAngle: 18, projectileIndex: 5, coolDown: 1600, coolDownOffset: 400),
                    new EntitiesNotExistsTransition(60, "P7 Wait", "GC Boss Tail")
                    ),
                new State("P7 Wait",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Only the Crystal Worm Mother's head remains!"),
                    new TimedTransition(2500, "P7")
                    ),
                new State("P7",
                    new Follow(0.6, 30, 2),
                    new Grenade(4, 125, range: 8, coolDown: 2500, color: 0xFF0000),
                    new Shoot(30, count: 3, shootAngle: 18, projectileIndex: 3, coolDown: 1400),
                    new Shoot(30, count: 3, shootAngle: 18, projectileIndex: 5, coolDown: 1400, coolDownOffset: 300),
                    new Shoot(30, count: 7, shootAngle: 8, projectileIndex: 0, coolDown: 500)
                    )
                ),
            new Threshold(0.01,
                new ItemLoot("Greater Potion of Wisdom", 1),
                new ItemLoot("Potion of Life", 0.5),
                new ItemLoot("Potion of Wisdom", 1),
                new ItemLoot("Potion of Vitality", 0.5),
                new ItemLoot("Crystal Shield", 0.008),
                new ItemLoot("Sporous Spray Spell", 0.008),
                new ItemLoot("Tome of the Mushroom Tribes", 0.008),
                new ItemLoot("Cave Dweller Trap", 0.008),
                new ItemLoot("Fungal Breastplate", 0.008),
                new ItemLoot("Ring of Decades", 0.008),
                new ItemLoot("Shroom Generator", 0.015),
                new ItemLoot("Fungal Cavern Key", 0.1, 0, 0.03),
                new TierLoot(12, ItemType.Weapon, 0.15),
                new TierLoot(13, ItemType.Weapon, 0.06),
                new TierLoot(12, ItemType.Armor, 0.15),
                new TierLoot(13, ItemType.Armor, 0.06),
                new TierLoot(6, ItemType.Ability, 0.1),
                new TierLoot(6, ItemType.Ring, 0.1)
                )
            )
        // her body: shut and firing small bolts, open and firing rings, silent, or in a frenzy;
        // broken, it bursts into quieting shards
        .Init("GC Boss Body",
            new State(
                new WormSegment(1.3f),
                new TransformOnDeath("GC Boss Body Bomb"),
                new State("Armored",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Shoot(10, count: 1, projectileIndex: 0, coolDown: 1800)
                    ),
                new State("Exposed",
                    new Shoot(10, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 0, rotateAngle: 20, coolDown: 1600)
                    ),
                new State("Silent",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                    ),
                new State("Frenzy",
                    new Shoot(10, count: 8, shootAngle: 45, projectileIndex: 0, fixedAngle: 0, rotateAngle: 15, coolDown: 600),
                    new Shoot(10, count: 1, projectileIndex: 2, coolDown: 2400)
                    )
                )
            )
        .Init("GC Boss Body Weakpoint",
            new State(
                new WormSegment(1.3f),
                new TransformOnDeath("GC Boss Body Bomb"),
                new State("Armored",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Shoot(10, count: 1, projectileIndex: 0, coolDown: 1800)
                    ),
                new State("Exposed",
                    new Shoot(10, count: 2, shootAngle: 20, projectileIndex: 1, coolDown: 1400)
                    )
                )
            )
        .Init("GC Boss Body Bomb",
            new State(
                new State("Burst",
                    new Shoot(0, count: 10, shootAngle: 36, projectileIndex: 0, fixedAngle: 0, coolDown: 9999),
                    new TimedTransition(300, "Gone")
                    ),
                new State("Gone",
                    new Decay(0)
                    )
                )
            )
        // her tail leaves a trail of slow, heavy shards and red blasts the whole fight
        .Init("GC Boss Tail",
            new State(
                new WormSegment(1.3f),
                new Shoot(3, count: 1, projectileIndex: 0, fixedAngle: 0, coolDown: 500),
                new Grenade(3, 150, range: 0, coolDown: 4000, color: 0xFF0000),
                new State("Armored",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable)
                    ),
                new State("Exposed")
                )
            )
        // the Crystal Worm Father: a storm of slow shards that fills the room; near death he sinks
        // back into the ground
        .Init("GC Boss Support",
            new State(
                new ScaleHP2(20),
                new StayCloseToSpawn(0.4, 3),
                new State("Storm",
                    new Shoot(30, count: 10, shootAngle: 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 900),
                    new Shoot(30, count: 6, shootAngle: 60, projectileIndex: 2, fixedAngle: 30, rotateAngle: -11, coolDown: 1500),
                    new HpLessTransition(0.5, "Dark")
                    ),
                new State("Dark",
                    new Shoot(30, count: 10, shootAngle: 36, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 900),
                    new Shoot(30, count: 6, shootAngle: 60, projectileIndex: 2, fixedAngle: 30, rotateAngle: -11, coolDown: 1500),
                    new Shoot(20, count: 3, shootAngle: 15, projectileIndex: 1, predictive: 0.5, coolDown: 1300),
                    new HpLessTransition(0.1, "Retreat")
                    ),
                new State("Retreat",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The Crystal Worm Father sinks back into the ground."),
                    new Flash(0xFFFFFF, 0.3, 5),
                    new TimedTransition(1500, "Gone")
                    ),
                new State("Gone",
                    new Decay(0)
                    )
                )
            )
        .Init("GC Boss Child",
            new State(
                new ScaleHP2(20),
                new SpawnWorm(1.5f, 90, "GC Boss Child Body", "GC Boss Child Body", "GC Boss Child Body", "GC Boss Child Body", "GC Boss Child Body", "GC Boss Child Tail"),
                new State("Armored",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Follow(0.6, 25, 2),
                    new Shoot(25, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1300),
                    new EntitiesNotExistsTransition(40, "Open", "GC Boss Child Body")
                    ),
                // a spiral of yellow shards that turn back
                new State("Open",
                    new StayCloseToSpawn(0.5, 4),
                    new Shoot(25, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 0, rotateAngle: 12, coolDown: 450)
                    )
                )
            )
        .Init("GC Boss Child Body",
            new State(
                new WormSegment(1.5f),
                new Shoot(10, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 45, rotateAngle: 15, coolDown: 1600)
                )
            )
        .Init("GC Boss Child Tail",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                new WormSegment(1.5f),
                new Shoot(8, count: 1, projectileIndex: 0, coolDown: 1500)
                )
            )
        #endregion
        ;

        // her body from the neck to the tail: 15 segments, the 5th and 11th cracked
        private static readonly string[] WormMotherBody =
        {
            "GC Boss Body", "GC Boss Body", "GC Boss Body", "GC Boss Body", "GC Boss Body Weakpoint",
            "GC Boss Body", "GC Boss Body", "GC Boss Body", "GC Boss Body", "GC Boss Body",
            "GC Boss Body Weakpoint", "GC Boss Body", "GC Boss Body", "GC Boss Body", "GC Boss Body",
            "GC Boss Tail"
        };

        // she circles, firing `shots` shards at a time; every body segment can be hurt, and `kills`
        // of them must break before her head opens again
        private static State RingPhase(string name, int kills, int shots, string next) =>
            new State(name,
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Order(40, "GC Boss Body", "Exposed"),
                new CircleArena(0.9, 11),
                new Shoot(30, count: shots, shootAngle: 10, projectileIndex: 1, coolDown: 1000),
                new KilledSinceEntryTransition(40, kills, next, "GC Boss Body")
                );

        // how many Cavern Crystals power the drill (RealmEye)
        private const int Crystals = 20;

        // the drill at work: 40 s, while a war band (a leader and two of its tribe) comes out at each of
        // six spots round the drill room, given as tiles from the drill (148, 26 on the map)
        private static State Drilling()
        {
            var spots = new (string Family, int Dx, int Dy)[]
            {
                ("Slammer", -11, -6), ("Circler", -5, -6), ("Passive", -11, 0),
                ("Coward", -11, 6), ("Charger", -5, 6), ("Spiral", -7, 0),
            };
            var bands = spots.Select(s => (s.Family, Range: Math.Sqrt(s.Dx * s.Dx + s.Dy * s.Dy), Angle: Math.Atan2(s.Dy, s.Dx) * 180 / Math.PI));
            var children = new System.Collections.Generic.List<IStateChildren>
            {
                new SetAltTexture(5),
                new Flash(0xFF93CD, 1, 40),
                new TimedTransition(40000, "Break"),
            };
            foreach (var (family, range, angle) in bands)
            {
                children.Add(new TossObject($"GC Mushroom {family} Leader", range, angle, coolDown: 999999));
                children.Add(new TossObject($"GC Mushroom {family} Melee", range, angle + 3, coolDown: 999999, coolDownOffset: 300));
                children.Add(new TossObject($"GC Mushroom {family} Mage", range, angle - 3, coolDown: 999999, coolDownOffset: 600));
            }
            return new State("Drilling", children.ToArray());
        }

        // what the six leaders drop (RealmEye): the Magic Mushroom and the Fungal Breastplate
        // the war bands' speeds, as Exalted Sanctum's in tiles a second (none slower than their 0.74)
        private static double Gc(double tilesPerSecond) => Math.Max(0.74, tilesPerSecond) / 5;

        private const uint FungalOrange = 0xFF7D0C, FungalAmber = 0xFFA60F, FungalGold = 0xFFC518, FungalRed = 0xFF0000;

        // a leader's turn: untouchable for `ms`, lifted to `share` of its health if a hit took it
        // lower, then on to `next`
        private static State FungalShift(int ms, string next, double share, params IStateChildren[] more) =>
            new State("Shift", new IStateChildren[]
            {
                new TheatreHold(share),
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new TimedTransition(ms, next),
            }.Concat(more).ToArray());

        private static Threshold MushroomLeaderLoot() =>
            new Threshold(0.01,
                new ItemLoot("Magic Mushroom", 0.05),
                new ItemLoot("Fungal Breastplate", 0.004),
                new ItemLoot("Tome of the Mushroom Tribes", 0.002),
                new ItemLoot("Potion of Wisdom", 0.3),
                new ItemLoot("Potion of Vitality", 0.15)
                );
    }
}
