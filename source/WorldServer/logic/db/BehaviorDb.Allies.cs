using Shared.resources;
using System.Linq;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ Allies = () => Behav()
        // the Ghostly Prism's bomb: after 2.4 s it bursts for 500 within 6 tiles
        .Init("Spirit Prism Bomb",
            new State(
                new TimedTransition(2400, "explode"),
                new State("0"),
                new State("explode",
                    new AllyAOE(500, 500, 6, 0x8fd8ff),
                    new Suicide()
                    )
                )
            )
        // the Genesis Spell's four portals (2.5 tiles out from the cursor each way): for 4 s each zaps
        // the nearest enemy within 6 tiles for 250 every 0.8 s
        .Init("Genesis Spell Portal 1", GenesisPortal())
        .Init("Genesis Spell Portal 2", GenesisPortal())
        .Init("Genesis Spell Portal 3", GenesisPortal())
        .Init("Genesis Spell Portal 4", GenesisPortal())
        // Oryx's Escutcheon's beams (three, 0.8 s apart): each falls from the sky for 850-950 within
        // 2.25 tiles, stunning for 1.4 s. (The helpers that are GameObjects go with Decay: Suicide is
        // for characters.)
        .Init("Oryx's Escutcheon Effect 1",
            new State(
                new AllyAOE(850, 950, 2.25f, 0xffe066, 1000000, effect: ConditionEffectIndex.Stunned, effectMs: 1400, beam: true),
                new Decay(500)
                )
            )
        // the Chaotic Scripture's Chaos Beam on the cursor: 1800-2200 within 2.5 tiles, ignoring defense
        // (look 29: the beam slamming down and the rift it leaves, in the Rust client's particles/relic.rs)
        .Init("Chaotic Scripture Effect",
            new State(
                new TimedTransition(100, "strike"),
                new State("0"),
                new State("strike",
                    new AllyAOE(1800, 2200, 2.5f, 0xb44cff, beam: true, fx: 29),
                    new Suicide()
                    )
                )
            )
        // the Battalion Banner's banner: for 4 s, 400-600 a second within 6 tiles, and Damaging to the
        // players within 3
        .Init("Battalion Banner Effect",
            new State(
                new AllyAOE(400, 600, 6, 0xf5f512, 1000),
                new ConditionAura(3, ConditionEffectIndex.Damaging, 1000),
                new Decay(4000)
                )
            )
        // the Sword of Dark Enchantment's orb (a shot's 15% chance, every 2 s at most): for 4 s it
        // stays by its summoner and zaps the nearest enemy within 5 tiles for 220-280 every 0.5 s,
        // about a fifth more damage for a Warrior at full Attack and Dexterity
        .Init("Dark Enchantment Orb", new State(
            new AllyFollow(1.4, 10, 1.5),
            new AllyZap(5, 220, 280, 500, 0x9b30ff),
            new Decay(4000)
            ))
        // the Elysian Staff's halo (a shot's 10% chance, every 6 s at most): for 5 s it circles its
        // summoner and fires two Holy Orbs straight at the nearest enemy every second
        .Init("Elysian Halo", new State(
            new AllyOrbit(2, 120),
            new AllyShoot(10, 2, 8, projectileIndex: 0, coolDown: 1000),
            new Decay(5000)
            ))
        // the Wisp Caller imprint's wisps (Player.Imprints.cs gives their effects): each circles its
        // summoner for 5 s
        .Init("Wisp of Life", new State(new AllyOrbit(1.5, 140), new Decay(5000)))
        .Init("Wisp of Warding", new State(new AllyOrbit(1.5, 140), new Decay(5000)))
        .Init("Wisp of Ruin", new State(new AllyOrbit(1.5, 140), new Decay(5000)))
        // the Hivemaster Helm's bees: for 6 s they stay by their summoner and sting the nearest enemy
        // within 4 tiles for 120 every 0.6 s; the red one's stings curse half the time
        .Init("EH Ability Bee 1", HiveBee(ConditionEffectIndex.Curse))
        .Init("EH Ability Bee 2", HiveBee(null))
        .Init("EH Ability Bee 3", HiveBee(null))
        // the Marble Seal's eye: for 4.5 s, Armored, Damaging and Healing (2 s, renewed) within 4 tiles
        .Init("Eye of Marble",
            new State(
                new ConditionAura(4, ConditionEffectIndex.Armored, 2000),
                new ConditionAura(4, ConditionEffectIndex.Damaging, 2000),
                new ConditionAura(4, ConditionEffectIndex.Healing, 2000),
                new Decay(4500)
                )
            )
        // the Cave Dweller Trap's sentry: for 5 s it zaps the nearest enemy within 8 tiles for 350 every
        // 0.8 s, its crystal glinting
        .Init("Crystal Sentry",
            new State(
                new AllyZap(8, 350, 350, 800, 0xff68a0b0),
                new Decay(5000),
                new State("1",
                    new SetAltTexture(1),
                    new TimedTransition(200, "2")
                    ),
                new State("2",
                    new SetAltTexture(2),
                    new TimedTransition(200, "3")
                    ),
                new State("3",
                    new SetAltTexture(3),
                    new TimedTransition(200, "4")
                    ),
                new State("4",
                    new SetAltTexture(4),
                    new TimedTransition(200, "1")
                    )
                )
            )
        // Lightning in a Bottle's bolt: falls on the spot for 300 within 2.5 tiles, ignoring defense,
        // and holds what it hits in Stasis for 1.8 s; the flash is gone a moment later
        .Init("Bottled Lightning",
            new State(
                new AllyAOE(300, 300, 2.5f, 0xffffff00, 1000000, effect: ConditionEffectIndex.Stasis, effectMs: 1800, beam: true),
                new Decay(700)
                )
            )
        // the Trap of the Vile Spirit's three ghost ships: for 4 s they sail round where it landed,
        // 1.5 tiles out, each firing a ghostly bolt at the nearest enemy within 7 tiles every 0.5 s,
        // 120-160 and Slowed for 2 s
        .Init("Vile Spirit Ship",
            new State(
                new AllyCircle(1.5, 90),
                new AllyZap(7, 120, 160, 500, 0xff7dff9a, ConditionEffectIndex.Slowed, 2000),
                new Decay(4000)
                )
            )
        // the Fool's Prism's (and Trick White Bag's) fake bag goes after 40 s
        .Init("Fake White Bag", new State(new Decay(40000)))
        .Init("Divinity Effect",
            new State(
                new TimedTransition(100, "suicide"),
                new State("0"),
                new State("suicide",
                    new AllyAOE(600, 800, 2.25f, 0xffff00),
                    new Suicide()
                    )
                )
            )
        // the Tome of the Mushroom Tribes' mushroom: for 3 s it heals the players within 6.5 tiles, the ten
        // most hurt, 55 at once and 55 more each second after (165 in all, before Wisdom)
        .Init("Healing Shroom",
            new State(
                new AllyHeal(6.5f, 55, 10, 3, 1000),
                new Decay(3000)
                )
            )
        // the Orb of Aether's rift: for 4 s it holds the enemies within 2.5 tiles Paralyzed and those within
        // 4.5 Slowed. It and what it leaves on them end before the orb's 5 s cooldown does, so one Mystic
        // can't hold them for good.
        .Init("Aether Trap",
            new State(
                new AllyAura(4.5f, ConditionEffectIndex.Slowed, 1200, 1000, 0xffb36bff),
                new AllyAura(2.5f, ConditionEffectIndex.Paralyzed, 700, 500),
                new Decay(4000),
                new State("open",
                    new SetAltTexture(1, 3, 100),
                    new TimedTransition(500, "held")
                    ),
                new State("held",
                    new SetAltTexture(4, 5, 200, true)
                    )
                )
            )
        // the Perennial Cranium's flower: for 5 s, 125 to every enemy within 3.5 tiles every 0.8 s, and 25
        // health each time to the 5 most hurt players there; it opens and shuts as it feeds.
        // (AllyAOE waits a tick longer than it's told.)
        .Init("Perennial Cranium Flower",
            new State(
                new AllyAOE(125, 125, 3.5f, 0xffff7fa0, 700),
                new AllyHeal(3.5f, 25, 5, 7, 800, wisdom: false, ring: false),
                new SetAltTexture(1, 2, 300, true),
                new Decay(5000)
                )
            )
        // Hanagasaku's bud: grows through its six pictures and bursts 1.5 s after it's planted (the
        // transition and the state after it take a tick each) for 900 within 3 tiles
        .Init("Hanagasaku Bud Bomb",
            new State(
                new State("grow",
                    new SetAltTexture(1, 6, 100),
                    new TimedTransition(1300, "burst")
                    ),
                new State("burst",
                    new AllyAOE(900, 900, 3, 0xffff7fa0, 1000000),
                    new Decay(200)
                    )
                )
            )
        // the Honeytomb Snare: armed after a second, then six times, a second apart, 125 to every enemy within
        // 6.5 tiles and Slowed for 1.2 s, so they stay slow while it lies there
        .Init("EH Trap Helper",
            new State(
                new AllyAOE(125, 125, 6.5f, 0xffffc300, 900, 1000, ConditionEffectIndex.Slowed, 1200),
                new Decay(6500)
                )
            )
        // the Mimicry Trap's lure, in the middle of the trap: monsters go for it for 3 s
        .Init("Mimicry Decoy",
            new State(
                new ActAsDecoy(3000),
                new Decay(3000)
                )
            )
        // the Lifebringing Lotus: for 4 s the players within 3 tiles are Healing and Berserk
        .Init("ST Huntress Trap",
            new State(
                new AllyRing(3, 0xff7fff00),
                new ConditionAura(3, ConditionEffectIndex.Healing, 1000),
                new ConditionAura(3, ConditionEffectIndex.Berserk, 1000),
                new Decay(4000)
                )
            )
        // the Painbow: twelve bursts 0.6 s apart, 70-130 within 4 tiles, through the rainbow twice
        .Init("Painbow Bomb",
            new State(
                RainbowBurst(0xffff3b3b, 0),
                RainbowBurst(0xffff9a2e, 1),
                RainbowBurst(0xffffe83b, 2),
                RainbowBurst(0xff4be04b, 3),
                RainbowBurst(0xff3b8bff, 4),
                RainbowBurst(0xffb04bff, 5),
                new Decay(7100)
                )
            )
        // the Slurpian Sea Scroll: two waves 0.4 s apart, each 650-950 within 3 tiles
        .Init("Slurp Spell Explosion",
            new State(
                new AllyAOE(650, 950, 3, 0xff01ffff, 1000000),
                new AllyAOE(650, 950, 3, 0xff01ffff, 1000000, 400),
                new Decay(700)
                )
            )
        // the Wavecrest Concertina's parrots, 450 within 2 tiles each second for 3 s: the thrown one flies
        // round where it lands, the one that guards you round you
        .Init("Concertina Big Parrot",
            new State(
                new AllyCircle(1.5, 180),
                new AllyAOE(450, 450, 2, 0xfffff5c7, 900),
                new Decay(2900)
                )
            )
        .Init("Concertina Small Parrot",
            new State(
                new AllyOrbit(1.5, 220),
                new AllyAOE(450, 450, 2, 0xfffff5c7, 900),
                new Decay(2900)
                )
            )
        // the Orb of Conquest's beacon: three bursts in 2 s, each smaller, harder and Cursing longer
        .Init("AoO Beacon Of Blight",
            new State(
                new AllyAOE(400, 400, 5, 0xffa10020, 1000000, 600, ConditionEffectIndex.Curse, 3000),
                new AllyAOE(500, 500, 4, 0xffa10020, 1000000, 1300, ConditionEffectIndex.Curse, 6000),
                new AllyAOE(600, 600, 3, 0xffa10020, 1000000, 2000, ConditionEffectIndex.Curse, 9000),
                new Decay(2100)
                )
            )
        // the Tyrant's Toxin's three clusters, 1.5 tiles out: each bursts half a second after the bomb
        // does, 550 within 2.5 tiles, so what stands in the middle takes all three
        .Init("AoOPoison Cluster 1", ToxinCluster(90))
        .Init("AoOPoison Cluster 2", ToxinCluster(210))
        .Init("AoOPoison Cluster 3", ToxinCluster(330))
        // the Blacklight Artifice's wounds: laid with the trap and sprung as it is, 750 over 5 s to every
        // enemy within 6 tiles
        .Init("AoO Trap Snare",
            new State(
                new AllyPoison(3, 0, 750, 5000, 0xff1d1e29, 6),
                new Decay(10000)
                )
            )
        // the Demon Lord's Skull's demon: for 6 s it runs at the nearest enemy and strikes it for 250
        // every 0.4 s, from within 2 tiles
        .Init("AoO Skull Minion",
            new State(
                new AllyCharge(1.4, 10, 1),
                new AllyZap(2, 250, 250, 400, 0xffd6471c),
                new Decay(5900)
                )
            )
        // the Tome of the Tarnished Gods' orbs, by the priest for 6 s. The Holy one, below 400 health: 60
        // (raised by Wisdom, as a tome's heal is) to the 15 most hurt within 6.5 tiles, three times
        .Init("AoOTomeHelper",
            new State(
                new AllyFollow(1.4, 10, 1),
                new AllyHeal(6.5f, 60, 15, 3, 2000),
                new Decay(6000)
                )
            )
        // the Darkness one, above: 350 to every enemy within 6 tiles, four times 1.5 s apart
        .Init("AoOTomeHelperTwo",
            new State(
                new AllyFollow(1.4, 10, 1),
                new AllyAOE(350, 350, 6, 0xff6a1b9a, 1400),
                new Decay(5900)
                )
            )
        // the Chief's War Horn's banner: for 5 s the players within 4 tiles are Berserk
        .Init("AoOLute Banner",
            new State(
                new ConditionAura(4, ConditionEffectIndex.Berserk, 1000),
                new Decay(5000)
                )
            )
        // the Pharaoh's Requiem's mask: for 5 s, Weak for 3 s to the enemies within 2.5 tiles, every second
        .Init("Lullaby Pharaoh Mask",
            new State(
                new AllyAura(2.5f, ConditionEffectIndex.Weak, 3000, 1000, 0xffe0a800),
                new Decay(5000)
                )
            )
        // the Diplomatic Robe's portal: for 4 s it zaps the nearest enemy within 5 tiles for 125 every
        // 0.4 s. (250, as its tooltip had it, was 625 a second for being shot at, more than most weapons' extras.)
        .Init("Genesis Spell Portal Rand",
            new State(
                new AllyZap(5, 125, 125, 400, 0xffc800ff),
                new Decay(3900)
                )
            )
        // the Fractured Gemstone Wakizashi's star: for 5 s it circles you and strikes the nearest enemy
        // within 5 tiles for 350 every 0.8 s, Exposing it for 4 s
        .Init("Friendly Neighborhood Gemstone",
            new State(
                new AllyOrbit(1.5, 200),
                new AllyZap(5, 350, 350, 800, 0xffb9b4ff, ConditionEffectIndex.Exposed, 4000),
                new Decay(5000)
                )
            )
        // the Performer's Hat's dove: for 5 s, 200 to the nearest enemy within 5 tiles every 0.5 s
        .Init("Magic Dove",
            new State(
                new AllyFollow(1.4, 10, 1.5),
                new AllyZap(5, 200, 200, 500, 0xffffffff),
                new Decay(4900)
                )
            )
        // the Oryxmas ornaments' trees: for 4 s, 50 to every enemy within 3 tiles every 0.2 s, and each its
        // own spirit
        .Init("Energized Tree", OryxmasTree(new ConditionAura(3, ConditionEffectIndex.Energized, 1000)))
        .Init("Weak Tree", OryxmasTree(new AllyAura(3, ConditionEffectIndex.Weak, 1000, 500)))
        .Init("Exposed Tree", OryxmasTree(new AllyAura(3, ConditionEffectIndex.Exposed, 1000, 500)))
        .Init("Combined Tree", OryxmasTree(
            new ConditionAura(3, ConditionEffectIndex.Energized, 1000),
            new AllyAura(3, ConditionEffectIndex.Weak, 1000, 500),
            new AllyAura(3, ConditionEffectIndex.Exposed, 1000, 500)))
        // the Soul's Guidance's soul: it stays by you and takes the nearest enemy within 6 tiles for 100
        // and 500 over 5 s; after 7.6 s it bursts, Cursing the enemies within 3 tiles for 4 s
        .Init("Guided Forgotten Soul",
            new State(
                new State("strike",
                    new AllyFollow(1.4, 10, 1.5),
                    new AllyPoison(6, 100, 500, 5000, 0xff3fa9ff),
                    new TimedTransition(7500, "burst")
                    ),
                new State("burst",
                    new AllyAura(3, ConditionEffectIndex.Curse, 4000, 1000000, 0xff3fa9ff),
                    new Decay(300)
                    )
                )
            )
        // the Tiara of Eggscellent Sturdiness's bunny: for 10 s, 30 health every 2 s to the 4 most hurt
        // players within 4 tiles
        .Init("Easter Bunny",
            new State(
                new AllyFollow(1.4, 10, 1.5),
                new AllyHeal(4, 30, 4, 5, 2000, wisdom: false, ring: false),
                new Decay(10000)
                )
            )
        // the Drake Eggs' drakes, one of a kind each (noStack): by you for 30 s, each at the nearest enemy
        // within 6 tiles as its egg says; the white one heals
        .Init("Purple Drake", Drake(new AllyZap(6, 150, 150, 1000, 0xff7a5cff)))
        .Init("White Drake", Drake(new AllyHeal(5, 30, 3, 15, 2000, wisdom: false, ring: false)))
        .Init("Blue Drake", Drake(new AllyZap(6, 100, 100, 4000, 0xff3b8bff, ConditionEffectIndex.Paralyzed, 1000)))
        .Init("Orange Drake", Drake(new AllyZap(6, 100, 100, 6000, 0xffff9a2e, ConditionEffectIndex.Stasis, 1500)))
        .Init("Green Drake", Drake(new AllyZap(6, 100, 100, 1500, 0xff4be04b, ConditionEffectIndex.Slowed, 2000)))
        .Init("Yellow Drake", Drake(new AllyZap(6, 120, 120, 1000, 0xffffe83b, ConditionEffectIndex.Bleeding, 3000)))
        // Rock Candy: goes off half a second after it's put down, 350 within 3 tiles
        .Init("Rock Candy Grenade",
            new State(
                new AllyAOE(350, 350, 3, 0xffff8fd0, 1000000, 500),
                new Decay(700)
                )
            )
        .Init("Killer Shroom",
            new State(
                new Decay(4800),
                new AllyAOE(1000, 1000, 3, 0xff1919, 1200),
                new State("0",
                    new SetAltTexture(0),
                    new TimedTransition(500, "1")
                    ),
                new State("1",
                    new SetAltTexture(1),
                    new TimedTransition(500, "0")
                    ),
                new State("suicide",
                    new Suicide()
                    )
                )
            )
        .Init("Pirate Ally",
            new State(
                new TimedTransition(5000, "suicide"),
                new State("attack",
                    new AllyCharge(1, 10, 1),
                    new AllyShoot(10, 3, 30, projectileIndex: 0, coolDown: 500),
                    new NoEntityWithinAllyTransition(10, false, "follow")
                    ),
                new State("follow",
                    new AllyFollow(1, 10, 1.5),
                    new EntityWithinAllyTransition(10, "attack")
                    ),
                new State("suicide",
                    new Suicide()
                    )
                )
            )
        .Init("Admin Cat",
            new State(
                new TimedTransition(60000, "suicide"),
                new State("attack",
                    new AllyCharge(1, 10, 1),
                    new AllyShoot(10, 3, 30, projectileIndex: 0, coolDown: 500),
                    new NoEntityWithinAllyTransition(10, false, "follow")
                    ),
                new State("follow",
                    new AllyFollow(1, 10, 1.5),
                    new EntityWithinAllyTransition(10, "attack")
                    ),
                new State("suicide",
                    new Suicide()
                    )
                )
            )
        .Init("CR Friendly Cnidarian",
            new State(
                new TimedTransition(3000, "suicide"),
                new AllyAOE(600, 600, 2, 0xffa447, 1000),
                new State("0",
                    new SetAltTexture(0),
                    new TimedTransition(1000, "1")
                    ),
                new State("1",
                    new SetAltTexture(1),
                    new TimedTransition(1000, "0")
                    ),
                new State("suicide",
                    new Decay(0)
                    )
                )
            )
        .Init("Cranium Effect",
            new State(
                new State("0",
                    new AllyDamage(150, 5, 200),
                    new AllyFollow(1, 10, 1),
                    new AllyLightning(250, 0x9F2B68, 1000),
                    new TimedTransition(5000, "suicide")
                    ),
                new State("suicide",
                    new Suicide()
                    )
                )
            )
        .Init("Gambler's Fate Effect",
            new State(
                new ActAsDecoy(),
                new State("0",
                    new SetAltTexture(0),
                    new TimedTransition(250, "1")
                    ),
                new State("1",
                    new SetAltTexture(1),
                    new TimedTransition(250, "2")
                    ),
                new State("2",
                    new SetAltTexture(2),
                    new TimedTransition(250, "3")
                    ),
                new State("3",
                    new SetAltTexture(3),
                    new TimedRandomTransition(250, false, "0", "4")
                    ),
                new State("4",
                    new SetAltTexture(4),
                    new TimedTransition(250, "5")
                    ),
                new State("5",
                    new SetAltTexture(5),
                    new TimedTransition(250, "6")
                    ),
                new State("6",
                    new SetAltTexture(6),
                    new TimedTransition(250, "7")
                    ),
                new State("7",
                    new SetAltTexture(7),
                     new TimedRandomTransition(250, false, "4", "decay")
                    ),
                new State("decay",
                    new SetAltTexture(4),
                    new Suicide()
                    )
                )
            );

        private static AllyAOE RainbowBurst(uint color, int nth) => new AllyAOE(70, 130, 4, color, 3500, nth * 600);

        private static State ToxinCluster(int degrees) => new State(
            new AllyCircle(1.5, 0, degrees),
            new AllyAOE(550, 550, 2.5f, 0xffa31026, 1000000, 500),
            new Decay(600)
            );

        private static State OryxmasTree(params IStateChildren[] spirit) => new State(spirit
            .Append(new AllyAOE(50, 50, 3, cooldown: 100, ring: false))
            .Append(new Decay(3900))
            .ToArray());

        private static State Drake(Behavior does) => new State(
            new AllyFollow(1.4, 10, 2),
            does,
            new Decay(30000)
            );

        private static State GenesisPortal() => new State(
            new AllyZap(6, 250, 250, 800, 0xc800ff),
            new Decay(4000)
            );

        private static State HiveBee(ConditionEffectIndex? sting) => new State(
            new AllyFollow(1.4, 10, 1.5),
            new AllyZap(4, 120, 120, 600, 0xffd030, sting, 4000, 0.5),
            new Decay(6000)
            );
    }
}