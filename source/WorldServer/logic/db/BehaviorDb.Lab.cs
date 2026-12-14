using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Mad Lab, fought as Exalted Sanctum fights it (its logic/db/BehaviorDb.MadLab.cs, AGPL-3.0,
    // as this repository), with our health and loot. Its speeds are EsWalk's. Dr Terrible's and the
    // Horrific Creation's fights are LabFights.cs; the coils, the door and the portals MadLabWorld's.
    partial class BehaviorDb
    {
        private _ Lab = () => Behav()
            // His spawners, cages and bubble play their parts in his fight; they can't be hurt.
            .Init("Dr Terrible",
                new State(
                    new DrTerribleFight(),
                    new LabDeath((lab, host) => lab.DrTerribleDied(host))
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Support Bot Generator", 0.015),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Conducting Wand", 0.025),
                    new ItemLoot("Scepter of Fulmination", 0.01),
                    new ItemLoot("Robe of the Mad Scientist", 0.01),
                    new ItemLoot("Experimental Ring", 0.01)
                    )
            )
            .Init("Horrific Creation",
                new State(
                    new ScaleHP2(20),
                    new CreationFight(),
                    new LabDeath((lab, host) => lab.CreationDied(host))
                    ),
                new Threshold(0.01,
                    new ItemLoot("Horrific Creation Generator", 0.01),
                    new ItemLoot("Potion of Wisdom", 1)
                    )
            )
            // every Tesla Coil in the lab must break before the Creation's door opens
            .Init("Tesla Coil", new State(new LabDeath((lab, host) => lab.CoilDied(host))))
            .Init("Hexxer", new State(new VatHex(true)))
            .Init("DeHexxer", new State(new VatHex(false)))
            .Init("Red Gas Spawner UL", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Red Gas Spawner UR", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Red Gas Spawner LL", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Red Gas Spawner LR", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Monster Cage", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Dr Terrible Bubble", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init("Green Potion",
                new State(
                    new Flash(0xF44336, 0.1, 15),
                    new Shoot(0, 6, 60, 0, fixedAngle: 150, coolDownOffset: 1000, coolDown: 100000),
                    new Decay(1200)
                    )
            )
            .Init("Turret Attack",
                new State(
                    new Shoot(12, 2, 60, 0, coolDown: 1000),
                    new Decay(15000)
                    )
            )
            .Init("Mini Bot", LabMiniBot())
            .Init("Dr Terrible Mini Bot", LabMiniBot())
            .Init("Rampage Cyborg", LabRampageCyborg())
            .Init("Dr Terrible Rampage Cyborg", LabRampageCyborg())
            .Init("Escaped Experiment",
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 3), new Wander(EsWalk(0.41))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600),
                    new HealGroup(6, "Mad Lab", 2000, 300)
                    )
            )
            .Init("Dr Terrible Escaped Experiment",
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 12, 3), new Wander(EsWalk(0.41))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600)
                    )
            )
            .Init("Enforcer Bot 3000",
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 4), new Wander(EsWalk(0.41))),
                    new Shoot(8, 3, 30, 0, coolDown: 1600),
                    new Shoot(2.4, 3, 45, 1, coolDown: 1600),
                    new TransformOnDeath("Mini Bot"),
                    new TransformOnDeath("Mini Bot", probability: 0.5),
                    new TransformOnDeath("Mini Bot", probability: 0.5)
                    )
            )
            .Init("Crusher Abomination",
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 4), new Wander(EsWalk(0.41))),
                    new State("full",
                        new Shoot(10, 3, 30, 0, coolDown: 1000),
                        new HpLessTransition(0.75, "hurt")
                        ),
                    new State("hurt",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 1, coolDown: 1200),
                        new HpLessTransition(0.5, "half")
                        ),
                    new State("half",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 2, coolDown: 1200),
                        new HpLessTransition(0.25, "last")
                        ),
                    new State("last",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 3, coolDown: 1000)
                        )
                    )
            )
            // the old map's turrets (the fixed map, should a layout fail)
            .Init("West Automated Defense Turret",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Shoot(32, fixedAngle: 0, coolDown: new Cooldown(3000, 1000))
                    )
            )
            .Init("East Automated Defense Turret",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Shoot(32, fixedAngle: 180, coolDown: new Cooldown(3000, 1000))
                    )
            );

        private static State LabMiniBot() =>
            new State(
                new Prioritize(new Follow(EsWalk(0.41), 12, 2), new Wander(EsWalk(0.41))),
                new Shoot(10, 2, 30, 0, coolDown: 1600)
                );

        // chases you; enraged below 65%, and below 40% it flashes and bursts
        private static State LabRampageCyborg() =>
            new State(
                new Prioritize(new Follow(EsWalk(0.32), 12, 1), new Wander(EsWalk(0.32))),
                new State("chase",
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                    new HpLessTransition(0.4, "fuse"),
                    new HpLessTransition(0.65, "rage")
                    ),
                new State("rage",
                    new Flash(0xFF0000, 0.1, 15),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 1000),
                    new HpLessTransition(0.4, "fuse")
                    ),
                new State("fuse",
                    new Flash(0xFF0000, 0.1, 10),
                    new TimedTransition(1000, "blow")
                    ),
                new State("blow",
                    new Shoot(0, 8, 45, 2, fixedAngle: 0),
                    new Suicide()
                    )
                );
    }
}
