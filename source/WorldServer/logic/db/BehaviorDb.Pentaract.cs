using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ Pentaract = () => Behav()
        .Init("Pentaract Eye",
            new State(
                new Prioritize(
                    new Swirl(2, 8, 20, true),
                    new Protect(2, "Pentaract Tower", 20, 6, 4)
                    ),
                new Shoot(9, 1, coolDown: 1000)
                )
            )
        .Init("Pentaract Tower",
            new State(
                new ScaleHP2(20),
                new Spawn("Pentaract Eye", 5, coolDown: 5000, givesNoXp: false),
                new Grenade(4, 100, 8, coolDown: 5000),
                new TransformOnDeath("Pentaract Tower Corpse"),
                new TransferDamageOnDeath("Pentaract"),
                // needed to avoid crash, Oryx.cs needs player name otherwise hangs server (will patch that later)
                new TransferDamageOnDeath("Pentaract Tower Corpse")
                )
            )
        .Init("Pentaract",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new DropPortalOnDeath("GC Gigantic Cave Portal", 0.25),
                new State("Waiting",
                    new EntityNotExistsTransition("Pentaract Tower", 50, "Die")
                    ),
                new State("Die",
                    new Suicide()
                    )
                )
            )
        .Init("Pentaract Tower Corpse",
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Waiting",
                    new TimedTransition(15000, "Spawn"),
                    new EntityNotExistsTransition("Pentaract Tower", 50, "Die")
                    ),
                new State("Spawn",
                    new Transform("Pentaract Tower")
                    ),
                new State("Die",
                    new Suicide()
                    )
                ),
            // the realm's signature line: its UT and Realmforged item (tools/build_realm_lines.py)
            new Threshold(0.005,
                new ItemLoot("Halo of the Watching Eyes", 0.005),
                new ItemLoot("Realmforged Halo of the Watching Eyes", 0.0005)
                ),
            new Threshold(0.01,
                new ItemLoot("Pentaract Eye Generator", 0.015),
                new ItemLoot("Seal of Blasphemous Prayer", 0.003)
                ),
            new Threshold(.005,
                LootTemplates.PentaractDrop()
                ),
            new Threshold(0.001,
                LootTemplates.PentaractPots()
                )
            )
        ;
    }
}
