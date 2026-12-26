using Shared.resources;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;
using WorldServer.logic.behaviors.doomed;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Crucible's upper floors, VI and up (the first five and what they all share: BehaviorDb.
    // Crucible.cs). Harder than the Sovereign by a little each, and each built round one rule of its
    // own: taught, then twisted, then turned round on the champion. Playing it well is always what
    // hurts them most; no phase leaves them untouchable without something to do about it; whatever
    // hits hardest is marked at least 1.2 s ahead; and each is as beatable alone as in a group.
    partial class BehaviorDb
    {
        private const uint StormGlow = 0xFF8A6CFF, BoltGlow = 0xFFFFE45A, InkGlow = 0xFF8A5CFF, LightGlow = 0xFFFFD860,
            WyrmGlow = Serpent.Glow, BloodGlow = Serpent.Blood, HouseGlow = House.Gold, CardGlow = House.Red, DawnGlow = Summit.Dawn, EchoGlow = Summit.Echo;

        private _ CrucibleUpperTower = () => Behav()
            // ================================================================================
            // VI. The Stormspire: Tavrex, the Storm Warden
            // His lightning follows you, and four storm rods stand round the floor: bring a bolt to
            // each. Three charged discharge into him (behaviors/Stormspire.cs).
            // - 100% to 65%: Lightning Rods: a bolt at a time; storm lances in threes, turning rings of
            //   static, his hawks. Every so often a drumroll: five beats, each a ring of the drums with
            //   gaps that step round, and a thunder javelin on the last.
            // - 65%: Blackout: the drums stop and the light goes. He can't be touched until three rods
            //   are charged. Lightning shows where the floor will be struck, then the dark takes it:
            //   remember it (FlashSweeps). 40 s at most.
            // - 65% to 30%: Live Wires: the rods go round him, and current runs from each charged one to
            //   the spire and to its neighbour. One is always charged.
            // - 30% to 12%: Thunderhead: Overcharged; the deck blows away and leaves the thundercloud
            //   it stood on; two bolts at a time.
            // - 12%: Grounded: the rods burst. He is the tallest thing left: bring his own bolts back
            //   to him.
            .Init("Stormspire Heart",
                new State(
                    new State("Idle"),
                    new State("Fight",
                        new ArenaForm(),
                        new State("Rods",
                            new SpawnRing(Stormspire.RodId, 4, G(8.5), 45, aroundSpawn: true),
                            new RemoveEntitiesOnExit(40, Stormspire.RodId),
                            new State("Static"),
                            new State("Blackout", new FlashSweeps(G(19))),
                            new State("Wires", new LiveWires(9, G(2.4))),
                            new State("Thunderhead", new LiveWires(-6, G(8)))
                        ),
                        new State("Grounded")
                    )
                )
            )
            .Init(Stormspire.RodId, new State(new State("Stand")))
            .Init("Thunderhawk", new State(
                new Prioritize(new Follow(1.7, CrucibleSight, 1), new Wander(0.6)),
                new Shoot(6, 3, 14, projectileIndex: 0, predictive: 0.3, coolDown: 1100)
            ))
            .Init("Tavrex, the Storm Warden",
                new State(
                    new BossStats(370000, 72, 1.0, 0.35),
                    new CrucibleCaches(),
                    new State("Arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Stormspire Heart", "Static"),
                        new Flash(StormGlow, 0.3, 6),
                        new Taunt(true, "You climbed past the Sovereign. Good. The drums were getting bored.") { Bubble = false },
                        new TimedTransition(3000, "Static Rise")
                    ),
                    new State("Static Rise",
                        new CrucibleCue(64, shake: true),
                        new Taunt(true, "The storm will find you. See that it finds something taller.") { Bubble = false },
                        new TimedTransition(100, "Static")
                    ),
                    new State("Static",
                        new HpLessTransition(0.65, "Blackout Rise"),
                        new BaitedBolts(1, 3600),
                        new State("Static Fight",
                            new Prioritize(new StayCloseToSpawn(0.6, Gi(5)), new Follow(0.5, CrucibleSight, 4)),
                            StormKit(1.0),
                            new TimedTransition(9500, "Drumroll")
                        ),
                        Drumroll("Static Fight")
                    ),
                    new State("Blackout Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new RodsDark(),
                        new CrucibleCue(65, shake: true),
                        new Flash(0xFF101020, 0.2, 8),
                        new Taunt(true, "Hush. Listen to the dark.") { Bubble = false },
                        new Order(40, "Stormspire Heart", "Blackout"),
                        new TimedTransition(1500, "Blackout")
                    ),
                    new State("Blackout",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new BaitedBolts(1, 3000, firstMs: 900),
                        // orbs drifting out of the dark, slow and bright
                        new Shoot(0, 6, 60, fixedAngle: 0, rotateAngle: 17, projectileIndex: 1, coolDown: 2300),
                        new RodsLitTransition("Wires Rise"),
                        new TimedTransition(40000, "Wires Rise")
                    ),
                    new State("Wires Rise",
                        new RodsDischarge(1),
                        new CrucibleCue(66, shake: true),
                        RiseBurst(18, 2),
                        new Taunt(true, "Clever. Then let us join them up.") { Bubble = false },
                        new Order(40, "Stormspire Heart", "Wires"),
                        new TimedTransition(1800, "Wires")
                    ),
                    new State("Wires",
                        new HpLessTransition(0.30, "Thunderhead Rise"),
                        new BaitedBolts(1, 3300, stray: 1, keep: 1),
                        new State("Wires Fight",
                            new Prioritize(new StayCloseToSpawn(0.6, Gi(5)), new Follow(0.5, CrucibleSight, 4)),
                            StormKit(0.92),
                            new TimedTransition(9000, "Wires Drumroll")
                        ),
                        Drumroll("Wires Fight", "Wires Drumroll")
                    ),
                    new State("Thunderhead Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(1),
                        new RodsDark(),
                        RiseBurst(20, 2),
                        new CrucibleCue(67, shake: true),
                        new Flash(BoltGlow, 0.15, 14),
                        new Taunt(true, "ENOUGH STONE. STAND ON THE STORM ITSELF!") { Bubble = false },
                        new Order(40, "Stormspire Heart", "Thunderhead"),
                        new TimedTransition(2600, "Thunderhead")
                    ),
                    new State("Thunderhead",
                        new HpLessTransition(0.12, "Grounded Rise"),
                        new SetAltTexture(1),
                        new BaitedBolts(2, 3400),
                        new Prioritize(new StayCloseToSpawn(0.7, Gi(5)), new Follow(0.6, CrucibleSight, 4)),
                        StormKit(0.88),
                        // the storm turning round him: two arms of sparks
                        new Shoot(0, 2, 180, fixedAngle: 0, rotateAngle: 13, projectileIndex: 2, coolDown: 260),
                        new Shoot(CrucibleSight, 1, projectileIndex: 3, predictive: 0.5, coolDown: 5200, coolDownOffset: 3000)
                    ),
                    new State("Grounded Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(1),
                        RiseBurst(20, 1),
                        new CrucibleCue(68, shake: true),
                        new Flash(StormGlow, 0.15, 14),
                        new Taunt(true, "No rods. No roof. Only you, and me, and the sky.") { Bubble = false },
                        new Order(40, "Stormspire Heart", "Grounded"),
                        new TimedTransition(2600, "Grounded")
                    ),
                    new State("Grounded",
                        new SetAltTexture(1),
                        new BaitedBolts(2, 2700, radius: 2.0, grounded: true),
                        new Prioritize(new StayCloseToSpawn(0.5, Gi(3)), new Follow(0.4, CrucibleSight, 5)),
                        // four arms of sparks, a ring of static through them, lances
                        new Shoot(0, 4, 90, fixedAngle: 0, rotateAngle: -11, projectileIndex: 2, coolDown: 330),
                        new Shoot(0, 12, 30, fixedAngle: 0, rotateAngle: 15, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1200),
                        new Shoot(CrucibleSight, 3, 13, projectileIndex: 0, predictive: 0.5, coolDown: 1700)
                    )
                ),
                UpperLoot("Life", 0.17,
                    new ItemLoot("Tavrex's Conductor", 0.005), // the white bag: a Sorcerer's (Player.CruciblePowers.cs)
                    new ItemLoot("Lil' Tavrex Generator", 0.01)) // 1 in 200: Loots.PetDropRate halves every pet
            )
            // his lances, a ring of static turning, sparks, a bolt on the enemy; Overcharged, the
            // storm's two arms; and his lightning in your hands
            .Init("Lil' Tavrex", ChampionPet(60,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Berserk, 2000, 9000),
                    new PetShoot(10, 3, 5, 0, 0, 1000),
                    new PetShoot(10, 12, 30, 0, 1, 2600, rotateAngle: 11),
                    new PetNova(1500, 1800, 3500, 10, 2.5, null, 0, BoltGlow),
                },
                new PetShoot(10, 2, 180, 0, 2, 260, rotateAngle: 13)))

            // ================================================================================
            // VII. The Lightless Gallery: Nocthul, the Unlit
            // The canvas in the floor is flooded with his ink, and where you walk it turns to light.
            // Two thirds of it lit unveils him for 8 s; then he spills it all again
            // (behaviors/Gallery.cs, the canvas's rules in InkCanvas.cs).
            // - 100% to 70%: First Stroke: ink lashes in threes, turning rings of pure colour, palette
            //   knives, his inklings; strokes of the great brush across the canvas; blots that burst
            //   out of whatever is still ink.
            // - 70%: The Unfinished Portrait: he can't be touched while four portraits paint
            //   themselves. Keep the floor before one lit and it's wiped; all four, and he is unveiled.
            //   Any left after 24 s steps out and fights.
            // - 70% to 30%: Negative: every 8 s light and ink change places, and what was light burns.
            // - 30% to 12%: Blot: pools of ink that devour spread and join: cut them back from the edge.
            // - 12%: Lights Out: nothing but the trail behind you, and it fades. Close it round him.
            .Init("Gallery Heart",
                new State(
                    new State("Idle"),
                    new State("Fight",
                        new ArenaForm(),
                        new InkFloor(G(12)),
                        new State("Stroke"),
                        new State("Portraits"),
                        new State("Negative"),
                        new State("Blot"),
                        new State("Dark")
                    )
                )
            )
            .Init(UnfinishedPortraits.Portrait, new State(new State("Hang")))
            .Init(UnfinishedPortraits.Shade, new State(
                new Prioritize(new Follow(0.9, CrucibleSight, 4), new Wander(0.5)),
                new Shoot(CrucibleSight, 3, 16, projectileIndex: 0, predictive: 0.4, coolDown: 1500),
                new Shoot(0, 8, 45, fixedAngle: 0, rotateAngle: 19, projectileIndex: 1, coolDown: 3400, coolDownOffset: 1500)
            ))
            .Init("Inkling", Rusher(1.5))
            .Init("Nocthul, the Unlit",
                new State(
                    new BossStats(400000, 74, 1.0, 0.35),
                    new CrucibleCaches(),
                    new State("Arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Gallery Heart", "Stroke"),
                        new Flash(InkGlow, 0.3, 6),
                        new Taunt(true, "Hold still. You have such unfinished faces.") { Bubble = false },
                        new TimedTransition(3000, "Stroke Rise")
                    ),
                    new State("Stroke Rise",
                        new CrucibleCue(70, shake: true),
                        new Taunt(true, "Walk where you like. I only need you to leave a mark.") { Bubble = false },
                        new TimedTransition(100, "Stroke")
                    ),
                    new State("Stroke",
                        new HpLessTransition(0.70, "Portrait Rise"),
                        new State("Stroke Fight",
                            new Prioritize(new StayCloseToSpawn(0.6, Gi(5)), new Follow(0.5, CrucibleSight, 4)),
                            new BrushStrokes(5200),
                            new InkBlots(2900),
                            InkKit(1.0),
                            new UnveiledTransition("Stroke Bare")
                        ),
                        NocthulBare("Stroke Bare", "Stroke Fight")
                    ),
                    new State("Portrait Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new CrucibleCue(71, shake: true),
                        new Flash(InkGlow, 0.2, 8),
                        new Taunt(true, "Four faces I never finished. They have been so patient.") { Bubble = false },
                        new Order(40, "Gallery Heart", "Portraits"),
                        new TimedTransition(1500, "Portraits")
                    ),
                    new State("Portraits",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new UnfinishedPortraits(G(9.4), 24000),
                        new BrushStrokes(5600, firstMs: 3500),
                        // slow colour, turning, with room between
                        new Shoot(0, 6, 60, fixedAngle: 0, rotateAngle: 19, projectileIndex: 1, coolDown: 2100),
                        new Shoot(CrucibleSight, 3, 14, projectileIndex: 0, predictive: 0.3, coolDown: 2800, coolDownOffset: 1000),
                        new PortraitsTransition("Portraits Wiped"),
                        new PortraitsTransition("Negative Rise", stepped: true)
                    ),
                    new State("Portraits Wiped",
                        new Unveil(),
                        new Flash(LightGlow, 0.25, 30),
                        new Taunt(true, "MY WORK! Years! YEARS of it!") { Bubble = false },
                        new TimedTransition(Gallery.BareMs, "Negative Rise")
                    ),
                    new State("Negative Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new CrucibleCue(72, shake: true),
                        RiseBurst(18, 1),
                        new Taunt(true, "Then look at it the other way round.") { Bubble = false },
                        new Order(40, "Gallery Heart", "Negative"),
                        new TimedTransition(2600, "Negative")
                    ),
                    new State("Negative",
                        new HpLessTransition(0.30, "Blot Rise"),
                        new State("Negative Fight",
                            new Prioritize(new StayCloseToSpawn(0.6, Gi(5)), new Follow(0.5, CrucibleSight, 4)),
                            new TurnOver(8000),
                            new BrushStrokes(6100, firstMs: 4200),
                            InkKit(0.94),
                            new UnveiledTransition("Negative Bare")
                        ),
                        NocthulBare("Negative Bare", "Negative Fight")
                    ),
                    new State("Blot Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(0),
                        RiseBurst(20, 5),
                        new CrucibleCue(73, shake: true),
                        new Flash(0xFFC0284C, 0.15, 14),
                        new Taunt(true, "It is hungry. I have been feeding it critics.") { Bubble = false },
                        new Order(40, "Gallery Heart", "Blot"),
                        new TimedTransition(2600, "Blot")
                    ),
                    new State("Blot",
                        new HpLessTransition(0.12, "Dark Rise"),
                        new State("Blot Fight",
                            new Prioritize(new StayCloseToSpawn(0.7, Gi(5)), new Follow(0.6, CrucibleSight, 4)),
                            new BrushStrokes(6400, count: 2, width: 3.0),
                            InkKit(0.9),
                            new Shoot(CrucibleSight, 1, projectileIndex: 3, predictive: 0.5, coolDown: 5200, coolDownOffset: 3000),
                            new UnveiledTransition("Blot Bare")
                        ),
                        NocthulBare("Blot Bare", "Blot Fight")
                    ),
                    new State("Dark Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(0),
                        RiseBurst(20, 1),
                        new CrucibleCue(74, shake: true),
                        new Flash(InkGlow, 0.15, 14),
                        new Taunt(true, "No more pictures. No more light. Close your eyes with me.") { Bubble = false },
                        new Order(40, "Gallery Heart", "Dark"),
                        new TimedTransition(2600, "Dark")
                    ),
                    new State("Dark",
                        // he hardly stirs: it's you who has to go round him
                        new Prioritize(new StayCloseToSpawn(0.3, Gi(3)), new Follow(0.2, CrucibleSight, 4)),
                        new InkBlots(3600),
                        new Shoot(0, 3, 120, fixedAngle: 0, rotateAngle: 14, projectileIndex: 1, coolDown: 480),
                        new Shoot(CrucibleSight, 3, 13, projectileIndex: 0, predictive: 0.4, coolDown: 1900),
                        new Shoot(0, 8, 45, fixedAngle: 0, rotateAngle: 22, projectileIndex: 4, coolDown: 4200, coolDownOffset: 2000)
                    )
                ),
                UpperLoot("Mana", 0.18,
                    new ItemLoot("Nocthul's Brush", 0.005), // the white bag: a Ninja's (Player.CruciblePowers.cs)
                    new ItemLoot("Lil' Nocthul Generator", 0.01)) // 1 in 200: Loots.PetDropRate halves every pet
            )
            // his lashes, a ring of colour turning, a blot on the enemy; in Negative two arms of colour
            .Init("Lil' Nocthul", ChampionPet(62,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Speedy, 2500, 9000),
                    new PetShoot(10, 3, 5, 0, 0, 1000),
                    new PetShoot(10, 10, 36, 0, 1, 2400, rotateAngle: 13),
                    new PetNova(1600, 1900, 3500, 10, 2.5, null, 0, InkGlow),
                },
                new PetShoot(10, 2, 180, 0, 2, 260, rotateAngle: -14)))

            // ================================================================================
            // VIII. The Wyrmcoil: Ouroveth, the Sky-Eater
            // A serpent longer than the floor is wide (behaviors/Wyrmcoil.cs): his head is what can be
            // hurt, shots pass his scales. He bites slices out of the floor, and each one swells a
            // length of him: burst it and the slice comes back, and it costs him.
            // - 100% to 60%: Sky-Eater: he weaves over the floor, sky fangs from his jaws, plumes and
            //   wind-scales rippling off his flanks, skymites; a slice marked and bitten every 9 s,
            //   never more than three gone, never two side by side.
            // - 60%: Constrict: he coils round the climbers and closes, his head out of reach but every
            //   length of him open. Three burst and the coil breaks, his guard down for 6 s; if it
            //   closes on them, a crushing blow.
            // - 60% to 25%: Swallowed: down his throat, to his heart. Acid rises in tides with a way
            //   through each; every beat a ring of blood, quicker as he weakens. Three arteries feed
            //   it: burst them all and it stops for 7 s.
            // - 25% to 12%: Thrash: spat out. He dives across what's left of the floor along lanes he
            //   marks; every third his head is stuck in the stone for 4.5 s, his guard down.
            // - 12%: Ouroboros: his tail in his jaws, round the floor and closing, every length of him
            //   open again, each one burst costing him.
            .Init("Wyrmcoil Heart",
                new State(
                    new State("Idle"),
                    new State("Fight",
                        // (his body flies out over the sky: nothing sets it back on the floor)
                        new ArenaForm(moveFoes: false),
                        new WyrmFloor(),
                        new State("Sky"),
                        new State("Coiled"),
                        new State("Throat"),
                        new State("Thrash"),
                        new State("Ring")
                    )
                )
            )
            .Init(Serpent.Coil, new State(new State("Follow")))
            .Init(Serpent.Tail, new State(new State("Follow")))
            .Init(Arteries.Id, new State(new State("Pump")))
            .Init("Skymite", Rusher(1.6))
            .Init(Serpent.Champion,
                new State(
                    new BossStats(435000, 76, 1.0, 0.35),
                    new CrucibleCaches(),
                    new SkySerpent(),
                    new State("Arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Wyrmcoil Heart", "Sky"),
                        new Flash(WyrmGlow, 0.3, 6),
                        new Taunt(true, "I ate the sun over nine kingdoms. You are not even salt.") { Bubble = false },
                        new TimedTransition(3000, "Sky Rise")
                    ),
                    new State("Sky Rise",
                        new CrucibleCue(76, shake: true),
                        new Taunt(true, "This floor first. Then the rest of you.") { Bubble = false },
                        new TimedTransition(100, "Sky")
                    ),
                    new State("Sky",
                        new HpLessTransition(0.60, "Coil Rise"),
                        new Flies(() => new Weave(6.2, 4, 13)),
                        new Devours(9000, 4500),
                        FangKit(1.0),
                        new FlankRipple(2700, 1, 3),
                        new FlankRipple(4300, 2, 5)
                    ),
                    new State("Coil Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(77, shake: true),
                        new Flash(BloodGlow, 0.2, 8),
                        new Taunt(true, "Come closer. All of you. Closer.") { Bubble = false },
                        new Order(40, "Wyrmcoil Heart", "Coiled"),
                        new TimedTransition(100, "Coil")
                    ),
                    new State("Coil",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Constricts(12500),
                        new FlankRipple(2900, 2, 4, inward: true),
                        new WyrmTransition("Coil Broken", s => Constricts.Outcome(s, 3) == 1),
                        new WyrmTransition("Coil Shut", s => Constricts.Outcome(s, 3) == 2)
                    ),
                    new State("Coil Broken",
                        new CrucibleCue(81, shake: true),
                        new Flies(() => new Lie(60)),
                        new ConditionEffectBehavior(ConditionEffectIndex.ArmorBroken),
                        new Flash(WyrmGlow, 0.25, 24),
                        new Taunt(true, "MY BACK! You bite! You BITE me!") { Bubble = false },
                        new TimedTransition(6000, "Swallow")
                    ),
                    new State("Coil Shut",
                        new Taunt(true, "There. Now you are the right size.") { Bubble = false },
                        new TimedTransition(1200, "Swallow")
                    ),
                    // down he comes with his jaws open: the client shuts them over everything, and
                    // behind them it all changes
                    new State("Swallow",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(78),
                        new Flies(() => new GoTo(0, 0, 26, 9)),
                        new TimedTransition(950, "Swallowed Rise")
                    ),
                    new State("Swallowed Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new WyrmDo(s => s.Swallow()),
                        new SetAltTexture(1),
                        new Order(40, "Wyrmcoil Heart", "Throat"),
                        new Taunt(true, "Shhh. It will not take long. A hundred years, perhaps.") { Bubble = false },
                        new TimedTransition(3400, "Swallowed")
                    ),
                    new State("Swallowed",
                        new HpLessTransition(0.25, "Spit"),
                        new HeartBeat(2700, 1750, 0.60, 0.25),
                        new Arteries(G(6.4), 12000),
                        Rushers("Skymite", 1.2)
                    ),
                    new State("Spit",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(79, shake: true),
                        new Taunt(true, "OUT! Out, out, you sour little THORNS!") { Bubble = false },
                        new TimedTransition(700, "Thrash Rise")
                    ),
                    new State("Thrash Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Wyrmcoil Heart", "Thrash"),
                        new SetAltTexture(0),
                        new WyrmDo(s => s.Grow(0, -28, System.Math.PI / 2)),
                        new Flies(() => new Weave(10, 13, 19)),
                        new TimedTransition(2600, "Thrash")
                    ),
                    new State("Thrash",
                        new HpLessTransition(0.12, "Ring Rise"),
                        new Flies(() => new Weave(10, 13, 19)),
                        new WyrmDives(3, 400),
                        new FlankRipple(3600, 2, 6),
                        new Shoot(CrucibleSight, 3, 12, projectileIndex: 0, predictive: 0.4, coolDown: 2100)
                    ),
                    new State("Ring Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(80, shake: true),
                        new Flash(WyrmGlow, 0.15, 14),
                        new Taunt(true, "Then I will eat what is LEFT. Even if it is me.") { Bubble = false },
                        new Order(40, "Wyrmcoil Heart", "Ring"),
                        new WyrmDo(s => s.Stretch(40)),
                        new Flies(() => new Round(14.5, 14.5, 1, 11, true)),
                        new TimedTransition(2600, "Ring")
                    ),
                    new State("Ring",
                        new Flies(() => new Round(14.5, 10.5, 45, 7.5, true)),
                        new Ouroboros(),
                        new FlankRipple(2400, 1, 3, inward: true),
                        new Shoot(CrucibleSight, 3, 13, projectileIndex: 0, predictive: 0.3, coolDown: 1700),
                        new Shoot(CrucibleSight, 1, projectileIndex: 3, predictive: 0.4, coolDown: 5600, coolDownOffset: 2500)
                    )
                ),
                UpperLoot("Life", 0.19,
                    new ItemLoot("Ouroveth's Fang", 0.005), // the white bag: a Summoner's (Player.CruciblePowers.cs)
                    new ItemLoot("Lil' Ouroveth Generator", 0.01)) // 1 in 200: Loots.PetDropRate halves every pet
            )
            // his fangs, a ring of wind-scales turning, a star spat on the enemy; proud, two arms of
            // plumes; and a little of what he ate, for you
            .Init("Lil' Ouroveth", ChampionPet(64,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Healing, 2000, 8000),
                    new PetShoot(10, 3, 5, 0, 0, 1000),
                    new PetShoot(10, 10, 36, 0, 1, 2400, rotateAngle: 13),
                    new PetNova(1650, 1950, 3500, 10, 2.5, null, 0, Serpent.Gold),
                },
                new PetShoot(10, 2, 180, 0, 2, 260, rotateAngle: 13)))
            // Ouroveth's Fang's (Player.CruciblePowers.cs): its head hunts, the rest follows it
            .Init(core.objects.Player.WyrmlingHead, new State(
                new State("attack",
                    new AllyCharge(1.3, 11, 2),
                    new AllyShoot(11, 3, shootAngle: 9, projectileIndex: 0, coolDown: 900),
                    new NoEntityWithinAllyTransition(11, false, "follow")),
                new State("follow", new AllyFollow(1.3, 12, 2), new EntityWithinAllyTransition(11, "attack"))))
            .Init(core.objects.Player.WyrmlingCoil, new State(new WormSegment(0.62f)))
            .Init(core.objects.Player.WyrmlingTail, new State(new WormSegment(0.62f)))
            // ================================================================================
            // IX. The Gilded Table: Mirabel, the Last Wager
            // She deals three cards onto the felt, each a gain for the climbers and a price
            // (behaviors/Wager.cs, `Card`). They choose by standing on one, and it is the fight until
            // the next. Settling a deal costs her a little; leave it, and the house chooses for them.
            // - 100% to 65%: Opening Bets: a deal every 13 s; razor cards in fans, turning rings of
            //   chips, hearts that sway and spades straight after one of them, a die that lands and
            //   bursts into twice what it shows.
            // - 65%: The Wheel: she can't be touched while it turns. The floor is a roulette wheel: a
            //   ball runs round it, slows and drops; in its pocket they win, anywhere else burns.
            //   Three wins break the house, her guard down for 6 s; six balls end it whatever came.
            // - 65% to 12%: High Stakes: the last two cards both hold, and she cheats: one card is
            //   marked, and turns over just before the deal closes. Stay on it and her bluff is
            //   called: it costs her three times as much and her guard, but its price has to be paid.
            // - 12%: All In: on her last chip, every card taken this fight again, 6 s each, over two
            //   arms of coins.
            .Init("Table Heart",
                new State(
                    new State("Idle"),
                    new State("Fight",
                        new ArenaForm(),
                        new TableFloor(),
                        new State("Bets"),
                        new State("Wheel"),
                        new State("Stakes"),
                        new State("AllIn")
                    )
                )
            )
            .Init(House.Dealt, new State(new State("Lie")))
            .Init(House.Knave, Rusher(1.35))
            .Init(House.Champion,
                new State(
                    new BossStats(470000, 78, 1.0, 0.35),
                    new CrucibleCaches(),
                    new CardsInPlay(),
                    new State("Arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Table Heart", "Bets"),
                        new Flash(HouseGlow, 0.3, 6),
                        new Taunt(true, "Sit, sit! Nobody climbs past my table without a hand.") { Bubble = false },
                        new TimedTransition(3000, "Bets Rise")
                    ),
                    new State("Bets Rise",
                        new CrucibleCue(83, shake: true),
                        new Taunt(true, "Three cards. Stand on the one you want. I only cheat when I'm losing.") { Bubble = false },
                        new TimedTransition(100, "Bets")
                    ),
                    new State("Bets",
                        new HpLessTransition(0.65, "Wheel Rise"),
                        Dealing(0.55),
                        new TheDeal(13000, 1500),
                        new DealerShots(DealerShots.Game.Bets)
                    ),
                    new State("Wheel Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new FoldsHand(),
                        new CrucibleCue(84, shake: true),
                        new ReturnToSpawn(1.6),
                        new Flash(CardGlow, 0.2, 10),
                        new Taunt(true, "Enough small talk. Round and round she goes!") { Bubble = false },
                        new Order(40, "Table Heart", "Wheel"),
                        new TimedTransition(4200, "Wheel")
                    ),
                    new State("Wheel",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new Roulette(),
                        new DealerShots(DealerShots.Game.Wheel),
                        new WheelTransition("House Broken", won: true),
                        new WheelTransition("House Wins", won: false)
                    ),
                    new State("House Broken",
                        new CrucibleCue(88, shake: true),
                        new PaysTheWheel(6000),
                        new Flash(HouseGlow, 0.25, 24),
                        new Taunt(true, "Three in a ROW? Who oiled my wheel?!") { Bubble = false },
                        new TimedTransition(6000, "Stakes Rise")
                    ),
                    new State("House Wins",
                        new PaysTheWheel(2000),
                        new Taunt(true, "The house thanks you for your custom.") { Bubble = false },
                        new TimedTransition(1500, "Stakes Rise")
                    ),
                    new State("Stakes Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(85, shake: true),
                        new Flash(CardGlow, 0.2, 8),
                        RiseBurst(16, 1),
                        new Taunt(true, "Double the cards. And yes, darling, NOW I'm cheating.") { Bubble = false },
                        new Order(40, "Table Heart", "Stakes"),
                        new TimedTransition(3200, "Stakes")
                    ),
                    new State("Stakes",
                        new HpLessTransition(0.12, "AllIn Rise"),
                        Dealing(0.7),
                        new TheDeal(12500, 1200, most: 2, cheats: true),
                        new DealerShots(DealerShots.Game.Stakes)
                    ),
                    new State("AllIn Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new FoldsHand(),
                        new CrucibleCue(86, shake: true),
                        new SetAltTexture(1),
                        new ReturnToSpawn(1.6),
                        new Flash(HouseGlow, 0.15, 14),
                        RiseBurst(20, 5),
                        new Taunt(true, "One chip left? Then ALL IN! Every card, every coin, every LAST THING I OWN!") { Bubble = false },
                        new Order(40, "Table Heart", "AllIn"),
                        new TimedTransition(3400, "AllIn")
                    ),
                    new State("AllIn",
                        new PlaysItAll(6000),
                        new DealerShots(DealerShots.Game.AllIn)
                    )
                ),
                UpperLoot("Mana", 0.20,
                    new ItemLoot("Mirabel's Marked Deck", 0.005), // the white bag: a Trickster's (Player.CruciblePowers.cs)
                    new ItemLoot("Lil' Mirabel Generator", 0.01)) // 1 in 200: Loots.PetDropRate halves every pet
            )
            // razor cards, a ring of chips turning, a jackpot; all in, two arms of coins; and a
            // little of her luck for you
            .Init("Lil' Mirabel", ChampionPet(66,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Damaging, 2000, 9000),
                    new PetShoot(10, 3, 5, 0, 0, 1000),
                    new PetShoot(10, 10, 36, 0, 1, 2400, rotateAngle: 13),
                    new PetNova(1700, 2000, 3500, 10, 2.5, null, 0, HouseGlow),
                },
                new PetShoot(10, 2, 180, 0, 2, 260, rotateAngle: 13)))

            // ================================================================================
            // X. The Summit: Caedryn, the First Climber
            // The first to climb the tower, and still at the top of it. He knows your craft: every so
            // often he calls one by name, one of the party's more often than not, its emblem over his
            // head, and fights with it (behaviors/Summit.cs FirstClimber): a warrior's charge, an
            // archer's lanes, a mage's bursts, a rogue out of the smoke, a priest's prayer to shake
            // him out of. Every blow of it is marked. If it hits nobody (fewer than half of a group) he
            // is off balance: it costs him, and his guard is down for 2.6 s.
            // - 100% to 75%: The Duel: that, and dashes from spot to spot with a volley from each.
            // - 75% to 48%: Five Relics: the champions of the first five floors stand at the edge in turn
            //   and what they left behind is turned on the climbers: a turret to break (it hurts him),
            //   waves with a way through, shells that leave their melt, two clock hands, an aria to be
            //   sat out in the light. His crafts come twice as long.
            // - 48% to 25%: The Tower Remembers: the four above them, 13 s each and round again: bolts to
            //   be brought back to him, ink to stand in before it bursts, slices bitten out of the
            //   floor, a card to choose.
            // - 25% to 12%: The Last Ascent: the summit falls, and there's one more stair, winding in to
            //   the crown. It's only there a little way ahead and falls away behind; half of it is
            //   missing here and there; he fires back down it. Each light on it that's reached
            //   costs him.
            // - then: The Crown: crowned, on the last of the tower, his crafts three in a row.
            .Init("Summit Heart",
                new State(
                    new State("Idle"),
                    new State("Fight",
                        new ArenaForm(damage: 90),
                        new SummitFloor(),
                        new State("Duel"),
                        new State("Relics"),
                        new State("Tower"),
                        new State("Stair"),
                        new State("Crown")
                    )
                )
            )
            .Init(Summit.Emblem, new State(new State("Lie")))
            .Init(Summit.Ghost, new State(new State("Lie")))
            .Init(Summit.Lamp, new State(new State("Lie")))
            .Init(Summit.Turret,
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.StunImmune),
                    new Shoot(CrucibleSight, 3, 14, projectileIndex: 0, predictive: 0.3, coolDown: 1500, coolDownOffset: 1200),
                    new Shoot(0, 8, 45, fixedAngle: 0, rotateAngle: 17, projectileIndex: 0, coolDown: 2600, coolDownOffset: 2000)
                )
            )
            .Init(Summit.Champion,
                new State(
                    new BossStats(560000, 80, 1.0, 0.35),
                    new CrucibleCaches(),
                    new State("Arrive",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Order(40, "Summit Heart", "Duel"),
                        new Flash(DawnGlow, 0.3, 6),
                        new Taunt(true, "So. Somebody finally made it. I'd begun to think I was the only one stubborn enough.") { Bubble = false },
                        new TimedTransition(3400, "Duel Rise")
                    ),
                    new State("Duel Rise",
                        new CrucibleCue(89, shake: true),
                        new Taunt(true, "I climbed this alone, with every weapon there is. Show me yours, and I'll show you mine.") { Bubble = false },
                        new TimedTransition(100, "Duel")
                    ),
                    new State("Duel",
                        new HpLessTransition(0.75, "Relics Rise"),
                        new FirstClimber(6800, 2600)
                    ),
                    new State("Relics Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(90, shake: true),
                        new ReturnToSpawn(1.6),
                        new Flash(EchoGlow, 0.2, 10),
                        RiseBurst(18, 5),
                        new Taunt(true, "You kept something from each of them, didn't you? So did I.") { Bubble = false },
                        new Order(40, "Summit Heart", "Relics"),
                        new TimedTransition(4200, "Relics")
                    ),
                    new State("Relics",
                        new HpLessTransition(0.48, "Tower Rise"),
                        new FirstClimber(9000, 6200, level: 1, reach: 10),
                        new FiveRelics(9800, 400)
                    ),
                    new State("Tower Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(91, shake: true),
                        new ReturnToSpawn(1.6),
                        new Flash(EchoGlow, 0.15, 14),
                        RiseBurst(20, 6),
                        new Taunt(true, "The tower never forgets a climber. Or a keeper. LOOK at them!") { Bubble = false },
                        new Order(40, "Summit Heart", "Tower"),
                        new TimedTransition(4200, "Tower")
                    ),
                    new State("Tower",
                        new HpLessTransition(0.25, "Stair Rise"),
                        new CardsInPlay(),
                        new State("Storm",
                            new FoldsHand(),
                            new Remembers(6, "Tavrex could never tell which of us the lightning liked more."),
                            new BaitedBolts(1, 3000, damage: 300, firstMs: 1000, grounded: true),
                            new FirstClimber(0, 0, pace: 1.3, reach: 5),
                            new TimedTransition(13000, "Ink")
                        ),
                        new State("Ink",
                            new Remembers(7, "Nocthul painted me once. Stand in it, quick, before it dries!"),
                            new InkRemembered(5400),
                            new FirstClimber(0, 0, pace: 1.1),
                            new TimedTransition(13000, "Teeth")
                        ),
                        new State("Teeth",
                            new Remembers(8, "Mind the edges. Ouroveth isn't as dead as you'd like."),
                            new BiteRemembered(3600),
                            new FirstClimber(20000, 5200, level: 1, reach: 6),
                            new TimedTransition(13000, "Table")
                        ),
                        new State("Table",
                            new Remembers(9, "Mirabel took my boots off me. Pick a card. Pick well."),
                            new TheDeal(20000, 700),
                            new FirstClimber(0, 0, pace: 1.2),
                            new TimedTransition(14500, "Storm")
                        )
                    ),
                    new State("Stair Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new FoldsHand(),
                        new CrucibleCue(92, shake: true),
                        new ReturnToSpawn(1.6),
                        new Flash(DawnGlow, 0.15, 14),
                        new Taunt(true, "Hah! Then there's one more stair. There's ALWAYS one more stair. RUN!") { Bubble = false },
                        new TimedTransition(1800, "Stair")
                    ),
                    new State("Stair",
                        new Order(40, "Summit Heart", "Stair"),
                        new HpLessTransition(0.12, "Crown Rise"),
                        new LastAscent(),
                        new ClimbedTransition("Crown Rise")
                    ),
                    new State("Crown Rise",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new CrucibleCue(93, shake: true),
                        new SetAltTexture(1),
                        new Order(40, "Summit Heart", "Crown"),
                        new ReturnToSpawn(2.4),
                        new Flash(DawnGlow, 0.12, 20),
                        RiseBurst(24, 5),
                        new Taunt(true, "THIS is why I climbed. LOOK at it! One last time, then: EVERYTHING I know!") { Bubble = false },
                        new TimedTransition(4400, "Crown")
                    ),
                    new State("Crown",
                        new ReturnToSpawn(0.4),
                        new FirstClimber(3400, 900, chain: 3, pace: 0.8, reach: 7),
                        new Shoot(0, 2, 180, fixedAngle: 0, rotateAngle: 11, projectileIndex: 5, coolDown: 340, coolDownOffset: 600)
                    )
                ),
                UpperLoot("Life", 0.21,
                    new ItemLoot("The First Climber's Band", 0.005), // the white bag: a ring for anyone (Player.CruciblePowers.cs)
                    new ItemLoot("Lil' Caedryn Generator", 0.01)) // 1 in 200: Loots.PetDropRate halves every pet
            )
            // cuts of the dawn, pairs of arrows, a ring of sparks; crowned, the sun lance; and quick
            // feet for you
            .Init("Lil' Caedryn", ChampionPet(68,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Speedy, 2000, 9000),
                    new PetShoot(10, 3, 9, 0, 0, 1000),
                    new PetShoot(10, 2, 8, 0, 1, 1700),
                    new PetShoot(10, 10, 36, 0, 2, 2400, rotateAngle: 13),
                },
                new PetShoot(10, 1, 0, 0, 3, 750)));

        // ---- what the upper floors share ----

        // an upper champion's bag: one Life or Mana (`potion`) for certain, not both as below, the
        // stat potions, and shards at `shard`, a little likelier each floor
        private static MobDrops UpperLoot(string potion, double shard, params MobDrops[] own)
        {
            var drops = new System.Collections.Generic.List<MobDrops>
            {
                new ItemLoot("Potion of " + potion, 1),
                new ItemLoot("Greater Potion of Life", 0.5),
                new ItemLoot("Greater Potion of Mana", 0.5),
                new ItemLoot("Potion of Attack", 1),
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("Potion of Speed", 1),
                new ItemLoot("Potion of Dexterity", 1),
                new ItemLoot("Potion of Vitality", 1),
                new ItemLoot("Potion of Wisdom", 1),
                new ItemLoot("Potion of Oryx", 0.25),
                new ItemLoot("Potion of Power", 0.05),
                new ItemLoot("Ascended Weapon Shard", shard),
                new ItemLoot("Ascended Ability Shard", shard),
                new ItemLoot("Ascended Armor Shard", shard),
                new ItemLoot("Ascended Accessory Shard", shard),
            };
            drops.AddRange(own);
            return new Threshold(0.01, drops.ToArray());
        }

        // ---- Mirabel ----

        // how she goes about her table: round the middle of it, never far
        private static IStateChildren Dealing(double speed) => new Prioritize(new StayCloseToSpawn(speed + 0.4, 5), new Wander(speed));

        // ---- Nocthul ----

        // ink lashes in threes, a ring of pure colour turning, a fan of palette knives, his inklings
        private static IStateChildren InkKit(double pace) => new State(
            new Shoot(CrucibleSight, 3, 12, projectileIndex: 0, predictive: 0.45, coolDown: (int)(1450 * pace)),
            new Shoot(0, 10, 36, fixedAngle: 0, rotateAngle: 13, projectileIndex: 1, coolDown: (int)(3100 * pace), coolDownOffset: 1200),
            new Shoot(CrucibleSight, 5, 11, projectileIndex: 2, predictive: 0.2, coolDown: (int)(2900 * pace), coolDownOffset: 2000),
            Rushers("Inkling", pace)
        );

        // unveiled: he stands where the light caught him, and only splinters fall off his frame
        private static State NocthulBare(string name, string then) => new State(name,
            new Flash(LightGlow, 0.25, 30),
            new Taunt(0.6, "Not yet! It isn't DRY!", "Don't look at me!", "Too bright. Too BRIGHT!") { Bubble = false },
            new Shoot(0, 6, 60, fixedAngle: 0, rotateAngle: 17, projectileIndex: 5, coolDown: 1600, coolDownOffset: 800),
            new UnveiledTransition(then, bare: false)
        );

        // ---- Ouroveth ----

        // sky fangs in threes, a star he swallowed now and then, his mites
        private static IStateChildren FangKit(double pace) => new State(
            new Shoot(CrucibleSight, 3, 12, projectileIndex: 0, predictive: 0.45, coolDown: (int)(1500 * pace)),
            new Shoot(CrucibleSight, 1, projectileIndex: 3, predictive: 0.4, coolDown: (int)(6200 * pace), coolDownOffset: 3000),
            Rushers("Skymite", pace)
        );

        // ---- Tavrex ----

        // storm lances in threes, a ring of static turning, a spray of sparks, his hawks
        private static IStateChildren StormKit(double pace) => new State(
            new Shoot(CrucibleSight, 3, 13, projectileIndex: 0, predictive: 0.5, coolDown: (int)(1350 * pace)),
            new Shoot(0, 12, 30, fixedAngle: 0, rotateAngle: 11, projectileIndex: 1, coolDown: (int)(3000 * pace), coolDownOffset: 1100),
            new Shoot(CrucibleSight, 7, 8, projectileIndex: 2, predictive: 0.2, coolDown: (int)(2600 * pace), coolDownOffset: 1900),
            Rushers("Thunderhawk", pace)
        );

        // five beats of the drums, each a ring of eight broad crescents stepping round by a third of a
        // gap, so the way through is found once and kept; the javelin on the last
        private static State Drumroll(string then, string name = "Drumroll")
        {
            var beats = new System.Collections.Generic.List<IStateChildren>
            {
                new ReturnToSpawn(1.0),
                new Flash(StormGlow, 0.2, 6),
                new Taunt(0.5, "Hear the drums!", "One. Two. Three. Four...", "Keep time, climber!") { Bubble = false },
            };
            for (var i = 0; i < 5; i++)
                beats.Add(new Shoot(0, 8, 45, fixedAngle: i * 15, projectileIndex: 4, coolDown: 90000000, coolDownOffset: 1200 + i * 520));
            beats.Add(new Shoot(CrucibleSight, 1, projectileIndex: 3, predictive: 0.4, coolDown: 90000000, coolDownOffset: 1200 + 5 * 520 + 300));
            beats.Add(new TimedTransition(5200, then));
            return new State(name, beats.ToArray());
        }
    }
}
