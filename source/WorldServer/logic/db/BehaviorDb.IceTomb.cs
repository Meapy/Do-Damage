using System.Collections.Generic;
using System.Linq;
using Shared.crucible;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.behaviors.doomed;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Ice Tomb (tools/build_ice_tomb.py, logic/behaviors/IceTomb.cs and IceCourt.cs): a tomb of
    // the frozen dead, laid out anew every visit. Its rooms change round those who walk them: the
    // sarcophagi crack open as someone comes near, the lake's ice breaks under whoever stands still,
    // a bridge of ice freezes across each chasm. Three seal rooms each hold a Seal of Winter, warded
    // while its keeper lives; each seal broken lights a lantern at the Sealed Door, and with all
    // three the door's wall opens and the Frozen Court assembles out of the dark beyond it.
    //
    // The Court: Kaldrun, the Rime Warden; Ysolde, the Aurora Oracle; Hrimgar, the Frost Reaver.
    // They wake together when the Heart of Winter in the middle is broken, and fight together, as the
    // Tomb of the Ancients' three do. The invisible Court Heart in the middle turns the floor (the
    // Crucible's moving floors, CrucibleFloor), one phase at a time with a calm between, each phase
    // one of the living's own: Kaldrun's Avalanche, Ysolde's Aurora Veil and Blizzard, Hrimgar's Frost
    // Fissures and Hailstorm (a fallen one's phases leave the turn). Each announces itself across
    // everyone's screen (EncounterCue). The Heart also drops the Crucible's caches beside the players
    // (frost, storm, hex and rending: CrucibleCaches), each launching its charge at the nearest of the
    // Court. Each of them has a turn of its own as its health falls (Kaldrun's Glacial Bulwark at
    // 60%, Ysolde's Aurora's Grace at 50%, Hrimgar's Frenzy at 50%); one that falls leaves its shade
    // circling the hall; and the last of them standing, below 15%, makes its last stand, the whole
    // floor turned against the players (Permafrost, Polar Night, the Shattered Lake).
    //
    // The Elder Ice Tomb (tools/build_elder_ice_tomb.py) is the same tomb in older ice, built from this
    // same file with `elder` set: its Elder monsters, twice the health, attacks a third more often. The
    // last of the regular Court to fall opens it half the time. Its Court has four phases the regular
    // one hasn't: at 30% Kaldrun's Avalanche Siege, Ysolde's Stolen Dawn and Hrimgar's Great Hunt, and
    // in place of the last stands the Long Night, the last one's stand and the fallen two's by turns.
    // Each leaves remains, and raised (BossResurrection) fights the same fight in the hall, the Court
    // Heart keeping its place in the middle after they've fallen.
    partial class BehaviorDb
    {
        private const double CourtSight = 28;
        // the caches the Court's hall drops (CrucibleCaches): the tomb's frost, storm, hex and rending
        private static readonly string[] TombCaches = { "Frost Cask", "Stormglass Jar", "Hex Urn", "Rending Crate" };
        // one to a line: the wiki (tools/wiki_data.py) reads them
        private const string Kaldrun = "Kaldrun, the Rime Warden";
        private const string Ysolde = "Ysolde, the Aurora Oracle";
        private const string Hrimgar = "Hrimgar, the Frost Reaver";
        private const uint FrostGlow = 0xFF9FE8FF, AuroraGlow = 0xFF4AE8A4, SteelGlow = 0xFF9AB4D4, VioletGlow = 0xFF9060D8;
        // the Tomb of the Ancients' blue shield, as the Court turns
        private const uint BlueShield = 0xFF4A7CFF;

        // The tomb's treasure, once the old Ice Tomb Chest's: each of the Court drops it at half the
        // chest's chances (the tomb is longer and its three harder than the old chest's were); the
        // Elder Court half as often again.
        private static MobDrops[] IceTombTreasure(bool elder) =>
        [
            new ItemLoot("Ring of the Northern Light", elder ? 0.0075 : 0.005),
            new ItemLoot("Enchanted Ice Shard", elder ? 0.0075 : 0.005),
            new ItemLoot("Frimarra", elder ? 0.0075 : 0.005),
            new ItemLoot("Freezing Quiver", elder ? 0.00375 : 0.0025),
            new ItemLoot("Arctic Bow", elder ? 0.00375 : 0.0025),
            new ItemLoot("Bow of Eternal Frost", elder ? 0.00375 : 0.0025),
            new ItemLoot("Frosty's Walking Stick", elder ? 0.00375 : 0.0025),
            new ItemLoot("Staff of Iceblast", elder ? 0.00375 : 0.0025),
            new ItemLoot("Eternal Snowflake Wand", elder ? 0.00375 : 0.0025),
            new ItemLoot("Frozen Wand", elder ? 0.00375 : 0.0025),
            new ItemLoot("Platinum Sword", elder ? 0.00375 : 0.0025),
            new ItemLoot("Snowblind Wand", elder ? 0.00375 : 0.0025),
            new ItemLoot("Tome of Frigid Protection", elder ? 0.00375 : 0.0025),
            new ItemLoot("Edict of the Frozen Court", elder ? 0.0045 : 0.003),
            new ItemLoot("Rimejaw", elder ? 0.0045 : 0.003),
            new ItemLoot("Ice Crown", elder ? 0.0018 : 0.0012),
            new ItemLoot("Potion of Life", elder ? 0.3 : 0.2),
            new ItemLoot("Potion of Mana", elder ? 0.45 : 0.3),
            new ItemLoot("Potion of Defense", 1),
            new ItemLoot("Potion of Vitality", 0.5),
            new ItemLoot("Potion of Wisdom", 0.5),
            // (the Elder Court's a tier above, as the other Elder dungeons' bosses')
            new TierLoot(elder ? 13 : 12, ItemType.Weapon, 0.12),
            new TierLoot(elder ? 14 : 13, ItemType.Armor, 0.12),
            new TierLoot(6, ItemType.Ability, 0.1),
            new TierLoot(6, ItemType.Ring, 0.08)
        ];

        private static MobDrops KeeperLoot() =>
            new Threshold(.01,
                new ItemLoot("Potion of Defense", 0.5),
                new ItemLoot("Potion of Vitality", 0.5),
                new ItemLoot("Potion of Life", 0.05),
                new TierLoot(11, ItemType.Weapon, 0.15),
                new TierLoot(12, ItemType.Armor, 0.15),
                new TierLoot(5, ItemType.Ring, 0.1)
            );

        private static MobDrops TombMinionLoot() =>
            new Threshold(.1,
                new TierLoot(9, ItemType.Weapon, 0.04),
                new TierLoot(9, ItemType.Armor, 0.04),
                new ItemLoot("Potion of Defense", 0.01),
                new ItemLoot("Potion of Vitality", 0.01)
            );

        private _ FrozenTomb = () => TombPets(FrozenTombBehaviours(Behav(), false));
        private _ ElderFrozenTomb = () => FrozenTombBehaviours(Behav(), true);

        private static Ctor FrozenTombBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            string G(string id) => ElderGround(id, elder);
            string[] Alive(params string[] who) => CourtAlive(elder, who);
            int Cd(int ms) => ElderCooldown(ms, elder);
            IStateChildren Elder(IStateChildren b) => elder ? b : null;
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
                // ================================================================================
                // the tomb's dead
                .Init(E("Frozen Sarcophagus"),
                    new State(
                        new State("Sealed",
                            new PlayerWithinTransition(5, "Crack")
                        ),
                        new State("Crack",
                            new SetAltTexture(1),
                            new Flash(FrostGlow, 0.15, 4),
                            new TimedTransition(900, "Open")
                        ),
                        new State("Open",
                            new SetAltTexture(2),
                            new Spawn(N("Rimebound Mummy"), 1, 1, coolDown: 999999),
                            new TimedTransition(500, "Empty")
                        ),
                        new State("Empty")
                    )
                )
                .Init(E("Rimebound Mummy"),
                    new State(
                        new Prioritize(new Follow(0.45, 9, 2), new Wander(0.2)),
                        new Shoot(9, 3, 14, 0, predictive: 0.3, coolDown: Cd(1400)),
                        new Shoot(3.5, 8, 45, 1, coolDown: Cd(2600))
                    ),
                    TombMinionLoot()
                )
                .Init(E("Frost Wraith"),
                    new State(
                        new Prioritize(new Orbit(0.7, 5, 11, speedVariance: 0.2, radiusVariance: 0.6), new Wander(0.35)),
                        new Shoot(10, 2, 18, 0, predictive: 0.4, coolDown: Cd(1200))
                    ),
                    TombMinionLoot()
                )
                .Init(E("Glacial Scarab"),
                    new State(
                        new State("Scuttle",
                            new Prioritize(new Follow(1.1, 8, 1), new Wander(0.5)),
                            new Shoot(2.2, 2, 30, 0, coolDown: Cd(600)),
                            new TimedTransition(2400, "Pause", true)
                        ),
                        new State("Pause",
                            new Wander(0.2),
                            new TimedTransition(900, "Scuttle")
                        )
                    )
                )
                .Init(E("Frostfang Hound"),
                    new State(
                        new State("Stalk",
                            new Prioritize(new Follow(0.9, 11, 4), new Wander(0.4)),
                            new Shoot(4, 1, projectileIndex: 0, coolDown: Cd(700)),
                            new TimedTransition(2600, "Lunge", true)
                        ),
                        new State("Lunge",
                            new Charge(1.8, 9, 2000),
                            new Shoot(3, 3, 20, 0, coolDown: Cd(500)),
                            new TimedTransition(900, "Stalk")
                        )
                    ),
                    TombMinionLoot()
                )
                .Init(E("Glacier Golem"),
                    new State(
                        new Prioritize(new Follow(0.3, 10, 3), new Wander(0.15)),
                        new Shoot(10, 3, 20, 0, predictive: 0.3, coolDown: Cd(2200)),
                        new Shoot(0, 10, 36, 1, fixedAngle: 0, rotateAngle: 18, coolDown: Cd(3000)),
                        new Grenade(2.5, elder ? 156 : 120, 8, coolDown: Cd(4000), color: FrostGlow)
                    ),
                    TombMinionLoot()
                )
                .Init(E("Icicle Gargoyle"),
                    new State(
                        new State("Watch", new PlayerWithinTransition(10, "Fire")),
                        new State("Fire",
                            new Shoot(12, 1, projectileIndex: 0, predictive: 0.5, coolDown: Cd(1500)),
                            new Shoot(0, 4, 90, 1, fixedAngle: 0, rotateAngle: 15, coolDown: Cd(600)),
                            new TimedTransition(6000, "Rest")
                        ),
                        new State("Rest",
                            new Shoot(12, 1, projectileIndex: 0, predictive: 0.5, coolDown: Cd(1500)),
                            new TimedTransition(2500, "Fire")
                        )
                    ),
                    TombMinionLoot()
                )
                .Init(E("Aurora Wisp"),
                    new State(
                        new Prioritize(new Orbit(0.9, 4, 12, speedVariance: 0.3, radiusVariance: 0.5), new Wander(0.5)),
                        new Shoot(9, 1, projectileIndex: 0, predictive: 0.4, coolDown: Cd(900)),
                        // the aurora mends the tomb's dead round it
                        new HealGroup(6, "Ice Tomb Dead", 3000, elder ? 600 : 300)
                    )
                )
                .Init(E("Frozen Revenant"),
                    new State(
                        new Prioritize(new Follow(0.5, 10, 2), new Wander(0.25)),
                        new Shoot(6, 1, projectileIndex: 0, predictive: 0.3, coolDown: Cd(1100)),
                        new Shoot(9, 5, 14, 1, coolDown: Cd(2400))
                    ),
                    TombMinionLoot()
                )
                // under the ice it can't be hurt; it surfaces through it to fire, then goes under again
                .Init(E("Rime Serpent"),
                    new State(
                        new State("Below",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new SetAltTexture(1),
                            new Prioritize(new StayCloseToSpawn(0.5, 6), new Wander(0.4)),
                            new PlayerWithinTransition(11, "Rise")
                        ),
                        new State("Rise",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new SetAltTexture(1),
                            new Prioritize(new StayCloseToSpawn(0.5, 6), new Follow(0.6, 11, 4)),
                            new TimedTransition(2500, "Surface", true)
                        ),
                        new State("Surface",
                            new SetAltTexture(0),
                            new Flash(FrostGlow, 0.2, 2),
                            new Shoot(12, 3, 16, 0, predictive: 0.4, coolDown: Cd(900)),
                            new Shoot(0, 8, 45, 1, fixedAngle: 22.5, coolDown: Cd(1800)),
                            new TimedTransition(3600, "Below")
                        )
                    ),
                    TombMinionLoot()
                )
                // the lake, the chasms, the door
                .Init(E("Lake Heart"), new State(new ThinIce(G("Lake Ice"), G("Cracking Ice"), G("Frigid Water"))))
                .Init(E("Chasm Heart"), new State(new IceBridge(G("Tomb Abyss"), G("Ice Bridge"), G("Ice Bridge Rim"), "Chasm Mist")))
                .Init(E("Sealed Door"), new State(new SealedDoor()))
                // the Court Gate (SealedDoor): only there to lead the way, never to be broken
                .Init(E("Court Gate"), new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new Flash(FrostGlow, 0.6, 999)
                ))

                // ================================================================================
                // the seals and their keepers
                .Init(E("Seal of the Warden"), Seal(elder, N("Rime Colossus")))
                .Init(E("Seal of the Oracle"), Seal(elder, N("Aurora Matron")))
                .Init(E("Seal of the Reaver"), Seal(elder, N("Frostfang Alpha")))
                // a giant of the glacier, a sarcophagus lid for a shield: boulders and armour-breaking
                // shards; from half its health it slams the floor and turns out a spiral of snowflakes
                .Init(E("Rime Colossus"),
                    new State(
                        new BossStats(elder ? 60000 : 30000, elder ? 50 : 40, 1.0, 0.3),
                        new State("Wait",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(11, "Fight")
                        ),
                        new State("Fight",
                            new Taunt(true, "The Warden's seal holds. I hold it."),
                            new Prioritize(new StayCloseToSpawn(0.35, 7), new Follow(0.35, 14, 3)),
                            new Shoot(14, 3, 16, 0, predictive: 0.3, coolDown: Cd(2000)),
                            new Shoot(0, 12, 30, 1, fixedAngle: 0, rotateAngle: 15, coolDown: Cd(2600)),
                            new HpLessTransition(0.5, "Slam")
                        ),
                        new State("Slam",
                            new Flash(SteelGlow, 0.2, 4),
                            new Prioritize(new StayCloseToSpawn(0.35, 7), new Follow(0.35, 14, 3)),
                            new Shoot(14, 3, 16, 0, predictive: 0.3, coolDown: Cd(1800)),
                            new Shoot(0, 12, 30, 1, fixedAngle: 0, rotateAngle: 15, coolDown: Cd(2600)),
                            new Shoot(0, 3, 120, 2, fixedAngle: 0, rotateAngle: 13, coolDown: Cd(450)),
                            new Grenade(3, elder ? 195 : 150, 10, coolDown: Cd(3200), color: SteelGlow),
                            new HpLessTransition(0.25, "Calving")
                        ),
                        // the glacier breaks round him: armoured, boulders raining, a ring of iron
                        // shards, and two golems of the glacier walking out of the ice
                        new State("Calving",
                            new Taunt(true, "The glacier breaks. Let it bury you!"),
                            new Flash(SteelGlow, 0.2, 8),
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new Spawn(N("Glacier Golem"), 2, 1, coolDown: 999999),
                            new Prioritize(new StayCloseToSpawn(0.5, 7), new Follow(0.45, 14, 2)),
                            new Shoot(14, 5, 12, 0, predictive: 0.3, coolDown: Cd(1700)),
                            new Shoot(0, 3, 120, 2, fixedAngle: 0, rotateAngle: 13, coolDown: Cd(400)),
                            new Shoot(0, 16, 22.5, 1, fixedAngle: 11.25, coolDown: Cd(2600)),
                            new Grenade(3, elder ? 208 : 160, 10, coolDown: Cd(2200), color: SteelGlow),
                            Elder(new HpLessTransition(0.12, "Landslide"))
                        ),
                        // the Elder Colossus's last stand: rooted at his seal, shards turning one way and
                        // slow boulders the other, the vault coming down on whoever stands still
                        Elder(new State("Landslide",
                            new Taunt(true, "Then we go down together, the seal and I!"),
                            new Flash(SteelGlow, 0.2, 10),
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new ReturnToSpawn(1),
                            new Shoot(0, 4, 90, 1, fixedAngle: 0, rotateAngle: 9, coolDown: 500),
                            new Shoot(0, 2, 180, 0, fixedAngle: 45, rotateAngle: -14, coolDown: 900),
                            new Starfall(Starfall.Area.Players, 16, 1.8, 180, 2200, color: SteelGlow)
                        ))
                    ),
                    KeeperLoot()
                )
                // a veiled shade with a lantern of green fire: she circles her seal, weaving ribbons of
                // the aurora, calling wisps; from half her health her violet ribbons quiet you
                .Init(E("Aurora Matron"),
                    new State(
                        new BossStats(elder ? 48000 : 24000, elder ? 30 : 20, 1.0, 0.3),
                        new State("Wait",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(11, "Fight")
                        ),
                        new State("Fight",
                            new Taunt(true, "The Oracle sleeps. Let her dream a while longer."),
                            new Prioritize(new Orbit(0.5, 6, 20, N("Seal of the Oracle"))),
                            new Shoot(14, 3, 14, 0, predictive: 0.3, coolDown: Cd(1500)),
                            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: Cd(2800)),
                            new Spawn(N("Aurora Wisp"), 3, 0, coolDown: Cd(9000)),
                            new HpLessTransition(0.5, "Night")
                        ),
                        new State("Night",
                            new Flash(VioletGlow, 0.2, 4),
                            new Prioritize(new Orbit(0.6, 6, 20, N("Seal of the Oracle"))),
                            new Shoot(14, 3, 14, 0, predictive: 0.3, coolDown: Cd(1400)),
                            new Shoot(0, 4, 90, 1, fixedAngle: 0, rotateAngle: 12, coolDown: Cd(500)),
                            new Spawn(N("Aurora Wisp"), 3, 0, coolDown: Cd(9000)),
                            new HpLessTransition(0.25, "Eclipse")
                        ),
                        // she hides in the dark of her wisps: untouchable while any lives (20 s at most),
                        // a turning cross of violet ribbons the while; then the night deepens
                        new State("Eclipse",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new State("Call",
                                new Taunt(true, "Dark, little lights. Hold back the dawn for me."),
                                new Flash(VioletGlow, 0.3, 6),
                                new Spawn(N("Aurora Wisp"), 4, 1, coolDown: 999999),
                                new TimedTransition(1500, "Veil")
                            ),
                            new State("Veil",
                                new Prioritize(new Orbit(0.7, 4, 20, N("Seal of the Oracle"))),
                                new Shoot(0, 4, 90, 1, fixedAngle: 45, rotateAngle: 9, coolDown: Cd(450)),
                                new Shoot(14, 3, 14, 0, predictive: 0.3, coolDown: Cd(1700)),
                                new EntitiesNotExistsTransition(18, "Deep Night", N("Aurora Wisp")),
                                new TimedTransition(20000, "Deep Night")
                            )
                        ),
                        new State("Deep Night",
                            new Flash(VioletGlow, 0.2, 4),
                            new Prioritize(new Orbit(0.7, 6, 20, N("Seal of the Oracle"))),
                            new Shoot(14, 3, 14, 0, predictive: 0.3, coolDown: Cd(1200)),
                            new Shoot(0, 4, 90, 1, fixedAngle: 0, rotateAngle: 12, coolDown: Cd(420)),
                            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: Cd(2600)),
                            Elder(new HpLessTransition(0.12, "Last Light"))
                        ),
                        // the Elder Matron's last stand: over her seal, two pairs of ribbons waltzing
                        // against each other and a ring of sparks to every third beat
                        Elder(new State("Last Light",
                            new Taunt(true, "One more dance, while there's light to see it by."),
                            new Flash(VioletGlow, 0.2, 10),
                            new ReturnToSpawn(1),
                            new Spawn(N("Aurora Wisp"), 2, 1, coolDown: 999999),
                            new Shoot(0, 2, 180, 0, fixedAngle: 0, rotateAngle: 12, coolDown: 420),
                            new Shoot(0, 2, 180, 1, fixedAngle: 90, rotateAngle: -12, coolDown: 420),
                            new Shoot(0, 12, 30, 2, fixedAngle: 0, rotateAngle: 15, coolDown: 1260)
                        ))
                    ),
                    KeeperLoot()
                )
                // the leader of the pack: it runs you down, bites to bleed, howls up hounds
                .Init(E("Frostfang Alpha"),
                    new State(
                        new BossStats(elder ? 52000 : 26000, elder ? 35 : 25, 1.0, 0.3),
                        new State("Wait",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(11, "Fight")
                        ),
                        new State("Fight",
                            new Taunt(true, "*a howl that shakes the ice from the walls*"),
                            new State("Circle",
                                new Prioritize(new StayCloseToSpawn(0.6, 9), new Orbit(0.8, 5, 14)),
                                new Shoot(12, 3, 14, 1, predictive: 0.4, coolDown: Cd(1300)),
                                new TimedTransition(3500, "Pounce")
                            ),
                            new State("Pounce",
                                new Flash(FrostGlow, 0.15, 3),
                                new Charge(2.4, 12, 3000),
                                new Shoot(3, 4, 18, 0, coolDown: Cd(400)),
                                new TimedTransition(1100, "Howl")
                            ),
                            new State("Howl",
                                new Shoot(0, 12, 30, 2, fixedAngle: 0, coolDown: 9999),
                                new Spawn(N("Frostfang Hound"), 3, 1, coolDown: Cd(9000)),
                                new TimedTransition(900, "Circle")
                            ),
                            new HpLessTransition(0.3, "Blood Moon")
                        ),
                        // the pack's last hunt: a howl that calls them all, then three pounces in a row,
                        // the last bursting into a ring of rime
                        new State("Blood Moon",
                            new Taunt(true, "*the Alpha's eyes burn red under the aurora*"),
                            new Flash(0xFFFF6060, 0.2, 6),
                            new State("Call",
                                new Shoot(0, 16, 22.5, 2, fixedAngle: 0, coolDown: 9999),
                                new Spawn(N("Frostfang Hound"), 4, 1, coolDown: 9999),
                                new TimedTransition(1000, "Chase")
                            ),
                            new State("Chase",
                                new Prioritize(new StayCloseToSpawn(0.9, 10), new Orbit(1.0, 4, 14)),
                                new Shoot(12, 4, 12, 1, predictive: 0.4, coolDown: Cd(1000)),
                                new TimedTransition(2600, "Pounce 1")
                            ),
                            new State("Pounce 1",
                                new Flash(0xFFFF6060, 0.12, 2),
                                new Charge(2.6, 12, 2000),
                                new Shoot(3, 5, 16, 0, coolDown: Cd(300)),
                                new TimedTransition(850, "Pounce 2")
                            ),
                            new State("Pounce 2",
                                new Charge(2.6, 12, 2000),
                                new Shoot(3, 5, 16, 0, coolDown: Cd(300)),
                                new TimedTransition(850, "Pounce 3")
                            ),
                            new State("Pounce 3",
                                new Charge(2.6, 12, 2000),
                                new Shoot(3, 5, 16, 0, coolDown: Cd(300)),
                                new Shoot(0, 12, 30, 1, fixedAngle: 15, coolDown: 9999, coolDownOffset: 600),
                                new TimedTransition(1100, "Call")
                            ),
                            Elder(new HpLessTransition(0.12, "Last Howl"))
                        ),
                        // the Elder Alpha's last stand: it circles wide behind its pack, icicles shaken
                        // down on every player by its howls, then runs one of them down
                        Elder(new State("Last Howl",
                            new Taunt(true, "*a howl, and from every wall of the den the dead answer*"),
                            new Flash(0xFFFF6060, 0.15, 10),
                            new Spawn(N("Frostfang Hound"), 4, 1, coolDown: 9999),
                            new Starfall(Starfall.Area.Players, 16, 1.5, 150, 2400, color: FrostGlow,
                                effect: ConditionEffectIndex.Slowed, effectMs: 1000),
                            new State("Stalk",
                                new Prioritize(new StayCloseToSpawn(1.0, 10), new Orbit(1.1, 6, 16)),
                                new Shoot(14, 5, 14, 1, predictive: 0.4, coolDown: 900),
                                new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: 1800),
                                new TimedTransition(3200, "Run down")
                            ),
                            new State("Run down",
                                new Charge(2.6, 14, 2000),
                                new Shoot(3, 5, 16, 0, coolDown: 300),
                                new TimedTransition(1000, "Stalk")
                            )
                        ))
                    ),
                    KeeperLoot()
                )

                // ================================================================================
                // the Frozen Court
                .Init(E("Heart of Winter"),
                    new State(
                        new State("Wait",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(5000, "Beat")
                        ),
                        new State("Beat",
                            new HpLessTransition(0.8, "1")
                        ),
                        new State("1", new SetAltTexture(1), new HpLessTransition(0.6, "2")),
                        new State("2", new SetAltTexture(2), new HpLessTransition(0.4, "3")),
                        new State("3", new SetAltTexture(3), new HpLessTransition(0.2, "4")),
                        new State("4", new SetAltTexture(4), new HpLessTransition(0.08, "5")),
                        new State("5", new SetAltTexture(5))
                    )
                )
                // the Court's floor, ordered round in turns; its caches; the last stands
                .Init(E("Court Heart"),
                    new State(
                        new State("Wait",
                            new PlayerWithinTransition(17, "Title")
                        ),
                        new State("Title",
                            new EncounterTitle(),
                            new EntityNotExistsTransition(N("Heart of Winter"), 30, "Wake")
                        ),
                        new State("Wake",
                            new EncounterCue(CrucibleCues.CourtWakes, N(Kaldrun), shake: true),
                            new TimedTransition(3500, "Fight")
                        ),
                        new State("Fight",
                            new CrucibleCaches(14000, 17000, TombCaches),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar)),
                            new State("Calm 1", new TimedTransition(Cd(7000), "Avalanche")),
                            new State("Avalanche",
                                new EntitiesNotExistsTransition(40, "Calm 2", Alive(Kaldrun)),
                                new EncounterCue(30, N(Kaldrun), shake: true),
                                new FloorWave("Avalanche", 18, 3.5, 3, 70, everyMs: 4800),
                                new TimedTransition(12000, "Calm 2")
                            ),
                            new State("Calm 2", new TimedTransition(Cd(4500), "Aurora")),
                            new State("Aurora",
                                new EntitiesNotExistsTransition(40, "Calm 3", Alive(Ysolde)),
                                new EncounterCue(32, N(Ysolde)),
                                new SweepingArms("Aurora Light", 3, 3, 18, 2.2, 10.5, warnMs: 2000, warnTile: "Rime Warning"),
                                new TimedTransition(14000, "Calm 3")
                            ),
                            new State("Calm 3", new TimedTransition(Cd(4500), "Fissures")),
                            new State("Fissures",
                                new EntitiesNotExistsTransition(40, "Calm 4", Alive(Hrimgar)),
                                new EncounterCue(34, N(Hrimgar), shake: true),
                                new LavaVeins("Frost Fissure", "Frozen Scar", 3, 13, 18, everyMs: 3800, growMs: 100, warnMs: 900, warnTile: "Rime Warning"),
                                new TimedTransition(12000, "Calm 4")
                            ),
                            new State("Calm 4", new TimedTransition(Cd(4500), "Blizzard")),
                            new State("Blizzard",
                                new EntitiesNotExistsTransition(40, "Calm 5", Alive(Ysolde)),
                                new EncounterCue(33, N(Ysolde)),
                                new TideSweep("Blizzard", 18, 3, 2.5, 2, 4.5, warnMs: 1800, everyMs: 8400, warnTile: "Rime Warning"),
                                new TimedTransition(16000, "Calm 5")
                            ),
                            new State("Calm 5", new TimedTransition(Cd(4500), "Hailstorm")),
                            new State("Hailstorm",
                                new EntitiesNotExistsTransition(40, "Calm 6", Alive(Hrimgar)),
                                new EncounterCue(35, N(Hrimgar)),
                                new Starfall(Starfall.Area.Players, 22, 1.8, elder ? 221 : 170, 1300, perVolley: 2, color: FrostGlow,
                                    effect: ConditionEffectIndex.Slowed, effectMs: 1500, fillMs: 1600),
                                new TimedTransition(12000, "Calm 6")
                            ),
                            new State("Calm 6", new TimedTransition(Cd(4500), "Calving")),
                            // Kaldrun's Calving Glacier: arms of avalanche turning round the hall while
                            // waves of it roll out from the middle; step through a wave's gap, keep ahead
                            // of the arms
                            new State("Calving",
                                new EntitiesNotExistsTransition(40, "Calm 7", Alive(Kaldrun)),
                                new EncounterCue(44, N(Kaldrun), shake: true),
                                new FloorLayers(
                                    new SweepingArms("Avalanche", 4, 4, 18, 2.0, 10, warnMs: 2000, warnTile: "Rime Warning"),
                                    new FloorWave("Avalanche", 18, 3.2, 3, 70, everyMs: 6500)),
                                new TimedTransition(13000, "Calm 7")
                            ),
                            new State("Calm 7", new TimedTransition(Cd(4500), "Frozen Hours")),
                            // Ysolde's Frozen Hours: the hall cut into six hours, the aurora burning in
                            // them by turns
                            new State("Frozen Hours",
                                new EntitiesNotExistsTransition(40, "Calm 8", Alive(Ysolde)),
                                new EncounterCue(45, N(Ysolde)),
                                new SectorChime("Aurora Light", 6, 3, 18, new[] { "101010", "010101", "110110", "011011", "100100" },
                                    warnMs: 1400, litMs: 1300, gapMs: 800, warnTile: "Rime Warning"),
                                new TimedTransition(14000, "Calm 8")
                            ),
                            new State("Calm 8", new TimedTransition(Cd(4500), "Wolf Moon")),
                            // Hrimgar's Wolf Moon: his hounds loosed in the hall, rime cracking out under
                            // whoever they chase
                            new State("Wolf Moon",
                                new EntitiesNotExistsTransition(40, "Calm 9", Alive(Hrimgar)),
                                new EncounterCue(46, N(Hrimgar), shake: true),
                                new Spawn(N("Frostfang Hound"), 3, 1, coolDown: 999999),
                                new LavaVeins("Frost Fissure", "Frozen Scar", 2, 10, 18, everyMs: 4400, growMs: 100, warnMs: 900, warnTile: "Rime Warning"),
                                new TimedTransition(12000, "Calm 9")
                            ),
                            new State("Calm 9", new TimedTransition(Cd(4500), "Avalanche"))
                        ),
                        // the Elder Court's own turns, each called by one of them at 30% of its health:
                        // the hall's floor drops what it was doing for it, then goes back to its rounds
                        // (or to rest, when the one who called was raised after the Court had fallen).
                        // Kaldrun's Avalanche Siege: four pillars, the avalanche closing in on the
                        // middle in rings until they're broken
                        Elder(new State("Siege",
                            new CrucibleCaches(5000, 15000, TombCaches),
                            new SpawnRing(N("Rime Pillar"), 4, 9, 45, aroundSpawn: true),
                            new RemoveEntitiesOnExit(25, N("Rime Pillar")),
                            new ClosingWalls("Avalanche", 17, 3, 1.3, 2, 3.8, everyMs: 7800, warnTile: "Rime Warning"),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar)),
                            new State("Siege rises", new TimedTransition(1500, "Siege holds")),
                            new State("Siege holds",
                                new EntitiesNotExistsTransition(16, "Rounds", N("Rime Pillar")),
                                new TimedTransition(25000, "Rounds")
                            )
                        )),
                        // Ysolde's Stolen Dawn: the hall dark but for three turning wedges of light
                        Elder(new State("Dawn",
                            new CrucibleCaches(7000, 15000, TombCaches),
                            new StolenDawn("Polar Dark", 3, 54, 18, 11, warnMs: 2600, warnTile: "Rime Warning"),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar)),
                            new TimedTransition(18000, "Rounds")
                        )),
                        // Hrimgar's Great Hunt: the ice cracks open behind whoever he has marked
                        Elder(new State("Great Hunt",
                            new CrucibleCaches(7000, 15000, TombCaches),
                            new HuntTrail("Frost Fissure", "Frozen Scar", 18, warnTile: "Rime Warning", Alive(Hrimgar)),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar)),
                            new TimedTransition(16000, "Rounds")
                        )),
                        Elder(new State("Rounds",
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar)),
                            new EntitiesNotExistsTransition(40, "Gone", N(Kaldrun), N(Ysolde), N(Hrimgar)),
                            new TimedTransition(200, "Fight")
                        )),
                        // the last of them, below 15%: the whole floor against the players
                        // (the Elder Court's is the Long Night: the last one standing calls up the last
                        // stands of the two that fell as well, at half their pace, between its own)
                        new State("Permafrost", Kit(
                            new CrucibleCaches(6000, 15000, TombCaches),
                            elder ? null : new ClosingWalls("Permafrost", 17, 3, 1.0, 2, 3.6, everyMs: 9800, warnTile: "Rime Warning"),
                            LongNight(elder, "Permafrost", Ysolde, "Polar Night", Hrimgar, "Shattered Lake"),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar))
                        )),
                        new State("Polar Night", Kit(
                            new CrucibleCaches(6000, 15000, TombCaches),
                            elder ? null : new SectorChime("Polar Dark", 8, 2.5, 18, new[] { "10101010", "01010101", "11001100", "00110011" },
                                warnMs: 1500, litMs: 1500, gapMs: 1100, warnTile: "Rime Warning"),
                            LongNight(elder, "Polar Night", Kaldrun, "Permafrost", Hrimgar, "Shattered Lake"),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar))
                        )),
                        new State("Shattered Lake", Kit(
                            new CrucibleCaches(6000, 15000, TombCaches),
                            elder ? null : new SafeIsland("Frigid Water", "Ice Floe Rim", 18, 5, 8, 0.7, warnMs: 2500, pourMs: 6000, restMs: 4500,
                                warnTile: "Rime Warning"),
                            LongNight(elder, "Shattered Lake", Kaldrun, "Permafrost", Ysolde, "Polar Night"),
                            new EntitiesNotExistsTransition(40, "Silent", Alive(Kaldrun, Ysolde, Hrimgar))
                        )),
                        new State("Silent",
                            new EncounterCue(CrucibleCues.CourtFalls, N(Kaldrun)),
                            new RemoveEntitiesOnExit(40, N("Kaldrun's Shade")),
                            new TimedTransition(1000, "Gone")
                        ),
                        new State("Gone")
                    )
                )

                // The Court fights as the Tomb of the Ancients' three do, harder, on the Crucible's
                // floor: each new turn as its health falls opens with a taunt and 3 s behind a blue
                // shield (CourtTurn: it can't be hurt), its relics come out at 40% and 25% to circle it
                // (two, then one more), and below 6% it rages, red, running you down. Each keeps its
                // own turn among them (Kaldrun's Glacial Bulwark at 60%, Ysolde's Aurora's Grace from
                // 50%, Hrimgar's Frenzy at 50%), and the last of them standing, below 15%, makes its
                // last stand, the whole floor turned against the players, and rages in it below 6%.
                // They circle the Heart as the Tomb's three circle their anchor (at its pace, 3 to 4: an
                // Orbit's speed is its walking speed), Kaldrun 5 tiles out, Hrimgar 6, Ysolde 7 the
                // other way round.
                //
                // Kaldrun, the Rime Warden (Bes): he holds the middle, circling the Heart close. Glacial
                // lances that break armour, rings of iron shards, slowing rime; at 80% the Rime Wall
                // (rings of snowflakes); at 60% the Glacial Bulwark: he walls himself in ice,
                // untouchable, lobbing boulders over it, until the four Rime Pillars round him are
                // broken (or 25 s pass); then snowflake spirals join his kit. Armoured with his relics
                // out. Last of the three, below 15%: Permafrost.
                .Init(E("Kaldrun, the Rime Warden"),
                    new State(
                        new BossStats(elder ? 180000 : 90000, elder ? 65 : 55, 1.0, 0.35),
                        Encased(elder),
                        new State("Fight", Kit(
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            WardenKit(elder),
                            new HpLessTransition(0.8, "Rime Wall")
                        )),
                        CourtTurn("Rime Wall", "Impudence! The Court of Winter does not answer to the warm.", Kit(
                            WardenKit(elder),
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            new Shoot(0, 20, 18, 4, fixedAngle: 0, coolDown: Cd(6000)),
                            new HpLessTransition(0.6, "Bulwark"))),
                        new State("Bulwark",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new State("Return",
                                new EncounterCue(31, shake: true),
                                new Taunt(true, "Behind the glacier, I wait. Break the pillars, if your arms are strong enough."),
                                new ReturnToSpawn(1.4),
                                new TimedTransition(1800, "Raise")
                            ),
                            new State("Raise",
                                new Rampart(N("Court Ice Wall"), 5, (dx, dy) => dx * dx + dy * dy >= 9 && dx * dx + dy * dy <= 18),
                                new SpawnRing(N("Rime Pillar"), 4, 8, 45, aroundSpawn: true),
                                new RemoveEntitiesOnExit(25, N("Rime Pillar")),
                                new Grenade(3, elder ? 221 : 170, 14, coolDown: Cd(1700), color: SteelGlow),
                                new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.5, coolDown: Cd(2400)),
                                new State("Rising", new TimedTransition(800, "Hold")),
                                new State("Hold",
                                    new EntitiesNotExistsTransition(16, "Fight 2", N("Rime Pillar")),
                                    new TimedTransition(25000, "Fight 2")
                                )
                            )
                        ),
                        new State("Fight 2", Kit(
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            WardenKit(elder),
                            WardenSpiral(elder, 650),
                            new HpLessTransition(0.4, "Relics")
                        )),
                        CourtTurn("Relics", "My relics shall hold where the glacier broke!", Kit(
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            WardenKit(elder),
                            WardenSpiral(elder, 650),
                            new Spawn(N("Rime Relic"), 2, 0),
                            elder ? new HpLessTransition(0.3, "Siege") : new HpLessTransition(0.25, "Relics 2"))),
                        // the Elder Warden's Avalanche Siege: walled in again, the avalanche closing on the
                        // hall from its edge, until the four pillars about its middle are broken (or 25 s)
                        Elder(new State("Siege",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new EncounterCue(CrucibleCues.AvalancheSiege, shake: true),
                            new OrderOnce(40, N("Court Heart"), "Siege"),
                            new Taunt(true, "The mountain comes down on this hall. Break my pillars, or lie under it with me."),
                            new Flash(SteelGlow, 0.3, 8),
                            new State("Siege return",
                                new ReturnToSpawn(1.4),
                                new TimedTransition(1800, "Siege stands")
                            ),
                            new State("Siege stands",
                                new Grenade(3, 221, 14, coolDown: 2000, color: SteelGlow),
                                new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.5, coolDown: 2400),
                                new Shoot(0, 3, 120, 4, fixedAngle: 0, rotateAngle: 11, coolDown: 900),
                                new EntitiesNotExistsTransition(40, "Relics 2", N("Rime Pillar")),
                                new TimedTransition(25000, "Relics 2")
                            )
                        )),
                        CourtTurn("Relics 2", "Ice upon ice. You will not reach me.", Kit(
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            WardenKit(elder),
                            WardenSpiral(elder, 600),
                            new Shoot(0, 20, 18, 4, fixedAngle: 9, coolDown: Cd(6000)),
                            new Spawn(N("Rime Relic"), 1, 0),
                            new HpLessTransition(0.15, "Fight 3"))),
                        new State("Fight 3", Kit(
                            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                            new Prioritize(new Orbit(3, 5, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            WardenKit(elder),
                            WardenSpiral(elder, 600),
                            new EntitiesNotExistsTransition(40, "Permafrost", Alive(Ysolde, Hrimgar)),
                            new HpLessTransition(0.06, "Rage")
                        )),
                        new State("Permafrost", Kit(
                            new EncounterCue(elder ? CrucibleCues.LongNight : (byte)38, shake: true),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Permafrost"),
                            new Taunt(true, "Then let the whole Court freeze, and you with it!"),
                            new Prioritize(new Orbit(2, 3, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5)),
                            PermafrostKit(elder),
                            new HpLessTransition(0.06, "Last Rage")
                        )),
                        CourtTurn("Rage", "The end of your path is here, under the ice!", Kit(WardenRage(elder),
                            new EntitiesNotExistsTransition(40, "Last Rage", Alive(Ysolde, Hrimgar)))),
                        CourtTurn("Last Rage", "Freeze! FREEZE, and be still forever!", Kit(WardenRage(elder),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Permafrost"))),
                        new DropPortalOnDeath("Elder Ice Tomb Portal", elder ? 0 : 0.5, xAdjustment: 3, lastOf: new[] { Kaldrun, Ysolde, Hrimgar }),
                        new TransformOnDeath(N("Kaldrun's Shade"))
                    ),
                    new Threshold(.01, IceTombTreasure(elder)),
                    ElderLoot(0.01, new ItemLoot("Potion of Max Life", 0.005)),
                    ElderLoot(0.01, new ItemLoot("Elder Ice Tomb Key", 0.01)),
                    new Threshold(0.01, new ItemLoot("Lil' Kaldrun Generator", elder ? 0.02 : 0.01))
                )
                // Ysolde, the Aurora Oracle (Nut): she circles the Heart the other way, outside the
                // others, weaving ribbons of the aurora (the violet ones quiet you), rings of sparks, slow
                // souls that darken; at 80% her Ribbons (a turning cross of violet ones); at 50% and
                // every 30 s after, Aurora's Grace: 10 s healing each of the Court 1.5% every 2 s,
                // unless she's stunned (a Stormglass Jar). Last below 15%: Polar Night.
                .Init(E("Ysolde, the Aurora Oracle"),
                    new State(
                        new BossStats(elder ? 140000 : 70000, elder ? 30 : 20, 1.0, 0.35),
                        Encased(elder),
                        new State("Fight", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new HpLessTransition(0.8, "Ribbons")
                        )),
                        CourtTurn("Ribbons", "Impudence! Let the lights take your voices.", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new Shoot(0, 4, 90, 1, fixedAngle: 0, rotateAngle: 12, coolDown: Cd(900)),
                            new HpLessTransition(0.5, "Grace"))),
                        new State("Grace",
                            new EncounterCue(36),
                            new Taunt(true, "Rise, my Court. The lights have not gone out yet."),
                            new Flash(AuroraGlow, 0.3, 10),
                            new Prioritize(new Orbit(2, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            new CourtGrace(elder ? 0.01 : 0.015, 2000),
                            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: Cd(2000)),
                            new TimedTransition(10000, "Fight 2")
                        ),
                        new State("Fight 2", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.3, coolDown: Cd(2600)),
                            new HpLessTransition(0.4, "Relics"),
                            GraceCycle(elder, "Fight 2"))),
                        CourtTurn("Relics", "My relics shall make your little lives end the swifter!", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.3, coolDown: Cd(2400)),
                            new Spawn(N("Aurora Relic"), 2, 0),
                            elder ? new HpLessTransition(0.3, "Dawn") : new HpLessTransition(0.25, "Relics 2")),
                            GraceCycle(elder, "Relics")),
                        // the Elder Oracle's Stolen Dawn: at the middle of the dark she turns the last light
                        // about her; whoever keeps inside its wedges is safe from the floor, not from her
                        Elder(new State("Dawn",
                            new EncounterCue(CrucibleCues.StolenDawn),
                            new OrderOnce(40, N("Court Heart"), "Dawn"),
                            new Taunt(true, "I took the dawn from this hall long ago. Here is what is left of it. Stay close."),
                            new Flash(VioletGlow, 0.3, 8),
                            new Prioritize(new Orbit(2.5, 2.5, CourtSight, N("Court Heart"), speedVariance: 0.1, radiusVariance: 0.3, orbitClockwise: true)),
                            new Shoot(CourtSight, 3, 16, 1, predictive: 0.2, coolDown: 1500, coolDownOffset: 2600),
                            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: 2400, coolDownOffset: 3000),
                            new HpLessTransition(0.15, "Relics 2"),
                            new TimedTransition(18000, "Relics 2")
                        )),
                        CourtTurn("Relics 2", "Brighter, little lights. Brighter!", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.3, coolDown: Cd(2400)),
                            new Shoot(0, 4, 90, 1, fixedAngle: 45, rotateAngle: 12, coolDown: Cd(800)),
                            new Spawn(N("Aurora Relic"), 1, 0),
                            new HpLessTransition(0.15, "Fight 3")),
                            GraceCycle(elder, "Relics 2")),
                        new State("Fight 3", Kit(
                            new Prioritize(new Orbit(4, 7, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            OracleKit(elder),
                            new Shoot(0, 4, 90, 1, fixedAngle: 45, rotateAngle: 12, coolDown: Cd(800)),
                            new EntitiesNotExistsTransition(40, "Polar Night", Alive(Kaldrun, Hrimgar)),
                            new HpLessTransition(0.06, "Rage")
                        )),
                        new State("Polar Night", Kit(
                            new EncounterCue(elder ? CrucibleCues.LongNight : (byte)39, shake: true),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Polar Night"),
                            new Taunt(true, "The lights go out. In the dark, there is only the cold."),
                            new Prioritize(new Orbit(2.5, 3, CourtSight, N("Court Heart"), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
                            PolarNightKit(elder),
                            new HpLessTransition(0.06, "Last Rage")
                        )),
                        CourtTurn("Rage", "This cannot be! The dawn shall not come!", Kit(OracleRage(elder),
                            new EntitiesNotExistsTransition(40, "Last Rage", Alive(Kaldrun, Hrimgar)))),
                        CourtTurn("Last Rage", "Then dark, and dark, and only dark!", Kit(OracleRage(elder),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Polar Night"))),
                        new DropPortalOnDeath("Elder Ice Tomb Portal", elder ? 0 : 0.5, xAdjustment: 3, lastOf: new[] { Kaldrun, Ysolde, Hrimgar }),
                        new TransformOnDeath(N("Ysolde's Shade"))
                    ),
                    new Threshold(.01, IceTombTreasure(elder)),
                    ElderLoot(0.01, new ItemLoot("Potion of Max Life", 0.005)),
                    new Threshold(0.01, new ItemLoot("Lil' Ysolde Generator", elder ? 0.02 : 0.01))
                )
                // Hrimgar, the Frost Reaver (Geb): he circles the Heart, axes thrown to bleed you and
                // fangs, then leaps on someone and bursts a ring of hailstones where he lands; at 75%
                // the Pack (his hounds, as Geb's scarabs, and hailstones lobbed over), at 50% his Frenzy
                // (faster, and a spiral of rime through the leaps). Last below 15%: the Shattered Lake.
                .Init(E("Hrimgar, the Frost Reaver"),
                    new State(
                        new BossStats(elder ? 160000 : 80000, elder ? 45 : 35, 1.0, 0.35),
                        Encased(elder),
                        new State("Fight", Kit(
                            new HpLessTransition(0.75, "Pack"),
                            ReaverCycle(elder, "Fight", 1.0))),
                        CourtTurn("Pack", "To me, my hounds! Run them down!", Kit(
                            new Spawn(N("Frostfang Hound"), 3, 0, coolDown: 10000),
                            HailLobs(elder, 1500),
                            new HpLessTransition(0.5, "Frenzy")),
                            ReaverCycle(elder, "Pack", 0.9)),
                        new State("Frenzy", Kit(
                            new EncounterCue(37, shake: true),
                            new Taunt(true, "HA! NOW we fight!"),
                            new Flash(0xFFFF6060, 0.2, 6),
                            new Shoot(0, 2, 180, 3, fixedAngle: 0, rotateAngle: 17, coolDown: Cd(700)),
                            new HpLessTransition(0.4, "Relics"),
                            ReaverCycle(elder, "Frenzy", 0.75))),
                        CourtTurn("Relics", "My relics shall tear you from your flesh!", Kit(
                            new Shoot(0, 2, 180, 3, fixedAngle: 0, rotateAngle: 17, coolDown: Cd(700)),
                            HailLobs(elder, 1500),
                            new Spawn(N("Reaver Relic"), 2, 0),
                            elder ? new HpLessTransition(0.3, "Great Hunt") : new HpLessTransition(0.25, "Relics 2")),
                            ReaverCycle(elder, "Relics", 0.75)),
                        // the Elder Reaver's Great Hunt: he marks someone, then someone again, and runs them
                        // down with his hounds, the ice cracking open where they've been
                        Elder(new State("Great Hunt",
                            new EncounterCue(CrucibleCues.GreatHunt, shake: true),
                            new OrderOnce(40, N("Court Heart"), "Great Hunt"),
                            new Flash(0xFFFF6060, 0.2, 6),
                            new Spawn(N("Frostfang Hound"), 3, 1, coolDown: 999999),
                            new HpLessTransition(0.15, "Relics 2"),
                            new State("Great Hunt scent",
                                new Taunt(true, "The Great Hunt rides! One of you is mine."),
                                new TimedTransition(1500, "Great Hunt first")
                            ),
                            new State("Great Hunt first",
                                new HuntRandomPlayer(CourtSight, "{PLAYER}! RUN! It is no hunt if you stand still."),
                                new Follow(1.25, CourtSight, 1.5),
                                new Shoot(10, 2, 16, 0, predictive: 0.2, coolDown: 1000),
                                new Shoot(4, 5, 16, 1, coolDown: 600),
                                new TimedTransition(7000, "Great Hunt second")
                            ),
                            new State("Great Hunt second",
                                new HuntRandomPlayer(CourtSight, "And you, {PLAYER}. I smell your blood from here."),
                                new Follow(1.25, CourtSight, 1.5),
                                new Shoot(10, 2, 16, 0, predictive: 0.2, coolDown: 1000),
                                new Shoot(4, 5, 16, 1, coolDown: 600),
                                new TimedTransition(7000, "Relics 2")
                            )
                        )),
                        CourtTurn("Relics 2", "More! Bring me MORE!", Kit(
                            new Shoot(0, 2, 180, 3, fixedAngle: 0, rotateAngle: 17, coolDown: Cd(650)),
                            HailLobs(elder, 1300),
                            new Spawn(N("Reaver Relic"), 1, 0),
                            new HpLessTransition(0.15, "Fight 3")),
                            ReaverCycle(elder, "Relics 2", 0.75)),
                        new State("Fight 3", Kit(
                            new Shoot(0, 2, 180, 3, fixedAngle: 0, rotateAngle: 17, coolDown: Cd(650)),
                            new EntitiesNotExistsTransition(40, "Shattered Lake", Alive(Kaldrun, Ysolde)),
                            new HpLessTransition(0.06, "Rage"),
                            ReaverCycle(elder, "Fight 3", 0.75))),
                        new State("Shattered Lake", Kit(
                            new EncounterCue(elder ? CrucibleCues.LongNight : (byte)40, shake: true),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Shattered Lake"),
                            new Taunt(true, "The ice breaks! Swim, little ones!"),
                            new Prioritize(new Follow(1.2, CourtSight, 4)),
                            ShatteredKit(elder),
                            new HpLessTransition(0.06, "Last Rage")
                        )),
                        CourtTurn("Rage", "This cannot be! I am the hunt!", Kit(ReaverRage(elder, "Rage"),
                            new EntitiesNotExistsTransition(40, "Last Rage", Alive(Kaldrun, Ysolde)))),
                        CourtTurn("Last Rage", "Down into the dark water, all of you!", Kit(ReaverRage(elder, "Last Rage"),
                            new SetAltTexture(1),
                            new Order(40, N("Court Heart"), "Shattered Lake"))),
                        new DropPortalOnDeath("Elder Ice Tomb Portal", elder ? 0 : 0.5, xAdjustment: 3, lastOf: new[] { Kaldrun, Ysolde, Hrimgar }),
                        new TransformOnDeath(N("Hrimgar's Shade"))
                    ),
                    new Threshold(.01, IceTombTreasure(elder)),
                    ElderLoot(0.01, new ItemLoot("Potion of Max Life", 0.005)),
                    new Threshold(0.01, new ItemLoot("Lil' Hrimgar Generator", elder ? 0.02 : 0.01))
                )
                // a fallen one's shade: it lingers, circling the hall, a slow ring of frozen souls, until
                // the Court is gone
                .Init(E("Kaldrun's Shade"), Shade(elder, 2600, 0))
                .Init(E("Ysolde's Shade"), Shade(elder, 3000, 15))
                .Init(E("Hrimgar's Shade"), Shade(elder, 2800, 30))
                // Kaldrun's Bulwark: break the four, and his ice falls
                .Init(E("Rime Pillar"),
                    new State(
                        new Flash(SteelGlow, 0.5, 999)
                    )
                )
                // the Court's relics (the Tomb's artifacts): out at 40% and 25%, and in its rage
                .Init(E("Rime Relic"), Relic(elder, Kaldrun, 2400))
                .Init(E("Aurora Relic"), Relic(elder, Ysolde, 2200))
                .Init(E("Reaver Relic"), Relic(elder, Hrimgar, 2000));
        }

        private static Ctor TombPets(Ctor db) => db
            // ================================================================================
            // the Court's pets: each a little copy that fights as its boss does and, every 10 s,
            // takes on its last form for 4 s and throws out its spiral. Their shots and the numbers
            // in their generators are tools/build_ice_tomb.py's PETS: change both together.
            .Init("Lil' Kaldrun", ChampionPet(45,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Armored, 2000, 10000),
                    new PetShoot(10, 1, 0, 0, 0, 1400),
                    new PetShoot(10, 3, 12, 0, 1, 1200),
                    new PetNova(1100, 1500, 4000, 10, 2.5, ConditionEffectIndex.Slowed, 1500, FrostGlow),
                },
                new PetShoot(10, 3, 120, 0, 2, 300, rotateAngle: 17)))
            .Init("Lil' Ysolde", ChampionPet(55,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Healing, 2000, 10000),
                    new PetShoot(10, 3, 12, 0, 0, 1100),
                    new PetShoot(10, 8, 45, 0, 1, 2400, rotateAngle: 22.5),
                },
                new PetShoot(10, 3, 120, 0, 2, 300, rotateAngle: 17)))
            .Init("Lil' Hrimgar", ChampionPet(45,
                new IStateChildren[]
                {
                    new PetOwnerEffect(ConditionEffectIndex.Berserk, 2000, 10000),
                    new PetShoot(10, 2, 12, 0, 0, 1000),
                    new PetShoot(10, 3, 14, 0, 1, 900),
                    new PetNova(1000, 1400, 3500, 10, 2, ConditionEffectIndex.Bleeding, 2000, FrostGlow),
                },
                new PetShoot(10, 3, 120, 0, 2, 300, rotateAngle: 17)));

        // one of the Court raised by a Necromantic Relic (BossResurrection), fighting this same fight in
        // the hall; null in the regular tomb, whose dead stay dead
        private static string CourtRisen(string id, bool elder) =>
            elder && InitGameData.IdToObjectType.ContainsKey("Empowered " + ElderOr(id, true)) ? "Empowered " + ElderOr(id, true) : null;

        // the names some of the Court may be standing under
        private static string[] CourtAlive(bool elder, params string[] who) =>
            who.SelectMany(id => new[] { ElderOr(id, elder), CourtRisen(id, elder) }).Where(id => id != null).ToArray();

        // the tomb's own floors: the Elder tomb's darker ones. What burns and what warns is the same
        // in both, so it reads the same
        private static string ElderGround(string id, bool elder) =>
            elder && InitGameData.IdToTileType.ContainsKey("Elder " + id) ? "Elder " + id : id;

        // a seal: warded (it can't be hurt) while its keeper lives, then bare, cracking at half
        private static State Seal(bool elder, string keeper) => new State(
            new State("Warded",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(0),
                new EntityNotExistsTransition(keeper, 30, "Bare")
            ),
            new State("Bare",
                new SetAltTexture(1),
                new Flash(FrostGlow, 0.2, 5),
                new HpLessTransition(0.5, "Cracked")
            ),
            new State("Cracked",
                new SetAltTexture(2)
            )
        );

        // the Court before the Heart of Winter breaks: frozen in its block of ice (AltTexture 2);
        // then it breaks out and, a moment later, fights
        private static State Encased(bool elder) => new State("Encased",
            new State("Frozen",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(2),
                new EntityNotExistsTransition(ElderOr("Heart of Winter", elder), 40, "Break Out")
            ),
            new State("Break Out",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new SetAltTexture(0),
                new Flash(FrostGlow, 0.2, 6),
                new Taunt(true, "Who wakes the Court of Winter?", "The Heart is broken... then we are free.", "Warm blood. It has been so long."),
                new TimedTransition(3000, "Fight")
            )
        );

        // The Long Night, the Elder Court's last stand: the last one's own floor for 20 s, then one of the
        // fallen's for 14 s at half its pace, its own again, then the other's, over and over. The states
        // are named for the stand they belong to (a behaviour's states share one list of names).
        private static State[] LongNight(bool elder, string own, string firstDead, string first, string secondDead, string second) => !elder ? new State[0] : new[]
        {
            new State(own + " stand", LastStandFloor(own, false), new TimedTransition(20000, own + " echo")),
            new State(own + " echo", new EncounterCue(LastStandCue(first), ElderOr(firstDead, true)), LastStandFloor(first, true),
                new TimedTransition(14000, own + " stand 2")),
            new State(own + " stand 2", LastStandFloor(own, false), new TimedTransition(20000, own + " echo 2")),
            new State(own + " echo 2", new EncounterCue(LastStandCue(second), ElderOr(secondDead, true)), LastStandFloor(second, true),
                new TimedTransition(14000, own + " stand")),
        };

        private static byte LastStandCue(string stand) => stand switch { "Permafrost" => 38, "Polar Night" => 39, _ => 40 };

        private static behaviors.CrucibleFloor LastStandFloor(string stand, bool echo) => stand switch
        {
            "Permafrost" => new ClosingWalls("Permafrost", 17, 3, echo ? 0.6 : 1.0, 2, echo ? 4.4 : 3.6, everyMs: echo ? 16000 : 9800, warnTile: "Rime Warning"),
            "Polar Night" => new SectorChime("Polar Dark", 8, 2.5, 18, new[] { "10101010", "01010101", "11001100", "00110011" },
                warnMs: echo ? 2600 : 1500, litMs: 1500, gapMs: echo ? 2400 : 1100, warnTile: "Rime Warning"),
            _ => new SafeIsland("Elder Frigid Water", "Ice Floe Rim", 18, echo ? 6 : 5, 8, echo ? 0.35 : 0.7, warnMs: echo ? 4000 : 2500, pourMs: 6000, restMs: 4500,
                warnTile: "Rime Warning"),
        };

        // a list of a state's children, arrays of them (the kits) flattened into it
        private static IStateChildren[] Kit(params object[] parts)
        {
            var all = new List<IStateChildren>();
            foreach (var p in parts)
                if (p == null)
                    continue;   // the Elder tomb's alone
                else if (p is IEnumerable<IStateChildren> many)
                    all.AddRange(many.Where(c => c != null));
                else
                    all.Add((IStateChildren)p);
            return all.ToArray();
        }

        // one of the Court's turns, the Tomb of the Ancients' way: a taunt, then 3 s behind a blue
        // shield (it can't be hurt), then on. Its own states (a cycle that runs through the turn)
        // follow the shield, the first of them first; state names must be the boss's own (a
        // behaviour's states share one list of names).
        private static State CourtTurn(string name, string taunt, params object[] parts)
        {
            var kit = Kit(parts);
            var states = kit.OfType<State>().ToList();
            if (states.Count == 0)
                states.Add(new State(name + " on"));
            var children = new List<IStateChildren> { new Taunt(true, taunt) };
            children.AddRange(kit.Where(c => !(c is State)));
            children.Add(new State(name + " shield",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(BlueShield, 0.3, 5),
                new TimedTransition(3000, states[0].Name)));
            children.AddRange(states);
            return new State(name, children.ToArray());
        }

        // the Tomb's rage below 6%: a red glow that doesn't go out
        private static Flash Rage() => new Flash(0xFFFF0000, 1, 9000001);

        private static IStateChildren[] WardenKit(bool elder) => new IStateChildren[]
        {
            new Shoot(CourtSight, 3, 12, 0, predictive: 0.4, coolDown: ElderCooldown(1900, elder)),
            new Shoot(0, 12, 30, 1, fixedAngle: 0, rotateAngle: 15, coolDown: ElderCooldown(3000, elder), coolDownOffset: 1500),
            new Shoot(CourtSight, 1, projectileIndex: 2, predictive: 0.6, coolDown: ElderCooldown(1100, elder)),
        };

        // a spiral of snowflakes, three arms
        private static Shoot WardenSpiral(bool elder, int every) => new Shoot(0, 3, 120, 4, fixedAngle: 0, rotateAngle: 11, coolDown: ElderCooldown(every, elder));

        private static IStateChildren[] PermafrostKit(bool elder) => new IStateChildren[]
        {
            new Shoot(CourtSight, 5, 10, 0, predictive: 0.4, coolDown: ElderCooldown(1600, elder)),
            new Shoot(0, 14, 360.0 / 14, 1, fixedAngle: 0, rotateAngle: 12, coolDown: ElderCooldown(2600, elder)),
            new Shoot(0, 4, 90, 4, fixedAngle: 0, rotateAngle: 9, coolDown: ElderCooldown(500, elder)),
        };

        private static IStateChildren[] WardenRage(bool elder) => Kit(
            Rage(),
            new ConditionEffectBehavior(ConditionEffectIndex.Armored),
            new Prioritize(new Follow(1.2, CourtSight, 2), new Orbit(3, 5, CourtSight, ElderOr("Court Heart", elder), speedVariance: 0.2, radiusVariance: 0.5)),
            WardenKit(elder),
            PermafrostKit(elder),
            WardenSpiral(elder, 450),
            new Spawn(ElderOr("Rime Relic", elder), 2, 0));

        private static IStateChildren[] OracleKit(bool elder) => new IStateChildren[]
        {
            new Shoot(CourtSight, 3, 14, 0, predictive: 0.3, coolDown: ElderCooldown(1500, elder)),
            new Shoot(CourtSight, 2, 24, 1, coolDown: ElderCooldown(2600, elder), coolDownOffset: 800),
            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: ElderCooldown(3000, elder), coolDownOffset: 1500),
        };

        // Aurora's Grace through one of Ysolde's turns: every 30 s, 10 s of it
        private static State[] GraceCycle(bool elder, string turn) => new[]
        {
            new State(turn + " on", new TimedTransition(30000, turn + " grace")),
            new State(turn + " grace",
                new EncounterCue(36),
                new Flash(AuroraGlow, 0.3, 10),
                new CourtGrace(elder ? 0.01 : 0.015, 2000),
                new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: ElderCooldown(2000, elder)),
                new TimedTransition(10000, turn + " on")),
        };

        private static IStateChildren[] PolarNightKit(bool elder) => new IStateChildren[]
        {
            new Shoot(CourtSight, 3, 14, 1, predictive: 0.3, coolDown: ElderCooldown(1500, elder)),
            new Shoot(0, 2, 180, 0, fixedAngle: 0, rotateAngle: 13, coolDown: ElderCooldown(350, elder)),
            new Shoot(CourtSight, 1, projectileIndex: 3, predictive: 0.3, coolDown: ElderCooldown(2200, elder)),
        };

        private static IStateChildren[] OracleRage(bool elder) => Kit(
            Rage(),
            new Prioritize(new Follow(1.3, CourtSight, 5), new Orbit(4, 7, CourtSight, ElderOr("Court Heart", elder), speedVariance: 0.2, radiusVariance: 0.5, orbitClockwise: true)),
            OracleKit(elder),
            PolarNightKit(elder),
            new Spawn(ElderOr("Aurora Relic", elder), 2, 0));

        // Hrimgar's hunt: he circles the middle as Geb does, throwing axes and fangs, then leaps on
        // someone, and his landing bursts a ring of hailstones. `pace` shortens it all (his Frenzy);
        // `chase` runs players down instead (his rage); `turn` names its states.
        private static State[] ReaverCycle(bool elder, string turn, double pace, bool chase = false) => new[]
        {
            new State(turn + " hunt",
                chase
                    ? new Prioritize(new Follow(1.5, CourtSight, 4), new Orbit(3 / pace, 6, CourtSight, ElderOr("Court Heart", elder)))
                    : new Prioritize(new Orbit(3 / pace, 6, CourtSight, ElderOr("Court Heart", elder), speedVariance: 0.2, radiusVariance: 0.5)),
                new Shoot(10, 2, 16, 0, predictive: 0.3, coolDown: ElderCooldown((int)(1000 * pace), elder)),
                new Shoot(14, 3, 14, 1, predictive: 0.4, coolDown: ElderCooldown((int)(1400 * pace), elder)),
                new TimedTransition((int)(5500 * pace), turn + " brace")
            ),
            new State(turn + " brace",
                new Flash(FrostGlow, 0.15, 3),
                new TimedTransition(700, turn + " leap")
            ),
            new State(turn + " leap",
                new Charge(2.4, (float)CourtSight, 4000),
                new TimedTransition(1000, turn + " land")
            ),
            new State(turn + " land",
                new Shoot(0, 14, 360.0 / 14, 2, fixedAngle: 0, coolDown: 99999),
                new Shoot(0, 8, 45, 4, fixedAngle: 22.5, coolDown: 99999, coolDownOffset: 300),
                new TimedTransition(900, turn + " hunt")
            ),
        };

        // hailstones lobbed over at whoever's near, as Geb's grenades
        private static Grenade HailLobs(bool elder, int every) => new Grenade(3, elder ? 208 : 160, 12, coolDown: ElderCooldown(every, elder), color: FrostGlow);

        private static IStateChildren[] ShatteredKit(bool elder) => new IStateChildren[]
        {
            new Shoot(CourtSight, 2, 16, 0, predictive: 0.4, coolDown: ElderCooldown(1100, elder)),
            new Shoot(CourtSight, 3, 14, 1, predictive: 0.4, coolDown: ElderCooldown(1500, elder)),
            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: ElderCooldown(3000, elder)),
        };

        private static IStateChildren[] ReaverRage(bool elder, string turn) => Kit(
            Rage(),
            new Shoot(0, 2, 180, 3, fixedAngle: 0, rotateAngle: 17, coolDown: ElderCooldown(550, elder)),
            new Shoot(0, 10, 36, 2, fixedAngle: 0, rotateAngle: 18, coolDown: ElderCooldown(3000, elder)),
            HailLobs(elder, 1100),
            new Spawn(ElderOr("Reaver Relic", elder), 2, 0),
            ReaverCycle(elder, turn, 0.6, chase: true));

        // a relic of the Court (the Tomb's artifacts): it circles its maker close, firing, and
        // shatters when its maker falls. Kept within 2.4 of its maker, the Court within 7.5 of
        // the middle, so they clear the thrones (13.5) and pillars (15, IceCourt.cs)
        private static State Relic(bool elder, string maker, int every) => new State(
            new Prioritize(new Orbit(2.5, 2, CourtSight, ElderOr(maker, elder), speedVariance: 0.2, radiusVariance: 0.4, alsoTarget: CourtRisen(maker, elder))),
            new Shoot(12, 3, 14, 0, predictive: 0.3, coolDown: ElderCooldown(every, elder)),
            new State("Guard", new EntitiesNotExistsTransition(40, "Shatter", CourtAlive(elder, maker))),
            new State("Shatter", new Suicide())
        );

        private static State Shade(bool elder, int every, double turn) => new State(
            // the Elder Court's rise only with somebody left to mourn: a raised one leaves its shade with
            // the others long dead, and it fired a ring at whoever had won
            elder ? new State("Wake",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new EntitiesNotExistsTransition(45, "Gone", CourtAlive(true, Kaldrun, Ysolde, Hrimgar)),
                new TimedTransition(300, "Rise")
            ) : null,
            new State("Rise",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new EncounterCue(CrucibleCues.CourtMourns),
                new Flash(0xFFFFFFFF, 0.4, 3),
                new TimedTransition(1500, "Linger")
            ),
            new State("Linger",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Prioritize(new Orbit(1.2, 14, 40, ElderOr("Court Heart", elder), speedVariance: 0.1, radiusVariance: 0.1)),
                new Shoot(0, 8, 45, 0, fixedAngle: turn, rotateAngle: 11, coolDown: ElderCooldown(every, elder)),
                new EntitiesNotExistsTransition(45, "Fade", CourtAlive(elder, Kaldrun, Ysolde, Hrimgar))
            ),
            new State("Fade",
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new Flash(0xFFFFFFFF, 0.2, 5),
                new TimedTransition(1000, "Gone")
            ),
            new State("Gone", new Suicide())
        );
    }
}
