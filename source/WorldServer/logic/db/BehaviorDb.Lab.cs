using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Mad Lab, fought as Exalted Sanctum fights it (its logic/db/BehaviorDb.MadLab.cs, AGPL-3.0,
    // as this repository), with our health and loot. Its speeds are EsWalk's. Dr Terrible's and the
    // Horrific Creation's fights are LabFights.cs; the coils, the door and the portals MadLabWorld's.
    // The Elder Mad Lab (BehaviorDb.Elder.cs) is the same lab: Dr Terrible leads to it half the time.
    partial class BehaviorDb
    {
        private _ Lab = () => LabBehaviours(Behav(), false);
        private _ ElderLab = () => LabBehaviours(Behav(), true);

        private static Ctor LabBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            // His spawners, cages and bubble play their parts in his fight; they can't be hurt.
            .Init(E("Dr Terrible"),
                new State(
                    new LabDeath((lab, host) => lab.DrTerribleDied(host)),
                    // the regular Dr Terrible leads to the Elder Mad Lab half the time
                    new DropPortalOnDeath("Elder Mad Lab Portal", elder ? 0 : 0.5, xAdjustment: 3, timeout: 120),
                    new State("rounds",
                        new DrTerribleFight(),
                        elder ? new HpLessTransition(0.3, "meltdown") : null
                        ),
                    // below 30% he stays out of his bubble, and the gas floods all but a quarter of the room
                    elder ? new State("meltdown", new DrTerribleFight(meltdown: true), new GasFlood()) : null
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Support Bot Generator", 0.015),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Conducting Wand", elder ? 0.0375 : 0.025),
                    new ItemLoot("Scepter of Fulmination", elder ? 0.015 : 0.01),
                    new ItemLoot("Robe of the Mad Scientist", elder ? 0.015 : 0.01),
                    new ItemLoot("Experimental Ring", elder ? 0.015 : 0.01)
                    ),
                // Elder gear, a Potion of Max Wisdom and the key
                ElderLoot(0.01,
                    new ItemLoot("Potion of Max Wisdom", 0.025),
                    new ItemLoot("Elder Lab Key", 0.01)
                    ),
                ElderLoot(0.0001,
                    new TierLoot(13, ItemType.Weapon, .1),
                    new TierLoot(14, ItemType.Armor, .1),
                    new TierLoot(6, ItemType.Ability, .1),
                    new TierLoot(6, ItemType.Ring, .1)
                    )
            )
            .Init(E("Horrific Creation"),
                new State(
                    // the Elder version gains less health per extra player: its base is far higher
                    new ScaleHP2(elder ? 15 : 20),
                    new CreationFight(),
                    new LabDeath((lab, host) => lab.CreationDied(host))
                    ),
                new Threshold(0.01,
                    new ItemLoot("Horrific Creation Generator", 0.01),
                    new ItemLoot("Potion of Wisdom", 1)
                    ),
                // Elder gear, a Potion of Max Wisdom and the key
                ElderLoot(0.01,
                    new ItemLoot("Potion of Max Wisdom", 0.025),
                    new ItemLoot("Elder Lab Key", 0.01)
                    ),
                ElderLoot(0.0001,
                    new TierLoot(13, ItemType.Weapon, .1),
                    new TierLoot(14, ItemType.Armor, .1),
                    new TierLoot(6, ItemType.Ability, .1),
                    new TierLoot(6, ItemType.Ring, .1)
                    )
            )
            // every Tesla Coil in the lab must break before the Creation's door opens
            .Init(E("Tesla Coil"), new State(new LabDeath((lab, host) => lab.CoilDied(host))))
            .Init(E("Hexxer"), new State(new VatHex(true)))
            .Init(E("DeHexxer"), new State(new VatHex(false)))
            .Init(E("Red Gas Spawner UL"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Red Gas Spawner UR"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Red Gas Spawner LL"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Red Gas Spawner LR"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Monster Cage"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Dr Terrible Bubble"), new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true)))
            .Init(E("Green Potion"),
                new State(
                    new Flash(0xF44336, 0.1, 15),
                    new Shoot(0, 6, 60, 0, fixedAngle: 150, coolDownOffset: 1000, coolDown: 100000),
                    new Decay(1200)
                    )
            )
            .Init(E("Turret Attack"),
                new State(
                    new Shoot(12, 2, 60, 0, coolDown: Cd(1000)),
                    new Decay(15000)
                    )
            )
            .Init(E("Mini Bot"), LabMiniBot(elder))
            .Init(E("Dr Terrible Mini Bot"), LabMiniBot(elder))
            .Init(E("Rampage Cyborg"), LabRampageCyborg(elder))
            .Init(E("Dr Terrible Rampage Cyborg"), LabRampageCyborg(elder))
            .Init(E("Escaped Experiment"),
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 3), new Wander(EsWalk(0.41))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(600)),
                    new HealGroup(6, "Mad Lab", 2000, 300)
                    )
            )
            .Init(E("Dr Terrible Escaped Experiment"),
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 12, 3), new Wander(EsWalk(0.41))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(600))
                    )
            )
            .Init(E("Enforcer Bot 3000"),
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 4), new Wander(EsWalk(0.41))),
                    new Shoot(8, 3, 30, 0, coolDown: Cd(1600)),
                    new Shoot(2.4, 3, 45, 1, coolDown: Cd(1600)),
                    new TransformOnDeath(N("Mini Bot")),
                    new TransformOnDeath(N("Mini Bot"), probability: 0.5),
                    new TransformOnDeath(N("Mini Bot"), probability: 0.5)
                    )
            )
            .Init(E("Crusher Abomination"),
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 4), new Wander(EsWalk(0.41))),
                    new State("full",
                        new Shoot(10, 3, 30, 0, coolDown: Cd(1000)),
                        new HpLessTransition(0.75, "hurt")
                        ),
                    new State("hurt",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 1, coolDown: Cd(1200)),
                        new HpLessTransition(0.5, "half")
                        ),
                    new State("half",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 2, coolDown: Cd(1200)),
                        new HpLessTransition(0.25, "last")
                        ),
                    new State("last",
                        new ChangeSize(1, 200),
                        new Shoot(10, 3, 30, 3, coolDown: Cd(1000))
                        )
                    )
            )
            // the old map's turrets (the fixed map, should a layout fail)
            .Init(E("West Automated Defense Turret"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Shoot(32, fixedAngle: 0, coolDown: new Cooldown(Cd(3000), 1000))
                    )
            )
            .Init(E("East Automated Defense Turret"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new Shoot(32, fixedAngle: 180, coolDown: new Cooldown(Cd(3000), 1000))
                    )
            );
        }

        private static State LabMiniBot(bool elder) =>
            new State(
                new Prioritize(new Follow(EsWalk(0.41), 12, 2), new Wander(EsWalk(0.41))),
                new Shoot(10, 2, 30, 0, coolDown: ElderCooldown(1600, elder))
                );

        // chases you; enraged below 65%, and below 40% it flashes and bursts
        private static State LabRampageCyborg(bool elder) =>
            new State(
                new Prioritize(new Follow(EsWalk(0.32), 12, 1), new Wander(EsWalk(0.32))),
                new State("chase",
                    new Shoot(10, 1, projectileIndex: 0, coolDown: ElderCooldown(800, elder)),
                    new HpLessTransition(0.4, "fuse"),
                    new HpLessTransition(0.65, "rage")
                    ),
                new State("rage",
                    new Flash(0xFF0000, 0.1, 15),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: ElderCooldown(1000, elder)),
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
