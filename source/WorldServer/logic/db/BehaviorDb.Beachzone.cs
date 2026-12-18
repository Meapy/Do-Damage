using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // The Beachzone's party, ours on Exalted Sanctum's island: three hosts, each with a game, then
        // the Masked Party God. The world (core/worlds/impl/BeachzoneWorld.cs) places them, lights the
        // torches and runs the dance floor; BeachzoneFights.cs and PartyGodFights.cs hold the
        // behaviours they need.
        private _ Beachzone = () => BeachzoneBehaviours(Behav(), false);
        private _ ElderBeachzone = () => BeachzoneBehaviours(Behav(), true);

        // the regular and the Elder version (BehaviorDb.Elder.cs)
        private static Ctor BeachzoneBehaviours(Ctor db, bool elder)
        {
            string N(string id) => ElderOr(id, elder);
            string E(string id) => ElderDefines(id, elder);
            int Cd(int ms) => ElderCooldown(ms, elder);
            MobDrops Elder(string id) => ElderDrops(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            string crab = N("Party Crab"), ball = N("Giant Beach Ball"), tourist = N("Sunburnt Tourist"), monkey = N("Coconut Monkey"),
                tiki = N("Flaming Tiki"), surfer = N("Surfing Shark"), dancer = N("Conga Dancer"), bouncer = N("Party Beach Ball");
            const int sets = 5, rides = 3;
            int setMs = Cd(3200);

            return db

            // ---- the volleyball: shots pass the crabs by, until the ball bowls them over --------------
            .Init(E("Captain Pinch"),
                new State(
                    new PartyOver(),
                    new ScaleHP2(20),
                    new State("Wait",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt(0.5, new Cooldown(9000, 3000), "Anyone for a game?", "The crew's bored. Bored crabs pinch!"),
                        new PlayerWithinTransition(8, "Whistle")
                        ),
                    new State("Whistle",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt("Game on! Your shots just slide off our shells... so shoot the BALL at us, if you can aim!"),
                        new InviteGuests(3.5, 9, 0, new Guests(crab, 4, 1, 9)) { OnCourt = true },
                        new InviteGuests(1.5, 3, 0, new Guests(ball, 1)),
                        new TimedTransition(1400, "Match")
                        ),
                    new State("Match",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Scuttle(2.2, 7),
                        new Shoot(13, 3, 14, 0, coolDown: Cd(2600), coolDownOffset: 1800),
                        new GuestsGone(1200, "Sudden Death", crab)
                        ),
                    new State("Sudden Death",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt("You rolled my whole crew! Fine. Sudden death: you, me and that ball!"),
                        new Flash(0x3A8CF0, 0.3, 6),
                        new TimedTransition(2000, "Play")
                        ),
                    new State("Play",
                        // (the ball looks for these two by name: RollBall)
                        new State("Up",
                            new SetAltTexture(0),
                            new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                            new Scuttle(4.2, 8),
                            new Shoot(14, 5, 13, 0, coolDown: Cd(1700), coolDownOffset: 600),
                            new Shoot(14, 10, 36, 1, fixedAngle: 0, rotateAngle: 18, coolDown: Cd(2600), coolDownOffset: 1500),
                            new Taunt(0.6, new Cooldown(9000, 0), "Can't hurt the shell!", "My serve!", "Is that all the spin you've got?")
                            ),
                        new State("Flipped",
                            new SetAltTexture(1),
                            new Taunt(0.7, "Whoa, whoa! Not the belly!", "Time out! TIME OUT!", "Somebody flip me!"),
                            new TimedTransition(5000, "Up")
                            )
                        )
                    ),
                // its own drink, now and then a potion
                new Threshold(0.01,
                    new ItemLoot("Pink Passion Breeze", 0.35),
                    new ItemLoot("Potion of Speed", 0.12),
                    new ItemLoot("Potion of Dexterity", 0.12)))
            .Init(E("Party Crab"),
                new State(
                    new State("Up",
                        new SetAltTexture(0),
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Scuttle(2.8, 5),
                        new Shoot(9, 2, 18, 0, coolDown: Cd(1900), coolDownOffset: 900)
                        ),
                    new State("Flipped",
                        new SetAltTexture(1),
                        new TimedTransition(4500, "Up")
                        )
                    ))
            .Init(E("Giant Beach Ball"),
                new State(
                    new RollBall()
                    ))

            // ---- last call at the tiki bar: three rounds of guests, then the barkeep ------------------
            .Init(E("Tiki Barkeep"),
                new State(
                    new PartyOver(),
                    new ScaleHP2(20),
                    new State("Wait",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt(0.5, new Cooldown(9000, 3000), "Cold drinks! Hot tempers!", "Happy hour! Nobody's happy!"),
                        new PlayerWithinTransition(9, "Open")
                        ),
                    new State("Bar",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new State("Open",
                            new Taunt("Welcome to the Tiki Bar! Careful, the regulars get rowdy..."),
                            new TimedTransition(1800, "Round 1")
                            ),
                        new State("Round 1",
                            new InviteGuests(3, 8, -6, new Guests(tourist, 4, 1, 9), new Guests(monkey, 2, 0.5, 5)),
                            new Grenade(2, 70, 14, coolDown: Cd(4500), coolDownOffset: 3000, color: 0xFFFF5FB0),
                            new GuestsGone(2500, "Toast 1", tourist, monkey)
                            ),
                        new State("Toast 1",
                            new Taunt("A round on the house! Drink up, you'll need it."),
                            new RoundOnTheHouse(2500, 9000),
                            new TimedTransition(2500, "Round 2")
                            ),
                        new State("Round 2",
                            new InviteGuests(3, 8, -6, new Guests(tiki, 2, 0.34, 4), new Guests(monkey, 4, 1, 9)),
                            new Grenade(2, 70, 14, coolDown: Cd(4000), coolDownOffset: 3000, color: 0xFF62D8E8, effect: ConditionEffectIndex.Slowed, effectDuration: 1500),
                            new GuestsGone(2500, "Toast 2", tiki, monkey)
                            ),
                        new State("Toast 2",
                            new Taunt("Still standing? Next one's on me too!"),
                            new RoundOnTheHouse(2500, 9000),
                            new TimedTransition(2500, "Round 3")
                            ),
                        new State("Round 3",
                            new InviteGuests(3, 8, -6, new Guests(tiki, 2, 0.34, 4), new Guests(tourist, 5, 1, 10), new Guests(monkey, 2, 0.5, 6)),
                            new Grenade(2, 70, 14, coolDown: Cd(3500), coolDownOffset: 3000, color: 0xFF4ED04A),
                            new GuestsGone(2500, "Last Call", tiki, tourist, monkey)
                            ),
                        new State("Last Call",
                            new Taunt("You've scared off my regulars. LAST CALL!"),
                            new Flash(0xFF8A3A, 0.3, 6),
                            new TimedTransition(1600, "Over the Bar")
                            ),
                        new State("Over the Bar",
                            new HopTo(0, -7),
                            new TimedTransition(900, "Shake")
                            )
                        ),
                    // ice at whoever's nearest and drinks at their feet, then every bottle at once
                    new State("Shake",
                        new StayCloseToSpawn(0.7, 5),
                        new Wander(0.5),
                        new Shoot(13, 5, 11, 0, predictive: 0.3, coolDown: Cd(1500), coolDownOffset: 500),
                        new Grenade(2.4, 85, 13, coolDown: Cd(2300), color: 0xFFFF5FB0, coolDownOffset: 700),
                        new Grenade(2.4, 60, 13, coolDown: Cd(3700), color: 0xFF62D8E8, effect: ConditionEffectIndex.Slowed, effectDuration: 2500, coolDownOffset: 1900),
                        new Taunt(0.5, "Shaken!", "On the rocks!", "This one's got a kick!"),
                        new TimedTransition(8000, "Pour")
                        ),
                    new State("Pour",
                        new ReturnToSpawn(1.2),
                        new Taunt(0.5, "Stirred!", "Bottoms up!", "Everything behind the bar!"),
                        new Shoot(16, 2, 180, 1, fixedAngle: 0, rotateAngle: 14, coolDown: Cd(400), coolDownOffset: 900),
                        new Shoot(16, 2, 180, 2, fixedAngle: 45, rotateAngle: 14, coolDown: Cd(400), coolDownOffset: 900),
                        new Shoot(16, 2, 180, 3, fixedAngle: 90, rotateAngle: 14, coolDown: Cd(400), coolDownOffset: 900),
                        new Shoot(16, 2, 180, 4, fixedAngle: 135, rotateAngle: 14, coolDown: Cd(400), coolDownOffset: 900),
                        new TimedTransition(6000, "Shake")
                        )
                    ),
                // its own drink, now and then a potion
                new Threshold(0.01,
                    new ItemLoot("Lime Jungle Bay", 0.35),
                    new ItemLoot("Potion of Speed", 0.12),
                    new ItemLoot("Potion of Dexterity", 0.12)))
            .Init(E("Sunburnt Tourist"),
                new State(
                    new Follow(0.75, 14, 3),
                    new Wander(0.4),
                    new Shoot(7, 3, 16, 0, coolDown: Cd(1500), coolDownOffset: 700),
                    new Taunt(0.15, new Cooldown(7000, 4000), "Do I look red to you?", "Where's my towel?", "SPF 5000!") { Chat = false }
                    ))
            .Init(E("Coconut Monkey"),
                new State(
                    new StayCloseToSpawn(1, 6),
                    new StayBack(0.6, 5),
                    new Wander(0.6),
                    new Grenade(1.8, 70, 10, coolDown: Cd(2600), color: 0xFF8A5632, coolDownOffset: 1200),
                    new Shoot(9, 1, projectileIndex: 0, predictive: 0.6, coolDown: Cd(2100), coolDownOffset: 400)
                    ))
            .Init(E("Flaming Tiki"),
                new State(
                    new Shoot(15, 4, 90, 0, fixedAngle: 0, rotateAngle: 11, coolDown: Cd(700), coolDownOffset: 900)
                    ))

            // ---- surf's up: walls of water with a way or two through, then who rides them -------------
            .Init(E("The Big Kahuna"),
                new State(
                    new PartyOver(),
                    new ScaleHP2(20),
                    new State("Wait",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt(0.5, new Cooldown(9000, 3000), "Waiting for the big one, bro.", "The sea's holding its breath..."),
                        new PlayerWithinTransition(11, "Surfs Up")
                        ),
                    new State("Surfs Up",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt("SURF'S UP! Find the gap in the wave or get wiped out!"),
                        new SurfSets(sets, setMs, 1, 2, surfer, 2),
                        new GuestsGone(SurfSets.LengthMs(sets, setMs), "My Wave", surfer)
                        ),
                    new State("My Wave",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new Taunt("Not bad for a landlubber. This next wave's MINE!"),
                        new Flash(0x62D8E8, 0.3, 6),
                        new TimedTransition(1800, "Ride")
                        ),
                    new State("Ride",
                        new RideTheWave(rides, 110, 2),
                        new TimedTransition(RideTheWave.LengthMs(rides), "Wiped Out")
                        ),
                    new State("Wiped Out",
                        new Taunt(0.6, "Whoa... head rush.", "Just catching my breath, bro.", "Totally meant to do that."),
                        new Shoot(13, 7, 10, 0, coolDown: Cd(1600), coolDownOffset: 1200),
                        new Shoot(13, 3, 8, 0, predictive: 0.8, coolDown: Cd(1600), coolDownOffset: 2000),
                        new TimedTransition(5500, "Swell")
                        ),
                    new State("Swell",
                        new ReturnToSpawn(1.6),
                        new Taunt(0.6, "Here comes a set!", "Feel that swell!"),
                        new SurfSets(2, Cd(2000), 1),
                        new Shoot(15, 5, 12, 0, coolDown: Cd(1900), coolDownOffset: 1500),
                        new TimedTransition(8000, "Ride")
                        )
                    ),
                // its own drink, now and then a potion
                new Threshold(0.01,
                    new ItemLoot("Blue Paradise", 0.35),
                    new ItemLoot("Potion of Speed", 0.12),
                    new ItemLoot("Potion of Dexterity", 0.12)))
            .Init(E("Surfing Shark"),
                new State(
                    new State("In",
                        new MoveLine(0.9, 180),
                        new TimedTransition(1500, "Hunt")
                        ),
                    new State("Hunt",
                        new Follow(0.95, 16, 1.5),
                        new Wander(0.5),
                        new Shoot(6, 2, 14, 0, coolDown: Cd(1100))
                        )
                    ))

            // ---- the Masked Party God ------------------------------------------------------------------
            .Init(E("Masked Party God"),
                new State(
                    // the regular dungeon leads to its Elder version half the time
                    new DropPortalOnDeath("Elder Beach Portal", elder ? 0 : 0.5, xAdjustment: 3),
                    new DropPortalOnDeath("Realm Portal", 1.0),
                    new PartyOver(),
                    new ScaleHP2(20),
                    new State("Dancing",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new SetAltTexture(0, 3, 300, true),
                        new StayCloseToSpawn(0.4, 4),
                        new Wander(0.4),
                        new Taunt(0.7, new Cooldown(8000, 3000), "Oh no, Mixcoatl is my brother, I prefer partying to fighting.", "Let's have a fun time in the sunshine!",
                            "Chillin' is the name of the game!", "How do you like my shades?", "Light the torches! A party needs LIGHT!",
                            "What a beautiful day!", "Three games, three torches. House rules!"),
                        new TorchesLit("Lights")
                        ),
                    new State("Lights",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new ReturnToSpawn(1),
                        new SetAltTexture(0, 3, 150, true),
                        new LightTheLast(),
                        new Taunt("All the torches are lit? Then NOW it's a party! EVERYBODY BOOGIE!"),
                        new Flash(0xFFE45A, 0.3, 8),
                        new TimedTransition(3000, "Warm Up")
                        ),
                    // confetti all round, beach balls and drinks at whoever's dancing
                    new State("Warm Up",
                        new KeepHealth(0.75),
                        new SetAltTexture(1),
                        new StayCloseToSpawn(0.9, 6),
                        new Wander(0.7),
                        new Shoot(18, 3, 120, 0, fixedAngle: 0, rotateAngle: 13, coolDown: Cd(1300)),
                        new Shoot(18, 3, 120, 1, fixedAngle: 30, rotateAngle: 13, coolDown: Cd(1300)),
                        new Shoot(18, 3, 120, 2, fixedAngle: 60, rotateAngle: 13, coolDown: Cd(1300)),
                        new Shoot(18, 3, 120, 3, fixedAngle: 90, rotateAngle: 13, coolDown: Cd(1300)),
                        new Shoot(14, 3, 22, 4, coolDown: Cd(2400), coolDownOffset: 900),
                        new Grenade(2.4, 85, 13, coolDown: Cd(3100), color: 0xFFFF5FB0, coolDownOffset: 1600),
                        new Taunt(0.5, new Cooldown(9000, 2000), "How's my dancing?", "Whoa there!", "Oh SNAP!", "Ho!"),
                        new HpLessTransition(0.75, "Floor 1")
                        ),
                    new State("Floor 1",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(0, 3, 300, true),
                        new Taunt("Let's see your moves! When I call a colour, get ON it!"),
                        new DanceFloor(4, 3600, 300, 2700, 130, 1400),
                        new TimedTransition(21500, "Conga")
                        ),
                    // the line behind him, till they're all worn out; then he gets his breath back
                    new State("Conga Time",
                        new KeepHealth(0.5),
                        new HpLessTransition(0.5, "Floor 2"),
                        new State("Conga",
                            new SetAltTexture(2),
                            new Taunt("CONGA LINE! Everybody grab a hip! Cha-cha-cha... KICK!"),
                            new LeadTheConga(dancer, 6),
                            new Shoot(15, 3, 18, 4, coolDown: Cd(3000), coolDownOffset: 2500),
                            new GuestsGone(2500, "Dizzy", dancer)
                            ),
                        new State("Dizzy",
                            new SetAltTexture(0),
                            new Taunt("Whoa... the beach is spinning!"),
                            new ReturnToSpawn(0.6),
                            new TimedTransition(5000, "Conga")
                            )
                        ),
                    new State("Floor 2",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(1.6),
                        new SetAltTexture(0, 3, 200, true),
                        new Taunt("Faster! And listen CLOSELY..."),
                        new DanceFloor(5, 3000, 200, 2300, 130, 900, true),
                        new Shoot(18, 8, 45, 1, fixedAngle: 0, rotateAngle: 22, coolDown: Cd(2800), coolDownOffset: 3000),
                        new TimedTransition(25500, "Balls")
                        ),
                    new State("Balls",
                        new KeepHealth(0.25),
                        new SetAltTexture(3),
                        new StayCloseToSpawn(0.9, 5),
                        new Wander(0.7),
                        new Taunt("BEACH BALLS! Pop 'em or dodge 'em!"),
                        new ThrowPartyBalls(bouncer, 3, 5000),
                        new Shoot(15, 5, 14, 5, coolDown: Cd(1700), coolDownOffset: 1200),
                        new Grenade(2.4, 85, 13, coolDown: Cd(2600), color: 0xFF4ED04A, coolDownOffset: 900),
                        new Grenade(2.4, 60, 13, coolDown: Cd(4100), color: 0xFF62D8E8, effect: ConditionEffectIndex.Slowed, effectDuration: 2500, coolDownOffset: 2300),
                        new HpLessTransition(0.25, "Last Dance")
                        ),
                    // what's left of him within the song, or he's back for an encore (LastSong)
                    new State("Last Dance",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(2),
                        new SetAltTexture(0, 3, 100, true),
                        new Taunt("LAST SONG! Finish me before the music stops, or we go again!"),
                        new Flash(0xFF5FB0, 0.2, 10),
                        new TimedTransition(2400, "Last Song")
                        ),
                    new State("Last Song",
                        new SetAltTexture(0, 3, 150, true),
                        new LastSong(0.25, 25000, 10000),
                        new Shoot(20, 2, 180, 0, fixedAngle: 0, rotateAngle: 12, coolDown: Cd(500)),
                        new Shoot(20, 2, 180, 3, fixedAngle: 90, rotateAngle: 12, coolDown: Cd(500)),
                        new Shoot(20, 2, 180, 1, fixedAngle: 45, rotateAngle: -9, coolDown: Cd(800)),
                        new Shoot(20, 2, 180, 2, fixedAngle: 135, rotateAngle: -9, coolDown: Cd(800)),
                        new DanceFloor(0, 3000, 0, 3000, 110, 3200)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Aceaku's Pet Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Beach Ball Generator", elder ? 0.03 : 0.015),
                    new ItemLoot("Beach Party Necromancer Skin", elder ? 0.02 : 0.01),
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Dexterity", 1),
                    new ItemLoot("Bahama Sunrise", 0.5),
                    new ItemLoot("Blue Paradise", 0.25),
                    new ItemLoot("Pink Passion Breeze", 0.25),
                    new ItemLoot("Lime Jungle Bay", 0.25)
                    ), Elder("Masked Party God"),
                // the Elder dungeon's Potion of Max
                ElderLoot(0.01,
                    new ItemLoot("Potion of Max Speed", 0.025),
                    new ItemLoot("Elder Beach Key", 0.01)))
            .Init(E("Conga Dancer"),
                new State(
                    // where it goes and when it kicks is the line's (LeadTheConga)
                    new Taunt(0.1, new Cooldown(6000, 4000), "Cha-cha-cha!", "KICK!", "Keep up!") { Chat = false }
                    ))
            .Init(E("Party Beach Ball"),
                new State(
                    new BounceAbout(6.5, 8.5, 95, 5)
                    ));
        }
    }
}
