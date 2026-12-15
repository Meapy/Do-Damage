using System.Collections.Generic;
using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Puppet Master's Theatre as Exalted Sanctum remade it (AGPL-3.0, as this repository; its
    // BehaviorDb.PuppetTheatre.cs): the Puppet Master's rounds, clones and final act, the Oryx
    // Puppet in its treasure room, and a puppet of every class. Our loot. Speeds: theirs x moves
    // 5.55x + 0.74 tiles a second; our Follow, Wander, StayBack and ReturnToSpawn take a fifth of
    // that, Orbit and TheatreStep all of it.
    partial class BehaviorDb
    {
        private const uint PuppetRed = 0xffff0000;

        // a puppet that walks at you at `tilesPerSecond`, and wanders half as fast
        private static IStateChildren PuppetWalk(double tilesPerSecond) =>
            new Prioritize(
                new Follow(tilesPerSecond / 5, 9, 3),
                new Wander(PuppetHalf(tilesPerSecond))
                );

        // one that keeps three tiles off, closing in from further (unless it only backs off)
        private static IStateChildren PuppetKeepAway(double tilesPerSecond, bool advance = true) =>
            advance
                ? new Prioritize(new StayBack(tilesPerSecond / 5, 3), new Follow(tilesPerSecond / 5, 9, 4), new Wander(PuppetHalf(tilesPerSecond)))
                : new Prioritize(new StayBack(tilesPerSecond / 5, 3));

        // their wander is half their speed x, so (2.775x + 0.74) tiles a second
        private static double PuppetHalf(double tilesPerSecond) => ((tilesPerSecond - 0.74) / 2 + 0.74) / 5;

        private static IStateChildren PuppetCircle() =>
            new Prioritize(
                new Orbit(3.0, 3, 9),
                new Wander(0.37)
                );

        private static MobDrops[] PuppetLoot() => new MobDrops[]
        {
            new ItemLoot("Health Potion", 0.1),
            new ItemLoot("Magic Potion", 0.1),
            new Threshold(0.01,
                new TierLoot(7, ItemType.Weapon, 0.04),
                new TierLoot(7, ItemType.Armor, 0.04),
                new TierLoot(3, ItemType.Ability, 0.03),
                new TierLoot(3, ItemType.Ring, 0.03)
                )
        };

        // four turning streams of puppet strings from the Puppet Master
        private static IStateChildren[] MasterSpiral() => new IStateChildren[]
        {
            new Shoot(30, 4, 90, 3, fixedAngle: 180, rotateAngle: 10, coolDown: 400),
            new Shoot(30, 4, 90, 3, fixedAngle: 275, rotateAngle: -10, coolDown: 400)
        };

        // one round of his: spirals, a chase, three helpers, a single spiral; `cut` below which
        // health he skips to the next round's `cutTo`
        private static State MasterRound(string prefix, double? cut, string cutTo)
        {
            var children = new List<IStateChildren> { new HpLessTransition(0.55, "clones") };
            if (cut != null)
                children.Add(new HpLessTransition(cut.Value, cutTo));
            var spiral = new List<IStateChildren>
            {
                new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                new TheatreStep(0, 5, 3.5),
                new TimedTransition(8000, prefix + "chase")
            };
            spiral.AddRange(MasterSpiral());
            children.Add(new State(prefix + "spiral", spiral.ToArray()));
            children.Add(new State(prefix + "chase",
                new Follow(1.0, 20, 2),
                new Shoot(15, 1, projectileIndex: 2, coolDown: 450),
                new TimedTransition(5000, prefix + "trio")
                ));
            children.Add(new State(prefix + "trio",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Taunt("Watch them dance, hero, as they drain your life away!"),
                new TheatreSummon(new[] { "Puppet Wizard 2" }, 9, 1000, first: true),
                new TheatreSummon(new[] { "Puppet Knight 2" }, 9, 1000, first: true),
                new TheatreSummon(new[] { "Puppet Priest 2" }, 9, 1000, first: true),
                new TimedTransition(4000, prefix + "single")
                ));
            children.Add(new State(prefix + "single",
                new Shoot(30, 4, 90, 3, fixedAngle: 180, rotateAngle: 10, coolDown: 400),
                new TimedTransition(8000, prefix + "spiral")
                ));
            return new State(prefix, children.ToArray());
        }

        private static State PuppetPriest() =>
            new State(
                new Orbit(4.07, 3, 15, "The Puppet Master"),
                new HealGroup(10, "Master", coolDown: 5030, healAmount: 75)
                );

        private static State OryxPuppetRings(int offset) =>
            new State(
                new Shoot(12, 20, 18, 2, fixedAngle: 0, coolDownOffset: offset, coolDown: 4800),
                new Shoot(12, 18, 20, 2, fixedAngle: 0, coolDownOffset: offset + 1600, coolDown: 4800),
                new Shoot(12, 15, 24, 2, fixedAngle: 0, coolDownOffset: offset + 3200, coolDown: 4800)
                );

        // a bomb's fuse and blast: ten shots round it, then (the Sorcerer's own) two more bombs
        private static State PuppetBomb(bool more) =>
            new State(
                new Flash(0xffe23006, 0.2, 5),
                new State("lit", new TimedTransition(1600, "blow")),
                new State("blow", new IStateChildren[]
                    {
                        new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                        more ? new TheatreSummon(new[] { "Sorc Bomb Thrower" }, 1, 100000, first: true) : null,
                        new TimedTransition(100, "spent")
                    }.Where0()),
                new State("spent", new Decay(0))
                );

        private _ Puppet = () => Behav()
        .Init("The Puppet Master",
            new State(
                new ScaleHP2(20),
                new DropPortalOnDeath("Puppet Encore Portal", 1, 0, 0f, 2f, 120),
                new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
                new State("asleep",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(6, "welcome")
                    ),
                new State("welcome",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "Welcome to the Final Act, my friends. My puppets require life essence in order to continue performing..."),
                    new TimedTransition(4030, "essence")
                    ),
                new State("essence",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffffff, 0.2, 10),
                    new Taunt(true, "It's not much, but your lives will have to do for now!"),
                    new TimedTransition(2000, "Aspiral")
                    ),
                MasterRound("A", 0.95, "Bchase"),
                MasterRound("B", 0.80, "Ctrio"),
                MasterRound("C", null, null),
                new State("clones",
                    new HpLessTransition(0.25, "final"),
                    new EntitiesNotExistsTransition(30, "final", "False Puppet Master"),
                    new State("vanish",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Find me if you can hero, or die trying!"),
                        new TheatreSummon(new[] { "False Puppet Master" }, 5, 200, first: true),
                        new TimedTransition(3000, "guarded")
                        ),
                    new State("disguised",
                        new Wander(0.81),
                        new Shoot(15, 6, 60, 0, fixedAngle: 270, coolDown: 2500),
                        new Shoot(12, 3, 9, 2, coolDown: 2000),
                        new State("guarded",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "armored")
                            ),
                        new State("armored",
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new TimedTransition(3000, "guarded")
                            )
                        )
                    ),
                new State("final",
                    new HpLessTransition(0.16, "dying"),
                    new ReturnToSpawn(0.93),
                    new Taunt(true, "Lucky guess hero, but I've run out of time to play games with you. It is time that you died!"),
                    new Flash(0xffffffff, 0.2, 10),
                    new State("brace",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TheatreSummon(new[] { "Puppet Wizard 2" }, 9, 1000, first: true),
                        new TheatreSummon(new[] { "Puppet Knight 2" }, 9, 1000, first: true),
                        new TheatreSummon(new[] { "Puppet Priest" }, 9, 1000, first: true),
                        new TimedTransition(3000, "act")
                        ),
                    new State("act",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new TheatreStep(0, 1.4, 3.5),
                        new Shoot(30, 4, 90, 3, fixedAngle: 180, rotateAngle: 10, coolDown: 400),
                        new Shoot(30, 4, 90, 3, fixedAngle: 275, rotateAngle: -10, coolDown: 400),
                        new TheatreSummon(new[] { "Puppet Wizard 2" }, 9, 5030),
                        new TheatreSummon(new[] { "Puppet Knight 2" }, 9, 5030),
                        new TheatreSummon(new[] { "Puppet Priest 2" }, 9, 5030)
                        )
                    ),
                new State("dying",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt(true, "NO!!! This cannot be how my story ends!! I WILL HAVE MY ENCORE, HERO!"),
                    new TimedTransition(4000, "curtain")
                    ),
                new State("curtain",
                    new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                    new TimedTransition(100, "gone")
                    ),
                new State("gone",
                    new Suicide()
                    )
                ),
            new ItemLoot("Lil' Puppet Master Generator", 0.01),
            new Threshold(0.01,
                new ItemLoot("Harlequin Armor", 0.005),
                new ItemLoot("Prism of Dancing Swords", 0.005)
                ),
            new Threshold(.005,
                LootTemplates.BasicDrop()
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Attack", 1),
                new ItemLoot("Large Jester Argyle Cloth", 0.1),
                new ItemLoot("Small Jester Argyle Cloth", 0.1),
                new ItemLoot("Theatre Key", 0.01, 0, 0.03)
                ))
        .Init("False Puppet Master",
            new State(
                new State("fooling",
                    new Wander(0.70),
                    new Shoot(15, 6, 60, 0, fixedAngle: 270, coolDown: 3000),
                    new Shoot(12, 3, 9, 2, coolDown: 6000),
                    new HpLessTransition(0.75, "found")
                    ),
                new State("found",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffffff, 0.5, 6),
                    new Taunt(0.2, "You may have killed me, but I am only a pretender.", "I hope you're ready for a plot twist!"),
                    new TimedTransition(3000, "ring")
                    ),
                new State("ring",
                    new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                    new TimedTransition(100, "burst")
                    ),
                new State("burst", new TheatreBurst())
                ))
        .Init("Puppet Wizard 2",
            new State(
                PuppetWalk(5.0),
                new Shoot(30, 15, 24, 0, fixedAngle: 282, coolDown: 3000)
                ),
            new ItemLoot("Health Potion", 0.1))
        .Init("Puppet Knight 2",
            new State(
                PuppetWalk(5.0),
                new Shoot(8, 1, projectileIndex: 1, coolDown: 1000),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 3600)
                ),
            new ItemLoot("Health Potion", 0.1))
        .Init("Puppet Priest", PuppetPriest(), new ItemLoot("Health Potion", 0.1))
        .Init("Puppet Priest 2", PuppetPriest(), new ItemLoot("Health Potion", 0.1))
        .Init("Oryx Puppet",
            new State(
                new ScaleHP2(20),
                new State("asleep",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(6.5, "likeness")
                    ),
                new State("likeness",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt("Am I not an uncanny likeness of Oryx himself?"),
                    new TimedTransition(3000, "show")
                    ),
                new State("show",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt("You don't see the similarity? Well then, let me show you!"),
                    new Flash(0xffffffff, 0.2, 5),
                    new TimedTransition(3000, "superblasts")
                    ),
                new State("superblasts",
                    new Shoot(12, 8, 20, 0, coolDown: 1000),
                    new State("open", new TimedTransition(1000, "braced")),
                    new State("braced", new ConditionEffectBehavior(ConditionEffectIndex.Armored), new TimedTransition(7000, "minions"))
                    ),
                new State("minions",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TheatreStep(0, -1, 3.5),
                    new TheatreSummon(new[] { "Minion Puppet" }, 3, 1010, first: true),
                    new TimedTransition(6050, "grenades")
                    ),
                new State("grenades",
                    new HpLessTransition(0.40, "held40"),
                    new Wander(1.2),
                    new Grenade(2.7, 140, 8, coolDown: 600, color: PuppetRed),
                    new Shoot(10, 1, projectileIndex: 1, fixedAngle: 24, coolDown: 6400),
                    new Shoot(10, 1, projectileIndex: 1, fixedAngle: 153, coolDownOffset: 1600, coolDown: 6400),
                    new Shoot(10, 1, projectileIndex: 1, fixedAngle: 72, coolDownOffset: 3200, coolDown: 6400),
                    new Shoot(10, 1, projectileIndex: 1, fixedAngle: 215, coolDownOffset: 4800, coolDown: 6400)
                    ),
                new State("held40",
                    new TheatreHold(0.40),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new ReturnToSpawn(1.26),
                    new TimedTransition(1000, "south")
                    ),
                new State("south",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TheatreStep(0, 7, 6.3),
                    new TimedTransition(1200, "guardians")
                    ),
                new State("guardians",
                    new HpLessTransition(0.25, "held25"),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Taunt("I may not have all the power of Oryx, but my artifacts should still be enough to kill the likes of you!"),
                    new TossObject("Mini Guardian Element", 2, 0, coolDown: 999999),
                    new TossObject("Mini Guardian Element", 2, 90, coolDown: 999999),
                    new TossObject("Mini Guardian Element", 2, 180, coolDown: 999999),
                    new TossObject("Mini Guardian Element", 2, 270, coolDown: 999999),
                    OryxPuppetRings(1400)
                    ),
                new State("held25",
                    new TheatreHold(0.25),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2000, "rings")
                    ),
                new State("rings",
                    new HpLessTransition(0.16, "nooo"),
                    OryxPuppetRings(0)
                    ),
                new State("nooo",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Taunt("Nooooo! This cannot be!"),
                    new TimedTransition(3000, "gone")
                    ),
                new State("gone", new Suicide())
                ),
            new Threshold(0.01,
                new ItemLoot("Potion of Attack", 0.5),
                new TierLoot(8, ItemType.Weapon, 0.2),
                new TierLoot(9, ItemType.Weapon, 0.15),
                new TierLoot(3, ItemType.Ability, 0.2),
                new TierLoot(4, ItemType.Ability, 0.15),
                new TierLoot(8, ItemType.Armor, 0.2),
                new TierLoot(9, ItemType.Armor, 0.15),
                new TierLoot(4, ItemType.Ring, 0.1),
                new ItemLoot("Small Jester Argyle Cloth", 0.03),
                new ItemLoot("Large Jester Argyle Cloth", 0.02),
                new ItemLoot("Harlequin Armor", 0.005),
                new ItemLoot("Prism of Dancing Swords", 0.005)
                ))
        .Init("Minion Puppet",
            new State(
                PuppetWalk(6.9),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 600),
                new Shoot(8, 3, 9, 1, coolDown: 2200)
                ),
            new ItemLoot("Health Potion", 0.1))
        .Init("Mini Guardian Element",
            new State(
                new Orbit(12.95, 2, 10, "Oryx Puppet"),
                new Shoot(10, 3, 16, 0, coolDown: 1400)
                ))
        .Init("Archer Puppet",
            new State(
                PuppetWalk(3.0),
                new Shoot(9, 3, 14, 0, coolDown: 2000),
                new Shoot(15, 1, projectileIndex: 1, coolDownOffset: 12000, coolDown: 24000)
                ), PuppetLoot())
        .Init("Assassin Puppet",
            new State(
                PuppetWalk(6.0),
                new Shoot(12, 1, projectileIndex: 0, coolDown: 1000),
                new Grenade(2.7, 140, 8, coolDown: 3600, color: PuppetRed)
                ), PuppetLoot())
        .Init("Bard Puppet",
            new State(
                PuppetWalk(3.0),
                new State("plain",
                    new Shoot(8, 3, 9, 0, coolDown: 1400),
                    new TimedTransition(6000, "buffed")
                    ),
                new State("buffed",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new ConditionEffectBehavior(ConditionEffectIndex.Inspired),
                    new Shoot(12, 3, 9, 1, coolDown: 1400),
                    new Flash(0xff2c6b80, 1.4, 4),
                    new TimedTransition(6000, "plain")
                    )
                ), PuppetLoot())
        .Init("Druid Puppet",
            new State(
                new State("human",
                    PuppetKeepAway(3.0),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 800),
                    new HpLessTransition(0.5, "change")
                    ),
                new State("change",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffffff, 0.2, 5),
                    new TimedTransition(800, "beast")
                    ),
                new State("beast",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                    new SetAltTexture(1),
                    PuppetKeepAway(3.0),
                    new Shoot(8, 3, 12, 1, coolDown: 800)
                    )
                ), PuppetLoot())
        .Init("Healer Puppet",
            new State(
                PuppetWalk(2.75),
                new Shoot(9, 1, projectileIndex: 0, coolDown: 1000),
                new HealGroup(4.8, "Healers", coolDown: 4030, healAmount: 100)
                ), PuppetLoot())
        .Init("Huntress Puppet",
            new State(
                PuppetWalk(4.5),
                new Shoot(10, 1, projectileIndex: 0, coolDown: 1300),
                new Grenade(2.7, 0, 5, coolDown: 1600, effect: ConditionEffectIndex.Slowed, effectDuration: 1500, color: PuppetRed)
                ), PuppetLoot())
        .Init("Mystic Puppet",
            new State(
                PuppetKeepAway(2.5, false),
                new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                new Shoot(10, 1, projectileIndex: 1, coolDown: 1000)
                ), PuppetLoot())
        .Init("Necromancer Puppet",
            new State(
                PuppetKeepAway(2.5, false),
                new Shoot(10, 1, projectileIndex: 0, coolDown: 800)
                ), PuppetLoot())
        .Init("Ninja Puppet",
            new State(
                PuppetWalk(3.2),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 1400)
                ), PuppetLoot())
        .Init("Paladin Puppet",
            new State(
                PuppetWalk(4.0),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 2000),
                new HealSelf(coolDown: 600, amount: 175)
                ), PuppetLoot())
        .Init("Rogue Puppet",
            new State(
                new Shoot(9, 1, projectileIndex: 0, coolDown: 1000),
                new State("waiting",
                    new SetAltTexture(0),
                    new PlayerWithinTransition(15, "seen")
                    ),
                new State("seen",
                    new SetAltTexture(0),
                    new NoPlayerWithinTransition(15, "waiting"),
                    new TimedTransition(3000, "unseen")
                    ),
                new State("unseen",
                    new SetAltTexture(1),
                    new Wander(0.93),
                    new TimedTransition(3000, "seen")
                    )
                ), PuppetLoot())
        .Init("Samurai Puppet",
            new State(
                PuppetWalk(3.0),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 1000),
                new TheatreWall(8, 1, 2200)
                ), PuppetLoot())
        .Init("Sorcerer Puppet",
            new State(
                PuppetWalk(3.0),
                new Shoot(9, 1, projectileIndex: 0, coolDown: 800),
                new TossObject("Puppet Bomb", 4, coolDown: 9000, coolDownOffset: 2000)
                ), PuppetLoot())
        .Init("Puppet Bomb", PuppetBomb(true))
        .Init("Puppet Bomb 2", PuppetBomb(false))
        .Init("Sorc Bomb Thrower",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new TossObject("Puppet Bomb 2", 4, coolDown: 999999, minAngle: 0, maxAngle: 360),
                new TossObject("Puppet Bomb 2", 3, coolDown: 999999, coolDownOffset: 200, minAngle: 0, maxAngle: 360),
                new Decay(3200)
                ))
        .Init("Summoner Puppet",
            new State(
                PuppetKeepAway(2.1),
                new Shoot(9, 1, projectileIndex: 0, coolDown: 1600),
                new Shoot(9, 1, projectileIndex: 1, coolDownOffset: 800, coolDown: 1600),
                new TheatreSummon(new[] { "Warrior Puppet", "Mystic Puppet", "Huntress Puppet", "Necromancer Puppet", "Ninja Puppet",
                    "Healer Puppet", "Trickster Puppet", "Assassin Puppet", "Rogue Puppet" }, 2, 5500, 2500, first: true)
                ), PuppetLoot())
        .Init("Trickster Puppet",
            new State(
                PuppetCircle(),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 800),
                new State("one",
                    new TheatreSummon(new[] { "Trickster Decoys" }, 1, 1000, first: true),
                    new HpLessTransition(0.8, "two")
                    ),
                new State("two",
                    new TheatreSummon(new[] { "Trickster Decoys" }, 1, 1000, first: true)
                    )
                ), PuppetLoot())
        .Init("Trickster Decoys",
            new State(
                PuppetCircle(),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 800)
                ))
        .Init("Warrior Puppet",
            new State(
                new State("calm",
                    PuppetWalk(3.0),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 2000),
                    new TimedTransition(4030, "berserk")
                    ),
                new State("berserk",
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 200),
                    new TimedTransition(4030, "calm")
                    )
                ), PuppetLoot())
        .Init("Puppet Wizard",
            new State(
                PuppetWalk(5.0),
                new Shoot(32, 15, 24, 0, fixedAngle: 282, coolDown: 2000)
                ), PuppetLoot())
        .Init("Puppet Knight",
            new State(
                PuppetWalk(5.0),
                new Shoot(8, 1, projectileIndex: 1, coolDown: 1000),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 3400)
                ), PuppetLoot());
    }

    internal static class PuppetChildren
    {
        // the children given, those that are null left out
        public static IStateChildren[] Where0(this IStateChildren[] children) => System.Array.FindAll(children, c => c != null);
    }
}
