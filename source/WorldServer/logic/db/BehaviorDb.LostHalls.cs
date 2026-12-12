using Shared.resources;
using System.Net.Http.Headers;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{ 
    partial class BehaviorDb
    {
        private _ LostHalls = () => LostHallsBehaviours(Behav(), false);
        private _ ElderLostHalls = () => LostHallsBehaviours(Behav(), true);

        // The Marble Colossus, and the Elder Marble Colossus of the Elder Lost Halls, which has a
        // phase of its own late in its second life: the Reckoning.
        private static Ctor LostHallsBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            // Spawned by the Colossus room's controller once its Marble Defenders have fallen
            // (BehaviorDb.LostHallsRooms.cs), where it leaves the tear into the Void when it dies.
            .Init(E("LH Marble Colossus"),
                new State(
                    // 3 tiles west: the room's controller opens the tear into the Void (and with a
                    // vial its portal) where the Colossus was raised, which is where it falls
                    new DropPortalOnDeath("Realm Portal", 100, 0, XAdjustment: -3),
                    // the regular Colossus leads on to the Elder Lost Halls half the time
                    new DropPortalOnDeath("Elder Lost Halls Portal", elder ? 0 : 0.5, xAdjustment: 3, timeout: 120),
                    // the Elder version gains less health per extra player: its base is far higher
                    new ScaleHP2(elder ? 15 : 20),
                    // the room is round, 31 tiles across and centred on where it rises: it can't
                    // follow anyone out through the doors, however it moves
                    new StayInRoom(12),
                    // its rocks, pillars, cores and lasers go with it however it dies: "P-D" clears
                    // them, but a Colossus killed outright in another phase (the Reckoning, 13
                    // seconds open to damage) left its cores and rocks circling over its loot
                    new DestroyOnDeath(N("LH Colossus Rock")),
                    new DestroyOnDeath(N("LH Colossus Pillar")),
                    new DestroyOnDeath(N("LH Marble Core")),
                    new DestroyOnDeath(N("LH Marble Colossus Laser")),
                    new State("A-P",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new SetAltTexture(1),
                        new Spawn(N("LH Marble Colossus Anchor"), 1, 1, 2000000000),
                        new PlayerWithinTransition(12, "I")
                        ),
                    new State("I",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new Timed(4000, new SetAltTexture(2)),
                        new Timed(6000, new SetAltTexture(3)),
                        new Timed(8000, new SetAltTexture(4)),
                        new Timed(10000, new SetAltTexture(0), new Flash(0xffffff, 0.6, 17)),
                        new TimedTransition(8000, "P-1")
                        ),
                    new State("P-1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("Look upon my mighty bulwark."),
                        new TossObject(N("LH Colossus Pillar Summoner"), 10, 45, 2000000000, 200, true),
                        new TossObject(N("LH Colossus Pillar Summoner"), 10, 135, 2000000000, 200, true),
                        new TossObject(N("LH Colossus Pillar Summoner"), 10, 225, 2000000000, 200, true),
                        new TossObject(N("LH Colossus Pillar Summoner"), 10, 315, 2000000000, 200, true),
                        new Shoot(10, 12, 30, 0, 15, defaultAngle: 0, coolDownOffset: 800, coolDown: Cd(3200)),
                        new TimedTransition(1000, "P-1-01")
                        ),
                    new State("P-1-01",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 12, 30, 0, fixedAngle: 15, coolDownOffset: 1400, coolDown: Cd(3200)),
                        new Shoot(10, 12, 30, 0, fixedAngle: 0, coolDownOffset: 3000, coolDown: Cd(3200)),
                        new HpLessTransition(0.95, "P-2")
                        ),
                    new State("P-2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Taunt("You doubt my strength? FATUUS! I will destroy you!"),
                        new Follow(0.8, 15, 2),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 1200, coolDown: Cd(3000)),
                        new Shoot(10, 5, 3, 1, coolDownOffset: 1200, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 90, coolDownOffset: 1200, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 180, coolDownOffset: 1200, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 270, coolDownOffset: 1200, coolDown: Cd(1600)),
                        new TimedTransition(2000, "P-2-01")
                        ),
                    new State("P-2-01",
                        new Follow(0.8, 15, 2),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 1800, coolDown: Cd(3000)),
                        new Shoot(10, 5, 3, 1, coolDownOffset: 400, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 90, coolDownOffset: 400, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 180, coolDownOffset: 400, coolDown: Cd(1600)),
                        new Shoot(10, 5, 3, 1, angleOffset: 270, coolDownOffset: 400, coolDown: Cd(1600)),
                        new HpLessTransition(0.85, "PR-3")
                        ),
                    new State("PR-3",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, false),
                        new ReturnToSpawn(0.8, 0),
                        new TimedTransition(2000, "P-3")
                        ),
                    new State("P-3",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, false),
                        new Taunt("I cast you off!"),
                        new Spawn(N("LH Colossus Rock 1"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 2"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 3"), 1, 1, 5000),
                        new Shoot(10, 12, 7, 1, fixedAngle: 0, coolDown: 5600),
                        new Shoot(10, 12, 7, 1, fixedAngle: 90, coolDownOffset: 1400, coolDown: 5600),
                        new Shoot(10, 12, 7, 1, fixedAngle: 180, coolDownOffset: 2600, coolDown: 5600),
                        new Shoot(10, 12, 7, 1, fixedAngle: 270, coolDownOffset: 4000, coolDown: 5600),
                        new HpLessTransition(0.80, "P-4")
                        ),
                    new State("P-4",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("Your fervent attacks are no match for my strength! BEGONE!"),
                        new Spawn(N("LH Marble Colossus Laser A"), 1, coolDown: 2000),
                        new Order(5, N("LH Marble Colossus Laser A"), "1"),
                        new Shoot(10, 3, 30, 5, coolDownOffset: 1400, coolDown: Cd(2800)),
                        new Shoot(10, 16, 22.5, 4, -10, coolDownOffset: 1400, coolDown: Cd(2400)),
                        new TimedTransition(2000, "P-4-01")
                        ),
                    new State("P-4-01",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 3, 30, 5, coolDownOffset: 2200, coolDown: Cd(2800)),
                        new Shoot(10, 16, 22.5, 4, -10, coolDownOffset: 1800, coolDown: Cd(2400)),
                        new HpLessTransition(0.75, "P-5")
                        ),
                    new State("P-5",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Order(15, N("LH Marble Colossus Laser A"), "L-S"),
                        new Taunt("INSOLENTIA! Darkness will consume you"),
                        new Orbit(2, 4, 10, N("LH Marble Colossus Anchor"), 0.5),
                        new Timed(1400, new Grenade(5, 120, 10, coolDown: 2000)),
                        new Shoot(10, 1, 6, coolDownOffset: 1200, coolDown: Cd(2000)),
                        new Shoot(10, 2, 180, 7, coolDownOffset: 1200, coolDown: Cd(400)),
                        new TimedTransition(2000, "P-5-01")
                        ),
                    new State("P-5-01",
                        new Orbit(2, 4, 10, N("LH Marble Colossus Anchor"), 0.5),
                        new Grenade(5, 120, 10, coolDown: 2000),
                        new Shoot(10, 1, 6, coolDownOffset: 1200, coolDown: Cd(2000)),
                        new Shoot(10, 2, 180, 7, coolDown: Cd(400)),
                        new HpLessTransition(0.70, "PR-6")
                        ),
                    new State("PR-6",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new Taunt("Brace for your demise!"),
                        new ReturnToSpawn(0.6, 0.1),
                        new TimedTransition(2000, "P-6")
                        ),
                    new State("P-6",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 600),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Spawn(N("LH Colossus Rock 4"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 5"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 6"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 7"), 1, 1, 5000),
                        new Shoot(10, 4, 90, 8, rotateAngle: 9, defaultAngle: 0, coolDown: Cd(400)),
                        new TimedTransition(2000, "P-6-01")
                        ),
                    new State("P-6-01",
                        new Shoot(10, 4, 90, 8, rotateAngle: 9, defaultAngle: 0, coolDown: Cd(400)),
                        new HpLessTransition(0.60, "P-7")
                        ),
                    new State("P-7",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new Taunt("Futility!"),
                        new Flash(0x0000ff, 0.3, 6000),
                        new Spawn(N("LH Marble Core 1"), 1, 1, 4000),
                        new Spawn(N("LH Colossus Rock 8"), 1, 1, 4000),
                        new Spawn(N("LH Colossus Rock 9"), 1, 1, 4000),
                        new Shoot(10, 36, 10, 10, 0, coolDownOffset: 1800, coolDown: Cd(2000)),
                        new Shoot(10, 36, 10, 9, 5, coolDownOffset: 1800, coolDown: Cd(2600)),
                        new TimedTransition(2000, "P-7-01")
                        ),
                    new State("P-7-01",
                        new Shoot(10, 36, 10, 10, 0, coolDownOffset: 1800, coolDown: Cd(2000)),
                        new Shoot(10, 36, 10, 9, 5, coolDownOffset: 1800, coolDown: Cd(2600)),
                        new EntityNotExistsTransition(N("LH Marble Core 1"), 20, "P-8")
                        ),
                        new State("P-8",
                            new Follow(0.4, 15, 2),
                            new Spawn(N("LH Colossus Rock 10"), 1, 1, 4000),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                            new Taunt("Call of voice, for naught. Plea of mercy, for naught. None may enter this chamber and live!"),
                            new Shoot(10, 16, 22.5, 11, defaultAngle: 0, coolDownOffset: 1200, coolDown: Cd(4000)),
                            new TimedTransition(2000, "P-8-01")
                            ),
                        new State("P-8-01",
                            new Follow(0.4, 15, 2),
                            new Shoot(10, 16, 22.5, 11, defaultAngle: 0, coolDownOffset: 1200, coolDown: Cd(4000)),
                            new HpLessTransition(0.55, "P-8-1")
                            ),
                        new State("P-8-1",
                            new Follow(0.4, 15, 2),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                            new Taunt("SANGUIS! OSSE! CARO! Feel it rend from your body!"),
                            new Order(3, N("LH Colossus Rock 10"), "R-TR-2"),
                            new Shoot(10, 4, projectileIndex: 6, coolDownOffset: 1200, coolDown: Cd(1600)),
                            new Shoot(10, 16, 22.5, 11, coolDownOffset: 1200, coolDown: Cd(4000)),
                            new TimedTransition(2000, "P-8-1-01")
                            ),
                        new State("P-8-1-01",
                            new Follow(0.4, 15, 2),
                            new Shoot(10, 4, projectileIndex: 6, coolDownOffset: 1200, coolDown: Cd(1600)),
                            new Shoot(10, 16, 22.5, 11, coolDownOffset: 1200, coolDown: Cd(4000)),
                            new HpLessTransition(0.50, "P-8-2")
                            ),
                        new State("P-8-2",
                            new Follow(0.4, 15, 2),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                            new Taunt("PESTIS! The darkness consumes!"),
                            new Shoot(10, 3, 30, 12, coolDownOffset: 1200, coolDown: Cd(2000)),
                            new Shoot(10, 4, projectileIndex: 6, coolDownOffset: 2000, coolDown: Cd(1600)),
                            new Shoot(10, 16, 22.5, 11, coolDownOffset: 1200, coolDown: Cd(4000)),
                            new HpLessTransition(0.45, "PR-9")
                            ),
                    new State("PR-9",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt("Enough! Pillars, serve your purpose!"),
                        new ReturnToSpawn(0.6, 0),
                        new Order(15, N("LH Colossus Pillar"), "PL-S"),
                        new Order(15, N("LH Colossus Pillar Summoner"), "S-P-2-A"),
                        new TimedTransition(2000, "P-9")
                        ),
                    new State("P-9",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Orbit(0.6, 8, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Spawn(N("LH Colossus Rock 11"), 1, 1, 2000000000),
                        new Duration(new Shoot(10, 2, 16, 13, coolDownOffset: 3000, coolDown: Cd(1200)), 5400),
                        new Duration(new Shoot(10, 3, 16, 13, coolDownOffset: 4200, coolDown: Cd(1200)), 6600),
                        new Shoot(10, 4, 16, 13, coolDownOffset: 6600, coolDown: Cd(1200)),
                        new Shoot(10, 5, 16, 13, coolDownOffset: 7800, coolDown: Cd(1200)),
                        new HpLessTransition(0.40, "PR-10")
                        ),
                        new State("PR-10",
                            new Flash(0x0000ff, 0.3, 6000),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                            new Taunt("Perish, blights upon this realm!"),
                            new Order(15, N("LH Colossus Rock 11"), "R-TR-4"),
                            new Spawn(N("LH Marble Core 2"), 1, 1, 2000000000),
                            new Spawn(N("LH Marble Core 3"), 1, 1, 2000000000),
                            new Spawn(N("LH Colossus Rock 12"), 1, 1, 2000000000),
                            new ReturnToSpawn(0.6, 0),
                            new TimedTransition(2000, "P-10")
                            ),
                        new State("P-10",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                            new Shoot(10, 3, 27, 13, coolDown: Cd(2800)),
                            new Shoot(10, 36, 10, 10, 0, coolDownOffset: 400, coolDown: Cd(1600)),
                            new EntitiesNotExistsTransition(30, "P-11", N("LH Marble Core 2"), N("LH Marble Core 3"))
                            ),
                    new State("P-11",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("You have seen your last glimpse of sunlight!"),
                        new Order(15, N("LH Colossus Rock 11"), "R-TR-4"),
                        new Order(15, N("LH Colossus Rock 12"), "R-TR-4"),
                        new Shoot(10, 3, 120, 3, 0, rotateAngle: 3, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedTransition(2000, "P-11-01")
                        ),
                    new State("P-11-01",
                        new Shoot(10, 3, 120, 3, 0, rotateAngle: 3, coolDownOffset: 200, coolDown: Cd(200)),
                        new HpLessTransition(0.35, "PR-12")
                        ),
                        new State("PR-12",
                            new Flash(0x0000ff, 0.3, 6000),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                            new Taunt("PATI! The prohibited arts allow untold power!"),
                            new Spawn(N("LH Marble Core 4"), 1, 0, 2000000000),
                            new Spawn(N("LH Marble Core 5"), 1, 0, 2000000000),
                            new TimedTransition(2000, "P-12")
                            ),
                        new State("P-12",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new Timed(3600, new Charge(4, 12, 4800)),
                            new Shoot(10, 16, 22.5, 20, 0, coolDownOffset: 1600, coolDown: Cd(4800)),
                            new Shoot(10, 16, 22.5, 20, 10, coolDownOffset: 2000, coolDown: Cd(4800)),
                            new Shoot(10, 16, 22.5, 20, 0, coolDownOffset: 2400, coolDown: Cd(4800)),
                            new Shoot(10, 3, 27, 13, predictive: 0.1, coolDownOffset: 2600, coolDown: Cd(4800)),
                            new Shoot(10, 3, 27, 13, predictive: 0.1, coolDownOffset: 3800, coolDown: Cd(4800)),
                            new Shoot(10, 3, 27, 13, predictive: 0.1, coolDownOffset: 4800, coolDown: Cd(4800)),
                            new EntityNotExistsTransition(N("LH Marble Core 5"), 20, "PR-13")
                            ),
                    new State("PR-13",
                        new Taunt("It is my duty to protect these catacombs! You dare threaten my purpose?"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new ReturnToSpawn(0.6, 0),
                        new TimedTransition(2000, "P-13")
                        ),
                    new State("P-13",
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 4, projectileIndex: 6, coolDown: Cd(5000)),
                        new Shoot(10, 9, 40, 15, rotateAngle: 20, defaultAngle: 180, coolDown: Cd(3200)),
                        new Shoot(10, 9, 40, 15, rotateAngle: 20, defaultAngle: 175, coolDownOffset: 800, coolDown: Cd(3200)),
                        new Shoot(10, 9, 40, 15, rotateAngle: 20, defaultAngle: 185, coolDownOffset: 800, coolDown: Cd(3200)),
                        new Shoot(10, 18, 20, 15, rotateAngle: 20, defaultAngle: 180, coolDownOffset: 1600, coolDown: Cd(3200)),
                        new Shoot(10, 9, 40, 15, rotateAngle: 20, defaultAngle: 355, coolDownOffset: 2400, coolDown: Cd(3200)),
                        new Shoot(10, 9, 40, 15, rotateAngle: 20, defaultAngle: 5, coolDownOffset: 2400, coolDown: Cd(3200)),
                        new HpLessTransition(0.25, "P-14")
                        ),
                    new State("P-14",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("Magia saps from my body… My immense physical strength STILL REMAINS!"),
                        new Spawn(N("LH Colossus Rock 1"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 2"), 1, 1, 5000),
                        new Spawn(N("LH Colossus Rock 3"), 1, 1, 5000),
                        new Shoot(10, 3, 27, 13, coolDown: Cd(5000)),
                        new TimedTransition(2000, "P-14-01")
                        ),
                    new State("P-14-01",
                        new Shoot(10, 3, 27, 13, coolDown: Cd(5000)),
                        new HpLessTransition(0.20, "P-15")
                        ),
                    new State("P-15",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("Fear the halls!"),
                        new Spawn(N("LH Colossus Rock 4"), 2, 1, 5000),
                        new Spawn(N("LH Colossus Rock 5"), 2, 1, 5000),
                        new Spawn(N("LH Colossus Rock 6"), 2, 1, 5000),
                        new Spawn(N("LH Colossus Rock 7"), 2, 1, 5000),
                        new Shoot(10, 3, 27, 13, coolDownOffset: 800, coolDown: Cd(5000)),
                        new Shoot(10, 36, 10, 9, 0, coolDownOffset: 800, coolDown: 5600),
                        new TimedTransition(2000, "P-15-01")
                        ),
                    new State("P-15-01",
                        new Shoot(10, 3, 27, 13, coolDownOffset: 800, coolDown: Cd(5000)),
                        new Shoot(10, 36, 10, 9, 0, coolDownOffset: 800, coolDown: 5600),
                        new HpLessTransition(0.20, "P-16")
                        ),
                    new State("P-16",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("I… I am… Dying…"),
                        new Spawn(N("LH Colossus Rock 8"), 2, 1, 5000),
                        new Spawn(N("LH Colossus Rock 9"), 2, 1, 5000),
                        new Spawn(N("LH Colossus Rock 13"), 1, 0, 2000000000),
                        new Shoot(10, 3, 27, 13, coolDownOffset: 800, coolDown: Cd(5000)),
                        new Shoot(10, 36, 10, 9, 0, coolDownOffset: 800, coolDown: 5600),
                        new HpLessTransition(0.10, "P-17")
                        ),
                    new State("P-17",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Taunt("You… YOU WILL COME WITH ME!"),
                        new Flash(0x0000ff, 0.3, 6000),
                        new Order(5, N("LH Marble Colossus Anchor"), "A-S"),
                        new Spawn(N("LH Marble Core 6"), 1, 0, 2000000000),
                        new Spawn(N("LH Marble Core 7"), 1, 0, 2000000000),
                        new Spawn(N("LH Marble Core 8"), 1, 0, 2000000000),
                        new Spawn(N("LH Colossus Rock 14"), 1, 0, 2000000000),
                        new Spawn(N("LH Marble Colossus Laser B"), 1, 0, 2000000000),
                        new Shoot(10, 3, 27, 13, coolDownOffset: 800, coolDown: Cd(5000)),
                        new Shoot(10, 36, 10, 9, 0, coolDownOffset: 800, coolDown: 5600),
                        new EntitiesNotExistsTransition(20, "P-18", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8"))
                        ),
                    new State("P-18",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new Taunt("No, I cannot…"),
                        new SetAltTexture(4),
                        new Duration(new Shoot(10, 16, 22.5, 20, rotateAngle: 18, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)), 3800),

                        new Timed(3800, new SetAltTexture(3), new Duration(new Shoot(10, 12, 7, 1, rotateAngle: 90, defaultAngle: 0, coolDownOffset: 3800, coolDown: Cd(400)), 3800)),
                        new Timed(7600, new SetAltTexture(2), new Duration(new Shoot(10, 4, 90, 8, rotateAngle: 9, defaultAngle: 0, coolDownOffset: 7600, coolDown: Cd(400)), 3800)),
                        // it draws back part of its strength once (a third of its base health),
                        // rather than all of it
                        new Timed(10600, new SetAltTexture(1), new HealSelf(60000, 50000)),
                        new Timed(15600, new SetAltTexture(2), new Taunt("...!")),
                        new Timed(17200, new SetAltTexture(3)),
                        new Timed(18800, new SetAltTexture(4)),
                        new TimedTransition(22600, "P-19")
                        ),
                    new State("P-19",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new SetAltTexture(0),
                        new Taunt("I CANNOT FAIL MY PURPOSE!"),
                        new Timed(800, new Follow(0.5, 15, 2)),
                        new Order(15, N("LH Colossus Pillar Summoner"), "S-P-3-A"),
                        new Shoot(10, 8, 5, 4, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 4, angleOffset: 90, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 4, angleOffset: 180, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 4, angleOffset: 270, coolDownOffset: 800, coolDown: Cd(1000)),
                        new HpLessTransition(0.80, "C-1")
                        ),
                    new State("C-1",
                        new SetAltTexture(5),
                        new TimedRandomTransition(0, false, "P-20-A", "PR-20-B", "P-20-C")
                        ),
                    new State("P-20-A",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Timed(800, new Follow(0.5, 15, 2)),
                        new Shoot(10, 8, 5, 23, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 90, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 180, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 270, coolDownOffset: 800, coolDown: Cd(1000)),
                        new HpLessTransition(0.60, "C-2"),
                        new TimedRandomTransition(12000, false, "PR-20-B", "P-20-C")
                        ),
                    new State("PR-20-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new ReturnToSpawn(0.6, 0),
                        new TimedTransition(5000, "P-20-B")
                        ),
                    new State("P-20-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 180, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 175, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 185, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 18, 20, 22, rotateAngle: 20, defaultAngle: 180, coolDownOffset: 1600, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 355, coolDownOffset: 2400, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 5, coolDownOffset: 2400, coolDown: 6400),
                        new HpLessTransition(0.60, "C-2"),
                        new TimedRandomTransition(12800, false, "P-20-A", "P-20-C")
                        ),
                    new State("P-20-C",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Duration(new Orbit(0.6, 10, 3, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400),
                        new Timed(1400, new Duration(new Wander(0.5), 1400)),
                        new Timed(2800, new Duration(new Orbit(0.6, 10, 6, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400)),
                        new Timed(4200, new Duration(new Wander(0.5), 1400)),
                        new Timed(5600, new ReturnToSpawn(0.5, 0)),
                        new Shoot(10, 16, 22.5, 21, coolDown: Cd(2000)),
                        new HpLessTransition(0.60, "C-2"),
                        new NotMovingTransition("C-1")
                        ),
                    new State("C-2",
                        new SetAltTexture(6),
                        new Order(3, N("LH Colossus Pillar Summoner"), "S-P-4-A"),
                        new TimedRandomTransition(0, false, "P-21-A", "PR-21-B", "P-21-C")
                        ),
                    new State("P-21-A",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Timed(800, new Follow(0.5, 15, 2)),
                        new Shoot(10, 8, 5, 23, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 90, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 180, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 270, coolDownOffset: 800, coolDown: Cd(1000)),
                        new HpLessTransition(0.40, elder ? "Reckoning" : "C-3"),
                        new TimedRandomTransition(12000, false, "PR-21-B", "P-21-C")
                        ),
                    new State("PR-21-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new ReturnToSpawn(0.6, 0),
                        // timed, as the other phases' returns are: it waited to stand still at its
                        // spawn, which it can fail to reach, invulnerable until then
                        new TimedTransition(5000, "P-21-B")
                        ),
                    new State("P-21-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 180, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 175, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 185, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 18, 20, 22, rotateAngle: 20, defaultAngle: 180, coolDownOffset: 1600, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 355, coolDownOffset: 2400, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 5, coolDownOffset: 2400, coolDown: 6400),
                        new HpLessTransition(0.40, elder ? "Reckoning" : "C-3"),
                        new TimedRandomTransition(12800, false, "P-21-A", "P-21-C")
                        ),
                    new State("P-21-C",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Duration(new Orbit(0.6, 10, 3, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400),
                        new Timed(1400, new Duration(new Wander(0.5), 1400)),
                        new Timed(2800, new Duration(new Orbit(0.6, 10, 6, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400)),
                        new Timed(4200, new Duration(new Wander(0.5), 1400)),
                        new Timed(5600, new ReturnToSpawn(0.5, 0)),
                        new Shoot(10, 16, 22.5, 21, coolDown: Cd(2000)),
                        new HpLessTransition(0.40, elder ? "Reckoning" : "C-3"),
                        new NotMovingTransition("C-2")
                        ),
                    // Elder only, once: it stands at the heart of its hall, wheels of marble turning
                    // one way round it and spikes the other, slow bullets rolling out between them.
                    // Walk with the wheels, between their arms.
                    new State("Reckoning",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2500),
                        new SetAltTexture(7),
                        new ReturnToSpawn(1.2, 0),
                        new Taunt(true, "THESE HALLS WERE BUILT TO OUTLAST YOU. THEY WILL."),
                        new Flash(0xFFD700, 0.4, 8),
                        new Shoot(0, 4, 90, 8, fixedAngle: 0, rotateAngle: 7, coolDownOffset: 2500, coolDown: 200),
                        new Shoot(0, 4, 90, 18, fixedAngle: 45, rotateAngle: -11, coolDownOffset: 2500, coolDown: 500),
                        new Shoot(0, 10, 36, 3, fixedAngle: 0, rotateAngle: 18, coolDownOffset: 4000, coolDown: 3000),
                        // a group that burns it down here goes straight on to its death
                        new HpLessTransition(0.05, "PR-D"),
                        new TimedTransition(13000, "C-3")
                        ),
                    new State("C-3",
                        new SetAltTexture(7),
                        new TimedRandomTransition(0, false, "P-22-A", "PR-22-B", "P-22-C")
                        ),
                    new State("P-22-A",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Timed(800, new Follow(0.5, 15, 2)),
                        new Shoot(10, 8, 5, 23, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 90, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 180, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 270, coolDownOffset: 800, coolDown: Cd(1000)),
                        new HpLessTransition(0.20, "C-4"),
                        new TimedRandomTransition(12000, false, "PR-22-B", "P-22-C")
                        ),
                    new State("PR-22-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new ReturnToSpawn(0.6, 0),
                        new TimedTransition(5000, "P-22-B")
                        ),
                    new State("P-22-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 180, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 175, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 185, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 18, 20, 22, rotateAngle: 20, defaultAngle: 180, coolDownOffset: 1600, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 355, coolDownOffset: 2400, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 5, coolDownOffset: 2400, coolDown: 6400),
                        new HpLessTransition(0.20, "C-4"),
                        new TimedRandomTransition(12800, false, "P-22-A", "P-22-C")
                        ),
                    new State("P-22-C",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Duration(new Orbit(0.6, 10, 3, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400),
                        new Timed(1400, new Duration(new Wander(0.5), 1400)),
                        new Timed(2800, new Duration(new Orbit(0.6, 10, 6, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400)),
                        new Timed(4200, new Duration(new Wander(0.5), 1400)),
                        new Timed(5600, new ReturnToSpawn(0.5, 0)),
                        new Shoot(10, 16, 22.5, 21, coolDown: Cd(2000)),
                        new HpLessTransition(0.20, "C-4"),
                        new TimedTransition(5600, "C-3")
                        ),
                    new State("C-4",
                        new SetAltTexture(8),
                        new TimedRandomTransition(0, false, "P-23-A", "PR-23-B", "P-23-C")
                        ),
                    new State("P-23-A",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Timed(800, new Follow(0.5, 15, 2)),
                        new Shoot(10, 8, 5, 23, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 90, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 180, coolDownOffset: 800, coolDown: Cd(1000)),
                        new Shoot(10, 8, 5, 23, angleOffset: 270, coolDownOffset: 800, coolDown: Cd(1000)),
                        new HpLessTransition(0.05, "PR-D"),
                        new TimedRandomTransition(12000, false, "PR-23-B", "P-23-C")
                        ),
                    new State("PR-23-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new ReturnToSpawn(0.6, 0),
                        new TimedTransition(5000, "P-23-B")
                        ),
                    new State("P-23-B",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1000),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 180, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 175, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 185, coolDownOffset: 800, coolDown: 6400),
                        new Shoot(10, 18, 20, 22, rotateAngle: 20, defaultAngle: 180, coolDownOffset: 1600, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 355, coolDownOffset: 2400, coolDown: 6400),
                        new Shoot(10, 9, 40, 22, rotateAngle: 20, defaultAngle: 5, coolDownOffset: 2400, coolDown: 6400),
                        new HpLessTransition(0.05, "PR-D"),
                        new TimedRandomTransition(12800, false, "P-23-A", "P-23-C")
                        ),
                    new State("P-23-C",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Duration(new Orbit(0.6, 10, 3, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400),
                        new Timed(1400, new Duration(new Wander(0.5), 1400)),
                        new Timed(2800, new Duration(new Orbit(0.6, 10, 6, N("LH Marble Colossus Anchor"), 0.5, 0.5), 1400)),
                        new Timed(4200, new Duration(new Wander(0.5), 1400)),
                        new Timed(5600, new ReturnToSpawn(0.5, 0)),
                        new Shoot(10, 16, 22.5, 21, coolDown: Cd(2000)),
                        new HpLessTransition(0.05, "PR-D"),
                        new NotMovingTransition("C-4")
                        ),
                    new State("PR-D",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new ReturnToSpawn(1.5, 0),
                        // on to its death (it went back to "C-4", invulnerable for good, and never died)
                        new TimedTransition(1000, "P-D")
                        ),
                    new State("P-D",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, true),
                        new Timed(1000, new Taunt("I feel myself... Slipping... Into the void... It is so... Dark...")),
                        new Flash(0x4B0082, 1, 10),
                        new SetAltTexture(8),
                        new Spawn(N("LH Void Rift Spawner"), 1, 1, 2000000000),
                        // its rocks, pillars, cores and lasers go with it: some (Rock 11, the
                        // cores) had nothing ending them and kept circling and shooting spirals
                        new RemoveEntity(40, N("LH Colossus Rock")),
                        new RemoveEntity(40, N("LH Colossus Pillar")),
                        new RemoveEntity(40, N("LH Marble Core")),
                        new RemoveEntity(40, N("LH Marble Colossus Laser")),
                        new Shoot(10, 45, 8, 16, angleOffset: 90, coolDownOffset: 7400, coolDown: Cd(200)),
                        new Shoot(10, 45, 8, 17, angleOffset: 90, coolDownOffset: 7400, coolDown: Cd(200)),
                        new Shoot(10, 30, 12, 18, angleOffset: 90, coolDownOffset: 7400, coolDown: Cd(200)),
                        new Decay(7400)
                        )
                    ),
                    new Threshold(0.01,
                        new ItemLoot("Potion of Life", 1),
                        new ItemLoot("Potion of Mana", 1),
                        new ItemLoot("Potion of Attack", 1),
                        new ItemLoot("Potion of Defense", 1)
                    ),
                    // 3% of the damage: more stat potions and its own items, at Oryx 3's rates
                    new Threshold(0.03,
                        new ItemLoot("Potion of Speed", 0.5),
                        new ItemLoot("Potion of Dexterity", 0.5),
                        new ItemLoot("Potion of Vitality", 0.5),
                        new ItemLoot("Potion of Wisdom", 0.5),
                        new ItemLoot("Ring of Decades", 0.02),
                        new ItemLoot("Magical Lodestone", 0.0075),
                        new ItemLoot("Sword of the Colossus", elder ? 0.008 : 0.004),
                        new ItemLoot("Breastplate of New Life", elder ? 0.008 : 0.004),
                        new ItemLoot("Marble Seal", elder ? 0.008 : 0.004)
                    ),
                    ElderLoot(0.03,
                        new ItemLoot("Lodestone of the Halls", 0.005),
                        new ItemLoot("Potion of Max Defense", 0.025),
                        new ItemLoot("Elder Lost Halls Key", 0.01),
                        new TierLoot(14, ItemType.Weapon, 0.1),
                        new TierLoot(15, ItemType.Armor, 0.05),
                        new TierLoot(7, ItemType.Ability, 0.03),
                        new TierLoot(7, ItemType.Ring, 0.03)
                    ),
                    // 5% of the damage: the gear
                    new Threshold(0.05,
                        new ItemLoot("Angel Generator", 0.01),
                        new TierLoot(13, ItemType.Weapon, 0.12),
                        new TierLoot(14, ItemType.Weapon, 0.04),
                        new TierLoot(13, ItemType.Armor, 0.08),
                        new TierLoot(14, ItemType.Armor, 0.08),
                        new TierLoot(15, ItemType.Armor, 0.015),
                        new TierLoot(6, ItemType.Ability, 0.12),
                        new TierLoot(6, ItemType.Ring, 0.12),
                        new TierLoot(7, ItemType.Ability, 0.006),
                        new TierLoot(7, ItemType.Ring, 0.006)
                    )
            )
            .Init(E("LH Void Rift Spawner"),
                new State(
                    new State("S-R",
                        new Order(15, N("LH Colossus Pillar Summoner"), "S-S"),
                        new TossObject(N("LH Rift 10"), 1, 180, 99999999, 200, true),
                        new TossObject(N("LH Rift 11"), 0, 0, 99999999, 200, true),
                        new TossObject(N("LH Rift 15"), 1, 135, 99999999, 200, true),
                        new TossObject(N("LH Rift 16"), 1, 90, 99999999, 200, true),
                        new TossObject(N("LH Rift 8"), 3, 200, 99999999, 2600, true),
                        new TossObject(N("LH Rift 9"), 2, 208, 99999999, 2600, true),
                        new TossObject(N("LH Rift A"), 1, 226, 99999999, 2600, true),
                        new TossObject(N("LH Rift B"), 1, 180, 99999999, 2600, true),
                        new TossObject(N("LH Rift C"), 1, 270, 99999999, 2600, true),
                        new TossObject(N("LH Rift D"), 1, 314, 99999999, 2600, true),
                        new TossObject(N("LH Rift E"), 3, 180, 99999999, 2600, true),
                        new TossObject(N("LH Rift F"), 2, 180, 99999999, 2600, true),
                        new TossObject(N("LH Rift 13"), 3, 160, 99999999, 2600, true),
                        new TossObject(N("LH Rift 14"), 2, 154, 99999999, 2600, true),
                        new TossObject(N("LH Rift 1B"), 2, 90, 99999999, 2600, true),
                        new TossObject(N("LH Rift 21"), 1, 0, 99999999, 2600, true),
                        new TossObject(N("LH Rift 0"), 4, 216, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1"), 4, 206, 99999999, 5000, true),
                        new TossObject(N("LH Rift 2"), 3, 212, 99999999, 5000, true),
                        new TossObject(N("LH Rift 3"), 3, 226, 99999999, 5000, true),
                        new TossObject(N("LH Rift 4"), 2, 270, 99999999, 5000, true),
                        new TossObject(N("LH Rift 5"), 2, 295, 99999999, 5000, true),
                        new TossObject(N("LH Rift 6"), 2, 315, 99999999, 5000, true),
                        new TossObject(N("LH Rift 7"), 3, 325, 99999999, 5000, true),
                        new TossObject(N("LH Rift 12"), 3, 72, 99999999, 5000, true),
                        new TossObject(N("LH Rift 17"), 1, 46, 99999999, 5000, true),
                        new TossObject(N("LH Rift 18"), 4, 154, 99999999, 5000, true),
                        new TossObject(N("LH Rift 19"), 3, 146, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1A"), 2, 134, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1C"), 2, 66, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1D"), 2, 45, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1E"), 4, 144, 99999999, 5000, true),
                        new TossObject(N("LH Rift 1F"), 3, 124, 99999999, 5000, true),
                        new TossObject(N("LH Rift 20"), 3, 90, 99999999, 5000, true),
                        new TossObject(N("LH Rift 22"), 3, 56, 99999999, 5000, true),
                        new TossObject(N("LH Rift 23"), 3, 46, 99999999, 5000, true),
                        new Decay(5000)
                        )
                    )
            )
            .Init(E("LH Colossus Pillar Summoner"),//This object takes orders from the Colossus and spawns One pillar and orders it to have the correct phase (x4)
                new State(
                    new OnParentDeathTransition("S-S"),
                    new State("S-P-1-A",
                        new Spawn(N("LH Colossus Pillar"), 1, 1, 30000),
                        new EntityNotExistsTransition(N("LH Colossus Pillar"), 3, "S-P-1-B")
                        ),
                    new State("S-P-1-B",
                        new Spawn(N("LH Colossus Pillar"), 0, 1, 5000)
                        ),
                    new State("S-P-2-A",
                        new Order(3, N("LH Colossus Pillar"), "PL-TR-B"),
                        new Spawn(N("LH Colossus Pillar"), 1, 1, 30000),
                        new EntityNotExistsTransition(N("LH Colossus Pillar"), 3, "S-P-2-B")
                        ),
                    new State("S-P-2-B",
                        new Spawn(N("LH Colossus Pillar"), 0, 1, 5000)
                        ),
                    new State("S-P-3-A",
                        new Order(3, N("LH Colossus Pillar"), "PL-TR-C"),
                        new EntityNotExistsTransition(N("LH Colossus Pillar"), 3, "S-P-3-B")
                        ),
                    new State("S-P-3-B",
                        new Spawn(N("LH Colossus Pillar"), 0, 1, 5000)
                        ),
                    new State("S-P-4-A",
                        new Order(3, N("LH Colossus Pillar"), "PL-TR-D"),
                        new EntityNotExistsTransition(N("LH Colossus Pillar"), 3, "S-P-4-B")
                        ),
                    new State("S-P-4-B",
                        new Spawn(N("LH Colossus Pillar"), 0, 1, 5000)
                        ),
                    new State("S-S",
                        new Timed(1000, new Order(15, N("LH Colossus Pillar"), targetState: "S-S")),
                        new Decay(1000)
                        )
                    )
            )
            .Init(E("LH Colossus Pillar"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1800),
                    new Decay(25000),
                    new State("PL-TR-A",
                        new TimedRandomTransition(0, false, "PL-0-A", "PL-1-A", "PL-2-A", "PL-3-A", "PL-4-A", "PL-5-A", "PL-6-A", "PL-7-A")
                        ),
                    new State("PL-TR-B",
                        new TimedRandomTransition(0, false, "PL-0-B", "PL-1-B", "PL-2-B", "PL-3-B", "PL-4-B", "PL-5-B", "PL-6-B", "PL-7-B")
                        ),
                    new State("PL-TR-C",
                        new SetAltTexture(8),
                        new TimedRandomTransition(1800, false, "PL-8-A", "PL-8-B", "PL-8-C")
                        ),
                    new State("PL-TR-D",
                        new SetAltTexture(9),
                        new TimedRandomTransition(1800, false, "PL-9-A", "PL-9-B", "PL-9-C")
                        ),
                    new State("PL-0-A",
                        new Shoot(10, 8, 45, 0, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-1-A",
                        new SetAltTexture(1),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-2-A",
                        new SetAltTexture(2),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-3-A",
                        new SetAltTexture(3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-4-A",
                        new SetAltTexture(4),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-5-A",
                        new SetAltTexture(5),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-6-A",
                        new SetAltTexture(6),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-7-A",
                        new SetAltTexture(7),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(2000))
                        ),
                    new State("PL-0-B",
                        new Shoot(10, 8, 45, 0, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-0-C", "PL-0-D")
                        ),
                    new State("PL-1-B",
                        new SetAltTexture(1),
                        new Shoot(10, 8, 45, 1, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-1-C", "PL-1-D")
                        ),
                    new State("PL-2-B",
                        new SetAltTexture(2),
                        new Shoot(10, 8, 45, 2, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-2-C", "PL-2-D")
                        ),
                    new State("PL-3-B",
                        new SetAltTexture(3),
                        new Shoot(10, 8, 45, 3, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-3-C", "PL-3-D")
                        ),
                    new State("PL-4-B",
                        new SetAltTexture(4),
                        new Shoot(10, 8, 45, 4, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-4-C", "PL-4-D")
                        ),
                    new State("PL-5-B",
                        new SetAltTexture(5),
                        new Shoot(10, 8, 45, 5, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-5-C", "PL-5-D")
                        ),
                    new State("PL-6-B",
                        new SetAltTexture(6),
                        new Shoot(10, 8, 45, 6, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-6-C", "PL-6-D")
                        ),
                    new State("PL-7-B",
                        new SetAltTexture(7),
                        new Shoot(10, 8, 45, 7, rotateAngle: 10, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-7-C", "PL-7-D")
                        ),
                    new State("PL-0-C",
                        new Shoot(10, 12, 30, 0, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-0-B", "PL-0-D")
                        ),
                    new State("PL-1-C",
                        new SetAltTexture(1),
                        new Shoot(10, 12, 30, 1, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-1-B", "PL-1-D")
                        ),
                    new State("PL-2-C",
                        new SetAltTexture(2),
                        new Shoot(10, 12, 30, 2, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-2-B", "PL-2-D")
                        ),
                    new State("PL-3-C",
                        new SetAltTexture(3),
                        new Shoot(10, 12, 30, 3, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-3-B", "PL-3-D")
                        ),
                    new State("PL-4-C",
                        new SetAltTexture(4),
                        new Shoot(10, 12, 30, 4, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-4-B", "PL-4-D")
                        ),
                    new State("PL-5-C",
                        new SetAltTexture(5),
                        new Shoot(10, 12, 30, 5, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-5-B", "PL-5-D")
                        ),
                    new State("PL-6-C",
                        new SetAltTexture(6),
                        new Shoot(10, 12, 30, 6, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-6-B", "PL-6-D")
                        ),
                    new State("PL-7-C",
                        new SetAltTexture(7),
                        new Shoot(10, 12, 30, 7, coolDownOffset: 600, coolDown: Cd(2000)),
                        new TimedRandomTransition(12600, false, "PL-7-B", "PL-7-D")
                        ),
                    new State("PL-0-D",
                        new Shoot(10, 2, 180, 0, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-0-B", "PL-0-C")
                        ),
                    new State("PL-1-D",
                        new SetAltTexture(1),
                        new Shoot(10, 2, 180, 1, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-1-B", "PL-1-C")
                        ),
                    new State("PL-2-D",
                        new SetAltTexture(2),
                        new Shoot(10, 2, 180, 2, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-2-B", "PL-2-C")
                        ),
                    new State("PL-3-D",
                        new SetAltTexture(3),
                        new Shoot(10, 2, 180, 3, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-3-B", "PL-3-C")
                        ),
                    new State("PL-4-D",
                        new SetAltTexture(4),
                        new Shoot(10, 2, 180, 4, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-4-B", "PL-4-C")
                        ),
                    new State("PL-5-D",
                        new SetAltTexture(5),
                        new Shoot(10, 2, 180, 5, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-5-B", "PL-5-C")
                        ),
                    new State("PL-6-D",
                        new SetAltTexture(6),
                        new Shoot(10, 2, 180, 6, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-6-B", "PL-6-C")
                        ),
                    new State("PL-7-D",
                        new SetAltTexture(7),
                        new Shoot(10, 2, 180, 7, rotateAngle: 30, defaultAngle: 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new TimedRandomTransition(12600, false, "PL-7-B", "PL-7-C")
                        ),
                    new State(
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 1200),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored, true),
                        new State("PL-8-A",
                            new Shoot(10, 14, 360 / 14, 16, 0, coolDown: Cd(1800)),
                            new TimedRandomTransition(0, false, "PL-8-B", "PL-8-C")
                            ),
                        new State("PL-8-B",
                            new Shoot(10, 6, 60, 18, defaultAngle: 0, coolDown: Cd(1200)),
                            new TimedRandomTransition(0, false, "PL-8-A", "PL-8-C")
                            ),
                        new State("PL-8-C",
                            new Shoot(10, 2, 180, 17, rotateAngle: 15, defaultAngle: 0, coolDown: Cd(200)),
                            new TimedRandomTransition(0, false, "PL-8-A", "PL-8-B")
                            )
                        ),
                    new State(
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new State("PL-9-A",
                            new Shoot(10, 14, 360 / 14, 19, 0, coolDown: Cd(1800)),
                            new TimedRandomTransition(0, false, "PL-9-B", "PL-9-C")
                            ),
                        new State("PL-9-B",
                            new Shoot(10, 6, 60, 20, defaultAngle: 0, coolDown: Cd(1200)),
                            new TimedRandomTransition(0, false, "PL-9-A", "PL-9-C")
                            ),
                        new State("PL-9-C",
                            new Shoot(10, 2, 180, 21, rotateAngle: 15, defaultAngle: 0, coolDown: Cd(200)),
                            new TimedRandomTransition(0, false, "PL-9-A", "PL-9-B")
                            )
                        ),
                new State("PL-S",
                    new Flash(0xffffff, .6, 5),
                    new Decay(3000)
                    )
                )
            )
            .Init(E("LH Colossus Rock 1"),
                new State(
                    new State("R-C",
                        new TimedRandomTransition(200, false, "R-1-M-1", "R-1-M-2")
                        ),
                    new State("R-1-M-1",
                        new Order(3, N("LH Colossus Rock 2"), "R-M-1"),
                        new Order(3, N("LH Colossus Rock 3"), "R-M-1"),
                        new MoveLine(0.6, 0),
                        new TimedTransition(800, "R-C-M-1")
                        ),
                    new State("R-1-M-2",
                        new Order(3, N("LH Colossus Rock 2"), "R-M-2"),
                        new Order(3, N("LH Colossus Rock 3"), "R-M-2"),
                        new MoveLine(0.6, 90),
                        new TimedTransition(800, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.6, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 2"),
                new State(
                    new State("R-W",
                        new Protect(0.6, N("LH Colossus Rock 1"), 3)
                        ),
                    new State("R-M-1",
                        new MoveLine(0.6, 120),
                        new TimedTransition(800, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new MoveLine(0.6, 210),
                        new TimedTransition(800, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.6, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                    )
                )
            )
            .Init(E("LH Colossus Rock 3"),
                new State(
                    new State("R-W",
                        new Protect(0.6, N("LH Colossus Rock 1"), 3)
                        ),
                    new State("R-M-1",
                        new MoveLine(0.6, 240),
                        new TimedTransition(800, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new MoveLine(0.6, 300),
                        new TimedTransition(800, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.6, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.6, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 4"),// only 2 moves to make
                new State(
                    new State("R-C",
                        new TimedRandomTransition(200, false, "R-M-1", "R-M-2")
                        ),
                    new State("R-M-1",
                        new Order(3, N("LH Colossus Rock 5"), "R-M-1"),
                        new Order(3, N("LH Colossus Rock 6"), "R-M-1"),
                        new Order(3, N("LH Colossus Rock 7"), "R-M-1"),
                        new MoveLine(0.4, 0),
                        new TimedTransition(1000, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new Order(3, N("LH Colossus Rock 5"), "R-M-2"),
                        new Order(3, N("LH Colossus Rock 6"), "R-M-2"),
                        new Order(3, N("LH Colossus Rock 7"), "R-M-2"),
                        new MoveLine(0.5, 90),
                        new TimedTransition(1000, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.5, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 5"),
                new State(
                    new State("R-W",
                        new Protect(0.4, N("LH Colossus Rock 1"), 3)
                        ),
                    new State("R-M-1",
                        new MoveLine(0.5, 90),
                        new TimedTransition(1000, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new MoveLine(0.5, 180),
                        new TimedTransition(1000, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.5, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 6"),
                new State(
                    new State("R-W",
                        new Protect(0.5, N("LH Colossus Rock 1"), 3)
                        ),
                    new State("R-M-1",
                        new MoveLine(0.5, 180),
                        new TimedTransition(1000, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new MoveLine(0.5, 270),
                        new TimedTransition(1000, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.5, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 7"),
                new State(
                    new State("R-W",
                        new Protect(0.5, N("LH Colossus Rock 1"), 3)
                        ),
                    new State("R-M-1",
                        new MoveLine(0.5, 270),
                        new TimedTransition(1000, "R-C-M-1")
                        ),
                    new State("R-M-2",
                        new MoveLine(0.5, 360),
                        new TimedTransition(1000, "R-C-M-2")
                        ),
                    new State("R-C-M-1",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-C-M-2",
                        new Charge(0.5, 15, 200),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(5000, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Charge(0.5, 1, 1000),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 8"),
                new State(
                    new State("R-C",
                        new TimedRandomTransition(50, false, "R-8-R", "R-8-L", "R-8-U", "R-8-D")
                        ),
                    new State("R-8-R",
                        new Order(3, N("LH Colossus Rock 9"), "R-9-R"),
                        new Duration(new MoveLine(0.8, 22.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 45), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 67.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 90), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-L",
                        new Order(3, N("LH Colossus Rock 9"), "R-9-L"),
                        new Duration(new MoveLine(0.8, 202.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 225), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 247.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 270), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-U",
                        new Order(3, N("LH Colossus Rock 9"), "R-9-U"),
                        new Duration(new MoveLine(0.8, 292.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 315), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 337.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 360), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-D",
                        new Order(3, N("LH Colossus Rock 9"), "R-9-D"),
                        new Duration(new MoveLine(0.8, 112.5), 200),
                        new Timed(200, new Duration(new MoveLine(135, 135), 200)),
                        new Timed(400, new Duration(new MoveLine(157.5, 157.5), 200)),
                        new Timed(600, new Duration(new MoveLine(170, 180), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 9"),
                new State(
                    new State("R-W",
                        new Protect(0.8, N("LH Colossus Rock 8"), 3)
                        ),
                    new State("R-9-R",
                        new Duration(new MoveLine(0.8, 337.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 315), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 292.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 270), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-L",
                        new Duration(new MoveLine(0.8, 157.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 135), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 112.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 90), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-U",
                        new Duration(new MoveLine(0.8, 247.5), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 225), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 202.5), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 180), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-8-D",
                        new Duration(new MoveLine(0.8, 90), 200),
                        new Timed(200, new Duration(new MoveLine(0.8, 67.5), 200)),
                        new Timed(400, new Duration(new MoveLine(0.8, 45), 200)),
                        new Timed(600, new Duration(new MoveLine(0.8, 22.5), 200)),
                        new Timed(800, new Charge(0.7, 25, 200)),
                        new PlayerWithinTransition(1, "R-B"),
                        new TimedTransition(6200, "R-B")
                        ),
                    new State("R-B",
                        new SetAltTexture(1),
                        new Flash(0xFF0000, 0.2, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 800, coolDown: Cd(400)),
                        new Decay(800)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 10"),
                new State(
                    new State("R-TR",
                        new TimedRandomTransition(0, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-0-A",
                        new SetAltTexture(0),
                        new Shoot(10, 2, 180, 0, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-1-A",
                        new SetAltTexture(1),
                        new Shoot(10, 2, 180, 1, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-2-A",
                        new SetAltTexture(2),
                        new Shoot(10, 2, 180, 2, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-3-A",
                        new SetAltTexture(3),
                        new Shoot(10, 2, 180, 3, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-0-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-4-A",
                        new SetAltTexture(4),
                        new Shoot(10, 2, 180, 4, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-5-A",
                        new SetAltTexture(5),
                        new Shoot(10, 2, 180, 5, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-6-A",
                        new SetAltTexture(6),
                        new Shoot(10, 2, 180, 6, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-7-A")
                        ),
                    new State("R-7-A",
                        new SetAltTexture(7),
                        new Shoot(10, 2, 180, 7, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new TimedRandomTransition(5200, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A")
                        ),
                    new State("R-TR-2",
                        new TimedRandomTransition(0, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-0-B",
                        new SetAltTexture(0),
                        new Shoot(10, 2, 180, 0, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-0"),
                        new TimedRandomTransition(5200, false, "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-1-B",
                        new SetAltTexture(1),
                        new Shoot(10, 2, 180, 1, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-1"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-2-B",
                        new SetAltTexture(2),
                        new Shoot(10, 2, 180, 2, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-2"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-3-B",
                        new SetAltTexture(3),
                        new Shoot(10, 2, 180, 3, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-3"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-0-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-4-B",
                        new SetAltTexture(4),
                        new Shoot(10, 2, 180, 4, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-4"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-5-B",
                        new SetAltTexture(5),
                        new Shoot(10, 2, 180, 5, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-5"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-6-B",
                        new SetAltTexture(6),
                        new Shoot(10, 2, 180, 6, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-6"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-7-B")
                        ),
                    new State("R-7-B",
                        new SetAltTexture(7),
                        new Shoot(10, 2, 180, 7, rotateAngle: 10, defaultAngle: 0, coolDown: Cd(200)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.45, "R-S-7"),
                        new TimedRandomTransition(5200, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B")
                        ),
                    new State("R-S-0",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-1",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-2",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-3",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-4",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-5",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-6",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 400, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-7",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 11"),
                new State(
                    new State("R-TR-3",
                        new TimedRandomTransition(0, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-0-A",
                        new SetAltTexture(0),
                        new Shoot(10, 6, 60, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-1-A",
                        new SetAltTexture(1),
                        new Shoot(10, 6, 60, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-2-A",
                        new SetAltTexture(2),
                        new Shoot(10, 6, 60, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-3-A",
                        new SetAltTexture(3),
                        new Shoot(10, 6, 60, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-4-A",
                        new SetAltTexture(4),
                        new Shoot(10, 6, 60, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-5-A",
                        new SetAltTexture(5),
                        new Shoot(10, 6, 60, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-6-A",
                        new SetAltTexture(6),
                        new Shoot(10, 6, 60, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-7-A")
                        ),
                    new State("R-7-A",
                        new SetAltTexture(7),
                        new Shoot(10, 6, 60, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A")
                        ),
                    new State("R-TR-4",
                        new TimedRandomTransition(0, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-0-B",
                        new SetAltTexture(0),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-1-B",
                        new SetAltTexture(1),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-2-B",
                        new SetAltTexture(2),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-3-B",
                        new SetAltTexture(3),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-4-B",
                        new SetAltTexture(4),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-5-B",
                        new SetAltTexture(5),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-6-B",
                        new SetAltTexture(6),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-7-B")
                        ),
                    new State("R-7-B",
                        new SetAltTexture(7),
                        new Orbit(0.4, 7, 20, N("LH Marble Colossus Anchor")),
                        new Shoot(10, 3, 120, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B")
                        ),
                    new State("R-TR-5",
                        new TimedRandomTransition(5000, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-0-C",
                        new SetAltTexture(0),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 400, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-0"),
                        new TimedRandomTransition(5400, false, "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-1-C",
                        new SetAltTexture(1),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-1"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-2-C",
                        new SetAltTexture(2),
                        new Orbit(0.6, 1, 0, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-2"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-3-C",
                        new SetAltTexture(3),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-3"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-4-C",
                        new SetAltTexture(4),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-4"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-5-C",
                        new SetAltTexture(5),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-5"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-6-C",
                        new SetAltTexture(6),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-6"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C", "R-7-C")
                        ),
                    new State("R-7-C",
                        new SetAltTexture(7),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-7"),
                        new TimedRandomTransition(5400, false, "R-0-C", "R-1-C", "R-2-C", "R-3-C", "R-4-C", "R-5-C", "R-6-C")
                        ),
                    new State("R-S-0",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-1",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-2",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-3",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-4",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-5",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-6",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-7",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 12"),
                new State(
                    new OnParentDeathTransition("R-S-0"),
                    new State("R-TR-4",
                        new TimedRandomTransition(0, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-0-A",
                        new SetAltTexture(0),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-1-A",
                        new SetAltTexture(1),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-2-A",
                        new SetAltTexture(2),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-3-A",
                        new SetAltTexture(3),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-4-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-4-A",
                        new SetAltTexture(4),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-5-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-5-A",
                        new SetAltTexture(5),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-6-A", "R-7-A")
                        ),
                    new State("R-6-A",
                        new SetAltTexture(6),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-7-A")
                        ),
                    new State("R-7-A",
                        new SetAltTexture(7),
                        new Orbit(0.6, 6, 20, N("LH Marble Colossus Anchor"), 0.5, orbitClockwise: true),
                        new Shoot(10, 3, 120, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(200)),
                        new TimedRandomTransition(5400, false, "R-0-A", "R-1-A", "R-2-A", "R-3-A", "R-4-A", "R-5-A", "R-6-A")
                        ),
                    new State("R-TR-5",
                        new TimedRandomTransition(0, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-0-B",
                        new SetAltTexture(0),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-0"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-1-B",
                        new SetAltTexture(1),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-1"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-2-B",
                        new SetAltTexture(2),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-2"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-4-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-3-B",
                        new SetAltTexture(3),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-3"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-4-B",
                        new SetAltTexture(4),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-4"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-5-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-5-B",
                        new SetAltTexture(5),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-5"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-6-B", "R-7-B")
                        ),
                    new State("R-6-B",
                        new SetAltTexture(6),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-6"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-7-B")
                        ),
                    new State("R-7-B",
                        new SetAltTexture(7),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 3, 120, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntityHpLessTransition(20, N("LH Marble Colossus"), 0.35, "R-S-7"),
                        new TimedRandomTransition(5400, false, "R-0-B", "R-1-B", "R-2-B", "R-3-B", "R-4-B", "R-5-B", "R-6-B")
                        ),
                    new State("R-S-0",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-1",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-2",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-3",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-4",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-5",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-6",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-7",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(200)), 
                        new Decay(600)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 13"),
                new State(
                    new OnParentDeathTransition("R-S-0"),
                    new State("R-TR-5",
                        new TimedRandomTransition(0, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-0",
                        new SetAltTexture(0),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-0", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-1", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-1",
                        new SetAltTexture(1),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-1", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-2",
                        new SetAltTexture(2),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-2", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-3",
                        new SetAltTexture(3),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-3", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-4",
                        new SetAltTexture(4),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-4", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-5", "R-6", "R-7")
                        ),
                    new State("R-5",
                        new SetAltTexture(5),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-5", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-6", "R-7")
                        ),
                    new State("R-6",
                        new SetAltTexture(6),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-6", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-7")
                        ),
                    new State("R-7",
                        new SetAltTexture(7),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-7", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-6")
                        ),
                    new State("R-S-0",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-1",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-2",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-3",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-4",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-5",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-6",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-7",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        )
                    )
            )
            .Init(E("LH Colossus Rock 14"),
                new State(
                    new OnParentDeathTransition("R-S-0"),
                    new State("R-TR-5",
                        new TimedRandomTransition(0, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-0",
                        new SetAltTexture(0),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 0, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-0", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-1", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-1",
                        new SetAltTexture(1),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 1, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-1", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-2", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-2",
                        new SetAltTexture(2),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 2, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-2", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-3", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-3",
                        new SetAltTexture(3),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 3, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-3", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-4", "R-5", "R-6", "R-7")
                        ),
                    new State("R-4",
                        new SetAltTexture(4),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 4, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-4", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-5", "R-6", "R-7")
                        ),
                    new State("R-5",
                        new SetAltTexture(5),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 5, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-5", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-6", "R-7")
                        ),
                    new State("R-6",
                        new SetAltTexture(6),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 6, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-6", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-7")
                        ),
                    new State("R-7",
                        new SetAltTexture(7),
                        new Orbit(0.6, 1, 20, N("LH Marble Colossus Anchor"), 0.5),
                        new Shoot(10, 4, 90, 7, rotateAngle: 10, defaultAngle: 0, coolDownOffset: 200, coolDown: Cd(400)),
                        new EntitiesNotExistsTransition(20, "R-S-7", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                        new TimedRandomTransition(5400, false, "R-0", "R-1", "R-2", "R-3", "R-4", "R-5", "R-6")
                        ),
                    new State("R-S-0",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 0, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-1",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 1, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-2",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 2, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-3",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 3, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-4",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 4, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-5",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 5, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-6",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 6, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        ),
                    new State("R-S-7",
                        new Flash(0x000000, 0.20, 3),
                        new Shoot(10, 8, 45, 7, coolDownOffset: 600, coolDown: Cd(200)),
                        new Decay(600)
                        )
                    )
            )
            .Init(E("LH Marble Core 1"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 8, 20, N("LH Marble Colossus Anchor"))
                    )
                )
            )
            .Init(E("LH Marble Core 2"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 8, 20, N("LH Marble Colossus Anchor"), orbitClockwise: true)
                    )
                )
            )
            .Init(E("LH Marble Core 3"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 8, 20, N("LH Marble Colossus Anchor"))
                    )
                )
            )
            .Init(E("LH Marble Core 4"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 8, 20, N("LH Marble Colossus Anchor"), orbitClockwise: true)
                    )
                )
            )
            .Init(E("LH Marble Core 5"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.3, 2, 20, N("LH Marble Colossus"), orbitClockwise: true)
                    )
                )
            )
            .Init(E("LH Marble Core 6"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 11, 20, N("LH Marble Colossus Anchor"), orbitClockwise: true)
                    )
                )
            )
            .Init(E("LH Marble Core 7"),
                new State(
                    new State("active",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                        new Orbit(0.5, 9, 20, N("LH Marble Colossus Anchor"))
                        )
                    )
            )
            .Init(E("LH Marble Core 8"),
            new State(
                new State("active",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable, false, 2000),
                    new Orbit(0.5, 7, 20, N("LH Marble Colossus Anchor"), orbitClockwise: true)
                    )
                )
            )
            .Init(E("LH Marble Colossus Laser A"),
                new State(
                    new State("shoot",
                        new Shoot(10, 6, 60, 0, rotateAngle: 3, fixedAngle: 0, coolDownOffset: 100, coolDown: Cd(100))
                        ),
                    new State("L-S",
                        new Suicide()
                        )
                    )
            )
            .Init(E("LH Marble Colossus Laser B"),
                new State(
                    new EntitiesNotExistsTransition(15, "L-S", N("LH Marble Core 6"), N("LH Marble Core 7"), N("LH Marble Core 8")),
                    new State("C-W",
                        new Shoot(10, 6, 60, 0, rotateAngle: 3, fixedAngle: 60, coolDown: Cd(200)),
                        new TimedTransition(5000, "C-C-W")
                        ),
                    new State("C-C-W",
                        new Shoot(10, 6, 60, 0, rotateAngle: -3, fixedAngle: 60, coolDown: Cd(200)),
                        new TimedTransition(5000, "C-W")
                        ),
                    new State("L-S",
                        new Suicide()
                        )
                    )
            )
            ;
        }
    }
}