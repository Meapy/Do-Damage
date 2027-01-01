using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Lost Halls' room monsters, pots and traps, the Agonized Titan and the Marble Defender, as
    // Exalted Sanctum has them (its BehaviorDb.LostHalls.cs, AGPL-3.0, as this repository). LostHallsWorld
    // lays the halls out and opens the doors; HallsFights.cs and ColossusFights.cs hold the fights coded
    // whole. The Cultist Hideout and the Void are worlds of their own.
    partial class BehaviorDb
    {
        // what a room's lesser monsters drop: the halls' tier, a little under the Colossus's
        private static MobDrops[] HallsMinion() => new MobDrops[]
        {
            new TierLoot(11, ItemType.Weapon, 0.04),
            new TierLoot(12, ItemType.Weapon, 0.02),
            new TierLoot(12, ItemType.Armor, 0.04),
            new TierLoot(13, ItemType.Armor, 0.015),
            new TierLoot(5, ItemType.Ability, 0.03),
            new TierLoot(5, ItemType.Ring, 0.03),
            new ItemLoot("Potion of Defense", 0.03),
            new ItemLoot("Potion of Attack", 0.03)
        };

        // a room's leader (the Commander, the Champion, the Grotto Blob, the Tormented Golem...)
        private static MobDrops[] HallsLeader(params MobDrops[] extra) => new MobDrops[]
        {
            new Threshold(0.03,
                new TierLoot(12, ItemType.Weapon, 0.1),
                new TierLoot(13, ItemType.Weapon, 0.04),
                new TierLoot(13, ItemType.Armor, 0.08),
                new TierLoot(14, ItemType.Armor, 0.02),
                new TierLoot(5, ItemType.Ability, 0.1),
                new TierLoot(6, ItemType.Ability, 0.03),
                new TierLoot(6, ItemType.Ring, 0.04),
                new ItemLoot("Potion of Attack", 0.25),
                new ItemLoot("Potion of Defense", 0.25),
                new ItemLoot("Potion of Speed", 0.15),
                new ItemLoot("Potion of Dexterity", 0.15),
                new ItemLoot("Potion of Vitality", 0.15),
                new ItemLoot("Potion of Wisdom", 0.15),
                new ItemLoot("Gravel", 0.02)
            )
        }.Concat(extra).ToArray();

        private _ LostHallsRooms = () => LostHallsRoomsBehaviours(Behav(), false);
        private _ ElderLostHallsRooms = () => LostHallsRoomsBehaviours(Behav(), true);

        // The Lost Halls and the Elder Lost Halls (BehaviorDb.Elder.cs): the Elder version's rooms hold
        // the Elder monsters, which attack a third more often.
        private static Ctor LostHallsRoomsBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            // each monster starts after a pause of its own, or a whole group would fire in step
            TimedTransition Start(string to) => new(1000, to, true);

            return db

            // --- the Colossus's room ---------------------------------------------------------
            // unseen in its middle (ColossusArena finds the room by it)
            .Init(E("LH Monster Spawner"), new State())
            // the torn place where the Colossus fell: a Vial of Pure Darkness used within 25
            // tiles turns it into the Void's portal (the vial's ChangeObject); it closes after 5
            // minutes
            .Init(E("LH Vial Effect"),
                new State(
                    new State("Open",
                        new Taunt(true, "The Colossus's remains tear open into the Void. A Vial of Pure Darkness would open the way."),
                        new TimedTransition(240000, "Closing")
                    ),
                    new State("Closing",
                        new Taunt(true, "The tear into the Void is closing."),
                        new Decay(60000)
                    )
                )
            )
            // he bars the way to the Colossus with his line of statues
            .Init(E("LH Marble Defender"),
                new State(
                    new ScaleHP2(20),
                    new MarbleDefenderFight()
                ),
                new Threshold(0.03,
                    new TierLoot(13, ItemType.Weapon, 0.05),
                    new TierLoot(13, ItemType.Armor, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Ring, 0.04),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Potion of Vitality", 0.3)
                )
            )

            // --- the Crusade -----------------------------------------------------------------
            // the Commander fires faster at three quarters of his health and again at half, Armored from
            // then on; at a quarter he calls his company again and doubles his shots
            .Init(E("LH Commander of the Crusade"),
                new State(
                    new ScaleHP2(15),
                    new State("Arrive", Start("First")),
                    new State("First",
                        new Follow(EsWalk(0.364), 12, 1),
                        new Shoot(10, 4, 12, 0, coolDown: Cd(1800)),
                        new HpLessTransition(0.75, "Faster")
                    ),
                    new State("Faster",
                        new Follow(EsWalk(0.364), 12, 1),
                        new Shoot(10, 4, 12, 0, coolDownOffset: 600, coolDown: Cd(600)),
                        new State("Faster shield",
                            new SetHpShare(0.75),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff0000, 0.2, 5),
                            new TimedTransition(1000, "Faster on")
                        ),
                        new State("Faster on",
                            new HpLessTransition(0.5, "Armored")
                        )
                    ),
                    new State("Armored",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Follow(EsWalk(0.364), 12, 1),
                        new Shoot(10, 4, 12, 0, coolDownOffset: 600, coolDown: Cd(400)),
                        new State("Armored shield",
                            new SetHpShare(0.5),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff0000, 0.2, 5),
                            new TimedTransition(1000, "Armored on")
                        ),
                        new State("Armored on",
                            new HpLessTransition(0.25, "Rally")
                        )
                    ),
                    new State("Rally",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Follow(EsWalk(0.364), 12, 1),
                        new Shoot(10, 8, 12, 0, coolDownOffset: 600, coolDown: Cd(600)),
                        new State("Rally shield",
                            new SetHpShare(0.25),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff0000, 0.2, 5),
                            new HallsBring(("LH Crusade Soldier", 6), ("LH Crusade Shipwright", 6), ("LH Crusade Explorer", 3)),
                            new TimedTransition(1000, "Last")
                        ),
                        new State("Last")
                    )
                ),
                HallsLeader()
            )
            // his company keeps its places round him, and each is Armored from half of its health on
            .Init(E("LH Crusade Soldier"),
                new State(
                    new ArmoredAtHalf(),
                    new State("Arrive", Start("Guard")),
                    new State("Guard",
                        new CrusadeFormation(N("LH Commander of the Crusade"), EsTps(0.641), 3.3),
                        new Shoot(9, 5, 25, 0, coolDown: Cd(1000)),
                        new EntityNotExistsTransition(N("LH Commander of the Crusade"), 20, "Alone")
                    ),
                    new State("Alone",
                        new Follow(EsWalk(0.641), 12, 1),
                        new Shoot(9, 5, 25, 0, coolDown: Cd(1000))
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Crusade Shipwright"),
                new State(
                    new ArmoredAtHalf(),
                    new State("Arrive", Start("Guard")),
                    new State("Guard",
                        new CrusadeFormation(N("LH Commander of the Crusade"), EsTps(0.551), 4.3),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(800)),
                        new EntityNotExistsTransition(N("LH Commander of the Crusade"), 20, "Alone")
                    ),
                    new State("Alone",
                        new Follow(EsWalk(0.551), 12, 1),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(800))
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Crusade Explorer"),
                new State(
                    new ArmoredAtHalf(),
                    new State("Arrive", Start("Guard")),
                    new State("Guard",
                        new CrusadeFormation(N("LH Commander of the Crusade"), EsTps(0.227), 4.3),
                        new Shoot(12, 1, projectileIndex: 0, coolDown: Cd(1300)),
                        new EntityNotExistsTransition(N("LH Commander of the Crusade"), 20, "Alone")
                    ),
                    new State("Alone",
                        new Shoot(12, 1, projectileIndex: 0, coolDown: Cd(1300))
                    )
                ),
                HallsMinion()
            )

            // --- Oryx's army -----------------------------------------------------------------
            // nothing hurts the Champion while one of his infantry stands; alone, he charges
            .Init(E("LH Champion of Oryx"),
                new State(
                    new ScaleHP2(15),
                    new State("Guarded",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(14, "Charge", N("LH Oryx Swordsman"), N("LH Oryx Armorbearer"), N("LH Oryx Admiral")),
                        new State("Arrive", Start("Rings")),
                        new State("Rings",
                            new Shoot(14, 16, 22.5, 0, fixedAngle: 270, coolDown: Cd(1200)),
                            new Shoot(14, 16, 22.5, 0, fixedAngle: 191.25, coolDown: Cd(1200), coolDownOffset: Cd(600)),
                            new TimedTransition(2400, "Rest")
                        ),
                        new State("Rest",
                            new TimedTransition(4600, "Rings")
                        )
                    ),
                    new State("Charge",
                        new Follow(EsWalk(0.408), 15, 0),
                        new Shoot(10, 3, 15, 1, coolDown: Cd(400))
                    )
                ),
                HallsLeader()
            )
            .Init(E("LH Oryx Swordsman"),
                new State(
                    new State("Arrive", Start("Circle")),
                    new State("Circle",
                        new Orbit(EsTps(0.497), 4.1, 14, N("LH Champion of Oryx"), 0.3, 0.3),
                        new Shoot(12, 4, 90, 0, fixedAngle: 270, coolDown: Cd(1200)),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: Cd(1200), coolDownOffset: Cd(600)),
                        new HpLessTransition(0.3333, "Chase"),
                        new EntityNotExistsTransition(N("LH Champion of Oryx"), 14, "Chase")
                    ),
                    new State("Chase",
                        new Follow(EsWalk(1.13), 15, 0),
                        new Shoot(12, 4, 90, 0, fixedAngle: 270, coolDown: Cd(1200)),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: Cd(1200), coolDownOffset: Cd(600))
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Oryx Armorbearer"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                    new State("Arrive", Start("Circle")),
                    new State("Circle",
                        new Orbit(EsTps(0.364), 7, 14, N("LH Champion of Oryx"), 0.3, 0.3),
                        new Shoot(10, 8, 45, 0, fixedAngle: 270, coolDown: Cd(1600)),
                        new HpLessTransition(0.75, "Enraged"),
                        new EntityNotExistsTransition(N("LH Champion of Oryx"), 14, "Enraged")
                    ),
                    new State("Enraged",
                        new Flash(0xff0000, 0.3, 3),
                        new Follow(EsWalk(0.768), 15, 0),
                        new ArmorbearerBursts()
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Oryx Admiral"),
                new State(
                    new State("Arrive", Start("Dash")),
                    new State("Dash",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Follow(EsWalk(1.18), 15, 0),
                        new TimedTransition(1500, "Fight")
                    ),
                    new State("Fight",
                        new StayBack(EsWalk(0.52), 7),
                        new Shoot(10, 2, 27, 1, coolDown: Cd(1600)),
                        new Shoot(10, 3, 27, 1, coolDown: Cd(1600), coolDownOffset: Cd(800)),
                        new Shoot(8, 6, 27, 0, coolDown: Cd(2800)),
                        new TimedTransition(4000, "Dash")
                    )
                ),
                HallsMinion()
            )

            // --- the Grotto ------------------------------------------------------------------
            // the Blob's three arms turn; at two thirds and at one third of its health nothing hurts it
            // for a second while a brood comes out of it
            .Init(E("LH Grotto Blob"),
                new State(
                    new ScaleHP2(15),
                    new State("Arrive", Start("First")),
                    new State("First", [.. BlobArms(3, Cd(200)), new HpLessTransition(0.6667, "Brood 1")]),
                    new State("Brood 1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new HallsBring(("LH Grotto Slime", 3), ("LH Grotto Bat", 1), ("LH Grotto Rat", 1)),
                        new TimedTransition(1000, "Second")
                    ),
                    new State("Second", [.. BlobArms(2, Cd(200)), new HpLessTransition(0.3333, "Brood 2")]),
                    new State("Brood 2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new HallsBring(("LH Grotto Slime", 3), ("LH Grotto Bat", 1), ("LH Grotto Rat", 1)),
                        new TimedTransition(1000, "Third")
                    ),
                    new State("Third", [new Swirl(EsWalk(0.137), 2, 10, false), .. BlobArms(3, Cd(200))])
                ),
                HallsLeader()
            )
            .Init(E("LH Grotto Slime"),
                new State(
                    new Prioritize(
                        new Follow(EsWalk(0.3), 10, 4),
                        new Wander(EsWalk(0.15))
                    ),
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(200))
                    )
                ),
                HallsMinion()
            )
            // the bats and rats leave their teeth where they bite: still shots that stay a while
            .Init(E("LH Grotto Bat"),
                new State(
                    new Prioritize(
                        new Follow(EsWalk(0.84), 12, 1),
                        new Wander(EsWalk(0.5))
                    ),
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Shoot(12, 1, projectileIndex: 0, fixedAngle: 0, coolDown: Cd(1200))
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Grotto Rat"),
                new State(
                    new Swirl(EsWalk(0.948), 2.5, 12),
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Shoot(12, 1, projectileIndex: 0, fixedAngle: 0, coolDown: Cd(1200))
                    )
                ),
                HallsMinion()
            )

            // --- the Golems ------------------------------------------------------------------
            // the Tormented Golem's armor breaks for one second in seven
            .Init(E("LH Tormented Golem"),
                new State(
                    new ScaleHP2(15),
                    new SelfCondition(ConditionEffectIndex.ArmorBroken, 1000, 7000),
                    new State("Arrive", Start("Chase")),
                    new State("Chase",
                        new Follow(EsWalk(0.66), 12, 1),
                        new Shoot(14, 18, 20, 0, fixedAngle: 270, coolDown: Cd(1400)),
                        new HpLessTransition(0.66, "Middle")
                    ),
                    new State("Middle",
                        new ReturnToSpawn(EsWalk(0.66)),
                        new State("Middle shield",
                            new SetHpShare(0.66),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(800, "Middle on")
                        ),
                        new State("Middle on",
                            new Shoot(12, 3, 20, 0, coolDown: Cd(600)),
                            new HpLessTransition(0.33, "Lunge")
                        )
                    ),
                    new State("Lunge",
                        new State("Lunge shield",
                            new SetHpShare(0.33),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(800, "Lunge on")
                        ),
                        new State("Lunge on",
                            new Taunt("Release... me..."),
                            new Flash(0xff0000, 0.3, 3),
                            new Charge(EsTps(1.5), 10, 2000),
                            new Shoot(14, 18, 20, 0, fixedAngle: 270, coolDownOffset: 1400, coolDown: Cd(1400))
                        )
                    )
                ),
                HallsLeader(
                    new Threshold(0.03,
                        new ItemLoot("TricksterST0", 0.01),
                        new ItemLoot("TricksterST1", 0.01),
                        new ItemLoot("TricksterST2", 0.01),
                        new ItemLoot("TricksterST3", 0.01)
                    )
                )
            )
            // come near it and it jumps at you
            .Init(E("LH Golem of Anger"),
                new State(
                    new State("Arrive", Start("Calm")),
                    new State("Calm",
                        new Shoot(12, 10, 36, 1, fixedAngle: 270, coolDown: Cd(1400)),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: Cd(200)),
                        new PlayerWithinTransition(4.5, "Angry")
                    ),
                    new State("Angry",
                        new Flash(0xff0000, 0.3, 3),
                        new Charge(EsTps(1.0), 8, 1500),
                        new Shoot(12, 10, 36, 1, fixedAngle: 270, coolDown: Cd(1400)),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: Cd(200))
                    )
                ),
                HallsMinion()
            )
            // circles where it stood, and the players once it has lost half of its health
            .Init(E("LH Golem of Fear"),
                new State(
                    new State("Arrive", Start("Circle")),
                    new State("Circle",
                        new Swirl(EsWalk(0.75), 2, 12, false),
                        new Shoot(12, 4, 90, 1, fixedAngle: 180, coolDown: Cd(2600)),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: Cd(2600), coolDownOffset: 600),
                        new HpLessTransition(0.5, "Hunt")
                    ),
                    new State("Hunt",
                        new Swirl(EsWalk(0.75), 3, 12),
                        new Shoot(12, 4, 90, 1, fixedAngle: 180, coolDown: Cd(2600)),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: Cd(2600), coolDownOffset: 600)
                    )
                ),
                HallsMinion()
            )
            .Init(E("LH Golem of Sorrow"),
                new State(
                    new StayBack(EsWalk(0.137), 4.5),
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Shoot(10, 2, 0, 0, coolDown: Cd(400)),
                        new Shoot(6, 12, 25, 1, coolDown: Cd(2000))
                    )
                ),
                HallsMinion()
            )

            // now and then it has a room to itself
            .Init(E("LH Spectral Sentry"), new State(new SpectralSentry()))

            // --- the flames and the Agonized Titan -------------------------------------------
            // one flame pot (LH Pot 3 to 7) in each pot room: its flame flies to the Titan, and three wake him
            .Init(E("LH Pot 1"), new State(), PotLoot())
            .Init(E("LH Pot 2"), new State(new TransformOnDeath(N("LH Evil Spirit 1"), 1, 1, 0.55)), PotLoot())
            .Init(E("LH Pot 3"), FlamePot(), PotLoot())
            .Init(E("LH Pot 4"), FlamePot(), PotLoot())
            .Init(E("LH Pot 5"), FlamePot(), PotLoot())
            .Init(E("LH Pot 6"), FlamePot(), PotLoot())
            .Init(E("LH Pot 7"), FlamePot(), PotLoot())
            .Init(E("LH Evil Spirit 1"),
                new State(
                    new Follow(EsWalk(0.74), 12, 1),
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Shoot(6, 1, projectileIndex: 0, coolDown: Cd(2000))
                    )
                ),
                new ItemLoot("Potion of Wisdom", 0.15),
                new ItemLoot("Potion of Vitality", 0.15)
            )
            // a flame on its way (LostHallsWorld flies it), and one at the Titan
            .Init(E("LH Evil Spirit 2"), new State())
            .Init(E("LH Evil Spirit 3"), new State(new FlameCircle()))
            // his death opens the Cultist Hideout
            .Init(E("LH Agonized Titan"),
                new State(
                    new ScaleHP2(20),
                    new TitanFight(),
                    new HallsOnDeath((halls, titan) => halls.TitanDied(titan))
                ),
                HallsLeader(
                    new Threshold(0.03,
                        new ItemLoot("Potion of Life", 0.1),
                        new ItemLoot("Potion of Mana", 0.1)
                    )
                )
            )

            // --- the spawn, the traps and the marble -----------------------------------------
            // one before each door out of the spawn
            .Init(E("LH Spawn Pillar"),
                new State(
                    new ScaleHP2(20),
                    new SpawnPillarGuard(),
                    new HallsOnDeath((halls, pillar) => halls.PillarDied(pillar))
                )
            )
            // arrow slits in the walls, each firing straight out of its own
            .Init(E("LH Wall Trap E"), ArrowTrap(0, Cd(1200)))
            .Init(E("LH Wall Trap S"), ArrowTrap(90, Cd(1200)))
            .Init(E("LH Wall Trap W"), ArrowTrap(180, Cd(1200)))
            .Init(E("LH Wall Trap N"), ArrowTrap(270, Cd(1200)))
            .Init(E("LH Grenade Trap Homing"),
                new State(
                    new State("Arrive", Start("Go")),
                    new State("Go",
                        new Grenade(3, 150, 8, coolDown: Cd(2000))
                    )
                )
            )
            .Init(E("LH Marble Colossus Eye"), new State(new MarbleEyeAura(false)))
            .Init(E("LH Halls Eye"), new State(new MarbleEyeAura(true)))
            .Init(E("LH Halls Colossus Pillar"), new State(new HallsPillar()))
            ;
        }

        // three arms a third of a turn apart, each of `shots`, turning five degrees a volley
        private static ShootTurning[] BlobArms(int shots, int coolDown) =>
            new[] { 0, 120, 240 }.Select(a => new ShootTurning(14, shots, 5, 0, startAngle: a, turn: 5, coolDown: coolDown)).ToArray();

        private static State FlamePot() => new State(new HallsOnDeath((halls, pot) => halls.FlameFreed(pot)));

        private static State ArrowTrap(double angle, int coolDown) =>
            new State(
                new State("Idle",
                    new PlayerWithinTransition(12, "Fire")
                ),
                new State("Fire",
                    new Shoot(20, 1, fixedAngle: angle, coolDownOffset: 200, coolDown: coolDown),
                    new NoPlayerWithinTransition(13, "Idle")
                )
            );

        private static MobDrops[] PotLoot() => new MobDrops[]
        {
            new ItemLoot("Potion of Attack", 0.12),
            new ItemLoot("Potion of Defense", 0.12),
            new ItemLoot("Potion of Speed", 0.12),
            new ItemLoot("Potion of Dexterity", 0.12),
            new ItemLoot("Potion of Vitality", 0.12),
            new ItemLoot("Potion of Wisdom", 0.12),
            new ItemLoot("Potion of Life", 0.03),
            new ItemLoot("Potion of Mana", 0.03),
            new TierLoot(6, ItemType.Ring, 0.02),
            new ItemLoot("TricksterST0", 0.003),
            new ItemLoot("TricksterST1", 0.003),
            new ItemLoot("TricksterST2", 0.003),
            new ItemLoot("TricksterST3", 0.003)
        };
    }
}
