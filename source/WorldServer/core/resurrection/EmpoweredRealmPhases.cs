using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.resurrection
{
    /// <summary>
    /// The signature phase each realm event's heart plays when its event comes Empowered
    /// (RealmManager.Empowered.cs), below half its event's health, besides the phases every
    /// Empowered boss has (<see cref="EmpoweredPhases"/>). Each is built on how its event already
    /// fights, and each can be read and escaped: a gap, a step out and back in, a line to cross.
    /// Their shots are the heart's two signature shots (Arena.Sig0 and Sig1, its own look) and the
    /// souls' (tools/realm_empowered.py gives every heart both).
    /// </summary>
    public static class EmpoweredRealmPhases
    {
        /// <summary>The events' hearts, the monsters each realm event is counted by.</summary>
        public static readonly string[] Hearts =
        {
            "Cube God", "Pentaract", "Lord of the Lost Lands", "Ghost Ship", "Grand Sphinx", "Hermit God",
            "Skull Shrine", "Garnet Statue", "Dragon Head", "shtrs Defense System", "EH Event Hive",
            "Gilded Thief", "Starborn Colossus", "Blight Mother", "Rime Herald",
            "Plague Doctor", "Possessed Pumpkin", "Ancient Kaiju",
        };

        /// <summary>Below this share of its event's health the signature phase opens.</summary>
        public const double Below = 0.5;

        public static IEnumerable<SoulPhase> For(string heart) => heart switch
        {
            "Cube God" => new[] { Hypercube() },
            "Pentaract" => new[] { Pentagram() },
            "Lord of the Lost Lands" => new[] { CrystalPrison() },
            "Ghost Ship" => new[] { Broadside() },
            "Grand Sphinx" => new[] { RiddleOfFire() },
            "Hermit God" => new[] { Riptide() },
            "Skull Shrine" => new[] { Bonefire() },
            "Garnet Statue" => new[] { TwinJudgement() },
            "Dragon Head" => new[] { DragonsWrath() },
            "shtrs Defense System" => new[] { Lockdown() },
            "EH Event Hive" => new[] { SwarmCall() },
            "Gilded Thief" => new[] { SmashAndGrab() },
            "Starborn Colossus" => new[] { MeteorShower() },
            "Blight Mother" => new[] { BlightBloom() },
            "Rime Herald" => new[] { Whiteout() },
            "Plague Doctor" => new[] { Quarantine() },
            "Possessed Pumpkin" => new[] { TrickOrTreat() },
            "Ancient Kaiju" => new[] { Meltdown() },
            _ => Array.Empty<SoulPhase>(),
        };

        private const uint CubeBlue = 0xFF4F7BFF, Silver = 0xFFE0E6FF, Crystal = 0xFF7FE8FF, GhostTeal = 0xFF5FFFD0,
            SandGold = 0xFFFFC04F, SeaBlue = 0xFF3FA9FF, BonePurple = 0xFFB04FFF, Garnet = 0xFFFF6B4F, Jade = 0xFF4FFF8B,
            DragonFire = 0xFFFF7A2F, AlarmRed = 0xFFFF3F3F, Honey = 0xFFFFD23F, Gold = 0xFFFFD700, StarLight = 0xFFB8C8FF,
            Blight = 0xFF8BE04F, Rime = 0xFFBFEFFF,
            Cure = 0xFF9BE04F, Lantern = 0xFFFF9828, Treat = 0xFF50FF70, Atomic = 0xFF5AC8FF;

        // every player stands in a cube of nine cells: the eight round them burst first, then the
        // middle one, so step out and back in
        private static SoulPhase Hypercube() => new SoulPhase
        {
            Name = "Hypercube", Below = Below, Color = CubeBlue,
            Line = "Your little world folds into MINE!",
            Every = 10500, Busy = 3000,
            Run = a =>
            {
                const double cell = 2.3;
                a.Gather(CubeBlue, 4);
                foreach (var p in a.Targets())
                {
                    var c = Arena.P(p);
                    for (var gx = -1; gx <= 1; gx++)
                        for (var gy = -1; gy <= 1; gy++)
                        {
                            var at = new Position(c.X + (float)(gx * cell), c.Y + (float)(gy * cell));
                            if (gx == 0 && gy == 0)
                                a.Blast(at, cell * 0.62, 2500, 1.4, CubeBlue);
                            else if (a.Walkable(at))
                                a.Blast(at, cell * 0.62, 1400, 1.2, CubeBlue);
                        }
                }
                var turn = a.RandomAngle();
                a.Later(1400, () => a.Ring(Arena.Sig0, 8, turn));
                a.Later(2500, () => a.Ring(Arena.Sig1, 8, turn + Math.PI / 8));
            },
        };

        // a pentagram drawn between its five towers' places, line by line, then each point bursts
        private static SoulPhase Pentagram() => new SoulPhase
        {
            Name = "Pentagram", Below = Below, Color = Silver,
            Line = "Five points. Five seals. No way out.",
            Every = 11500, Busy = 3800,
            Run = a =>
            {
                const double radius = 11;
                var start = a.RandomAngle();
                var points = Enumerable.Range(0, 5).Select(k => a.At(start + k * Math.PI * 2 / 5, radius)).ToArray();
                foreach (var pt in points)
                    a.Lightning(pt, Silver);
                for (var k = 0; k < 5; k++)
                {
                    var (from, to) = (points[k], points[(k + 2) % 5]);
                    for (var t = 1; t < 6; t++)
                    {
                        var at = new Position(from.X + (to.X - from.X) * t / 6f, from.Y + (to.Y - from.Y) * t / 6f);
                        a.Blast(at, 1.15, 1200 + k * 300, 1.3, Silver);
                    }
                }
                a.Later(2700, () =>
                {
                    foreach (var pt in points)
                        a.RingFrom(pt, Arena.Sig1, 6, start);
                    a.Wave(radius, Silver);
                });
            },
        };

        // crystals grow in a ring round every player, one gap in it, and the heart of the ring shatters
        private static SoulPhase CrystalPrison() => new SoulPhase
        {
            Name = "Crystal Prison", Below = Below, Color = Crystal,
            Line = "Stay a while. Stay FOREVER.",
            Every = 10500, Busy = 3200,
            Run = a =>
            {
                foreach (var p in a.Targets())
                {
                    var c = Arena.P(p);
                    var off = a.RandomAngle();
                    var gap = a.Rng.Next(8);
                    for (var j = 0; j < 8; j++)
                        if (j != gap)
                            a.Blast(Arena.At(c, off + j * Math.PI / 4, 3.2), 1.05, 1300, 1.1, Crystal, ConditionEffectIndex.Slowed, 1200);
                    a.Blast(c, 2.5, 2300, 1.5, Crystal);
                }
                a.Later(2300, () =>
                {
                    var near = a.Nearest();
                    if (near != null)
                        a.Shoot(Arena.Sig0, a.AngleTo(Arena.P(near)), 5, Arena.Deg(12));
                });
            },
        };

        // cannon walls from one side and then the other, a gap to slip through in each
        private static SoulPhase Broadside() => new SoulPhase
        {
            Name = "Broadside", Below = Below, Color = GhostTeal,
            Line = "ALL GUNS! FIRE AT WILL!",
            Every = 11000, Busy = 3600,
            Run = a =>
            {
                var aim = a.RandomAngle();
                a.Effect(EffectType.Earthquake, GhostTeal);
                a.Repeat(4, 850, i =>
                {
                    var dir = aim + (i % 2) * Math.PI;
                    a.Wall(a.At(dir + Math.PI, 9), dir, 15, 1.25, Arena.Sig0, a.Gap(15, 3));
                });
                a.Later(3500, () => a.Ring(Arena.Sig1, 6, aim + Math.PI / 6));
            },
        };

        // three rings of fire close round the Sphinx from the inside out, each with its own way through
        private static SoulPhase RiddleOfFire() => new SoulPhase
        {
            Name = "Riddle of Fire", Below = Below, Color = SandGold,
            Line = "Answer me this: where is the way out?",
            Every = 11000, Busy = 3600,
            Run = a =>
            {
                a.Gather(SandGold, 5);
                for (var k = 0; k < 3; k++)
                {
                    var r = 3 + 3 * k;
                    var n = 8 + 4 * k;
                    var off = a.RandomAngle();
                    var gap = a.Rng.Next(n);
                    for (var j = 0; j < n; j++)
                        if (j != gap && j != (gap + 1) % n)
                            a.Blast(a.At(off + j * Math.PI * 2 / n, r), 1.3, 1300 + 700 * k, 1.3, SandGold);
                }
                a.Later(3300, () => a.Ring(Arena.Sig1, 12, a.RandomAngle()));
            },
        };

        // the tide chases every player three times, ink bubbles spiralling out
        private static SoulPhase Riptide() => new SoulPhase
        {
            Name = "Riptide", Below = Below, Color = SeaBlue,
            Line = "The deep takes back what is its own!",
            Every = 10000, Busy = 3200,
            Run = a =>
            {
                var start = a.RandomAngle();
                a.Repeat(16, 170, i => a.Shoot(Arena.Sig0, start + Arena.Deg(13 * i), 3, Math.PI * 2 / 3));
                a.Repeat(3, 800, i =>
                {
                    foreach (var p in a.Targets())
                        a.Blast(Arena.P(p), 1.7, 1000, 1.2, SeaBlue, ConditionEffectIndex.Slowed, 1000);
                });
            },
        };

        // skulls rain on every player as they run, and the shrine's purple fire pulses out
        private static SoulPhase Bonefire() => new SoulPhase
        {
            Name = "Bonefire", Below = Below, Color = BonePurple,
            Line = "Burn, and join my collection!",
            Every = 10000, Busy = 3200,
            Run = a =>
            {
                a.Repeat(4, 600, i =>
                {
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        a.Throw(at, BonePurple);
                        a.Blast(at, 1.5, 1300, 1.2, BonePurple);
                    }
                    a.Ring(Arena.Sig0, 10, i * Math.PI / 10);
                });
            },
        };

        // garnet judgement on one half of the ground, then jade on the other: cross the line in time
        private static SoulPhase TwinJudgement() => new SoulPhase
        {
            Name = "Twin Judgement", Below = Below, Color = Garnet,
            Line = "Red and green. Choose your side, and choose it twice.",
            Every = 12000, Busy = 3800,
            Run = a =>
            {
                const double cell = 2.4;
                var split = a.RandomAngle();
                var (nx, ny) = (Math.Cos(split), Math.Sin(split));
                for (var gx = -4; gx <= 4; gx++)
                    for (var gy = -4; gy <= 4; gy++)
                    {
                        if (gx * gx + gy * gy > 17)
                            continue;
                        var (dx, dy) = (gx * cell, gy * cell);
                        var side = dx * nx + dy * ny;
                        if (Math.Abs(side) < cell * 0.4)
                            continue;
                        var at = new Position(a.Boss.X + (float)dx, a.Boss.Y + (float)dy);
                        if (!a.Walkable(at))
                            continue;
                        if (side > 0)
                            a.Blast(at, cell * 0.6, 1500, 1.3, Garnet);
                        else
                            a.Blast(at, cell * 0.6, 3000, 1.3, Jade);
                    }
                a.Later(1500, () => a.Ring(Arena.Sig0, 6, split));
                a.Later(3000, () => a.Ring(Arena.Sig1, 6, split + Math.PI / 6));
            },
        };

        // a sweep of dragonfire across half the ground and back, fire bursting under every player
        private static SoulPhase DragonsWrath() => new SoulPhase
        {
            Name = "Dragon's Wrath", Below = Below, Color = DragonFire,
            Line = "BURN! ALL OF IT, BURN!",
            Every = 10500, Busy = 3400,
            Run = a =>
            {
                var near = a.Nearest();
                var centre = near != null ? a.AngleTo(Arena.P(near)) : a.RandomAngle();
                var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                a.Repeat(20, 120, i =>
                {
                    var sweep = i < 10 ? i : 19 - i;
                    a.Shoot(Arena.Sig0, centre + dir * Arena.Deg(-81 + 18 * sweep), 2, Arena.Deg(9));
                });
                foreach (var p in a.Targets())
                    a.Blast(Arena.P(p), 1.8, 1500, 1.3, DragonFire);
                a.Later(2600, () => a.Ring(Arena.Sig1, 8, centre));
            },
        };

        // four beams turn round the system while it locks onto every player, twice
        private static SoulPhase Lockdown() => new SoulPhase
        {
            Name = "Lockdown", Below = Below, Color = AlarmRed,
            Line = "INTRUDERS. LOCKDOWN. ENGAGE.",
            Every = 11000, Busy = 3600,
            Run = a =>
            {
                var start = a.RandomAngle();
                var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                a.Repeat(20, 160, i => a.Shoot(Arena.Sig1, start + dir * Arena.Deg(6 * i), 4, Math.PI / 2));
                a.Repeat(2, 1500, i =>
                {
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        a.Lightning(at, AlarmRed);
                        a.Blast(at, 1.6, 1300, 1.3, AlarmRed, ConditionEffectIndex.Paralyzed, 600);
                    }
                }, 300);
            },
        };

        // the hive calls its swarm: honey-sticky cells spread round it in rings, a spiral of its shots
        private static SoulPhase SwarmCall() => new SoulPhase
        {
            Name = "Swarm Call", Below = Below, Color = Honey,
            Line = "BZZZZZZZZZ!",
            Every = 10500, Busy = 3200,
            Run = a =>
            {
                var start = a.RandomAngle();
                a.Repeat(15, 170, i => a.Shoot(Arena.Sig0, start + Arena.Deg(17 * i), 3, Math.PI * 2 / 3));
                for (var k = 0; k < 2; k++)
                {
                    var r = 4.5 + 3.5 * k;
                    var n = 6 + 6 * k;
                    var off = start + k * Math.PI / n;
                    for (var j = 0; j < n; j++)
                        if (j % 3 != 0)
                            a.Blast(a.At(off + j * Math.PI * 2 / n, r), 1.3, 1500 + 600 * k, 1.1, Honey, ConditionEffectIndex.Slowed, 2000);
                }
                a.Later(2200, () => a.Ring(Arena.Sig1, 12, start));
            },
        };

        // gold comes down on every player and bursts into coins, then blades for whoever's nearest
        private static SoulPhase SmashAndGrab() => new SoulPhase
        {
            Name = "Smash and Grab", Below = Below, Color = Gold,
            Line = "Everything you carry is MINE!",
            Every = 10000, Busy = 3200,
            Run = a =>
            {
                foreach (var p in a.Targets())
                {
                    var at = Arena.P(p);
                    a.Throw(at, Gold);
                    a.Blast(at, 2.0, 1500, 1.3, Gold, landed: () => a.RingFrom(at, Arena.Sig0, 8, a.RandomAngle()));
                }
                a.Repeat(3, 450, i =>
                {
                    var near = a.Nearest();
                    if (near != null)
                        a.Shoot(Arena.Sig1, a.AngleTo(Arena.P(near)), 3, Arena.Deg(15));
                }, 1700);
            },
        };

        // stars fall all round the Colossus and on every player, each bursting where it lands
        private static SoulPhase MeteorShower() => new SoulPhase
        {
            Name = "Meteor Shower", Below = Below, Color = StarLight,
            Line = "The sky falls at my word!",
            Every = 11000, Busy = 3600,
            Run = a =>
            {
                var spots = new List<Position>();
                foreach (var p in a.Targets())
                    spots.Add(Arena.P(p));
                for (var i = 0; i < 12; i++)
                    spots.Add(a.At(a.RandomAngle(), 3 + a.Rng.NextDouble() * 8));
                for (var i = 0; i < spots.Count; i++)
                {
                    var at = spots[i];
                    a.Later(i * 140, () =>
                    {
                        a.Lightning(at, StarLight);
                        a.Blast(at, 1.6, 1400, 1.3, StarLight, landed: () => a.RingFrom(at, Arena.Sig1, 5, a.RandomAngle()));
                    });
                }
            },
        };

        // spore pods swell round her and burst into rings of spores, sickening whoever's caught
        private static SoulPhase BlightBloom() => new SoulPhase
        {
            Name = "Blight Bloom", Below = Below, Color = Blight,
            Line = "Breathe deep, little ones. Breathe it ALL in.",
            Every = 11000, Busy = 3400,
            Run = a =>
            {
                var off = a.RandomAngle();
                a.Gather(Blight, 5);
                for (var j = 0; j < 6; j++)
                {
                    var at = a.At(off + j * Math.PI / 3, 5.5);
                    a.Blast(at, 2.0, 2000, 1.2, Blight, ConditionEffectIndex.Sick, 3000,
                        landed: () => a.RingFrom(at, Arena.Sig0, 6, a.RandomAngle()));
                }
                foreach (var p in a.Targets())
                    a.Blast(Arena.P(p), 1.4, 1200, 1.0, Blight, ConditionEffectIndex.Sick, 2000);
                a.Later(2400, () => a.Ring(Arena.Sig1, 10, off));
            },
        };

        // frost settles on every player, then lances fly in walls from two sides, a gap in each
        private static SoulPhase Whiteout() => new SoulPhase
        {
            Name = "Whiteout", Below = Below, Color = Rime,
            Line = "Let the cold keep you, as it keeps them.",
            Every = 11000, Busy = 3600,
            Run = a =>
            {
                foreach (var p in a.Targets())
                    a.Blast(Arena.P(p), 2.0, 1300, 1.1, Rime, ConditionEffectIndex.Slowed, 2000);
                var aim = a.RandomAngle();
                a.Repeat(2, 1000, i =>
                {
                    var dir = aim + i * Math.PI / 2;
                    a.Wall(a.At(dir + Math.PI, 9), dir, 15, 1.25, Arena.Sig0, a.Gap(15, 3));
                }, 1300);
                a.Later(3300, () => a.Ring(Arena.Sig1, 10, aim));
            },
        };

        // his ward closes in: three rings of spilt cure, each nearer, each with a doorway further
        // round than the last, then a ring of his shots from the middle
        private static SoulPhase Quarantine() => new SoulPhase
        {
            Name = "Quarantine", Below = Below, Color = Cure,
            Line = "Nobody leaves the ward. Doctor's orders.",
            Every = 11500, Busy = 4000,
            Run = a =>
            {
                var door = a.RandomAngle();
                var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                a.Gather(Cure, 5);
                for (var k = 0; k < 3; k++)
                {
                    var r = 9.0 - 2.75 * k;
                    var n = (int)Math.Round(Math.PI * 2 * r / 2.4);
                    var open = Math.Max(1, (int)Math.Round(n * 0.2));
                    var start = door + dir * k * Arena.Deg(55);
                    for (var j = open; j < n; j++)
                        a.Blast(a.At(start + (j - (open - 1) / 2.0) * Math.PI * 2 / n, r), 1.45, 1400 + 800 * k, 1.1, Cure,
                            ConditionEffectIndex.Sick, 3000);
                }
                a.Repeat(2, 600, i => a.Ring(Arena.Sig0, 9, door + i * Math.PI / 9), 3200);
                foreach (var p in a.Targets())
                    a.Throw(Arena.P(p), Cure);
            },
        };

        // eight lanterns round it and one under it: all but two light up and burst, and the two it
        // marks in green are the treats, the only ground that's left
        private static SoulPhase TrickOrTreat() => new SoulPhase
        {
            Name = "Trick or Treat", Below = Below, Color = Lantern,
            Line = "TRICK... or treat? The green ones are treats. Run!",
            Every = 11500, Busy = 3800,
            Run = a =>
            {
                const int spots = 8, fuse = 2400;
                var off = a.RandomAngle();
                var treat = a.Rng.Next(spots);
                for (var j = 0; j < spots; j++)
                {
                    var at = a.At(off + j * Math.PI * 2 / spots, 6.5);
                    if (j == treat || j == (treat + spots / 2) % spots)
                    {
                        a.Mark(at, 2.2, fuse, Treat);
                        continue;
                    }
                    a.Throw(at, Lantern);
                    a.Blast(at, 2.6, fuse, 1.3, Lantern, landed: () => a.RingFrom(at, Arena.Sig1, 5, a.RandomAngle()));
                }
                a.Blast(a.Pos, 4.0, fuse, 1.3, Lantern);
                a.Later(fuse + 500, () => a.Ring(Arena.Sig0, 10, off));
            },
        };

        // the light gets out of it: four lines of fire run outward from it, the first at whoever's
        // nearest, then four more between them
        private static SoulPhase Meltdown() => new SoulPhase
        {
            Name = "Meltdown", Below = Below, Color = Atomic,
            Line = "SKREEEEEONK!",
            Every = 11000, Busy = 3800,
            Run = a =>
            {
                var near = a.Nearest();
                var aim = near != null ? a.AngleTo(Arena.P(near)) : a.RandomAngle();
                a.Gather(Atomic, 5);
                for (var pass = 0; pass < 2; pass++)
                    for (var arm = 0; arm < 4; arm++)
                    {
                        var dir = aim + arm * Math.PI / 2 + pass * Math.PI / 4;
                        for (var step = 0; step < 6; step++)
                            a.Blast(a.At(dir, 2 + step * 2.0), 1.25, 1200 + pass * 1300 + step * 90, 1.35, Atomic);
                    }
                a.Later(1200, () => a.Wave(6, Atomic));
                a.Later(3400, () =>
                {
                    a.Ring(Arena.Sig0, 12, aim);
                    a.Ring(Arena.Sig1, 8, aim + Math.PI / 8);
                });
            },
        };
    }
}
