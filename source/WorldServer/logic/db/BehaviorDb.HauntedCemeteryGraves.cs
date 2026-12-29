using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using WorldServer.logic.behaviors.@new.movements;
namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ HauntedCemeteryGraves = () => HauntedCemeteryGravesBehaviours(Behav(), false);
        private _ ElderCemeteryGraves = () => HauntedCemeteryGravesBehaviours(Behav(), true);

        private static Ctor HauntedCemeteryGravesBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);
            return db
            .Init(E("Area 3 Controller"), CemeteryArea(N, "Haunted Cemetery Final Rest Portal", 11, 500,
                "Your prowess in battle is impressive... and most annoying. This round shall crush you.",
                wave: ["Arena Risen Warrior", "Arena Risen Archer", "Arena Risen Mage", "Arena Risen Brawler"], last: ["Arena Grave Caretaker", "Arena Blue Flame"]))
            .Init(E("Arena Risen Brawler"),
                new State(
                    new Shoot(radius: 10, count: 3, shootAngle: 10, projectileIndex: 0, coolDown: 2000),
                    new Prioritize(
                        new Orbit(speed: 0.7, radius: 1, acquireRange: 14, target: null),
                        new Follow(speed: 0.6, acquireRange: 10, range: 7)
                    )
                )
            )
            .Init(E("Arena Risen Warrior"),
                new State(
                    new Shoot(radius: 4, projectileIndex: 0, coolDown: 1200),
                    new Prioritize(
                        new Follow(speed: 0.9, acquireRange: 10, range: 1.2),
                        new Orbit(speed: 0.4, radius: 3, acquireRange: 10, target: null)
                    )
                )
            )
            .Init(E("Arena Risen Mage"),
                new State(
                    new Shoot(radius: 10, projectileIndex: 0, coolDown: 1000),
                    new Prioritize(
                        new Follow(speed: 0.9, acquireRange: 10, range: 7),
                        new Orbit(speed: 0.4, radius: 3, acquireRange: 10,target: null)
                    ),
                    new HealGroup(range: 7, group: "Hallowrena", coolDown: 2500, healAmount: 175)
                )
            )
            .Init(E("Arena Risen Archer"),
                new State(
                    new Shoot(radius: 10, count: 3, shootAngle: 33, projectileIndex: 0, coolDown: 3000),
                    new Shoot(radius: 10, count: 1, projectileIndex: 1, coolDown: 1300),
                    new Prioritize(
                        new Orbit(speed: 0.4, radius: 6, acquireRange: 10, target: null),
                        new Follow(speed: 0.8, acquireRange: 10, range: 7)
                    )
                )
            )
            .Init(E("Arena Blue Flame"),
                new State(
                    new State("Ini",
                        new Orbit(speed: 1.6, radius: 1.5, acquireRange: 15, target: N("Arena Grave Caretaker")),
                        // (round the Elder Caretaker raised again too, core/resurrection)
                        elder ? new Orbit(speed: 1.6, radius: 1.5, acquireRange: 15, target: "Empowered Elder Arena Grave Caretaker") : null,
                        new PlayerWithinTransition(dist: 3, targetState: "AttackPlayer", seeInvis: true),
                        // its Caretaker gone, it seeks the players out rather than waiting
                        // where he left it (in the Arena, it held the next wave back)
                        elder
                            ? new EntitiesNotExistsTransition(20, "Hunt", N("Arena Grave Caretaker"), "Empowered Elder Arena Grave Caretaker")
                            : new EntitiesNotExistsTransition(20, "Hunt", N("Arena Grave Caretaker"))
                    ),
                    new State("Hunt",
                        new Prioritize(
                            new Follow(speed: 1, acquireRange: 30, range: 0.5),
                            new Wander(speed: 0.5)
                        ),
                        new PlayerWithinTransition(dist: 1, targetState: "Explode", seeInvis: true)
                    ),
                    new State("AttackPlayer",
                        new Charge(speed: 4.1, range: 9),
                        new PlayerWithinTransition(dist: 1, targetState: "Explode", seeInvis: true),
                        new PlayerWithinTransition(dist: 4, targetState: "Follow", seeInvis: true)
                    ),
                    new State("Follow",
                        new Follow(speed: 1, acquireRange: 6, range: 0.5),
                        new PlayerWithinTransition(dist: 1, targetState: "Explode", seeInvis: true)
                    ),
                    new State("Explode",
                        new Shoot(radius: 6, count: 10, shootAngle: 36, projectileIndex: 0, fixedAngle: 18),
                        new Suicide()
                    )
                )
            )
            .Init(E("Arena Grave Caretaker"),
                new State(
                    new ScaleHP2(elder ? 15 : 35),
                    new State("Ini",
                        new Prioritize(
                            new StayBack(speed: 0.6, distance: 4, entity: null),
                            new Wander(speed: 0.3)
                        ),
                        new Shoot(radius: 8, count: 1, projectileIndex: 0, coolDown: 1000),
                        new Shoot(radius: 8, count: 2, shootAngle: 45, projectileIndex: 1, coolDown: 1000),
                        new Spawn(children: N("Arena Blue Flame"), maxChildren: 5, initialSpawn: 0, coolDown: 1000, givesNoXp: true),
                        new TimedTransition(time: 10000, targetState: "Circle")
                    ),
                    new State("Circle",
                        new Orbit(speed: 0.8, radius: 3, acquireRange: 10, target: null),
                        new Shoot(radius: 8, count: 2, shootAngle: 45, projectileIndex: 1, coolDown: 1000),
                        new Spawn(children: N("Arena Blue Flame"), maxChildren: 5, initialSpawn: 0, coolDown: 2000, givesNoXp: true),
                        elder ? new HpLessTransition(threshold: 0.4, targetState: "Burial") : null,
                        new TimedTransition(time: 8000, targetState: "Ini")
                    ),
                    // the Elder Caretaker's Last Burial, below 40% (each time he would circle): he
                    // stands his ground armoured, a ring of graves opening round him, each giving
                    // up a blue flame that rushes in, while two crosses of angry ghosts and
                    // blinding spinners turn round him
                    new State("Burial",
                        new Taunt(true, "Every grave in this yard has room for one more. I dug yours myself."),
                        new Flash(0xFF60A0FF, 0.2, 8),
                        new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 0, coolDown: 3000),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 60, coolDown: 3000, coolDownOffset: 250),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 120, coolDown: 3000, coolDownOffset: 500),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 180, coolDown: 3000, coolDownOffset: 750),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 240, coolDown: 3000, coolDownOffset: 1000),
                        new TossObject(N("Arena Blue Flame"), range: 6, angle: 300, coolDown: 3000, coolDownOffset: 1250),
                        new Shoot(radius: 20, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 0, rotateAngle: 10, coolDown: 250),
                        new Shoot(radius: 20, count: 4, shootAngle: 90, projectileIndex: 1, fixedAngle: 45, rotateAngle: -8, coolDown: 500),
                        new TimedTransition(time: 9000, targetState: "Ini")
                    )
                ),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 0.3, 3),
                    new ItemLoot("Potion of Wisdom", 0.3)
                ),
                ElderLoot(0.03,
                    new ItemLoot("Potion of Max Wisdom", 0.025),
                    new ItemLoot("Elder Cemetery Key", 0.01)
                    ),
                ElderLoot(0.0001,
                    new TierLoot(13, ItemType.Weapon, .1),
                    new TierLoot(14, ItemType.Armor, .1),
                    new TierLoot(6, ItemType.Ability, .1),
                    new TierLoot(6, ItemType.Ring, .1)
                    )
            );
        }
    }
}
