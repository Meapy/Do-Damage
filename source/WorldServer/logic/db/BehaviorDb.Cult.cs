using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Cultist Hideout, which the Agonized Titan's death opens in the Lost Halls (layout: Shared.terrain.CultLayout,
        // laid out anew each visit; world: CultistHideoutWorld.cs). Followers of seven colours hold the corridors, asleep until
        // somebody comes near. On the pentagram at the end stand Malus and his four, Argus, Gaius, Basaran and Dirge; the unseen
        // controller leads their three rounds, the demons Molek and Balaam between them, and Malus's last form with the four's
        // powers in him (CultFights.cs). That one drops the cult's gear and the Vial of Pure Darkness, which opens the Void in
        // the Lost Halls (BehaviorDb.Void.cs). Speeds are tiles a second over five, but for Charge and Orbit: tiles a second.
        private _ Cult = () => CultBehaviours(Behav(), false);
        // The Elder Cultist Hideout, entered from the Elder Lost Halls: the same of the Elder cult, and Malus's own phase, the
        // Pentagram (MalusFinal).
        private _ ElderCult = () => CultBehaviours(Behav(), true);

        private static Ctor CultBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            // the Elder versions gain less health per extra player: their base is far higher
            ScaleHP2 Scale() => new ScaleHP2(elder ? 15 : 20);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            // what every follower may drop (the demons, which come back as they fall, drop nothing)
            MobDrops[] MinionLoot() =>
            [
                new ItemLoot("Potion of Attack", 0.02),
                new ItemLoot("Potion of Defense", 0.02),
                new TierLoot(11, ItemType.Weapon, 0.04),
                new TierLoot(12, ItemType.Armor, 0.04),
                new TierLoot(5, ItemType.Ability, 0.03),
                new TierLoot(5, ItemType.Ring, 0.03)
            ];

            // a follower: stands there, nothing hurting it, until somebody comes near
            State Follower(params IStateChildren[] awake) =>
                new State(
                    new State("Asleep",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CultistWake("Awake")
                        ),
                    new State("Awake", awake)
                    );

            return db
            // the star's middle, unseen: the fight's clock
            .Init(E("LH Cult Controller"),
                new State(
                    new CultFight()
                    )
                )
            // the five, each with its shape, how far apart a point's shots fly, and its words as a round ends
            .Init(E("LH Malus"),
                new State(
                    Scale(),
                    new CultistBoss(behaviors.Cult.Circle8, 50)
                    )
                )
            .Init(E("LH Argus"),
                new State(
                    Scale(),
                    new CultistBoss(behaviors.Cult.Cross, 40, "You will be our next offering!", "Your fate was sealed the moment you entered these halls!",
                        "Deplorable marauders!")
                    )
                )
            .Init(E("LH Gaius"),
                new State(
                    Scale(),
                    new CultistBoss(behaviors.Cult.Pentagon, 72, "Fools, you cannot comprehend what you now face!", "Leave this infernal place!",
                        "You barely possess a fragment of the power granted to us!")
                    )
                )
            .Init(E("LH Basaran"),
                new State(
                    Scale(),
                    new CultistBoss(behaviors.Cult.Triangle, 30, "Hide if you wish, but it will do you no good.", "You will pay for disrupting our ceremony!",
                        "These wretched catacombs will be your last sight!")
                    )
                )
            .Init(E("LH Dirge"),
                new State(
                    Scale(),
                    new CultistBoss(behaviors.Cult.Square, 60, "Your bones will be charred!", "You will not stand in the way of destiny!",
                        "An unfathomable evil is being kept at bay!")
                    )
                )

            // the first champion, and the flame each of his fireballs leaves (gone with him, or after 24 seconds)
            .Init(E("LH Molek"),
                new State(
                    Scale(),
                    new MolekFight()
                    ),
                new Threshold(0.01, MinionLoot())
                )
            .Init(E("LH Molek Flame"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new Shoot(0.5, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: Cd(400)),
                    new Decay(24000)
                    )
                )

            // the second, who falls apart into his three forms
            .Init(E("LH Balaam"),
                new State(
                    Scale(),
                    new Prioritize(
                        new StayCloseToSpawn(0.4, 2),
                        new Wander(0.4)
                        ),
                    new BalaamOpening(),
                    new TransformOnDeath(N("LH Balaam 1")),
                    new TransformOnDeath(N("LH Balaam 2")),
                    new TransformOnDeath(N("LH Balaam 3"))
                    )
                )
            .Init(E("LH Balaam 1"),
                new State(
                    Scale(),
                    new WingedRing()
                    )
                )
            .Init(E("LH Balaam 2"),
                new State(
                    Scale(),
                    new Follow(0.6, 30, 0.5),
                    new Shoot(30, 5, 28, 0, coolDown: Cd(800), coolDownOffset: 800)
                    )
                )
            .Init(E("LH Balaam 3"),
                new State(
                    Scale(),
                    new SideStep(),
                    new Shoot(30, 3, 144, 0, coolDown: Cd(1400), coolDownOffset: 800)
                    )
                )

            // Malus with the four's powers
            .Init(E("LH Malus 2"),
                new State(
                    Scale(),
                    new DropPortalOnDeath("Realm Portal", 1.0, timeout: 120),
                    // the regular Malus leads on to the Elder Lost Halls half the time
                    new DropPortalOnDeath("Elder Lost Halls Portal", elder ? 0 : 0.5, xAdjustment: 3, timeout: 120),
                    new MalusFinal()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Potion of Life", 1),
                    new ItemLoot("Potion of Mana", 0.5),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Defense", 1),
                    // one vial for the group half the time (it opens one Void), and a small chance for each
                    new OnePlayerLoot("Vial of Pure Darkness", 0.5, 0.03),
                    new TierLoot(12, ItemType.Weapon, 0.3),
                    new TierLoot(13, ItemType.Weapon, 0.15),
                    new TierLoot(14, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.2),
                    new TierLoot(14, ItemType.Armor, 0.04),
                    new TierLoot(6, ItemType.Ability, 0.15),
                    new TierLoot(6, ItemType.Ring, 0.15)
                    ),
                new Threshold(0.02,
                    new ItemLoot("Staff of Unholy Sacrifice", elder ? 0.006 : 0.003),
                    new ItemLoot("Skull of Corrupted Souls", elder ? 0.006 : 0.003),
                    new ItemLoot("Ritual Robe", elder ? 0.006 : 0.003),
                    new ItemLoot("Bloodshed Ring", elder ? 0.006 : 0.003),
                    new ItemLoot("Mark of Malus", 0.02),
                    new ItemLoot("Mini Malus Sorcerer Skin", 0.002)
                    ),
                ElderLoot(0.02,
                    new ItemLoot("Ring of the Blood Pact", 0.005),
                    new ItemLoot("Potion of Max Attack", 0.025),
                    new ItemLoot("Elder Lost Halls Key", 0.01),
                    new TierLoot(14, ItemType.Weapon, 0.1),
                    new TierLoot(15, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Ability, 0.03),
                    new TierLoot(7, ItemType.Ring, 0.03)
                    )
                )

            // the corridors: fire in three fans by turns
            .Init(E("LH Red Cultist"),
                Follower(
                    new Prioritize(
                        new Follow(0.7, 11, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(11, 8, 20, 0, coolDown: Cd(5400)),
                    new Shoot(11, 5, 12, 2, coolDown: Cd(5400), coolDownOffset: Cd(1800)),
                    new Shoot(11, 12, 12, 1, coolDown: Cd(5400), coolDownOffset: Cd(3600))
                    ),
                MinionLoot())
            // a stream of icicles
            .Init(E("LH Blue Cultist"),
                Follower(
                    new Prioritize(
                        new Follow(0.7, 11, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(250))
                    ),
                MinionLoot())
            // lightning that turns back
            .Init(E("LH Yellow Cultist"),
                Follower(
                    new Wander(0.5),
                    new Shoot(10, 3, 25, 0, coolDown: Cd(1200))
                    ),
                MinionLoot())
            // a swinging cross of light, and care for the others
            .Init(E("LH White Cultist"),
                Follower(
                    new Prioritize(
                        new Follow(0.5, 11, 4),
                        new Wander(0.4)
                        ),
                    new SwingingCross(),
                    new CultistHeal()
                    ),
                MinionLoot())
            // rings of unstable bolts
            .Init(E("LH Purple Cultist"),
                Follower(
                    new Follow(0.6, 11, 3),
                    new Shoot(13, 8, 45, 0, fixedAngle: 157.5, coolDown: Cd(1400))
                    ),
                MinionLoot())
            // never asleep: slow dark rings, and a demon of each kind by it
            .Init(E("LH Black Cultist"),
                new State(
                    new Prioritize(
                        new Follow(0.6, 4, 1),
                        new Wander(0.45)
                        ),
                    new Shoot(30, 12, 30, 0, fixedAngle: 345, coolDown: Cd(3000)),
                    new DemonKeeper()
                    ),
                MinionLoot())
            // runs in, sick bolts close by
            .Init(E("LH Green Cultist"),
                Follower(
                    new Follow(1.2, 11, 0.5),
                    new Shoot(7.5, 4, 20, 0, coolDown: Cd(200))
                    ),
                MinionLoot())

            // keeps its distance: two turned crosses, three times each, and a flame at the nearest
            .Init(E("LH Fire Demon"),
                new State(
                    new Prioritize(
                        new StayBack(0.8, 6),
                        new Follow(0.8, 15, 7)
                        ),
                    new Shoot(20, 4, 90, 0, fixedAngle: 0, coolDown: Cd(2610)),
                    new Shoot(20, 4, 90, 0, fixedAngle: 0, coolDown: Cd(2610), coolDownOffset: 200),
                    new Shoot(20, 4, 90, 0, fixedAngle: 0, coolDown: Cd(2610), coolDownOffset: 400),
                    new Shoot(20, 4, 90, 0, fixedAngle: 45, coolDown: Cd(2610), coolDownOffset: 400),
                    new Shoot(20, 4, 90, 0, fixedAngle: 45, coolDown: Cd(2610), coolDownOffset: 600),
                    new Shoot(20, 4, 90, 0, fixedAngle: 45, coolDown: Cd(2610), coolDownOffset: 800),
                    new Shoot(9, 1, projectileIndex: 1, coolDown: Cd(600))
                    )
                )
            // round whoever is nearest, close
            .Init(E("LH Ice Demon"),
                new State(
                    new Prioritize(
                        new Orbit(5, 1.5, 2, speedVariance: 0.2, radiusVariance: 0.2),
                        new Follow(1, 15, 1.5)
                        ),
                    new Shoot(6, 3, 15, 0, coolDown: Cd(1200))
                    )
                )
            // charges where the nearest stood
            .Init(E("LH Lightning Demon"),
                new State(
                    new Prioritize(
                        new Charge(6.5, 15),
                        new Wander(1)
                        ),
                    new Shoot(8, 6, 15, 0, coolDown: Cd(1200))
                    )
                );
        }
    }
}
