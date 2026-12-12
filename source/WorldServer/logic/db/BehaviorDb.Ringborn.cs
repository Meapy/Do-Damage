using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Ringborn, the Arena's own bosses (Season 3, "The Shifting Ring"; their rounds are in
    // ArenaRounds.cs). tools/build_arena_bosses.py draws them and writes their XML: the projectile
    // indices here are its MOBS lists. They fight anywhere on any of the ring's stages: nothing
    // here needs a spot of its own, none is untouchable for more than a moment (a wave ends when its
    // monsters are dead), and what they bring goes when they do.
    //
    // - Zephyrine circles the players behind a turning wheel of wind with one gap in it, then dashes
    //   across the ring three times, a wall of feathers behind her.
    // - Magmaw shuts itself in its shell and throws rings of lava, then opens wide to breathe fire,
    //   its soft throat bare: the moment to hit it.
    // - The Ringwright raises four obelisks, which harden him, and sends walls of stone marching
    //   across the ring, each with one gap. With the obelisks down he stands exposed.
    // - Solenne and Umbra, the Eclipse Twins: sun and moon circle opposite ways and come together in
    //   an eclipse. The one left takes the other's light and fights with both: bring them down
    //   together.
    // - Axiom, the Shifting Crown, the Showdown at wave 50, fights as the ring's stages do: the
    //   bridges of the isles, the molten cross, the frostglass, then all of them at once.
    partial class BehaviorDb
    {
        // a wall of shots 15 tiles wide with one gap, 3 tiles wide, centred `gap` tiles to a side
        // (ShootFormation's pairs: forward, sideways)
        private static double[] RingWall(double gap) =>
            Enumerable.Range(-7, 15).Where(s => s < gap - 1.5 || s > gap + 1.5).SelectMany(s => new double[] { 0, s }).ToArray();

        private _ Ringborn = () => Behav()
        // ================================================================ Zephyrine
        .Init("Zephyrine, the Gale Dancer",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new Taunt(true, "The ring is turning. Turn with it!"),
                    new TimedTransition(1200, "Dance")
                    ),
                new State("Dance",
                    new Prioritize(
                        new Swirl(1.1, 6, 14),
                        new Wander(0.5)
                        ),
                    new KeepMinions("Stray Cyclone", 2, 6000),
                    // the wheel: 300 degrees of wind, its gap further round each time
                    new ShootTurning(20, 11, 30, projectileIndex: 1, turn: 25, coolDown: 1300),
                    new Shoot(14, 3, shootAngle: 12, projectileIndex: 0, predictive: 0.6, coolDown: 900),
                    new HpLessOnceTransition(0.4, "Rise"),
                    new TimedTransition(8000, "Wind 1")
                    ),
                new State("Wind 1",
                    new Taunt(0.6, "Catch me!", "Too slow!", "Feel the gale!"),
                    new Flash(0x7CE0DC, 0.15, 5),
                    new TimedTransition(800, "Dash 1")
                    ),
                new State("Dash 1",
                    new DashAcross(10, 1000, 0, 100),
                    new TimedTransition(1100, "Wind 2")
                    ),
                new State("Wind 2",
                    new Flash(0x7CE0DC, 0.15, 4),
                    new Shoot(14, 5, shootAngle: 14, projectileIndex: 2, coolDown: 9999),
                    new TimedTransition(600, "Dash 2")
                    ),
                new State("Dash 2",
                    new DashAcross(10, 900, 0, 100),
                    new TimedTransition(1000, "Wind 3")
                    ),
                new State("Wind 3",
                    new Flash(0x7CE0DC, 0.15, 4),
                    new Shoot(14, 5, shootAngle: 14, projectileIndex: 2, coolDown: 9999),
                    new TimedTransition(600, "Dash 3")
                    ),
                new State("Dash 3",
                    new DashAcross(10, 900, 0, 100),
                    new TimedTransition(1000, "Breath")
                    ),
                // out of breath: she stands a moment
                new State("Breath",
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    new HpLessTransition(0.4, "Tempest"),
                    new TimedTransition(1800, "Dance")
                    ),
                new State("Rise",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Then let the whole sky dance!"),
                    new Flash(0xE4FFFB, 0.15, 10),
                    new TimedTransition(1500, "Tempest")
                    ),
                new State("Tempest",
                    new Prioritize(
                        new Swirl(1.4, 5, 14),
                        new Wander(0.6)
                        ),
                    new KeepMinions("Stray Cyclone", 4, 4000),
                    new ShootTurning(20, 11, 30, projectileIndex: 1, turn: -35, coolDown: 1000),
                    new Shoot(0, 2, shootAngle: 180, projectileIndex: 0, fixedAngle: 0, rotateAngle: 14, coolDown: 200),
                    new Shoot(14, 3, shootAngle: 16, projectileIndex: 2, predictive: 0.4, coolDown: 1600),
                    new TimedTransition(9000, "Wind 1")
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.01,
                new ItemLoot("Potion of Speed", 0.5),
                new ItemLoot("Potion of Dexterity", 0.3)
                )
            )
        .Init("Stray Cyclone",
            new State(
                new State("Blow",
                    new Prioritize(
                        new Follow(0.5, 12, 1),
                        new Wander(0.6)
                        ),
                    new ShootTurning(10, 4, projectileIndex: 0, turn: 24, coolDown: 900),
                    new EntityNotExistsTransition("Zephyrine, the Gale Dancer", 60, "Fade"),
                    new TimedTransition(16000, "Fade")
                    ),
                new State("Fade",
                    new Vanish()
                    )
                ))
        // ================================================================ Magmaw
        .Init("Magmaw, the Moat Dweller",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new Taunt(true, "*the moat boils over*"),
                    new Flash(0xE85A14, 0.2, 6),
                    new TimedTransition(1200, "Shell")
                    ),
                // shut in: hard to hurt, lava in rings that fall between each other
                new State("Shell",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Prioritize(
                        new Follow(0.3, 14, 3),
                        new Wander(0.2)
                        ),
                    new BombPattern(6, new[] { 3.0, 6.0, 9.0 }, 1.7, 120, 0xFFE85A14, new Cooldown(1700, 0), turn: 30, delayMs: 1300),
                    new Shoot(0, 12, shootAngle: 30, projectileIndex: 1, fixedAngle: 0, rotateAngle: 15, coolDown: 2200),
                    new HpLessOnceTransition(0.6, "Brood"),
                    new HpLessTransition(0.3, "Boil"),
                    new TimedTransition(6000, "Open")
                    ),
                new State("Open",
                    new Taunt(0.5, "*its jaws swing wide*"),
                    new Flash(0xFFF08A, 0.2, 4),
                    new TimedTransition(700, "Gape")
                    ),
                new State("Gape",
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    new Prioritize(
                        new Follow(0.6, 14, 3),
                        new Wander(0.3)
                        ),
                    new Shoot(14, 7, shootAngle: 10, projectileIndex: 0, predictive: 0.3, coolDown: 700),
                    new Shoot(14, 1, projectileIndex: 2, predictive: 0.7, coolDownOffset: 900, coolDown: 1500),
                    new HpLessOnceTransition(0.6, "Brood"),
                    new HpLessTransition(0.3, "Boil"),
                    new TimedTransition(5500, "Shell")
                    ),
                new State("Brood",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "*something stirs in the lava*"),
                    new SpawnRing("Moat Crawler", 6, 3),
                    new TimedTransition(1500, "Shell")
                    ),
                // the shell cracks for good: bombs and breath together
                new State("Boil",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "*its shell splits, white-hot*"),
                    new Flash(0xFFF08A, 0.12, 12),
                    new TimedTransition(1500, "Eruption")
                    ),
                new State("Eruption",
                    new Prioritize(
                        new Follow(0.65, 14, 3),
                        new Wander(0.3)
                        ),
                    new BombPattern(5, new[] { 4.0, 8.0 }, 1.8, 130, 0xFFE85A14, new Cooldown(1900, 0), turn: 36, delayMs: 1200),
                    new Starfall(Starfall.Area.Players, 14, 2, 120, new Cooldown(2000, 300), color: 0xFFFFA62E, fillMs: 1200),
                    new Shoot(14, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 900),
                    new Shoot(14, 1, projectileIndex: 2, predictive: 0.7, coolDown: 1800)
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 0.5),
                new ItemLoot("Potion of Vitality", 0.5)
                )
            )
        .Init("Moat Crawler",
            new State(
                new Prioritize(
                    new Follow(0.8, 14, 1),
                    new Wander(0.5)
                    ),
                new Shoot(10, 3, shootAngle: 18, projectileIndex: 0, coolDown: 1300)
                ))
        // ================================================================ the Ringwright
        .Init("The Ringwright",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new Taunt(true, "I laid every stone of this ring. I will lay you under it."),
                    new TimedTransition(1200, "Lay")
                    ),
                new State("Lay",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(0.6, "Stone stands.", "Rise, and hold."),
                    new Flash(0x48D8FF, 0.2, 6),
                    new SpawnRing("Ring Obelisk", 4, 6, 45),
                    new TimedTransition(1500, "Work")
                    ),
                // hardened while a stone stands: walls march out each way in turn, the gap now on one
                // side, now on the other
                new State("Work",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Prioritize(
                        new Follow(0.3, 14, 4),
                        new Wander(0.2)
                        ),
                    new ShootFormation(20, 2, RingWall(-3), 0, fixedAngle: 0, rotateAngle: 90, coolDown: new Cooldown(4400, 0)),
                    new ShootFormation(20, 2, RingWall(3), 0, fixedAngle: 45, rotateAngle: 90, coolDown: new Cooldown(4400, 0), coolDownOffset: 2200),
                    new Shoot(12, 3, shootAngle: 20, projectileIndex: 1, coolDown: 1800),
                    new HpLessTransition(0.35, "Crack"),
                    new EntityNotExistsTransition("Ring Obelisk", 40, "Exposed")
                    ),
                new State("Exposed",
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    new Taunt("My work! You will pay for every stone!"),
                    new Flash(0xFF5A5A, 0.3, 8),
                    new Prioritize(
                        new Follow(0.6, 14, 2),
                        new Wander(0.3)
                        ),
                    new Starfall(Starfall.Area.Host, 0, 4, 160, new Cooldown(2800, 0), color: 0xFF8A96AA, fillMs: 1200, coolDownOffset: 800),
                    new Shoot(0, 14, projectileIndex: 2, fixedAngle: 0, rotateAngle: 13, coolDownOffset: 2000, coolDown: 2800),
                    new HpLessTransition(0.35, "Crack"),
                    new TimedTransition(9000, "Lay")
                    ),
                new State("Crack",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Pull the keystone, then. Let it all come down!"),
                    new Flash(0xD8FBFF, 0.15, 10),
                    new TimedTransition(1500, "Keystone")
                    ),
                new State("Keystone",
                    new Prioritize(
                        new Follow(0.55, 14, 3),
                        new Wander(0.3)
                        ),
                    new ShootFormation(20, 2, RingWall(-4), 0, fixedAngle: 0, rotateAngle: 90, coolDown: new Cooldown(3600, 0)),
                    new ShootFormation(20, 2, RingWall(4), 0, fixedAngle: 45, rotateAngle: 90, coolDown: new Cooldown(3600, 0), coolDownOffset: 1800),
                    new Starfall(Starfall.Area.Host, 0, 4.5, 170, new Cooldown(4000, 0), color: 0xFF48D8FF, fillMs: 1200, coolDownOffset: 2500),
                    new Shoot(12, 5, shootAngle: 16, projectileIndex: 1, coolDown: 1700),
                    new Shoot(14, 2, shootAngle: 10, projectileIndex: 2, predictive: 0.5, coolDown: 1100)
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 0.5),
                new ItemLoot("Potion of Attack", 0.5),
                new ItemLoot("Potion of Life", 0.1)
                )
            )
        .Init("Ring Obelisk",
            new State(
                new State("Stand",
                    new ShootTurning(20, 2, projectileIndex: 0, turn: 17, coolDown: 600),
                    new EntityNotExistsTransition("The Ringwright", 60, "Crumble")
                    ),
                new State("Crumble",
                    new Vanish()
                    )
                ))
        .Init("Ring Mason",
            new State(
                new Prioritize(
                    new Follow(0.6, 12, 2),
                    new Wander(0.3)
                    ),
                new Shoot(6, 1, projectileIndex: 0, coolDown: 1100),
                new Shoot(12, 2, shootAngle: 16, projectileIndex: 1, coolDown: 1900)
                ))
        // ================================================================ the Eclipse Twins
        // Both keep the same clock, so their eclipses come together. One that comes alone (a Clash, a
        // Boss Rush) fights by itself and never grieves.
        .Init("Solenne, the Last Dawn",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new Taunt(true, "One last dawn, for all of you."),
                    new EntityExistsTransition("Umbra, the First Night", 60, "Paired"),
                    new TimedTransition(1500, "Alone")
                    ),
                new State("Paired",
                    new EntityNotExistsTransition("Umbra, the First Night", 60, "Grief"),
                    new State("Day",
                        new Prioritize(
                            new Swirl(0.9, 6, 14),
                            new Wander(0.4)
                            ),
                        new Shoot(14, 5, shootAngle: 13, projectileIndex: 0, predictive: 0.4, coolDown: 1000),
                        new Shoot(0, 16, projectileIndex: 1, fixedAngle: 0, rotateAngle: 11, coolDown: 2600),
                        new TimedTransition(9000, "Eclipse")
                        ),
                    new State("Eclipse",
                        new Taunt(0.7, "Sister, now!"),
                        new Flash(0xFFC23A, 0.2, 10),
                        new ShootTurning(20, 4, projectileIndex: 1, turn: 11, coolDown: 280),
                        new Shoot(14, 1, projectileIndex: 2, predictive: 0.6, coolDown: 1500),
                        new TimedTransition(5000, "Day")
                        )
                    ),
                new State("Alone",
                    new Prioritize(
                        new Swirl(0.9, 6, 14),
                        new Wander(0.4)
                        ),
                    new Shoot(14, 5, shootAngle: 13, projectileIndex: 0, predictive: 0.4, coolDown: 1000),
                    new Shoot(0, 16, projectileIndex: 1, fixedAngle: 0, rotateAngle: 11, coolDown: 2400),
                    new Shoot(14, 1, projectileIndex: 2, predictive: 0.6, coolDown: 2600)
                    ),
                new State("Grief",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Umbra! Then there will be no more nights!"),
                    new Flash(0xFFF2B0, 0.15, 12),
                    new TimedTransition(1800, "Totality")
                    ),
                new State("Totality",
                    new Prioritize(
                        new Follow(0.7, 16, 4),
                        new Wander(0.5)
                        ),
                    new ShootTurning(20, 4, projectileIndex: 1, turn: 13, coolDown: 320),
                    new Shoot(14, 7, shootAngle: 12, projectileIndex: 0, predictive: 0.5, coolDown: 900),
                    new Shoot(14, 1, projectileIndex: 2, predictive: 0.6, coolDown: 1800),
                    new Starfall(Starfall.Area.Players, 16, 2.2, 140, new Cooldown(1900, 300), color: 0xFF8468DC, fillMs: 1200)
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.01,
                new ItemLoot("Potion of Attack", 0.5),
                new ItemLoot("Potion of Life", 0.15)
                )
            )
        .Init("Umbra, the First Night",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new Taunt(true, "And after it, the first night."),
                    new EntityExistsTransition("Solenne, the Last Dawn", 60, "Paired"),
                    new TimedTransition(1500, "Alone")
                    ),
                new State("Paired",
                    new EntityNotExistsTransition("Solenne, the Last Dawn", 60, "Grief"),
                    new State("Day",
                        new Prioritize(
                            new StayBack(0.6, 5),
                            new Wander(0.5)
                            ),
                        new ShootTurning(20, 3, projectileIndex: 0, turn: -14, coolDown: 420),
                        new Shoot(14, 3, shootAngle: 18, projectileIndex: 1, predictive: 0.5, coolDown: 1700),
                        new TimedTransition(9000, "Eclipse")
                        ),
                    new State("Eclipse",
                        new Flash(0x8468DC, 0.2, 10),
                        new Starfall(Starfall.Area.Players, 16, 2.2, 130, new Cooldown(1200, 200), color: 0xFF8468DC, fillMs: 1200),
                        new Shoot(14, 3, shootAngle: 14, projectileIndex: 2, predictive: 0.7, coolDown: 1200),
                        new TimedTransition(5000, "Day")
                        )
                    ),
                new State("Alone",
                    new Prioritize(
                        new StayBack(0.6, 5),
                        new Wander(0.5)
                        ),
                    new ShootTurning(20, 3, projectileIndex: 0, turn: -14, coolDown: 400),
                    new Shoot(14, 3, shootAngle: 18, projectileIndex: 1, predictive: 0.5, coolDown: 1600),
                    new Starfall(Starfall.Area.Players, 16, 2.2, 130, new Cooldown(2600, 300), color: 0xFF8468DC, fillMs: 1200)
                    ),
                new State("Grief",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Solenne... then let nothing ever rise again."),
                    new Flash(0xD4C8FF, 0.15, 12),
                    new TimedTransition(1800, "Totality")
                    ),
                new State("Totality",
                    new Prioritize(
                        new Follow(0.6, 16, 5),
                        new Wander(0.5)
                        ),
                    new ShootTurning(20, 5, projectileIndex: 0, turn: -11, coolDown: 380),
                    new Shoot(14, 3, shootAngle: 14, projectileIndex: 2, predictive: 0.7, coolDown: 1000),
                    new Shoot(14, 3, shootAngle: 18, projectileIndex: 1, predictive: 0.5, coolDown: 2100),
                    new Starfall(Starfall.Area.Players, 16, 2.4, 140, new Cooldown(1600, 300), color: 0xFFFFC23A, fillMs: 1200)
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.01,
                new ItemLoot("Potion of Wisdom", 0.5),
                new ItemLoot("Potion of Mana", 0.15)
                )
            )
        .Init("Dusk Acolyte",
            new State(
                new Prioritize(
                    new StayBack(0.6, 4),
                    new Follow(0.6, 12, 6),
                    new Wander(0.4)
                    ),
                new Shoot(12, 2, shootAngle: 12, projectileIndex: 0, predictive: 0.5, coolDown: 1400),
                new Shoot(12, 6, projectileIndex: 1, fixedAngle: 0, rotateAngle: 30, coolDown: 3200)
                ))
        // ================================================================ Axiom
        .Init("Axiom, the Shifting Crown",
            new State(
                new ScaleHP2(20),
                new State("Arrive",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "You have fought in every shape I gave this ring. Now it takes mine."),
                    new Flash(0xFFCC44, 0.25, 12),
                    new TimedTransition(4000, "Isles")
                    ),
                // the isles: bridges of twin shots turning, the lanes between them safe
                new State("Isles",
                    new Prioritize(
                        new StayCloseToSpawn(0.4, 6),
                        new Wander(0.3)
                        ),
                    new ShootFormation(20, 4, new double[] { 0, -0.5, 0, 0.5 }, 3, fixedAngle: 0, rotateAngle: 8, coolDown: new Cooldown(260, 0)),
                    new Shoot(16, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.5, coolDown: 1500),
                    new HpLessTransition(0.75, "To the fire")
                    ),
                new State("To the fire",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The ring remembers fire."),
                    new Flash(0xE8443C, 0.2, 10),
                    new TimedTransition(2000, "Molten")
                    ),
                // the molten cross: two arms of fire sweeping, the floor bursting under the players
                new State("Molten",
                    new Prioritize(
                        new StayCloseToSpawn(0.4, 5),
                        new Wander(0.2)
                        ),
                    new ShootTurning(24, 4, projectileIndex: 4, turn: 5, coolDown: 240),
                    new Starfall(Starfall.Area.Scatter, 14, 2.2, 140, new Cooldown(700, 200), color: 0xFFE85A14, fillMs: 1300),
                    new Starfall(Starfall.Area.Players, 18, 2, 130, new Cooldown(2200, 300), color: 0xFFFFA62E, fillMs: 1200),
                    new HpLessTransition(0.5, "To the ice")
                    ),
                new State("To the ice",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The ring remembers ice."),
                    new Flash(0x30C8E8, 0.2, 10),
                    new SpawnRing("Crown Shard", 4, 5),
                    new TimedTransition(2000, "Frostglass")
                    ),
                // the frostglass: closing rings of ice with one way through, the Crown's shards about it
                new State("Frostglass",
                    new Prioritize(
                        new Follow(0.35, 18, 5),
                        new Wander(0.3)
                        ),
                    new ShootTurning(24, 16, 20, projectileIndex: 2, turn: 43, coolDown: 1100),
                    new Shoot(16, 3, shootAngle: 10, projectileIndex: 0, predictive: 0.8, coolDown: 900),
                    new HpLessTransition(0.25, "To the end")
                    ),
                new State("To the end",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "The ring remembers EVERYTHING."),
                    new Flash(0xFFF6C0, 0.12, 16),
                    new TimedTransition(2500, "Halo")
                    ),
                new State("Halo",
                    new Prioritize(
                        new StayCloseToSpawn(0.5, 8),
                        new Follow(0.4, 18, 4),
                        new Wander(0.3)
                        ),
                    new ShootFormation(20, 3, new double[] { 0, -0.5, 0, 0.5 }, 3, fixedAngle: 0, rotateAngle: -9, coolDown: new Cooldown(300, 0)),
                    new ShootTurning(24, 14, 22, projectileIndex: 2, turn: 50, coolDown: 2600),
                    new Shoot(16, 3, shootAngle: 24, projectileIndex: 1, predictive: 0.4, coolDown: 1900),
                    new Starfall(Starfall.Area.Scatter, 14, 2.4, 150, new Cooldown(1100, 300), color: 0xFFE85A14, fillMs: 1300),
                    new Starfall(Starfall.Area.Players, 18, 2, 140, new Cooldown(2400, 300), color: 0xFFFFCC44, fillMs: 1200)
                    )
                ),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.005, LootTemplates.BasicPots()),
            new Threshold(0.01,
                new ItemLoot("Potion of Life", 0.5),
                new ItemLoot("Potion of Mana", 0.5)
                )
            )
        .Init("Crown Shard",
            new State(
                new State("Turn",
                    new Orbit(1, 5, 30, "Axiom, the Shifting Crown"),
                    new Shoot(14, 3, shootAngle: 15, projectileIndex: 0, predictive: 0.3, coolDown: 1600),
                    new EntityNotExistsTransition("Axiom, the Shifting Crown", 60, "Fade")
                    ),
                new State("Fade",
                    new Vanish()
                    )
                ))
            ;
    }
}
