#region

using System.Linq;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using Shared.resources;
using WorldServer.logic.transitions;

#endregion

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ ForbiddenJungle = () => ForbiddenJungleBehaviours(Behav(), false);
        private _ ElderForbiddenJungle = () => ForbiddenJungleBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor ForbiddenJungleBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);

            return db
            .Init(E("Great Coil Snake"),
                new State(
                    new DropPortalOnDeath("Forbidden Jungle Portal", 65),
                    new Prioritize(
                        new StayCloseToSpawn(1, 5),
                        new Wander(1)
                        ),
                    new State("Waiting",
                        new PlayerWithinTransition(15, "Attacking")
                        ),
                    new State("Attacking",
                        new Shoot(10, projectileIndex: 0, coolDown: Cd(700), coolDownOffset: 600),
                        new Shoot(10, 10, 36, 1, coolDown: Cd(2000)),
                        new TossObject(N("Great Snake Egg"), 4, 0, 5000, coolDownOffset: 0),
                        new TossObject(N("Great Snake Egg"), 4, 90, 5000, 600),
                        new TossObject(N("Great Snake Egg"), 4, 180, 5000, 1200),
                        new TossObject(N("Great Snake Egg"), 4, 270, 5000, 1800),
                        new NoPlayerWithinTransition(30, "Waiting")
                        )
                    ), Elder("Great Coil Snake"))
            .Init(E("Great Snake Egg"),
                new State(
                    new TransformOnDeath(N("Great Temple Snake"), 1, 2),
                    new State("Wait",
                        new TimedTransition(2500, "Explode"),
                        new PlayerWithinTransition(2, "Explode")
                        ),
                    new State("Explode",
                        new Suicide()
                        )
                    ), Elder("Great Snake Egg"))
            .Init(E("Great Temple Snake"),
                new State(
                    new Prioritize(
                        new Follow(1.5),
                        new Wander(1)
                        ),
                    new Shoot(10, 2, 7, 0, coolDown: Cd(1000), coolDownOffset: 0),
                    new Shoot(10, 6, 60, 1, coolDown: Cd(2000), coolDownOffset: 600)
                    ), Elder("Great Temple Snake"));
        }

        // the tribe, the basilisks and the totems of its clearings (terrain/JungleLayout.cs), as Exalted
        // Sanctum's server has them. The Secluded Thicket's brood are the same basilisks.
        private _ ForbiddenJungleTribe = () => ForbiddenJungleTribeBehaviours(Behav(), false);
        private _ ElderForbiddenJungleTribe = () => ForbiddenJungleTribeBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor ForbiddenJungleTribeBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops Drop(string item, double chance) => new Threshold(0.01, new ItemLoot(item, chance));

            return db
            // keeps its distance, spitting acid, then a triple beam whose heavier parts fly faster
            .Init(E("Basilisk"),
                new State(
                    new Prioritize(
                        new StayBack(0.35, 6),
                        new Follow(0.35, 10, 7)
                        ),
                    new State("Acid",
                        new Shoot(10, projectileIndex: 0, coolDown: Cd(400)),
                        new TimedTransition(1200, "Beam")
                        ),
                    new State("Beam",
                        new Shoot(10, projectileIndex: 1, coolDown: Cd(800)),
                        new Shoot(10, projectileIndex: 2, coolDown: Cd(800)),
                        new Shoot(10, projectileIndex: 3, coolDown: Cd(800)),
                        new TimedTransition(2400, "Acid")
                        )
                    ),
                Drop("Basilisk Hide Armor", 0.02), Drop("Pollen Powder", 0.15), Elder("Basilisk"))
            // stays by its parent while there is one, then hunts
            .Init(E("Basilisk Baby"),
                new State(
                    new Prioritize(
                        new Protect(1.2, N("Basilisk"), 12, 6, 3),
                        new Follow(1.2, 10, 3.5),
                        new Wander(0.5)
                        ),
                    new Shoot(8, coolDown: Cd(1200)),
                    new Shoot(8, coolDownOffset: Cd(400), coolDown: Cd(1200))
                    ),
                Drop("Basilisk Hide Armor", 0.02), Elder("Basilisk Baby"))
            // the tribe's bonfire: burns whoever stands in it, throws six fireballs in a row, and heals
            // the tribe, who dance round it
            .Init(E("Jungle Fire"),
                new State(
                    new Shoot(15, projectileIndex: 0, fixedAngle: 0, coolDown: 5000),
                    new State("Fire", JungleVolley(6, 200, 1800, 1, elder)),
                    new HealGroup(5, "Jungle Men", 3000, 30)
                    ),
                new Threshold(0.01, new TierLoot(5, ItemType.Weapon, 0.05)), Elder("Jungle Fire"))
            // wakes spirits for as long as it stands
            .Init(E("Jungle Totem"),
                new State(
                    new Shoot(10, 9, 20, coolDown: Cd(1600)),
                    new KeepMinions(N("Totem Spirit"), 5, Cd(3600))
                    ),
                Drop("Pollen Powder", 0.15), Elder("Jungle Totem"))
            .Init(E("Totem Spirit"),
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.35, 3),
                        new Wander(0.35)
                        ),
                    new Shoot(8, coolDown: Cd(800)),
                    new Shoot(8, coolDownOffset: Cd(200), coolDown: Cd(800))
                    ),
                Drop("Magic Potion", 0.08), Elder("Totem Spirit"))
            .Init(E("Mask Hunter"),
                new State(
                    new Prioritize(
                        new Orbit(2.5, 3, 10, N("Jungle Fire"), speedVariance: 0.25, radiusVariance: 0.1),
                        new Follow(0.5, 10, 3),
                        new Wander(0.5)
                        ),
                    new Shoot(10, coolDown: Cd(1000)),
                    new Shoot(10, coolDownOffset: Cd(200), coolDown: Cd(1000))
                    ),
                Drop("Pollen Powder", 0.15), Elder("Mask Hunter"))
            .Init(E("Mask Shaman"),
                new State(
                    new Prioritize(
                        new Orbit(1.8, 3, 10, N("Jungle Fire"), speedVariance: 0.2, radiusVariance: 0.1),
                        new Follow(0.36, 15, 6),
                        new Wander(0.36)
                        ),
                    new Shoot(10, 8, 45, fixedAngle: 337.5, coolDown: Cd(600)),
                    new HealGroup(5, "Jungle Men", 3000, 30)
                    ),
                Drop("Pollen Powder", 0.15), Elder("Mask Shaman"))
            // away from a fire it dances round the player
            .Init(E("Mask Warrior"),
                new State(
                    new Prioritize(
                        new Orbit(2.85, 3, 10, N("Jungle Fire"), speedVariance: 0.3, radiusVariance: 0.1),
                        new Orbit(2.85, 2.5, 10, speedVariance: 0.3, radiusVariance: 0.1),
                        new Wander(0.41)
                        ),
                    new Shoot(5, 8, 45, coolDown: Cd(600))
                    ),
                Drop("Pollen Powder", 0.15), Elder("Mask Warrior"));
        }

        // `count` aimed shots `step` ms apart, again every `period` ms, with what else the state does
        private static IStateChildren[] JungleVolley(int count, int step, int period, int projectile, bool elder, params IStateChildren[] also) =>
            Enumerable.Range(0, count).Select(i => (IStateChildren)new Shoot(25, projectileIndex: projectile,
                coolDownOffset: ElderCooldown(step * i, elder), coolDown: ElderCooldown(period, elder))).Concat(also).ToArray();

        // Mixcoatl: asleep among his four Boss Totems until struck. He dances where he slept, unhurt,
        // while the totems call spirits, then fights for ten seconds with a wheel of powershots or a
        // run of fireballs. At half health he rallies inside the totems' walls of fire, then charges.
        private _ ForbiddenJungleMixcoatl = () => ForbiddenJungleMixcoatlBehaviours(Behav(), false);
        private _ ElderForbiddenJungleMixcoatl = () => ForbiddenJungleMixcoatlBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor ForbiddenJungleMixcoatlBehaviours(Ctor db, bool elder)
        {
            const int Once = 100000;
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);
            // raised by a Necromantic Relic, he is his Elder form's Empowered copy: totems serve him too
            string[] bosses = elder && InitGameData.IdToObjectType.ContainsKey("Empowered " + N("Mixcoatl the Masked God"))
                ? new[] { N("Mixcoatl the Masked God"), "Empowered " + N("Mixcoatl the Masked God") } : new[] { N("Mixcoatl the Masked God") };

            // three powershots each way round in turn
            IStateChildren[] Wheel(string then) => Enumerable.Range(0, 8)
                .Select(i => (IStateChildren)new Shoot(25, 3, 11, 1, fixedAngle: i * 45, coolDownOffset: Cd(i * 200), coolDown: Once))
                .Append(new TimedTransition(Cd(3200), then)).ToArray();

            return db
            .Init(E("Mixcoatl the Masked God"),
                new State(
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Jungle Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    new ScaleHP2(20),
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new DropPortalOnDeath("Secluded Thicket Portal", 0.5, xAdjustment: 2),
                    // away from his clearing (raised, or in the Arena) he sets up totems of his own
                    new State("Totems",
                        new EntityExistsTransition(N("Boss Totem"), 15, "Asleep"),
                        new TossObject(N("Boss Totem"), 8.49, 45, coolDown: Once, coolDownOffset: 200),
                        new TossObject(N("Boss Totem"), 8.49, 135, coolDown: Once, coolDownOffset: 200),
                        new TossObject(N("Boss Totem"), 8.49, 225, coolDown: Once, coolDownOffset: 200),
                        new TossObject(N("Boss Totem"), 8.49, 315, coolDown: Once, coolDownOffset: 200),
                        new TimedTransition(1000, "Asleep")
                        ),
                    new State("Asleep",
                        new HpLessTransition(0.9995, "Wake")
                        ),
                    new State("Wake",
                        new Taunt("Who dares disturb the masked god?"),
                        new TimedTransition(0, "Dance")
                        ),
                    new State("Dance",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new SetAltTexture(3, 6, 200, true),
                        new ReturnToSpawn(1.26, 0.2),
                        new Order(20, N("Boss Totem"), "Spirits"),
                        new TimedTransition(4000, "Fight")
                        ),
                    new State("Fight",
                        new SetAltTexture(0),
                        new Order(20, N("Boss Totem"), "Still"),
                        new Prioritize(
                            new StayCloseToSpawn(0.3, 6),
                            new Wander(0.3)
                            ),
                        new HpLessTransition(0.5, "Rally"),
                        new TimedTransition(10300, "Dance"),
                        new State("Pick",
                            new TimedRandomTransition(0, false, "Wheel", "Fireballs")
                            ),
                        new State("Wheel", Wheel("Pick")),
                        new State("Fireballs", JungleVolley(6, 200, Once, 2, elder, new TimedTransition(Cd(1600), "Pick")))
                        ),
                    new State("Rally",
                        new Taunt("Burn!"),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new SetAltTexture(1, 2, 200, true),
                        new ReturnToSpawn(1.26, 0.2),
                        new Order(20, N("Boss Totem"), "Walls"),
                        new Shoot(25, 8, 45, 0, fixedAngle: 22.5, coolDownOffset: 600, coolDown: Cd(400)),
                        new TimedTransition(4000, "Charge")
                        ),
                    new State("Charge",
                        new SetAltTexture(0),
                        new Order(20, N("Boss Totem"), "Slow walls"),
                        new Prioritize(
                            new StayCloseToSpawn(0.63, 6),
                            new Follow(0.63, 12, 1),
                            new Wander(0.63)
                            ),
                        new State("Pick 2",
                            new TimedRandomTransition(0, false, "Ring", "Ring", "Wheel 2")
                            ),
                        new State("Ring",
                            new Shoot(25, 8, 45, 0, coolDown: Once),
                            new TimedTransition(Cd(1000), "Pick 2")
                            ),
                        new State("Wheel 2", Wheel("Pick 2"))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Dexterity", 1),
                    new ItemLoot("Mark of Mixcoatl", 0.02),
                    new TierLoot(5, ItemType.Weapon, 0.25),
                    new TierLoot(6, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Armor, 0.25),
                    new TierLoot(5, ItemType.Armor, 0.15),
                    new ItemLoot("Pollen Powder", 0.2),
                    new ItemLoot("Staff of the Crystal Serpent", 0.01),
                    new ItemLoot("Cracked Crystal Skull", 0.01),
                    new ItemLoot("Robe of the Tlatoani", 0.01),
                    new ItemLoot("Crystal Bone Ring", 0.01),
                    new ItemLoot("Quill of the Plumed Serpent", elder ? 0.006 : 0.003)
                    ), Elder("Mixcoatl the Masked God"),
                // the Elder dungeon's Potion of Max
                ElderLoot(0.01,
                    new ItemLoot("Potion of Max Dexterity", 0.025),
                    new ItemLoot("Elder Jungle Key", 0.01)))
            // what they do is Mixcoatl's to order, and they fall with him
            .Init(E("Boss Totem"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new EntitiesNotExistsTransition(40, "Gone", bosses),
                    new State("Still"),
                    new State("Spirits",
                        new TossObject(N("Totem Spirit"), 0, 0, coolDown: 3000, coolDownOffset: 800, densityRange: 8, maxDensity: 4),
                        new TimedTransition(4400, "Still")
                        ),
                    new State("Walls",
                        new Shoot(25, 6, 60, fixedAngle: 30, coolDownOffset: 800, coolDown: 600),
                        new Shoot(25, 6, 60, fixedAngle: 0, coolDownOffset: 1000, coolDown: 600)
                        ),
                    new State("Slow walls",
                        new Shoot(25, 6, 60, fixedAngle: 30, coolDownOffset: 2200, coolDown: Cd(3000)),
                        new Shoot(25, 6, 60, fixedAngle: 0, coolDownOffset: 2800, coolDown: Cd(3000))
                        ),
                    new State("Gone",
                        new Suicide()
                        )
                    ), Elder("Boss Totem"));
        }
    }
}
