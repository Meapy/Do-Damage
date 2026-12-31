using Shared.resources;
using System.Net.Http.Headers;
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