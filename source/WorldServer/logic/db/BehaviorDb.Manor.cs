#region

using System.Collections.Generic;
using Shared.resources;
using WorldServer.logic.loot;
using WorldServer.logic.behaviors;
using WorldServer.logic.transitions;

#endregion

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ Manor = () => ManorBehaviours(Behav(), false);
        private _ ElderManor = () => ManorBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs). The layout is terrain/ManorLayout.cs's.
        private static Ctor ManorBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            .Init(E("Lord Ruthven"),
                new State(
                    new ScaleHP2(15),
                    // the way out opens as he dies, so the world doesn't open another one
                    new DropPortalOnDeath("Realm Portal", probability: 1.0, timeout: null, yAdjustment: 3),
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Manor Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    // corners, coffins and circling (ManorFights.cs)
                    new RuthvenFight(N("Coffin Creature"), N("Vampire Bat"), N("Vampire Bat Swarmer 1"), elder ? 0.75 : 1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Nightmare Generator", elder ? 0.02 : 0.01),
                    new ItemLoot("Zenco Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new ItemLoot("Holy Water", 0.5),
                    new ItemLoot("Manor Key", 0.01, 0, 0.03)
                    ), Elder("Lord Ruthven"),
                ElderLoot(0.01, new ItemLoot("Elder Manor Key", 0.01)),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new ItemLoot("Holy Water", 0.5),
                    new ItemLoot("St. Abraham's Wand", 0.02),
                    new ItemLoot("Tome of Purification", 0.01),
                    new ItemLoot("Bone Dagger", 0.02),
                    new ItemLoot("Chasuble of Holy Light", 0.008),
                    new ItemLoot("Ring of Divine Faith", 0.008)
                    ),
                new Threshold(0.005,
                    LootTemplates.BasicDrop()
                    ),
                // the Elder Manor's chance at a Potion of Max, as the Elder Tomb's bosses
                ElderLoot(0.01,
                    new ItemLoot("Potion of Max Attack", 0.005)
                    ), Elder("Coffin"))
            // the bats in Lord Ruthven's wake as he flies
            .Init(E("Vampire Bat"),
                new State(
                    new Orbit(1.6, 1.5, 12, N("Lord Ruthven"), speedVariance: 0.3, radiusVariance: 0.5),
                    new Shoot(1.5, count: 1, coolDown: Cd(500)),
                    new Decay(2500)
                    ))
            .Init(E("Hellhound"),
                new State(
                    new Prioritize(
                        new Charge(2, 9, coolDown: Cd(4000)),
                        new Follow(1.25, 8, 1, coolDown: Cd(275))
                        ),
                    new Shoot(10, count: 5, shootAngle: 7, coolDown: Cd(2000))
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new Threshold(0.5,
                    new ItemLoot("Timelock Orb", 0.01)
                    ), Elder("Hellhound"))
            .Init(E("Vampire Bat Swarmer"),
                new State(
                    new Follow(1.5, 8, 0),
                    // the bite: a shot that stays where the bat is
                    new Shoot(1.5, count: 1, coolDown: Cd(500))
                    ), Elder("Vampire Bat Swarmer"))
            // the swarmers Lord Ruthven sends out as a swarm of bats, gone after a while so they
            // don't pile up over a long fight
            .Init(E("Vampire Bat Swarmer 1"),
                new State(
                    new Follow(1.5, 12, 0),
                    new Shoot(1.5, count: 1, coolDown: Cd(500)),
                    new Decay(15000)
                    ))
            .Init(E("Lil Feratu"),
                new State(
                    new Follow(0.35, 8, 1),
                    new Shoot(10, count: 6, shootAngle: 2, coolDown: Cd(900))
                    ),
                new ItemLoot("Health Potion", 0.05),
                new Threshold(0.5,
                    new ItemLoot("Steel Helm", 0.01)
                    ), Elder("Lil Feratu"))
            .Init(E("Lesser Bald Vampire"),
                new State(
                    new Follow(0.35, 8, 1),
                    new Shoot(10, count: 5, shootAngle: 6, coolDown: Cd(1000))
                    ),
                new ItemLoot("Health Potion", 0.05),
                new Threshold(0.5,
                    new ItemLoot("Steel Helm", 0.01)
                    ), Elder("Lesser Bald Vampire"))
            .Init(E("Nosferatu"),
                new State(
                    new Prioritize(
                        new Follow(0.4, 9, 4),
                        new Wander(0.25)
                        ),
                    new Shoot(10, count: 5, shootAngle: 8, projectileIndex: 1, coolDown: Cd(1000)),
                    new Shoot(4, count: 4, shootAngle: 90, projectileIndex: 0, coolDown: Cd(1500))
                    ),
                new ItemLoot("Health Potion", 0.05),
                new Threshold(0.5,
                    new ItemLoot("Bone Dagger", 0.01),
                    new ItemLoot("Wand of Death", 0.05),
                    new ItemLoot("Golden Bow", 0.04),
                    new ItemLoot("Steel Helm", 0.05),
                    new ItemLoot("Ring of Paramount Defense", 0.03)
                    ), Elder("Nosferatu"))
            // far from players it turns, firing one way after another, then crosses; near, it
            // bursts at them; its empty helmet carries on when it falls
            .Init(E("Armor Guard"),
                new State(
                    new TransformOnDeath(N("Helmet Head")),
                    new Prioritize(
                        new StayCloseToSpawn(0.35, 4),
                        new Wander(0.2)
                        ),
                    new TossObject(N("RockBomb"), 8, coolDown: Cd(8000), coolDownOffset: 4000),
                    GuardSpin(),
                    new State("near",
                        new NoPlayerWithinTransition(10, "spin 0"),
                        new State("burst",
                            new Shoot(10, 2, 10, projectileIndex: 1, coolDown: Cd(200)),
                            new TimedTransition(800, "rest")
                            ),
                        new State("rest",
                            new TimedTransition(2000, "burst")
                            )
                        )
                    ),
                new ItemLoot("Magic Potion", 0.05),
                new Threshold(0.5,
                    new ItemLoot("Glass Sword", 0.01),
                    new ItemLoot("Staff of Destruction", 0.01),
                    new ItemLoot("Golden Shield", 0.01),
                    new ItemLoot("Ring of Paramount Speed", 0.01)
                    ), Elder("Armor Guard"))
            .Init(E("Coffin Creature"),
                new State(
                    new CoffinLid(),
                    new TransformOnDeath(N("Vampire Bat Swarmer"), 3, 4),
                    new State("Shut",
                        new RuthvensCoffinTransition("Ruthven's"),
                        new PlayerWithinTransition(7, "Open")
                        ),
                    // its Lil Feratus stay inside until a player comes near
                    new State("Open",
                        new Spawn(N("Lil Feratu"), initialSpawn: 1, maxChildren: 2, coolDown: Cd(2250))
                        ),
                    new State("Ruthven's")
                    ),
                new ItemLoot("Magic Potion", 0.05), Elder("Coffin Creature"))
            // an Armor Guard's helmet, hunting on alone with blasts round itself
            .Init(E("Helmet Head"),
                new State(
                    new Prioritize(
                        new Follow(0.8, 10, 0),
                        new Wander(0.3)
                        ),
                    new Pulse(1.4, elder ? 45 : 30, Cd(400), 15)
                    ),
                new ItemLoot("Health Potion", 0.05))
            // the Manor's hidden treasure, walled in by shelves that break (tools/build_manor.py)
            .Init(E("Coffin"),
                new State(
                    new CoffinOpen(N("Nosferatu"), N("Vampire Bat Swarmer"), 2)
                    ),
                new Threshold(0.025,
                    new ItemLoot("Holy Water", 1),
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Potion of Dexterity", 0.3),
                    new ItemLoot("St. Abraham's Wand", 0.01),
                    new ItemLoot("Tome of Purification", 0.005),
                    new ItemLoot("Bone Dagger", 0.01),
                    new ItemLoot("Chasuble of Holy Light", 0.005),
                    new ItemLoot("Ring of Divine Faith", 0.005)
                    ),
                new Threshold(0.025,
                    LootTemplates.BasicDrop()
                    ),
                ElderLoot(0.025, new ItemLoot("Potion of Max Attack", 0.005)))
            // in a closet of breakable shelves, one time in six (terrain/ManorLayout.cs)
            .Init(E("Coffin Deux"),
                new State(
                    new CoffinOpen(N("Nosferatu"), N("Vampire Bat Swarmer"), 1)
                    ),
                new Threshold(0.025,
                    new ItemLoot("Holy Water", 0.5),
                    new ItemLoot("Potion of Attack", 0.25),
                    new ItemLoot("Potion of Dexterity", 0.15),
                    new ItemLoot("St. Abraham's Wand", 0.005),
                    new ItemLoot("Tome of Purification", 0.005),
                    new ItemLoot("Bone Dagger", 0.005)
                    ),
                new Threshold(0.025,
                    LootTemplates.BasicDrop()
                    ))
            .Init(E("RockBomb"),
                new State(
                    new State("BOUTTOEXPLODE",
                        new TimedTransition(1111, "boom")
                        ),
                    new State("boom",
                        new Shoot(8.4, count: 8, projectileIndex: 0, fixedAngle: 0, coolDown: Cd(1000)),
                        new Suicide()
                        )
                    ), Elder("RockBomb"));
        }

        // an Armor Guard's turn while no player is near: eleven shots each a quarter turn on, four
        // crosses each an eighth on, a rest
        private static State GuardSpin()
        {
            var states = new List<IStateChildren> { new PlayerWithinTransition(10, "near") };
            for (var i = 0; i < 11; i++)
                states.Add(new State("spin " + i,
                    new Shoot(15, projectileIndex: 1, fixedAngle: i % 4 * 90, coolDown: 999999),
                    new TimedTransition(600, i < 10 ? "spin " + (i + 1) : "cross 0")));
            for (var i = 0; i < 4; i++)
                states.Add(new State("cross " + i,
                    new Shoot(15, 2, 180, projectileIndex: 0, fixedAngle: 180 + 45 * i, coolDown: 999999),
                    new TimedTransition(600, i < 3 ? "cross " + (i + 1) : "spin rest")));
            states.Add(new State("spin rest", new TimedTransition(2000, "spin 0")));
            return new State("far", states.ToArray());
        }
    }
}
