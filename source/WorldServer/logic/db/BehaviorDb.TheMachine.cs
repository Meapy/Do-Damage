using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;
using WorldServer.logic.transitions;
using Stage = WorldServer.core.worlds.impl.MachineWorld.Stage;

namespace WorldServer.logic
{
    // The Machine, from Exalted Sanctum (AGPL-3.0, as this repository): Null fights in five phases, and at 80,
    // 60, 40, 20 and 10% of his health steps out of sight; at the first four he calls one group of The Servers,
    // picked at random, and is back when the last of them falls. The world works the floor (MachineWorld). And
    // The Glitch, which shows up in the realms where an event fell and leaves the way in (RealmManager.Glitch.cs).
    partial class BehaviorDb
    {
        private static void MachStage(Entity h, Stage stage) => Machine.World(h)?.Reach(stage);

        private static IEnumerable<IntStep> MachStyle(int ms, string style) =>
            IntStep.At(ms, (h, t) => Interregnum.Style(h, style));

        private static IEnumerable<IntStep> MachCond(int ms, ConditionEffectIndex effect, bool on) =>
            IntStep.At(ms, (h, t) => Interregnum.SetCond(h, effect, on));

        private static IEnumerable<IntStep> MachSay(int ms, string text) =>
            IntStep.At(ms, (h, t) => Interregnum.Say(h, text));

        private static Position MachP(float x, float y) => new Position(x, y);

        private static void MachToMiddle(Entity h) => h.Move(Machine.Centre.X, Machine.Centre.Y);

        // ---- Null

        // the four corners he throws his spikes from, and the way each faces the middle
        private static readonly Position[] MachCorners = { MachP(48.5f, 32.5f), MachP(32.5f, 16.5f), MachP(16.5f, 32.5f), MachP(32.5f, 48.5f) };
        private static readonly double[] MachCornerFacing = { 180, 90, 0, 270 };

        // 11 s over and over: five rings of stars from the middle, out of sight to a corner, two lines of spikes
        // closing from the sides, and back
        private static State MachBreachLoop() =>
            new State("breach",
                new KeepHealth(0.8),
                new IntTimeline(11000,
                    IntStep.At(0, (h, t) =>
                    {
                        Interregnum.Style(h, "");
                        Interregnum.SetCond(h, ConditionEffectIndex.Invincible, false);
                        if (++Machine.Of(h).Loop == 0) Interregnum.SetCond(h, ConditionEffectIndex.Armored, true);
                    }),
                    IntStep.Every(0, 800, 5, (h, t, k) => Interregnum.Volley(h, t, 1, 15, 24, k % 2 == 0 ? 192 : 204)),
                    MachCond(2000, ConditionEffectIndex.Armored, false),
                    MachCond(3800, ConditionEffectIndex.Invincible, true),
                    MachStyle(3800, "SetAlt2"), MachStyle(4000, "SetAlt1"), MachStyle(4200, "SetAlt3"),
                    IntStep.At(4400, (h, t) =>
                    {
                        var c = Machine.Of(h).Corner = Interregnum.Rand.Next(4);
                        h.Move(MachCorners[c].X, MachCorners[c].Y);
                    }),
                    MachStyle(4600, "SetAlt1"), MachStyle(4800, "SetAlt2"),
                    IntStep.Every(5000, 400, 13, (h, t, k) =>
                    {
                        var face = MachCornerFacing[Machine.Of(h).Corner];
                        Interregnum.Volley(h, t, 0, 1, 0, face - 77 + 14 * k);
                        Interregnum.Volley(h, t, 0, 1, 0, face + 77 - 14 * k);
                    }),
                    MachStyle(5000, ""), MachCond(5000, ConditionEffectIndex.Invincible, false),
                    MachCond(9800, ConditionEffectIndex.Invincible, true),
                    MachStyle(9800, "SetAlt2"), MachStyle(10000, "SetAlt1"), MachStyle(10200, "SetAlt3"),
                    IntStep.At(10400, (h, t) => MachToMiddle(h)),
                    MachStyle(10600, "SetAlt1"), MachStyle(10800, "SetAlt2")
                    ),
                new IntWhen(h => Interregnum.HpShare(h) <= 0.8, "servers1")
                );

