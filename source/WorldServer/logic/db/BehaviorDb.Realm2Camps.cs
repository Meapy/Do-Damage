using System;
using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The bosses of Realm 2's camps and those who stand with them (Realm2Camps.cs places them; their
    // art and XML are tools/build_realm2.py's). The fights follow the heroes' camps of Exalted
    // Sanctum's realm (AGPL-3.0: the tavern, the hoard, the sword, the merchant, the smith, the brood
    // and the rebels), at this realm's strength. Each has one thing to work out: what keeps the boss
    // from harm, or what not to touch. Followers leave with their boss.
    partial class BehaviorDb
    {
        // a camp boss's health for the players near it
        private static BossStats R2CampStats(int health, int defense) => new BossStats(health, defense, perPlayer: 0.3);

        private static ConditionEffectBehavior R2Shielded() => new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable);

        private static ConditionEffectBehavior R2Asleep() => new ConditionEffectBehavior(ConditionEffectIndex.Invincible);

        // loot by how far out the camp is: 1 the lowlands, 2 the midlands, 3 the Godlands (a land's quest's)
        private static MobDrops[] R2Camp(int tier, string potionA, string potionB, params MobDrops[] extra)
        {
            if (tier >= 3)
                return R2Quest(potionA, potionB, extra);
            var t = tier - 1;
            return new MobDrops[]
            {
                new Threshold(0.025,
                    new TierLoot(8 + t, ItemType.Weapon, 0.07), new TierLoot(9 + t, ItemType.Weapon, 0.035),
                    new TierLoot(9 + t, ItemType.Armor, 0.07), new TierLoot(10 + t, ItemType.Armor, 0.035),
                    new TierLoot(3, ItemType.Ability, 0.06), new TierLoot(4, ItemType.Ability, 0.025 + 0.015 * t),
                    new TierLoot(3, ItemType.Ring, 0.06), new TierLoot(4, ItemType.Ring, 0.025 + 0.015 * t)),
                new Threshold(0.025,
                    new ItemLoot(potionA, 0.075 + 0.05 * t), new ItemLoot(potionB, 0.075 + 0.05 * t)),
            }.Concat(extra).ToArray();
        }

        // a wall of shots side by side for ShootFormation, a tile and a bit apart: `left` either side of
        // the gap, which is as wide as two players and lies `gap` places off the middle
        private static double[] R2Wall(int left, int gap) =>
            Enumerable.Range(-left - 1, left * 2 + 3).Where(i => Math.Abs(i - gap) > 1).SelectMany(i => new[] { 0.0, i * 1.1 }).ToArray();

        // a forged weapon's turn: the smith stands shielded by his anvil until it's broken
        private static State R2Forging(string name, string weapon, string line, string next) =>
            new State(name,
                new Taunt(line),
                R2Shielded(),
                new Prioritize(new Protect(1.0, "R2 Infernal Anvil", 25, 2, 1.5), new Wander(0.2)),
                new Flash(0xFF7A18, 0.4, 4),
                new Shoot(12, 10, projectileIndex: 1, fixedAngle: 0, rotateAngle: 13, coolDown: 1800),
                new State(name + " heat",
                    new TimedTransition(1500, name + " strike")
                    ),
                new State(name + " strike",
                    new SpawnAt(weapon, 0, 1.5),
                    new TimedTransition(800, name + " held")
                    ),
                new State(name + " held",
                    new EntityNotExistsTransition(weapon, 30, next)
                    )
                );

        // a beast in the merchant's cage: harmless until he lets it out, gone with him
        private static State R2Beast(params IStateChildren[] fight) =>
            new State(
                new EntityNotExistsTransition("R2 Beast Merchant", 40, "Gone"),
                new State("Caged",
                    R2Asleep()
                    ),
                new State("Loose", fight),
                new State("Gone", new Suicide())
                );

        private _ Realm2Camps = () => Behav()
        // ---------------------------------------------------------------- the Pirate's Tavern: the
        // piano plays untouched until its regulars are down, then faster as it goes
        .Init("R2 Haunted Piano",
            new State(
                R2CampStats(7000, 10),
                new State("Closed",
                    R2Shielded(),
                    new PlayerWithinTransition(9, "Sing-along")
                    ),
                new State("Sing-along",
                    R2Shielded(),
                    new Taunt(new Cooldown(9000, 3000), "The tavern's full tonight, strangers!", "Everyone sing along!", "Who let YOU in?") { Chat = false },
                    new ShootTurning(14, 5, 72, 0, turn: 17, coolDown: 1400),
                    new EntitiesNotExistsTransition(25, "Ballad", "R2 Tavern Brawler", "R2 Tavern Cutlass")
                    ),
                new State("Playing",
                    new HpLessTransition(0.35, "Last orders"),
                    new State("Ballad",
                        new Taunt("You've emptied my tavern! Then you'll dance ALONE!"),
                        new ShootTurning(14, 4, 90, 0, turn: 11, coolDown: 400),
                        new Shoot(13, 3, shootAngle: 14, projectileIndex: 1, coolDown: 1300),
                        new TimedTransition(6000, "Waltz")
                        ),
                    new State("Waltz",
                        new ShootTurning(14, 3, 120, 1, turn: 19, coolDown: 450),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1800, coolDownOffset: 600),
                        new TimedTransition(5000, "Encore")
                        ),
                    new State("Encore",
                        new ShootTurning(14, 4, 90, 0, turn: -11, coolDown: 400),
                        new Shoot(13, 3, shootAngle: 14, projectileIndex: 1, coolDown: 1300),
                        new TimedTransition(6000, "Waltz")
                        )
                    ),
                new State("Last orders",
                    new Taunt("LAST ORDERS!"),
                    new Flash(0x48C8A0, 0.3, 5),
                    new SpawnRing("R2 Tavern Cutlass", 3, 4),
                    new ShootTurning(14, 4, 90, 0, turn: 13, coolDown: 320),
                    new ShootTurning(14, 4, 90, 0, startAngle: 45, turn: -13, coolDown: 640),
                    new Shoot(13, 4, shootAngle: 12, projectileIndex: 1, predictive: 0.3, coolDown: 1200),
                    new Shoot(13, 12, projectileIndex: 2, coolDown: 2600, coolDownOffset: 1300)
                    ),
                new DropPortalOnDeath("Pirate Cave Portal", 0.35)
                ),
            R2Camp(1, "Potion of Speed", "Potion of Dexterity"))
        .Init("R2 Tavern Brawler",
            new State(
                new EntityNotExistsTransition("R2 Haunted Piano", 40, "Gone"),
                new State("Drinking",
                    R2Quip("*hic*", "Another round!", "Play the one about the sea!"),
                    new Prioritize(new StayCloseToSpawn(0.3, 2), new Wander(0.2)),
                    new PlayerWithinTransition(8, "Brawl")
                    ),
                new State("Brawl",
                    new Prioritize(new StayCloseToSpawn(1.0, 10), new Follow(0.9, 10, 2), new Wander(0.4)),
                    new Shoot(8, 2, shootAngle: 20, coolDown: 1100)
                    ),
                new State("Gone", new Suicide())
                ),
            new Threshold(0.01, new TierLoot(6, ItemType.Weapon, 0.025), new TierLoot(6, ItemType.Armor, 0.025)))
        .Init("R2 Tavern Cutlass",
            new State(
                new EntityNotExistsTransition("R2 Haunted Piano", 40, "Gone"),
                new State("Duel",
                    new Prioritize(new StayCloseToSpawn(1.2, 11), new Charge(2.2, 9, coolDown: 1600), new Orbit(0.8, 3, 9), new Wander(0.4)),
                    new Shoot(5, 3, shootAngle: 22, coolDown: 900)
                    ),
                new State("Gone", new Suicide())
                ),
            new Threshold(0.01, new TierLoot(7, ItemType.Weapon, 0.025), new TierLoot(7, ItemType.Armor, 0.025)))

        // ---------------------------------------------------------------- the Werewolf Pack: the
        // alpha circles while its wolves hunt, and howls for more
        .Init("R2 Pack Alpha",
            new State(
                R2CampStats(9000, 14),
                new State("Prowl",
                    new Prioritize(new StayCloseToSpawn(0.4, 4), new Wander(0.3)),
                    new PlayerWithinTransition(10, "Howl")
                    ),
                new State("Howl",
                    new Taunt("AWOOOOOO!"),
                    R2Shielded(),
                    new Flash(0xFFF8C0, 0.3, 4),
                    new Shoot(14, 12, projectileIndex: 2, coolDown: 9000),
                    new TimedTransition(1600, "Circle")
                    ),
                new State("Hunt",
                    new HpLessTransition(0.6, "Second howl"),
                    new State("Circle",
                        new Prioritize(new StayCloseToSpawn(1.4, 14), new Orbit(1.1, 6, 14), new Wander(0.5)),
                        new Shoot(12, 3, shootAngle: 16, projectileIndex: 1, coolDown: 900),
                        new TimedTransition(3800, "Pounce")
                        ),
                    new State("Pounce",
                        new Flash(0xFF3020, 0.2, 2),
                        new Prioritize(new StayCloseToSpawn(1.4, 16), new Charge(3.2, 12, coolDown: 700)),
                        new Shoot(4, 5, shootAngle: 24, projectileIndex: 0, coolDown: 500),
                        new TimedTransition(2400, "Circle")
                        )
                    ),
                new State("Second howl",
                    new Taunt("The pack hears me. The pack COMES!"),
                    R2Shielded(),
                    new SpawnRing("R2 Pack Wolf", 4, 6),
                    new Shoot(14, 12, projectileIndex: 2, coolDown: 9000),
                    new TimedTransition(1600, "Frenzy circle")
                    ),
                new State("Frenzy",
                    new Flash(0xE8C840, 0.6, 6),
                    new State("Frenzy circle",
                        new Prioritize(new StayCloseToSpawn(1.6, 14), new Orbit(1.5, 5, 14), new Wander(0.5)),
                        new Shoot(12, 5, shootAngle: 14, projectileIndex: 1, predictive: 0.3, coolDown: 750),
                        new TimedTransition(2500, "Frenzy pounce")
                        ),
                    new State("Frenzy pounce",
                        new Prioritize(new StayCloseToSpawn(1.6, 16), new Charge(3.6, 12, coolDown: 450)),
                        new Shoot(4, 6, shootAngle: 60, projectileIndex: 0, coolDown: 450),
                        new Shoot(12, 8, projectileIndex: 1, coolDown: 1200),
                        new TimedTransition(2800, "Frenzy circle")
                        )
                    ),
                new DropPortalOnDeath("Forest Maze Portal", 0.35)
                ),
            R2Camp(2, "Potion of Speed", "Potion of Attack"))
        .Init("R2 Pack Wolf",
            new State(
                new EntityNotExistsTransition("R2 Pack Alpha", 40, "Gone"),
                new State("Pack",
                    new Prioritize(new StayCloseToSpawn(1.3, 14), new Charge(2.4, 8, coolDown: 1800), new Orbit(1.1, 4, 9), new Wander(0.4)),
                    new Shoot(4, 2, shootAngle: 18, coolDown: 700)
                    ),
                new State("Gone", new Suicide())
                ),
            new Threshold(0.01, new TierLoot(8, ItemType.Weapon, 0.02), new TierLoot(8, ItemType.Armor, 0.02)))

        // ---------------------------------------------------------------- the Beast Merchant: lets his
        // animals out one by one; once the last is down he has only his chains
        .Init("R2 Beast Merchant",
            new State(
                R2CampStats(9000, 12),
                new State("Hawking",
                    new Taunt(new Cooldown(8000, 3000), "Finest beasts in the realm! No questions asked!", "Tiger? Basilisk? Slightly used unicorn?") { Chat = false },
                    new Prioritize(new StayCloseToSpawn(0.3, 2), new Wander(0.2)),
                    R2Shielded(),
                    new PlayerWithinTransition(8, "Inspectors")
                    ),
                new State("Selling",
                    R2Shielded(),
                    new Prioritize(new StayCloseToSpawn(0.7, 5), new StayBack(0.7, 6), new Wander(0.3)),
                    new Shoot(12, 3, shootAngle: 25, projectileIndex: 1, coolDown: 1500),
                    new State("Inspectors",
                        new Taunt("Inspectors?! You'll never take my stock! Tiger, SIC 'EM!"),
                        new Order(20, "R2 Smuggled Tiger", "Loose"),
                        new TimedTransition(1000, "Tiger out")
                        ),
                    new State("Tiger out",
                        new EntityNotExistsTransition("R2 Smuggled Tiger", 30, "Second cage")
                        ),
                    new State("Second cage",
                        new Taunt("Do you know what that tiger COST me? Out you come, my scaly friend!"),
                        new Order(20, "R2 Smuggled Basilisk", "Loose"),
                        new TimedTransition(1000, "Basilisk out")
                        ),
                    new State("Basilisk out",
                        new EntityNotExistsTransition("R2 Smuggled Basilisk", 30, "Third cage")
                        ),
                    new State("Third cage",
                        new Taunt("Not the unicorn... you leave me no choice!"),
                        new Order(20, "R2 Smuggled Unicorn", "Loose"),
                        new TimedTransition(1000, "Unicorn out")
                        ),
                    new State("Unicorn out",
                        new EntityNotExistsTransition("R2 Smuggled Unicorn", 30, "Ruined")
                        )
                    ),
                new State("Ruined",
                    new Taunt("My stock! My beautiful stock! I'll put YOU in a cage!"),
                    R2Shielded(),
                    new Flash(0xF0A020, 0.3, 4),
                    new SpawnRing("R2 Smuggled Parrot", 4, 3),
                    new TimedTransition(1500, "Flails")
                    ),
                new State("Chains",
                    new State("Flails",
                        new Prioritize(new StayCloseToSpawn(0.9, 9), new Follow(0.8, 12, 3), new Wander(0.3)),
                        new ShootTurning(12, 4, 90, 0, turn: 23, coolDown: 380),
                        new TimedTransition(5000, "Coins")
                        ),
                    new State("Coins",
                        new Prioritize(new StayCloseToSpawn(0.9, 9), new Orbit(0.8, 5, 12), new Wander(0.3)),
                        new Shoot(12, 5, shootAngle: 12, projectileIndex: 1, predictive: 0.4, coolDown: 800),
                        new Shoot(12, 8, projectileIndex: 0, coolDown: 1600),
                        new TimedTransition(4000, "Flails")
                        )
                    ),
                new DropPortalOnDeath("Forbidden Jungle Portal", 0.35)
                ),
            R2Camp(2, "Potion of Dexterity", "Potion of Wisdom"))
        .Init("R2 Smuggled Tiger",
            R2Beast(
                new Prioritize(new StayCloseToSpawn(1.4, 13), new Charge(2.8, 11, coolDown: 900), new Wander(0.5)),
                new Shoot(4, 4, shootAngle: 20, coolDown: 600)
                ),
            R2Mob("Potion of Attack"))
        .Init("R2 Smuggled Basilisk",
            R2Beast(
                new Prioritize(new StayCloseToSpawn(0.8, 12), new Orbit(0.8, 5, 12), new Wander(0.4)),
                new Shoot(12, 5, shootAngle: 16, coolDown: 1100),
                new Grenade(2.2, 70, 10, coolDown: 2400)
                ),
            R2Mob("Potion of Defense"))
        .Init("R2 Smuggled Unicorn",
            R2Beast(
                new Prioritize(new StayCloseToSpawn(1.6, 13), new Charge(2.6, 12, coolDown: 500), new Wander(0.6)),
                new Shoot(12, 8, coolDown: 1300)
                ),
            R2Mob("Potion of Speed"))
        .Init("R2 Smuggled Parrot",
            new State(
                new EntityNotExistsTransition("R2 Beast Merchant", 40, "Flown"),
                new State("Squawk",
                    R2Quip("SQUAWK! No refunds!", "SQUAWK! Cash only!", "Pretty parrot! Pretty parrot!"),
                    new Prioritize(new StayCloseToSpawn(1.5, 14), new Swirl(1.5, 3, 10), new Wander(0.8)),
                    new Shoot(8, 2, shootAngle: 16, coolDown: 900)
                    ),
                new State("Flown", new Suicide())
                ),
            R2Mob("Potion of Dexterity"))

        // ---------------------------------------------------------------- the False Sword in the Stone:
        // it never moves; swords fall on the marked ground, more and faster the nearer it is to drawn
        .Init("R2 False Sword",
            new State(
                R2CampStats(13000, 20),
                new State("Stone",
                    R2Asleep(),
                    new PlayerWithinTransition(6, "Awaken")
                    ),
                new State("Awaken",
                    R2Shielded(),
                    new Taunt("Are you worthy to draw me from this stone?"),
                    new Flash(0x8A50E0, 0.3, 4),
                    new TimedTransition(1500, "Trial")
                    ),
                new State("Trial",
                    new ShootTurning(14, 5, 72, 0, turn: 37, coolDown: 650),
                    new Shoot(13, 4, shootAngle: 9, projectileIndex: 1, coolDown: 1500),
                    new HpLessTransition(0.7, "Unworthy")
                    ),
                new State("Unworthy",
                    new Taunt("Not worthy. Not even CLOSE."),
                    R2Shielded(),
                    new Flash(0x8A50E0, 0.3, 4),
                    new TimedTransition(1800, "Falling blades")
                    ),
                new State("Falling blades",
                    new ShootTurning(14, 5, 72, 0, turn: 37, coolDown: 650),
                    new Shoot(13, 4, shootAngle: 9, projectileIndex: 1, coolDown: 1500),
                    new BombPattern(6, new[] { 4.0, 7.5 }, 1.6, 110, 0xFF8A50E0, coolDown: 2000, turn: 30, delayMs: 1100),
                    new HpLessTransition(0.35, "Storm")
                    ),
                new State("Storm",
                    new Taunt("THEN LET THE STONE BE YOUR GRAVE!"),
                    R2Shielded(),
                    new Flash(0xFF3060, 0.25, 6),
                    new TimedTransition(1800, "Sword storm")
                    ),
                new State("Sword storm",
                    new ShootTurning(14, 4, 90, 2, turn: 14, coolDown: 450),
                    new Shoot(13, 5, shootAngle: 10, projectileIndex: 1, coolDown: 1300),
                    new BombPattern(8, new[] { 3.5, 7.0 }, 1.6, 120, 0xFF8A50E0, coolDown: 1700, turn: 22.5, delayMs: 1000),
                    new BombPattern(1, new[] { 0.0 }, 1.9, 130, 0xFFFF3060, coolDown: 1700, coolDownOffset: 850, delayMs: 1000, aimed: true)
                    ),
                new DropPortalOnDeath("Ancient Ruins Portal", 0.35)
                ),
            R2Camp(2, "Potion of Attack", "Potion of Vitality"))

        // ---------------------------------------------------------------- the Rebel Outpost: a commander
        // with an engineer who mends him, two sharpshooters and a bruiser
        .Init("R2 Rebel Commander",
            new State(
                R2CampStats(15000, 20),
                new State("Parade",
                    new Taunt(new Cooldown(9000, 3000), "Oryx's taxes are the last he'll have from us!", "Hold the line, rebels!") { Chat = false },
                    new Prioritize(new StayCloseToSpawn(0.3, 2), new Wander(0.2)),
                    new PlayerWithinTransition(11, "Ranks")
                    ),
                new State("Ranks",
                    new Taunt("Oryx's dogs, or fools? Either way: FIRE!"),
                    new ConditionEffectBehavior(ConditionEffectIndex.Armored),
                    new Prioritize(new StayCloseToSpawn(0.6, 6), new Wander(0.3)),
                    new ShootTurning(14, 4, 90, 0, startAngle: 45, turn: 45, coolDown: 1400),
                    new Shoot(12, 3, shootAngle: 22, projectileIndex: 1, coolDown: 1500),
                    new HpLessTransition(0.5, "Barrage shield"),
                    new EntitiesNotExistsTransition(30, "Barrage shield", "R2 Rebel Engineer", "R2 Rebel Sharpshooter", "R2 Rebel Brawler")
                    ),
                new State("Barrage shield",
                    new Taunt("Mortars! Bring it ALL down!"),
                    R2Shielded(),
                    new Flash(0x5A88C4, 0.3, 5),
                    new TimedTransition(2000, "Barrage")
                    ),
                new State("Barrage",
                    new Prioritize(new StayCloseToSpawn(0.8, 8), new Follow(0.6, 12, 5), new Wander(0.3)),
                    new BombPattern(6, new[] { 3.0, 6.0, 9.0 }, 1.9, 110, 0xFFFF6020, coolDown: 2600, turn: 30, delayMs: 1300),
                    new ShootTurning(14, 4, 90, 2, startAngle: 45, turn: 17, coolDown: 600),
                    new Shoot(12, 3, shootAngle: 18, projectileIndex: 0, coolDown: 1500)
                    ),
                new DropPortalOnDeath("Undead Lair Portal", 0.3)
                ),
            R2Camp(2, "Potion of Defense", "Potion of Attack"))
        .Init("R2 Rebel Engineer",
            new State(
                new EntityNotExistsTransition("R2 Rebel Commander", 45, "Scatter"),
                new State("Repairs",
                    new Prioritize(new Orbit(0.8, 3.5, 20, "R2 Rebel Commander"), new Wander(0.3)),
                    new ShootTurning(11, 2, 180, 0, turn: 29, coolDown: 500),
                    new HealEntity(9, "R2 Rebel Commander", 150, coolDown: 2000),
                    new HpLessTransition(0.4, "Overload")
                    ),
                new State("Overload",
                    new Taunt("Stand back, it's going to BLOW!"),
                    new Prioritize(new Follow(1.2, 11, 2), new Wander(0.4)),
                    new ShootTurning(11, 5, 72, 0, turn: 26, coolDown: 600)
                    ),
                new State("Scatter", new Suicide())
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Rebel Sharpshooter",
            new State(
                new EntityNotExistsTransition("R2 Rebel Commander", 45, "Scatter"),
                new Prioritize(new StayCloseToSpawn(0.8, 4), new StayBack(0.8, 6), new Wander(0.2)),
                new State("Aim",
                    new Shoot(15, predictive: 0.8, coolDown: 1500),
                    new HpLessTransition(0.4, "Volley")
                    ),
                new State("Volley",
                    new Shoot(13, 3, shootAngle: 14, coolDown: 1200)
                    ),
                new State("Scatter", new Suicide())
                ),
            R2Mob("Potion of Dexterity"))
        .Init("R2 Rebel Brawler",
            new State(
                new EntityNotExistsTransition("R2 Rebel Commander", 45, "Scatter"),
                new State("Rush",
                    new Prioritize(new StayCloseToSpawn(1.2, 12), new Charge(2.4, 10, coolDown: 1500), new Follow(0.8, 11, 1.5), new Wander(0.3)),
                    new Shoot(5, 3, shootAngle: 24, coolDown: 700)
                    ),
                new State("Scatter", new Suicide())
                ),
            R2Mob("Potion of Attack"))

        // ---------------------------------------------------------------- the Giant Critter Brood: safe in
        // its shell until its eggs are broken; then its young come, each bigger than the last
        .Init("R2 Critter Brood",
            new State(
                R2CampStats(20000, 18),
                new State("Brooding",
                    R2Shielded(),
                    new PlayerWithinTransition(10, "Guarding")
                    ),
                new State("Guarding",
                    R2Shielded(),
                    new ShootTurning(14, 6, 60, 1, turn: 20, coolDown: 2200),
                    new EntityNotExistsTransition("R2 Critter Egg", 20, "Roused")
                    ),
                new State("Roused",
                    new Taunt("SKREEEEEE!"),
                    new Flash(0xD84020, 0.3, 4),
                    new SpawnRing("R2 Critter Skitterer", 2, 5),
                    new TimedTransition(800, "Spikes")
                    ),
                new State("Fury",
                    new HpLessTransition(0.45, "Hatching goliath"),
                    new State("Spikes",
                        new Shoot(15, 5, shootAngle: 20, projectileIndex: 0, fixedAngle: 45, rotateAngle: 90, coolDown: 600),
                        new Shoot(15, 5, shootAngle: 20, projectileIndex: 0, fixedAngle: 225, rotateAngle: 90, coolDown: 600),
                        new KeepMinions("R2 Critter Hatchling", 3, coolDown: 2500),
                        new TimedTransition(6000, "Spit")
                        ),
                    new State("Spit",
                        new Shoot(14, 5, shootAngle: 13, projectileIndex: 2, predictive: 0.4, coolDown: 900),
                        new ShootTurning(14, 8, 45, 1, turn: 22, coolDown: 1600),
                        new Grenade(2.4, 110, 12, coolDown: 1700, color: 0xFF98B038),
                        new TimedTransition(5000, "Spikes")
                        )
                    ),
                new State("Goliath",
                    R2Shielded(),
                    new Flash(0xD84020, 0.4, 8),
                    new State("Hatching goliath",
                        new Taunt("SKREEEEEE! SKRAAAAAA!"),
                        new SpawnAt("R2 Critter Goliath", 0, 2),
                        new TimedTransition(1500, "Goliath out")
                        ),
                    new State("Goliath out",
                        new ShootTurning(14, 6, 60, 1, turn: 20, coolDown: 2000),
                        new EntityNotExistsTransition("R2 Critter Goliath", 35, "Desperate")
                        )
                    ),
                new State("Desperate",
                    new Shoot(15, 5, shootAngle: 20, projectileIndex: 0, fixedAngle: 45, rotateAngle: 45, coolDown: 500),
                    new Shoot(15, 5, shootAngle: 20, projectileIndex: 0, fixedAngle: 225, rotateAngle: 45, coolDown: 500),
                    new Shoot(14, 5, shootAngle: 13, projectileIndex: 2, predictive: 0.4, coolDown: 1200)
                    ),
                new DropPortalOnDeath("Spider Den Portal", 0.35)
                ),
            R2Camp(3, "Potion of Vitality", "Potion of Defense"))
        .Init("R2 Critter Egg",
            new State(
                new EntityNotExistsTransition("R2 Critter Brood", 40, "Gone"),
                new State("Laid",
                    new PlayerWithinTransition(6, "Hatching")
                    ),
                new State("Hatching",
                    new Flash(0xD84020, 0.5, 30),
                    new Spawn("R2 Critter Hatchling", maxChildren: 2, initialSpawn: 0, coolDown: 4000)
                    ),
                new State("Gone", new Suicide())
                ))
        .Init("R2 Critter Hatchling",
            new State(
                new EntityNotExistsTransition("R2 Critter Brood", 40, "Gone"),
                new State("Scuttle",
                    new Prioritize(new StayCloseToSpawn(1.3, 13), new Swirl(1.3, 2, 9), new Wander(0.7)),
                    new Shoot(6, coolDown: 800)
                    ),
                new State("Gone", new Suicide())
                ))
        .Init("R2 Critter Skitterer",
            new State(
                new EntityNotExistsTransition("R2 Critter Brood", 40, "Gone"),
                new State("Skitter",
                    new Prioritize(new Orbit(1.0, 6, 20, "R2 Critter Brood"), new Wander(0.4)),
                    new Shoot(12, 4, shootAngle: 17, coolDown: 1200)
                    ),
                new State("Gone", new Suicide())
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Critter Goliath",
            new State(
                new EntityNotExistsTransition("R2 Critter Brood", 40, "Gone"),
                new State("Shell",
                    R2Shielded(),
                    new TimedTransition(1200, "Stalk")
                    ),
                new State("Stalk",
                    new Prioritize(new StayCloseToSpawn(0.9, 12), new Follow(0.8, 14, 3), new Wander(0.3)),
                    new ShootTurning(14, 3, 120, 0, turn: 17, coolDown: 320),
                    new TimedTransition(4500, "Lunge")
                    ),
                new State("Lunge",
                    new Flash(0xD84020, 0.2, 3),
                    new Prioritize(new StayCloseToSpawn(1.4, 13), new Charge(2.8, 13, coolDown: 700)),
                    new Shoot(12, 5, shootAngle: 13, projectileIndex: 1, coolDown: 900),
                    new Shoot(12, 5, shootAngle: 13, projectileIndex: 1, angleOffset: 180, coolDown: 900),
                    new TimedTransition(2500, "Stalk")
                    ),
                new State("Gone", new Suicide())
                ),
            R2Mob("Potion of Defense"))

        // ---------------------------------------------------------------- the Infernal Ironsmith: forges
        // a sword, an axe and a spear against you, safe at his anvil while each still flies
        .Init("R2 Infernal Ironsmith",
            new State(
                R2CampStats(22000, 24),
                new State("Bellows",
                    new Prioritize(new StayCloseToSpawn(0.3, 3), new Wander(0.2)),
                    new PlayerWithinTransition(11, "Smithing")
                    ),
                new State("Smithing",
                    new Taunt("Fine ore, adventurers. You'll make a fine BLADE!"),
                    new Prioritize(new Orbit(0.7, 4.5, 18, "R2 Infernal Anvil"), new Wander(0.3)),
                    new ShootTurning(13, 3, 120, 0, turn: 40, coolDown: 900),
                    new Shoot(13, 3, shootAngle: 14, projectileIndex: 2, coolDown: 1400),
                    new HpLessTransition(0.75, "Sword heat")
                    ),
                R2Forging("Sword", "R2 Forged Sword", "Behold! A sword to open you from crown to heel!", "Smithing 2"),
                new State("Smithing 2",
                    new Prioritize(new Orbit(0.8, 4.5, 18, "R2 Infernal Anvil"), new Wander(0.3)),
                    new ShootTurning(13, 4, 90, 0, turn: 31, coolDown: 800),
                    new Shoot(13, 4, shootAngle: 13, projectileIndex: 2, coolDown: 1300),
                    new HpLessTransition(0.5, "Axe heat")
                    ),
                R2Forging("Axe", "R2 Forged Axe", "Behold! An axe to fell kings!", "Smithing 3"),
                new State("Smithing 3",
                    new Prioritize(new Orbit(0.9, 4.5, 18, "R2 Infernal Anvil"), new Wander(0.3)),
                    new ShootTurning(13, 5, 72, 0, turn: 26, coolDown: 750),
                    new Shoot(13, 4, shootAngle: 13, projectileIndex: 2, coolDown: 1200),
                    new HpLessTransition(0.28, "Spear heat")
                    ),
                R2Forging("Spear", "R2 Forged Spear", "Behold! A spear, my masterwork!", "Sullied"),
                new State("Sullied",
                    new Taunt("You've sullied my craft. I'll finish you with my HANDS!"),
                    new Order(30, "R2 Infernal Anvil", "Cold"),
                    new Prioritize(new StayCloseToSpawn(1.2, 13), new Charge(2.2, 12, coolDown: 1400), new Wander(0.4)),
                    new Shoot(13, 5, shootAngle: 18, projectileIndex: 0, coolDown: 1000),
                    new Shoot(13, 10, projectileIndex: 1, coolDown: 1700, coolDownOffset: 500)
                    ),
                new DropPortalOnDeath("Abyss of Demons Portal", 0.35)
                ),
            R2Camp(3, "Potion of Attack", "Potion of Defense"))
        .Init("R2 Infernal Anvil",
            new State(
                R2Asleep(),
                new EntityNotExistsTransition("R2 Infernal Ironsmith", 40, "Gone"),
                new State("Glow",
                    new ShootTurning(11, 4, 90, 0, turn: 33, coolDown: 1600)
                    ),
                new State("Cold"),
                new State("Gone", new Decay(1500))
                ))
        .Init("R2 Forged Sword",
            new State(
                new EntityNotExistsTransition("R2 Infernal Ironsmith", 40, "Gone"),
                new State("Sword lunge",
                    new Prioritize(new StayCloseToSpawn(1.6, 11), new Charge(3.0, 12, coolDown: 600)),
                    new Shoot(5, 3, shootAngle: 20, coolDown: 400),
                    new TimedTransition(3000, "Sword rest")
                    ),
                new State("Sword rest",
                    new Prioritize(new StayCloseToSpawn(0.6, 10), new Wander(0.4)),
                    new Shoot(12, 8, projectileIndex: 1, coolDown: 800),
                    new TimedTransition(1800, "Sword lunge")
                    ),
                new State("Gone", new Suicide())
                ))
        .Init("R2 Forged Axe",
            new State(
                new EntityNotExistsTransition("R2 Infernal Ironsmith", 40, "Gone"),
                new State("Axe spin",
                    new Prioritize(new StayCloseToSpawn(0.9, 11), new Follow(0.9, 13, 1.5), new Wander(0.3)),
                    new ShootTurning(12, 6, 60, 0, turn: 20, coolDown: 600),
                    new TimedTransition(3200, "Axe cleave")
                    ),
                new State("Axe cleave",
                    new Prioritize(new StayCloseToSpawn(0.5, 11), new Wander(0.3)),
                    new Shoot(12, 7, shootAngle: 12, coolDown: 1000),
                    new BombPattern(1, new[] { 0.0 }, 2.2, 130, 0xFFFF7A18, coolDown: 1600, delayMs: 1000, aimed: true),
                    new TimedTransition(3200, "Axe spin")
                    ),
                new State("Gone", new Suicide())
                ))
        .Init("R2 Forged Spear",
            new State(
                new EntityNotExistsTransition("R2 Infernal Ironsmith", 40, "Gone"),
                new State("Spear circle",
                    new Prioritize(new Orbit(1.3, 5, 14), new Wander(0.5)),
                    new Shoot(14, 2, shootAngle: 10, predictive: 0.5, coolDown: 650),
                    new TimedTransition(3000, "Spear thrust")
                    ),
                new State("Spear thrust",
                    new Prioritize(new StayCloseToSpawn(1.6, 12), new Charge(3.4, 13, coolDown: 800)),
                    new Shoot(14, 2, shootAngle: 16, coolDown: 500),
                    new Shoot(14, 2, shootAngle: 16, angleOffset: 180, coolDown: 500),
                    new TimedTransition(2400, "Spear circle")
                    ),
                new State("Gone", new Suicide())
                ))

        // ---------------------------------------------------------------- the Slumbering Dragon: asleep on
        // its hoard. Breaking the hoard pays well, and drives the dragon mad
        .Init("R2 Slumbering Dragon",
            new State(
                R2CampStats(26000, 26),
                new State("Asleep",
                    R2Asleep(),
                    new Taunt(new Cooldown(4000, 2000), "Zzz...", "Zzz... mine... zzz...", "...gold... zzz...") { Chat = false },
                    new PlayerWithinTransition(6, "Waking"),
                    new EntityNotExistsTransition("R2 Dragon's Treasure", 20, "Robbed")
                    ),
                new State("Waking",
                    R2Shielded(),
                    new Taunt("Little heroes. Have you come for my treasure?", "Who DARES wake me?", "Touch one coin, and burn."),
                    new TimedTransition(2000, "Stream")
                    ),
                new State("Awake",
                    new HpLessTransition(0.3, "Greed"),
                    new EntityNotExistsTransition("R2 Dragon's Treasure", 30, "Robbed"),
                    new State("Stream",
                        new Prioritize(new StayCloseToSpawn(0.6, 8), new Follow(0.5, 14, 4), new Wander(0.3)),
                        new Shoot(14, 2, shootAngle: 12, projectileIndex: 0, coolDown: 550),
                        new Shoot(14, 3, shootAngle: 24, projectileIndex: 0, coolDown: 1400, coolDownOffset: 400),
                        new TimedTransition(5500, "Wheel")
                        ),
                    new State("Wheel",
                        new Prioritize(new Orbit(1.2, 6, 24, "R2 Dragon's Treasure"), new Wander(0.4)),
                        new ShootTurning(18, 8, 45, 1, turn: 17, coolDown: 950),
                        new Shoot(13, 3, shootAngle: 20, projectileIndex: 2, coolDown: 1700),
                        new TimedTransition(5500, "Stream")
                        )
                    ),
                new State("Robbed",
                    R2Shielded(),
                    new Taunt("MY GOLD! THIEVES! I WILL MELT IT BACK OUT OF YOUR BONES!"),
                    new Flash(0xFF3010, 0.25, 8),
                    new TimedTransition(2200, "Madness")
                    ),
                new State("Greed",
                    R2Shielded(),
                    new Taunt("Your greed shall be your undoing!"),
                    new Flash(0xFF7A18, 0.3, 6),
                    new TimedTransition(1800, "Last stand")
                    ),
                new State("Last stand",
                    new Prioritize(new StayCloseToSpawn(0.9, 12), new Follow(0.8, 16, 3), new Wander(0.3)),
                    new Shoot(14, 3, shootAngle: 12, projectileIndex: 0, coolDown: 600),
                    new ShootTurning(18, 8, 45, 1, turn: 17, coolDown: 1100),
                    new Shoot(13, 5, shootAngle: 18, projectileIndex: 2, coolDown: 2200)
                    ),
                new State("Madness",
                    new Prioritize(new StayCloseToSpawn(1.4, 15), new Charge(2.4, 14, coolDown: 1200), new Wander(0.5)),
                    new Shoot(14, 4, shootAngle: 11, projectileIndex: 0, predictive: 0.3, coolDown: 600),
                    new ShootTurning(18, 10, 36, 1, turn: 13, coolDown: 900),
                    new Shoot(13, 5, shootAngle: 18, projectileIndex: 2, coolDown: 1900),
                    new BombPattern(1, new[] { 0.0 }, 2.4, 140, 0xFFFF6010, coolDown: 1800, delayMs: 1100, aimed: true)
                    ),
                new DropPortalOnDeath("Lair of Draconis Portal", 0.12),
                new DropPortalOnDeath("Treasure Cave Portal", 0.2, xAdjustment: 2)
                ),
            R2Camp(3, "Potion of Vitality", "Potion of Wisdom",
                new Threshold(0.025, new ItemLoot("Potion of Life", 0.015), new ItemLoot("Potion of Mana", 0.015))))
        .Init("R2 Dragon's Treasure",
            new State(
                R2CampStats(9000, 10),
                new EntityNotExistsTransition("R2 Slumbering Dragon", 40, "Left"),
                new State("Heaped",
                    new DamageTakenTransition(1, "Spilling")
                    ),
                new State("Spilling",
                    new ShootTurning(11, 6, 60, 0, turn: 24, coolDown: 900)
                    ),
                new State("Left",
                    new Decay(20000)
                    )
                ),
            new Threshold(0.05,
                new TierLoot(5, ItemType.Ring, 0.06), new TierLoot(4, ItemType.Ring, 0.1), new TierLoot(5, ItemType.Ability, 0.03),
                new ItemLoot("Potion of Dexterity", 0.2), new ItemLoot("Potion of Speed", 0.2)))

        // ---------------------------------------------------------------- the Iron Marshal, who holds a
        // waystone with his file: they march round him and fire on his word, and their bodies take
        // what's meant for him. With half of him gone he calls a second file, then draws his sabre
        .Init("R2 Iron Marshal",
            new State(
                R2CampStats(30000, 26),
                new State("On parade",
                    R2Asleep(),
                    new Taunt(new Cooldown(9000, 3000), "Left! Left! Left, right, left!", "This stone is closed, by order of a king you've never heard of.") { Chat = false },
                    new PlayerWithinTransition(11, "To arms")
                    ),
                new State("To arms",
                    new Taunt("Intruders at the stone! Company, form on ME!"),
                    R2Shielded(),
                    new Flash(0xC02020, 0.3, 4),
                    new TimedTransition(1600, "March")
                    ),
                new State("Company",
                    new HpLessTransition(0.5, "Second file"),
                    new State("March",
                        new Order(30, "R2 Marshal's Soldier", "Rank"),
                        new Prioritize(new StayCloseToSpawn(0.7, 8), new Follow(0.5, 14, 5), new Wander(0.2)),
                        new ShootTurning(15, 6, 60, 1, turn: 23, coolDown: 1100),
                        new Shoot(13, 3, shootAngle: 14, projectileIndex: 2, coolDown: 1500),
                        new TimedTransition(4200, "Present")
                        ),
                    new State("Present",
                        new Taunt("PRESENT...") { Chat = false },
                        new Order(30, "R2 Marshal's Soldier", "Level"),
                        new Flash(0xFFD040, 0.2, 5),
                        new TimedTransition(1100, "Fire")
                        ),
                    new State("Fire",
                        new Taunt("FIRE!") { Chat = false },
                        new Order(30, "R2 Marshal's Soldier", "Volley"),
                        new ShootTurning(15, 12, 30, 1, turn: 15, coolDown: 900),
                        new TimedTransition(2300, "March")
                        )
                    ),
                new State("Second file",
                    new Taunt("Second file, ADVANCE! Nobody relieves this company!"),
                    R2Shielded(),
                    new Flash(0xC02020, 0.25, 6),
                    new SpawnRing("R2 Marshal's Soldier", 6, 5),
                    new TimedTransition(1800, "Sabre")
                    ),
                new State("Last order",
                    new State("Sabre",
                        new Taunt("Sabres! With me!") { Chat = false },
                        new Order(30, "R2 Marshal's Soldier", "Bayonets"),
                        new Prioritize(new StayCloseToSpawn(1.5, 14), new Charge(3.0, 14, coolDown: 900), new Wander(0.4)),
                        new Shoot(5, 5, shootAngle: 22, projectileIndex: 0, coolDown: 650),
                        new Shoot(14, 10, projectileIndex: 1, coolDown: 1500, coolDownOffset: 500),
                        new TimedTransition(4200, "Rally")
                        ),
                    new State("Rally",
                        new Order(30, "R2 Marshal's Soldier", "Level"),
                        new Prioritize(new StayCloseToSpawn(0.8, 8), new Wander(0.3)),
                        new BombPattern(8, new[] { 3.5, 7.0 }, 1.7, 120, 0xFFC02020, coolDown: 1900, turn: 22.5, delayMs: 1100),
                        new ShootTurning(15, 4, 90, 1, turn: 15, coolDown: 420),
                        new TimedTransition(1200, "Rally fire")
                        ),
                    new State("Rally fire",
                        new Order(30, "R2 Marshal's Soldier", "Volley"),
                        new Prioritize(new StayCloseToSpawn(0.8, 8), new Wander(0.3)),
                        new BombPattern(8, new[] { 3.5, 7.0 }, 1.7, 120, 0xFFC02020, coolDown: 1900, turn: 22.5, delayMs: 1100),
                        new ShootTurning(15, 4, 90, 1, startAngle: 45, turn: 15, coolDown: 420),
                        new TimedTransition(3400, "Sabre")
                        )
                    )
                ),
            R2Camp(3, "Potion of Attack", "Potion of Defense",
                new Threshold(0.025, new ItemLoot("Potion of Life", 0.03))))
        .Init("R2 Marshal's Soldier",
            new State(
                new EntityNotExistsTransition("R2 Iron Marshal", 45, "Dismissed"),
                new State("At ease",
                    R2Asleep(),
                    new OrbitSlots(0.4, 3.4, 8, "R2 Iron Marshal")
                    ),
                new State("Rank",
                    new OrbitSlots(0.8, 3.4, 8, "R2 Iron Marshal")
                    ),
                new State("Level",
                    new OrbitSlots(0.35, 4.4, 8, "R2 Iron Marshal"),
                    new Flash(0xFFD040, 0.2, 5)
                    ),
                new State("Volley",
                    new OrbitSlots(0.35, 4.4, 8, "R2 Iron Marshal"),
                    new Shoot(16, predictive: 0.4, coolDown: 1000),
                    new TimedTransition(2300, "Rank")
                    ),
                new State("Bayonets",
                    new Prioritize(new StayCloseToSpawn(1.2, 15), new Charge(2.4, 12, coolDown: 1500), new Orbit(1.0, 4, 12), new Wander(0.4)),
                    new Shoot(5, 2, shootAngle: 20, coolDown: 1000)
                    ),
                new State("Dismissed", new Decay(400))
                ),
            R2Mob("Potion of Attack"))

        // ---------------------------------------------------------------- the Gilded Magistrate: hops about
        // his court behind walls of shots, each with one way through; from half health he leaves a
        // double where he stood, and his gavel falls on whoever stands still
        .Init("R2 Gilded Magistrate",
            new State(
                R2CampStats(28000, 20),
                new State("Recess",
                    R2Asleep(),
                    new Taunt(new Cooldown(9000, 3000), "Court's in recess. The stone stays SEALED.", "Order. ORDER. Oh, nobody's here.") { Chat = false },
                    new PlayerWithinTransition(11, "All rise")
                    ),
                new State("All rise",
                    new Taunt("All rise! The court finds you GUILTY. We'll hear the case afterwards."),
                    R2Shielded(),
                    new Flash(0xC890FF, 0.3, 4),
                    new TimedTransition(1600, "Walls")
                    ),
                new State("Hearing",
                    new HpLessTransition(0.5, "Contempt"),
                    new ThiefBlink(3600, 4, 9, 12, chased: 40),
                    new State("Walls",
                        new Prioritize(new StayCloseToSpawn(0.6, 10), new Wander(0.3)),
                        new ShootFormation(18, 4, R2Wall(left: 4, gap: 0), projectileIndex: 0, fixedAngle: 0, rotateAngle: 45, coolDown: 1800),
                        new Shoot(13, 3, shootAngle: 16, projectileIndex: 1, coolDown: 1200),
                        new TimedTransition(7200, "Gavel")
                        ),
                    new State("Gavel",
                        new Taunt("SUSTAINED!", "OVERRULED!", "STRUCK from the record!") { Chat = false },
                        new Prioritize(new StayCloseToSpawn(0.6, 10), new Wander(0.3)),
                        new BombPattern(1, new[] { 0.0 }, 2.4, 140, 0xFFFFC840, coolDown: 1300, delayMs: 1000, aimed: true),
                        new Shoot(13, 10, projectileIndex: 2, coolDown: 1900, coolDownOffset: 900),
                        new TimedTransition(5200, "Walls")
                        )
                    ),
                new State("Contempt",
                    new Taunt("Contempt! CONTEMPT OF COURT! I'll try you all at ONCE!"),
                    R2Shielded(),
                    new Flash(0xFFC840, 0.25, 7),
                    new SpawnAt("R2 Magistrate's Double", -4, 0),
                    new SpawnAt("R2 Magistrate's Double", 4, 0),
                    new TimedTransition(1900, "Cross walls")
                    ),
                new State("Sentence",
                    new ThiefBlink(3000, 4, 9, 12, chased: 40, decoy: "R2 Magistrate's Double"),
                    new State("Cross walls",
                        new Prioritize(new StayCloseToSpawn(0.8, 10), new Wander(0.3)),
                        new ShootFormation(18, 4, R2Wall(left: 4, gap: 1), projectileIndex: 0, fixedAngle: 0, rotateAngle: 30, coolDown: 1500),
                        new Shoot(13, 5, shootAngle: 14, projectileIndex: 1, coolDown: 1100),
                        new TimedTransition(6400, "Hammering")
                        ),
                    new State("Hammering",
                        new Taunt("Guilty! GUILTY! GUILTY!") { Chat = false },
                        new Prioritize(new StayCloseToSpawn(0.8, 10), new Wander(0.3)),
                        new BombPattern(1, new[] { 0.0 }, 2.4, 150, 0xFFFFC840, coolDown: 1000, delayMs: 950, aimed: true),
                        new BombPattern(6, new[] { 5.0 }, 1.8, 120, 0xFFC890FF, coolDown: 2000, turn: 30, delayMs: 1100),
                        new ShootTurning(15, 8, 45, 2, turn: 22, coolDown: 1300),
                        new TimedTransition(5400, "Cross walls")
                        )
                    )
                ),
            R2Camp(3, "Potion of Wisdom", "Potion of Dexterity",
                new Threshold(0.025, new ItemLoot("Potion of Mana", 0.03))))
        .Init("R2 Magistrate's Double",
            new State(
                new EntityNotExistsTransition("R2 Gilded Magistrate", 45, "Dismissed"),
                new State("Objection",
                    new Prioritize(new StayCloseToSpawn(0.6, 6), new Wander(0.4)),
                    new Shoot(13, 3, shootAngle: 16, coolDown: 1400),
                    new TimedTransition(9000, "Dismissed")
                    ),
                new State("Dismissed", new Suicide())
                ))

        // ---------------------------------------------------------------- the Pale Prophet: light from one
        // hand and dark from the other, ring after ring. The Orb of Dawn mends him and the Orb of Dusk
        // dims those near it; he calls them back once
        .Init("R2 Pale Prophet",
            new State(
                R2CampStats(28000, 18),
                new State("Praying",
                    R2Asleep(),
                    new Taunt(new Cooldown(9000, 3000), "Day keeps the stone. Night keeps the stone.", "I have seen the end. You were in it.") { Chat = false },
                    new PlayerWithinTransition(11, "Omen")
                    ),
                new State("Omen",
                    new Taunt("You came. I said you would come. I also said how it ENDS."),
                    R2Shielded(),
                    new Flash(0xFFE890, 0.3, 4),
                    new TimedTransition(1700, "Dawn")
                    ),
                new State("Two faiths",
                    new HpLessTransition(0.5, "Eclipse"),
                    new State("Dawn",
                        new Prioritize(new StayCloseToSpawn(0.6, 7), new Wander(0.3)),
                        new ShootTurning(16, 12, 30, 0, turn: 15, coolDown: 1500),
                        new ShootTurning(16, 12, 30, 1, startAngle: 15, turn: 15, coolDown: 1500, coolDownOffset: 750),
                        new Shoot(13, 3, shootAngle: 20, projectileIndex: 2, coolDown: 1700),
                        new TimedTransition(6000, "Dusk")
                        ),
                    new State("Dusk",
                        new Prioritize(new StayCloseToSpawn(0.9, 10), new Orbit(0.8, 6, 14), new Wander(0.3)),
                        new ShootTurning(16, 3, 120, 0, turn: 12, coolDown: 240),
                        new ShootTurning(16, 3, 120, 1, startAngle: 60, turn: -9, coolDown: 340),
                        new TimedTransition(5600, "Dawn")
                        )
                    ),
                new State("Eclipse",
                    new Taunt("The sun goes OUT. I said this, too!"),
                    R2Shielded(),
                    new Flash(0x8A58F0, 0.25, 8),
                    new SpawnAt("R2 Orb of Dawn", -4, 0),
                    new SpawnAt("R2 Orb of Dusk", 4, 0),
                    new ConditionAura(16, ConditionEffectIndex.Darkness, 2500, coolDown: 60000),
                    new TimedTransition(2200, "Long night")
                    ),
                new State("Last verse",
                    new State("Long night",
                        new Prioritize(new StayCloseToSpawn(1.0, 10), new Follow(0.7, 14, 4), new Wander(0.3)),
                        new ShootTurning(16, 4, 90, 1, turn: 11, coolDown: 260),
                        new ShootTurning(16, 4, 90, 0, startAngle: 45, turn: -13, coolDown: 420),
                        new Shoot(13, 3, shootAngle: 18, projectileIndex: 2, predictive: 0.3, coolDown: 1500),
                        new TimedTransition(6200, "Falling stars")
                        ),
                    new State("Falling stars",
                        new Prioritize(new StayCloseToSpawn(0.8, 7), new Wander(0.3)),
                        new BombPattern(6, new[] { 3.0, 6.5 }, 1.8, 125, 0xFFFFE070, coolDown: 2000, turn: 30, delayMs: 1100),
                        new BombPattern(6, new[] { 4.8, 8.2 }, 1.8, 125, 0xFF8A58F0, coolDown: 2000, coolDownOffset: 1000, startAngle: 30, turn: 30, delayMs: 1100),
                        new ShootTurning(16, 14, 360.0 / 14, 0, turn: 13, coolDown: 1600),
                        new TimedTransition(6000, "Long night")
                        )
                    )
                ),
            R2Camp(3, "Potion of Vitality", "Potion of Wisdom",
                new Threshold(0.025, new ItemLoot("Potion of Life", 0.015), new ItemLoot("Potion of Mana", 0.015))))
        .Init("R2 Orb of Dawn",
            new State(
                new EntityNotExistsTransition("R2 Pale Prophet", 45, "Out"),
                new State("Shining",
                    new OrbitSlots(1.0, 4.5, 2, "R2 Pale Prophet"),
                    new HealEntity(12, "R2 Pale Prophet", 180, coolDown: 2000),
                    new ShootTurning(14, 5, 72, 0, turn: 21, coolDown: 1300)
                    ),
                new State("Out", new Suicide())
                ),
            R2Mob("Potion of Vitality"))
        .Init("R2 Orb of Dusk",
            new State(
                new EntityNotExistsTransition("R2 Pale Prophet", 45, "Out"),
                new State("Dimming",
                    new OrbitSlots(0.8, 7, 2, "R2 Pale Prophet", reverse: true),
                    new ConditionAura(3.5, ConditionEffectIndex.Darkness, 1500, coolDown: 1000),
                    new ShootTurning(14, 6, 60, 0, turn: -17, coolDown: 1500)
                    ),
                new State("Out", new Suicide())
                ),
            R2Mob("Potion of Wisdom"))
        ;
    }
}
