using Shared.resources;
using System;
using System.Collections.Generic;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using WorldServer.logic.behaviors.@new.movements;
//by GhostMaree
namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ HauntedCemetery = () => HauntedCemeteryBehaviours(Behav(), false);
        private _ ElderCemetery = () => HauntedCemeteryBehaviours(Behav(), true);

        // An area's controller: it waits for a player and their "ready", then sends five waves, blinking
        // for three seconds before each but the first, and opens the next area once the last is dead.
        // `stage` is the gate spawners' first; a wave has begun when its first monster is there.
        // `beasts` are the spawners of the first area's Werewolves, Zombie Hulks and ghosts, whose stages
        // are its waves.
        private static State CemeteryArea(Func<string, string> n, string portal, int stage, int helloMs, string hello, string[] wave, string[] last, params string[] beasts)
        {
            const int blink = 150;
            PlayerTextTransition Ready() => new("7", "ready");
            State Blink(string name, int look, string next) => new(name, new SetAltTexture(look), new TimedTransition(blink, next));

            List<IStateChildren> area =
            [
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible, perm: true),
                new TransformOnDeath(n(portal)),
                new State("Start", new PlayerWithinTransition(4, "2")),
                new State("2", new SetAltTexture(2), new TimedTransition(100, "3")),
                new State("3", new SetAltTexture(1), new Taunt(true, hello), new TimedTransition(helloMs, "4")),
                new State("4",
                    new Taunt(true, "Say,'READY' when you are ready to face your opponeants.", "Prepare yourself...Say, 'READY' when you wish the battle to begin!"),
                    new TimedTransition(0, "5")
                    ),
            ];
            string[] waiting = ["5", "6", "6_1", "6_2", "6_3", "6_4"];
            for (var i = 0; i < 5; i++)
                area.Add(new State(waiting[i], Ready(), new SetAltTexture(3 + i % 2), new TimedTransition(blink, waiting[i + 1])));
            area.Add(new State("6_4", new SetAltTexture(1), Ready()));

            for (var i = 0; i < 5; i++)
            {
                // wave 1 is states 7 and Check 1, the breath before wave 2 is 8 to 26, and so on
                var at = 7 + i * 20;
                var foes = Array.ConvertAll(i < 4 ? wave : last, id => n(id));
                area.Add(new State($"{at}", [
                    new SetAltTexture(0),
                    .. Array.ConvertAll(beasts, id => new OrderOnce(100, n(id), $"Stage {stage + i}")),
                    new OrderOnce(100, n("Arena South Gate Spawner"), $"Stage {stage + i}"),
                    new OrderOnce(100, n("Arena West Gate Spawner"), $"Stage {stage + i}"),
                    new OrderOnce(100, n("Arena East Gate Spawner"), $"Stage {stage + i}"),
                    new OrderOnce(100, n("Arena North Gate Spawner"), $"Stage {stage + i}"),
                    new EntityExistsTransition(foes[0], 999, $"Check {i + 1}")
                    ]));
                area.Add(new State($"Check {i + 1}", new EntitiesNotExistsTransition(100, $"{at + 1}", foes)));
                if (i == 4)
                {
                    area.Add(new State($"{at + 1}", new Suicide()));
                    break;
                }
                area.Add(new State($"{at + 1}", new SetAltTexture(2), new TimedTransition(0, $"{at + 2}")));
                area.Add(new State($"{at + 2}", new SetAltTexture(1), new TimedTransition(500, $"{at + 3}")));
                area.Add(new State($"{at + 3}",
                    new Taunt(true, "The next wave will appear in 3 seconds. Prepare yourself!", "l hope you're prepared because the next wave is in 3 seconds.", "The next onslaught will begin in 3 seconds!", "You have 3 seconds until your next challenge!", "3 seconds until the next attack!"),
                    new TimedTransition(0, $"{at + 4}")
                    ));
                for (var s = at + 4; s < at + 18; s++)
                    area.Add(Blink($"{s}", 3 + (s - at) % 2, $"{s + 1}"));
                area.Add(new State($"{at + 18}", new SetAltTexture(1), new TimedTransition(100, $"{at + 19}")));
                area.Add(new State($"{at + 19}", new SetAltTexture(2), new TimedTransition(100, $"{at + 20}")));
            }
            return new State([.. area]);
        }

        private static Ctor HauntedCemeteryBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);
            return db
            .Init(E("Arena Dn Spawner"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("Leech"
                    ),
                    new State("Stage 1",
                        new Spawn(N("Classic Ghost"), maxChildren: 1)
                    ),
                    new State("Stage 2",
                        new Spawn(N("Classic Ghost"), maxChildren: 2)
                    ),
                    new State("Stage 3",
                        new Spawn(N("Classic Ghost"), maxChildren: 2)
                    ),
                    new State("Stage 4",
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false),
                        new Spawn(N("Zombie Hulk"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 5",
                        new Suicide()
                    )
                 )
            )
            .Init(E("Arena Up Spawner"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("Leech"
                    ),
                    new State("Stage 1",
                        new Spawn(N("Classic Ghost"), maxChildren: 1)
                    ),
                    new State("Stage 2",
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 3",
                        new Spawn(N("Classic Ghost"), maxChildren: 2)
                    ),
                    new State("Stage 4",
                        new Spawn(N("Classic Ghost"), maxChildren: 3)
                    ),
                    new State("Stage 5",
                        new Suicide()
                    )
                )
            )
            .Init(E("Arena Lf Spawner"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("Leech"
                    ),
                    new State("Stage 1",
                        new Spawn(N("Zombie Hulk"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 2",
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false),
                        new Spawn(N("Classic Ghost"), maxChildren: 1)
                    ),
                    new State("Stage 3",
                        new Spawn(N("Classic Ghost"), maxChildren: 1),
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 4",
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false),
                        new Spawn(N("Zombie Hulk"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 5",
                        new Suicide()
                    )
                )
            )
            .Init(E("Arena Rt Spawner"),
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("Leech"
                    ),
                    new State("Stage 1",
                        new Spawn(N("Zombie Hulk"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 2",
                        new Spawn(N("Werewolf"), maxChildren: 1, spawnedByBehav: false)
                    ),
                    new State("Stage 3",
                        new Spawn(N("Classic Ghost"), maxChildren: 2)
                    ),
                    new State("Stage 4",
                        new Spawn(N("Classic Ghost"), maxChildren: 3)
                    ),
                    new State("Stage 5",
                        new Suicide()
                    )
                )
            )
            .Init(E("Area 1 Controller"), CemeteryArea(N, "Haunted Cemetery Gates Portal", 1, 2000,
                "Welcome to my domain. l challenge you, warrior, to defeat my undead hordes and claim your prize....",
                wave: ["Arena Skeleton", "Troll 1", "Troll 2", "Werewolf", "Mini Werewolf", "Zombie Hulk", "Classic Ghost"], last: ["Troll 3"],
                "Arena Lf Spawner", "Arena Dn Spawner"))
        .Init(E("Arena South Gate Spawner"),
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Leech"
                    ),
                new State("Stage 1",
                    new Spawn(N("Arena Skeleton"), maxChildren: 2)
                    ),
                new State("Stage 2",
                    new Spawn(N("Arena Skeleton"), maxChildren: 2)
                    ),
                new State("Stage 3",
                    new Spawn(N("Troll 1"), maxChildren: 1)
                    ),
                new State("Stage 4",
                    new Spawn(N("Troll 1"), maxChildren: 1)
                    ),
                new State("Stage 5",
                    new Suicide()
                    ),
                new State("Stage 6",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 7",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
               new State("Stage 8",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 9",
                    new Spawn(N("Arena Possessed Girl"), maxChildren: 1)
                    ),
                new State("Stage 10",
                    new Suicide()
                    ),
                new State("Stage 11",
                    new Spawn(N("Arena Risen Brawler"), maxChildren: 1)
                    ),
                new State("Stage 12",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1)
                    ),
                new State("Stage 13",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1)
                    ),
                new State("Stage 14",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1),
                    new Spawn(N("Arena Risen Archer"), maxChildren: 1)
                    ),
                new State("Stage 15",
                    new Suicide()
                    )
                )
            )
        .Init(E("Arena East Gate Spawner"),
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Leech"
                    ),
                new State("Stage 1",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1)
                    ),
                new State("Stage 2",
                    new Spawn(N("Arena Skeleton"), maxChildren: 2)
                    ),
                new State("Stage 3",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1),
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 4",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1),
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 5",
                    new Suicide()
                    ),
                new State("Stage 6",
                    new Spawn(N("Arena Ghost 1"), maxChildren: 1)
                    ),
                new State("Stage 7",
                    new Spawn(N("Arena Ghost 1"), maxChildren: 1)
                    ),
                new State("Stage 8",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 9",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 10",
                    new Spawn(N("Arena Possessed Girl"), maxChildren: 1)
                    ),
                new State("Stage 11",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1)
                    ),
                new State("Stage 12",
                    new Spawn(N("Arena Risen Brawler"), maxChildren: 1)
                    ),
                new State("Stage 13",
                    new Spawn(N("Arena Risen Brawler"), maxChildren: 1)
                    ),
                new State("Stage 14",
                    new Spawn(N("Arena Risen Brawler"), maxChildren: 1)
                    ),
                new State("Stage 15",
                    new Suicide()
                    )
                )
            )
        .Init(E("Arena West Gate Spawner"),
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Leech"
                    ),
                new State("Stage 1",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1)
                    ),
                new State("Stage 2",
                    new Spawn(N("Arena Skeleton"), maxChildren: 2)
                    ),
                new State("Stage 3",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1),
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 4",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1),
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 5",
                    new Suicide()
                    ),
                new State("Stage 6",
                    new Spawn(N("Arena Ghost 1"), maxChildren: 1)
                    ),
                new State("Stage 7",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 8",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 9",
                    new Spawn(N("Arena Possessed Girl"), maxChildren: 1)
                    ),
                new State("Stage 10",
                    new Spawn(N("Arena Possessed Girl"), maxChildren: 1)
                    ),
                new State("Stage 11",
                    new Spawn(N("Arena Risen Archer"), maxChildren: 1)
                    ),
                new State("Stage 12",
                    new Spawn(N("Arena Risen Brawler"), maxChildren: 1),
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1)
                    ),
                new State("Stage 13",
                    new Spawn(N("Arena Risen Archer"), maxChildren: 1)
                    ),
                new State("Stage 14",
                    new Spawn(N("Arena Risen Archer"), maxChildren: 1),
                    new Spawn(N("Arena Risen Mage"), maxChildren: 1)
                    ),
                new State("Stage 15",
                    new Suicide()
                    )
                )
            )
        .Init(E("Arena North Gate Spawner"),
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("Leech"
                    ),
                new State("Stage 1",
                    new Spawn(N("Arena Skeleton"), maxChildren: 1)
                    ),
                new State("Stage 2",
                    new Spawn(N("Troll 1"), maxChildren: 1)
                    ),
                new State("Stage 3",
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 4",
                    new Spawn(N("Troll 2"), maxChildren: 1)
                    ),
                new State("Stage 5",
                    new Spawn(N("Troll 3"), maxChildren: 1, spawnedByBehav: false)
                    ),
                new State("Stage 6",
                    new Spawn(N("Arena Ghost 1"), maxChildren: 1)
                    ),
                new State("Stage 7",
                    new Spawn(N("Arena Possessed Girl"), maxChildren: 1)
                    ),
                new State("Stage 8",
                    new Spawn(N("Arena Ghost 2"), maxChildren: 1)
                    ),
                new State("Stage 9",
                    new Spawn(N("Arena Ghost 1"), maxChildren: 1)
                    ),
                new State("Stage 10",
                    new Spawn(N("Arena Ghost Bride"), maxChildren: 1, spawnedByBehav: false)
                    ),
                new State("Stage 11",
                    new Spawn(N("Arena Risen Mage"), maxChildren: 1)
                    ),
                new State("Stage 12",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 2)
                    ),
                new State("Stage 13",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 1),
                    new Spawn(N("Arena Risen Mage"), maxChildren: 1)
                    ),
                new State("Stage 14",
                    new Spawn(N("Arena Risen Warrior"), maxChildren: 2)
                    ),
                new State("Stage 15",
                    new Spawn(N("Arena Grave Caretaker"), maxChildren: 1, spawnedByBehav: false)
                    )
                )
            )
            .Init(E("Arena Skeleton"),
                new State(
                    new Prioritize(
                        new Follow(speed: 0.5, acquireRange: 8, range: 2, duration: 2000, coolDown: 3500),
                        new Wander(speed: 0.5)
                    ),
                    new Shoot(radius: 8, count: 1, projectileIndex: 0, coolDown: 800)
                )
            )
            .Init(E("Troll 1"),
                new State(
                    new ScaleHP2(elder ? 15 : 35),
                    new Prioritize(
                        new Charge(speed: 1.1, range: 8, coolDown: 3000),
                        new Follow(speed: 0.5, acquireRange: 15, range: 2, duration: 4000, coolDown: 2000)
                    ),
                    new Shoot(radius: 5, count: 1, projectileIndex: 0, coolDown: 1000)
                )
            )
            .Init(E("Troll 2"),
                new State(
                    new ScaleHP2(elder ? 15 : 35),
                    new Orbit(speed: 0.5, radius: 5, acquireRange: 10, target: null),
                    new Prioritize(
                        new Follow(speed: 1.1, acquireRange: 15, range: 6, duration: 4000, coolDown: 5000)
                    ),
                    new Shoot(radius: 8, count: 1, projectileIndex: 0, predictive: 1, coolDown: 1600),
                    new Grenade(radius: 3, range: 6, damage: 85, coolDown: 2000)
                    )
            )
            .Init(E("Troll 3"),
                new State(
                    new ScaleHP2(elder ? 15 : 35),
                    new State("Ini",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new State("Check1",
                            new EntityExistsTransition(target: N("Area 1 Controller"), dist: 999, targetState: "2")
                        ),
                        new State("2",
                            new MoveTo(speed: 0.9f, x: 21f, y: 21f)
                        ),
                        new Taunt("This forest will be your tomb!"),
                        new TossObject(child: N("Arena Mushroom"), range: 7, coolDown: 3000),
                        new TimedTransition(time: 2000, targetState: "Normal")
                    ),
                    new State("Normal",
                        new Prioritize(
                            new Wander(speed: 0.3)
                        ),
                        new Follow(speed: 0.6, acquireRange: 10, range: 3, duration: 5000, coolDown: 5500),
                        new Shoot(radius: 8, count: 1, projectileIndex: 0, coolDown: 1000),
                        new Shoot(radius: 24, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 30, coolDown: 2000),
                        new TossObject(child: N("Arena Mushroom"), range: 7, coolDown: 3000),
                        new HpLessTransition(threshold: 0.7, targetState: "Summon")
                    ),
                    new State("Summon",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new Taunt("I call upon the aid of warriors past! Smite these trespassers!"),
                        new Spawn(children: N("Arena Skeleton"), maxChildren: 5, coolDown: 4000),
                        new Shoot(radius: 24, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 0, coolDown: 1500),
                        new Shoot(radius: 24, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 30, coolDown: 1500),
                        new TossObject(child: N("Arena Mushroom"), range: 7, coolDown: 3000),
                        new EntitiesNotExistsTransition(99, "Enrage", N("Arena Skeleton"))
                    ),
                    new State("Enrage",
                        new Flash(color: 0xFFFFFF, flashPeriod: 0.1, flashRepeats: 15),
                        new ChangeSize(rate: 1, target: 200),
                        new Follow(speed: 1.1, acquireRange: 10, range: 3, duration: 5000, coolDown: 5500),
                        new Charge(speed: 1.3, range: 7, coolDown: 3000),
                        new Shoot(radius: 24, count: 6, shootAngle: 60, projectileIndex: 1, fixedAngle: 0, coolDown: 900),
                        new TossObject(child: N("Arena Mushroom"), range: 7, coolDown: 1500),
                        new TimedTransition(time: 15000, targetState: "Normal 2")
                        ),
                    new State("Normal 2",
                        new Wander(speed: 0.3),
                        new ChangeSize(rate: 1, target: 150),
                        new Follow(speed: 1.1, acquireRange: 10, range: 3, duration: 5000, coolDown: 5500),
                        new TossObject(child: N("Arena Mushroom"), range: 7, coolDown: 3000),
                        new Shoot(radius: 8, count: 1, projectileIndex: 0, coolDown: 1000),
                        new HpLessTransition(threshold: 0.4, targetState: "Summon")
                    )
                ),
                new Threshold(.005,
                    LootTemplates.BasicDrop()
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 0.8),
                    new ItemLoot("Potion of Wisdom", 0.8)
                ),
                ElderLoot(0.01,
                    new ItemLoot("Elder Cemetery Key", 0.005),
                    new TierLoot(12, ItemType.Weapon, .1),
                    new TierLoot(13, ItemType.Armor, .1),
                    new TierLoot(5, ItemType.Ability, .1),
                    new TierLoot(5, ItemType.Ring, .1)
                    )
            )
            .Init(E("Arena Mushroom"),
                new State(
                    new State("Ini",
                        new PlayerWithinTransition(dist: 3, targetState: "A1", seeInvis: true)
                    ),
                    new State("A1",
                        new TimedTransition(time: 750, targetState: "A2")
                    ),
                    new State("A2",
                        new SetAltTexture(1),
                        new TimedTransition(time: 750, targetState: "A3")
                    ),
                    new State("A3",
                        new SetAltTexture(2),
                        new TimedTransition(time: 1000, targetState: "Explode")
                    ),
                    new State("Explode",
                        new Flash(color: 0xFFFFFF, flashPeriod: 0.1, flashRepeats: 30),
                        new TimedTransition(time: 3000, targetState: "Suicide")
                        ),
                    new State("Suicide",
                        new Shoot(radius: 24, count: 6, shootAngle: 60, fixedAngle: 30),
                        new Suicide()
                    )
                )
            )
            ;
        }
    }
}
