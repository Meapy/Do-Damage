using System.Linq;
using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    // The Crawling Depths as Exalted Sanctum fights it (its BehaviorDb.CrawlingDepths.cs, AGPL-3.0,
    // as this repository), over our health and loot. The Son of Arachna sleeps in her web until
    // someone comes near, then fights in four rounds, each opening with her shielded while one of
    // her giant egg sacs may be broken (CrawlingFights.cs: ArachnaSacs), her web's spokes firing as
    // the round says; her sacs' kin bring her buffs while they live. The eggs on the way hatch by
    // colour; the world places them all (CrawlingDepthsWorld).
    partial class BehaviorDb
    {
        // a ring of twelve of projectile `id`, every `everyMs`, the first `firstMs` in
        private static Volleys ArachnaRing(int id, int everyMs, int firstMs) =>
            new Volleys(new[] { new Volley(0, id, 12, 30, 270) }, firstMs: firstMs, loopMs: everyMs);

        // `count` at the nearest player, `gap` apart
        private static Volleys ArachnaAimed(int id, int count, double gap, int everyMs, int firstMs) =>
            new Volleys(new[] { new Volley(0, id, count, gap, null) }, firstMs: firstMs, loopMs: everyMs);

        private static IStateChildren ArachnaStill() =>
            new Prioritize(new StayCloseToSpawn(EsWalk(0.3), 3), new Wander(EsWalk(0.15)));

        private static IStateChildren ArachnaRoams() =>
            new Prioritize(new StayCloseToSpawn(EsWalk(0.95), 11), new Follow(EsWalk(0.95), 14, 3), new Wander(EsWalk(0.5)));

        private static IStateChildren[] ArachnaSetA() => new IStateChildren[]
        {
            ArachnaRing(6, 2000, 0),
            ArachnaAimed(7, 1, 0, 1600, 1000),
            ArachnaAimed(8, 1, 0, 3000, 2600),
            new ArachnaScatter(3, 5, 9, true, 2800, 2600),
            ArachnaRing(9, 3000, 2600)
        };

        private static IStateChildren[] With(IStateChildren[] set, params IStateChildren[] more) => more.Concat(set).ToArray();

        // runs leaving stars, then spits where she stopped, over and over
        private static State ArachnaStars(string prefix) =>
            new State(prefix + "Stars",
                new State(prefix + "Wait", new TimedTransition(600, prefix + "Run")),
                new State(prefix + "Run", new ArachnaStarRun(), new TimedTransition(3200, prefix + "Spit")),
                new State(prefix + "Spit",
                    ArachnaRoams(),
                    ArachnaAimed(1, 1, 0, 1600, 200),
                    ArachnaAimed(1, 2, 45, 1600, 1000),
                    new Volleys(new[] { new Volley(0, 2, 1, 0, null), new Volley(200, 2, 1, 0, null), new Volley(200, 2, 1, 0, null) },
                        firstMs: 400, loop: false),
                    ArachnaRing(4, 1000, 1000),
                    new TimedTransition(4400, prefix + "Run")
                    )
                );

        // three rings, then eight turning triples each with a ring
        private static Volleys ArachnaSpin()
        {
            var v = new System.Collections.Generic.List<Volley>
            {
                new Volley(0, 6, 12, 30, 270), new Volley(1000, 6, 12, 30, 270), new Volley(1000, 6, 12, 30, 270)
            };
            for (var i = 0; i < 8; i++)
            {
                v.Add(new Volley(i == 0 ? 1000 : 400, 7, 3, 120, 310 - 20 * i));
                v.Add(new Volley(0, 4, 12, 30, 270));
            }
            return new Volleys(v.ToArray(), firstMs: 600, loopMs: 2800);
        }

        // a giant egg sac: its summoner stays where it stood, and `count` of `spider` come out
        private static State ArachnaSac(string summoner, string spider, int count) =>
            new State(
                new TransformOnDeath(summoner),
                new TransformOnDeath(spider, count, count)
                );

        private static ItemLoot[] CrawlingSpiderLoot() => new[]
        {
            new ItemLoot("Healing Ichor", 0.2),
            new ItemLoot("Health Potion", 0.3)
        };

        private static Threshold ArachnaSacLoot() =>
            new Threshold(0.15,
                new ItemLoot("Doku No Ken", 0.0005),
                new TierLoot(11, ItemType.Weapon, 0.1),
                new TierLoot(12, ItemType.Armor, 0.1)
                );

        private _ CrawlingDepths = () => Behav()
            .Init("Son of Arachna",
                new State(
                    new ScaleHP2(30),
                    new ArachnaDeath(),
                    new State("Sleep",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12.4, "Wake")
                        ),
                    new State("Wake",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ArachnaSpokes(1400),
                        new TimedTransition(2800, "Eggs1")
                        ),
                    new State("Fight",
                        new ArachnaBuffs(),
                        new State("Eggs1", With(ArachnaSetA(),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(1),
                            ArachnaStill(), new ArachnaSacGone("Boss1"))),
                        new State("Boss1", With(ArachnaSetA(),
                            new ArachnaSacs(false), ArachnaStill(), new HpLessTransition(0.75, "Eggs2"))),
                        new State("Eggs2",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(2), ArachnaRoams(),
                            new ArachnaJoin("Crawling Goliath Spider", 4800, 26.6, 45.6),
                            ArachnaRing(6, 2000, 1600),
                            new ArachnaScatter(7, 2, 180, false, 1600, 600),
                            ArachnaAimed(8, 1, 0, 3000, 2400),
                            new ArachnaScatter(3, 5, 9, false, 1600, 2400),
                            new Volleys(new[]
                            {
                                new Volley(0, 9, 12, 30, 270), new Volley(600, 9, 12, 30, 270), new Volley(600, 9, 12, 30, 270),
                                new Volley(600, 9, 12, 30, 270)
                            }, firstMs: 6400, loopMs: 6400),
                            new ArachnaSacGone("Boss2")
                            ),
                        new State("Boss2",
                            new ArachnaSacs(false), ArachnaRoams(),
                            ArachnaRing(0, 2000, 800),
                            new ArachnaScatter(1, 2, 180, false, 1600, 800),
                            ArachnaAimed(2, 1, 0, 3000, 2400),
                            new Volleys(new[] { new Volley(0, 4, 12, 30, 270) }, firstMs: 200, loop: false),
                            new HpLessTransition(0.5, "Eggs3")
                            ),
                        new State("Eggs3",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(3),
                            new ArachnaSacGone("Boss3"),
                            ArachnaStars("E3")
                            ),
                        new State("Boss3",
                            new ArachnaSacs(false),
                            new ArachnaJoin("Crawling Stalker Spider", 3400, 17.3, 64.8),
                            new HpLessTransition(0.25, "Eggs4"),
                            ArachnaStars("B3")
                            ),
                        new State("Eggs4",
                            new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(4), ArachnaRoams(),
                            new ArachnaJoin("Crawling Creeper Spider", 4800, 20.9, 62.0),
                            ArachnaSpin(),
                            new ArachnaSacGone("Boss4")
                            ),
                        new State("Boss4",
                            new ArachnaSacs(false), new ArachnaMode(5), ArachnaRoams(),
                            ArachnaRing(0, 2800, 800),
                            ArachnaAimed(1, 1, 0, 2200, 2000)
                            )
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("The Crawling Depths Key", 0.008),
                    new ItemLoot("Potion of Wisdom", 0.8),
                    new ItemLoot("Potion of Dexterity", 0.8),
                    new ItemLoot("Potion of Mana", 1)
                    ),
                new Threshold(0.03,
                    new ItemLoot("Doku No Ken", 0.003)
                    ),
                new Threshold(0.005,
                    LootTemplates.StrongerDrop()
                    )
            )
            .Init("Yellow Son of Arachna Giant Egg Sac", ArachnaSac("Yellow Egg Summoner", "Crawling Green Spider", 2), ArachnaSacLoot())
            .Init("Red Son of Arachna Giant Egg Sac", ArachnaSac("Red Egg Summoner", "Crawling Red Spotted Spider", 2), ArachnaSacLoot())
            .Init("Silver Son of Arachna Giant Egg Sac", ArachnaSac("Silver Egg Summoner", "Crawling Grey Spider", 3), ArachnaSacLoot())
            .Init("Blue Son of Arachna Giant Egg Sac", ArachnaSac("Blue Egg Summoner", "Crawling Spider Hatchling", 5), ArachnaSacLoot())
            .Init("Silver Egg Summoner", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible)))
            .Init("Yellow Egg Summoner", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible)))
            .Init("Red Egg Summoner", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible)))
            .Init("Blue Egg Summoner", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invincible)))
            .Init("Epic Arachna Web Spoke 1", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 2", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 3", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 4", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 5", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 6", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 7", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 8", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 9", new State(new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable), new ArachnaSpoke()))
            .Init("Crawling Depths Egg Sac", new State(new CrawlingEggBreak()))
            .Init("Crawling Spider Hatchling",
                new State(
                    new Prioritize(new Follow(EsWalk(0.37), 10, 4), new Wander(EsWalk(0.2))),
                    new Shoot(9, 1, 0, 0, coolDown: 600)
                    )
            )
            .Init("Crawling Green Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.59), 10, 4), new Wander(EsWalk(0.3))),
                    new Shoot(9, 3, 9, 0, coolDown: 600)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Grey Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.62), 10, 2), new Wander(EsWalk(0.3))),
                    new Shoot(6, 2, 10, 0, coolDown: 600)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Grey Spotted Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.41), 10, 4), new Wander(EsWalk(0.3))),
                    new Shoot(10, 5, 72, 0, coolDown: 2400)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Red Spotted Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.37), 11, 5), new Wander(EsWalk(0.3))),
                    new ArachnaScatter(2, 6, 60, false, 1800, 0),
                    new ArachnaScatter(0, 6, 60, false, 1800, 600),
                    new ArachnaScatter(1, 6, 60, false, 1800, 1200)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Hunter Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.6), 10, 2), new Wander(EsWalk(0.3))),
                    new Shoot(5, 5, 30, 0, coolDown: 600)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Weaver Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.32), 11, 4), new Wander(EsWalk(0.2))),
                    new Shoot(11, 4, 9, 0, coolDown: 600),
                    new Shoot(11, 1, 0, 1, coolDown: 800, coolDownOffset: 300)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Creeper Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.32), 10, 3), new Wander(EsWalk(0.2))),
                    new Shoot(7, 1, 0, 0, coolDown: 800),
                    new Shoot(7, 1, 0, 1, coolDown: 800),
                    new Shoot(7, 1, 0, 2, coolDown: 800)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Goliath Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(2.0), 14, 1), new Wander(EsWalk(0.3))),
                    new Shoot(3, 2, 60, 0, coolDown: 1200),
                    new Shoot(3, 2, 30, 1, coolDown: 1200),
                    new Shoot(3, 1, 0, 2, coolDown: 1200)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Stalker Spider",
                new State(
                    new Prioritize(new Follow(EsWalk(0.26), 12, 2), new Wander(EsWalk(0.2))),
                    new StalkerTrail(),
                    new Shoot(7, 2, 9, 0, coolDown: 1000),
                    new Shoot(7, 2, 60, 1, coolDown: 800, coolDownOffset: 400)
                    ),
                CrawlingSpiderLoot()
            )
            .Init("Crawling Skitter Spider", new State(new Wander(EsWalk(0.3))));
    }
}
