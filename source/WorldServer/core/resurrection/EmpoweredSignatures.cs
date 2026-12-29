using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.resurrection
{
    /// <summary>
    /// The raid bosses' and the Ocean Trench's own Empowered phases: two each, one below 70% health
    /// and one below 40%, on top of the phases every Empowered boss has (<see cref="EmpoweredPhases"/>).
    /// Their shots are the boss's signature shots (Arena.Sig0 on, SIGNATURE_SHOTS in
    /// tools/build_resurrection.py), their damage the soul bolt's times a factor.
    /// </summary>
    public static class EmpoweredSignatures
    {
        public static IEnumerable<SoulPhase> For(string boss) => boss switch
        {
            "Elder shtrs Bridge Sentinel" => BridgeSentinel(),
            "Elder shtrs Twilight Archmage" => TwilightArchmage(),
            "Elder shtrs The Forgotten King" => ForgottenKing(),
            "Elder LH Marble Colossus" => MarbleColossus(),
            "Elder LH Malus 2" => Malus(),
            "Elder LH Void Entity" => VoidEntity(),
            "Elder Tomb Defender" => Bes(),
            "Elder Tomb Support" => Nut(),
            "Elder Tomb Attacker" => Geb(),
            "Elder NM Green Dragon God" => Limoz(),
            "Elder NM Blue Dragon God" => Nikao(),
            "Elder NM Red Dragon God" => Pyyr(),
            "Elder NM Black Dragon God" => Feargus(),
            "Elder lod Ivory Wyvern" => IvoryWyvern(),
            "Elder Thessal the Mermaid Goddess" => Thessal(),
            "Elder Arena Ghost Bride" => GhostBride(),
            "Elder Arena Grave Caretaker" => GraveCaretaker(),
            "Elder Ghost of Skuld" => Skuld(),
            "Elder ic Esben the Unwilling" => Esben(),
            "Elder Kaldrun, the Rime Warden" => Kaldrun(),
            "Elder Ysolde, the Aurora Oracle" => Ysolde(),
            "Elder Hrimgar, the Frost Reaver" => Hrimgar(),
            "Elder Dr Terrible" => DrTerrible(),
            "Elder Horrific Creation" => HorrificCreation(),
            _ => Array.Empty<SoulPhase>(),
        };

        /// <summary>The bosses with signature phases (for the tests and the wiki).</summary>
        public static readonly string[] Bosses =
        {
            "Elder shtrs Bridge Sentinel", "Elder shtrs Twilight Archmage", "Elder shtrs The Forgotten King",
            "Elder LH Marble Colossus", "Elder LH Malus 2", "Elder LH Void Entity",
            "Elder Tomb Defender", "Elder Tomb Support", "Elder Tomb Attacker",
            "Elder NM Green Dragon God", "Elder NM Blue Dragon God", "Elder NM Red Dragon God", "Elder NM Black Dragon God",
            "Elder lod Ivory Wyvern", "Elder Thessal the Mermaid Goddess",
            "Elder Arena Ghost Bride", "Elder Arena Grave Caretaker", "Elder Ghost of Skuld",
            "Elder ic Esben the Unwilling",
            "Elder Kaldrun, the Rime Warden", "Elder Ysolde, the Aurora Oracle", "Elder Hrimgar, the Frost Reaver",
            "Elder Dr Terrible", "Elder Horrific Creation",
        };

        private const double High = 0.7, Low = 0.4;

        // --- The Elder Shatters ---------------------------------------------------------------

        private const uint ShattersWhite = 0xFFE8F0FF, ShattersBlue = 0xFF5B8CFF, TwilightViolet = 0xFFB36BFF, RoyalGold = 0xFFFFD34F;

        private static SoulPhase[] BridgeSentinel() => new[]
        {
            // the bridge gives way under the players, half its stones and then the other half
            new SoulPhase
            {
                Name = "Collapsing Bridge", Below = High, Color = ShattersWhite,
                Line = "This bridge was my charge. Now it is your grave!",
                Every = 10500, Busy = 3600,
                Run = a =>
                {
                    const double cell = 2.6;
                    a.Effect(EffectType.Earthquake, ShattersWhite);
                    for (var half = 0; half < 2; half++)
                        for (var gx = -3; gx <= 3; gx++)
                            for (var gy = -3; gy <= 3; gy++)
                            {
                                if (((gx + gy) & 1) != half || gx * gx + gy * gy > 11)
                                    continue;
                                var at = new Position(a.Boss.X + (float)(gx * cell), a.Boss.Y + (float)(gy * cell));
                                if (!a.Walkable(at))
                                    continue;
                                var h = half;
                                a.Later(h * 1700, () => a.Blast(at, cell * 0.62, 1500, 1.3, ShattersWhite));
                            }
                },
            },
            // two beams of shuriken sweep round it, white bullets pulsing out between them
            new SoulPhase
            {
                Name = "Sentinel's Gaze", Below = Low, Color = ShattersBlue,
                Line = "Nothing crosses. NOTHING.",
                Every = 12000, Busy = 4400,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                    a.Gather(ShattersBlue, 4);
                    a.Repeat(22, 180, i =>
                    {
                        a.Shoot(Arena.Sig0, start + dir * Arena.Deg(9 * i), 2, Math.PI);
                        if (i % 5 == 0)
                            a.Ring(Arena.Sig1, 8, start + i);
                    }, 500);
                },
            },
        };

        private static SoulPhase[] TwilightArchmage() => new[]
        {
            // four nexuses flare round the Archmage and burst into shuriken, then four more between them
            new SoulPhase
            {
                Name = "Twilight Nexus", Below = High, Color = TwilightViolet,
                Line = "Dusk and dawn, bend to my will!",
                Every = 10000, Busy = 3400,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    for (var wave = 0; wave < 2; wave++)
                    {
                        var w = wave;
                        a.Later(w * 1500, () =>
                        {
                            for (var k = 0; k < 4; k++)
                            {
                                var at = a.At(start + (k + w * 0.5) * Math.PI / 2, 6);
                                var color = w == 0 ? TwilightViolet : ShattersBlue;
                                a.Lightning(at, color);
                                a.Blast(at, 1.6, 1200, 1.4, color, landed: () => a.RingFrom(at, Arena.Sig0, 8, w * Math.PI / 8));
                            }
                        });
                    }
                },
            },
            // a cage of runes round every player, then the heart of the cage bursts: get out between the runes
            new SoulPhase
            {
                Name = "Arcane Prison", Below = Low, Color = ShattersBlue,
                Line = "Stay. Right. There.",
                Every = 12000, Busy = 3600,
                Run = a =>
                {
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        var off = a.RandomAngle();
                        for (var k = 0; k < 8; k++)
                            a.Blast(Arena.At(at, off + k * Math.PI / 4, 3), 1.0, 1300, 1.2, TwilightViolet, ConditionEffectIndex.Confused, 1200);
                        a.Later(1300, () => a.Blast(at, 2.4, 1300, 2.0, ShattersBlue, ConditionEffectIndex.Quiet, 1500,
                            landed: () => a.ShootFrom(at, Arena.Sig1, Arena.AngleBetween(at, a.Pos) + Math.PI, 3, Arena.Deg(20))));
                    }
                },
            },
        };

        /// <summary>The Last Court's pillar shots hit for half what the signature shot does.</summary>
        public const double LastCourtDamage = 0.5;

        private static SoulPhase[] ForgottenKing() => new[]
        {
            // the King's decree falls on every player and shatters into a crown of fire
            new SoulPhase
            {
                Name = "Royal Decree", Below = High, Color = RoyalGold,
                Line = "By royal decree: DIE.",
                Every = 9500, Busy = 2800,
                Run = a =>
                {
                    a.Wave(3, RoyalGold);
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        a.Throw(at, RoyalGold);
                        a.Blast(at, 2.4, 1800, 1.6, RoyalGold, ConditionEffectIndex.Quiet, 1500,
                            landed: () => a.RingFrom(at, Arena.Sig1, 6, a.RandomAngle()));
                    }
                },
            },
            // four pillars of the forgotten court rise round him and fire at whoever is nearest
            new SoulPhase
            {
                Name = "The Last Court", Below = Low, Color = ShattersWhite,
                Line = "My court will see you judged!",
                Every = 13000, Busy = 5200,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    var pillars = Enumerable.Range(0, 4).Select(k => a.At(start + k * Math.PI / 2, 7.5)).ToArray();
                    foreach (var at in pillars)
                    {
                        a.Mark(at, 1.3, 4800, RoyalGold, 1);
                        a.Lightning(at, RoyalGold);
                    }
                    a.Repeat(11, 420, i =>
                    {
                        foreach (var at in pillars)
                        {
                            var target = a.Targets().OrderBy(p => Math.Abs(p.X - at.X) + Math.Abs(p.Y - at.Y)).FirstOrDefault();
                            if (target != null)
                                a.ShootFrom(at, Arena.Sig0, Arena.AngleBetween(at, Arena.P(target)), 3, Arena.Deg(14), LastCourtDamage);
                        }
                    }, 600);
                },
            },
        };

        // --- The Elder Lost Halls, Cultist Hideout and Void -----------------------------------

        private const uint Marble = 0xFFF2EEE6, MarbleGold = 0xFFE9C46A, CultRed = 0xFFE0283C, CultFire = 0xFFFF7A1A, VoidPurple = 0xFF6A2BD9, VoidDeep = 0xFF2A0B5E;

        private static SoulPhase[] MarbleColossus() => new[]
        {
            // the halls split open in a cross, then in an X, the crack racing outwards
            new SoulPhase
            {
                Name = "Earthsplitter", Below = High, Color = Marble,
                Line = "The halls themselves obey me!",
                Every = 10000, Busy = 3800,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    a.Effect(EffectType.Earthquake, Marble);
                    for (var turn = 0; turn < 2; turn++)
                    {
                        var t = turn;
                        a.Later(t * 1800, () =>
                        {
                            for (var arm = 0; arm < 4; arm++)
                            {
                                var angle = start + arm * Math.PI / 2 + t * Math.PI / 4;
                                for (var step = 0; step < 7; step++)
                                {
                                    var at = a.At(angle, 2 + step * 1.7);
                                    var last = step == 6;
                                    a.Blast(at, 1.15, 1100 + step * 140, 1.3, last ? MarbleGold : Marble,
                                        landed: last ? () => a.ShootFrom(at, Arena.Sig0, angle, 5, Arena.Deg(25)) : null);
                                }
                            }
                        });
                    }
                },
            },
            // its wheels spiral out in four arms, turning back halfway; don't stand at its feet
            new SoulPhase
            {
                Name = "Colossal Wheel", Below = Low, Color = MarbleGold,
                Line = "Turn, turn, and grind them to dust!",
                Every = 12000, Busy = 4800,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    a.Blast(a.Pos, 3.2, 1200, 2.0, MarbleGold, ConditionEffectIndex.Stunned, 800);
                    a.Repeat(24, 170, i =>
                    {
                        var turn = i < 12 ? i : 24 - i;
                        a.Shoot(Arena.Sig1, start + Arena.Deg(11 * turn), 4, Math.PI / 2);
                    }, 1200);
                },
            },
        };

        /// <summary>Each of Malus' ritual souls' health, as a share of his (2% made three of them
        /// 21,000 health to break in 6.5 seconds for a group of two).</summary>
        public const double RitualSoulShare = 0.012;

        /// <summary>What each ritual soul still standing at the chant's end heals Malus, as a share
        /// of his health (2.5% each, up to 7.5% every 17 seconds, outhealed a player on their own).</summary>
        public const double RitualHealShare = 0.01;

        private static SoulPhase[] Malus()
        {
            var ritual = new List<Enemy>();
            return new[]
            {
                // a pentagram of sigils lit by lightning, each loosing a bolt at the nearest player
                new SoulPhase
                {
                    Name = "Cult Sigils", Below = High, Color = CultRed,
                    Line = "The circle is drawn. The blood will flow.",
                    Every = 10500, Busy = 3000,
                    Run = a =>
                    {
                        var start = a.RandomAngle();
                        for (var k = 0; k < 5; k++)
                        {
                            var at = a.At(start + k * Math.PI * 2 / 5, 7);
                            // the star's lines: each sigil to the one two along
                            var next = a.At(start + (k + 2) * Math.PI * 2 / 5, 7);
                            a.Lightning(at, CultRed);
                            for (var s = 1; s < 4; s++)
                                a.Blast(new Position(at.X + (next.X - at.X) * s / 4, at.Y + (next.Y - at.Y) * s / 4), 0.9, 1700, 0.85, CultRed);
                            a.Blast(at, 1.6, 1400, 1.25, CultRed, landed: () =>
                            {
                                var target = a.Targets().OrderBy(p => Math.Abs(p.X - at.X) + Math.Abs(p.Y - at.Y)).FirstOrDefault();
                                if (target != null)
                                    a.ShootFrom(at, Arena.Sig0, Arena.AngleBetween(at, Arena.P(target)), 3, Arena.Deg(10));
                            });
                        }
                    },
                },
                // Malus shields himself while three cultist souls chant: each one still standing
                // when the chant ends heals him; kill them all and his armour breaks. Four slow
                // rings of bolts while they chant, and one great ring if the ritual holds
                new SoulPhase
                {
                    Name = "Blood Moon Ritual", Below = Low, Color = CultFire,
                    Line = "Brothers! Sisters! Give me your blood!",
                    Every = 17000, Busy = 7200,
                    Run = a =>
                    {
                        const int chant = 6500;
                        a.Shield(chant);
                        a.Gather(CultFire, 6);
                        a.Effect(EffectType.Flashing, CultRed, new Position(0.4f, 15));
                        a.Notify("Kill the cultist souls!", CultFire);
                        ritual.Clear();
                        var start = a.RandomAngle();
                        ritual.AddRange(a.Empowered.SummonSoulsAt(a.Boss,
                            Enumerable.Range(0, 3).Select(k => a.At(start + k * Math.PI * 2 / 3, 6)), RitualSoulShare));
                        a.Repeat(4, 1500, i => a.Ring(Arena.Bolt, 8, i * Math.PI / 8), 700);
                        a.Later(chant, () =>
                        {
                            var left = ritual.Where(s => s.World == a.World && !s.Dead).ToList();
                            ritual.Clear();
                            if (left.Count == 0)
                            {
                                a.Notify("The ritual is broken!", BossResurrection.SoulGreen);
                                a.Boss.ApplyConditionEffect(ConditionEffectIndex.ArmorBroken, 5000);
                                a.Say("No... my children...");
                                return;
                            }
                            foreach (var s in left)
                            {
                                a.Lightning(Arena.P(s), CultRed);
                                a.World.LeaveWorld(s);
                            }
                            a.Heal(RitualHealShare * left.Count);
                            a.Say("Their blood is MINE!");
                            a.Ring(Arena.Sig1, 20, a.RandomAngle());
                        });
                    },
                },
            };
        }

        private static SoulPhase[] VoidEntity() => new[]
        {
            // three rings of the void close in on it, outermost first; stand between them
            new SoulPhase
            {
                Name = "Event Horizon", Below = High, Color = VoidPurple,
                Line = "There is no escape from the pull of the void.",
                Every = 11000, Busy = 4000,
                Run = a =>
                {
                    a.Gather(VoidPurple, 10);
                    var radii = new[] { 10.5, 7.0, 3.5 };
                    for (var r = 0; r < radii.Length; r++)
                    {
                        var n = (int)(radii[r] * 2.3) + 4;
                        var off = a.RandomAngle();
                        for (var k = 0; k < n; k++)
                            a.Blast(a.At(off + k * Math.PI * 2 / n, radii[r]), 1.35, 1400 + r * 700, 1.4,
                                r == 2 ? VoidDeep : VoidPurple, ConditionEffectIndex.Darkness, 1500);
                    }
                    a.Later(3600, () => a.Ring(Arena.Sig0, 18, a.RandomAngle()));
                },
            },
            // a rift opens under one player and collapses, rings of the void spilling out of it
            new SoulPhase
            {
                Name = "Singularity", Below = Low, Color = VoidDeep,
                Line = "Collapse.",
                Every = 12500, Busy = 4200,
                Run = a =>
                {
                    var targets = a.Targets();
                    if (targets.Count == 0)
                        return;
                    var at = Arena.P(targets[a.Rng.Next(targets.Count)]);
                    a.Lightning(at, VoidPurple);
                    a.Blast(at, 4.2, 2400, 2.2, VoidDeep, ConditionEffectIndex.Darkness, 2000, style: 1, landed: () =>
                    {
                        a.Repeat(3, 400, i => a.RingFrom(at, Arena.Sig1, 10, i * Math.PI / 15));
                    });
                    a.Repeat(6, 400, i => a.Shoot(Arena.Sig0, a.AngleTo(at) + Arena.Deg(i * 60), 2, Arena.Deg(180)));
                },
            },
        };

        // --- The Elder Tomb of the Ancients --------------------------------------------------

        private const uint Sand = 0xFFE3C07A, Silver = 0xFFD8DDE6, NightBlue = 0xFF3B5BDB, StarWhite = 0xFFCFE3FF, SunFire = 0xFFFF9A2E;

        private static SoulPhase[] Bes() => new[]
        {
            // Bes raises his shield and pulses out rings of silver shields, each a little turned
            new SoulPhase
            {
                Name = "Shield Wall", Below = High, Color = Silver,
                Line = "The tomb is sealed. You shall not pass!",
                Every = 10000, Busy = 3800,
                Run = a =>
                {
                    a.Boss.ApplyConditionEffect(ConditionEffectIndex.Armored, 3600);
                    var start = a.RandomAngle();
                    a.Repeat(5, 750, i =>
                    {
                        a.Wave(2 + i, Silver);
                        a.Ring(Arena.Sig0, 12, start + i * Arena.Deg(15));
                    });
                },
            },
            // he hurls his shield at every player; the sand breaks armour, and a wave of fire follows
            new SoulPhase
            {
                Name = "Wrath of Bes", Below = Low, Color = Sand,
                Line = "FEEL THE WRATH OF THE PROTECTOR!",
                Every = 11000, Busy = 3200,
                Run = a =>
                {
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        a.Throw(at, Sand);
                        a.Blast(at, 3, 1600, 1.6, Sand, ConditionEffectIndex.ArmorBroken, 3000);
                    }
                    a.Later(1700, () =>
                    {
                        a.Effect(EffectType.Earthquake, Sand);
                        a.Wave(6, Sand);
                        a.Ring(Arena.Sig1, 16, a.RandomAngle());
                    });
                },
            },
        };

        private static SoulPhase[] Nut() => new[]
        {
            // the sky falls: stars land one after another round the players
            new SoulPhase
            {
                Name = "Starfall", Below = High, Color = StarWhite,
                Line = "The night sky weeps for you.",
                Every = 9500, Busy = 3600,
                Run = a =>
                {
                    var spots = a.Targets().Select(Arena.P).ToList();
                    while (spots.Count < 14)
                    {
                        var at = a.At(a.RandomAngle(), 2 + a.Rng.NextDouble() * 8);
                        if (a.Walkable(at))
                            spots.Add(at);
                        else if (a.Rng.Next(4) == 0)
                            break;
                    }
                    for (var j = 0; j < spots.Count; j++)
                    {
                        var at = spots[j];
                        a.Later(j * 150, () =>
                        {
                            a.Throw(at, StarWhite);
                            a.Blast(at, 1.6, 1300, 1.2, StarWhite, ConditionEffectIndex.Slowed, 1000);
                        });
                    }
                },
            },
            // six stars orbit her, firing ice out along their paths
            new SoulPhase
            {
                Name = "Celestial Orbit", Below = Low, Color = NightBlue,
                Line = "Every star in my sky turns against you.",
                Every = 12000, Busy = 5200,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    a.Gather(NightBlue, 5);
                    a.Repeat(20, 240, i =>
                    {
                        if (i % 4 == 0)
                            a.Wave(5, NightBlue);
                        for (var k = 0; k < 6; k++)
                        {
                            var angle = start + k * Math.PI / 3 + Arena.Deg(9 * i);
                            var at = a.At(angle, 5);
                            a.ShootFrom(at, k % 2 == 0 ? Arena.Sig0 : Arena.Sig1, angle + Math.PI / 2);
                        }
                    }, 300);
                },
            },
        };

        private static SoulPhase[] Geb() => new[]
        {
            // the earth splits from Geb to every player and past them, fire bursting from the far end
            new SoulPhase
            {
                Name = "Fissures", Below = High, Color = Sand,
                Line = "The earth answers its god!",
                Every = 10000, Busy = 3400,
                Run = a =>
                {
                    a.Effect(EffectType.Earthquake, Sand);
                    foreach (var p in a.Targets())
                    {
                        var angle = a.AngleTo(Arena.P(p));
                        var length = Math.Min(14, p.DistTo(a.Boss) + 4);
                        var steps = (int)(length / 1.5);
                        for (var s = 1; s <= steps; s++)
                        {
                            var at = a.At(angle, s * 1.5);
                            var last = s == steps;
                            a.Blast(at, 1.05, 900 + s * 110, 1.3, last ? SunFire : Sand,
                                landed: last ? () => a.RingFrom(at, Arena.Sig0, 6, angle) : null);
                        }
                    }
                },
            },
            // slow suns rolled at the players burst into fireballs where they stop
            new SoulPhase
            {
                Name = "Sun Disk", Below = Low, Color = SunFire,
                Line = "Burn beneath the sun of Geb!",
                Every = 11000, Busy = 3600,
                Run = a =>
                {
                    const int life = 2400;
                    const double reach = 22 * life / 10000.0;
                    var targets = a.Targets().OrderBy(p => p.DistTo(a.Boss)).Take(4).ToList();
                    var angles = targets.Count > 0 ? targets.Select(p => a.AngleTo(Arena.P(p))).ToList()
                        : Enumerable.Range(0, 3).Select(k => k * Math.PI * 2 / 3).ToList();
                    a.Wave(3, SunFire);
                    foreach (var angle in angles)
                    {
                        var end = a.At(angle, reach);
                        a.Shoot(Arena.Sig1, angle);
                        a.Mark(end, 2.2, life, SunFire);
                        a.Later(life, () =>
                        {
                            a.Effect(EffectType.AreaBlast, SunFire, new Position(2.2f, 0));
                            a.RingFrom(end, Arena.Sig0, 10, angle);
                        });
                    }
                },
            },
        };

        // --- The Lair of Elder Draconis ------------------------------------------------------

        private const uint Venom = 0xFF5BE04A, Azure = 0xFF3FA9FF, Crimson = 0xFFFF4A2A, Obsidian = 0xFF5A4A78;

        private static SoulPhase[] Limoz() => new[]
        {
            // spore mines settle round the players and burst, sickening, spines flying from them
            new SoulPhase
            {
                Name = "Spore Mines", Below = High, Color = Venom,
                Line = "Breathe deep, little ones.",
                Every = 10500, Busy = 4000,
                Run = a =>
                {
                    foreach (var p in a.Targets())
                        for (var k = 0; k < 3; k++)
                        {
                            var at = Arena.At(Arena.P(p), a.RandomAngle(), 1 + a.Rng.NextDouble() * 3);
                            a.Throw(at, Venom);
                            a.Mark(at, 0.8, 3200, Venom);
                            a.Later(1600, () => a.Blast(at, 2.3, 1600, 1.3, Venom, ConditionEffectIndex.Sick, 2500,
                                landed: () => a.RingFrom(at, Arena.Sig0, 8, a.RandomAngle())));
                        }
                },
            },
            // rings of thorns erupt outward from Limoz, each thorn throwing a spine
            new SoulPhase
            {
                Name = "Thornburst", Below = Low, Color = Venom,
                Line = "The forest grows from your corpses!",
                Every = 11000, Busy = 3400,
                Run = a =>
                {
                    var radii = new[] { 3.0, 6.0, 9.0 };
                    for (var r = 0; r < radii.Length; r++)
                    {
                        var n = 6 + r * 5;
                        var off = a.RandomAngle();
                        for (var k = 0; k < n; k++)
                        {
                            var angle = off + k * Math.PI * 2 / n;
                            var at = a.At(angle, radii[r]);
                            a.Blast(at, 1.2, 1200 + r * 600, 1.2, Venom, ConditionEffectIndex.Sick, 1500,
                                landed: () => a.ShootFrom(at, Arena.Sig0, angle));
                        }
                    }
                    a.Later(2600, () => a.Ring(Arena.Sig1, 20, a.RandomAngle()));
                },
            },
        };

        private static SoulPhase[] Nikao() => new[]
        {
            // three tidal rings roll out from Nikao, each broken in three places to swim through
            new SoulPhase
            {
                Name = "Tidal Surge", Below = High, Color = Azure,
                Line = "The tide comes for you!",
                Every = 10500, Busy = 3400,
                Run = a =>
                {
                    a.Repeat(3, 800, w =>
                    {
                        const int n = 40;
                        var gaps = new HashSet<int>();
                        var first = a.Rng.Next(n);
                        for (var g = 0; g < 3; g++)
                            for (var j = 0; j < 4; j++)
                                gaps.Add((first + g * n / 3 + j) % n);
                        a.Wave(3, Azure);
                        var off = a.RandomAngle();
                        for (var k = 0; k < n; k++)
                            if (!gaps.Contains(k))
                                a.Shoot(Arena.Sig0, off + k * Math.PI * 2 / n);
                    });
                },
            },
            // the deep freezes under every player and bursts into storms
            new SoulPhase
            {
                Name = "Frozen Deep", Below = Low, Color = Azure,
                Line = "Sink, and be still.",
                Every = 11000, Busy = 3000,
                Run = a =>
                {
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        var off = a.RandomAngle();
                        a.Blast(at, 2.6, 1800, 1.4, Azure, ConditionEffectIndex.Slowed, 2500,
                            landed: () => a.ShootFrom(at, Arena.Sig1, off, 4, Math.PI / 2));
                    }
                },
            },
        };

        private static SoulPhase[] Pyyr() => new[]
        {
            // meteors rain round the players, each bursting into flame
            new SoulPhase
            {
                Name = "Meteor Shower", Below = High, Color = Crimson,
                Line = "Let the sky burn!",
                Every = 10000, Busy = 3800,
                Run = a =>
                {
                    var spots = a.Targets().Select(Arena.P).ToList();
                    for (var tries = 0; spots.Count < 10 && tries < 30; tries++)
                    {
                        var at = a.At(a.RandomAngle(), 3 + a.Rng.NextDouble() * 6);
                        if (a.Walkable(at))
                            spots.Add(at);
                    }
                    for (var j = 0; j < spots.Count; j++)
                    {
                        var at = spots[j];
                        a.Throw(at, Crimson);
                        a.Blast(at, 1.8, 1500 + j * 160, 1.3, Crimson, ConditionEffectIndex.ArmorBroken, 1500,
                            landed: () => a.RingFrom(at, Arena.Sig0, 5, a.RandomAngle()));
                    }
                },
            },
            // he breathes fire in a sweeping cone at the nearest player, fireballs in the flames
            new SoulPhase
            {
                Name = "Dragon's Breath", Below = Low, Color = Crimson,
                Line = "BURN!",
                Every = 11000, Busy = 3000,
                Run = a =>
                {
                    var target = a.Nearest();
                    var aim = target != null ? a.AngleTo(Arena.P(target)) : a.RandomAngle();
                    var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                    a.Gather(Crimson, 3);
                    a.Repeat(16, 130, i =>
                    {
                        var angle = aim + dir * Arena.Deg(-50 + i * 100 / 15.0);
                        a.Shoot(Arena.Sig0, angle, 3, Arena.Deg(8));
                        if (i % 5 == 0)
                            a.Shoot(Arena.Sig1, angle);
                    }, 400);
                },
            },
        };

        private static SoulPhase[] Feargus() => new[]
        {
            // a roar that turns those close by to stone, then a ring of black shot
            new SoulPhase
            {
                Name = "Petrifying Roar", Below = High, Color = Obsidian,
                Line = "Look upon me... and be still.",
                Every = 11000, Busy = 3200,
                Run = a =>
                {
                    a.Gather(Obsidian, 6);
                    a.Blast(a.Pos, 5.5, 1900, 1.4, Obsidian, ConditionEffectIndex.Petrify, 1200, landed: () =>
                    {
                        a.Effect(EffectType.Earthquake, Obsidian);
                        a.Ring(Arena.Sig0, 20, a.RandomAngle());
                        a.Later(300, () => a.Ring(Arena.Sig0, 20, a.RandomAngle()));
                    });
                },
            },
            // its wings spread either side and close on the nearest player like shears
            new SoulPhase
            {
                Name = "Obsidian Wings", Below = Low, Color = Obsidian,
                Line = "There is no light under my wings.",
                Every = 11500, Busy = 3600,
                Run = a =>
                {
                    var target = a.Nearest();
                    if (target == null)
                        return;
                    var aim = a.AngleTo(Arena.P(target));
                    var left = a.At(aim + Math.PI / 2, 4.5);
                    var right = a.At(aim - Math.PI / 2, 4.5);
                    a.Mark(left, 1.2, 3000, Obsidian, 1);
                    a.Mark(right, 1.2, 3000, Obsidian, 1);
                    a.Repeat(9, 300, i =>
                    {
                        var to = Arena.P(target);
                        var spread = Arena.Deg(40 - i * 5);
                        a.ShootFrom(left, Arena.Sig1, Arena.AngleBetween(left, to) - spread);
                        a.ShootFrom(right, Arena.Sig1, Arena.AngleBetween(right, to) + spread);
                    }, 300);
                },
            },
        };

        private static SoulPhase[] IvoryWyvern() => new[]
        {
            // the four dragons' breaths in turn: venom, frost, flame and shadow
            new SoulPhase
            {
                Name = "Prismatic Breath", Below = High, Color = 0xFFFFFFFF,
                Line = "Four dragons. One will. Yours ends here.",
                Every = 10500, Busy = 4000,
                Run = a =>
                {
                    var colors = new[] { Venom, Azure, Crimson, Obsidian };
                    var start = a.RandomAngle();
                    a.Repeat(4, 800, k =>
                    {
                        a.Wave(3 + k, colors[k]);
                        a.Ring(Arena.Sig0 + k, 16, start + k * Math.PI / 32);
                        a.Later(250, () => a.Ring(Arena.Sig0 + k, 16, start + k * Math.PI / 32 + Math.PI / 16));
                    });
                },
            },
            // judgement hunts every player: three marks where they stand, then a great one
            new SoulPhase
            {
                Name = "Wyrm's Judgement", Below = Low, Color = 0xFFFFFFFF,
                Line = "Run. It changes nothing.",
                Every = 11500, Busy = 4200,
                Run = a =>
                {
                    var colors = new[] { Venom, Azure, Crimson, Obsidian };
                    foreach (var p in a.Targets())
                    {
                        var player = p;
                        for (var k = 0; k < 3; k++)
                        {
                            var c = colors[k];
                            a.Later(k * 650, () =>
                            {
                                if (player.World != a.World)
                                    return;
                                a.Blast(Arena.P(player), 1.8, 1100, 1.2, c);
                            });
                        }
                        a.Later(1950, () =>
                        {
                            if (player.World != a.World)
                                return;
                            var at = Arena.P(player);
                            a.Throw(at, 0xFFFFFFFF);
                            a.Blast(at, 3.2, 1300, 2.0, colors[3], ConditionEffectIndex.Slowed, 1500, landed: () =>
                            {
                                for (var k = 0; k < 4; k++)
                                    a.RingFrom(at, Arena.Sig0 + k, 3, k * Math.PI / 6);
                            });
                        });
                    }
                },
            },
        };

        // --- The Elder Ocean Trench ----------------------------------------------------------

        private const uint Sea = 0xFF1FB5C9, Foam = 0xFFBFF6FF, Abyss = 0xFF0B4F7A;

        private static SoulPhase[] Thessal() => new[]
        {
            // walls of tridents sweep across the trench from one side, the other, then across
            new SoulPhase
            {
                Name = "Riptide", Below = High, Color = Sea,
                Line = "The sea takes back what is hers!",
                Every = 10500, Busy = 4600,
                Run = a =>
                {
                    var target = a.Nearest();
                    var from = target != null ? a.AngleTo(Arena.P(target)) + Math.PI : a.RandomAngle();
                    var dirs = new[] { from, from + Math.PI, from + Math.PI / 2 };
                    a.Repeat(3, 1500, w =>
                    {
                        var d = dirs[w];
                        var centre = a.At(d, 11);
                        a.Effect(EffectType.Concentrate, Sea, centre, new Position(centre.X + 3, centre.Y));
                        a.Wall(centre, d + Math.PI, 17, 1.3, Arena.Sig0, a.Gap(17, 3));
                    });
                },
            },
            // whirlpools open round the players and churn three times, throwing out storms
            new SoulPhase
            {
                Name = "Drowning Depths", Below = Low, Color = Abyss,
                Line = "Come down to the deep with me...",
                Every = 12000, Busy = 4200,
                Run = a =>
                {
                    var spots = a.Targets().Select(p => Arena.At(Arena.P(p), a.RandomAngle(), a.Rng.NextDouble() * 1.5)).Take(5).ToList();
                    if (spots.Count == 0)
                        return;
                    foreach (var at in spots)
                    {
                        a.Throw(at, Foam);
                        for (var turn = 0; turn < 3; turn++)
                        {
                            var t = turn;
                            a.Later(t * 1000, () => a.Blast(at, 2.5, 1400, 1.0, t == 2 ? Abyss : Sea,
                                ConditionEffectIndex.Slowed, 1000, style: 1,
                                landed: () => a.RingFrom(at, Arena.Sig1, 6, t * Math.PI / 9)));
                        }
                    }
                },
            },
        };

        // --- The Elder Cemetery ---------------------------------------------------------------

        private const uint BridalWhite = 0xFFF4E8FF, VeilLilac = 0xFFB9A0E8, GraveBlue = 0xFF60A0FF, GraveDeep = 0xFF2440A0,
            PlagueGreen = 0xFF8FD047, SkuldTeal = 0xFF2FD29A;

        private static SoulPhase[] GhostBride() => new[]
        {
            // the procession: two rows of pews (walls of blasts) fire down an aisle at the nearest
            // player, three times, each turned a little further; at the aisle's end the altar
            // bursts under them. Walk up the aisle, then step off the altar
            new SoulPhase
            {
                Name = "Bridal Procession", Below = High, Color = BridalWhite,
                Line = "Walk with me. Down the aisle, as I never could!",
                Every = 11000, Busy = 4200,
                Run = a =>
                {
                    var target = a.Nearest();
                    var aim = target != null ? a.AngleTo(Arena.P(target)) : a.RandomAngle();
                    a.Gather(VeilLilac, 3);
                    a.Repeat(3, 900, w =>
                    {
                        var dir = aim + Arena.Deg((w - 1) * 25);
                        var back = a.At(dir, -6);
                        // the aisle: the middle two of twelve left open
                        a.Wall(back, dir, 12, 0.9, w % 2 == 0 ? Arena.Sig0 : Arena.Sig1, new HashSet<int> { 5, 6 });
                    }, 400);
                    if (target != null)
                        a.Later(1400, () => a.Blast(Arena.P(target), 2.2, 1400, 1.4, BridalWhite, ConditionEffectIndex.Bleeding, 2000));
                },
            },
            // the last dance: she twirls, six arms of blasts turning round her one way and back,
            // a ring of bleeding bolts on every fourth step, and the dance ends with a dip: a
            // blast under every partner
            new SoulPhase
            {
                Name = "The Last Waltz", Below = Low, Color = VeilLilac,
                Line = "One more dance. Just one more. FOREVER!",
                Every = 12500, Busy = 5200,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                    a.Shield(1200);
                    a.Repeat(20, 170, i =>
                    {
                        var turn = i < 10 ? i : 20 - i;
                        a.Shoot(Arena.Sig0, start + dir * Arena.Deg(14 * turn), 6, Math.PI / 3);
                        if (i % 4 == 0)
                            a.Ring(Arena.Sig1, 10, start + i * 0.3);
                    }, 600);
                    a.Later(600 + 20 * 170, () =>
                    {
                        foreach (var p in a.Targets())
                            a.Blast(Arena.P(p), 1.8, 1300, 1.3, VeilLilac);
                    });
                },
            },
        };

        private static SoulPhase[] GraveCaretaker() => new[]
        {
            // graves open across every player's path, three in a row each, and give up their
            // ghosts in a ring as they open
            new SoulPhase
            {
                Name = "Open Graves", Below = High, Color = GraveBlue,
                Line = "I have dug a grave for each of you. Lie down!",
                Every = 10500, Busy = 3800,
                Run = a =>
                {
                    a.Effect(EffectType.Earthquake, GraveDeep);
                    foreach (var p in a.Targets())
                    {
                        var at = Arena.P(p);
                        var across = a.AngleTo(at) + Math.PI / 2;
                        for (var k = -1; k <= 1; k++)
                        {
                            var grave = Arena.At(at, across, k * 1.7);
                            if (!a.Walkable(grave))
                                continue;
                            a.Later((k + 1) * 250, () => a.Blast(grave, 1.1, 1500, 1.2, GraveBlue,
                                landed: () => a.RingFrom(grave, Arena.Sig0, 6, a.RandomAngle())));
                        }
                    }
                },
            },
            // his lantern swung round: a beam of blinding spinners sweeping a full turn, ghosts
            // flying the other way, and blue fire striking down on every player twice
            new SoulPhase
            {
                Name = "Lantern Sweep", Below = Low, Color = GraveDeep,
                Line = "Hold still. I need the light to see where you will rest.",
                Every = 12000, Busy = 4800,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    var dir = a.Rng.Next(2) == 0 ? 1 : -1;
                    a.Gather(GraveBlue, 4);
                    a.Repeat(30, 130, i =>
                    {
                        var ang = start + dir * Arena.Deg(12 * i);
                        a.Shoot(Arena.Sig1, ang, 3, Arena.Deg(5));
                        a.Shoot(Arena.Sig0, ang + Math.PI);
                        if (i % 10 == 5)
                            foreach (var p in a.Targets())
                            {
                                a.Lightning(Arena.P(p), GraveBlue);
                                a.Blast(Arena.P(p), 1.4, 900, 1.1, GraveBlue);
                            }
                    }, 500);
                },
            },
        };

        private static SoulPhase[] Skuld() => new[]
        {
            // a dance of death: crosses flare in a ring round him and burst, each throwing four
            // ghostly crosses out, then a second ring between the first
            new SoulPhase
            {
                Name = "Danse Macabre", Below = High, Color = SkuldTeal,
                Line = "Dance, little heroes! The dead have waited so long for partners!",
                Every = 11000, Busy = 4000,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    for (var ring = 0; ring < 2; ring++)
                    {
                        var r = ring;
                        a.Later(r * 1600, () =>
                        {
                            for (var k = 0; k < 6; k++)
                            {
                                var at = a.At(start + (k + r * 0.5) * Math.PI / 3, 5.5);
                                if (!a.Walkable(at))
                                    continue;
                                a.Blast(at, 1.6, 1300, 1.3, SkuldTeal, landed: () => a.RingFrom(at, Arena.Sig0, 4, Math.PI / 4));
                            }
                        });
                    }
                },
            },
            // his requiem: the plague drawn in, a slow ring of giant ghosts, three arms of crosses
            // turning out after them, and the plague bursting under every player as the song ends
            new SoulPhase
            {
                Name = "Plague Requiem", Below = Low, Color = PlagueGreen,
                Line = "Sing with me! Sing your own requiem!",
                Every = 13000, Busy = 5000,
                Run = a =>
                {
                    a.Gather(PlagueGreen, 5);
                    a.Later(500, () => a.Ring(Arena.Sig1, 8, a.RandomAngle()));
                    var start = a.RandomAngle();
                    a.Repeat(18, 160, i => a.Shoot(Arena.Sig0, start + Arena.Deg(17 * i), 3, Math.PI * 2 / 3), 900);
                    a.Later(900 + 18 * 160, () =>
                    {
                        foreach (var p in a.Targets())
                            a.Blast(Arena.P(p), 2.0, 1400, 1.4, PlagueGreen, ConditionEffectIndex.Sick, 2500);
                    });
                },
            },
        };

        // --- The Elder Inner Sanctum ----------------------------------------------------------

        private const uint EsbenFrost = 0xFF8FD8FF, CornusBlue = 0xFF3A6CFF;

        private static SoulPhase[] Esben() => new[]
        {
            // the purifier crosses that once held the cornus asleep, drawn in frost round him: four
            // arms of slowing blasts land outward one after another, each throwing icicles out
            // across its arm, then the cross again, turned an eighth
            new SoulPhase
            {
                Name = "Frozen Crosses", Below = High, Color = EsbenFrost,
                Line = "Those crosses kept him asleep. Let me show you what they kept in!",
                Every = 11000, Busy = 4200,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    for (var turn = 0; turn < 2; turn++)
                        for (var step = 1; step <= 5; step++)
                        {
                            var angle0 = start + turn * Math.PI / 4;
                            var dist = step * 2.2;
                            a.Later(turn * 1900 + step * 220, () =>
                            {
                                for (var arm = 0; arm < 4; arm++)
                                {
                                    var angle = angle0 + arm * Math.PI / 2;
                                    var at = a.At(angle, dist);
                                    if (!a.Walkable(at))
                                        continue;
                                    a.Blast(at, 1.3, 1000, 1.2, EsbenFrost, ConditionEffectIndex.Slowed, 1200, landed: () =>
                                    {
                                        a.ShootFrom(at, Arena.Sig0, angle + Math.PI / 2);
                                        a.ShootFrom(at, Arena.Sig0, angle - Math.PI / 2);
                                    });
                                }
                            });
                        }
                },
            },
            // the cornus breathes through him: he hides in ice while a whiteout of frost orbs
            // spirals slowly out in three arms, and the ice comes down twice on every player
            new SoulPhase
            {
                Name = "Whiteout", Below = Low, Color = CornusBlue,
                Line = "I can't hold him... RUN!",
                Every = 13000, Busy = 4800,
                Run = a =>
                {
                    a.Shield(2500);
                    a.Gather(CornusBlue, 5);
                    var start = a.RandomAngle();
                    a.Repeat(16, 200, i => a.Shoot(Arena.Sig1, start + Arena.Deg(15 * i), 3, Math.PI * 2 / 3), 600);
                    for (var k = 0; k < 2; k++)
                        a.Later(800 + k * 1800, () =>
                        {
                            foreach (var p in a.Targets())
                            {
                                var at = Arena.P(p);
                                a.Throw(at, EsbenFrost);
                                a.Blast(at, 1.8, 1400, 1.3, CornusBlue, ConditionEffectIndex.Slowed, 2000);
                            }
                        });
                },
            },
        };

        // --- The Elder Ice Tomb ---------------------------------------------------------------

        private const uint WardenSteel = 0xFF9FC8FF, DawnLight = 0xFF8EFFC4, DuskViolet = 0xFFB07CFF, ReaverIce = 0xFF9FE8FF, ReaverRed = 0xFFFF5070;

        private static SoulPhase[] Kaldrun() => new[]
        {
            // the vault comes down round him in rings, from his feet to the thrones, each with a gap
            // that turns a little further on than the last one's
            new SoulPhase
            {
                Name = "Falling Vault", Below = High, Color = WardenSteel,
                Line = "I held this roof up for a thousand winters. No longer!",
                Every = 11500, Busy = 4200,
                Run = a =>
                {
                    var gap = a.RandomAngle();
                    var turn = Arena.Deg(a.Rng.Next(2) == 0 ? 38 : -38);
                    a.Effect(EffectType.Earthquake, WardenSteel);
                    for (var ring = 0; ring < 4; ring++)
                    {
                        var dist = 3 + ring * 2.7;
                        var open = gap + ring * turn;
                        var count = (int)(Math.PI * 2 * dist / 2.3);
                        a.Later(ring * 650, () =>
                        {
                            for (var i = 0; i < count; i++)
                            {
                                var off = Math.PI * 2 * i / count;
                                if (off * dist < 2.2 || (Math.PI * 2 - off) * dist < 2.2)
                                    continue;
                                var at = a.At(open + off, dist);
                                if (a.Walkable(at))
                                    a.Blast(at, 1.2, 1300, 1.2, WardenSteel, ConditionEffectIndex.Slowed, 1000);
                            }
                        });
                    }
                },
            },
            // rows of lances from one side of him, then the other, then the first again, a gap in each
            new SoulPhase
            {
                Name = "Wall of Lances", Below = Low, Color = WardenSteel,
                Line = "Shields! SHIELDS! The wall advances!",
                Every = 12500, Busy = 4600,
                Run = a =>
                {
                    a.Shield(2000);
                    a.Gather(WardenSteel, 4);
                    var target = a.Nearest();
                    var toward = target != null ? a.AngleTo(Arena.P(target)) : a.RandomAngle();
                    for (var k = 0; k < 3; k++)
                    {
                        var angle = toward + (k == 1 ? Math.PI : 0);
                        a.Later(900 + k * 1300, () => a.Wall(a.At(angle + Math.PI, 9), angle, 15, 1.25, Arena.Sig0, a.Gap(15, 3)));
                    }
                    a.Repeat(4, 900, i => a.Ring(Arena.Sig1, 10, Arena.Deg(18 * i)), 700);
                },
            },
        };

        private static SoulPhase[] Ysolde() => new[]
        {
            // a star falls on every player and two more beside them; each bursts into sparks
            new SoulPhase
            {
                Name = "Falling Stars", Below = High, Color = DawnLight,
                Line = "I have the stars still. All of them. Catch!",
                Every = 10500, Busy = 3800,
                Run = a =>
                {
                    for (var k = 0; k < 3; k++)
                        a.Later(k * 900, () =>
                        {
                            foreach (var p in a.Targets())
                            {
                                var side = a.RandomAngle();
                                var at = k == 0 ? Arena.P(p) : Arena.At(Arena.P(p), side, 2.4);
                                if (!a.Walkable(at))
                                    continue;
                                var c = k == 1 ? DuskViolet : DawnLight;
                                a.Throw(at, c);
                                a.Blast(at, 1.7, 1300, 1.2, c, landed: () => a.RingFrom(at, Arena.Sig0, 5, side));
                            }
                        });
                },
            },
            // the dark closes on everything far from her, then on everything near; frozen souls drift
            // out between the two
            new SoulPhase
            {
                Name = "Eclipse", Below = Low, Color = DuskViolet,
                Line = "Come close. Closer. No... AWAY from me!",
                Every = 13500, Busy = 5000,
                Run = a =>
                {
                    a.Gather(DuskViolet, 5);
                    const double cell = 2.3;
                    for (var beat = 0; beat < 2; beat++)
                    {
                        var far = beat == 0;
                        a.Later(beat * 2300, () =>
                        {
                            for (var gx = -4; gx <= 4; gx++)
                                for (var gy = -4; gy <= 4; gy++)
                                {
                                    var d = Math.Sqrt(gx * gx + gy * gy) * cell;
                                    if (far ? d < 4.4 || d > 9.4 : d > 4.8)
                                        continue;
                                    var at = new Position(a.Boss.X + (float)(gx * cell), a.Boss.Y + (float)(gy * cell));
                                    if (a.Walkable(at))
                                        a.Blast(at, cell * 0.62, 1900, 1.3, DuskViolet, ConditionEffectIndex.Darkness, 1500);
                                }
                        });
                    }
                    a.Repeat(3, 500, i => a.Ring(Arena.Sig1, 8, Arena.Deg(15 * i)), 2300);
                },
            },
        };

        private static SoulPhase[] Hrimgar() => new[]
        {
            // the pack that died with him: a ring of marks round each player, and from each, a moment
            // later, a hound's fangs at where they are
            new SoulPhase
            {
                Name = "Ghosts of the Pack", Below = High, Color = ReaverIce,
                Line = "They died with me. They hunt with me!",
                Every = 10500, Busy = 3600,
                Run = a =>
                {
                    for (var k = 0; k < 2; k++)
                        a.Later(k * 1600, () =>
                        {
                            foreach (var p in a.Targets())
                            {
                                var start = a.RandomAngle();
                                for (var i = 0; i < 3; i++)
                                {
                                    var from = Arena.At(Arena.P(p), start + i * Math.PI * 2 / 3, 6);
                                    if (!a.Walkable(from))
                                        continue;
                                    a.Mark(from, 0.9, 1100, ReaverIce);
                                    a.Later(1100 + i * 150, () => a.ShootFrom(from, Arena.Sig0, Arena.AngleBetween(from, Arena.P(p)), 3, Arena.Deg(12)));
                                }
                            }
                        });
                },
            },
            // the ice cracks away from him towards everyone and between them, and hail bursts out of
            // each crack's end
            new SoulPhase
            {
                Name = "Breaking Ice", Below = Low, Color = ReaverRed,
                Line = "RUN! Run, and hear it break behind you!",
                Every = 12500, Busy = 4600,
                Run = a =>
                {
                    a.Effect(EffectType.Earthquake, ReaverIce);
                    var target = a.Nearest();
                    var start = target != null ? a.AngleTo(Arena.P(target)) : a.RandomAngle();
                    for (var wave = 0; wave < 2; wave++)
                        for (var arm = 0; arm < 5; arm++)
                        {
                            var angle = start + arm * Math.PI * 2 / 5 + wave * Math.PI / 5;
                            for (var step = 1; step <= 6; step++)
                            {
                                var s = step;
                                var crooked = angle + (s % 2 == 0 ? 0.13 : -0.13);
                                a.Later(wave * 1700 + s * 170, () =>
                                {
                                    var at = a.At(crooked, 1 + s * 1.7);
                                    if (a.Walkable(at))
                                        a.Blast(at, 1.15, 1100, 1.2, ReaverIce, ConditionEffectIndex.Slowed, 1200,
                                            landed: s == 6 ? () => a.RingFrom(at, Arena.Sig1, 5, crooked) : null);
                                });
                            }
                        }
                },
            },
        };

        // --- The Elder Mad Lab ----------------------------------------------------------------

        private const uint AcidGreen = 0xFF8CE04A, GasRed = 0xFFE2485A, CoilBlue = 0xFF7FD4FF, VatPink = 0xFFF58ACF;

        private static SoulPhase[] DrTerrible() => new[]
        {
            // three lines of beakers wind out from him, each setting off the next, fumes out of every one
            new SoulPhase
            {
                Name = "Chain Reaction", Below = High, Color = AcidGreen,
                Line = "Death? A minor side effect. OBSERVE!",
                Every = 11000, Busy = 3900,
                Run = a =>
                {
                    var start = a.RandomAngle();
                    var turn = Arena.Deg(a.Rng.Next(2) == 0 ? 26 : -26);
                    for (var line = 0; line < 3; line++)
                        for (var step = 0; step < 6; step++)
                        {
                            var angle = start + line * Math.PI * 2 / 3 + step * turn;
                            var dist = 2 + step * 1.6;
                            a.Later(step * 300, () =>
                            {
                                var at = a.At(angle, dist);
                                if (!a.Walkable(at))
                                    return;
                                a.Throw(at, AcidGreen);
                                a.Blast(at, 1.4, 1300, 1.2, AcidGreen, ConditionEffectIndex.Sick, 2000,
                                    landed: () => a.RingFrom(at, Arena.Sig0, 3, angle));
                            });
                        }
                },
            },
            // four coils of soul-fire round him: the current runs along the square between them, then
            // corner to corner through him, then the square again
            new SoulPhase
            {
                Name = "Critical Mass", Below = Low, Color = GasRed,
                Line = "It's going critical! It's going BEAUTIFULLY critical!",
                Every = 13000, Busy = 5000,
                Run = a =>
                {
                    a.Shield(2000);
                    a.Gather(CoilBlue, 4);
                    var start = a.RandomAngle();
                    var coils = Enumerable.Range(0, 4).Select(k => a.At(start + k * Math.PI / 2, 6.5)).ToArray();
                    foreach (var c in coils)
                        a.Mark(c, 0.9, 5000, CoilBlue);
                    for (var beat = 0; beat < 3; beat++)
                    {
                        var across = beat == 1;
                        a.Later(500 + beat * 1500, () =>
                        {
                            for (var k = 0; k < (across ? 2 : 4); k++)
                                Current(a, coils[k], coils[(k + (across ? 2 : 1)) % 4], across ? GasRed : CoilBlue, 1.3);
                            foreach (var c in coils)
                                a.Lightning(c, CoilBlue);
                        });
                    }
                    a.Repeat(3, 1500, i => a.Ring(Arena.Sig1, 9, Arena.Deg(20 * i)), 1200);
                },
            },
        };

        // a line of blasts from one spot to another
        private static void Current(Arena a, Position from, Position to, uint color, double factor)
        {
            var length = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));
            var steps = (int)Math.Ceiling(length / 1.7);
            for (var i = 0; i <= steps; i++)
            {
                var at = new Position(from.X + (to.X - from.X) * i / steps, from.Y + (to.Y - from.Y) * i / steps);
                if (a.Walkable(at))
                    a.Blast(at, 1.0, 1300, factor, color);
            }
        }

        private static SoulPhase[] HorrificCreation() => new[]
        {
            // it grows: from three spots beside it, one of them towards the nearest player, each burst
            // buds two more further out, and those two each, the last throwing out what's left
            new SoulPhase
            {
                Name = "Wild Growth", Below = High, Color = VatPink,
                Line = "Me not dead! Me GROW!",
                Every = 11500, Busy = 4000,
                Run = a =>
                {
                    var target = a.Nearest();
                    var start = target != null ? a.AngleTo(Arena.P(target)) : a.RandomAngle();
                    for (var limb = 0; limb < 3; limb++)
                    {
                        var angle = start + limb * Math.PI * 2 / 3;
                        Bud(a, a.At(angle, 2.4), angle, 0);
                    }
                },
            },
            // the floor splits into lanes of current, five and the gaps between them, three times, a
            // third of a turn on each time
            new SoulPhase
            {
                Name = "Short Circuit", Below = Low, Color = CoilBlue,
                Line = "TOO MUCH LIGHTNING! ME... SHARE!",
                Every = 13000, Busy = 4800,
                Run = a =>
                {
                    const double gap = 3.8, along = 1.9;
                    a.Gather(CoilBlue, 4);
                    var start = a.RandomAngle();
                    for (var beat = 0; beat < 3; beat++)
                    {
                        var angle = start + beat * Math.PI / 3;
                        a.Later(beat * 1500, () =>
                        {
                            for (var lane = -2; lane <= 2; lane++)
                                for (var i = -4; i <= 4; i++)
                                {
                                    double across = lane * gap, on = i * along;
                                    if (across * across + on * on > 82)
                                        continue;
                                    var at = Arena.At(a.At(angle, on), angle + Math.PI / 2, across);
                                    if (a.Walkable(at))
                                        a.Blast(at, 1.05, 1300, 1.3, CoilBlue, ConditionEffectIndex.Slowed, 800);
                                }
                        });
                    }
                    a.Later(4300, () => a.Ring(Arena.Sig1, 12, start));
                },
            },
        };

        private static void Bud(Arena a, Position at, double angle, int age)
        {
            if (!a.Walkable(at))
                return;
            a.Blast(at, 1.5 - age * 0.15, 1100, 1.2, VatPink, landed: () =>
            {
                if (age == 2)
                {
                    a.ShootFrom(at, Arena.Sig0, angle, 2, Arena.Deg(40));
                    return;
                }
                foreach (var side in new[] { -1, 1 })
                {
                    var on = angle + side * Arena.Deg(38 - age * 8);
                    Bud(a, Arena.At(at, on, 2.9), on, age + 1);
                }
            });
        }
    }
}
