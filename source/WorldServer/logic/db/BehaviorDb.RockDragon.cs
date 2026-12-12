#region

using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

#endregion

namespace WorldServer.logic
{
    // The realm's Rock Dragon, as Exalted Sanctum's (logic/db/BehaviorDb.RealmEncountersCity.cs,
    // AGPL-3.0): it roams its ground untouchable until a player comes within 20 tiles, then lays
    // out a body of seven segments and flies at players in long curving lines, faster as the
    // segments fall. With the body broken it grows and fights in place; at half health it lays a
    // body of seven eye segments, and once those fall it fights to the end. Bats come from the
    // ground's corners throughout. Its speeds are tiles a second (DragonFlight) or ours turned from
    // theirs: (5.55 x + 0.74) / 5. Our health (about half theirs, scaled to the players near) and
    // loot stay.
    partial class BehaviorDb
    {
        private const string DragonTail = "Body Segment Tail", DragonEye = "LOD Rock Dragon Body Eye";

        private static readonly string[] DragonSegments = { "Body Segment A", "Body Segment B", "Body Segment C",
            "Body Segment D", "Body Segment E", "Body Segment F", "Body Segment G" };

        private static readonly string[] DragonEyes = { DragonEye, DragonEye, DragonEye, DragonEye, DragonEye, DragonEye, DragonEye };

        private static string[] DragonWith(string[] body, string tail)
        {
            var all = new string[body.Length + 1];
            body.CopyTo(all, 0);
            all[body.Length] = tail;
            return all;
        }

        // 9 tiles a second with its whole body, 12.5 with none of it (9 always while roaming);
        // five fire bursts ahead of it every 0.4 s
        private static DragonFlight DragonFlies(string[] body, bool roaming = false) =>
            new DragonFlight(9, roaming ? 9 : 12.5, 7, 2400, 75, 14, 20, body, 0, 5, 10, 400);

        // a body segment: trails the one ahead, burns what it touches, and leaves a bomb
        private static State DragonSegment(bool eye)
        {
            var alive = new System.Collections.Generic.List<IStateChildren>
            {
                new DragonTrail(1.5, 3.5),
                new Shoot(20, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 1000),
            };
            if (eye)
            {
                alive.Add(new DragonEyeSides(1, 2600, 3400));
                alive.Add(new State("Shut",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3000, "Open")
                    ));
                alive.Add(new State("Open"));
            }
            return new State(
                new TransformOnDeath(eye ? "LOD Rock Dragon Bomb Eye" : "Body Segment Bomb", 1, 1, 1),
                new State("Alive", alive.ToArray())
                );
        }

        // a segment's bomb: a ring of 14 after 1.2 s
        private static State DragonBomb() => new State(
            new State("Fuse", new TimedTransition(1200, "Burst")),
            new State("Burst",
                new Shoot(20, 14, 360.0 / 14, 0, fixedAngle: 180.0 * 13 / 14, coolDown: 999999),
                new TimedTransition(200, "Spent")
                ),
            new State("Spent", new Suicide())
            );

