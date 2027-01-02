using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Septavius' shots, by projectile
        private const int SeptWhite = 0;
        private const int SeptRing = 4;
        private const int SeptBlueBig = 6;
        private const int SeptArrow = 7;
        private const int SeptSpiral = 8;
        private const int SeptTriple = 9;
        private const int SeptBlue = 10;

        // `n` volleys `step` ms apart, again every `period`: `count` shots `gap` degrees apart, at
        // the nearest player or from `firstAngle` turning `turn` degrees a volley
        private static IStateChildren[] SeptVolleys(int n, int step, int period, int projectile, int count = 1, double gap = 0,
            double? firstAngle = null, double turn = 0, double angleOffset = 0, int start = 0)
        {
            var list = new IStateChildren[n];
            for (var i = 0; i < n; i++)
                list[i] = new Shoot(25, count, gap, projectile, fixedAngle: firstAngle + turn * i, angleOffset: angleOffset,
                    coolDownOffset: start + step * i + 1, coolDown: period);
            return list;
        }

        private static IStateChildren[] SeptWith(IStateChildren[] list, params IStateChildren[] more)
        {
            var all = new IStateChildren[list.Length + more.Length];
            list.CopyTo(all, 0);
            more.CopyTo(all, list.Length);
            return all;
        }

        // a ring of twelve whose first shot is at `first` degrees
        private static double SeptRingAt(double first) => first + 165;

        // Septavius as Exalted Sanctum fights him (AGPL-3.0, as this repository; its
        // BehaviorDb.UndeadLair.cs): his ghosts take their places round him; once a player comes he
        // spirals, untouchable, until they are all dead. Then shielded spirals and triple shots,
        // arrows and rings in turn; below 70% he rises and rings; below 50% blue magic; below 33%
        // he rises again, untouchable, with his own ghosts, and once they are gone fights to the end.
        private static State SeptaviusFight() => new State(
            new DropPortalOnDeath("Elder Undead Lair Portal", 0.5, xAdjustment: 3),
            new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null),
            new State("waiting",
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("look",
                    new EntityExistsTransition("Lair Ghost Knight", 14, "room set"),
                    new TimedTransition(600, "place")
                    ),
                new State("place",
                    new TossObject("Lair Ghost Knight", 2.83, 135, coolDown: 999999),
                    new TossObject("Lair Ghost Knight", 2.83, 315, coolDown: 999999),
                    new TossObject("Lair Ghost Paladin", 2.83, 45, coolDown: 999999),
                    new TossObject("Lair Ghost Paladin", 2.83, 225, coolDown: 999999),
                    new Spawn("Lair Ghost Archer", 2, 1),
                    new Spawn("Lair Ghost Mage", 2, 1),
                    new Spawn("Lair Ghost Rogue", 2, 1),
                    new Spawn("Lair Ghost Warrior", 2, 1),
                    new TimedTransition(200, "room set")
                    ),
                new State("room set",
                    new PlayerWithinTransition(10, "spiral")
                    )
                ),
            new State("spiral", SeptWith(SeptVolleys(8, 400, 3200, SeptSpiral, 3, 120, 255 + 120, 15),
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new EntitiesNotExistsTransition(30, "1A", "Lair Ghost Archer", "Lair Ghost Knight", "Lair Ghost Mage",
                    "Lair Ghost Paladin", "Lair Ghost Rogue", "Lair Ghost Warrior"))
                ),
            new State("phase 1",
                new HpLessTransition(0.7, "rise 2"),
                new State("1A", SeptWith(SeptVolleys(8, 400, 3200, SeptWhite, 3, 120, 255 + 120, 15),
                    new Shoot(25, 3, 120, SeptTriple, coolDownOffset: 1, coolDown: 800),
                    new StayCloseToSpawn(EsWalk(0.37), 4),
                    new Wander(EsWalk(0.37)),
                    new State("1A shield",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "1A open")
                        ),
                    new State("1A open",
                        new TimedTransition(7300, "1B")
                        ))
                    ),
                new State("1B",
                    SeptWith(SeptVolleys(4, 610, 4060, SeptArrow, 3, 15),
                        SeptWith(SeptVolleys(10, 200, 4060, SeptArrow, start: 2030),
                            new Shoot(25, 12, 30, SeptRing, fixedAngle: SeptRingAt(270), coolDown: 2030),
                            new Follow(EsWalk(0.46), 15, 3),
                            new TimedTransition(7300, "1A")))
                    )
                ),
            new State("phase 2",
                new Shoot(25, 12, 30, SeptRing, fixedAngle: SeptRingAt(285), coolDownOffset: 2000, coolDown: 4830),
                new Shoot(25, 12, 30, SeptRing, fixedAngle: SeptRingAt(300), coolDownOffset: 3610, coolDown: 4830),
                new Shoot(25, 12, 30, SeptRing, fixedAngle: SeptRingAt(315), coolDownOffset: 5220, coolDown: 4830),
                new StayCloseToSpawn(EsWalk(0.23), 3),
                new Wander(EsWalk(0.23)),
                new State("rise 2",
                    new Flash(0x4F94CD, 0.2, 10),
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new TimedTransition(2000, "2 shield")
                    ),
                new State("2 shield",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2000, "2 open")
                    ),
                new State("2 open",
                    new HpLessTransition(0.5, "3B")
                    )
                ),
            new State("phase 3",
                new HpLessTransition(0.33, "rise 4"),
                new ReturnToSpawn(EsWalk(0.5)),
                new State("3B",
                    SeptWith(SeptVolleys(7, 200, 2220, SeptBlue, 8, 45, 280 + 157.5, 10),
                        new TimedTransition(8880, "3A"))
                    ),
                new State("3A",
                    new Shoot(25, 8, 45, SeptBlueBig, fixedAngle: 202.5 + 157.5, coolDownOffset: 1, coolDown: 3620),
                    new Shoot(25, 8, 45, SeptBlueBig, fixedAngle: 225 + 157.5, coolDownOffset: 1811, coolDown: 3620),
                    new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 400, coolDown: 1000),
                    new TimedTransition(8880, "3B")
                    )
                ),
            new State("phase 4",
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 2400, coolDown: 1000),
                new State("rise 4",
                    new Flash(0x4F94CD, 0.2, 10),
                    new TimedTransition(2000, "summon")
                    ),
                new State("summon",
                    new Spawn("Ghost Warrior of Septavius", 3, 1),
                    new Spawn("Ghost Mage of Septavius", 2, 1),
                    new Spawn("Ghost Rogue of Septavius", 2, 1),
                    new TimedTransition(400, "guarded")
                    ),
                new State("guarded",
                    new EntitiesNotExistsTransition(30, "5", "Ghost Warrior of Septavius", "Ghost Mage of Septavius",
                        "Ghost Rogue of Septavius")
                    )
                ),
            new State("5",
                new Shoot(25, 12, 30, SeptRing, fixedAngle: SeptRingAt(270), coolDownOffset: 1, coolDown: 1610),
                new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 1000, coolDown: 1000),
                new Wander(EsWalk(0.05))
                )
            );

        private _ UndeadLair = () => UndeadLairBehaviours(Behav(), false);
        private _ ElderUndeadLair = () => UndeadLairBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor UndeadLairBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
                // the Elder one fights as the heroic lair's (BehaviorDb.ElderHeroic.cs)
                .Init(E("Septavius the Ghost God"),
                    elder ? HeroicSeptavius() : SeptaviusFight(),
                new Threshold(0.01,
                    new ItemLoot("Septavius Generator", elder ? 0.02 : 0.01),
                    new ItemLoot("Kythal the Necromancer Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Skeletal Guardian Generator", elder ? 0.03 : 0.015),
                    new TierLoot(11, ItemType.Weapon, 0.07),
                    new TierLoot(11, ItemType.Armor, 0.07),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.07),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.07),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Doom Bow", 0.01),
                    new ItemLoot("Undead Lair Key", 0.009, 0, 0.03),
                    new ItemLoot("The Ghost God's Grasp", elder ? 0.006 : 0.003)
                    ), Elder("Septavius the Ghost God"),
                ElderLoot(0.01, new ItemLoot("Elder Undead Lair Key", 0.009)))
            .Init(elder ? SeptaviusOrb : null, SpiritOrb())
            // the map's Doomed Realms helper would drop a second portal when Septavius dies
            .Init(E("Septavius Summoner"), new State(new Decay(0)))
            .Init(E("Ghost Mage of Septavius"),
                new State(
                    new Prioritize(
                        new Protect(0.625, N("Septavius the Ghost God"), protectionRange: 6),
                        new Follow(0.75, range: 7)
                        ),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Ghost Mage of Septavius"))
            .Init(E("Ghost Rogue of Septavius"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Ghost Rogue of Septavius"))
            .Init(E("Ghost Warrior of Septavius"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Ghost Warrior of Septavius"))
            .Init(E("Lair Ghost Archer"),
                new State(
                    new Prioritize(
                        new Protect(0.625, N("Septavius the Ghost God"), protectionRange: 6),
                        new Follow(0.75, range: 7)
                        ),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Lair Ghost Archer"))
            .Init(E("Lair Ghost Knight"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Lair Ghost Knight"))
            .Init(E("Lair Ghost Mage"),
                new State(
                    new Prioritize(
                        new Protect(0.625, N("Septavius the Ghost God"), protectionRange: 6),
                        new Follow(0.75, range: 7)
                        ),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ), Elder("Lair Ghost Mage"))
            .Init(E("Lair Ghost Paladin"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000)),
                    new HealSelf(coolDown: Cd(5000))
                    ), Elder("Lair Ghost Paladin"))
            .Init(E("Lair Ghost Rogue"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ),
                new ItemLoot("Magic Potion", 0.25),
                new ItemLoot("Health Potion", 0.25), Elder("Lair Ghost Rogue"))
            .Init(E("Lair Ghost Warrior"),
                new State(
                    new Follow(0.75, range: 1),
                    new Wander(0.4),
                    new Shoot(8, 1, coolDown: Cd(1000))
                    ),
                new ItemLoot("Magic Potion", 0.25),
                new ItemLoot("Health Potion", 0.25), Elder("Lair Ghost Warrior"))

            .Init(E("Lair Skeleton"),
                new State(
                    new Shoot(6),
                    new Prioritize(
                        new Follow(1, range: 1),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Skeleton"))
            // the heroic lair's monsters in the Elder one (BehaviorDb.ElderHeroic.cs): some
            // skeletons lie as bones that rise, some giants stand as armour that wakes, and one
            // skeleton king may be the Spectral Skeleton
            .Becomes(elder ? "Elder Lair Skeleton" : null, (LivingSkeleton, 0.35, 0))
            .Init(elder ? LivingSkeleton : null, ElderLivingSkeleton(), Elder("Lair Skeleton"))
            .Init(E("Lair Skeleton King"),
                new State(
                    new Shoot(10, 3, shootAngle: 10),
                    new Prioritize(
                        new Follow(1, range: 7),
                        new Wander(0.4)
                        )
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Skeleton King"))
            .Becomes(elder ? "Elder Lair Skeleton King" : null, (SpectralSkeleton, 0.35, 1))
            .Init(elder ? SpectralSkeleton : null, ElderSpectralSkeleton(),
                new ItemLoot("Potion of Wisdom", 0.5),
                new ItemLoot("Doom Bow", 0.005),
                new TierLoot(10, ItemType.Weapon, 0.1),
                new TierLoot(10, ItemType.Armor, 0.1),
                Elder("Lair Skeleton King"))
            .Init(E("Lair Skeleton Mage"),
                new State(
                    new Shoot(10),
                    new Prioritize(
                        new Follow(1, range: 7),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Skeleton Mage"))
            .Init(E("Lair Skeleton Swordsman"),
                new State(
                    new Shoot(5),
                        new Follow(1, range: 5),
                        new Wander(0.5)
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Skeleton Swordsman"))
            .Init(E("Lair Skeleton Veteran"),
                new State(
                    new Shoot(5),
                    new Prioritize(
                        new Follow(1, range: 5),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Skeleton Veteran"))
            .Init(E("Lair Mummy"),
                new State(
                    new Shoot(10),
                    new Prioritize(
                        new Follow(0.9, range: 7),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Mummy"))
            .Init(E("Lair Mummy King"),
                new State(
                    new Shoot(10),
                    new Prioritize(
                        new Follow(0.9, range: 7),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Mummy King"))
            .Init(E("Lair Mummy Pharaoh"),
                new State(
                    new Shoot(10),
                    new Prioritize(
                        new Follow(0.9, range: 7),
                        new Wander(0.4)
                        )
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Mummy Pharaoh"))

            .Init(E("Lair Big Brown Slime"),
                new State(
                    new Shoot(10, 3, shootAngle: 10, coolDown: Cd(500)),
                    new Wander(0.1),
                    new TransformOnDeath(N("Lair Little Brown Slime"), 1, 6, 1)
                    // new SpawnOnDeath(N("Lair Little Brown Slime"), 1.0, 6)
                    ), Elder("Lair Big Brown Slime"))
            .Init(E("Lair Little Brown Slime"),
                new State(
                    new Shoot(10, 3, shootAngle: 10, coolDown: Cd(500)),
                    new Protect(0.1, N("Lair Big Brown Slime"), acquireRange: 5, protectionRange: 2),
                    new Wander(0.1)
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Little Brown Slime"))
            .Init(E("Lair Big Black Slime"),
                new State(
                    new Shoot(10, coolDown: Cd(1000)),
                    new Wander(0.1),
                    new TransformOnDeath(N("Lair Little Black Slime"), 1, 4, 1)
                    //new SpawnOnDeath(N("Lair Medium Black Slime"), 1.0, 4)
                    ), Elder("Lair Big Black Slime"))
            .Init(E("Lair Medium Black Slime"),
                new State(
                    new Shoot(10, coolDown: Cd(1000)),
                    new Wander(0.1),
                    new TransformOnDeath(N("Lair Little Black Slime"), 1, 4, 1)
                    // new SpawnOnDeath(N("Lair Little Black Slime"), 1.0, 4)
                    ), Elder("Lair Medium Black Slime"))
            .Init(E("Lair Little Black Slime"),
                new State(
                    new Shoot(10, coolDown: Cd(1000)),
                    new Wander(0.1)
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Little Black Slime"))

            .Init(E("Lair Construct Giant"),
                new State(
                    new Prioritize(
                        new Follow(0.8, range: 7),
                        new Wander(0.4)
                        ),
                    new Shoot(10, 3, shootAngle: 20, coolDown: Cd(1000)),
                    new Shoot(10, projectileIndex: 1, coolDown: Cd(1000))
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Construct Giant"))
            .Becomes(elder ? "Elder Lair Construct Giant" : null, (LivingArmor, 0.4, 0))
            .Init(elder ? LivingArmor : null, ElderLivingArmor(), Elder("Lair Construct Giant"))
            .Init(E("Lair Construct Titan"),
                new State(
                    new Prioritize(
                        new Follow(0.8, range: 7),
                        new Wander(0.4)
                        ),
                    new Shoot(10, 3, shootAngle: 20, coolDown: Cd(1000)),
                    new Shoot(10, 3, shootAngle: 20, projectileIndex: 1, coolDownOffset: 100, coolDown: Cd(2000))
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Construct Titan"))

            .Init(E("Lair Brown Bat"),
                new State(
                    new Wander(0.1),
                    new Charge(3, 8, 2000),
                    new Shoot(3, coolDown: Cd(1000))
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Brown Bat"))
            .Init(E("Lair Ghost Bat"),
                new State(
                    new Wander(0.1),
                    new Charge(3, 8, 2000),
                    new Shoot(3, coolDown: Cd(1000))
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Ghost Bat"))

            .Init(E("Lair Reaper"),
                new State(
                    new Shoot(3),
                    new Follow(1.3, range: 1),
                    new Wander(0.1)
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Reaper"))
            .Init(E("Lair Vampire"),
                new State(
                    new Shoot(9, predictive: 1, coolDown: Cd(500)),
                    // up close, the heavy Green Bolt
                    new Shoot(3, projectileIndex: 1, coolDown: Cd(1000)),
                    new Follow(1.3, range: 1),
                    new Wander(0.1)
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Health Potion", 0.05), Elder("Lair Vampire"))
            .Init(E("Lair Vampire King"),
                new State(
                    new Shoot(9, predictive: 1, coolDown: Cd(500)),
                    // up close, the heavy Green Bolt
                    new Shoot(3, projectileIndex: 1, coolDown: Cd(1000)),
                    new Follow(1.3, range: 1),
                    new Wander(0.1)
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.5,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    ), Elder("Lair Vampire King"))

            .Init(E("Lair Grey Spectre"),
                new State(
                    new Wander(0.1),
                    new Shoot(10, coolDown: Cd(1000)),
                    new Grenade(2.5, 50, 8, coolDown: Cd(1000))
                    ), Elder("Lair Grey Spectre"))
            .Init(E("Lair Blue Spectre"),
                new State(
                    new Wander(0.1),
                    new Shoot(10, coolDown: Cd(1000)),
                    new Grenade(2.5, 70, 8, coolDown: Cd(1000))
                    ), Elder("Lair Blue Spectre"))
            .Init(E("Lair White Spectre"),
                new State(
                    new Wander(0.1),
                    new Shoot(10, coolDown: Cd(1000)),
                    new Grenade(2.5, 90, 8, coolDown: Cd(1000))
                    ),
                new Threshold(0.5,
                    new TierLoot(4, ItemType.Ability, 0.15)
                    ), Elder("Lair White Spectre"))
            .Init(E("Lair Burst Trap"),
                elder ? HeroicTrap(false) : new State(
                    new State("FinnaBustANut",
                        new PlayerWithinTransition(3, "Aaa")
                        ),
                    new State("Aaa",
                        new Shoot(8.4, count: 12, projectileIndex: 0),
                        new Suicide()
                        )), Elder("Lair Burst Trap"))
            // the heroic lair's other traps, in the burst traps' places
            .Becomes(elder ? "Elder Lair Burst Trap" : null, (BoomerangTrap, 0.25, 0), (SilenceTrap, 0.25, 0), (SplitTrap, 0.25, 0))
            .Init(elder ? BoomerangTrap : null, BoomerangTrapFight())
            .Init(elder ? SilenceTrap : null, SilenceTrapFight())
            .Init(elder ? SplitTrap : null, SplitTrapFight())
            .Init(elder ? SpiralTrap : null, SpiralTrapFight())
            .Init(E("Lair Blast Trap"),
                elder ? HeroicTrap(true) : new State(
                    new State("FinnaBustANut",
                        new PlayerWithinTransition(3, "Aaa")
                        ),
                    new State("Aaa",
                        new Shoot(25, projectileIndex: 0, count: 12, coolDown: Cd(3000)),
                        new Suicide()
                        )), Elder("Lair Blast Trap"))
            .Becomes(elder ? "Elder Lair Blast Trap" : null, (SpiralTrap, 0.4, 0));
        }
    }
}