        // a mark of his health: out of sight in the middle, the floor whole again, and a call of The Servers
        private static State MachServers(string name, double mark, Stage stage, int index, string next) =>
            new State(name,
                new IntTimeline(0,
                    IntStep.At(0, (h, t) =>
                    {
                        Interregnum.SetCond(h, ConditionEffectIndex.Armored, false);
                        Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, false);
                        Interregnum.SetCond(h, ConditionEffectIndex.Invincible, true);
                        Interregnum.SetShare(h, mark);
                        Interregnum.Style(h, "SetAlt2");
                        MachFirewallsOff(h);
                        if (Machine.World(h) is not { } w) return;
                        w.Group = "";
                        w.Reach(stage);
                        w.FloorBack();
                    }),
                    MachStyle(200, "SetAlt1"), MachStyle(400, "SetAlt3"),
                    IntStep.At(600, (h, t) => MachToMiddle(h)),
                    IntStep.At(800, (h, t) => MachCall(h, index))
                    ),
                new IntWhen(h => Machine.World(h) is not { } w || w.Group != "" && !MachGroups[w.Group].Any(id => Machine.Server(h, id) != null), next)
                );

        internal static readonly string[][] MachCalls =
        {
            new[] { "USWest", "USNorthWest", "USSouth" }, new[] { "USMidWest", "EUWest", "USEast" }, new[] { "EUEast", "EUNorth" },
            new[] { "Asia", "Australia" }
        };

        internal static readonly Dictionary<string, string[]> MachGroups = new Dictionary<string, string[]>
        {
            { "USWest", new[] { "USWest", "USWest2", "USWest3" } }, { "USNorthWest", new[] { "USNorthWest", "USSouthWest" } },
            { "USSouth", new[] { "USSouth", "USSouth2", "USSouth3" } }, { "USMidWest", new[] { "USMidWest", "USMidWest2" } },
            { "EUWest", new[] { "EUWest", "EUWest2" } }, { "USEast", new[] { "USEast", "USEast2", "USEast3" } },
            { "EUEast", new[] { "EUEast", "EUSouth", "EUSouthWest" } }, { "EUNorth", new[] { "EUNorth", "EUNorth2" } },
            { "Asia", new[] { "AsiaEast", "AsiaSouthEast" } }, { "Australia", new[] { "Australia" } }
        };

        private static void MachCall(Entity h, int index)
        {
            if (Machine.World(h) is not { } w) return;
            var calls = MachCalls[index];
            var group = w.ForcedGroups.Count > 0 ? w.ForcedGroups.Dequeue() : calls[Interregnum.Rand.Next(calls.Length)];
            w.Group = MachGroups.ContainsKey(group) ? group : calls[0];
            foreach (var id in MachGroups[w.Group])
                if (Machine.Server(h, id) is { } e)
                {
                    Interregnum.Switch(e, "wake");
                    FightShots.Flash(e, 0x6DDBA8, 0.2f, 20);
                    Machine.Taunt(e);
                    Interregnum.Style(e, "");
                }
        }

        // ---- the firewalls

        private static readonly string[] MachSpawners = { "Firewall North Spawner", "Firewall South Spawner" };

        private static void MachFirewalls(Entity h, string state)
        {
            foreach (var e in MachSpawners.SelectMany(id => Interregnum.Alive(h, id)))
                Interregnum.Switch(e, state);
        }

        private static void MachFirewallsOff(Entity h)
        {
            if (MachSpawners.SelectMany(id => Interregnum.Alive(h, id)).Any(e => e.Size > 0))
                MachFirewalls(h, "shrink");
            foreach (var e in Interregnum.Alive(h, "Firewall"))
                h.World.LeaveWorld(e);
        }

        // a bomb at somebody: 60 through armour, Unstable
        private static void MachBomb(Entity h)
        {
            if (Interregnum.RandomPlayer(h) is not { } p) return;
            var at = MachP(p.X, p.Y);
            Interregnum.Throw(h, at, 3.3, 0xFF4040, 1000);
            h.World.StartNewTimer(1000, (w, t) =>
            {
                if (h.World == w && !h.Dead) Interregnum.Blast(h, at, 3.3f, 60, ConditionEffectIndex.Unstable, 1600, 0xFF4040, true);
            });
        }