        private _ RockDragon = () => Behav()
            .Init("Dragon Head",
                new State(
                    new PlaceMap("Setpieces/Rock Dragon.jm", true),
                    // the Lair of Draconis, and the Lair of Shaitan half the time
                    new DropPortalOnDeath("Lair of Draconis Portal", 1),
                    new DropPortalOnDeath("Lair of Shaitan Portal", 0.5, xAdjustment: 3),
                    new State("Roaming",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        DragonFlies(DragonSegments, true),
                        new PlayerWithinTransition(20, "Waking")
                        ),
                    new State("Waking",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new DragonBody(DragonWith(DragonSegments, DragonTail)),
                        DragonFlies(DragonSegments),
                        new TimedTransition(400, "Flight")
                        ),
                    new State("Fight",
                        new DragonBats("Rock Dragon Bat", 7, 8, 20100),
                        new State("Flight",
                            new SetAltTexture(0),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            DragonFlies(DragonSegments),
                            new EntitiesNotExistsTransition(30, "Exposed", DragonSegments)
                            ),
                        new State("Exposed",
                            new SetAltTexture(1),
                            new ChangeSize(40, 180),
                            new Prioritize(new DragonStayHome(1.1, 14), new Wander(1.1)),
                            new Shoot(16, 6, 60, 3, fixedAngle: 180 + 150, coolDown: 3000, coolDownOffset: 1200),
                            new Shoot(16, 6, 60, 3, fixedAngle: 210 + 150, coolDown: 3000, coolDownOffset: 1600),
                            new Shoot(17, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1200),
                            new HpLessTransition(0.5, "Rebuild")
                            ),
                        new State("Rebuild",
                            new SetAltTexture(0),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            new DragonBody(DragonWith(DragonEyes, DragonTail)),
                            new ChangeSize(-40, 140),
                            new TimedTransition(1400, "Flight 2")
                            ),
                        new State("Flight 2",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                            DragonFlies(new[] { DragonEye }),
                            new EntitiesNotExistsTransition(30, "Exposed 2", DragonEye)
                            ),
                        new State("Exposed 2",
                            new SetAltTexture(1),
                            new ChangeSize(40, 180),
                            new Prioritize(new DragonStayHome(1.1, 14), new Wander(1.1)),
                            new Shoot(16, 12, 30, 3, fixedAngle: 180 + 165, coolDown: 2000, coolDownOffset: 1200),
                            new Shoot(16, 12, 30, 3, fixedAngle: 195 + 165, coolDown: 2000, coolDownOffset: 1600),
                            new Shoot(17, 3, 15, 2, coolDown: 1400, coolDownOffset: 1200)
                            )
                        )
                    ),
                // the realm's signature line: its UT and Realmforged item (tools/build_realm_lines.py)
                new Threshold(0.005,
                    new ItemLoot("Dragonscale Wakizashi", 0.005),
                    new ItemLoot("Realmforged Dragonscale Wakizashi", 0.0005)
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicPots()
                    ),
                new Threshold(0.01,
                    new ItemLoot("Drake Generator", 0.01),
                    new ItemLoot("Ray Katana", .005)
                )
            )
            .Init("Body Segment A", DragonSegment(false))
            .Init("Body Segment B", DragonSegment(false))
            .Init("Body Segment C", DragonSegment(false))
            .Init("Body Segment D", DragonSegment(false))
            .Init("Body Segment E", DragonSegment(false))
            .Init("Body Segment F", DragonSegment(false))
            .Init("Body Segment G", DragonSegment(false))
            .Init(DragonEye, DragonSegment(true))
            .Init(DragonTail,
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new DragonTrail(1.5, 3.5),
                    new State("Settling", new TimedTransition(1000, "Following")),
                    new State("Following",
                        new EntitiesNotExistsTransition(30, "Gone", "Body Segment A", "Body Segment B", "Body Segment C",
                            "Body Segment D", "Body Segment E", "Body Segment F", "Body Segment G", DragonEye)
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Body Segment Bomb", DragonBomb())
            .Init("LOD Rock Dragon Bomb Eye", DragonBomb())
            .Init("Rock Dragon Bat",
                new State(
                    new State("Hunting",
                        new Prioritize(new Follow(0.5, 15, 0), new Wander(0.37)),
                        // three rocks at once, each slower than the last
                        new Shoot(15, 1, projectileIndex: 0, coolDown: 3000),
                        new Shoot(15, 1, projectileIndex: 1, coolDown: 3000),
                        new Shoot(15, 1, projectileIndex: 2, coolDown: 3000),
                        new Shoot(15, 3, 20, 3, coolDown: 1600),
                        new PlayerWithinTransition(1.5, "Fuse"),
                        new NoPlayerWithinTransition(20, "Leave"),
                        new EntityNotExistsTransition("Dragon Head", 40, "Leave")
                        ),
                    new State("Fuse",
                        new Flash(0xFF0000, 0.4, 6),
                        new TimedTransition(200, "Primed")
                        ),
                    new State("Primed",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new TimedTransition(1000, "Burst")
                        ),
                    new State("Burst",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Shoot(20, 14, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "Popped")
                        ),
                    new State("Popped", new Suicide()),
                    new State("Leave", new Decay(0))
                    )
            )
        ;
    }
}
