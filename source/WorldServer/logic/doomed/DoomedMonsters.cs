// The definitions of the monsters that run on DoomedRuntime.cs, registered in
// BehaviorDb.DoomedMonsters.cs.
using System;
using Shared.resources;

namespace WorldServer.logic.doomed
{
    internal static class DoomedMonsterDefs
    {
        private static ushort? T(string id) => DoomedRuntime.T(id);

        private const double PotProbability = 0.075;

        private static readonly LootDef CommonGodSoulBag =
            new LootDef(0, 2, 0, 8,
                Tuple.Create(0.020, (ILoot) new TierLoot(6, ItemType.Weapon)),
                Tuple.Create(0.015, (ILoot) new TierLoot(7, ItemType.Weapon)),
                Tuple.Create(0.010, (ILoot) new TierLoot(8, ItemType.Weapon)),
                Tuple.Create(0.020, (ILoot) new TierLoot(7, ItemType.Armor)),
                Tuple.Create(0.015, (ILoot) new TierLoot(8, ItemType.Armor)),
                Tuple.Create(0.010, (ILoot) new TierLoot(9, ItemType.Armor)),
                Tuple.Create(0.015, (ILoot) new TierLoot(3, ItemType.Ring)),
                Tuple.Create(0.001, (ILoot) new TierLoot(4, ItemType.Ring)),
                Tuple.Create(0.030, (ILoot) new TierLoot(4, ItemType.Ability)),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Kirby Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Beholder Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Reaper Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Priest Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Paladin Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Companion Knight Generator")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Oceanic Curse")),
                Tuple.Create(0.01, (ILoot)new ItemLoot("Djinn Generator")));

        // AbyssTreasureLavaBomb
        public static readonly Definition M_AbyssTreasureLavaBomb = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SetConditionEffect.Instance(ConditionEffectIndex.Invincible),
                    new QueuedBehavior(
                        CooldownExact.Instance(2000),
                        MonsterSetPiece.Instance("TempLava1", 1),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava2", 2),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava3", 3),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava4", 3),
                        CooldownExact.Instance(10000),
                        MonsterSetPiece.Instance("TempLava5", 3),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava6", 3),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava7", 2),
                        CooldownExact.Instance(1000),
                        MonsterSetPiece.Instance("TempLava8", 1),
                        Despawn.Instance
                        )
                    )
            },
            null,
            null);

        // Actual Ent Ancient
        public static readonly Definition M_Actual_Ent_Ancient = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(0.5f, 2f),
                new RunBehaviors(
                    IfExist.Instance(-1, NullBehavior.Instance,
                        new RunBehaviors(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            new QueuedBehavior(
                                CooldownExact.Instance(400),
                                Once.Instance(new SimpleTaunt("With each attack, I only grow stronger."))
                                ),
                            SetSize.Instance(140),
                            new QueuedBehavior(CooldownExact.Instance(2000), new SetKey(-1, 1)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, projectileIndex: 0),
                                RingAttack.Instance(3, projectileIndex: 0)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 1,
                        new RunBehaviors(
                            
                            SetSize.Instance(160),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 2)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 1),
                                RingAttack.Instance(3, projectileIndex: 1)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(new RandomTaunt(0.35, "Little mortals, your years are my minutes.")),
                            SetSize.Instance(180),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 3)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 2),
                                RingAttack.Instance(3, projectileIndex: 2)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            
                            SetSize.Instance(200),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 4)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 3),
                                RingAttack.Instance(3, projectileIndex: 3)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 4,
                        new RunBehaviors(
                            Once.Instance(new RandomTaunt(0.35, "No axe can fell me!")),
                            SetSize.Instance(220),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 5)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 4),
                                RingAttack.Instance(3, projectileIndex: 4)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 5,
                        new RunBehaviors(
                            
                            SetSize.Instance(240),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 6)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 5),
                                RingAttack.Instance(3, projectileIndex: 5)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 6,
                        new RunBehaviors(
                            Once.Instance(new RandomTaunt(0.35, "Yes, YES...")),
                            SetSize.Instance(260),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 7)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 6),
                                RingAttack.Instance(3, projectileIndex: 6)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 7,
                        new RunBehaviors(
                            
                            SetSize.Instance(280),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 8)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 7),
                                RingAttack.Instance(3, projectileIndex: 7)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 8,
                        new RunBehaviors(
                            Once.Instance(new RandomTaunt(0.35, "I am the FOREST!!")),
                            SetSize.Instance(300),
                            new QueuedBehavior(CooldownExact.Instance(1600), new SetKey(-1, 9)),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 8),
                                RingAttack.Instance(3, projectileIndex: 8)
                                ))
                            )
                        ),
                    IfEqual.Instance(-1, 9,
                        new RunBehaviors(
                            Once.Instance(new SimpleTaunt("YOU WILL DIE!!!")),
                            Once.Instance(OrderGroup.Instance(20, "Greater Nature Sprites",
                                new Transmute( T("Actual Greater Nature Sprite"))
                                )),
                            SetSize.Instance(320),
                            new QueuedBehavior(
                                CooldownExact.Instance(4000,
                                    UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                                CooldownExact.Instance(4000,
                                    SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable))
                                ),
                            Cooldown.Instance(750, Rand.Instance(
                                SimpleAttack.Instance(10, 9),
                                RingAttack.Instance(3, projectileIndex: 9)
                                ))
                            )
                        )
                    ),
                If.Instance(
                    EntityLesserThan.Instance(10, 5, T("Ent Sapling")),
                    Reproduce.Instance( T("Ent Sapling"), 3, 3000, 1)
                    )
            },
            null,
            new LootBehavior(
                        new LootDef(0, 6, 0, 8,
                            Tuple.Create(0.05, (ILoot) new TierLoot(1, ItemType.Ability)),
                            Tuple.Create(0.05, (ILoot) new TierLoot(2, ItemType.Ability)),
                            Tuple.Create(0.5, (ILoot) PotionLoot.Instance)
                            ),
                        Tuple.Create(100, new LootDef(0, 3, 0, 8,
                            Tuple.Create(0.1, (ILoot) new TierLoot(6, ItemType.Weapon)),
                            Tuple.Create(0.06, (ILoot) new TierLoot(7, ItemType.Weapon)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(6, ItemType.Armor)),
                            Tuple.Create(0.06, (ILoot) new TierLoot(7, ItemType.Armor)),
                            Tuple.Create(0.4, (ILoot) new TierLoot(2, ItemType.Ring)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(3, ItemType.Ring)),
                            Tuple.Create(0.008, (ILoot)new ItemLoot("Ent Ancient Sword")),
                            Tuple.Create(0.025, (ILoot) new TierLoot(3, ItemType.Ability))
                            ))
                        ));

        // Actual Ghost King
        public static readonly Definition M_Actual_Ghost_King = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    new RunBehaviors(
                        Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                        new QueuedBehavior(
                            AngleMove.Instance(4, 180*(float) Math.PI/180, 6),
                            AngleMove.Instance(4, 0*(float) Math.PI/180, 6)
                            ),
                        Flashing.Instance(1000, 0xff000000)
                        ),
                    new RunBehaviors(
                        Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                        SetSize.Instance(140),
                        Flashing.Instance(1000, 0xff00ff00),
                        new QueuedBehavior(
                            Timed.Instance(1000, False.Instance(
                                If.Instance(
                                    WithinSpawn.Instance(15),
                                    Chasing.Instance(4f, 10, 0, null),
                                    ReturnSpawn.Instance(4f)
                                    )
                                )),
                            SimpleAttack.Instance(10)
                            ),
                        If.Instance(EntityLesserThan.Instance(20, 1, T("Ghost Master")),
                            new RunBehaviors(
                                Rand.Instance(
                                    new RunBehaviors(
                                        new SimpleTaunt(
                                            "I feel my flesh again! For the first time in a 1000 years I LIVE!"),
                                        new SimpleTaunt("Will you release me?")
                                        ),
                                    new SimpleTaunt("You have sapped my energy. A curse on you!")
                                    ),
                                new SimpleTaunt("I am still very alone"),
                                SetSize.Instance(100),
                                new SetKey(-1, 0)
                            )
                        ),
                        new RandomTaunt(0.0001, "I cannot be defeated while my loyal subjects sustain me!")
                    )
                )
            },
            null,
            null);

        // Actual Greater Nature Sprite
        public static readonly Definition M_Actual_Greater_Nature_Sprite = new Definition(
            new Behavior[] {
                If.Instance(
                    WithinSpawn.Instance(11),
                    Circling.Instance(4, 10, 15, null),
                    ReturnSpawn.Instance(15)
                    ),
                new RunBehaviors(
                    Flashing.Instance(1000, 0xff000000),
                    Cooldown.Instance(2000, HealGroup.Instance(20, 500, "Heros")),
                    Cooldown.Instance(5000,
                        OrderGroup.Instance(20, "Heros",
                            new SetConditionEffectTimed(ConditionEffectIndex.Armored, 5000)
                            )
                        ),
                    Cooldown.Instance(1000, MultiAttack.Instance(10, 10*(float) Math.PI/180, 4)),
                    new QueuedBehavior(
                        CooldownExact.Instance(60000),
                        Despawn.Instance
                        ),
                    Reproduce.Instance( T("Ent"), 5, 3000)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.25, (ILoot) MpPotionLoot.Instance)
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.025, (ILoot) new ItemLoot("Quiver of Thunder")),
                        Tuple.Create(0.06, (ILoot) new ItemLoot("Tincture of Dexterity")),
                        Tuple.Create(0.06, (ILoot) new ItemLoot("Tincture of Life")),
                        Tuple.Create(0.08, (ILoot) new ItemLoot("Green Drake Egg")),
                        Tuple.Create(0.005, (ILoot) new StatPotionLoot(StatPotion.Att)),
                        Tuple.Create(0.015, (ILoot) new TierLoot(7, ItemType.Armor))
                        ))
                    ));

        // Actual Lich
        public static readonly Definition M_Actual_Lich = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(1.5f, 3f),
                Cooldown.Instance(500, Rand.Instance(
                    MultiAttack.Instance(10, 15*(float) Math.PI/180, 2, projectileIndex: 0),
                    MultiAttack.Instance(10, 10*(float) Math.PI/180, 4, projectileIndex: 1)
                    )),
                new QueuedBehavior(
                    True.Instance(Once.Instance(new SimpleTaunt("Kneel before me! I am the master of life and death!"))),
                    SpawnMinionImmediate.Instance( T("Mummy King"), 1, 1, 1),
                    SpawnMinionImmediate.Instance( T("Mummy Pharaoh"), 1, 1, 2),
                    SpawnMinionImmediate.Instance( T("Mummy"), 1, 2, 3),
                    CooldownExact.Instance(5000),
                    Rand.Instance(
                        new RandomTaunt(0.1, "All that I touch turns to dust!"),
                        new RandomTaunt(0.1, "You will drown in a sea of undead!")
                        )
                    )
            },
            null,
            new LootBehavior(
                        new LootDef(0, 4, 0, 8,
                            Tuple.Create(0.005, (ILoot) new TierLoot(1, ItemType.Ability)),
                            Tuple.Create(0.005, (ILoot) new TierLoot(2, ItemType.Ability)),
                            Tuple.Create(0.005, (ILoot) new TierLoot(5, ItemType.Weapon)),
                            Tuple.Create(0.005, (ILoot) new TierLoot(5, ItemType.Armor)),
                            Tuple.Create(0.5, (ILoot) PotionLoot.Instance)
                            ),
                        Tuple.Create(100, new LootDef(0, 2, 0, 8,
                            Tuple.Create(0.05, (ILoot) new TierLoot(6, ItemType.Weapon)),
                            Tuple.Create(0.03, (ILoot) new TierLoot(7, ItemType.Weapon)),
                            Tuple.Create(0.05, (ILoot) new TierLoot(6, ItemType.Armor)),
                            Tuple.Create(0.03, (ILoot) new TierLoot(7, ItemType.Armor)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(2, ItemType.Ring)),
                            Tuple.Create(0.05, (ILoot) new TierLoot(3, ItemType.Ring)),
                            Tuple.Create(0.005, (ILoot) new TierLoot(3, ItemType.Ability))
                            ))
                        ));

        // April Fools Chicken
        public static readonly Definition M_April_Fools_Chicken = new Definition(
            new Behavior[] {
                new RunBehaviors(
                         SimpleWandering.Instance(1, 2f),
                         OrderAllEntity.Instance(20, T("April Fools Egg"), Despawn.Instance),
                         Cooldown.Instance(400, (MultiAttack.Instance(5, 0, 2, projectileIndex: 1))),
                         Cooldown.Instance(4000, (RingAttack.Instance(4, 0, 2, projectileIndex: 2))),
                         Cooldown.Instance(1000, (PredictiveMultiAttack.Instance(15, 15 * (float)Math.PI / 180, 2, 1, projectileIndex: 3))),
                         Cooldown.Instance(750, PredictiveRingAttack.Instance(5, .5f, 12, 4)),
                         Cooldown.Instance(1250, PredictiveMultiAttack.Instance(12, 10 * (float)Math.PI / 180, 5, 8))
                         )
            },
            null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 5, 2, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(5, ItemType.Ability)),
                            Tuple.Create(0.1, (ILoot)new TierLoot(12, ItemType.Armor)),
                            Tuple.Create(0.1, (ILoot)new TierLoot(11, ItemType.Weapon)),

                            Tuple.Create(0.1, (ILoot)new TierLoot(4, ItemType.Ring)),

                            Tuple.Create(0.2, (ILoot)new TierLoot(4, ItemType.Ability)),
                            Tuple.Create(0.2, (ILoot)new TierLoot(11, ItemType.Armor)),
                            Tuple.Create(0.2, (ILoot)new TierLoot(10, ItemType.Weapon)),

                            Tuple.Create(0.2, (ILoot)new StatPotionLoot(StatPotion.Att)),
                            Tuple.Create(0.2, (ILoot)new StatPotionLoot(StatPotion.Wis)),
                            Tuple.Create(0.2, (ILoot)new StatPotionLoot(StatPotion.Vit)),
                            Tuple.Create(0.2, (ILoot)new StatPotionLoot(StatPotion.Def)),

                            Tuple.Create(0.15, (ILoot)new ItemLoot("Chicken Leg of Doom"))
                    ))));

        // April Fools Egg
        public static readonly Definition M_April_Fools_Egg = new Definition(
            new Behavior[] {
                new RunBehaviors(
                 HpLesser.Instance(630000,
                     SetAltTexture.Instance(1)),
                     HpLesser.Instance(610000,
                     SetAltTexture.Instance(2)),
                     HpLesser.Instance(590000,
                     SetAltTexture.Instance(3)),
                     HpLesser.Instance(570000,
                     SetAltTexture.Instance(4))
                     ),
                new QueuedBehavior(
                         HpLesser.Instance(569999,
                       Once.Instance(SpawnMinionImmediate.Instance( T("April Fools Chicken"), 1, 1, 1))
                       ))
            },
            null,
            null);

        // Birdman
        public static readonly Definition M_Birdman = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(500, PredictiveAttack.Instance(10, 0.5f))
            },
            null,
            null);

        // Birdman Chief
        public static readonly Definition M_Birdman_Chief = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(1000, PredictiveAttack.Instance(10, 0.5f))
            },
            null,
            null);

        // Black Dragon God
        public static readonly Definition M_Black_Dragon_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    IfExist.Instance(-1, NullBehavior.Instance,
                        new RunBehaviors(
                            new QueuedBehavior(
                                CooldownExact.Instance(400)
                                ),
                            SetAltTexture.Instance(1),
                            new QueuedBehavior(HpLesserPercent.Instance(0.99f, new SetKey(-1, 1)))
                            )
                        ),
                    IfEqual.Instance(-1, 1,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(HpLesserPercent.Instance(0.96f, new SetKey(-1, 2)))
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            SetAltTexture.Instance(2),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(HpLesserPercent.Instance(0.75f, new SetKey(-1, 3)))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(HpLesserPercent.Instance(0.50f, new SetKey(-1, 4)))
                            )
                        ),
                    IfEqual.Instance(-1, 4,
                        new RunBehaviors(
                            SetAltTexture.Instance(2),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(HpLesserPercent.Instance(0.25f, new SetKey(-1, 5)))
                            )
                        ),
                    IfEqual.Instance(-1, 5,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7))
                            )
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 2,
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Celestial Blade")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Ray Katana")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Black Dragon Gods Blade")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Doku No Ken")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Midnight Star")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Scroll of Zeal")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Magical Powder")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Phoenix Feather")),
                            Tuple.Create(0.03, (ILoot)new ItemLoot("Shattered Amulet")),
                            Tuple.Create(0.02, (ILoot)new ItemLoot("Eternal Elements")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Large Glowthread Cloth")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Small Glowthread Cloth")),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Def)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Vit)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Wis)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Dex)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Att)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Spd))
                        ))));

        // Black Herding Sheep
        public static readonly Definition M_Black_Herding_Sheep = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    RandomDelay.Instance(2500, 7500),
                    SimpleWandering.Instance(3, 2)
                    ),
                new RunBehaviors(
                    MaintainDist.Instance(7, 7, 7, null),
                    Cooldown.Instance(1000,
                        Rand.Instance(
                            new RandomTaunt(0.001, "baa"),
                            new RandomTaunt(0.001, "baa baa")
                            )
                        ),
                    CooldownExact.Instance(200,
                        If.Instance(CheckRegion.Instance(TileRegion.Enemy),
                            new RunBehaviors(
                                WorldEvent.Instance("blackSheep"),
                                Despawn.Instance
                                )
                            )
                        )
                    )
            },
            null,
            null);

        // Blue Dragon God
        public static readonly Definition M_Blue_Dragon_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    IfExist.Instance(-1, NullBehavior.Instance,
                        new RunBehaviors(
                            new QueuedBehavior(
                                CooldownExact.Instance(400)
                                ),
                            SetAltTexture.Instance(1),
                            new QueuedBehavior(HpLesserPercent.Instance(0.99f, new SetKey(-1, 1)))
                            )
                        ),
                    IfEqual.Instance(-1, 1,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(6, 11, 1, null),
                            Cooldown.Instance(900, RingAttack.Instance(10, 2, 0, 1)),
                            Cooldown.Instance(900, RingAttack.Instance(18, 2, 0, projectileIndex: 0)),
                            Cooldown.Instance(1260, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 0, 3)),
                            Cooldown.Instance(1260, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 5)),
                            Cooldown.Instance(1260, MultiAttack.Instance(12, 10*(float) Math.PI/180, 15, 2f, 6))
                            )
                        ))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 2,
                        Tuple.Create(0.025, (ILoot) new ItemLoot("Water Dragon Silk Robe")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Scroll of Zeal")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Blue Dragon Gods Helm")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Magical Powder")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Phoenix Feather")),
                            Tuple.Create(0.03, (ILoot)new ItemLoot("Shattered Amulet")),
                            Tuple.Create(0.02, (ILoot)new ItemLoot("Eternal Elements")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Large Cloud Cloth")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Small Cloud Cloth")),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Def)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Vit)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Wis)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Dex)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Att)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Spd))
                        ))));

        // Blue Forest Wisp
        public static readonly Definition M_Blue_Forest_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new RunBehaviors(
                        Cooldown.Instance(2000, PredictiveRingAttack.Instance(5, 1, 10, projectileIndex: 0)),
                        Once.Instance(new SetKey(-1, 1))
                        ),
                    IfEqual.Instance(-1, 1,
                        SmoothWandering.Instance(8f, 2)
                        ),
                    IfEqual.Instance(-1, 2,
                        Chasing.Instance(3, 30, 2, null)
                        )
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance)
                        )
                    ));

        // Blue Guardian Wisp
        public static readonly Definition M_Blue_Guardian_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Cooldown.Instance(2000,
                        MultiAttack.Instance(15, 40*(float) Math.PI/360, 3, 180*(float) Math.PI/180, projectileIndex: 0)),
                    Cooldown.Instance(1200, PredictiveMultiAttack.Instance(15, 2*(float) Math.PI/360, 4, 5, 1)),
                    Once.Instance(new SetKey(-1, 1)),
                    IfEqual.Instance(-1, 1,
                        Circling.Instance(2, 10, 5, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 1,
                        Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable))
                        ),
                    IfEqual.Instance(-1, 2,
                        Circling.Instance(4, 20, 3, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Armored))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            Flashing.Instance(100, 0xffff0000),
                            SmoothWandering.Instance(1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new QueuedBehavior(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invincible)),
                            CooldownExact.Instance(1500),
                            RingAttack.Instance(8, 0, 0, projectileIndex: 0),
                            CooldownExact.Instance(100),
                            RingAttack.Instance(8, 0, 40*(float) Math.PI/180, 1),
                            Despawn.Instance
                            )
                        ),
                    If.Instance(IsEntityNotPresent.Instance(21, T("Wisp Queen")),
                        new SetKey(-1, 3)
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnDeath(
                        IfEqual.Instance(-1, 2,
                            new Transmute( T("Red Guardian Wisp"), 1, 1)
                            )
                        )
                },
            new LootBehavior(
                    new LootDef(0, 2, 0, 5,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Dexterity")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Life")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Mana"))
                        )
                    ));

        // Blue Satellite
        public static readonly Definition M_Blue_Satellite = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(3, 5, "Golems"),
                GolemSatellites.Instance
            },
            null,
            null);

        // Blue Swarm Masters
        public static readonly Definition M_Blue_Swarm_Masters = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Once.Instance(SpawnMinionImmediate.Instance( T("Blue Swarm Minions"), 5, 2, 3)),
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1260, MultiAttack.Instance(600, 20*(float) Math.PI/360, 8, 0, projectileIndex: 0)),
                    Cooldown.Instance(1600, MultiAttack.Instance(600, 60*(float) Math.PI/360, 2, 0, 1)),
                    Cooldown.Instance(1880, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 2)),
                    Cooldown.Instance(1990, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 3))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Blue Swarm Minions
        public static readonly Definition M_Blue_Swarm_Minions = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1860, MultiAttack.Instance(600, 30*(float) Math.PI/360, 8, 0, projectileIndex: 0))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Bonegrind the Butcher
        public static readonly Definition M_Bonegrind_the_Butcher = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Escaping.Instance(4, 5, 100, null),
                    IfNot.Instance(
                        Chasing.Instance(8, 8, 1, null), SimpleWandering.Instance(4))),
                Cooldown.Instance(1000,
                    Rand.Instance(SimpleAttack.Instance(8), RingAttack.Instance(4, 8)))
            },
            new ConditionalBehavior[] {new ChefTaunt(100)},
            new LootBehavior(
                    new LootDef(2, 0, 0, 2,
                        Tuple.Create(0.1, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.1, (ILoot) MpPotionLoot.Instance)
                        )
                    ));

        // Butcher
        public static readonly Definition M_Butcher = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8, 8, 1, null), SimpleWandering.Instance(4)),
                Cooldown.Instance(1000, SimpleAttack.Instance(8))
            },
            null,
            new LootBehavior(
                    new LootDef(2, 0, 0, 2,
                        Tuple.Create(0.2, (ILoot) HpPotionLoot.Instance)
                        )
                    ));

        // Christmas Present
        public static readonly Definition M_Christmas_Present = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    HpGreaterEqual.Instance(945000,
                        Cooldown.Instance(5000, Heal.Instance(1, 1000000, T("Mysterious Crystal")))),
            
                    Once.Instance(new SetKey(-1, 1)),


            
            
            
                    Cooldown.Instance(4000, HpLesser.Instance(995000, new SetKey(-1, 2))),
                    Cooldown.Instance(4000, HpLesser.Instance(985000, new SetKey(-1, 3))),
                    Cooldown.Instance(4000, HpLesser.Instance(945000, new SetKey(-1, 7))),

 IfEqual.Instance(-1, 1,
                        new QueuedBehavior(
                            Cooldown.Instance(100),
                            True.Instance(Rand.Instance(
                                new RandomTaunt(0.5, "Break the present for great rewards..."),
                                new RandomTaunt(0.5, "Merry Christmas")
                                )
                                ),
                            CooldownExact.Instance(10000, new SetKey(-1, 1))
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new QueuedBehavior(
                            Cooldown.Instance(0, Flashing.Instance(1000, 0xffffffff)),
                            Cooldown.Instance(1100, Flashing.Instance(1000, 0xffffffff)),
                            True.Instance(Rand.Instance(
                                new RandomTaunt(0.5, "Fire upon this present with all your might for 5 seconds"),
                                new RandomTaunt(0.5, "If your attacks are weak, the present magically heals"),
                                new RandomTaunt(0.5, "Gather a large group to smash it open")
                                )
                                ),
                            Cooldown.Instance(5000, new SetKey(-1, 1))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new QueuedBehavior(
                            Cooldown.Instance(100),
                            True.Instance(Rand.Instance(
                                new RandomTaunt(0.5, "Sweet treasure awaits for powerful adventurers!"),
                                new RandomTaunt(0.5, "Yes!  Smash your present for great rewards!")
                                )
                                ),
                            Cooldown.Instance(5000, new SetKey(-1, 4))
                            )
                        ),
                    IfEqual.Instance(-1, 4,
                        new QueuedBehavior(
                            Cooldown.Instance(100),
                            True.Instance(Rand.Instance(
                                new RandomTaunt(0.5, "If you are not very strong, this could kill you"),
                                new RandomTaunt(0.5, "If you are not yet powerful, stay away from the Present"),
                                new RandomTaunt(0.5, "New adventurers should stay away"),
                                new RandomTaunt(0.5, "That's the spirit. Lay your fire upon me."),
                                new RandomTaunt(0.5, "So close...")
                                )
                                ),
                            Cooldown.Instance(5000, new SetKey(-1, 5))
                            )
                        ),
                    IfEqual.Instance(-1, 5,
                        new QueuedBehavior(
                            Cooldown.Instance(100),
                            True.Instance(Rand.Instance(
                                new RandomTaunt(0.5, "I think you need more people..."),
                                new RandomTaunt(0.5, "Call all your friends to help you break open the present!")
                                )
                                ),
                            CooldownExact.Instance(10000, new SetKey(-1, 6))
                            )
                        ),
                    IfEqual.Instance(-1, 6,
            
                        new RunBehaviors(
                            new QueuedBehavior(
                                new SimpleTaunt("Perhaps you need a bigger group. Ask others to join you!"),
                                Cooldown.Instance(0, Flashing.Instance(1000, 0xffffffff)),
                                RingAttack.Instance(16, 22, 16, projectileIndex: 0),
                                Cooldown.Instance(1100, Flashing.Instance(1000, 0xffffffff)),
                                CooldownExact.Instance(5000, new SetKey(-1, 1))
                                ))
                        ),
                    IfEqual.Instance(-1, 7,
                        new QueuedBehavior(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Once.Instance(new SimpleTaunt("You cracked the present! Soon you shall be rewarded!")),
                            Cooldown.Instance(1000, SetSize.Instance(95)),
                            Cooldown.Instance(1000, SetSize.Instance(90)),
                            Cooldown.Instance(1000, SetSize.Instance(85)),
                            Cooldown.Instance(1000, SetSize.Instance(80)),
                            Flashing.Instance(1000, 0xffffffff),
                            Flashing.Instance(1000, 0xffffffff),
                            CooldownExact.Instance(4000, new SetKey(-1, 8))
                            )
                        ),
                    IfEqual.Instance(-1, 8,
                        new QueuedBehavior(
                            Once.Instance(
                                new SimpleTaunt("MERRY CHRISTMAS!!!!!")),
                            Once.Instance(RingAttack.Instance(16, 22, 16, projectileIndex: 0)),
                            Once.Instance(SpawnMinionImmediate.Instance( T("Christmas Oryx"), 0, 1, 1)),
                            Once.Instance(Despawn.Instance)
                            ))
                    )
            },
            null,
            null);

        // Clockwork Golem
        public static readonly Definition M_Clockwork_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8, 10, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new RunBehaviors(
                    Cooldown.Instance(2000, SimpleAttack.Instance(10)),
                    Once.Instance(GolemSatelliteSpawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.015, (ILoot) new TierLoot(5, ItemType.Armor)),
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance)
                        )
                    ));

        // Crawler
        public static readonly Definition M_Crawler = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5, 200, 0, null), SimpleWandering.Instance(4)),
                Cooldown.Instance(2500, SimpleAttack.Instance(3))
            },
            null,
            null);

        // Darkness Golem
        public static readonly Definition M_Darkness_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(10, 7, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new QueuedBehavior(
                    Once.Instance(GolemSatelliteSpawn.Instance),
                    Timed.Instance(5000,
                        new RunBehaviors(
                            Flashing.Instance(250, 0xffffffff),
                            Cooldown.Instance(250, SimpleAttack.Instance(10, 0))
                            )
                        ),
                    Timed.Instance(5000,
                        Cooldown.Instance(500, SimpleAttack.Instance(10, 1))
                        )
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance)
                        ),
                    Tuple.Create(1, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.025, (ILoot) new TierLoot(4, ItemType.Armor))
                        ))
                    ));

        // Deathmage
        public static readonly Definition M_Deathmage = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(3f, 3f),
                new RunBehaviors(
                    new QueuedBehavior(
                        Once.Instance(
                            new RunBehaviors(
                                SpawnMinionImmediate.Instance( T("Skeleton"), 1, 3, 5),
                                SpawnMinionImmediate.Instance( T("Skeleton Swordsman"), 1, 2, 4),
                                SpawnMinionImmediate.Instance( T("Skeleton Veteran"), 1, 1, 3),
                                SpawnMinionImmediate.Instance( T("Skeleton Mage"), 1, 1, 2),
                                SpawnMinionImmediate.Instance( T("Skeleton King"), 1, 1, 1)
                                )),
                        Rand.Instance(
                            new RandomTaunt(0.1, "{PLAYER}, you will soon be my undead slave!"),
                            new RandomTaunt(0.1, "My skeletons will make short work of you."),
                            new RandomTaunt(0.1, "You will never leave this graveyard alive!")
                            ),
                        Cooldown.Instance(10000)
                        ),
                    Cooldown.Instance(1000, MultiAttack.Instance(10, 6*(float) Math.PI/180, 3))
                    )
            },
            null,
            null);

        // Demon
        public static readonly Definition M_Demon = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(7f),
                Cooldown.Instance(1000, PredictiveMultiAttack.Instance(10, 5*(float) Math.PI/180, 3, 0.5f))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Fire Bow")),
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance)
                        ))
                    ));

        // Demon Warrior
        public static readonly Definition M_Demon_Warrior = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(7f),
                Cooldown.Instance(1000, PredictiveMultiAttack.Instance(10, 5*(float) Math.PI/180, 3, 0.5f))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Obsidian Dagger")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Steel Shield")),
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance)
                        ))
                    ));

        // Earth Golem
        public static readonly Definition M_Earth_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8, 10, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new RunBehaviors(
                    Cooldown.Instance(1000, MultiAttack.Instance(3, 7*(float) Math.PI/180, 2)),
                    Once.Instance(GolemSatelliteSpawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance)
                        ),
                    Tuple.Create(1, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.005, (ILoot) new TierLoot(2, ItemType.Ring))
                        ))
                    ));

        // East Tutorial Gun
        public static readonly Definition M_East_Tutorial_Gun = new Definition(
            new Behavior[] {
                TutorialTower.Instance
            },
            null,
            null);

        // Elder Abyss Idol
        public static readonly Definition M_Elder_Abyss_Idol = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                Tuple.Create(100, new LootDef(0, 5, 0, 10,
                    Tuple.Create(0.5, (ILoot) new ItemLoot("Potion of Defense")),
                    Tuple.Create(0.5, (ILoot) new ItemLoot("Potion of Vitality")),
                    Tuple.Create(0.005, (ILoot) new ItemLoot("Demon Blade")),
                 Tuple.Create(0.03, (ILoot)new ItemLoot("Prism of Inception")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Cloak of the Joker")),
                        Tuple.Create(0.05, (ILoot)new ItemLoot("Cloak of Dimensions")),
                        Tuple.Create(0.05, (ILoot)new ItemLoot("Cloak of the Phantom")),
                        Tuple.Create(0.05, (ILoot)new ItemLoot("Cloak of Forgotten Souls")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Wand of Evil Power")),
                        Tuple.Create(0.015, (ILoot)new ItemLoot("Malphas Generator")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Raw Power")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Fire Gem")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Shattered Skull")),
                        Tuple.Create(0.03, (ILoot)new ItemLoot("Demon Blood"))
                    ))));

        // Elder Arachna the Spider Queen
        public static readonly Definition M_Elder_Arachna_the_Spider_Queen = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.5, (ILoot)new ItemLoot("Sword Shield")),
                        Tuple.Create(0.5, (ILoot)new ItemLoot("Log Slog"))
                            ))));

        // Elder Archdemon Malphas
        public static readonly Definition M_Elder_Archdemon_Malphas = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(2, 5, 3, 8,
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Defense")),
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Vitality")),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Demon Blade")),
                        Tuple.Create(0.004, (ILoot)new ItemLoot("Sword of the Abyss")),
                        Tuple.Create(0.01, (ILoot)new ItemLoot("Ring of the Abyss")),
                        Tuple.Create(0.5, (ILoot) new TierLoot(4, ItemType.Ability)),
                        Tuple.Create(0.6, (ILoot) new TierLoot(3, ItemType.Ability)),
                        Tuple.Create(0.15, (ILoot) new TierLoot(10, ItemType.Armor)),
                        Tuple.Create(0.20, (ILoot) new TierLoot(9, ItemType.Armor)),
                        Tuple.Create(0.25, (ILoot) new TierLoot(8, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(10, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(9, ItemType.Weapon)),
                        Tuple.Create(0.5, (ILoot) new TierLoot(4, ItemType.Ring)),
                        Tuple.Create(0.6, (ILoot) new TierLoot(3, ItemType.Ring))
                        ))));

        // Elder Black Spotted Den Spider
        public static readonly Definition M_Elder_Black_Spotted_Den_Spider = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                     Tuple.Create(100, new LootDef(0, 5, 0, 10,
                         Tuple.Create(0.2, (ILoot)new ItemLoot("Healing Ichor"))
                         ))));

        // Elder Brown Den Spider
        public static readonly Definition M_Elder_Brown_Den_Spider = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                     Tuple.Create(100, new LootDef(0, 5, 0, 10,
                         Tuple.Create(0.6, (ILoot)new ItemLoot("Healing Ichor"))
                         ))));

        // Elder Brown Python
        public static readonly Definition M_Elder_Brown_Python = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Snake Oil")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Leather Armor")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Ring of Wisdom"))
                        )));

        // Elder Brute Warrior of the Abyss
        public static readonly Definition M_Elder_Brute_Warrior_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                  Tuple.Create(100, new LootDef(0, 5, 0, 10,
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Glass Sword")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Ring of Greater Dexterity")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Magesteel Quiver")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Spirit Salve Tome"))
                      ))));

        // Elder Brute of the Abyss
        public static readonly Definition M_Elder_Brute_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Obsidian Dagger")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Steel Helm")),
                        Tuple.Create(0.01, (ILoot) HpPotionLoot.Instance)
                        ))));

        // Elder Cave Pirate Brawler
        public static readonly Definition M_Elder_Cave_Pirate_Brawler = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot)HpPotionLoot.Instance)
                            )));

        // Elder Cave Pirate Cabin Boy
        public static readonly Definition M_Elder_Cave_Pirate_Cabin_Boy = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Weapon))
                            )));

        // Elder Cave Pirate Hunchback
        public static readonly Definition M_Elder_Cave_Pirate_Hunchback = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Ability))
                            )));

        // Elder Cave Pirate Macaw
        public static readonly Definition M_Elder_Cave_Pirate_Macaw = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Ability))
                            )));

        // Elder Cave Pirate Moll
        public static readonly Definition M_Elder_Cave_Pirate_Moll = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Ability))
                            )));

        // Elder Cave Pirate Monkey
        public static readonly Definition M_Elder_Cave_Pirate_Monkey = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Monkey Generator")),
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Ability))
                            )));

        // Elder Cave Pirate Parrot
        public static readonly Definition M_Elder_Cave_Pirate_Parrot = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot)new TierLoot(1, ItemType.Ability))
                            )));

        // Elder Cave Pirate Sailor
        public static readonly Definition M_Elder_Cave_Pirate_Sailor = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot)HpPotionLoot.Instance)
                            )));

        // Elder Cave Pirate Veteran
        public static readonly Definition M_Elder_Cave_Pirate_Veteran = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot)HpPotionLoot.Instance)
                            )));

        // Elder Coffin
        public static readonly Definition M_Elder_Coffin = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(800, new LootDef(0, 5, 0, 2,
                        Tuple.Create(0.009, (ILoot) new ItemLoot("St. Abraham's Wand")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Bone Dagger")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Chasuble of Holy Light")),
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Ring of Divine Faith")),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Tome of Purification")),
                        Tuple.Create(0.25, (ILoot) new ItemLoot("Holy Water")),
                        Tuple.Create(0.03, (ILoot) new TierLoot(9, ItemType.Weapon)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(5, ItemType.Ability)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(4, ItemType.Ability)),
                        Tuple.Create(0.03, (ILoot) new TierLoot(4, ItemType.Ring))
                        ))));

        // Elder Coral Gift
        public static readonly Definition M_Elder_Coral_Gift = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(360, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.05, (ILoot)new ItemLoot("Potion of Max Mana")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Scaled Robe")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Oceans Gift")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Idol of the Fish")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Large Blue Wave Cloth")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Small Blue Wave Cloth"))
                        ))));

        // Elder Davy Jones
        public static readonly Definition M_Elder_Davy_Jones = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Spirit Dagger")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Spectral Cloth Armor")),
                     Tuple.Create(0.1, (ILoot)new ItemLoot("Large Purple Bones Cloth")),
                            Tuple.Create(0.1, (ILoot)new ItemLoot("Small Purple Bones Cloth")),
                            Tuple.Create(0.015, (ILoot)new ItemLoot("Pirate King's Cutlass")),
                      
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Ghostly Prism")),
                        Tuple.Create(0.99, (ILoot) new ItemLoot("Potion of Wisdom")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Captain's Ring"))
                        ))
                    ));

        // Elder Demon Mage of the Abyss
        public static readonly Definition M_Elder_Demon_Mage_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                  Tuple.Create(100, new LootDef(0, 5, 0, 10,
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Fire Nova Spell")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Wand of Dark Magic")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Avenger Staff")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Robe of the Invoker")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Essence Tap Skull")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Demonhunter Trap"))
                      ))));

        // Elder Demon Warrior of the Abyss
        public static readonly Definition M_Elder_Demon_Warrior_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                  Tuple.Create(100, new LootDef(0, 5, 0, 10,
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Fire Sword")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Steel Shield"))
                      ))));

        // Elder Demon of the Abyss
        public static readonly Definition M_Elder_Demon_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                  Tuple.Create(100, new LootDef(0, 5, 0, 10,
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Fire Bow")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Mithril Armor"))
                      ))));

        // Elder Dreadstump the Pirate King
        public static readonly Definition M_Elder_Dreadstump_the_Pirate_King = new Definition(null, null,
            new LootBehavior(
                        new LootDef(0, 1, 0, 8,

                            Tuple.Create(0.15, (ILoot)new TierLoot(1, ItemType.Armor)),
                            Tuple.Create(0.5, (ILoot)new TierLoot(1, ItemType.Ring)),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Monkey Generator")),

                            Tuple.Create(0.20, (ILoot)new TierLoot(2, ItemType.Armor)),
                            Tuple.Create(0.2, (ILoot)new TierLoot(2, ItemType.Weapon)),

                            Tuple.Create(0.25, (ILoot)new TierLoot(3, ItemType.Armor)),
                            Tuple.Create(0.3, (ILoot)new TierLoot(3, ItemType.Weapon)),

                            Tuple.Create(0.30, (ILoot)new TierLoot(4, ItemType.Armor)),
                            Tuple.Create(0.4, (ILoot)new TierLoot(4, ItemType.Weapon))
                            ),
                            Tuple.Create(100, new LootDef(0, 1, 0, 2,
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Pirate Rum"))
                            ))));

        // Elder Fire Python
        public static readonly Definition M_Elder_Fire_Python = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Snake Oil")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Fire Bow")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Fire Nova Spell"))
                        )));

        // Elder Ghost Mage of Septavius
        public static readonly Definition M_Elder_Ghost_Mage_of_Septavius = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.6, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Ghost Rogue of Septavius
        public static readonly Definition M_Elder_Ghost_Rogue_of_Septavius = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.6, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Ghost Warrior of Septavius
        public static readonly Definition M_Elder_Ghost_Warrior_of_Septavius = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.6, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Greater Pit Snake
        public static readonly Definition M_Elder_Greater_Pit_Snake = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Snake Oil")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Glass Sword")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Avenger Staff")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Wand of Dark Magic"))
                        ))));

        // Elder Greater Pit Viper
        public static readonly Definition M_Elder_Greater_Pit_Viper = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Snake Oil")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Ring of Greater Attack")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Ring of Greater Health"))
                        ))));

        // Elder Green Dragon God
        public static readonly Definition M_Elder_Green_Dragon_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    IfExist.Instance(-1, NullBehavior.Instance,
                        new RunBehaviors(
                            new QueuedBehavior(
                                CooldownExact.Instance(400)
                                ),
                            SetAltTexture.Instance(1),
                            new QueuedBehavior(HpLesserPercent.Instance(0.99f, new SetKey(-1, 1)))
                            )
                        ),
                    IfEqual.Instance(-1, 1,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Once.Instance(TossEnemy.Instance(0*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(45*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(90*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(135*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(180*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(225*(float) Math.PI/180, 4, T("Elder NM Green Dragon Shield"))),
                            Cooldown.Instance(500, MultiAttack.Instance(12, 10*(float) Math.PI/180, 7, 0, 6)),
                            Cooldown.Instance(600, MultiAttack.Instance(12, 10*(float) Math.PI/180, 4, 0, 1)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 1, 0, 3)),
                            new QueuedBehavior(EntityLesserThan.Instance(5, 0, T("Elder NM Green Dragon Shield")),
                                new SetKey(-1, 2)
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(6, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(Timed.Instance(30000, new SetKey(-1, 1)))
                            ))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 2,
                        Tuple.Create(0.05, (ILoot)new ItemLoot("Armor of the Leaf")),
                            Tuple.Create(0.03, (ILoot)new ItemLoot("Potion of Max Speed"))
                        ))));

        // Elder Imp of the Abyss
        public static readonly Definition M_Elder_Imp_of_the_Abyss = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                  Tuple.Create(100, new LootDef(0, 5, 0, 10,
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Cloak of the Red Agent")),
                      Tuple.Create(0.01, (ILoot) new ItemLoot("Felwasp Toxin")),
                      Tuple.Create(0.01, (ILoot) PotionLoot.Instance)
                      ))));

        // Elder Lair Blue Spectre
        public static readonly Definition M_Elder_Lair_Blue_Spectre = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ability))
                        ))));

        // Elder Lair Brown Bat
        public static readonly Definition M_Elder_Lair_Brown_Bat = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Construct Giant
        public static readonly Definition M_Elder_Lair_Construct_Giant = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability)),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Purple Drake Egg"))
                        )
                        )));

        // Elder Lair Construct Titan
        public static readonly Definition M_Elder_Lair_Construct_Titan = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability)),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Purple Drake Egg"))
                        )
                        )));

        // Elder Lair Ghost Bat
        public static readonly Definition M_Elder_Lair_Ghost_Bat = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Grey Spectre
        public static readonly Definition M_Elder_Lair_Grey_Spectre = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ability))
                        ))));

        // Elder Lair Little Black Slime
        public static readonly Definition M_Elder_Lair_Little_Black_Slime = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Little Brown Slime
        public static readonly Definition M_Elder_Lair_Little_Brown_Slime = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Mummy
        public static readonly Definition M_Elder_Lair_Mummy = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Mummy King
        public static readonly Definition M_Elder_Lair_Mummy_King = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Mummy Pharaoh
        public static readonly Definition M_Elder_Lair_Mummy_Pharaoh = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability))
                        )
                        )));

        // Elder Lair Reaper
        public static readonly Definition M_Elder_Lair_Reaper = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability))
                        )
                        )));

        // Elder Lair Skeleton
        public static readonly Definition M_Elder_Lair_Skeleton = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Skeleton King
        public static readonly Definition M_Elder_Lair_Skeleton_King = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                        ),
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability))
                        )
                        )));

        // Elder Lair Skeleton Mage
        public static readonly Definition M_Elder_Lair_Skeleton_Mage = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Skeleton Swordsman
        public static readonly Definition M_Elder_Lair_Skeleton_Swordsman = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Skeleton Veteran
        public static readonly Definition M_Elder_Lair_Skeleton_Veteran = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                        )));

        // Elder Lair Vampire
        public static readonly Definition M_Elder_Lair_Vampire = new Definition(null, null,
            new LootBehavior(
                        new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.1, (ILoot) PotionLoot.Instance)
                            )));

        // Elder Lair Vampire King
        public static readonly Definition M_Elder_Lair_Vampire_King = new Definition(null, null,
            new LootBehavior(
                        new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.3, (ILoot) new TierLoot(5, ItemType.Armor))
                            ),
                        Tuple.Create(100, new LootDef(0, 1, 0, 2,
                            Tuple.Create(0.2, (ILoot) new TierLoot(6, ItemType.Weapon)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(7, ItemType.Weapon)),
                            Tuple.Create(0.09, (ILoot) new TierLoot(8, ItemType.Weapon)),
                            Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                            Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                            Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                            Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ability))
                            )
                            )));

        // Elder Lair White Spectre
        public static readonly Definition M_Elder_Lair_White_Spectre = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 2,
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ability))
                        ))));

        // Elder Limon the Sprite God
        public static readonly Definition M_Elder_Limon_the_Sprite_God = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 1,
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Staff of Extreme Prejudice")),
                        Tuple.Create(0.004, (ILoot)new ItemLoot("Staff of Tainted Light")),
                        Tuple.Create(0.005, (ILoot)new ItemLoot("Star Power")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Large Rainbow Cloth")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Small Rainbow Cloth")),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(6, ItemType.Armor)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ability)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ability)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(5, ItemType.Ability))
                        )),
                    Tuple.Create(100, new LootDef(1, 1, 1, 2,
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Dexterity")),
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Defense"))
                        ))));

        // Elder Lord Ruthven
        public static readonly Definition M_Elder_Lord_Ruthven = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 2, 0, 2,
                            Tuple.Create(0.04, (ILoot)new ItemLoot("Tome of Purification")),
                            Tuple.Create(0.5, (ILoot)new ItemLoot("Holy Water")),
                            Tuple.Create(0.4, (ILoot)new ItemLoot("Broken Glass Sword")),
                            Tuple.Create(0.1, (ILoot)new ItemLoot("St. Abraham's Wand")),
                            Tuple.Create(0.1, (ILoot)new ItemLoot("Chasuble of Holy Light")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Scepter of Zeus")),
                            Tuple.Create(0.04, (ILoot)new ItemLoot("Rare Ore")),
                            Tuple.Create(0.12, (ILoot)new ItemLoot("Ring of Divine Faith"))
                    ))));

        // Elder Masked Party God
        public static readonly Definition M_Elder_Masked_Party_God = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Blue Paradise")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Pink Passion Breeze")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Bahama Sunrise")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Lime Jungle Bay"))
                        ))
                    ));

        // Elder Mixcoatl the Masked God
        public static readonly Definition M_Elder_Mixcoatl_the_Masked_God = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 6, 0, 10,
                        Tuple.Create(0.4, (ILoot)new ItemLoot("Cracked Crystal Skull")),
                        Tuple.Create(0.5, (ILoot)new ItemLoot("Robe of the Tlatoani"))
                                    ))));

        // Elder Native Darkness Sprite
        public static readonly Definition M_Elder_Native_Darkness_Sprite = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.3, (ILoot) new ItemLoot("Ring of Dexterity")),
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Sprite Wand"))
                        )
                    ));

        // Elder Native Fire Sprite
        public static readonly Definition M_Elder_Native_Fire_Sprite = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) new TierLoot(5, ItemType.Weapon)),
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Sprite Wand"))
                        )
                    ));

        // Elder Native Ice Sprite
        public static readonly Definition M_Elder_Native_Ice_Sprite = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) new TierLoot(2, ItemType.Ability)),
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Sprite Wand"))
                        )
                    ));

        // Elder Native Magic Sprite
        public static readonly Definition M_Elder_Native_Magic_Sprite = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) new TierLoot(5, ItemType.Armor)),
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Sprite Wand"))
                        )
                    ));

        // Elder Native Nature Sprite
        public static readonly Definition M_Elder_Native_Nature_Sprite = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Sprite Wand"))
                        )
                    ));

        // Elder Native Sprite God
        public static readonly Definition M_Elder_Native_Sprite_God = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(1, CommonGodSoulBag),
                    Tuple.Create(360, new LootDef(0, 1, 0, 8,
                        Tuple.Create(PotProbability, (ILoot) new StatPotionLoot(StatPotion.Att))
                        ))
                    ));

        // Elder Pirate Admiral
        public static readonly Definition M_Elder_Pirate_Admiral = new Definition(null, null,
            new LootBehavior(
                            new LootDef(0, 1, 0, 8,
                                Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Armor)),
                                Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Ring)),
                                Tuple.Create(0.2, (ILoot)new TierLoot(2, ItemType.Weapon)),
                                Tuple.Create(0.1, (ILoot)new TierLoot(3, ItemType.Weapon))
                                ),
                                Tuple.Create(100, new LootDef(0, 1, 0, 2,
                                Tuple.Create(0.01, (ILoot)new ItemLoot("Pirate Rum"))
                           ))));

        // Elder Pirate Captain
        public static readonly Definition M_Elder_Pirate_Captain = new Definition(null, null,
            new LootBehavior(
                       new LootDef(0, 1, 0, 8,
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Armor)),
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Ring)),
                           Tuple.Create(0.2, (ILoot)new TierLoot(2, ItemType.Weapon)),
                           Tuple.Create(0.1, (ILoot)new TierLoot(3, ItemType.Weapon))
                           ),
                           Tuple.Create(100, new LootDef(0, 1, 0, 2,
                           Tuple.Create(0.01, (ILoot)new ItemLoot("Pirate Rum"))
                           ))));

        // Elder Pirate Commander
        public static readonly Definition M_Elder_Pirate_Commander = new Definition(null, null,
            new LootBehavior(
                       new LootDef(0, 1, 0, 8,
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Armor)),
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Ring)),
                           Tuple.Create(0.2, (ILoot)new TierLoot(2, ItemType.Weapon)),
                           Tuple.Create(0.1, (ILoot)new TierLoot(3, ItemType.Weapon))
                           ),
                           Tuple.Create(100, new LootDef(0, 1, 0, 2,
                           Tuple.Create(0.01, (ILoot)new ItemLoot("Pirate Rum"))
                           ))));

        // Elder Pirate Lieutenant
        public static readonly Definition M_Elder_Pirate_Lieutenant = new Definition(null, null,
            new LootBehavior(
                       new LootDef(0, 1, 0, 8,
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Armor)),
                           Tuple.Create(0.3, (ILoot)new TierLoot(1, ItemType.Ring)),
                           Tuple.Create(0.2, (ILoot)new TierLoot(2, ItemType.Weapon)),
                           Tuple.Create(0.1, (ILoot)new TierLoot(3, ItemType.Weapon))
                           ),
                           Tuple.Create(100, new LootDef(0, 1, 0, 2,
                           Tuple.Create(0.01, (ILoot)new ItemLoot("Pirate Rum"))
                           ))));

        // Elder Red Spider
        public static readonly Definition M_Elder_Red_Spider = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(8),
                Cooldown.Instance(1000, SimpleAttack.Instance(9)),
                Reproduce.Instance( T("Red Spider"), 3, 45000, 15)
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot)HpPotionLoot.Instance),
                        Tuple.Create(0.02, (ILoot)MpPotionLoot.Instance)
                        )
                    ));

        // Elder Red Spotted Den Spider
        public static readonly Definition M_Elder_Red_Spotted_Den_Spider = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.2, (ILoot)new ItemLoot("Healing Ichor"))
                        ))));

        // Elder Septavius the Ghost God
        public static readonly Definition M_Elder_Septavius_the_Ghost_God = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(800, new LootDef(0, 5, 1, 2,
                        Tuple.Create(0.001, (ILoot) new ItemLoot("Doom Bow")),
                        Tuple.Create(0.001, (ILoot)new ItemLoot("Seal of the Fallen Angel")),
                        Tuple.Create(0.02, (ILoot)new ItemLoot("Soul Mask")),
                        Tuple.Create(0.0009, (ILoot)new ItemLoot("Soul Tipped Dirk")),
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Wisdom")),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ring)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ring)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(7, ItemType.Weapon)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(8, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(3, ItemType.Ability)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(4, ItemType.Ability)),
                        Tuple.Create(0.01, (ILoot) new TierLoot(5, ItemType.Ability))
                        ))
                    ));

        // Elder Snakepit Guard
        public static readonly Definition M_Elder_Snakepit_Guard = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 2, 2, 8,
                            Tuple.Create(0.005, (ILoot) new ItemLoot("Wand of the Bulwark")),
                            Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Skin Armor")),
                            Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Skin Shield")),
                            Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Eye Ring")),
                            Tuple.Create(1.0, (ILoot) new StatPotionLoot(StatPotion.Spd)),
                            Tuple.Create(0.001, (ILoot) new StatPotionLoot(StatPotion.Def)),
                            Tuple.Create(0.2, (ILoot) new TierLoot(9, ItemType.Weapon)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(10, ItemType.Weapon)),
                            Tuple.Create(0.3, (ILoot) new TierLoot(8, ItemType.Armor)),
                            Tuple.Create(0.2, (ILoot) new TierLoot(9, ItemType.Armor)),
                            Tuple.Create(0.1, (ILoot) new TierLoot(10, ItemType.Armor))
                            ))));

        // Elder Stheno the Snake Queen
        public static readonly Definition M_Elder_Stheno_the_Snake_Queen = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 2, 8,
                        Tuple.Create(0.025, (ILoot)new ItemLoot("Potion of Max Speed")),
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Skin Armor")),
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Skin Shield")),
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Snake Eye Ring")),
                        Tuple.Create(0.1, (ILoot) new StatPotionLoot(StatPotion.Def)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(9, ItemType.Weapon)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(10, ItemType.Weapon)),
                        Tuple.Create(0.3, (ILoot) new TierLoot(8, ItemType.Armor)),
                        Tuple.Create(0.2, (ILoot) new TierLoot(9, ItemType.Armor)),
                        Tuple.Create(0.1, (ILoot) new TierLoot(10, ItemType.Armor))
                        ))));

        // Elder Thessal the Mermaid Goddess
        public static readonly Definition M_Elder_Thessal_the_Mermaid_Goddess = new Definition(null, null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 2, 5,
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Potion of Max Mana")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Scaled Robe")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Oceans Gift")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Idol of the Fish")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Large Blue Wave Cloth")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Small Blue Wave Cloth"))
                        ))));

        // Elder Tree
        public static readonly Definition M_Elder_Tree = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new State("idle",
                        HpLesser.Instance(12500, SetState.Instance("transition1"))
                        ),
                    new State("transition1",
                        Once.Instance(
                            new SimpleTaunt(
                                "I have lived for thousands of years. Prepare to meet the end of your short life!")),
                        StateOnce.Instance(new SetConditionEffectTimed(ConditionEffectIndex.Invulnerable, 2990)),
                        new QueuedBehavior(
                            Flashing.Instance(200, 0xFF00FF00)
                            ),
                        CooldownExact.Instance(3000, SetState.Instance("spawning"))
                        ),
                    new State("spawning",
                        StateOnce.Instance(SpawnMinionImmediate.Instance( T("Ent Minion"), 5, 10, 15)),
                        If.Instance(EntityLesserThan.Instance(20, 20, T("Ent Minion")),
                            SpawnMinion.Instance( T("Ent Minion"), 5, 1, 700, 1200)
                            ),
                        If.Instance(EntityLesserThan.Instance(50, 1, T("Ent Minion")),
                            SetState.Instance("transition2")
                            ),
                        CooldownExact.Instance(3000, MultiAttack.Instance(10, 20*(float) Math.PI/180, 7)),
                        CooldownExact.Instance(12000, SetState.Instance("transition2"))
                        ),
                    new State("transition2",
                        StateOnce.Instance(new SetConditionEffectTimed(ConditionEffectIndex.Invulnerable, 2990)),
                        new QueuedBehavior(
                            Flashing.Instance(200, 0xFF00FF00)
                            ),
                        CooldownExact.Instance(3000, SetState.Instance("roots"))
                        ),
                    new State("roots",
                        Cooldown.Instance(100, SpawnRoot.Instance( T("Elder Tree Roots"), 10, 1f)),
                        CooldownExact.Instance(2000, MultiAttack.Instance(10, 20*(float) Math.PI/180, 7)),
                        CooldownExact.Instance(16000, SetState.Instance("transition3"))
                        ),
                    new State("transition3",
                        StateOnce.Instance(new SetConditionEffectTimed(ConditionEffectIndex.Invulnerable, 2990)),
                        new QueuedBehavior(
                            Flashing.Instance(200, 0xFF00FF00)
                            ),
                        CooldownExact.Instance(3000, SetState.Instance("attack"))
                        ),
                    new State("attack",
                        new QueuedBehavior(
                            CooldownExact.Instance(1000, MultiAttack.Instance(10, 20*(float) Math.PI/180, 7)),
                            CooldownExact.Instance(1000, RingAttack.Instance(14))
                            ),
                        CooldownExact.Instance(12000, SetState.Instance("transition1"))
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(500, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.9, (ILoot) new ItemLoot("Potion of Speed")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Potion of Vitality")),
                        Tuple.Create(0.05, (ILoot) new ItemLoot("Staff of Natural Essence"))
                        ))));

        // Elder Tree Roots
        public static readonly Definition M_Elder_Tree_Roots = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    CooldownExact.Instance(100, RingAttack.Instance(8))
                    ),
                new QueuedBehavior(
                    RingAttack.Instance(8, 0, 0, 1),
                    CooldownExact.Instance(75, SetAltTexture.Instance(1)),
                    CooldownExact.Instance(75, SetAltTexture.Instance(2)),
                    CooldownExact.Instance(75, SetAltTexture.Instance(3)),
                    CooldownExact.Instance(3000, SetAltTexture.Instance(2)),
                    CooldownExact.Instance(75, SetAltTexture.Instance(1)),
                    CooldownExact.Instance(75, SetAltTexture.Instance(0)),
                    CooldownExact.Instance(75, Despawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.1, (ILoot) HpPotionLoot.Instance)
                        )
                    ));

        // Elder Yellow Python
        public static readonly Definition M_Elder_Yellow_Python = new Definition(null, null,
            new LootBehavior(
                    new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Snake Oil")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Ring of Speed")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Ring of Vitality"))
                        )));

        // Ent
        public static readonly Definition M_Ent = new Definition(
            new Behavior[] {
                Chasing.Instance(1f, 10, 0, null),
                Cooldown.Instance(1000,
                    IfNot.Instance(
                        SimpleAttack.Instance(10),
                        RingAttack.Instance(5)
                        )
                    ),
                new RunBehaviors(
                    new QueuedBehavior(
                        CooldownExact.Instance(5000),
                        Timed.Instance(2000, False.Instance(
                            new RunBehaviors(
                                SetSize.Instance(140),
                                Flashing.Instance(500, 0xff00ff00)
                                )
                            )),
                        CooldownExact.Instance(5000),
                        Timed.Instance(2000, False.Instance(
                            new RunBehaviors(
                                SetSize.Instance(160),
                                Flashing.Instance(500, 0xff00ff00)
                                )
                            )),
                        CooldownExact.Instance(5000),
                        Timed.Instance(2000, False.Instance(
                            new RunBehaviors(
                                SetSize.Instance(180),
                                Flashing.Instance(500, 0xff00ff00)
                                )
                            )),
                        CooldownExact.Instance(5000),
                        Timed.Instance(2000, False.Instance(
                            new RunBehaviors(
                                SetSize.Instance(200),
                                Flashing.Instance(500, 0xff00ff00)
                                )
                            ))
                        ),
                    new QueuedBehavior(
                        CooldownExact.Instance(90000),
                        Despawn.Instance
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot) new ItemLoot("Tincture of Dexterity"))
                            ))
                        ));

        // Ent Ancient
        public static readonly Definition M_Ent_Ancient = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    IfGreater.Instance(-1, 1,
                        IfEqual.Instance(-1, 3,
                            NullBehavior.Instance,
                            SmoothWandering.Instance(1.5f, 3f)
                            ),
                        SmoothWandering.Instance(1.5f, 2f)
                        ),
                    SmoothWandering.Instance(1.5f, 2f)
                    ),
                new RunBehaviors(
                    IfEqual.Instance(-1, 1,
                        new QueuedBehavior(
                            CooldownExact.Instance(2000),
                            new SetKey(-1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invincible)),
                            Flashing.Instance(500, 0xff0000ff),
                            Cooldown.Instance(500, MultiAttack.Instance(10, (float) Math.PI, 2, 0*(float) Math.PI/180)),
                            Cooldown.Instance(750, MultiAttack.Instance(10, (float) Math.PI, 2, 90*(float) Math.PI/180)),
                            new QueuedBehavior(
                                CooldownExact.Instance(6000),
                                new SetKey(-1, 3)
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invincible),
                            new QueuedBehavior(
                                CooldownExact.Instance(3000),
                                new Transmute( T("Actual Ent Ancient"))
                                ),
                            Once.Instance(new RunBehaviors(
                                DamageLesserEqual.Instance(4500,
                                    new RunBehaviors(
                                        new SimpleTaunt("Mmm? Did you say something, mortal?"),
                                        new SetKey(-2, 0)
                                        ),
                                    DamageLesserEqual.Instance(14400,
                                        new RunBehaviors(
                                            new SimpleTaunt("It will be trivial to dispose of you."),
                                            SpawnMinionImmediate.Instance( T("Greater Nature Sprite"), 3, 1, 1),
                                            SpawnMinionImmediate.Instance( T("Ent"), 3, 2, 2),
                                            new SetKey(-2, 0)
                                            ),
                                        DamageLesserEqual.Instance(37500,
                                            new RunBehaviors(
                                                new SimpleTaunt("Little flies, little flies... we will swat you."),
                                                SpawnMinionImmediate.Instance( T("Greater Nature Sprite"), 3, 3, 3),
                                                SpawnMinionImmediate.Instance( T("Ent"), 3, 5, 5),
                                                new SetKey(-2, 0)
                                                ),
                                            new RunBehaviors(
                                                new SimpleTaunt("You are many, yet the sum of your years is nothing."),
                                                SpawnMinionImmediate.Instance( T("Greater Nature Sprite"), 3, 6, 6),
                                                SpawnMinionImmediate.Instance( T("Ent"), 3, 11, 11),
                                                new SetKey(-2, 0)
                                                )
                                            )
                                        )
                                    )
                                ))
                            )
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnHit(
                        Once.Instance(
                            new RunBehaviors(
                                new SimpleTaunt("Uhh. So... sleepy..."),
                                new SetKey(-1, 1),
                                SetConditionEffect.Instance(ConditionEffectIndex.Invincible)
                                )
                            )
                        )
                },
            null);

        // Ent Minion
        public static readonly Definition M_Ent_Minion = new Definition(
            new Behavior[] {
                Chasing.Instance(5, 15, 1, null),
                SimpleWandering.Instance(4),
                Cooldown.Instance(2500, RingAttack.Instance(10))
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.05, (ILoot) HpPotionLoot.Instance)
                        )
                    ));

        // Ent Sapling
        public static readonly Definition M_Ent_Sapling = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5.5f, 10, 8, T("Actual Ent Ancient")),
                    SimpleWandering.Instance(5.5f)
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Evil Chicken
        public static readonly Definition M_Evil_Chicken = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(3)
            },
            null,
            null);

        // Evil Chicken God
        public static readonly Definition M_Evil_Chicken_God = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(4, 5, 3, null), SimpleWandering.Instance(3)),
                SpawnMinion.Instance( T("Evil Chicken Minion"), 5, 3, 2000, 5000)
            },
            null,
            null);

        // Evil Chicken Minion
        public static readonly Definition M_Evil_Chicken_Minion = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(4, 5, 1, T("Evil Chicken God")), SimpleWandering.Instance(3)),
                NullBehavior.Instance
            },
            null,
            null);

        // Fire Golem
        public static readonly Definition M_Fire_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(10, 7, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new RunBehaviors(
                    Rand.Instance(
                        Cooldown.Instance(1000, MultiAttack.Instance(10, 15*(float) Math.PI/180, 3, 0)),
                        Cooldown.Instance(1000, SimpleAttack.Instance(10, 1))
                        ),
                    Once.Instance(GolemSatelliteSpawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.025, (ILoot) new TierLoot(4, ItemType.Armor)),
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance)
                        )
                    ));

        // Ghost King
        public static readonly Definition M_Ghost_King = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    IfGreater.Instance(-1, 2,
                        NullBehavior.Instance,
                        new QueuedBehavior(
                            Not.Instance(ReturnSpawn.Instance(4)),
                            False.Instance(SmoothWandering.Instance(1.5f, 3))
                            )
                        ),
                    new QueuedBehavior(
                        AngleMove.Instance(4, 180*(float) Math.PI/180, 6),
                        AngleMove.Instance(4, 0*(float) Math.PI/180, 6)
                        )
                    ),
                new RunBehaviors(
                    IfEqual.Instance(-1, 1,
                        new QueuedBehavior(
                            CooldownExact.Instance(2000),
                            new SetKey(-1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            Flashing.Instance(200, 0xff00ff00),
                            Cooldown.Instance(1000, MultiAttack.Instance(10, 30*(float) Math.PI/180, 4)),
                            new QueuedBehavior(
                                CooldownExact.Instance(200),
                                SetSize.Instance(120),
                                CooldownExact.Instance(200),
                                SetSize.Instance(140),
                                CooldownExact.Instance(3000),
                                new SetKey(-1, 3)
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            new SetKey(-1, 4),
                            Once.Instance(new RunBehaviors(
                                Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                                new SimpleTaunt("Aye, let's be miserable together"),
                                DamageLesserEqual.Instance(4500,
                                    new RunBehaviors(
                                        new SimpleTaunt("Just you? I guess I don't have any friends to play with."),
                                        new SetKey(-2, 0)
                                        ),
                                    DamageLesserEqual.Instance(14400,
                                        new RunBehaviors(
                                            new SimpleTaunt("Such a small party."),
                                            new SetKey(-2, 1)
                                            ),
                                        DamageLesserEqual.Instance(37500,
                                            new RunBehaviors(
                                                new SimpleTaunt("There's a MOB of you."),
                                                new SetKey(-2, 2)
                                                ),
                                            new RunBehaviors(
                                                new SimpleTaunt("What a HUGE MOB!"),
                                                new SetKey(-2, 3)
                                                )
                                            )
                                        )
                                    )
                                ))
                            )
                        ),
                    IfEqual.Instance(-2, 0, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Ghost Master")),
                            TossEnemy.Instance(72*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(216*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 5, T("Small Ghost")),
                            CooldownExact.Instance(3000),
                            new Transmute( T("Actual Ghost King"))
                            )
                        ),
                    IfEqual.Instance(-2, 1, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Medium Ghost")),
                            TossEnemy.Instance(72*(float) Math.PI/180, 5, T("Medium Ghost")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 5, T("Medium Ghost")),
                            TossEnemy.Instance(216*(float) Math.PI/180, 5, T("Medium Ghost")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 5, T("Medium Ghost")),
                            CooldownExact.Instance(5000),
                            EntityGroupLesserThan.Instance(15, 2, "Ghosts"),
                            CooldownExact.Instance(3000),
                            new SimpleTaunt("Misery loves company!"),
                            new SetKey(-2, 4)
                            )
                        ),
                    IfEqual.Instance(-2, 2, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Small Ghost")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(5000),
                            EntityGroupLesserThan.Instance(15, 2, "Ghosts"),
                            CooldownExact.Instance(3000),
                            new SimpleTaunt("Misery loves company!"),
                            new SetKey(-2, 5)
                            )
                        ),
                    IfEqual.Instance(-2, 3, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Small Ghost")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(5000),
                            EntityGroupLesserThan.Instance(15, 2, "Ghosts"),
                            CooldownExact.Instance(3000),
                            new SimpleTaunt("I feel almost manic!"),
                            new SetKey(-2, 6)
                            )
                        ),
                    IfEqual.Instance(-2, 4, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Ghost Master")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(3000),
                            new Transmute( T("Actual Ghost King"))
                            )
                        ),
                    IfEqual.Instance(-2, 5, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Ghost Master")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(1000),
                            TossEnemy.Instance(0, 5, T("Large Ghost")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(3000),
                            new Transmute( T("Actual Ghost King"))
                            )
                        ),
                    IfEqual.Instance(-2, 6, 
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Small Ghost")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Small Ghost")),
                            CooldownExact.Instance(1000),
                            TossEnemy.Instance(0, 5, T("Ghost Master")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Small Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(1000),
                            TossEnemy.Instance(0, 5, T("Large Ghost")),
                            TossEnemy.Instance(60*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(180*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Large Ghost")),
                            TossEnemy.Instance(300*(float) Math.PI/180, 5, T("Large Ghost")),
                            CooldownExact.Instance(3000),
                            new Transmute( T("Actual Ghost King"))
                            )
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnHit(
                        Once.Instance(
                            new RunBehaviors(
                                new SimpleTaunt("No corporeal creature can kill my sorrow"),
                                new SetKey(-1, 1),
                                SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)
                                )
                            )
                        )
                },
            null);

        // Ghost Master
        public static readonly Definition M_Ghost_Master = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    IfEqual.Instance(-1, 0,
                        new RunBehaviors( 
                            HpLesser.Instance(100000 - 1000 - 4000,
                                new SetKey(-1, 1)
                                ),
                            new QueuedBehavior(
                                SetSize.Instance(120),
                                CooldownExact.Instance(200),
                                SetSize.Instance(140),
                                CooldownExact.Instance(200),
                                Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                                False.Instance(NullBehavior.Instance)
                                ),
                            new QueuedBehavior(
                                SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                                Timed.Instance(1500, False.Instance(
                                    IfNot.Instance(
                                        ChasingGroup.Instance(20, 50, 15, "Heros"),
                                        SimpleWandering.Instance(20, 3f)
                                        )
                                    )),
                                UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                                Timed.Instance(5000,
                                    False.Instance(Cooldown.Instance(250,
                                        RingAttack.Instance(4, offset: 45*(float) Math.PI/180))))
                                )
                            ),
                        IfEqual.Instance(-1, 1,
                            new RunBehaviors( 
                                HpLesser.Instance(100000 - 1000 - 4000 - 8000,
                                    new SetKey(-1, 2)
                                    ),
                                new QueuedBehavior(
                                    SetSize.Instance(160),
                                    CooldownExact.Instance(200),
                                    SetSize.Instance(180),
                                    CooldownExact.Instance(200),
                                    Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                                    False.Instance(NullBehavior.Instance)
                                    ),
                                new QueuedBehavior(
                                    SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                                    Timed.Instance(1500, False.Instance(
                                        IfNot.Instance(
                                            ChasingGroup.Instance(20, 50, 15, "Heros"),
                                            SimpleWandering.Instance(20, 3f)
                                            )
                                        )),
                                    UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                                    Timed.Instance(5000, False.Instance(Cooldown.Instance(250, RingAttack.Instance(8))))
                                    )
                                ),
                            new QueuedBehavior( 
                                new SimpleTaunt("Your secret soul master is dying, Your Majesty"),
                                OrderEntity.Instance(100, T("Actual Ghost King"),
                                    new RunBehaviors(
                                        Rand.Instance(
                                            new RunBehaviors(
                                                new SimpleTaunt(
                                                    "I feel my flesh again! For the first time in a 1000 years I LIVE!"),
                                                new SimpleTaunt("Will you release me?")
                                                ),
                                            new SimpleTaunt("You have sapped my energy. A curse on you!")
                                            ),
                                        new SimpleTaunt("I am still very alone"),
                                        SetSize.Instance(100),
                                        new SetKey(-1, 0)
                                        )
                                    ),
                                CooldownExact.Instance(2000),
                                new SimpleTaunt("I cannot live with my betrayal..."),
                                RingAttack.Instance(8),
                                Die.Instance
                                )
                            )
                        ),
                    new RunBehaviors( 
                        HpLesser.Instance(100000 - 1000,
                            new SetKey(-1, 0)
                            ),
                        new QueuedBehavior(
                            Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                            False.Instance(NullBehavior.Instance)
                            ),
                        new QueuedBehavior(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(1500, False.Instance(
                                IfNot.Instance(
                                    ChasingGroup.Instance(20, 50, 15, "Heros"),
                                    SimpleWandering.Instance(20, 3f)
                                    )
                                )),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(5000, False.Instance(Cooldown.Instance(250, RingAttack.Instance(4))))
                            )
                        )
                    )
            },
            null,
            null);

        // Giant Herding Sheep
        public static readonly Definition M_Giant_Herding_Sheep = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    RandomDelay.Instance(2500, 7500),
                    SimpleWandering.Instance(2, 1)
                    ),
                new RunBehaviors(
                    MaintainDist.Instance(2, 3, 3, null),
                    Cooldown.Instance(1000,
                        Rand.Instance(
                            new RandomTaunt(0.001, "baa"),
                            new RandomTaunt(0.001, "baa baa")
                            )
                        ),
                    CooldownExact.Instance(200,
                        If.Instance(CheckRegion.Instance(TileRegion.Enemy),
                            new RunBehaviors(
                                WorldEvent.Instance("sheep-g"),
                                Despawn.Instance
                                )
                            )
                        )
                    )
            },
            null,
            null);

        // Gray Satellite 1
        public static readonly Definition M_Gray_Satellite_1 = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(1f, 10, "Golem Satellites"),
                new RunBehaviors(
                    Cooldown.Instance(500, SimpleAttack.Instance(5)),
                    GolemSatellites.Instance
                    )
            },
            null,
            null);

        // Gray Satellite 2
        public static readonly Definition M_Gray_Satellite_2 = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(1f, 10, "Golem Satellites"),
                new RunBehaviors(
                    Cooldown.Instance(500, SimpleAttack.Instance(5)),
                    GolemSatellites.Instance
                    )
            },
            null,
            null);

        // Gray Satellite 3
        public static readonly Definition M_Gray_Satellite_3 = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(1f, 10, "Golem Satellites"),
                new RunBehaviors(
                    Cooldown.Instance(500, SimpleAttack.Instance(5)),
                    GolemSatellites.Instance
                    )
            },
            null,
            null);

        // Greater Nature Sprite
        public static readonly Definition M_Greater_Nature_Sprite = new Definition(
            new Behavior[] {
                If.Instance(
                    WithinSpawn.Instance(11),
                    Circling.Instance(4, 10, 15, null),
                    ReturnSpawn.Instance(15)
                    ),
                new RunBehaviors(
                    Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                    Cooldown.Instance(1000, MultiAttack.Instance(10, 10*(float) Math.PI/180, 4)),
                    new QueuedBehavior(
                        CooldownExact.Instance(90000),
                        Despawn.Instance
                        ),
                    Reproduce.Instance( T("Ent"), 5, 3000)
                    )
            },
            null,
            null);

        // Green Dragon God
        public static readonly Definition M_Green_Dragon_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    IfExist.Instance(-1, NullBehavior.Instance,
                        new RunBehaviors(
                            new QueuedBehavior(
                                CooldownExact.Instance(400)
                                ),
                            SetAltTexture.Instance(1),
                            new QueuedBehavior(HpLesserPercent.Instance(0.99f, new SetKey(-1, 1)))
                            )
                        ),
                    IfEqual.Instance(-1, 1,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Once.Instance(TossEnemy.Instance(0*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(45*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(90*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(135*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(180*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Once.Instance(TossEnemy.Instance(225*(float) Math.PI/180, 4, T("NM Green Dragon Shield"))),
                            Cooldown.Instance(500, MultiAttack.Instance(12, 10*(float) Math.PI/180, 7, 0, 6)),
                            Cooldown.Instance(600, MultiAttack.Instance(12, 10*(float) Math.PI/180, 4, 0, 1)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 1, 0, 3)),
                            new QueuedBehavior(EntityLesserThan.Instance(5, 0, T("NM Green Dragon Shield")),
                                new SetKey(-1, 2)
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Chasing.Instance(3, 11, 1, null),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, 2)),
                            Cooldown.Instance(800, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 3f, 3)),
                            Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 3, 6f, 4)),
                            Cooldown.Instance(600, MultiAttack.Instance(300, 20*(float) Math.PI/360, 1, 0, 1)),
                            Cooldown.Instance(850, MultiAttack.Instance(300, 20*(float) Math.PI/360, 15, 0, 7)),
                            new QueuedBehavior(Timed.Instance(30000, new SetKey(-1, 1)))
                            ))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 2,
                        Tuple.Create(0.025, (ILoot) new ItemLoot("Leaf Dragon Hide Armor")),
                            Tuple.Create(0.03, (ILoot)new ItemLoot("Leaf Bow")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Green Dragon Gods Helm")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Scroll of Zeal")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Magical Powder")),
                            Tuple.Create(0.05, (ILoot)new ItemLoot("Phoenix Feather")),
                            Tuple.Create(0.03, (ILoot)new ItemLoot("Shattered Amulet")),
                            Tuple.Create(0.02, (ILoot)new ItemLoot("Eternal Elements")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Large Vine Cloth")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Small Vine Cloth")),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Def)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Vit)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Wis)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Dex)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Att)),
                        Tuple.Create(0.5, (ILoot) new StatPotionLoot(StatPotion.Spd))
                        ))));

        // Green Forest Wisp
        public static readonly Definition M_Green_Forest_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new RunBehaviors(
                        Cooldown.Instance(2000, PredictiveRingAttack.Instance(5, 1, 10, projectileIndex: 0)),
                        Once.Instance(new SetKey(-1, 1))
                        ),
                    IfEqual.Instance(-1, 1,
                        SmoothWandering.Instance(8f, 2)
                        ),
                    IfEqual.Instance(-1, 2,
                        Chasing.Instance(3, 30, 2, null)
                        )
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance)
                        )
                    ));

        // Green Guardian Wisp
        public static readonly Definition M_Green_Guardian_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Cooldown.Instance(2000,
                        MultiAttack.Instance(15, 40*(float) Math.PI/360, 3, 180*(float) Math.PI/180, projectileIndex: 0)),
                    Cooldown.Instance(1200, PredictiveMultiAttack.Instance(15, 2*(float) Math.PI/360, 4, 5, 1)),
                    Once.Instance(new SetKey(-1, 1)),
                    IfEqual.Instance(-1, 1,
                        Circling.Instance(2, 10, 5, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 1,
                        Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable))
                        ),
                    IfEqual.Instance(-1, 2,
                        Circling.Instance(4, 20, 3, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Armored))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            Flashing.Instance(100, 0xffff0000),
                            SmoothWandering.Instance(1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new QueuedBehavior(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invincible)),
                            CooldownExact.Instance(1500),
                            RingAttack.Instance(8, 0, 0, projectileIndex: 0),
                            CooldownExact.Instance(100),
                            RingAttack.Instance(8, 0, 40*(float) Math.PI/180, 1),
                            Despawn.Instance
                            )
                        ),
                    If.Instance(IsEntityNotPresent.Instance(21, T("Wisp Queen")),
                        new SetKey(-1, 3)
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnDeath(
                        IfEqual.Instance(-1, 2,
                            new Transmute( T("Blue Guardian Wisp"), 1, 1)
                            )
                        )
                },
            new LootBehavior(
                    new LootDef(0, 2, 0, 5,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Dexterity")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Life")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Mana"))
                        )
                    ));

        // Green Satellite
        public static readonly Definition M_Green_Satellite = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(3, 5, "Golems"),
                GolemSatellites.Instance
            },
            null,
            null);

        // Haunted Spirit
        public static readonly Definition M_Haunted_Spirit = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    SimpleWandering.Instance(10f),
                    NullBehavior.Instance
                    ),
                new RunBehaviors(
                    new QueuedBehavior(
                        new SetKey(-1, 1),
                        SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                        Cooldown.Instance(2500),
                        new RemoveKey(-1),
                        UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                        Cooldown.Instance(1500)
                        ),
                    Cooldown.Instance(1000,
                        Rand.Instance(
                            new RandomTaunt(0.01, "Hungry..."),
                            new RandomTaunt(0.01, "XxxXxxxXxXxXxxx...")
                            )
                        ),
                    new QueuedBehavior(
                        SimpleAttack.Instance(10),
                        CooldownExact.Instance(200),
                        MultiAttack.Instance(10, 40*(float) Math.PI/180, 3),
                        CooldownExact.Instance(200),
                        SimpleAttack.Instance(10),
                        CooldownExact.Instance(200),
                        MultiAttack.Instance(10, 40*(float) Math.PI/180, 3),
                        CooldownExact.Instance(200),
                        SimpleAttack.Instance(10),
                        CooldownExact.Instance(200),
                        MultiAttack.Instance(10, 40*(float) Math.PI/180, 3),
                        CooldownExact.Instance(200),
                        SimpleAttack.Instance(10),
                        CooldownExact.Instance(200),
                        MultiAttack.Instance(10, 40*(float) Math.PI/180, 3),
                        CooldownExact.Instance(2000)
                        ),
                    new QueuedBehavior(
                        new SetKey(-1, 1),
                        Cooldown.Instance(5000),
                        new RemoveKey(-1),
                        Cooldown.Instance(1000)
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Tincture of Defense")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Tincture of Life")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Tincture of Mana"))
                        ))
                    ));

        // Hell Hound
        public static readonly Definition M_Hell_Hound = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(11, 200, 0, null), SimpleWandering.Instance(4)),
                Cooldown.Instance(2500, SimpleAttack.Instance(3))
            },
            null,
            null);

        // Herding Sheep
        public static readonly Definition M_Herding_Sheep = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    RandomDelay.Instance(2500, 7500),
                    SimpleWandering.Instance(2, 2)
                    ),
                new RunBehaviors(
                    MaintainDist.Instance(5, 6, 6, null),
                    Cooldown.Instance(1000,
                        Rand.Instance(
                            new RandomTaunt(0.001, "baa"),
                            new RandomTaunt(0.001, "baa baa")
                            )
                        ),
                    CooldownExact.Instance(200,
                        If.Instance(CheckRegion.Instance(TileRegion.Enemy),
                            new RunBehaviors(
                                WorldEvent.Instance("sheep"),
                                Despawn.Instance
                                )
                            )
                        )
                    )
            },
            null,
            null);

        // Imp
        public static readonly Definition M_Imp = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(7f),
                Cooldown.Instance(250, SimpleAttack.Instance(10))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Missile Wand")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Serpentine Staff")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Fire Bow")),
                            Tuple.Create(0.0001, (ILoot)new ItemLoot("Large Demonic Cloth")),
                            Tuple.Create(0.0001, (ILoot)new ItemLoot("Small Demonic Cloth")),
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance)
                        ))
                    ));

        // Jackal Priest
        public static readonly Definition M_Jackal_Priest = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(12, 9, 6, T("Jackal Priest")),
                    Chasing.Instance(6.5f, 8, 1, null)
                    ),
                Cooldown.Instance(600, SimpleAttack.Instance(10, projectileIndex: 0)),
                Cooldown.Instance(1000, RingAttack.Instance(5, 10, 0, 1)
                    )
            },
            null,
            new LootBehavior(
                        new LootDef(0, 2, 0, 8,
                            Tuple.Create(0.0001, (ILoot) HpPotionLoot.Instance)
                            )));

        // Kitchen Guard
        public static readonly Definition M_Kitchen_Guard = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(6, 8, 6, null), SimpleWandering.Instance(4)),
                Cooldown.Instance(1000, SimpleAttack.Instance(8))
            },
            null,
            null);

        // Large Ghost
        public static readonly Definition M_Large_Ghost = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new QueuedBehavior(
                        SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                        SetSize.Instance(160),
                        CooldownExact.Instance(200),
                        SetSize.Instance(180),
                        CooldownExact.Instance(200),
                        False.Instance(new QueuedBehavior(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(1500, False.Instance(
                                IfNot.Instance(
                                    ChasingGroup.Instance(20, 50, 15, "Heros"),
                                    SimpleWandering.Instance(20, 3f)
                                    )
                                )),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(5000, False.Instance(
                                new RunBehaviors(
                                    Cooldown.Instance(1000,
                                        new RandomTaunt(0.01, "Only the Secret Ghost Master can kill the King")),
                                    Cooldown.Instance(250, RingAttack.Instance(8))
                                    )
                                ))
                            ))
                        ),
                    new QueuedBehavior(
                        Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                        False.Instance(NullBehavior.Instance)
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnDeath(
                        If.Instance(
                            IsEntityNotPresent.Instance(15, T("Actual Ghost King")),
                            new Transmute( T("Imp"), 2, 2)
                            )
                        )
                },
            null);

        // Lich
        public static readonly Definition M_Lich = new Definition(
            new Behavior[] {
                IfExist.Instance(-1,
                    IfGreater.Instance(-1, 2,
                        NullBehavior.Instance,
                        SmoothWandering.Instance(1.5f, 3f)
                        ),
                    SmoothWandering.Instance(1.5f, 3f)
                    ),
                new RunBehaviors(
                    IfEqual.Instance(-1, 1,
                        new QueuedBehavior(
                            CooldownExact.Instance(2000),
                            new SetKey(-1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invincible)),
                            Flashing.Instance(200, 0xff00ff00),
                            new QueuedBehavior(
                                MultiAttack.Instance(10, 120*(float) Math.PI/180, 3, projectileIndex: 1),
                                CooldownExact.Instance(200),
                                MultiAttack.Instance(10, 120*(float) Math.PI/180, 3, projectileIndex: 1),
                                CooldownExact.Instance(1800)
                                ),
                            new QueuedBehavior(
                                CooldownExact.Instance(6000),
                                new SetKey(-1, 3)
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            new SetKey(-1, 4),
                            Once.Instance(new RunBehaviors(
                                new SimpleTaunt("Time to meet your future brothers and sisters..."),
                                DamageLesserEqual.Instance(4500,
                                    new RunBehaviors(
                                        new SimpleTaunt("...It's a small family, but you'll enjoy being part of it!"),
                                        new SetKey(-2, 0)
                                        ),
                                    DamageLesserEqual.Instance(14400,
                                        new RunBehaviors(
                                            new SimpleTaunt("...and there's more where they came from!"),
                                            new SetKey(-2, 1)
                                            ),
                                        DamageLesserEqual.Instance(37500,
                                            new RunBehaviors(
                                                new SimpleTaunt("...there's a lot of them! Hahaha!!"),
                                                new SetKey(-2, 2)
                                                ),
                                            new RunBehaviors(
                                                new SimpleTaunt("... there's an ARMY of them! HahaHahaaaa!!!"),
                                                new SetKey(-2, 3)
                                                )
                                            )
                                        )
                                    )
                                ))
                            )
                        ),
                    IfEqual.Instance(-2, 0,
                        new QueuedBehavior(
                            CooldownExact.Instance(3000),
                            new Transmute( T("Actual Lich"))
                            )
                        ),
                    IfEqual.Instance(-2, 1,
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Phylactery Bearer")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Phylactery Bearer")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Phylactery Bearer")),
                            TossEnemy.Instance(0, 5, T("Haunted Spirit")),
                            CooldownExact.Instance(6000),
                            new Transmute( T("Actual Lich"))
                            )
                        ),
                    IfEqual.Instance(-2, 2,
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(72*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(216*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(0, 4, T("Haunted Spirit")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 4, T("Haunted Spirit")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 4, T("Haunted Spirit")),
                            CooldownExact.Instance(6000),
                            new Transmute( T("Actual Lich"))
                            )
                        ),
                    IfEqual.Instance(-2, 3,
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(72*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(216*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 4, T("Phylactery Bearer")),
                            TossEnemy.Instance(0, 4, T("Haunted Spirit")),
                            TossEnemy.Instance(144*(float) Math.PI/180, 4, T("Haunted Spirit")),
                            TossEnemy.Instance(288*(float) Math.PI/180, 4, T("Haunted Spirit")),
                            CooldownExact.Instance(5000),
                            EntityLesserThan.Instance(10, 4, T("Phylactery Bearer")),
                            CooldownExact.Instance(3000),
                            new SimpleTaunt("My minions have stolen your life force and fed it to me!!"),
                            new SetKey(-2, 4)
                            )
                        ),
                    IfEqual.Instance(-2, 4,
                        new QueuedBehavior(
                            TossEnemy.Instance(0, 5, T("Phylactery Bearer")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 5, T("Phylactery Bearer")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 5, T("Phylactery Bearer")),
                            CooldownExact.Instance(6000),
                            new Transmute( T("Actual Lich"))
                            )
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnHit(
                        Once.Instance(
                            new RunBehaviors(
                                new SimpleTaunt("New recruits for my undead army? How delightful!"),
                                new SetKey(-1, 1),
                                SetConditionEffect.Instance(ConditionEffectIndex.Invincible)
                                )
                            )
                        )
                },
            null);

        // Mad Gas Controller
        public static readonly Definition M_Mad_Gas_Controller = new Definition(
            new Behavior[] {
                HpGreaterEqual.Instance(50000,
                    new RunBehaviors(
                        Cooldown.Instance(500, RingAttack.Instance(10, 0, 5, projectileIndex: 0)),
                        Cooldown.Instance(500, RingAttack.Instance(8, 0, 5, 1)),
                        Cooldown.Instance(1000,
                            If.Instance(
                                EntityGroupLesserThan.Instance(20, 4, "Bigsheep"),
                                Rand.Instance(
                                    TossEnemy.Instance(0, 5, T("Red Gas Spawner LR"))
                                    )
                                )
                            )
                        )),
                If.Instance(
                    And.Instance(HpLesser.Instance(50000, NullBehavior.Instance),
                        HpGreaterEqual.Instance(25000, NullBehavior.Instance)),
                    new RunBehaviors(
                        Cooldown.Instance(15000, RingAttack.Instance(20, 0, 5, 2)),
                        Cooldown.Instance(1000, ThrowAttack.Instance(4, 10, 125)),
                        Cooldown.Instance(1000, MultiAttack.Instance(25, 10*(float) Math.PI/180, 3, 0, 3)),
                        Cooldown.Instance(1000,
                            If.Instance(
                                EntityGroupLesserThan.Instance(20, 4, "Bigsheep"),
                                Rand.Instance(
                                    TossEnemy.Instance(0, 5, T("Red Gas Spawner LR"))
                                    ))))),
                HpLesser.Instance(25000, new RunBehaviors(
                    Flashing.Instance(5000, 0xffff3333),
                    Cooldown.Instance(15000, RingAttack.Instance(30, 0, 5, 2)),
                    Cooldown.Instance(500, ThrowAttack.Instance(4, 10, 100)),
                    Cooldown.Instance(500, RingAttack.Instance(10, 0, 5, projectileIndex: 0)),
                    Cooldown.Instance(500, RingAttack.Instance(8, 0, 5, 1)),
                    OrderAllEntity.Instance(20, T("Red Gas Spawner LR"), new Transmute( T("Red Gas Spawner UL"))
                        ),
                    OrderAllEntity.Instance(20, T("Red Gas Spawner LL"), new Transmute( T("Red Gas Spawner UR"))
                        )))
            },
            null,
            new LootBehavior(LootDef.Empty,
                            Tuple.Create(100, new LootDef(0, 3, 0, 8,
                                Tuple.Create(0.01, (ILoot) new ItemLoot("Orb of Conflict")),
                                Tuple.Create(0.01, (ILoot) new TierLoot(11, ItemType.Weapon)),
                                Tuple.Create(0.01, (ILoot) new TierLoot(11, ItemType.Armor)),
                                Tuple.Create(0.01, (ILoot) new TierLoot(5, ItemType.Ring)),
                                Tuple.Create(0.02, (ILoot) new TierLoot(10, ItemType.Weapon)),
                                Tuple.Create(0.02, (ILoot) new TierLoot(10, ItemType.Armor)),
                                Tuple.Create(0.03, (ILoot) new TierLoot(9, ItemType.Weapon)),
                                Tuple.Create(0.03, (ILoot) new TierLoot(5, ItemType.Ability)),
                                Tuple.Create(0.03, (ILoot) new TierLoot(9, ItemType.Armor)),
                                Tuple.Create(1.0, (ILoot) new StatPotionsLoot(1, 2)),
                                Tuple.Create(0.05, (ILoot) new TierLoot(4, ItemType.Ring)),
                                Tuple.Create(0.1, (ILoot) new TierLoot(4, ItemType.Ability)),
                                Tuple.Create(0.1, (ILoot) new TierLoot(8, ItemType.Armor)),
                                Tuple.Create(0.2, (ILoot) new TierLoot(8, ItemType.Weapon)),
                                Tuple.Create(0.2, (ILoot) new TierLoot(7, ItemType.Armor)),
                                Tuple.Create(0.2, (ILoot) new TierLoot(3, ItemType.Ring))
                                ))
                            ));

        // Medium Ghost
        public static readonly Definition M_Medium_Ghost = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new QueuedBehavior(
                        SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                        SetSize.Instance(120),
                        CooldownExact.Instance(200),
                        SetSize.Instance(140),
                        CooldownExact.Instance(200),
                        False.Instance(new QueuedBehavior(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(1500, False.Instance(
                                IfNot.Instance(
                                    ChasingGroup.Instance(20, 50, 15, "Heros"),
                                    SimpleWandering.Instance(20, 3f)
                                    )
                                )),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            Timed.Instance(5000, False.Instance(
                                new RunBehaviors(
                                    Cooldown.Instance(1000,
                                        new RandomTaunt(0.01, "I come back more powerful than you could ever imagine")),
                                    Cooldown.Instance(250, RingAttack.Instance(4, offset: 45*(float) Math.PI/180))
                                    )
                                ))
                            ))
                        ),
                    new QueuedBehavior(
                        Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                        False.Instance(NullBehavior.Instance)
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new DeathTransmute( T("Large Ghost"))
                },
            null);

        // Mega Sheep
        public static readonly Definition M_Mega_Sheep = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Timed.Instance(2500, Flashing.Instance(200, 0xf389E13)),
                    Cooldown.Instance(450, MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, projectileIndex: 0)),
                    Once.Instance(TossEnemy.Instance(24*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(48*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(72*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(96*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(120*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(144*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(168*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(192*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(216*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(240*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(264*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(288*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(312*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(336*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    Once.Instance(TossEnemy.Instance(360*(float) Math.PI/180, 9, T("Mega Sheep Minion"))),
                    CooldownExact.Instance(10000, SetState.Instance("WildWildWest"))
                    ),
                new State("WildWildWest",
                    new QueuedBehavior(
                        Once.Instance(new SimpleTaunt("BAA BAA!")),
                        Cooldown.Instance(450,
                            MultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 6f, projectileIndex: 0)),
                        Flashing.Instance(10000, 0xFF000000),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 0*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 18*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 36*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 54*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 72*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 90*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 108*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 126*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 144*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 162*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 180*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 198*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 216*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 234*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 252*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 270*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 288*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 306*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 324*(float) Math.PI/180, projectileIndex: 0))),
                        Cooldown.Instance(250,
                            new RunBehaviors(RingAttack.Instance(3, offset: 342*(float) Math.PI/180, projectileIndex: 0)))
                        )
                    ),
                Cooldown.Instance(1000,
                    Rand.Instance(
                        new RandomTaunt(0.001, "baa"),
                        new RandomTaunt(0.001, "baa baa")
                        )
                    )
            },
            null,
            null);

        // Mega Sheep Minion
        public static readonly Definition M_Mega_Sheep_Minion = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                    If.Instance(IsEntityNotPresent.Instance(30, T("Mega Sheep")),
                        Chasing.Instance(8, 10, 0, null)),
                    If.Instance(IsEntityNotPresent.Instance(30, T("Mega Sheep")),
                        UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                    If.Instance(IsEntityNotPresent.Instance(30, T("Mega Sheep")),
                        Once.Instance(new SimpleTaunt("You Killed the Master!"))),
                    If.Instance(IsEntityNotPresent.Instance(30, T("Mega Sheep")),
                        Cooldown.Instance(300,
                            Once.Instance(new SimpleTaunt("CHARGE!"))))
                    ),
                Cooldown.Instance(1000,
                    Rand.Instance(
                        new RandomTaunt(0.001, "baa"),
                        new RandomTaunt(0.001, "baa baa")
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new ChatEvent(
                        new SimpleTaunt("I dont know who you are \n But I will find you \n And I will kill you"))
                        .SetChats(new[] {"baa baa baa"})
                },
            null);

        // Metal Golem
        public static readonly Definition M_Metal_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8, 10, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new RunBehaviors(
                    Cooldown.Instance(1000, SimpleAttack.Instance(10)),
                    Once.Instance(GolemSatelliteSpawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.015, (ILoot) new TierLoot(5, ItemType.Weapon)),
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance)
                        )
                    ));

        // Mummy
        public static readonly Definition M_Mummy = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(6f),
                Cooldown.Instance(500, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Mummy King
        public static readonly Definition M_Mummy_King = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(6f),
                Cooldown.Instance(500, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Mummy Pharaoh
        public static readonly Definition M_Mummy_Pharaoh = new Definition(
            new Behavior[] {
                SimpleWandering.Instance(6f),
                Cooldown.Instance(500, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Native Ent God
        public static readonly Definition M_Native_Ent_God = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(10, 7, 4, null),
                    SimpleWandering.Instance(4)
                    ),
                Cooldown.Instance(1250, PredictiveMultiAttack.Instance(12, 10*(float) Math.PI/180, 5, 1))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(1, CommonGodSoulBag),
                    Tuple.Create(360, new LootDef(0, 1, 0, 8,
                        Tuple.Create(PotProbability, (ILoot) new StatPotionLoot(StatPotion.Def))
                        ))
                    ));

        // Native White Demon
        public static readonly Definition M_Native_White_Demon = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(6, 9, 4, null),
                    SimpleWandering.Instance(4)
                    ),
                Cooldown.Instance(1000, PredictiveMultiAttack.Instance(10, 15*(float) Math.PI/180, 3, 1))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(1, CommonGodSoulBag),
                    Tuple.Create(360, new LootDef(0, 1, 0, 8,
                        Tuple.Create(PotProbability, (ILoot) new StatPotionLoot(StatPotion.Att))
                        ))
                    ));

        // North Tutorial Gun
        public static readonly Definition M_North_Tutorial_Gun = new Definition(
            new Behavior[] {
                TutorialTower.Instance
            },
            null,
            null);

        // Oasis Creature
        public static readonly Definition M_Oasis_Creature = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(250, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Oasis Giant
        public static readonly Definition M_Oasis_Giant = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(1f, 3f),
                new RunBehaviors(
                    Once.Instance(
                        new RunBehaviors(
                            SpawnMinionImmediate.Instance( T("Oasis Monster"), 3, 1, 3),
                            SpawnMinionImmediate.Instance( T("Oasis Creature"), 3, 1, 3),
                            SpawnMinionImmediate.Instance( T("Oasis Soldier"), 3, 1, 3),
                            SpawnMinionImmediate.Instance( T("Oasis Ruler"), 3, 1, 3)
                            )
                        ),
                    new QueuedBehavior(
                        If.Instance(EntityGroupLesserThan.Instance(20, 10, "Oasis"),
                            Rand.Instance(
                                SpawnMinionImmediate.Instance( T("Oasis Monster"), 2, 1, 3),
                                SpawnMinionImmediate.Instance( T("Oasis Creature"), 2, 1, 3),
                                SpawnMinionImmediate.Instance( T("Oasis Soldier"), 2, 1, 3),
                                SpawnMinionImmediate.Instance( T("Oasis Ruler"), 2, 1, 3),
                                NullBehavior.Instance
                                )),
                        True.Instance(Rand.Instance(
                            new RandomTaunt(0.1, "Come closer, {PLAYER}! Yes, closer!"),
                            new RandomTaunt(0.1, "I rule this place, {PLAYER}!"),
                            new RandomTaunt(0.1, "Surrender to my aquatic army, {PLAYER}!"),
                            new RandomTaunt(0.1, "You must be thirsty, {PLAYER}. Enter my waters!"),
                            new RandomTaunt(0.1, "Minions! We shall have {PLAYER} for dinner!")
                            )),
                        Cooldown.Instance(2000)
                        ),
                    Cooldown.Instance(1000, MultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1))
                    )
            },
            null,
            null);

        // Oasis Monster
        public static readonly Definition M_Oasis_Monster = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(250, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Oasis Ruler
        public static readonly Definition M_Oasis_Ruler = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Oasis Soldier
        public static readonly Definition M_Oasis_Soldier = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(5f, 17, 12, T("Oasis Giant")),
                    Rand.Instance(
                        Chasing.Instance(5f, 10, 2, null),
                        SimpleWandering.Instance(5f)
                        )
                    ),
                Cooldown.Instance(500, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Oryx the Birthday God
        public static readonly Definition M_Oryx_the_Birthday_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new State("idle",
                        Cooldown.Instance(700,
                            MultiAttack.Instance(25, 45*(float) Math.PI/180, 8, 0, projectileIndex: 0)),
                        Cooldown.Instance(6000, new SimpleTaunt("YOU WILL NOT HAVE MY PRESENTS!!"))
                        )
                    ),
                HpLesserPercent.Instance(0.2f,
                    new RunBehaviors(
                        Chasing.Instance(3, 25, 2, null),
                        Cooldown.Instance(2200,
                            MultiAttack.Instance(25, 45*(float) Math.PI/180, 8, 0, projectileIndex: 0)),
                        Once.Instance(new SimpleTaunt("WHY CAN'T I HAVE A PARTY IN PEACE?!?!?")),
                        Cooldown.Instance(8000,
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)))
                        )
                    ),
                new RunBehaviors(
                    new State("dance",
                        Once.Instance(new SimpleTaunt("I HAAAAATE CAKE!")),
                        new QueuedBehavior(
                            Cooldown.Instance(500, RingAttack.Instance(5, 0, 2, projectileIndex: 0)),
                            Cooldown.Instance(500, RingAttack.Instance(6, 0, 2, 1)),
                            Cooldown.Instance(500, RingAttack.Instance(6, 0, 2, 2)),
                            Cooldown.Instance(500, RingAttack.Instance(6, 0, 2, 3))
                            )
                        ))
            },
            new ConditionalBehavior[]
                                {
                                    new ChatEvent(
                                        SetState.Instance("dance")
                                        ).SetChats("Happy birthday Oryx! I heard you like cake!"),
                                    new OnDeath(new RunBehaviors(
                                        Once.Instance(TossEnemy.Instance(24*(float) Math.PI/180, 9, T("Red Balloon"))),
                                        Once.Instance(TossEnemy.Instance(48*(float) Math.PI/180, 9, T("Green Balloon"))),
                                        Once.Instance(TossEnemy.Instance(72*(float) Math.PI/180, 9, T("Blue Balloon"))),
                                        Once.Instance(TossEnemy.Instance(96*(float) Math.PI/180, 9, T("Red Balloon"))),
                                        Once.Instance(TossEnemy.Instance(120*(float) Math.PI/180, 9, T("Green Balloon"))),
                                        Once.Instance(TossEnemy.Instance(144*(float) Math.PI/180, 9, T("Blue Balloon"))),
                                        Once.Instance(TossEnemy.Instance(168*(float) Math.PI/180, 9, T("Red Balloon"))),
                                        Once.Instance(TossEnemy.Instance(192*(float) Math.PI/180, 9, T("Green Balloon"))),
                                        Once.Instance(TossEnemy.Instance(216*(float) Math.PI/180, 9, T("Blue Balloon"))),
                                        Once.Instance(TossEnemy.Instance(240*(float) Math.PI/180, 9, T("Red Balloon"))),
                                        Once.Instance(TossEnemy.Instance(264*(float) Math.PI/180, 9, T("Green Balloon"))),
                                        Once.Instance(TossEnemy.Instance(288*(float) Math.PI/180, 9, T("Blue Balloon"))),
                                        Once.Instance(TossEnemy.Instance(312*(float) Math.PI/180, 9, T("Red Balloon"))),
                                        Once.Instance(TossEnemy.Instance(336*(float) Math.PI/180, 9, T("Green Balloon"))),
                                        Once.Instance(TossEnemy.Instance(360*(float) Math.PI/180, 9, T("Blue Balloon")))
                                        ))
                                },
            new LootBehavior(LootDef.Empty,
                            Tuple.Create(100, new LootDef(0, 5, 0, 10,
                                Tuple.Create(0.20, (ILoot) new ItemLoot("Slice of Cake")),
                                Tuple.Create(0.20, (ILoot) new ItemLoot("Large Cake")),
                                Tuple.Create(0.20, (ILoot) new ItemLoot("Large Chocolate Cake"))
                                ))));

        // Paper Golem
        public static readonly Definition M_Paper_Golem = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8, 10, 1, null),
                    SimpleWandering.Instance(4)
                    ),
                new RunBehaviors(
                    Cooldown.Instance(1000, SimpleAttack.Instance(10)),
                    Once.Instance(GolemSatelliteSpawn.Instance)
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.015, (ILoot) new TierLoot(5, ItemType.Weapon))
                        )
                    ));

        // Phoenix Egg
        public static readonly Definition M_Phoenix_Egg = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                    CooldownExact.Instance(1500),
                    UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                    False.Instance(new RunBehaviors(
                        Flashing.Instance(500, 0xffff0000),
                        new QueuedBehavior(
                            SetSize.Instance(140),
                            CooldownExact.Instance(500),
                            SetSize.Instance(130),
                            CooldownExact.Instance(500)
                            )
                        ))
                    )
            },
            new ConditionalBehavior[]
                {
                    new DeathTransmute( T("Phoenix Reborn"))
                },
            null);

        // Phoenix Lord
        public static readonly Definition M_Phoenix_Lord = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(1f, 3f),
                new RunBehaviors(
                    Once.Instance(
                        new RunBehaviors(
                            SpawnMinionImmediate.Instance( T("Birdman"), 1, 3, 5),
                            SpawnMinionImmediate.Instance( T("Birdman Chief"), 1, 1, 2)
                            )
                        ),
                    new QueuedBehavior(
                        If.Instance(
                            EntityGroupLesserThan.Instance(10, 25, "Pyre"),
                            Rand.Instance(
                                SpawnMinionImmediate.Instance( T("Birdman"), 1, 2, 4),
                                SpawnMinionImmediate.Instance( T("Birdman Chief"), 1, 1, 2),
                                NullBehavior.Instance
                                )
                            ),
                        True.Instance(Rand.Instance(
                            new RandomTaunt(0.1, "Alas, {PLAYER}, you will taste death but once!"),
                            new RandomTaunt(0.1, "I have met many like you, {PLAYER}, in my thrice thousand years!"),
                            new RandomTaunt(0.1, "Purge yourself, {PLAYER}, in the heat of my flames!"),
                            new RandomTaunt(0.1, "The ashes of past heroes cover my plains!"),
                            new RandomTaunt(0.1, "Some die and are ashes, but I am ever reborn!")
                            )),
                        Cooldown.Instance(2000)
                        ),
                    Cooldown.Instance(500, PredictiveMultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1))
                    )
            },
            new ConditionalBehavior[]
                {
                    new DeathTransmute( T("Phoenix Egg"))
                },
            null);

        // Phoenix Reborn
        public static readonly Definition M_Phoenix_Reborn = new Definition(
            new Behavior[] {
                SmoothWandering.Instance(1f, 3f),
                new RunBehaviors(
                    Once.Instance(
                        new RunBehaviors(
                            SpawnMinionImmediate.Instance( T("Birdman"), 1, 3, 5),
                            SpawnMinionImmediate.Instance( T("Birdman Chief"), 1, 1, 2)
                            )
                        ),
                    new QueuedBehavior(
                        If.Instance(
                            EntityGroupLesserThan.Instance(10, 25, "Pyre"),
                            Rand.Instance(
                                SpawnMinionImmediate.Instance( T("Birdman"), 1, 2, 4),
                                SpawnMinionImmediate.Instance( T("Birdman Chief"), 1, 1, 2),
                                NullBehavior.Instance
                                )
                            ),
                        Cooldown.Instance(2000)
                        ),
                    new QueuedBehavior(
                        Cooldown.Instance(500, RingAttack.Instance(12, projectileIndex: 0)),
                        Cooldown.Instance(500, RingAttack.Instance(12, projectileIndex: 0)),
                        Cooldown.Instance(200, SimpleAttack.Instance(10, 1)),
                        Cooldown.Instance(200, SimpleAttack.Instance(10, 1)),
                        Cooldown.Instance(200, SimpleAttack.Instance(10, 1)),
                        Cooldown.Instance(200, SimpleAttack.Instance(10, 1)),
                        Cooldown.Instance(200, SimpleAttack.Instance(10, 1)),
                        Cooldown.Instance(500, PredictiveMultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1, 1)),
                        Cooldown.Instance(500, PredictiveMultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1, 1)),
                        Cooldown.Instance(500, PredictiveMultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1, 1)),
                        Cooldown.Instance(500, PredictiveMultiAttack.Instance(10, 10*(float) Math.PI/180, 4, 1, 1))
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(400, new LootDef(0, 1, 0, 8,
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Phoenix Generator"))
                        ))
                    ));

        // Phylactery Bearer
        public static readonly Definition M_Phylactery_Bearer = new Definition(
            new Behavior[] {
                HpLesser.Instance(500,
                    SimpleWandering.Instance(10f),
                    IfNot.Instance(
                        ChasingGroup.Instance(2, 20, 8, "Heros"),
                        SimpleWandering.Instance(6f)
                        )
                    ),
                new RunBehaviors(
                    HpLesser.Instance(500,
                        new RunBehaviors(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            new QueuedBehavior(
                                CooldownExact.Instance(3000),
                                Die.Instance
                                )
                            )
                        ),
                    Cooldown.Instance(250, HealGroup.Instance(15, 500, "Heros")),
                    Cooldown.Instance(1000, new RandomTaunt(0.01, "We feed the master!")),
                    Cooldown.Instance(500,
                        Rand.Instance(
                            MultiAttack.Instance(10, 120*(float) Math.PI/180, 3, projectileIndex: 0),
                            MultiAttack.Instance(10, 10*(float) Math.PI/180, 3, projectileIndex: 0),
                            PredictiveAttack.Instance(10, 1, 1)
                            )
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 1, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Orange Drake Egg"))
                        ))
                    ));

        // Red Balloon
        public static readonly Definition M_Red_Balloon = new Definition(
            new Behavior[] {
                new RunBehaviors(SimpleWandering.Instance(1, 1f))
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.10, (ILoot) new ItemLoot("Party Balloons")),
                        Tuple.Create(0.10, (ILoot) new ItemLoot("Birthday Suit")),
                        Tuple.Create(0.10, (ILoot) new ItemLoot("Disco Lights")),
                        Tuple.Create(0.10, (ILoot) new ItemLoot("Party Hat"))
                        ))));

        // Red Demon
        public static readonly Definition M_Red_Demon = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(5000, False.Instance(SmoothWandering.Instance(1f, 3f))),
                    Timed.Instance(5000, Not.Instance(Chasing.Instance(3f, 10, 2, null))),
                    Not.Instance(ReturnSpawn.Instance(3f))
                    ),
                new RunBehaviors(
                    Once.Instance(
                        new RunBehaviors(
                            SpawnMinionImmediate.Instance( T("Imp"), 1, 1, 2),
                            SpawnMinionImmediate.Instance( T("Demon"), 1, 1, 2),
                            SpawnMinionImmediate.Instance( T("Demon Warrior"), 1, 1, 2)
                            )
                        ),
                    new QueuedBehavior(
                        If.Instance(EntityGroupLesserThan.Instance(30, 5, "Demons"),
                            new QueuedBehavior(
                                Rand.Instance(
                                    SpawnMinionImmediate.Instance( T("Imp"), 1, 1, 3),
                                    SpawnMinionImmediate.Instance( T("Demon"), 1, 1, 3),
                                    SpawnMinionImmediate.Instance( T("Demon Warrior"), 1, 1, 3),
                                    NullBehavior.Instance
                                    ), Cooldown.Instance(2000))),
                        True.Instance(Rand.Instance(
                            new RandomTaunt(0.1, "I will deliver your soul to Oryx, {PLAYER}!"),
                            new RandomTaunt(0.1, "Oryx will not end our pain. We can only share it... with you!"),
                            new RandomTaunt(0.1, "Our anguish is endless, unlike your lives!"),
                            new RandomTaunt(0.1, "There can be no forgiveness!"),
                            new RandomTaunt(0.1, "What do you know of suffering? I can teach you much, {PLAYER}"),
                            new RandomTaunt(0.1, "Would you attempt to destroy us? I know your name, {PLAYER}!"),
                            new RandomTaunt(0.1, "You cannot hurt us. You cannot help us. You will feed us."),
                            new RandomTaunt(0.1, "Your life is an offering to Oryx. You will die.")
                            )),
                        Cooldown.Instance(2000)
                        ),
                    Cooldown.Instance(1500, SimpleAttack.Instance(10, 1)),
                    Cooldown.Instance(1000,
                        PredictiveMultiAttack.Instance(10, 5*(float) Math.PI/180, 5, 1, projectileIndex: 0))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Golden Sword")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Ring of Greater Defense")),
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Steel Helm")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Red Demon Generator")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Large Red Diamond Cloth")),
                            Tuple.Create(0.01, (ILoot)new ItemLoot("Small Red Diamond Cloth")),
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.005, (ILoot) new StatPotionLoot(StatPotion.Spd)),
                        Tuple.Create(0.005, (ILoot) new StatPotionLoot(StatPotion.Att))
                        ))
                    ));

        // Red Forest Wisp
        public static readonly Definition M_Red_Forest_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    new RunBehaviors(
                        Cooldown.Instance(2000, PredictiveRingAttack.Instance(5, 1, 10, projectileIndex: 0)),
                        Once.Instance(new SetKey(-1, 1))
                        ),
                    IfEqual.Instance(-1, 1,
                        SmoothWandering.Instance(8f, 2)
                        ),
                    IfEqual.Instance(-1, 2,
                        Chasing.Instance(3, 30, 2, null)
                        )
                    )
            },
            null,
            new LootBehavior(
                    new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance)
                        )
                    ));

        // Red Guardian Wisp
        public static readonly Definition M_Red_Guardian_Wisp = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Cooldown.Instance(2000,
                        MultiAttack.Instance(15, 40*(float) Math.PI/360, 3, 180*(float) Math.PI/180, projectileIndex: 0)),
                    Cooldown.Instance(1200, PredictiveMultiAttack.Instance(15, 2*(float) Math.PI/360, 4, 5, 1)),
                    Once.Instance(new SetKey(-1, 1)),
                    IfEqual.Instance(-1, 1,
                        Circling.Instance(2, 10, 5, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 1,
                        Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable))
                        ),
                    IfEqual.Instance(-1, 2,
                        Circling.Instance(4, 20, 3, T("Wisp Queen"))
                        ),
                    IfEqual.Instance(-1, 2,
                        new RunBehaviors(
                            Once.Instance(UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Armored))
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            Flashing.Instance(100, 0xffff0000),
                            SmoothWandering.Instance(1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        new QueuedBehavior(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invincible)),
                            CooldownExact.Instance(1500),
                            RingAttack.Instance(8, 0, 0, projectileIndex: 0),
                            CooldownExact.Instance(100),
                            RingAttack.Instance(8, 0, 40*(float) Math.PI/180, 1),
                            Despawn.Instance
                            )
                        ),
                    If.Instance(IsEntityNotPresent.Instance(21, T("Wisp Queen")),
                        new SetKey(-1, 3)
                        )
                    )
            },
            new ConditionalBehavior[]
                {
                    new OnDeath(
                        IfEqual.Instance(-1, 2,
                            new Transmute( T("Green Guardian Wisp"), 1, 1)
                            )
                        )
                },
            new LootBehavior(
                    new LootDef(0, 2, 0, 5,
                        Tuple.Create(0.5, (ILoot) HpPotionLoot.Instance),
                        Tuple.Create(0.5, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Dexterity")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Life")),
                        Tuple.Create(0.1, (ILoot) new ItemLoot("Tincture of Mana"))
                        )
                    ));

        // Red Satellite
        public static readonly Definition M_Red_Satellite = new Definition(
            new Behavior[] {
                StrictCirclingGroup.Instance(3, 5, "Golems"),
                GolemSatellites.Instance
            },
            null,
            null);

        // Red Swarm Masters
        public static readonly Definition M_Red_Swarm_Masters = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Once.Instance(SpawnMinionImmediate.Instance( T("Blue Swarm Minions"), 5, 2, 3)),
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1260, MultiAttack.Instance(600, 20*(float) Math.PI/360, 8, 0, projectileIndex: 0)),
                    Cooldown.Instance(1600, MultiAttack.Instance(600, 60*(float) Math.PI/360, 2, 0, 1)),
                    Cooldown.Instance(1880, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 2)),
                    Cooldown.Instance(1990, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 3))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Red Swarm Minions
        public static readonly Definition M_Red_Swarm_Minions = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1860, MultiAttack.Instance(600, 30*(float) Math.PI/360, 8, 0, projectileIndex: 0))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Regular Zombie
        public static readonly Definition M_Regular_Zombie = new Definition(
            new Behavior[] {
                IfNot.Instance(Chasing.Instance(4f, 200, 1, T("Zombie Tower")), new RunBehaviors(
                    WorldEvent.Instance("dmg:2"),
                    Despawn.Instance
                    ))
            },
            null,
            null);

        // Skeleton
        public static readonly Definition M_Skeleton = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(2500, False.Instance(
                        Rand.Instance(
                            Circling.Instance(2, 10, 8f, null),
                            Chasing.Instance(8f, 10, 2, null)
                            )
                        )),
                    Timed.Instance(500, False.Instance(Retracting.Instance(8f, 10, null)))
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Skeleton King
        public static readonly Definition M_Skeleton_King = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(2500, False.Instance(
                        Rand.Instance(
                            Circling.Instance(2, 10, 8f, null),
                            Chasing.Instance(8f, 10, 2, null)
                            )
                        )),
                    Timed.Instance(500, False.Instance(Retracting.Instance(8f, 10, null)))
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Skeleton Mage
        public static readonly Definition M_Skeleton_Mage = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(2500, False.Instance(
                        Rand.Instance(
                            Circling.Instance(2, 10, 8f, null),
                            Chasing.Instance(8f, 10, 2, null)
                            )
                        )),
                    Timed.Instance(500, False.Instance(Retracting.Instance(8f, 10, null)))
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Skeleton Swordsman
        public static readonly Definition M_Skeleton_Swordsman = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(2500, False.Instance(
                        Rand.Instance(
                            Circling.Instance(2, 10, 8f, null),
                            Chasing.Instance(8f, 10, 2, null)
                            )
                        )),
                    Timed.Instance(500, False.Instance(Retracting.Instance(8f, 10, null)))
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Skeleton Veteran
        public static readonly Definition M_Skeleton_Veteran = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    Timed.Instance(2500, False.Instance(
                        Rand.Instance(
                            Circling.Instance(2, 10, 8f, null),
                            Chasing.Instance(8f, 10, 2, null)
                            )
                        )),
                    Timed.Instance(500, False.Instance(Retracting.Instance(8f, 10, null)))
                    ),
                Cooldown.Instance(1000, SimpleAttack.Instance(10))
            },
            null,
            null);

        // Small Ghost
        public static readonly Definition M_Small_Ghost = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                    Timed.Instance(1500, False.Instance(
                        IfNot.Instance(
                            ChasingGroup.Instance(20, 50, 15, "Heros"),
                            SimpleWandering.Instance(20, 3f)
                            )
                        )),
                    UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                    Timed.Instance(5000, False.Instance(
                        new RunBehaviors(
                            Cooldown.Instance(1000, Rand.Instance(
                                new RandomTaunt(0.01, "Switch!"),
                                new RandomTaunt(0.01, "Save the King's Soul!")
                                )),
                            Cooldown.Instance(250, RingAttack.Instance(4))
                            )
                        ))
                    ),
                new QueuedBehavior(
                    Timed.Instance(3000, Flashing.Instance(500, 0xff00ff00)),
                    False.Instance(NullBehavior.Instance)
                    )
            },
            new ConditionalBehavior[]
                {
                    new DeathTransmute( T("Medium Ghost"))
                },
            null);

        // South Tutorial Gun
        public static readonly Definition M_South_Tutorial_Gun = new Definition(
            new Behavior[] {
                TutorialTower.Instance
            },
            null,
            null);

        // Speedy Zombie
        public static readonly Definition M_Speedy_Zombie = new Definition(
            new Behavior[] {
                IfNot.Instance(Chasing.Instance(6f, 200, 1, T("Zombie Tower")), new RunBehaviors(
                    WorldEvent.Instance("dmg:1"),
                    Despawn.Instance
                    ))
            },
            null,
            null);

        // Suit of Armor
        public static readonly Definition M_Suit_of_Armor = new Definition(
            new Behavior[] {
                
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 8,
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance)
                        ))));

        // Suit of Armor Sm
        public static readonly Definition M_Suit_of_Armor_Sm = new Definition(
            new Behavior[] {
                
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 8,
                        Tuple.Create(0.03, (ILoot) MpPotionLoot.Instance),
                        Tuple.Create(0.03, (ILoot) HpPotionLoot.Instance)
                        ))));

        // Tank Zombie
        public static readonly Definition M_Tank_Zombie = new Definition(
            new Behavior[] {
                IfNot.Instance(Chasing.Instance(3f, 200, 1, T("Zombie Tower")), new RunBehaviors(
                    WorldEvent.Instance("dmg:4"),
                    Despawn.Instance
                    ))
            },
            null,
            null);

        // Thessal Summoner
        public static readonly Definition M_Thessal_Summoner = new Definition(
            new Behavior[] {
                new QueuedBehavior(
                    SetConditionEffect.Instance(ConditionEffectIndex.Invincible),
                    Cooldown.Instance(2000),
                    new SetKey(-1, 1),
                    Cooldown.Instance(5000)),
                IfEqual.Instance(-1, 1,
                    If.Instance(IsEntityNotPresent.Instance(100, T("Thessal the Mermaid Goddess")), Die.Instance)
                    )
            },
            new ConditionalBehavior[]
                {
                    new DeathPortal( T("Realm Portal"), 100, -1)
                },
            null);

        // Turkey God
        public static readonly Definition M_Turkey_God = new Definition(
            new Behavior[] {
                new RunBehaviors(
                        new RunBehaviors(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)), 
                            If.Instance(IsEntityPresent.Instance(15, null), Once.Instance(new SetKey(-1, 1))) 
                        ),

                        IfEqual.Instance(-1, 1,
                            new RunBehaviors(
                                Flashing.Instance(250, 0xffff0000), 
                                new QueuedBehavior( 
                                    new SimpleTaunt("A long time ago. Pilgrims ate their feast."),
                                    CooldownExact.Instance(5000), 
                                    new SimpleTaunt("It's called Thanksgiving, for a reason."),
                                    CooldownExact.Instance(5000),
                                    new SimpleTaunt("You give me food."),
                                    CooldownExact.Instance(5000), 
                                    new SimpleTaunt("You give me pain."),
                                    CooldownExact.Instance(5000), 
                                    new SimpleTaunt("Now I give you both."),
                                    CooldownExact.Instance(2000),
                                    UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable), 
                                    new SimpleTaunt("Prepare to enjoy your dinner!"),
                                    new SetKey(-1, 2) 
                                    )
                                )
                            ),


                        IfEqual.Instance(-1, 2,
                            new RunBehaviors(
                                Cooldown.Instance(1000, MultiAttack.Instance(25, 10 * (float)Math.PI / 180, 3, 0, projectileIndex: 1)),
                                Cooldown.Instance(500, MultiAttack.Instance(25, 10 * (float)Math.PI / 180, 5, 0, projectileIndex: 2)),
                                Cooldown.Instance(1000, MultiAttack.Instance(25, 10 * (float)Math.PI / 180, 3, 0, projectileIndex: 3)),
                                Cooldown.Instance(500, MultiAttack.Instance(25, 10 * (float)Math.PI / 180, 4, 0, projectileIndex: 5)),
                                Cooldown.Instance(1000, MultiAttack.Instance(25, 10 * (float)Math.PI / 180, 3, 0, projectileIndex: 6)),
                                Cooldown.Instance(6000, new SimpleTaunt("Happy Thanksgiving, Friends! Only {HP} more hitpoints to go!"))
                            )
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                        Tuple.Create(100, new LootDef(0, 5, 0, 8,
                            Tuple.Create(0.025, (ILoot)new ItemLoot("America Armor")),

                            Tuple.Create(0.5, (ILoot)new StatPotionLoot(StatPotion.Att)),
                            Tuple.Create(0.5, (ILoot)new StatPotionLoot(StatPotion.Wis)),
                            Tuple.Create(0.5, (ILoot)new StatPotionLoot(StatPotion.Vit)),
                            Tuple.Create(0.5, (ILoot)new StatPotionLoot(StatPotion.Spd))
                    ))));

        // West Tutorial Gun
        public static readonly Definition M_West_Tutorial_Gun = new Definition(
            new Behavior[] {
                TutorialTower.Instance
            },
            null,
            null);

        // Wisp Queen
        public static readonly Definition M_Wisp_Queen = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    MagicEye.Instance,
                    If.Instance(IsEntityPresent.Instance(10, null),
                        Once.Instance(new SetKey(-1, 1))
                        ),
                    IfEqual.Instance(-1, 1,
                        Flashing.Instance(200, 0xff0000ff)
                        ),
                    IfEqual.Instance(-1, 1,
                        new QueuedBehavior(
                            Once.Instance(SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable)),
                            TossEnemy.Instance(0*(float) Math.PI/180, 2, T("Green Guardian Wisp")),
                            TossEnemy.Instance(120*(float) Math.PI/180, 2, T("Blue Guardian Wisp")),
                            TossEnemy.Instance(240*(float) Math.PI/180, 2, T("Red Guardian Wisp")),
                            CooldownExact.Instance(1501),
                            TossEnemyAtPlayer.Instance(30, T("Green Forest Wisp")),
                            TossEnemyAtPlayer.Instance(30, T("Green Forest Wisp")),
                            TossEnemyAtPlayer.Instance(30, T("Blue Forest Wisp")),
                            TossEnemyAtPlayer.Instance(30, T("Blue Forest Wisp")),
                            TossEnemyAtPlayer.Instance(30, T("Red Forest Wisp")),
                            TossEnemyAtPlayer.Instance(30, T("Red Forest Wisp")),
                            CooldownExact.Instance(501),
                            RingAttack.Instance(10, 30, 0, projectileIndex: 0),
                            CooldownExact.Instance(500),
                            RingAttack.Instance(10, 30, 0, 2),
                            CooldownExact.Instance(501),
                            OrderGroup.Instance(15, "Forest Wisps",
                                new SetKey(-1, 2)
                                ),
                            RingAttack.Instance(10, 30, 0, 4),
                            CooldownExact.Instance(500),
                            RingAttack.Instance(3, 0, 0, projectileIndex: 0),
                            RingAttack.Instance(3, 0, 40*(float) Math.PI/360, 2),
                            RingAttack.Instance(3, 0, 80*(float) Math.PI/360, 4),
                            new SetKey(-1, 2)
                            )
                        ),
                    IfEqual.Instance(-1, 2,
                        new QueuedBehavior(
                            SetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            SetAltTexture.Instance(1),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, projectileIndex: 0),
                            CooldownExact.Instance(1000),
                            SetAltTexture.Instance(2),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 2),
                            CooldownExact.Instance(1000),
                            SetAltTexture.Instance(3),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 4),
                            CooldownExact.Instance(750),
                            SetAltTexture.Instance(1),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, projectileIndex: 0),
                            CooldownExact.Instance(750),
                            SetAltTexture.Instance(2),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 2),
                            CooldownExact.Instance(600),
                            SetAltTexture.Instance(3),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 4),
                            CooldownExact.Instance(550),
                            SetAltTexture.Instance(1),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, projectileIndex: 0),
                            CooldownExact.Instance(275),
                            SetAltTexture.Instance(2),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 2),
                            CooldownExact.Instance(275),
                            SetAltTexture.Instance(3),
                            CooldownExact.Instance(10),
                            MultiAttack.Instance(25, 15*(float) Math.PI/360, 5, 0, 4),
                            CooldownExact.Instance(300),
                            Rand.Instance(
                                new SetKey(-1, 3), 
                                new SetKey(-1, 4), 
                                new SetKey(-1, 5) 
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 3,
                        Flashing.Instance(2500, 0xff0000ff)
                        ),
                    IfEqual.Instance(-1, 3,
                        new RunBehaviors(
                            SetAltTexture.Instance(1),
                            Cooldown.Instance(30000,
                                new SimpleTaunt(
                                    "My children have differentiated for my protection. Their segregation makes me invincible!")),
                            OrderGroup.Instance(20, "Guardian Wisps",
                                new SetKey(-1, 2)
                                ),
                            Cooldown.Instance(2000, PredictiveRingAttack.Instance(10, 5, 25, projectileIndex: 0)),
                            Cooldown.Instance(1500, MultiAttack.Instance(25, 10*(float) Math.PI/360, 5, 0, 1)),
                            Cooldown.Instance(25000, SpawnMinionImmediate.Instance( T("Red Forest Wisp"), 3, 0, 2)),
                            If.Instance(IsEntityNotPresent.Instance(30, T("Green Guardian Wisp")),
                                If.Instance(IsEntityNotPresent.Instance(30, T("Red Guardian Wisp")),
                                    new SetKey(-1, 6)
                                    )
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 4,
                        Flashing.Instance(2500, 0xff00ff00)
                        ),
                    IfEqual.Instance(-1, 4,
                        new RunBehaviors(
                            SetAltTexture.Instance(2),
                            Cooldown.Instance(30000,
                                new SimpleTaunt(
                                    "My children have differentiated for my protection. Their segregation makes me invincible!")),
                            OrderGroup.Instance(20, "Guardian Wisps",
                                new SetKey(-1, 2)
                                ),
                            Cooldown.Instance(2000, PredictiveRingAttack.Instance(10, 5, 25, 2)),
                            Cooldown.Instance(1500, MultiAttack.Instance(25, 10*(float) Math.PI/360, 5, 0, 3)),
                            Cooldown.Instance(25000, SpawnMinionImmediate.Instance( T("Blue Forest Wisp"), 3, 0, 2)),
                            If.Instance(IsEntityNotPresent.Instance(30, T("Blue Guardian Wisp")),
                                If.Instance(IsEntityNotPresent.Instance(30, T("Red Guardian Wisp")),
                                    new SetKey(-1, 7)
                                    )
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 5,
                        Flashing.Instance(2500, 0xffff0000)
                        ),
                    IfEqual.Instance(-1, 5,
                        new RunBehaviors(
                            SetAltTexture.Instance(3),
                            Cooldown.Instance(30000,
                                new SimpleTaunt(
                                    "My children have differentiated for my protection. Their segregation makes me invincible!")),
                            OrderGroup.Instance(20, "Guardian Wisps",
                                new SetKey(-1, 2)
                                ),
                            Cooldown.Instance(2000, PredictiveRingAttack.Instance(10, 5, 25, 4)),
                            Cooldown.Instance(1500, MultiAttack.Instance(25, 10*(float) Math.PI/360, 5, 0, 5)),
                            Cooldown.Instance(25000, SpawnMinionImmediate.Instance( T("Green Forest Wisp"), 3, 0, 2)),
                            If.Instance(IsEntityNotPresent.Instance(30, T("Blue Guardian Wisp")),
                                If.Instance(IsEntityNotPresent.Instance(30, T("Green Guardian Wisp")),
                                    new SetKey(-1, 8)
                                    )
                                )
                            )
                        ),
                    IfEqual.Instance(-1, 6,
                        SmoothWandering.Instance(2, 2)
                        ),
                    IfEqual.Instance(-1, 6,
                        new QueuedBehavior(
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            SetConditionEffect.Instance(ConditionEffectIndex.Armored),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(1),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(1),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(1),
                            Cooldown.Instance(1000),
                            SetAltTexture.Instance(0),
                            new SetKey(-1, 9)
                            )
                        ),
                    IfEqual.Instance(-1, 7,
                        SmoothWandering.Instance(2, 2)
                        ),
                    IfEqual.Instance(-1, 7,
                        new QueuedBehavior(
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            SetConditionEffect.Instance(ConditionEffectIndex.Armored),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(2),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(2),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(2),
                            Cooldown.Instance(1000),
                            SetAltTexture.Instance(0),
                            new SetKey(-1, 9)
                            )
                        ),
                    IfEqual.Instance(-1, 8,
                        SmoothWandering.Instance(2, 2)
                        ),
                    IfEqual.Instance(-1, 8,
                        new QueuedBehavior(
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            UnsetConditionEffect.Instance(ConditionEffectIndex.Invulnerable),
                            SetConditionEffect.Instance(ConditionEffectIndex.Armored),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(3),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(3),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(0),
                            Cooldown.Instance(800),
                            SetAltTexture.Instance(3),
                            Cooldown.Instance(1000),
                            SetAltTexture.Instance(0),
                            new SetKey(-1, 9)
                            )
                        ),
                    IfEqual.Instance(-1, 9,
                        ReturnSpawn.Instance(3)
                        ),
                    IfEqual.Instance(-1, 9,
                        new QueuedBehavior(
                            CooldownExact.Instance(500),
                            new SetKey(-1, 2)
                            )
                        )
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 2, 0, 8,
                        Tuple.Create(0.8, (ILoot) new StatPotionLoot(StatPotion.Att)),
                        Tuple.Create(0.2, (ILoot) new StatPotionLoot(StatPotion.Mana)),
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Will-o-Wisp Spell"))
                        )
                        )));

        // Yellow Swarm Masters
        public static readonly Definition M_Yellow_Swarm_Masters = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    Once.Instance(SpawnMinionImmediate.Instance( T("Blue Swarm Minions"), 5, 2, 3)),
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1260, MultiAttack.Instance(600, 20*(float) Math.PI/360, 8, 0, projectileIndex: 0)),
                    Cooldown.Instance(1600, MultiAttack.Instance(600, 60*(float) Math.PI/360, 2, 0, 1)),
                    Cooldown.Instance(1880, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 2)),
                    Cooldown.Instance(1990, MultiAttack.Instance(600, 20*(float) Math.PI/360, 2, 0, 3))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Yellow Swarm Minions
        public static readonly Definition M_Yellow_Swarm_Minions = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SmoothWandering.Instance(2f, 2f),
                    Chasing.Instance(8, 11, 1, null),
                    Cooldown.Instance(1860, MultiAttack.Instance(600, 30*(float) Math.PI/360, 8, 0, projectileIndex: 0))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 3, 0, 8,
                        Tuple.Create(0.01, (ILoot) new ItemLoot("Health Potion"))
                        ))));

        // Zombie
        public static readonly Definition M_Zombie = new Definition(
            new Behavior[] {
                IfNot.Instance(
                    Chasing.Instance(8.5f, 200, 0, null), SimpleWandering.Instance(4)),
                Cooldown.Instance(2500, SimpleAttack.Instance(3))
            },
            null,
            null);

        // Zombie of Draconis
        public static readonly Definition M_Zombie_of_Draconis = new Definition(
            new Behavior[] {
                new RunBehaviors(
                    SimpleWandering.Instance(2, 5),
                    Cooldown.Instance(2000, RingAttack.Instance(20, 25, projectileIndex: 0)),
                    Cooldown.Instance(3000, RingAttack.Instance(8, 25, projectileIndex: 1))
                    )
            },
            null,
            new LootBehavior(LootDef.Empty,
                    Tuple.Create(100, new LootDef(0, 5, 0, 10,
                        Tuple.Create(0.005, (ILoot) new ItemLoot("Spirit Dagger"))
                        ))
                    ));
    }
}