        // how each of his phases opens: back into sight, his line, and hittable 3.4 s in
        private static IEnumerable<IntStep> MachPhaseOpen(Stage stage, string line) =>
            new[]
            {
                IntStep.At(0, (h, t) => MachStage(h, stage)), MachStyle(0, "SetAlt1"), MachStyle(200, "SetAlt2"), MachSay(400, line),
                IntStep.At(400, (h, t) =>
                {
                    Interregnum.Style(h, "");
                    Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                    Interregnum.SetCond(h, ConditionEffectIndex.Invincible, false);
                }),
                MachCond(3400, ConditionEffectIndex.Invulnerable, false)
            }.SelectMany(s => s);

        // it stops, can't be hurt for a moment, and throws a ring of everything
        private static State MachGlitchError(string name, string next) =>
            new State(name,
                new ConditionEffectBehavior(ConditionEffectIndex.Invulnerable),
                new IntTimeline(0,
                    IntStep.At(0, (h, t) => Glitch.Babble(h)),
                    IntStep.Every(0, 200, 9, (h, t, k) => Machine.Size(h, k % 2 == 0 ? 60 : 220)),
                    IntStep.At(1400, (h, t) => Interregnum.Volley(h, t, 1, 16, 22.5, 0)),
                    IntStep.At(1800, (h, t) =>
                    {
                        Machine.Size(h, Glitch.FullSize);
                        Interregnum.Volley(h, t, 0, 12, 30, 15);
                    })
                    ),
                new TimedTransition(2400, next)
                );

