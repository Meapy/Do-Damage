using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The newer gods of the Godlands, from the old myths (RealmManager's Mountains, in both realms).
    // tools/build_realm2.py draws them and writes their XML; the projectile indices here are its
    // MOBS lists. Each fights in a way none of the older gods does:
    //
    // - Loki plays a trick at random every few seconds: a wheel of knives, green fire under the
    //   players' feet, blinking away and leaving illusions of himself (which burst when hit), a feint,
    //   a spiral of seidr; and one trick in six backfires, leaving him stunned and armour-broken.
    // - Chronos sweeps the hands of time round him (two streams turning opposite ways) and on the
    //   hour strikes: a great blast round him, then a ring of scythes. Below half, time runs fast.
    // - Raijin's lightning comes down where a player stands when it is called (marked first), so
    //   whoever stays still is struck; every so often he beats his drums in rings of lightning.
    // - Apollo and Artemis come together, the twins: he with sunfire, she with arrows and the dark
    //   of the moon, circling him. Whichever is left when the other falls grieves and turns wrathful,
    //   so they are best brought down together.
    // - Fenrir runs his prey down, leaps on them (marked where they are heading) and bites, and
    //   brings his pups; below 40% his chain breaks and he howls.
    //
    // Each has 6000 to 10000 health, enough for its mechanics to show, and so drops its stat potion
    // more often than the older gods (BehaviorDb.Mountain.cs: 4% for a god of 1000, 6% for 2000): 10%
    // to 15%.
    partial class BehaviorDb
    {
        private _ Godlands = () => Behav()
        // ================================================================ Loki
        .Init("Trickster Loki",
            new State(
                new DropPortalOnDeath("Puppet Theatre Portal", 0.25),
                // below 30% he plays every trick with a knife in each hand besides
                new BelowHealth(0.3,
                    new Shoot(10, 2, shootAngle: 30, projectileIndex: 0, predictive: 0.6, coolDown: 900)
                    ),
                new State("Idle",
                    new Prioritize(
                        new Wander(0.4)
                        ),
                    new Taunt(0.3, new Cooldown(12000, 4000), "Come closer, little mortal. I have a gift for you.",
                        "Who's the god of mischief? Me. Hello."),
                    new PlayerWithinTransition(10, "Pick")
                    ),
                new State("Pick",
                    new Prioritize(
                        new Follow(0.6, 12, 5),
                        new Wander(0.4)
                        ),
                    new Shoot(10, 3, shootAngle: 15, projectileIndex: 3, coolDown: 800),
                    new TimedRandomTransition(1000, false, "Knives", "Fire", "Illusions", "Feint", "Spiral", "Backfire"),
                    new NoPlayerWithinTransition(16, "Idle")
                    ),
                new State("Knives",
                    new Taunt(0.6, "Knives! Everyone gets a knife!", "Catch!", "Don't run with these."),
                    new Shoot(0, 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 200),
                    new TimedTransition(3600, "Pick")
                    ),
                new State("Fire",
                    new Taunt(0.6, "Mind your feet.", "Is it warm in here?", "A little seidr, just for you."),
                    new Prioritize(
                        new Wander(0.3)
                        ),
                    new Starfall(Starfall.Area.Players, 12, 2, 100, new Cooldown(900, 200), perVolley: 2, color: 0xFF3AE070,
                        fillMs: 1100),
                    new TimedTransition(3600, "Pick")
                    ),
                new State("Illusions",
                    new Taunt(0.6, "Which one is me?", "Over here! No, here!", "Seeing double?"),
                    new ThiefBlink(new Cooldown(1100, 200), 5, 9, home: 60, chased: 14, decoy: "Loki Illusion", warnMs: 0),
                    new Shoot(10, 2, shootAngle: 12, projectileIndex: 1, coolDown: 700),
                    new TimedTransition(3400, "Pick")
                    ),
                // he winds up a great attack, laughs, and throws a quick one once everyone has dodged
                new State("Feint",
                    new Taunt("Behold, my true power!"),
                    new Flash(0x3AE070, 0.2, 6),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new TimedTransition(1600, "Gotcha")
                    ),
                new State("Gotcha",
                    new Taunt(0.8, "Ha! Made you flinch.", "Just kidding!", "You should see your faces."),
                    new Shoot(10, 7, shootAngle: 9, projectileIndex: 3, predictive: 0.8, coolDown: 400),
                    new TimedTransition(1300, "Pick")
                    ),
                new State("Spiral",
                    new Taunt(0.5, "Round and round we go!"),
                    new Shoot(0, 3, shootAngle: 120, projectileIndex: 2, fixedAngle: 0, rotateAngle: 22, coolDown: 380),
                    new TimedTransition(3400, "Pick")
                    ),
                // one trick in six goes wrong: a window to hit him hard
                new State("Backfire",
                    new Taunt("Wait, that's not how that... ugh."),
                    new Flash(0xFF4040, 0.25, 8),
                    new ConditionEffectBehavior(ConditionEffectIndex.Stunned),
                    new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                    new TimedTransition(3000, "Pick")
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Attack", 0.06)
                )
            )
        // his illusions: they look just like him, and burst into knives when struck
        .Init("Loki Illusion",
            new State(
                new State("Fool",
                    new Prioritize(
                        new Follow(0.5, 10, 4),
                        new Wander(0.4)
                        ),
                    new Shoot(10, 2, shootAngle: 12, projectileIndex: 0, coolDown: 1200),
                    new HpLessTransition(0.6, "Pop"),
                    new TimedTransition(9000, "Fade")
                    ),
                new State("Pop",
                    new Taunt(0.5, "Wrong Loki!", "Not me!", "Try again!"),
                    new Shoot(0, 8, shootAngle: 45, projectileIndex: 0, fixedAngle: 0, coolDown: 9999),
                    new TimedTransition(100, "Fade")
                    ),
                new State("Fade",
                    new Vanish()
                    )
                ))
        // ================================================================ Chronos
        .Init("Chronos",
            new State(
                new DropPortalOnDeath("Ancient Ruins Portal", 0.25),
                new State("Idle",
                    new Prioritize(
                        new Wander(0.3)
                        ),
                    new PlayerWithinTransition(10, "Tick")
                    ),
                // the hands of time: a minute hand of two streams turning one way, an hour hand the other
                new State("Tick",
                    new Prioritize(
                        new Follow(0.3, 12, 3),
                        new Wander(0.3)
                        ),
                    new Shoot(0, 2, shootAngle: 180, projectileIndex: 0, fixedAngle: 0, rotateAngle: 9, coolDown: 160),
                    new Shoot(0, 1, projectileIndex: 1, fixedAngle: 90, rotateAngle: -14, coolDown: 520),
                    new TimedTransition(9000, "Toll"),
                    new HpLessTransition(0.5, "Hasten"),
                    new NoPlayerWithinTransition(16, "Idle")
                    ),
                // on the hour: everything round him is struck, then a ring of scythes
                new State("Toll",
                    new Taunt(0.7, "The hour has come.", "Your time is up.", "Dong. Dong. Dong."),
                    new Flash(0xD8A830, 0.25, 6),
                    new Starfall(Starfall.Area.Host, 0, 4.5, 150, 9999, color: 0xFFD8A830, fillMs: 1500),
                    new Shoot(0, 12, shootAngle: 30, projectileIndex: 2, fixedAngle: 15, coolDownOffset: 1500, coolDown: 9999),
                    new TimedTransition(2400, "Tick")
                    ),
                new State("Hasten",
                    new Taunt("Time runs short. Let us hurry it along."),
                    new Flash(0x40A0FF, 0.2, 5),
                    new TimedTransition(1000, "Fast")
                    ),
                new State("Fast",
                    new Prioritize(
                        new Follow(0.45, 12, 3),
                        new Wander(0.4)
                        ),
                    new Shoot(0, 2, shootAngle: 180, projectileIndex: 0, fixedAngle: 0, rotateAngle: 13, coolDown: 120),
                    new Shoot(0, 2, shootAngle: 180, projectileIndex: 1, fixedAngle: 90, rotateAngle: -18, coolDown: 450),
                    new TimedTransition(6500, "FastToll")
                    ),
                new State("FastToll",
                    new Taunt(0.7, "Midnight.", "Too late."),
                    new Flash(0x40A0FF, 0.2, 6),
                    new Starfall(Starfall.Area.Host, 0, 5, 170, 9999, color: 0xFF40A0FF, fillMs: 1300),
                    new Shoot(0, 12, shootAngle: 30, projectileIndex: 2, fixedAngle: 0, coolDownOffset: 1300, coolDown: 9999),
                    new Shoot(0, 12, shootAngle: 30, projectileIndex: 2, fixedAngle: 15, coolDownOffset: 1700, coolDown: 9999),
                    new TimedTransition(2300, "Fast")
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Wisdom", 0.065)
                )
            )
        // ================================================================ Raijin
        .Init("Raijin",
            new State(
                new DropPortalOnDeath("Mountain Temple Portal", 0.25),
                new State("Idle",
                    new Prioritize(
                        new Wander(0.5)
                        ),
                    new PlayerWithinTransition(11, "Storm")
                    ),
                new State("Storm",
                    new Prioritize(
                        new Follow(0.7, 12, 5),
                        new Wander(0.5)
                        ),
                    new Taunt(0.4, new Cooldown(14000, 4000), "Stand still and the sky will find you!", "Thunder answers me!"),
                    // where each player stands when it is called, lightning lands: keep moving
                    new Starfall(Starfall.Area.Players, 12, 1.6, 110, new Cooldown(2000, 300), color: 0xFFFFF060,
                        effect: ConditionEffectIndex.Slowed, effectMs: 1000, fillMs: 1100, lightning: true),
                    new Shoot(10, 3, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 700),
                    new TimedTransition(9000, "Drums"),
                    new HpLessTransition(0.4, "Tempest"),
                    new NoPlayerWithinTransition(18, "Idle")
                    ),
                // he stops and beats his drums: rings of lightning, and waves of static
                new State("Drums",
                    new Taunt(0.7, "Hear the drums of heaven!", "DON! DON! DON!"),
                    new Flash(0xFFF060, 0.2, 8),
                    new Shoot(0, 10, shootAngle: 36, projectileIndex: 1, fixedAngle: 0, rotateAngle: 18, coolDown: 450),
                    new Shoot(0, 6, shootAngle: 60, projectileIndex: 2, fixedAngle: 30, coolDown: 1100),
                    new TimedTransition(2600, "Storm")
                    ),
                new State("Tempest",
                    new Taunt("Then let the whole sky fall!"),
                    new Prioritize(
                        new Follow(0.85, 12, 4),
                        new Wander(0.5)
                        ),
                    new Starfall(Starfall.Area.Players, 12, 1.6, 120, new Cooldown(1500, 300), perVolley: 2, color: 0xFFFFF060,
                        effect: ConditionEffectIndex.Slowed, effectMs: 1000, fillMs: 1000, lightning: true),
                    new Shoot(10, 4, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 600),
                    new Shoot(0, 10, shootAngle: 36, projectileIndex: 1, fixedAngle: 0, rotateAngle: 18, coolDown: 2400)
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Speed", 0.055)
                )
            )
        // ================================================================ Apollo and Artemis
        // Apollo comes into the realm and brings his sister (once: she isn't brought back)
        .Init("Apollo",
            new State(
                new DropPortalOnDeath("Cursed Library Portal", 0.25),
                new State("Rise",
                    new Spawn("Huntress Artemis", maxChildren: 1, initialSpawn: 1, givesNoXp: false, spawnedByBehav: false),
                    new TimedTransition(600, "Shine")
                    ),
                new State("Shine",
                    new Prioritize(
                        new Follow(0.4, 11, 5),
                        new Wander(0.35)
                        ),
                    new Shoot(10, 3, shootAngle: 14, projectileIndex: 0, predictive: 0.5, coolDown: 900),
                    new State("Morning",
                        new TimedTransition(6000, "Noon")
                        ),
                    // at noon: a ring of sunfire, and a shockwave at whoever is nearest
                    new State("Noon",
                        new Taunt(0.4, "Behold the noonday sun!", "Bask in my light!"),
                        new Flash(0xFFD040, 0.2, 4),
                        new Shoot(0, 16, shootAngle: 22.5, projectileIndex: 1, fixedAngle: 0, coolDown: 9999),
                        new Shoot(10, 1, projectileIndex: 2, predictive: 0.6, coolDownOffset: 500, coolDown: 9999),
                        new TimedTransition(900, "Morning")
                        ),
                    new EntityNotExistsTransition("Huntress Artemis", 40, "Grief")
                    ),
                new State("Grief",
                    new Taunt("Sister! You will burn for this, all of you!"),
                    new Flash(0xFF5010, 0.15, 8),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(1400, "Wrath")
                    ),
                new State("Wrath",
                    new Prioritize(
                        new Follow(0.75, 14, 3),
                        new Wander(0.5)
                        ),
                    new Shoot(10, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.5, coolDown: 600),
                    new Shoot(10, 1, projectileIndex: 2, predictive: 0.6, coolDown: 1300),
                    new Starfall(Starfall.Area.Players, 12, 2, 110, new Cooldown(1600, 300), color: 0xFFFF9020, fillMs: 1200)
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Vitality", 0.05)
                )
            )
        .Init("Huntress Artemis",
            new State(
                new State("Hunt",
                    new Prioritize(
                        new Orbit(0.7, 5, 20, "Apollo"),
                        new Wander(0.4)
                        ),
                    // a hunter's shot: one arrow, aimed where you're going
                    new Shoot(12, 1, projectileIndex: 0, predictive: 1, coolDown: 900),
                    new Shoot(10, 3, shootAngle: 20, projectileIndex: 1, coolDown: 2000),
                    // the dark of the moon, now and then
                    new Shoot(8, 6, shootAngle: 60, projectileIndex: 2, fixedAngle: 0, coolDown: 5500, coolDownOffset: 3000),
                    new EntityNotExistsTransition("Apollo", 40, "Grief")
                    ),
                new State("Grief",
                    new Taunt("Brother! I will hunt every one of you down!"),
                    new Flash(0xC8D4FF, 0.15, 8),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(1400, "Wrath")
                    ),
                new State("Wrath",
                    new Prioritize(
                        new Follow(0.8, 14, 6),
                        new Wander(0.5)
                        ),
                    new Shoot(12, 3, shootAngle: 8, projectileIndex: 0, predictive: 1, coolDown: 700),
                    new Shoot(10, 5, shootAngle: 16, projectileIndex: 1, coolDown: 1600),
                    new Shoot(8, 8, shootAngle: 45, projectileIndex: 2, fixedAngle: 0, coolDown: 4000)
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Dexterity", 0.05)
                )
            )
        // ================================================================ Fenrir
        .Init("Fenrir",
            new State(
                new DropPortalOnDeath("Ice Cave Portal", 0.25),
                new State("Idle",
                    new Prioritize(
                        new Wander(0.45)
                        ),
                    new PlayerWithinTransition(11, "Hunt")
                    ),
                new State("Hunt",
                    new Prioritize(
                        new Follow(0.9, 14, 1.5),
                        new Wander(0.45)
                        ),
                    new Shoot(4, 3, shootAngle: 22, projectileIndex: 0, predictive: 0.4, coolDown: 650),
                    new Shoot(10, 5, shootAngle: 14, projectileIndex: 1, coolDown: 1700),
                    // he marks where his prey is heading and lands on it
                    new LeapStrike(12, 2.5, 130, 1200, new Cooldown(6500, 1000), 2, 10),
                    new Spawn("Fenrir Pup", maxChildren: 3, initialSpawn: 0, coolDown: 8000),
                    new HpLessTransition(0.4, "Unbound"),
                    new NoPlayerWithinTransition(18, "Idle")
                    ),
                new State("Unbound",
                    new Taunt("The chain breaks! Run, little things!"),
                    new Flash(0xFF3020, 0.2, 6),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Shoot(0, 16, shootAngle: 22.5, projectileIndex: 3, fixedAngle: 0, coolDownOffset: 800, coolDown: 9999),
                    new TimedTransition(1400, "Frenzy")
                    ),
                new State("Frenzy",
                    new Prioritize(
                        new Follow(1.1, 14, 1.5),
                        new Wander(0.5)
                        ),
                    new Shoot(4, 4, shootAngle: 20, projectileIndex: 0, predictive: 0.4, coolDown: 550),
                    new Shoot(0, 8, shootAngle: 45, projectileIndex: 3, fixedAngle: 0, rotateAngle: 20, coolDown: 1900),
                    new LeapStrike(12, 2.5, 140, 1000, new Cooldown(3800, 800), 2, 12),
                    new Spawn("Fenrir Pup", maxChildren: 4, initialSpawn: 0, coolDown: 6000)
                    )
                ),
            new Threshold(0.01,
                LootTemplates.MountainDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Defense", 0.075)
                )
            )
        .Init("Fenrir Pup",
            new State(
                new State("Run",
                    new Prioritize(
                        new Follow(1.2, 10, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(5, 1, projectileIndex: 0, predictive: 0.3, coolDown: 900),
                    new EntityNotExistsTransition("Fenrir", 30, "Gone")
                    ),
                new State("Gone",
                    new Vanish()
                    )
                ))
        ;
    }
}
