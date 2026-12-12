using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ SkullShrine = () => Behav()
        .Init("Skull Shrine",
            new State(
                new PlaceMap("Setpieces/Skull Shrine.jm", true),
                new ScaleHP2(35),
                new DropPortalOnDeath("Cursed Library Portal", 0.25),
                new Shoot(30, 13, 10, coolDown: 600, predictive: 1), // add prediction after fixing it...
                new Reproduce("Red Flaming Skull", 40, 20, coolDown: 300),
                new Reproduce("Blue Flaming Skull", 40, 20, coolDown: 300)
                ),
                // the realm's signature line: its UT and Realmforged item (tools/build_realm_lines.py)
                new Threshold(0.005,
                    new ItemLoot("Censer of the Bonefields", 0.005),
                    new ItemLoot("Realmforged Censer of the Bonefields", 0.0005)
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicPots()
                    ),
            new Threshold(0.01,
                new ItemLoot("Skull Shrine Generator", 0.0075),
                new ItemLoot("Orb of Conflict", 0.01, threshold: 0.03)
                )
            )
        .Init("Red Flaming Skull",
            new State(
                new State("Orbit Skull Shrine",
                    new Prioritize(
                        new Orbit(4, 10, 40, "Skull Shrine", .6, 10, orbitClockwise: null),
                        new Protect(1, "Skull Shrine", 30, 15, 15),
                        new Wander(.4)
                        ),
                    new EntityNotExistsTransition("Skull Shrine", 40, "Wander")
                    ),
                new State("Wander",
                    new Wander(.3)
                    ),
                new Shoot(12, 2, 10, coolDown: 750)
                )
            )
        .Init("Blue Flaming Skull",
            new State(
                new State("Orbit Skull Shrine",
                    new Orbit(4, 10, 40, "Skull Shrine", .6, 10, orbitClockwise: null),
                    new EntityNotExistsTransition("Skull Shrine", 40, "Wander")
                    ),
                new State("Wander",
                    new Wander(0.5)
                    ),
                new Shoot(12, 2, 10, coolDown: 750)
                )
            );
    }
}