        private static State MachSpawner(double angle, int lag, int dir) =>
            new State(
                new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                new State("idle"),
                new State("fire",
                    new IntTimeline(0,
                        IntStep.At(lag, (h, t) => Machine.Size(h, 40)),
                        IntStep.At(lag + 200, (h, t) => Machine.Size(h, 80)),
                        IntStep.At(lag + 400, (h, t) => Machine.Size(h, 110))
                        ),
                    new IntEvery(lag + 600, 200, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, angle)),
                    new IntEvery(lag + 600, 2200, (h, t, k) =>
                    {
                        if (Interregnum.SpawnAt(h, "Firewall", h.X, h.Y) is { } f) Machine.Of(f).Dir = dir;
                    })
                    ),
                new State("shrink",
                    new IntTimeline(0,
                        IntStep.At(lag + 200, (h, t) => Machine.Size(h, 69)),
                        IntStep.At(lag + 400, (h, t) => Machine.Size(h, 28)),
                        IntStep.At(lag + 600, (h, t) => Machine.Size(h, 0))
                        ),
                    new TimedTransition(lag + 800, "idle")
                    )
                );

        private static void MachRifts(Entity h, int picture)
        {
            foreach (var e in Machine.Things(h, "Dimensional Rift"))
                Interregnum.Style(e, "SetAlt" + picture);
        }

        // two out of each of two rifts (0 north, 1 west, 2 south, 3 east)
        private static void MachRiftSpawns(Entity h, int a, int b)
        {
            if (Machine.World(h) == null) return;
            foreach (var i in new[] { a, a, b, b })
                Interregnum.SpawnAt(h, "Rift Spawn", MachineWorld.Rifts[i].X, MachineWorld.Rifts[i].Y);
        }

        private static void MachAimed(Entity h, TickTime t, int id, int count, double gap)
        {
            if (Machine.Target(h) is { } p)
                Interregnum.Volley(h, t, id, count, gap, Interregnum.AngleTo(h, p) - gap * (count - 1) / 2);
        }

        // Australia's grenade: the first from itself, each next from where the last came down
        private static void MachGrenade(Entity h)
        {
            if (Machine.Target(h) is not { } p) return;
            var memory = Machine.Of(h);
            var from = memory.Leap is { } last ? Interregnum.SpawnAt(h, "Australia Leap", last.X, last.Y) : null;
            var at = MachP(p.X, p.Y);
            memory.Leap = at;
            Interregnum.Throw(from ?? h, at, 3, 0xFF4040, 1200);
            h.World.StartNewTimer(1200, (w, t) =>
            {
                if (h.World == w && !h.Dead) Interregnum.Blast(h, at, 3, 110, ConditionEffectIndex.Unstable, 2200, 0xFF4040, true);
                if (from is { Dead: false }) w.LeaveWorld(from);
            });
        }

        private static State MachServer(Position place, params IStateChildren[] fight) =>
            new State(
                new ScaleHP2(20),
                new State("dormant",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new IntTimeline(0, MachStyle(0, "SetAlt1"))
                    ),
                new State("wake",
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new MachineGoTo((h, ms) => ms > 200 ? place : null, 8.5),
                    new TimedTransition(4000, "fight")
                    ),
                new State("fight", fight)
                );

        private static readonly Position[] MachTriangleCorners = { MachP(32.5f, 25.5f), MachP(38.5f, 36.5f), MachP(26.5f, 36.5f) };
        private static readonly double[] MachTriangleSides = { 60, 180, 300 };

        private static IStateChildren[] MachTriangle(int first)
        {
            int Corner(Entity h) => Machine.Of(h).Side < 0 ? first : Machine.Of(h).Side;
            return new IStateChildren[]
            {
                new IntTimeline(2800,
                    IntStep.Every(0, 200, 9, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, MachTriangleSides[Corner(h)])),
                    IntStep.Every(0, 400, 5, (h, t, k) => MachAimed(h, t, 1, 1, 0)),
                    IntStep.At(1800, (h, t) => Machine.Of(h).Side = (Corner(h) + 1) % 3)
                    ),
                new MachineGoTo((h, ms) => MachTriangleCorners[Corner(h)], 12.5)
            };
        }

        private static IStateChildren[] MachMidWest(int turn) =>
            new IStateChildren[]
            {
                new IntTimeline(8000, IntStep.Every(turn, 200, 20, (h, t, k) => Interregnum.Volley(h, t, 0, 4, 90, 180 + 30 * (k % 3)))),
                new MachineWander(5, 3, (h, ms) => ms % 8000 < turn || ms % 8000 >= turn + 4000)
            };

        private static IStateChildren[] MachAsia() =>
            new IStateChildren[]
            {
                new IntEvery(0, 200, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, Machine.Heading(h))),
                new MachineSteer(5, 36, Machine.Target, 0, 200)
            };

        private static IStateChildren[] MachEdgeRunner() =>
            new IStateChildren[]
            {
                new MachineOrbit(13, 6),
                new IntEvery(0, 200, (h, t, k) => Interregnum.Volley(h, t, 1, 1, 0, 0)),
                new IntEvery(0, 400, (h, t, k) =>
                    Interregnum.Volley(h, t, 0, 1, 0, Math.Atan2(Machine.Centre.Y - h.Y, Machine.Centre.X - h.X) * 180 / Math.PI))
            };

        private static IStateChildren[] MachRotor(int lag) =>
            new IStateChildren[]
            {
                new MachineOrbit(8, 4.5, 200),
                new IntTimeline(6000,
                    IntStep.At(lag, (h, t) => Interregnum.Volley(h, t, 0, 12, 30, 270)),
                    IntStep.At(lag + 600, (h, t) => Interregnum.Volley(h, t, 1, 12, 30, 270)),
                    IntStep.At(lag + 1000, (h, t) => Interregnum.Volley(h, t, 0, 12, 30, 225)),
                    IntStep.At(lag + 1600, (h, t) => Interregnum.Volley(h, t, 1, 12, 30, 225)))
            };

        // a run meets nine or ten servers: about one in five sees one of the abilities
        private static MobDrops MachServerLoot() =>
            new Threshold(0.01,
                new TierLoot(5, ItemType.Ability, 0.02),
                new ItemLoot("Server Heart", 0.05),
                new ItemLoot("Mirror Cloak", 0.0015),
                new ItemLoot("Archerang", 0.0015),
                new ItemLoot("Spelling Spell", 0.0015),
                new ItemLoot("Tome of Moral Support", 0.0015),
                new ItemLoot("Challenger Helm", 0.0015),
                new ItemLoot("Shield of Pogmur", 0.0015),
                new ItemLoot("Seal of Eternal Life", 0.0015),
                new ItemLoot("Epiphany Skull", 0.0015),
                new ItemLoot("Helium Trap", 0.0015),
                new ItemLoot("Karma Orb", 0.0015),
                new ItemLoot("Honey Scepter Supreme", 0.0015),
                new ItemLoot("Unshuriken", 0.0015),
                new ItemLoot("NSFWakizashi", 0.0015));

        private _ TheMachineFight = () => Behav()
            .Init("Null",
                new State(
                    new ScaleHP2(20),
                    new State("waiting",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new State("empty",
                            new IntWhen(h => h.World.Players.Count > 0, "notices")
                            ),
                        new State("notices",
                            new TimedTransition(4400, "line")
                            )
                        ),
                    new State("line",
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) =>
                            {
                                MachStage(h, Stage.Breach);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invincible, true);
                            }),
                            MachStyle(0, "SetAlt3"),
                            MachSay(0, "A breach? This can't be right. You must leave this place at once!"),
                            MachStyle(3000, "SetAlt1"), MachStyle(3400, "SetAlt2"), MachStyle(3800, ""),
                            IntStep.At(3800, (h, t) => FightShots.Flash(h, 0xFF0000, 0.2f, 10))
                            ),
                        new TimedTransition(5800, "breach")
                        ),
                    MachBreachLoop(),
                    MachServers("servers1", 0.8, Stage.Servers1, 0, "firewalls"),

                    // the edge of the floor turns to Exposed Code, firewalls sweep in from both sides, and he
                    // circles 4 tiles out throwing a bomb a second
                    new State("firewalls",
                        new KeepHealth(0.6),
                        new IntTimeline(0,
                            MachPhaseOpen(Stage.Firewalls, "Enable the firewalls!"),
                            IntStep.At(400, (h, t) => Machine.World(h)?.Expose()),
                            IntStep.At(600, (h, t) => MachFirewalls(h, "fire"))
                            ),
                        new IntEvery(400, 1000, (h, t, k) => MachBomb(h)),
                        new MachineOrbit(4, 5.5, 600),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.6, "servers2")
                        ),
                    MachServers("servers2", 0.6, Stage.Servers2, 1, "disconnect"),

                    // a quarter of the room at a time goes, and he comes shaking after the nearest player with one
                    // more fan of shields each volley, 1 to 8
                    new State("disconnect",
                        new KeepHealth(0.4),
                        new IntTimeline(0, MachPhaseOpen(Stage.Disconnect, "Prepare to feel the DISCONNECT between our realities!")),
                        new IntEvery(600, 4200, (h, t, k) => Machine.World(h)?.Disconnect(false)),
                        new IntEvery(1000, 1200, (h, t, k) =>
                        {
                            var p = Machine.Target(h);
                            var n = k % 8 + 1;
                            var aim = p != null ? Interregnum.AngleTo(h, p) : 0;
                            for (var id = 2; id <= 6; id++) Interregnum.Volley(h, t, id, n, 40, aim - 20 * (n - 1));
                        }),
                        new MachineJitter(),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.4, "servers3")
                        ),
                    MachServers("servers3", 0.4, Stage.Servers3, 2, "crash"),

                    // firewalls and quarters (of the inner rectangle) together, three orbs turning out of the middle
                    new State("crash",
                        new KeepHealth(0.2),
                        new IntTimeline(0,
                            MachPhaseOpen(Stage.Crash, "I hope you're ready to crash and burn!"),
                            IntStep.At(400, (h, t) => Machine.World(h)?.Expose()),
                            IntStep.At(600, (h, t) => MachFirewalls(h, "fire"))
                            ),
                        new IntEvery(1200, 1200, (h, t, k) => Interregnum.Volley(h, t, 7, 3, 120, 20 + 50 * k)),
                        new IntEvery(3600, 6000, (h, t, k) => Machine.World(h)?.Disconnect(true)),
                        new MachineOrbit(1.7, 4, 600),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.2, "servers4")
                        ),
                    MachServers("servers4", 0.2, Stage.Servers4, 3, "crashing"),

                    // five streams of spinners winding one way for 3.2 s, then back
                    new State("crashing",
                        new KeepHealth(0.1),
                        new IntTimeline(0, MachPhaseOpen(Stage.Crashing, "The system is crashing!")),
                        new IntEvery(1600, 200, (h, t, k) => Interregnum.Volley(h, t, 8, 5, 72, 8 + 8 * (k % 32 <= 16 ? k % 32 : 32 - k % 32))),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.1, "reboot")
                        ),

                    // the end of him: rifts open on other places, what's in them gets out, and everything reboots
                    new State("reboot",
                        new IntTimeline(0,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetShare(h, 0.1);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invincible, true);
                                MachStage(h, Stage.Reboot);
                            }),
                            MachSay(0, "These dimensions were not meant to meet! What have you done?!"),
                            IntStep.Every(200, 400, 5, (h, t, k) => MachRifts(h, k + 1)),
                            IntStep.Every(1600, 400, 15, (h, t, k) => MachRiftSpawns(h, 2, 3)),
                            IntStep.Every(1800, 400, 15, (h, t, k) => MachRiftSpawns(h, 0, 1)),
                            MachSay(7000, "REBOOT!"),
                            IntStep.At(7000, (h, t) => Machine.World(h)?.RebootFlash()),
                            IntStep.Every(8600, 200, 5, (h, t, k) => MachRifts(h, 4 - k)),
                            MachStyle(8600, "SetAlt2"), MachStyle(9000, "SetAlt1"), MachStyle(9400, "SetAlt3"),
                            IntStep.At(9400, (h, t) =>
                            {
                                foreach (var e in Machine.Things(h, "Rift Spawn")) h.World.LeaveWorld(e);
                            })
                            ),
                        new TimedTransition(10000, "dead")
                        ),
                    new State("dead",
                        new IntTimeline(0, IntStep.At(0, (h, t) =>
                        {
                            MachStage(h, Stage.Done);
                            foreach (var e in MachSpawners.SelectMany(id => Interregnum.Alive(h, id))) h.World.LeaveWorld(e);
                        })),
                        new Suicide()
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Server Heart", 0.5),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Potion of Mana", 0.5),
                    new ItemLoot("Potion of Dexterity", 0.75),
                    new ItemLoot("Potion of Wisdom", 0.75),
                    new TierLoot(12, ItemType.Weapon, 0.06), new TierLoot(13, ItemType.Weapon, 0.03),
                    new TierLoot(13, ItemType.Armor, 0.06), new TierLoot(14, ItemType.Armor, 0.02),
                    new TierLoot(6, ItemType.Ability, 0.06), new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Small Futuristic Cloth", 0.05),
                    new ItemLoot("Large Futuristic Cloth", 0.03),
                    new ItemLoot("Mister Mango", 0.01),
                    new ItemLoot("Butter Bow", 0.01),
                    new ItemLoot("Caduceus of Current Craziness", 0.01),
                    new ItemLoot("K.I.D.D. Force", 0.01),
                    new ItemLoot("MMace MMurderer", 0.01),
                    new ItemLoot("Blade of Ages", 0.01),
                    new ItemLoot("Omni-Impotence Ring", 0.008),
                    new ItemLoot("Brilliance Bow", 0.006),
                    new ItemLoot("Quintessential Quiver", 0.006),
                    new ItemLoot("Luxurious Leather", 0.006),
                    new ItemLoot("Regal Ring", 0.006),
                    new ItemLoot("The Machine Key", 0.02))
            )

            // they grow, throw shockwaves across the room and send a firewall along their side every 2.2 s
            .Init("Firewall North Spawner", MachSpawner(90, 0, -1))
            .Init("Firewall South Spawner", MachSpawner(270, 200, 1))

            .Init("Firewall",
                new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                    new State("go",
                        new IntEvery(0, 200, (h, t, k) => Interregnum.Volley(h, t, 0, 2, 180, 90)),
                        new MachineGoTo((h, ms) => ms > 200 ? MachP(Machine.Of(h).Dir < 0 ? 10 : 55, h.Y) : null, 4.5),
                        new TimedTransition(5000, "gone")
                        ),
                    new State("gone", new Decay(0))
                    )
            )

            .Init("Rift Spawn", new State(new MachineRiftWalk()))

            // ---- The Servers: each asleep on its spot until its group is called, then to its place, and 4 s after
            // the call the fight

            // a triangle, one a corner: a line of pellets along the side each will take, then on to the next
            .Init("USWest", MachServer(MachP(32.5f, 25.5f), MachTriangle(0)), MachServerLoot())
            .Init("USWest3", MachServer(MachP(38.5f, 36.5f), MachTriangle(1)), MachServerLoot())
            .Init("USWest2", MachServer(MachP(26.5f, 36.5f), MachTriangle(2)), MachServerLoot())

            // turn about, one stands and turns a cross of spikes while the other wanders
            .Init("USMidWest", MachServer(MachP(35.5f, 32.5f), MachMidWest(0)), MachServerLoot())
            .Init("USMidWest2", MachServer(MachP(29.5f, 32.5f), MachMidWest(4000)), MachServerLoot())

            // a snake after the nearest player, only its tail open
            .Init("EUEast", MachServer(MachP(35.5f, 32.5f),
                new IntEvery(200, 400, (h, t, k) => Interregnum.Volley(h, t, 0, 5, 15, Machine.Heading(h) - 30)),
                new MachineSteer(5, 29, Machine.Target, 0, 200, h => Machine.Server(h, "EUSouth") != null ? 29 : 58),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUSouth") != null)), MachServerLoot())
            .Init("EUSouth", MachServer(MachP(32.1f, 33f),
                new MachineSteer(4.5, 360, h => Machine.Server(h, "EUEast") ?? Machine.Target(h), 1, 200),
                new IntEvery(200, 1000, (h, t, k) => Interregnum.Volley(h, t, 0, 2, 180, Machine.Heading(h) - 90)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUSouthWest") != null)), MachServerLoot())
            .Init("EUSouthWest", MachServer(MachP(29.5f, 32.5f),
                new MachineSteer(4, 360, h => Machine.Server(h, "EUSouth") ?? Machine.Server(h, "EUEast") ?? Machine.Target(h), 1, 200),
                new IntEvery(200, 200, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, Machine.Heading(h)))), MachServerLoot())

            // two hunters from the two ends of the room, spinners left all along their way
            .Init("AsiaSouthEast", MachServer(MachP(17.5f, 32.5f), MachAsia()),
                new Threshold(0.01, new ItemLoot("Luxurious Leather", 0.02), new ItemLoot("Server Heart", 0.1)))
            .Init("AsiaEast", MachServer(MachP(47.5f, 32.5f), MachAsia()),
                new Threshold(0.01, new ItemLoot("Regal Ring", 0.02), new ItemLoot("Server Heart", 0.1)))

            // round the edge, paralyzing spinners left behind, missiles into the middle
            .Init("USNorthWest", MachServer(MachP(19.5f, 32.5f), MachEdgeRunner()), MachServerLoot())
            .Init("USSouthWest", MachServer(MachP(45.5f, 32.5f), MachEdgeRunner()), MachServerLoot())

            // three rings round the middle, the outermost open first
            .Init("USSouth", MachServer(MachP(35.5f, 32.5f),
                new MachineOrbit(6, 8, 200),
                new IntEvery(0, 600, (h, t, k) => MachAimed(h, t, 0, 1, 0))), MachServerLoot())
            .Init("USSouth2", MachServer(MachP(29.5f, 32.5f),
                new MachineOrbit(3.3, 6.5, 200, -1),
                new IntEvery(0, 1600, (h, t, k) => MachAimed(h, t, 0, 3, 15)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "USSouth") != null)), MachServerLoot())
            .Init("USSouth3", MachServer(MachP(32.5f, 32.5f),
                new MachineOrbit(1.3, 4, 200),
                new IntEvery(0, 2200, (h, t, k) => Interregnum.Volley(h, t, 0, 6, 60, 270)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "USSouth2") != null)), MachServerLoot())

            // one hops round its prey with waves to either side; the other charges, a blast round it all the time
            .Init("EUWest", MachServer(MachP(35.5f, 32.5f),
                new MachineHopper(5, 4.4),
                new IntEvery(1400, 1400, (h, t, k) =>
                {
                    if (Machine.Target(h) is not { } p) return;
                    var first = Interregnum.AngleTo(h, p) + (Interregnum.Rand.Next(2) == 0 ? -20 : 20) - 30;
                    Interregnum.Volley(h, t, 0, 4, 20, first);
                })), MachServerLoot())
            .Init("EUWest2", MachServer(MachP(29.5f, 32.5f),
                new MachineHopper(5, 4.4, 9, 2000),
                new IntEvery(0, 400, (h, t, k) => Interregnum.Blast(h, MachP(h.X, h.Y), 2, 110, ConditionEffectIndex.Nothing, 0, 0xFF4040))), MachServerLoot())

            // three on a wheel, each its rings of blasts and missiles in turn
            .Init("USEast", MachServer(MachP(32.5f, 20.5f), MachRotor(4000)), MachServerLoot())
            .Init("USEast2", MachServer(MachP(23.5f, 38.5f), MachRotor(2000)), MachServerLoot())
            .Init("USEast3", MachServer(MachP(41.5f, 38.5f), MachRotor(0)), MachServerLoot())

            // four streams winding out of the middle, and one flying petals round it, which is open first
            .Init("EUNorth", MachServer(MachP(32.5f, 32.5f),
                new IntEvery(0, 200, (h, t, k) =>
                {
                    Interregnum.Volley(h, t, 0, 2, 180, 103 + 14 * k);
                    Interregnum.Volley(h, t, 0, 2, 180, 77 - 14 * k);
                }),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUNorth2") != null)), MachServerLoot())
            .Init("EUNorth2", MachServer(MachP(32.5f, 25.5f),
                new MachinePath(),
                new IntEvery(0, 600, (h, t, k) => MachAimed(h, t, 0, 1, 0))), MachServerLoot())

            // alone and upside down: it whirls in the middle, rings of shields round it, and a grenade that leaps on
            // from where it last fell
            .Init("Australia", MachServer(MachP(32.5f, 32.5f),
                new MachineSpin(1.365, 0.565, 4000, 280, 8, 200),
                new IntEvery(200, 800, (h, t, k) => Interregnum.Volley(h, t, 0, 15, 24, 282)),
                new IntEvery(0, 1000, (h, t, k) => MachGrenade(h))),
                new Threshold(0.01, new ItemLoot("Luxurious Leather", 0.02), new ItemLoot("Regal Ring", 0.02), new ItemLoot("Server Heart", 0.1)))

            // ---- The Glitch: it grows out of nothing, jumps about, leaves patches of nothing that burst, and the
            // more it's hurt the worse it gets
            .Init("The Glitch",
                new State(
                    new Glitch(),
                    new DropPortalOnDeath("The Machine Portal", 1.0, xAdjustment: 2),
                    new State("arrives",
                        new ConditionEffectBehavior(ConditionEffectIndex.Invincible),
                        new IntTimeline(0,
                            IntStep.Every(0, 100, 16, (h, t, k) => Machine.Size(h, k % 3 == 2 ? 10 * k : 11 * k)),
                            IntStep.At(700, (h, t) => Interregnum.Say(h, "404: REALM NOT FOUND")),
                            IntStep.At(1600, (h, t) => Machine.Size(h, Glitch.FullSize))
                            ),
                        new TimedTransition(2500, "whole")
                        ),
                    new State("whole",
                        new HpLessTransition(0.66, "error1"),
                        new State("jumps", new GlitchHop(2600, 10, 3), new TimedTransition(9000, "patches")),
                        new State("patches",
                            new GlitchPatches(1100, 2),
                            new IntEvery(600, 900, (h, t, k) => Interregnum.Volley(h, t, 0, 4, 90, 25 * k)),
                            new TimedTransition(6500, "jumps")
                            )
                        ),
                    MachGlitchError("error1", "broken"),
                    new State("broken",
                        new HpLessTransition(0.33, "error2"),
                        new State("jumps2", new GlitchHop(2200, 12, 3), new GlitchPatches(2400, 1), new TimedTransition(9000, "patches2")),
                        new State("patches2",
                            new GlitchPatches(1000, 5, rows: true),
                            new IntEvery(600, 700, (h, t, k) => Interregnum.Volley(h, t, 0, 4, 90, 25 * k)),
                            new TimedTransition(6500, "jumps2")
                            )
                        ),
                    MachGlitchError("error2", "corrupt"),
                    new State("corrupt",
                        new Flash(0xFF40E0, 0.4, 6),
                        new GlitchHop(1900, 14, 5),
                        new GlitchPatches(1600, 5, rows: true),
                        new IntEvery(3000, 6000, (h, t, k) => Glitch.Babble(h))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Dexterity", 1),
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Potion of Mana", 0.2),
                    new ItemLoot("Server Heart", 0.25),
                    new TierLoot(11, ItemType.Weapon, 0.1), new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.08), new TierLoot(13, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ability, 0.1), new TierLoot(5, ItemType.Ring, 0.1),
                    new ItemLoot("Small Futuristic Cloth", 0.03),
                    new ItemLoot("The Machine Key", 0.01))
            );
    }
}
