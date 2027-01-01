using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Void, opened in the Lost Halls with Malus' Vial of Pure Darkness where the Marble Colossus
        // fell. The Void Entity's fight, its copies' and how its minions walk are in
        // logic/behaviors/VoidFights.cs; the floor it cuts, drowns and paints is VoidWorld's.
        private _ VoidEntity = () => VoidBehaviours(Behav(), false);
        // The Elder Void, opened in the Elder Lost Halls: the same of the Elder Void Entity, which has a
        // phase of its own before it dies, the Singularity.
        private _ ElderVoidEntity = () => VoidBehaviours(Behav(), true);

        private static Ctor VoidBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);
            // a minion's ring of spins round itself, and its growing into the next one
            Shoot Spins() => new Shoot(25, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: Cd(800));
            State Young() => new State("Young", new TimedTransition(17200, "Growing"));
            State Growing() => new State("Growing", new Flash(0xFF0000, 1.5, 2), new TimedTransition(3000, "Grown"));
            State Grown(string into) => new State("Grown", new Transform(into));

            return db
            .Init(E("LH Void Entity"),
                new State(
                    // 10% of its health per extra player (5% in the Elder Void, which halves it: GroupScaling)
                    new ScaleHP2(10),
                    new DropPortalOnDeath("Realm Portal", 1.0, timeout: 120),
                    // the regular Entity leads on to the Elder Lost Halls half the time
                    new DropPortalOnDeath("Elder Lost Halls Portal", elder ? 0 : 0.5, xAdjustment: 3, timeout: 120),
                    new VoidEntityFight()
                    ),
                new Threshold(0.005,
                    new ItemLoot("Potion of Life", 1),
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Vitality", 0.5),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new TierLoot(13, ItemType.Weapon, 0.3),
                    new TierLoot(14, ItemType.Weapon, 0.1),
                    new TierLoot(14, ItemType.Armor, 0.15),
                    new TierLoot(6, ItemType.Ability, 0.2),
                    new TierLoot(6, ItemType.Ring, 0.2)
                    ),
                // the end of the Lost Halls' chain (hall, vial, Void): its own items at twice
                // Malus' chances, and the Omnipotence Ring, the rarest of them
                new Threshold(0.02,
                    new ItemLoot("Bow of the Void", elder ? 0.009 : 0.006),
                    new ItemLoot("Quiver of the Shadows", elder ? 0.009 : 0.006),
                    new ItemLoot("Armor of Nil", elder ? 0.009 : 0.006),
                    new ItemLoot("Sourcestone", elder ? 0.009 : 0.006),
                    new ItemLoot("Hand of the Unborn", elder ? 0.009 : 0.006),
                    new ItemLoot("Omnipotence Ring", elder ? 0.006 : 0.003),
                    new ItemLoot("Mark of the Void Entity", 0.02)
                    ),
                ElderLoot(0.02,
                    new ItemLoot("The Hollow Sourcestone", 0.0075),
                    new ItemLoot("Potion of Max Life", 0.025),
                    new ItemLoot("Elder Lost Halls Key", 0.02),
                    new TierLoot(14, ItemType.Weapon, 0.1),
                    new TierLoot(15, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Ability, 0.03),
                    new TierLoot(7, ItemType.Ring, 0.03)
                    )
                )
            // its copies: each fights to half its health
            .Init(E("LH Void Entity N"), VoidCopy())
            .Init(E("LH Void Entity E"), VoidCopy())
            .Init(E("LH Void Entity S"), VoidCopy())
            .Init(E("LH Void Entity W"), VoidCopy())

            // its minions, each grown out of the one before
            .Init(E("LH Void Fragment"),
                new State(
                    new VoidMinionWalk(3.1),
                    Spins(),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: Cd(1800)),
                    Young(),
                    Growing(),
                    Grown(N("LH Void Shade"))
                    )
                )
            .Init(E("LH Void Shade"),
                new State(
                    new VoidMinionWalk(4.0),
                    Spins(),
                    new Shoot(10, 3, 20, 0, coolDown: Cd(1000)),
                    Young(),
                    Growing(),
                    Grown(N("LH Greater Void Shade"))
                    )
                )
            .Init(E("LH Greater Void Shade"),
                new State(
                    new VoidMinionWalk(4.2),
                    Spins(),
                    new Shoot(20, 1, projectileIndex: 0, coolDown: Cd(600))
                    )
                );
        }

        private static State VoidCopy() => new State(new ScaleHP2(10), new VoidCopyFight());
    }
}
