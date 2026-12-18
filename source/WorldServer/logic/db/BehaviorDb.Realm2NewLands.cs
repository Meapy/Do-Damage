using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // Three lands and the realm events that bring them: the Plaguebound Church (the Plague Doctor), the
    // Haunted Hollow (the Possessed Pumpkin) and the Primeval Jungle (the Ancient Kaiju). The three
    // bosses follow Exalted Sanctum's (AGPL-3.0): the Doctor's cures standing round him, the pumpkin
    // asleep among its small ones, the Kaiju's claws, leap and stomps. The art, shots, health, loot and
    // everything that lives in the lands are ours (tools/build_realm2.py, its MOBS lists).
    partial class BehaviorDb
    {
        // a realm event's loot: its line's UT and Realmforged item, the realm's gear and potions, its own
        // two potions, and `rare`
        private static MobDrops[] R2Event(ItemLoot ut, ItemLoot forged, string potionA, string potionB, params MobDrops[] rare) => new MobDrops[]
        {
            // the realm's signature line: its UT and Realmforged item (tools/build_realm_lines.py)
            new Threshold(0.005, ut, forged),
            new Threshold(0.005, LootTemplates.BasicDrop()),
            new Threshold(0.005, LootTemplates.BasicPots()),
            new Threshold(0.01, new ItemLoot(potionA, 0.5), new ItemLoot(potionB, 0.5)),
            new Threshold(0.01, rare),
        };

        // the Doctor's round with his cures set out: four stand where he put them while he works
        private static State DoctorsRound(string name, string line, string next, params IStateChildren[] work)
        {
            var all = new System.Collections.Generic.List<IStateChildren>
            {
                new Taunt(0.7, line),
                new TimedTransition(9000, next),
            };
            all.AddRange(work);
            return new State(name, all.ToArray());
        }

        private _ Realm2NewLands = () => Behav()
        // ================================================================ the Plague Doctor
        // Three treatments, one after another, with his cures standing round him: each spits and sickens
        // whoever is near, and boils over if it's left. Broken out of his hands it turns out to work, and
        // heals whoever stands in it. At half health he operates, shielded, behind a ring of eight; below a
        // quarter he drinks his own medicine.
        .Init("Plague Doctor",
            new State(
                new MinionsLeaveWithMe(),
                new DropPortalOnDeath("Toxic Sewers Portal", 1.0),
                new OrderOnDeath(40, "Plague Cure", "Crumble"),
                R2Waiting("Set out", "Ah. New patients.", "Do not be afraid. The mask is for MY protection.", "You look unwell. You will."),
                new State("Practising",
                    new HpLessTransition(0.5, "Scrubbing in"),
                    new State("Set out",
                        R2Still(),
                        new Flash(0xB8F048, 0.2, 5),
                        new SpawnRing("Plague Cure", 4, 6, 45, aroundSpawn: true),
                        new Shoot(14, 14, projectileIndex: 2, coolDown: 99999, coolDownOffset: 500),
                        new TimedTransition(1200, "Bleeding")
                        ),
                    DoctorsRound("Bleeding", "First, we let the bad blood out.", "Purging",
                        R2Hunt(0.6, 4),
                        new Shoot(14, 3, shootAngle: 13, projectileIndex: 3, predictive: 0.4, coolDown: 1000),
                        new ShootTurning(14, 4, 90, 3, turn: 14, coolDown: 420)
                        ),
                    DoctorsRound("Purging", "Open wide. Wider.", "Airing out",
                        R2Round(0.8, 5),
                        new Shoot(14, 2, shootAngle: 16, projectileIndex: 0, predictive: 0.5, coolDown: 900),
                        new Starfall(Starfall.Area.Players, 14, 2.2, 115, new Cooldown(2200, 300), color: 0xFF74B420,
                            effect: ConditionEffectIndex.Sick, effectMs: 2000, fillMs: 1200),
                        new ShootTurning(14, 3, 120, 2, turn: -17, coolDown: 520)
                        ),
                    DoctorsRound("Airing out", "The air in here is the trouble. Breathe in.", "Set out again",
                        R2Still(),
                        new ShootTurning(14, 5, 72, 1, turn: 11, coolDown: 480),
                        new Shoot(14, 5, shootAngle: 11, projectileIndex: 0, predictive: 0.4, coolDown: 1500),
                        R2Wave(0, 6, 3, 1.6, 110, 0xFF74B420, 3400), R2Wave(1, 9, 5.5, 1.6, 110, 0xFF74B420, 3400),
                        R2Wave(2, 12, 8, 1.6, 110, 0xFF74B420, 3400)
                        ),
                    new State("Set out again",
                        new TimedTransition(600, "Set out")
                        )
                    ),
                new State("Scrubbing in",
                    new Taunt(true, "This one is further gone than I thought. We shall have to OPERATE."),
                    R2Shielded(),
                    R2Still(),
                    new Flash(0xB8F048, 0.2, 12),
                    new SpawnRing("Plague Cure", 8, 7.5, 0, aroundSpawn: true),
                    new TimedTransition(1800, "Operating")
                    ),
                // shielded while any of the eight stands, or for twenty seconds
                new State("Operating",
                    R2Shielded(),
                    R2Still(),
                    new Taunt(0.6, new Cooldown(7000, 1500), "Hold still. Hold STILL.", "Do not touch those! They are nearly ready!", "This will hurt me not at all."),
                    new ShootTurning(14, 4, 90, 2, turn: 9, coolDown: 340),
                    new Shoot(14, 4, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 1500),
                    new EntitiesNotExistsTransition(20, "Exposed", "Plague Cure"),
                    new TimedTransition(20000, "Exposed")
                    ),
                new State("Post-operative",
                    new HpLessTransition(0.25, "The last cure"),
                    new State("Exposed",
                        new Taunt("My instruments! Who let you in here?"),
                        new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                        new Prioritize(new StayCloseToSpawn(0.7, 10), new StayBack(0.7, 6), new Wander(0.4)),
                        new ShootTurning(14, 5, 72, 2, turn: 12, coolDown: 420),
                        new Shoot(14, 3, shootAngle: 14, projectileIndex: 3, predictive: 0.4, coolDown: 1200),
                        new TimedTransition(11000, "House call")
                        ),
                    new State("House call",
                        new SpawnRing("Plague Cure", 3, 5, 30, aroundSpawn: true),
                        R2Hunt(0.9, 2.5),
                        new Shoot(14, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.5, coolDown: 950),
                        new BombPattern(1, new[] { 0.0 }, 2.4, 130, 0xFF74B420, coolDown: 1800, delayMs: 1100, aimed: true),
                        new Shoot(14, 10, projectileIndex: 2, rotateAngle: 18, coolDown: 1700),
                        new TimedTransition(9000, "Exposed")
                        )
                    ),
                new State("The last cure",
                    new Taunt(true, "Physician... *glug* ...heal THYSELF!"),
                    R2Shielded(),
                    new Flash(0xF0FFB0, 0.15, 10),
                    new Shoot(0, 20, shootAngle: 18, projectileIndex: 1, fixedAngle: 0, coolDown: 99999, coolDownOffset: 1000),
                    new TimedTransition(1600, "Side effects")
                    ),
                new State("Side effects",
                    new Taunt(0.5, new Cooldown(8000, 2000), "I can see SOUNDS!", "Remarkable! I feel nothing! I feel EVERYTHING!", "Note: patient is DELIGHTED."),
                    new Prioritize(new StayCloseToSpawn(1.2, 12), new Swirl(1.1, 5, 13), new Wander(0.6)),
                    new ShootTurning(14, 3, 120, 2, turn: 13, coolDown: 300),
                    new ShootTurning(14, 3, 120, 3, startAngle: 60, turn: -13, coolDown: 450),
                    new Shoot(14, 5, shootAngle: 10, projectileIndex: 0, predictive: 0.5, coolDown: 1100),
                    new Starfall(Starfall.Area.Players, 14, 2.2, 125, new Cooldown(1900, 300), color: 0xFF74B420,
                        effect: ConditionEffectIndex.Sick, effectMs: 1500, fillMs: 1200),
                    new KeepMinions("R2 Plague Rat", 2, 6000)
                    )
                ),
            R2Event(new ItemLoot("Flask of the Last Cure", 0.005), new ItemLoot("Realmforged Flask of the Last Cure", 0.0005),
                "Potion of Vitality", "Potion of Wisdom",
                new ItemLoot("Plague Poison", 0.01),
                new ItemLoot("Skull of Corrupted Souls", 0.003)
                )
            )
        .Init("Plague Cure",
            new State(
                new TransformOnDeath("Spilt Cure"),
                new State("Settle",
                    R2Shielded(),
                    new TimedTransition(1000, "Simmer")
                    ),
                new State("Simmer",
                    new ShootTurning(13, 3, 120, 0, turn: 16, coolDown: 900),
                    new ConditionAura(2.5, ConditionEffectIndex.Sick, 1200, 800),
                    new TimedTransition(17000, "Boil over")
                    ),
                new State("Boil over",
                    new Flash(0xF0FFB0, 0.15, 8),
                    new BombPattern(1, new[] { 0.0 }, 3.2, 140, 0xFF74B420, coolDown: 99999, delayMs: 1500),
                    new Shoot(0, 12, shootAngle: 30, fixedAngle: 0, coolDown: 99999, coolDownOffset: 1500),
                    new TimedTransition(1700, "Crumble")
                    ),
                new State("Crumble",
                    new Vanish(false)
                    )
                ))
        .Init("Spilt Cure",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Warm",
                    new HealPlayer(2.4, 800, 70),
                    new TimedTransition(7000, "Gone cold")
                    ),
                new State("Gone cold",
                    new Vanish(false)
                    )
                ))

        // ================================================================ the Possessed Pumpkin
        // Asleep in its patch among six small ones. Awake it breathes fire in sweeps and rolls across the
        // patch, leaving flames on both sides. At 60% it shuts itself up, and the small ones come: break
        // them (or wait out 22 seconds) and it has to open its eyes.
        .Init("Possessed Pumpkin",
            new State(
                new MinionsLeaveWithMe(),
                new DropPortalOnDeath("Haunted Cemetery Portal", 1.0),
                new OrderOnDeath(40, "Possessed Pumpkinling", "Wither"),
                new State("Asleep in the patch",
                    new SpawnRing("Possessed Pumpkinling", 6, 5.5, 30, aroundSpawn: true),
                    new TimedTransition(300, "Waiting")
                    ),
                R2Waiting("Breathing fire", "*the candle inside it lights, all by itself*", "TRICK. NO TREAT.", "WHO GOES TROMPING IN MY PATCH?"),
                new State("Patch",
                    new HpLessTransition(0.6, "Shutting up"),
                    new State("Breathing fire",
                        R2Hunt(0.45, 4),
                        new ShootTurning(12, 3, 12, 1, startAngle: -40, turn: 10, coolDown: 170, aimed: true),
                        new Shoot(14, 8, projectileIndex: 2, rotateAngle: 22.5, coolDown: 1600),
                        new TimedTransition(4200, "Winding up")
                        ),
                    new State("Winding up",
                        new Flash(0xFFB020, 0.12, 6),
                        new Taunt(0.35, "HERE I COME, READY OR NOT!", "ROLL UP, ROLL UP!"),
                        new Shoot(14, 5, shootAngle: 14, projectileIndex: 0, predictive: 0.5, coolDown: 99999),
                        new TimedTransition(900, "Rolling")
                        ),
                    new State("Rolling",
                        new DashAcross(8, 1500, 2, 150),
                        new Shoot(14, 12, projectileIndex: 3, coolDown: 99999, coolDownOffset: 1500),
                        new TimedTransition(1800, "Spitting seeds")
                        ),
                    new State("Spitting seeds",
                        R2Hunt(0.4, 5),
                        new ShootTurning(14, 4, 90, 2, turn: 13, coolDown: 300),
                        new Starfall(Starfall.Area.Scatter, 8, 1.8, 115, new Cooldown(900, 200), perVolley: 2, color: 0xFFFF9828, fillMs: 1200),
                        new TimedTransition(4800, "Winding up again")
                        ),
                    new State("Winding up again",
                        new Flash(0xFFB020, 0.12, 6),
                        new TimedTransition(900, "Rolling back")
                        ),
                    new State("Rolling back",
                        new DashAcross(8, 1400, 2, 150),
                        new Shoot(14, 12, projectileIndex: 3, coolDown: 99999, coolDownOffset: 1400),
                        new TimedTransition(1700, "Breathing fire")
                        )
                    ),
                // shut: nothing hurts it while its small ones are up and about
                new State("Shutting up",
                    new Taunt(true, "LIGHTS OUT. CHILDREN... GET THEM."),
                    R2Shielded(),
                    R2Still(),
                    new Order(40, "Possessed Pumpkinling", "Awake"),
                    new ShootTurning(14, 2, 180, 2, turn: 19, coolDown: 420),
                    new TimedTransition(1500, "Shut")
                    ),
                new State("Shut",
                    R2Shielded(),
                    R2Still(),
                    new ShootTurning(14, 2, 180, 2, turn: 19, coolDown: 420),
                    R2Wave(0, 8, 4, 1.6, 110, 0xFFFF9828, 4200), R2Wave(1, 12, 7, 1.6, 110, 0xFFFF9828, 4200),
                    new EntitiesNotExistsTransition(40, "Lit again", "Possessed Pumpkinling"),
                    new TimedTransition(22000, "Lit again")
                    ),
                new State("Harvest",
                    new HpLessTransition(0.25, "Burning down"),
                    new State("Lit again",
                        new Taunt("YOU SMASHED THEM. I LIKED THEM."),
                        new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                        R2Hunt(0.6, 3),
                        new ShootTurning(12, 4, 90, 1, turn: 8, coolDown: 170),
                        new Shoot(14, 3, shootAngle: 18, projectileIndex: 0, predictive: 0.5, coolDown: 1400),
                        new TimedTransition(7000, "Two rolls")
                        ),
                    new State("Two rolls",
                        new Flash(0xFFB020, 0.12, 6),
                        new TimedTransition(900, "First roll")
                        ),
                    new State("First roll",
                        new DashAcross(9, 1200, 2, 130),
                        new Shoot(14, 12, projectileIndex: 3, coolDown: 99999, coolDownOffset: 1200),
                        new TimedTransition(1500, "Second roll")
                        ),
                    new State("Second roll",
                        new DashAcross(9, 1200, 2, 130),
                        new Shoot(14, 12, shootAngle: 30, projectileIndex: 3, fixedAngle: 15, coolDown: 99999, coolDownOffset: 1200),
                        new TimedTransition(1500, "Bonfire")
                        ),
                    new State("Bonfire",
                        R2Still(),
                        new ShootTurning(12, 5, 72, 1, turn: 9, coolDown: 190),
                        R2Wave(0, 6, 3.5, 1.7, 120, 0xFFFF9828, 2800), R2Wave(1, 9, 6, 1.7, 120, 0xFFFF9828, 2800), R2Wave(2, 12, 8.5, 1.7, 120, 0xFFFF9828, 2800),
                        new TimedTransition(6000, "Lit again")
                        )
                    ),
                new State("Burning down",
                    new Taunt(true, "THE CANDLE... IS GETTING... LOW. BURN WITH ME!"),
                    new Flash(0xFF5010, 0.25, 20),
                    R2Hunt(0.7, 2),
                    new ShootTurning(12, 3, 120, 1, turn: 11, coolDown: 160),
                    new ShootTurning(14, 3, 120, 2, startAngle: 60, turn: -15, coolDown: 380),
                    new Shoot(14, 5, shootAngle: 13, projectileIndex: 0, predictive: 0.5, coolDown: 1500),
                    new Starfall(Starfall.Area.Players, 14, 2.2, 125, new Cooldown(2000, 300), color: 0xFFFF9828, fillMs: 1200)
                    )
                ),
            R2Event(new ItemLoot("Jack-o'-Lantern Trap", 0.005), new ItemLoot("Realmforged Jack-o'-Lantern Trap", 0.0005),
                "Potion of Attack", "Potion of Vitality",
                new ItemLoot("Candy Ring", 0.01),
                new ItemLoot("Ghostly Prism", 0.004),
                new ItemLoot("Candy Corn", 0.25)
                )
            )
        .Init("Possessed Pumpkinling",
            new State(
                new State("Only a pumpkin",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible)
                    ),
                new State("Awake",
                    R2Quip("Boo!", "Trick or EAT!", "Bite bite bite!", "Squash you!"),
                    new Flash(0xFFB020, 0.15, 4),
                    new State("Scurry",
                        new Prioritize(new StayCloseToSpawn(1.3, 14), new Follow(1.0, 14, 1.5), new Wander(0.6)),
                        new Shoot(10, 3, shootAngle: 16, predictive: 0.3, coolDown: 1200),
                        new TimedTransition(2600, "Pounce")
                        ),
                    new State("Pounce",
                        new Flash(0xFFB020, 0.1, 3),
                        new Charge(2.4, 10, coolDown: 700),
                        new Shoot(10, 8, coolDown: 99999, coolDownOffset: 900),
                        new TimedTransition(1200, "Scurry")
                        )
                    ),
                new State("Wither",
                    new Vanish(false)
                    )
                ))

        // ================================================================ the Ancient Kaiju
        // It picks from claws, a leap, stomps and its breath, never the same twice running. Before the
        // breath its back lights up, blue, plate by plate: it turns with the beam, so run the way it turns.
        .Init("Ancient Kaiju",
            new State(
                new MinionsLeaveWithMe(),
                new DropPortalOnDeath("Secluded Thicket Portal", 1.0),
                R2Waiting("Woken", "GWROOOAR!!"),
                new State("Woken",
                    new Shoot(0, 16, shootAngle: 22.5, projectileIndex: 2, fixedAngle: 0, coolDown: 99999),
                    new TimedTransition(900, "Choosing")
                    ),
                new State("Rampage",
                    new HpLessTransition(0.4, "Cornered"),
                    new State("Choosing",
                        new FreshRandomTransition("Ancient Kaiju", 1, null, "Claws", "Leap", "Stomp", "Back lights up")
                        ),
                    new State("Claws",
                        new Prioritize(new StayCloseToSpawn(0.9, 13), new Follow(0.8, 14, 2), new Wander(0.3)),
                        new Shoot(13, 5, shootAngle: 11, projectileIndex: 0, predictive: 0.3, coolDown: 1000),
                        new Shoot(13, 3, shootAngle: 14, projectileIndex: 0, angleOffset: 90, coolDown: 1000, coolDownOffset: 500),
                        new Shoot(13, 3, shootAngle: 14, projectileIndex: 0, angleOffset: -90, coolDown: 1000, coolDownOffset: 500),
                        new TimedTransition(5200, "Choosing")
                        ),
                    new State("Leap",
                        new LeapStrike(14, 3, 170, 1300, 2400, 2, 14),
                        new Shoot(13, 8, projectileIndex: 3, coolDown: 1600),
                        new TimedTransition(5600, "Choosing")
                        ),
                    new State("Stomp",
                        R2Hunt(0.35, 3),
                        R2Wave(0, 6, 3, 1.7, 130, 0xFF8C7850, 2500), R2Wave(1, 10, 5.5, 1.7, 130, 0xFF8C7850, 2500), R2Wave(2, 14, 8, 1.7, 130, 0xFF8C7850, 2500),
                        new Shoot(14, 10, projectileIndex: 2, rotateAngle: 18, coolDown: 2500, coolDownOffset: 900),
                        new TimedTransition(5300, "Choosing")
                        ),
                    new State("Back lights up",
                        R2Still(),
                        new Flash(0x28C0F8, 0.18, 8),
                        new Taunt(0.5, "*a hum, rising*") { Chat = false },
                        new Shoot(14, 12, projectileIndex: 3, coolDown: 99999),
                        new TimedRandomTransition(1500, false, "Breath, left", "Breath, right")
                        ),
                    new State("Breath, left",
                        new ShootTurning(15, 2, 180, 1, startAngle: 60, turn: -7, coolDown: 130, aimed: true),
                        new Shoot(14, 8, projectileIndex: 3, rotateAngle: 22.5, coolDown: 1300),
                        new TimedTransition(3900, "Choosing")
                        ),
                    new State("Breath, right",
                        new ShootTurning(15, 2, 180, 1, startAngle: -60, turn: 7, coolDown: 130, aimed: true),
                        new Shoot(14, 8, projectileIndex: 3, rotateAngle: 22.5, coolDown: 1300),
                        new TimedTransition(3900, "Choosing")
                        )
                    ),
                new State("Cornered",
                    new Taunt(true, "BRAOORRH...!!"),
                    R2Shielded(),
                    R2Still(),
                    new Flash(0x28C0F8, 0.15, 12),
                    new SpawnRing("R2 Raptor", 3, 6),
                    R2Wave(0, 8, 4, 2, 130, 0xFF28C0F8, 9000), R2Wave(1, 12, 7, 2, 130, 0xFF28C0F8, 9000),
                    new TimedTransition(2400, "Four breaths")
                    ),
                new State("Meltdown",
                    new HpLessTransition(0.12, "Rage"),
                    new State("Four breaths",
                        R2Still(),
                        new ShootTurning(15, 4, 90, 1, turn: 4, coolDown: 150),
                        new Starfall(Starfall.Area.Players, 14, 2, 125, new Cooldown(1900, 300), color: 0xFF28C0F8, fillMs: 1200),
                        new TimedTransition(5200, "Claws and leap")
                        ),
                    new State("Claws and leap",
                        new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                        new LeapStrike(14, 3, 170, 1200, 2600, 2, 16),
                        new Shoot(13, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.3, coolDown: 1100),
                        new TimedTransition(6000, "Four breaths back")
                        ),
                    new State("Four breaths back",
                        R2Still(),
                        new ShootTurning(15, 4, 90, 1, startAngle: 45, turn: -4, coolDown: 150),
                        new Shoot(14, 10, projectileIndex: 2, rotateAngle: 18, coolDown: 1800),
                        new TimedTransition(5200, "Claws and leap again")
                        ),
                    new State("Claws and leap again",
                        new TimedTransition(100, "Claws and leap")
                        )
                    ),
                new State("Rage",
                    new Taunt(true, "GRRRAAAAAAGH!!!"),
                    new Flash(0xFF2010, 0.3, 30),
                    new Prioritize(new StayCloseToSpawn(1.3, 13), new Follow(1.2, 14, 1.5), new Wander(0.4)),
                    new Shoot(13, 5, shootAngle: 12, projectileIndex: 0, predictive: 0.4, coolDown: 750),
                    new ShootTurning(14, 3, 120, 3, turn: 14, coolDown: 340),
                    R2Wave(0, 6, 3, 1.7, 130, 0xFFFF3020, 2600), R2Wave(1, 10, 5.5, 1.7, 130, 0xFFFF3020, 2600)
                    )
                ),
            R2Event(new ItemLoot("Titan's Backplate", 0.005), new ItemLoot("Realmforged Titan's Backplate", 0.0005),
                "Potion of Attack", "Potion of Defense",
                new ItemLoot("Leaf Bow", 0.005),
                new ItemLoot("Crystal Bone Ring", 0.005)
                )
            )

        // ================================================================ the Plaguebound Church
        .Init("R2 Plague Rat",
            new State(
                R2Quip("Skreee!", "*scratch scratch*", "Cheese... brains... same thing."),
                new State("Scurrying",
                    new Prioritize(new StayCloseToSpawn(1.3, 16), new Swirl(1.2, 4, 10), new Wander(0.7)),
                    new Shoot(9, 2, shootAngle: 14, projectileIndex: 1, coolDown: 900),
                    new TimedTransition(3200, "Biting")
                    ),
                new State("Biting",
                    new Charge(2.3, 9, coolDown: 700),
                    new Shoot(4, 3, shootAngle: 16, projectileIndex: 0, coolDown: 450),
                    new TimedTransition(1500, "Scurrying")
                    )
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Bell Penitent",
            new State(
                R2Quip("Bring out... oh. You're alive.", "Ding.", "Repent! Or don't. Same bell."),
                R2Keep(0.7, 5),
                new Shoot(10, 3, shootAngle: 40, projectileIndex: 0, coolDown: 1500),
                new Shoot(10, 1, projectileIndex: 1, predictive: 0.5, coolDown: 900)
                ),
            R2Mob("Potion of Wisdom"))
        .Init("R2 Leech Bearer",
            new State(
                R2Walk(0.6, 10, 3),
                new Shoot(10, 4, shootAngle: 12, projectileIndex: 0, predictive: 0.3, coolDown: 1500),
                // a jar of leeches thrown where you stand
                new BombPattern(1, new[] { 0.0 }, 2.0, 95, 0xFF841C34, new Cooldown(4200, 800), delayMs: 1100, effect: ConditionEffectIndex.Bleeding,
                    effectMs: 2500, coolDownOffset: 1800, maxRange: 8, aimed: true),
                new Shoot(10, 6, projectileIndex: 1, coolDown: 3200)
                ),
            R2Mob("Potion of Defense"))
        // the Bellringer tolls the hours: each toll goes out over the floor in rings. At midnight, twelve
        .Init("R2 Hollow Bellringer",
            new State(
                R2Waiting("Tolling", "Shh. Listen. It's for you.", "One more. There's always room for one more."),
                new State("The small hours",
                    new HpLessTransition(0.45, "Midnight"),
                    new State("Tolling",
                        R2Hunt(0.35, 4),
                        R2Wave(0, 6, 2.5, 1.6, 120, 0xFFCF8F1C, 3200), R2Wave(1, 10, 5, 1.6, 120, 0xFFCF8F1C, 3200), R2Wave(2, 14, 7.5, 1.6, 120, 0xFFCF8F1C, 3200),
                        new Shoot(13, 8, projectileIndex: 0, rotateAngle: 22.5, coolDown: 1600),
                        new TimedTransition(6600, "Swinging")
                        ),
                    new State("Swinging",
                        new Flash(0xF6C640, 0.18, 4),
                        new Prioritize(new StayCloseToSpawn(1.6, 12), new Charge(2.2, 12, coolDown: 1500)),
                        new ShootTurning(13, 3, 14, 1, startAngle: -50, turn: 20, coolDown: 260, aimed: true),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1500, coolDownOffset: 800),
                        new TimedTransition(4500, "Tolling")
                        )
                    ),
                new State("Midnight",
                    new Taunt("Twelve. Count them with me. ONE."),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Flash(0xFFF2A0, 0.3, 8),
                    R2Hunt(0.45, 3),
                    new Shoot(13, 12, projectileIndex: 0, rotateAngle: 15, coolDown: 1400),
                    new ShootTurning(13, 2, 180, 2, turn: 15, coolDown: 320),
                    new BombPattern(1, new[] { 0.0 }, 2.4, 140, 0xFFCF8F1C, coolDown: 2100, delayMs: 1100, aimed: true),
                    R2Wave(0, 8, 4, 1.6, 120, 0xFFCF8F1C, 3600), R2Wave(1, 12, 7, 1.6, 120, 0xFFCF8F1C, 3600)
                    ),
                new DropPortalOnDeath("Manor of the Immortals Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Vitality"))
        // the Abbess's candles burn in a cross that turns as she says her office; her penitents shield her
        .Init("R2 Plague Abbess",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Matins", "Kneel, child. You'll be down there soon enough.", "Have you come to confess? Everyone coughs up in the end."),
                new State("The office",
                    new HpLessTransition(0.5, "The procession"),
                    new State("Matins",
                        R2Still(),
                        new BombPattern(4, new[] { 2.0, 4.0, 6.0, 8.0 }, 1.4, 115, 0xFF74B420, coolDown: 1800, turn: 45, delayMs: 1100),
                        new Shoot(13, 3, shootAngle: 12, projectileIndex: 1, predictive: 0.5, coolDown: 1300),
                        new TimedTransition(5600, "Censing")
                        ),
                    new State("Censing",
                        R2Round(0.8, 5),
                        new ShootTurning(13, 2, 180, 0, turn: 21, coolDown: 260),
                        new Shoot(13, 6, projectileIndex: 2, rotateAngle: 30, coolDown: 1300),
                        new TimedTransition(5000, "Matins")
                        )
                    ),
                new State("The procession",
                    new Taunt("Come, brothers. Walk with me."),
                    R2Shielded(),
                    R2Still(),
                    new SpawnRing("R2 Bell Penitent", 3, 4),
                    new ShootTurning(13, 3, 120, 2, turn: 13, coolDown: 380),
                    new TimedTransition(1500, "Behind them")
                    ),
                new State("Behind them",
                    R2Shielded(),
                    R2Shy(0.5),
                    new ShootTurning(13, 3, 120, 2, turn: 13, coolDown: 380),
                    new EntityNotExistsTransition("R2 Bell Penitent", 14, "Compline"),
                    new TimedTransition(14000, "Compline")
                    ),
                new State("Compline",
                    new Taunt("Then I shall sing it ALONE!"),
                    R2Hunt(0.7, 4),
                    new BombPattern(4, new[] { 2.0, 4.0, 6.0, 8.0 }, 1.4, 120, 0xFF74B420, coolDown: 2000, turn: 45, delayMs: 1100),
                    new ShootTurning(13, 4, 90, 0, turn: 17, coolDown: 420),
                    new Shoot(13, 5, shootAngle: 12, projectileIndex: 1, predictive: 0.5, coolDown: 1200)
                    ),
                new DropPortalOnDeath("Toxic Sewers Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Vitality"))

        // ================================================================ the Haunted Hollow
        .Init("R2 Sickle Scarecrow",
            new State(
                R2Quip("If I only had YOUR brain.", "Caw. Just kidding.", "Straw man? Straw MAN?"),
                new State("Standing about",
                    R2Walk(0.5, 10, 3),
                    new Shoot(10, 2, shootAngle: 24, projectileIndex: 1, coolDown: 1200),
                    new TimedTransition(3400, "Reaping")
                    ),
                new State("Reaping",
                    new Flash(0xF4D478, 0.15, 3),
                    new Charge(2.0, 9, coolDown: 800),
                    new ShootTurning(6, 2, 180, 0, turn: 45, coolDown: 200),
                    new TimedTransition(1800, "Standing about")
                    )
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Hollow Bat",
            new State(
                new Prioritize(new StayCloseToSpawn(1.3, 16), new Swirl(1.2, 4, 10), new Wander(0.8)),
                new Shoot(9, 1, projectileIndex: 0, predictive: 0.3, coolDown: 1500),
                new Shoot(9, 3, shootAngle: 18, projectileIndex: 1, coolDown: 1000)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Harvest Ghost",
            new State(
                R2Quip("Boooo-hoo.", "I was a person once. Then, a turnip.", "Got a light?"),
                R2Keep(0.8, 5),
                new Shoot(10, 3, shootAngle: 120, projectileIndex: 1, fixedAngle: 0, rotateAngle: 19, coolDown: 550),
                // its candle, dropped three times in a row toward you
                new BombPattern(1, new[] { 0.0 }, 1.6, 95, 0xFFFF9828, new Cooldown(3800, 800), delayMs: 1100, coolDownOffset: 1400, maxRange: 9, aimed: true),
                new Shoot(10, 1, projectileIndex: 0, predictive: 0.5, coolDown: 1100)
                ),
            R2Mob("Potion of Wisdom"))
        // the Rider crosses the lair at a gallop, hedging it with green fire, and throws his head between
        .Init("R2 Headless Rider",
            new State(
                R2Waiting("Reining in", "*hoofbeats. No breathing*", "Yours looks about my size."),
                new State("The ride",
                    new HpLessTransition(0.45, "Where is it"),
                    new State("Reining in",
                        new Flash(0xB8F060, 0.15, 4),
                        new Shoot(13, 3, shootAngle: 16, projectileIndex: 2, coolDown: 700),
                        new TimedTransition(900, "Gallop")
                        ),
                    new State("Gallop",
                        new DashAcross(8, 1300, 1, 130),
                        new TimedTransition(1500, "Throwing his head")
                        ),
                    new State("Throwing his head",
                        new Taunt(0.35, "Catch!", "Heads up!", "Mind your head. Or mine."),
                        R2Round(0.9, 6),
                        new Shoot(14, 1, projectileIndex: 0, predictive: 0.6, coolDown: 1100),
                        new BombPattern(1, new[] { 0.0 }, 2.3, 140, 0xFFFF9828, coolDown: 2200, delayMs: 1100, aimed: true),
                        new Shoot(13, 6, projectileIndex: 1, rotateAngle: 30, coolDown: 1500),
                        new TimedTransition(4600, "Reining in")
                        )
                    ),
                new State("Where is it",
                    new Taunt("Where is it? WHERE'S MY HEAD? ...I'll take any!"),
                    new Flash(0xB8F060, 0.2, 8),
                    new State("Riding you down",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.0, 13, coolDown: 900)),
                        new Shoot(5, 5, shootAngle: 18, projectileIndex: 2, coolDown: 450),
                        new Shoot(13, 10, projectileIndex: 1, coolDown: 1300),
                        new TimedTransition(3600, "Across and back")
                        ),
                    new State("Across and back",
                        new DashAcross(8, 1100, 1, 110),
                        new TimedTransition(1300, "Heads rolling")
                        ),
                    new State("Heads rolling",
                        R2Hunt(0.5, 5),
                        new Shoot(14, 5, shootAngle: 24, projectileIndex: 0, coolDown: 1200),
                        new Starfall(Starfall.Area.Players, 13, 2.1, 125, new Cooldown(1600, 300), color: 0xFFFF9828, fillMs: 1200),
                        new TimedTransition(3800, "Riding you down")
                        )
                    ),
                new DropPortalOnDeath("Haunted Cemetery Portal", 0.3)
                ),
            R2Quest("Potion of Speed", "Potion of Attack"))
        // the Witch stirs three brews, and at the end tips them all over the floor
        .Init("R2 Hollow Witch",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Eye of newt", "You're early, dearie. The pot's not hot.", "Toe of frog. Finger of guest."),
                new State("Stirring",
                    new HpLessTransition(0.45, "Tipping the pot"),
                    new State("Eye of newt",
                        R2Shy(0.5),
                        new ShootTurning(13, 4, 90, 0, turn: 12, coolDown: 320),
                        new Shoot(13, 3, shootAngle: 13, projectileIndex: 1, predictive: 0.5, coolDown: 1200),
                        new TimedTransition(4400, "On the broom")
                        ),
                    new State("On the broom",
                        new Taunt(0.4, "Up, up, UP!", "Mind the hat!"),
                        R2Round(1.5, 6.5),
                        new BombPattern(1, new[] { 0.0 }, 1.8, 115, 0xFF9C78D0, coolDown: 700, delayMs: 1100, aimed: true),
                        new Shoot(13, 2, shootAngle: 180, projectileIndex: 2, rotateAngle: 35, fixedAngle: 0, coolDown: 400),
                        new TimedTransition(4600, "Wart of toad")
                        ),
                    new State("Wart of toad",
                        R2Still(),
                        new BombPattern(6, new[] { 2.5, 5.0, 7.5 }, 1.5, 115, 0xFF9C78D0, coolDown: 1800, turn: 30, delayMs: 1100),
                        new Shoot(13, 5, shootAngle: 12, projectileIndex: 2, predictive: 0.4, coolDown: 1400),
                        new TimedTransition(4400, "Eye of newt")
                        )
                    ),
                new State("Tipping the pot",
                    new Taunt("Waste not, want not! ALL of it!"),
                    R2Shielded(),
                    R2Still(),
                    new Flash(0xD0A0FF, 0.2, 8),
                    new SpawnRing("R2 Hollow Bat", 3, 4),
                    R2Wave(0, 6, 3, 1.7, 115, 0xFF9C78D0, 9000), R2Wave(1, 10, 5.5, 1.7, 115, 0xFF9C78D0, 9000), R2Wave(2, 14, 8, 1.7, 115, 0xFF9C78D0, 9000),
                    new TimedTransition(2200, "Cackling")
                    ),
                new State("Cackling",
                    new Taunt(0.5, new Cooldown(8000, 2000), "Eeeheeheehee!", "I'll get you, AND your little pet!"),
                    R2Round(1.1, 5.5),
                    new ShootTurning(13, 4, 90, 0, turn: -13, coolDown: 320),
                    new Shoot(13, 5, shootAngle: 13, projectileIndex: 1, predictive: 0.5, coolDown: 1300),
                    new Starfall(Starfall.Area.Scatter, 8, 1.7, 115, new Cooldown(1000, 200), perVolley: 2, color: 0xFF9C78D0, fillMs: 1200)
                    ),
                new DropPortalOnDeath("Manor of the Immortals Portal", 0.3)
                ),
            R2Quest("Potion of Wisdom", "Potion of Dexterity"))

        // ================================================================ the Primeval Jungle
        .Init("R2 Raptor",
            new State(
                R2Quip("*click click click*", "Skraaa!", "*sniff*"),
                new State("Circling round",
                    new Prioritize(new StayCloseToSpawn(1.2, 16), new Orbit(1.1, 4.5, 11), new Wander(0.6)),
                    new Shoot(9, 2, shootAngle: 12, projectileIndex: 1, coolDown: 1100),
                    new TimedTransition(2800, "Leaping in")
                    ),
                new State("Leaping in",
                    new Flash(0xFFCC80, 0.12, 2),
                    new Charge(2.6, 9, coolDown: 700),
                    new Shoot(4, 3, shootAngle: 15, projectileIndex: 0, coolDown: 400),
                    new TimedTransition(1300, "Circling round")
                    )
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Club Tail",
            new State(
                R2Walk(0.35, 9, 2),
                new Shoot(9, 3, shootAngle: 20, projectileIndex: 0, coolDown: 1500),
                // its tail comes round and the ground jumps
                new BombPattern(5, new[] { 2.6 }, 1.4, 100, 0xFF8C7850, new Cooldown(4400, 800), delayMs: 1200, turn: 36, coolDownOffset: 1600),
                new Shoot(9, 8, projectileIndex: 1, coolDown: 4400, coolDownOffset: 2800)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Pterosaur",
            new State(
                new State("Gliding",
                    R2Keep(1.1, 6),
                    new Shoot(10, 3, shootAngle: 14, projectileIndex: 0, predictive: 0.4, coolDown: 1100),
                    new TimedTransition(3600, "Stooping")
                    ),
                new State("Stooping",
                    new Flash(0xE0FCE0, 0.12, 3),
                    new Charge(2.8, 11, coolDown: 900),
                    new Shoot(10, 6, projectileIndex: 1, coolDown: 99999, coolDownOffset: 800),
                    new TimedTransition(1300, "Gliding")
                    )
                ),
            R2Mob("Potion of Dexterity"))
        // the Tyrant King stalks, roars (and the roar's gap moves), then comes through it, jaws first
        .Init("R2 Tyrant King",
            new State(
                new MinionsLeaveWithMe(),
                R2Waiting("Stalking", "*the water in your potion trembles*"),
                new State("The hunt",
                    new HpLessTransition(0.45, "Blood in the air"),
                    new State("Stalking",
                        R2Hunt(0.6, 3),
                        new Shoot(13, 4, shootAngle: 12, projectileIndex: 2, predictive: 0.4, coolDown: 1200),
                        R2Wave(0, 6, 2.5, 1.5, 120, 0xFF8C7850, 2600), R2Wave(1, 9, 5, 1.5, 120, 0xFF8C7850, 2600),
                        new TimedTransition(5200, "Roaring")
                        ),
                    new State("Roaring",
                        new Taunt(0.6, "RRRAAAAAWR!"),
                        new Flash(0xD4DC90, 0.15, 5),
                        R2Still(),
                        new ShootFormation(14, 1, R2Wall(4, 2), 1, coolDown: 1500),
                        new ShootFormation(14, 1, R2Wall(4, -2), 1, coolDown: 1500, coolDownOffset: 750),
                        new TimedTransition(3000, "Jaws")
                        ),
                    new State("Jaws",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.0, 13, coolDown: 1000)),
                        new Shoot(4, 3, shootAngle: 16, projectileIndex: 0, coolDown: 450),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1300, coolDownOffset: 700),
                        new TimedTransition(3400, "Stalking")
                        )
                    ),
                new State("Blood in the air",
                    new Taunt("*it smells blood. Some of it is its own. It doesn't mind*"),
                    new Flash(0xFF4020, 0.25, 10),
                    new Spawn("R2 Raptor", maxChildren: 2, initialSpawn: 0, coolDown: 999999, givesNoXp: false),
                    new State("Frenzy",
                        new Prioritize(new StayCloseToSpawn(2, 13), new Charge(3.3, 13, coolDown: 750)),
                        new Shoot(4, 5, shootAngle: 14, projectileIndex: 0, coolDown: 400),
                        new Shoot(13, 8, projectileIndex: 1, rotateAngle: 22.5, coolDown: 1100),
                        new TimedTransition(3600, "Catching its breath")
                        ),
                    new State("Catching its breath",
                        R2Hunt(0.3, 3),
                        new ShootTurning(13, 4, 90, 2, turn: 13, coolDown: 320),
                        new BombPattern(1, new[] { 0.0 }, 2.4, 135, 0xFF8C7850, coolDown: 1500, delayMs: 1100, aimed: true),
                        new TimedTransition(4200, "Frenzy")
                        )
                    ),
                new DropPortalOnDeath("Forbidden Jungle Portal", 0.3)
                ),
            R2Quest("Potion of Attack", "Potion of Speed"))
        // the Horned Elder paws the ground, crosses the lair and shakes it when it stops
        .Init("R2 Horned Elder",
            new State(
                R2Waiting("Head down", "*it was here before the trees. It would like you to leave*"),
                new State("Grazing disturbed",
                    new HpLessTransition(0.4, "Earthshaker"),
                    new State("Head down",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        R2Hunt(0.35, 4),
                        new ShootFormation(14, 1, new[] { 1.2, 0, 0, -1.3, 0, 1.3 }, 1, coolDown: 1300),
                        new Shoot(13, 8, projectileIndex: 2, rotateAngle: 22.5, coolDown: 1600),
                        new TimedTransition(5000, "Pawing")
                        ),
                    new State("Pawing",
                        new Flash(0xF4ECB4, 0.15, 5),
                        new TimedTransition(1000, "Thundering across")
                        ),
                    new State("Thundering across",
                        new DashAcross(8, 1400, 0, 220),
                        new TimedTransition(1500, "Shaking")
                        ),
                    new State("Shaking",
                        R2Still(),
                        R2Wave(0, 6, 2.5, 1.7, 125, 0xFF8C7850, 9000), R2Wave(1, 10, 5, 1.7, 125, 0xFF8C7850, 9000), R2Wave(2, 14, 7.5, 1.7, 125, 0xFF8C7850, 9000),
                        new Shoot(13, 10, projectileIndex: 0, coolDown: 1500, coolDownOffset: 500),
                        new TimedTransition(2800, "Head down")
                        )
                    ),
                new State("Earthshaker",
                    new Taunt("*the ground remembers being lava*"),
                    new Flash(0xFFA826, 0.25, 8),
                    new State("Across",
                        new DashAcross(8, 1200, 0, 180),
                        new TimedTransition(1400, "Rockfall")
                        ),
                    new State("Rockfall",
                        R2Hunt(0.5, 3),
                        new Starfall(Starfall.Area.Scatter, 9, 1.9, 130, new Cooldown(800, 150), perVolley: 2, color: 0xFFF0640E, fillMs: 1200),
                        new ShootTurning(13, 4, 90, 2, turn: 15, coolDown: 320),
                        new ShootFormation(14, 1, new[] { 1.2, 0, 0, -1.3, 0, 1.3 }, 1, coolDown: 1200),
                        new TimedTransition(4800, "Across")
                        )
                    ),
                new DropPortalOnDeath("Forbidden Jungle Portal", 0.3)
                ),
            R2Quest("Potion of Defense", "Potion of Attack"));
    }
}
