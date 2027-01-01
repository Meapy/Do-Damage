using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using Shared.terrain.rooms;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.utils;

// The Void's fights, from Exalted Sanctum's TheVoid.cs (AGPL-3.0, as this repository); BehaviorDb.Void.cs gives them to their
// monsters, with what the Entity drops, and VoidWorld owns the floor. Angles are degrees, 0 east and 90 south; each time is the
// original's. The Elder versions bring the Elder helpers and attack a third more often.
namespace WorldServer.logic.behaviors
{
    internal static class Abyss
    {
        public const string Fragment = "LH Void Fragment", Shade = "LH Void Shade", Greater = "LH Greater Void Shade";
        public const int FlightMs = 1600;
        private const uint Violet = 0x6A2BD9;

        private static IEnumerable<Player> Seen(Entity host, double reach) =>
            host.World == null ? Enumerable.Empty<Player>()
                : host.World.Players.Values.Where(p => !p.HasConditionEffect(ConditionEffectIndex.Invisible) && p.DistTo(host) <= reach);

        public static Player Nearest(Entity host, double reach) => Seen(host, reach).OrderBy(p => p.DistTo(host)).FirstOrDefault();

        /// <summary>The way to one of the players, whichever: no volley is the nearest one's alone.</summary>
        public static double? Aim(Entity host)
        {
            var all = Seen(host, 40).ToList();
            return all.Count == 0 ? null : Interregnum.AngleTo(host, all[Interregnum.Rand.Next(all.Count)]);
        }

        public static void Say(Entity host, string text)
        {
            FightShots.Say(host, text);
            (host.World as VoidWorld)?.Log($"{host.ObjectDesc.IdName}: {text}");
        }

        /// <summary>A minion, or a copy: it carries nothing and is worth nothing.</summary>
        public static Entity Bring(World w, Entity host, string id, double x, double y)
        {
            var e = Entity.Resolve(w.GameServer, Marble.Id(host, id));
            e.Move((float)x, (float)y);
            e.SpawnedByBehavior = e.GivesNoXp = true;
            w.EnterWorld(e);
            return e;
        }

        public static void Throw(Entity host, string id, double x, double y)
        {
            if (host.World == null)
                return;
            Interregnum.ThrowObject(host, new Position((float)x, (float)y), 0.8, Marble.Id(host, id), Violet, FlightMs);
            host.World.StartNewTimer(FlightMs, (w, t) =>
            {
                if (w is not VoidWorld { Copies.Sink: true })
                    Bring(w, host, id, x, y);
            });
        }

        /// <summary>Thrown at the nearest player, or four tiles toward the middle.</summary>
        public static void ThrowAtNearest(Entity host, string id)
        {
            if (Nearest(host, 12) is { } p)
            {
                Throw(host, id, p.X, p.Y);
                return;
            }
            if (host.World is not VoidWorld w)
                return;
            var a = Math.Atan2(w.MidY - host.Y, w.MidX - host.X);
            Throw(host, id, host.X + 4 * Math.Cos(a), host.Y + 4 * Math.Sin(a));
        }

        public static IEnumerable<Enemy> Minions(World w) =>
            w.Enemies.Values.Where(e => !FightShots.Gone(e) && Plain(e) is Fragment or Shade or Greater);

        private static string Plain(Entity e)
        {
            var id = e.ObjectDesc?.IdName ?? "";
            return id.StartsWith("Elder ") ? id.Substring(6) : id;
        }

        /// <summary>Down into the evil: gone from sight 1.2 s on.</summary>
        public static void Sink(Entity host, int ms)
        {
            if (ms >= 0)
                host.Look(ms < 200 ? "SetAlt26" : ms < 400 ? "SetAlt27" : ms < 600 ? "SetAlt28" : ms < 800 ? "SetAlt29" : ms < 1200 ? "SetAlt18" : "SetAlt30");
        }

        public const int RiseMs = 1600;

        /// <summary>Up out of it.</summary>
        public static void Rise(Entity host, int ms)
        {
            if (ms >= 0)
                host.Look(ms >= RiseMs ? "" : "SetAlt" + (18 + ms / 200));
        }

        public static bool At(Entity host, double x, double y, double within = 0.05)
        {
            double dx = x - host.X, dy = y - host.Y;
            return dx * dx + dy * dy <= within * within;
        }

        public static bool Every(ref int clock, int period, int dt)
        {
            clock -= dt;
            if (clock > 0)
                return false;
            clock += period;
            return true;
        }
    }

    /// <summary>
    /// The Void Entity. It waits unseen on the platform's north rim, rises, and circles the platform clockwise, faster as its health
    /// falls (at 85, 70, 55, 40 and 25%), one of nine attacks at a time. From 85% Fragments run in from the four corners; at 70% a
    /// river cuts the platform in two and at 40% another in four; from 55% it throws a Fragment at someone every five seconds. Past a
    /// river's end it may go under and come up in the middle for 18 volleys of lasers or vortexes. A ring of the platform goes under
    /// every 75.6 seconds, and after the fifth all of it. At 10% "ALL NOW ENDS!": healed to 20%, it goes to the middle, attacks four
    /// times, and sends out its four copies (<see cref="VoidCopyFight"/>). Once each is down to half its health it rises for the
    /// last time, open for ten seconds in every twenty; at 10% it goes through five other bosses' looks and floors down to a small
    /// flame, which dies. The Elder one has one more phase before that, the Singularity, from 10% to 3%.
    /// Outside the Void (the Arena) it only circles and attacks, from its first health to its last. Raised by a relic it fights the
    /// whole fight again, without the wait.
    /// </summary>
    internal sealed class VoidEntityFight : Behavior
    {
        internal static readonly double[] Marks = { 0.85, 0.70, 0.55, 0.40, 0.25, 0.10 };
        // tiles a second, before the first mark and after each
        private static readonly double[] Speeds = { 5, 6, 7, 8, 9, 12.5, 12.5 };
        private const double HealedTo = 0.20, LastMark = 0.10, ElderLastMark = 0.03;
        // one of each, at random
        private static readonly string[][] Lines =
        {
            new[] { "The essence of time favors me!", "My strength cannot be comprehended by mortal minds!" },
            new[] { "My army will put an end to your meaningless lives.", "Spirits of transgression, I command you to swarm these blights!" },
            new[] { "Feel the might of darkness!", "The anguish you feel is the wrath of your own creation!" },
            new[] { "You will pay for freeing the Marble Colossus!", "The likes of Esben and the Forgotten King were expendable vessels, just as you shall be!" },
            new[] { "Experience the pain of sin!", "Yes, become one with the void!" },
            new[] { "I have fed off the sorrow and hatred of the lost souls... AND I WILL FEED AGAIN!", "HA HA HA! You shall be enveloped by darkness!" },
            new[] { "ALL NOW ENDS!" }
        };
        private const int PatternMs = 10040, PatternGap = 1210, AfterLine = 1400, ThrowEvery = 5010, ShrinkEvery = 75600;
        private const int CornerEvery = 2200, CornerCap = 8, PatternCount = 9;
        private const double ArenaOrbit = 7;
        private static readonly double[] EndsTwo = { -90.0, 90 }, EndsFour = { -90.0, 0, 90, 180 };
        // where the Fragments come from, two at each in turn, and where the Shades land in the last phases
        private static readonly (int x, int y)[] Corners = { (21, 21), (-21, 21), (-21, -21), (21, -21) };
        private static readonly (double x, double y)[] Diagonals = { (9.9, 9.9), (-9.9, 9.9), (-9.9, -9.9), (9.9, -9.9) };

        private enum Phase { Hidden, Orbit, ToMiddle, Middle, FromMiddle, Ending, Sinking, Rising, Survival, Copies, Final, Singularity, Dying, Flame }

        private sealed class Fight
        {
            public Phase Phase = Phase.Hidden;
            public int Ms, Total;
            public bool Started, Raised, Alone;
            /// <summary>The marks passed: -1 none yet.</summary>
            public int Stage = -1;
            public float Cx, Cy;
            public double Angle = -Math.PI / 2, Radius;
            public int Pattern = -1, PatternAt, Wait = -1, LastPattern = -1, Step, C0, C1;
            public double Sweep;
            public int ThrowWait = -1, ShrinkMs = -1, CornerWait = -1, Cornered;
            /// <summary>The river's end it went under at.</summary>
            public double Entry, End;
            public int Attack = -1, LastAttack = -1, AttackMs, Volley, Blue, Arrived = -1;
            /// <summary>When the last copy went down, in the copies' phase.</summary>
            public int DownAt = -1, NextShade, NextGreater;
            public readonly List<Entity> Copies = new List<Entity>();
            public readonly List<(int at, Action act)> Later = new List<(int, Action)>();
            public double FlameX, FlameY;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var w = host.World as VoidWorld;
            var f = new Fight { Alone = w == null, Cx = w?.MidX ?? host.X, Cy = w?.MidY ?? host.Y, Raised = (host as Enemy)?.Empowered != null };
            state = f;
            host.SetCondition(ConditionEffectIndex.ArmorBrokenImmune, true);
            FightShots.Invincible(host, true);
            host.Look("SetAlt30");
            if (f.Alone || f.Raised)
                f.Started = true;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy e || host.World == null)
                return;
            var w = host.World as VoidWorld;
            var dt = time.ElapsedMsDelta;
            if (!f.Started && !(f.Started = host.World.Players.Count > 0))
                return;
            f.Ms += dt;
            f.Total += dt;
            for (var i = 0; i < f.Later.Count; i++)
            {
                var (at, act) = f.Later[i];
                if (at > f.Total)
                    continue;
                f.Later.RemoveAt(i--);
                act();
            }
            switch (f.Phase)
            {
                case Phase.Hidden: Hidden(host, e, f, w, dt); return;
                case Phase.Orbit:
                case Phase.ToMiddle:
                case Phase.Middle:
                case Phase.FromMiddle:
                    if (f.Stage < 5 && Interregnum.HpShare(host) <= Marks[f.Stage + 1])
                    {
                        NextStage(host, e, f, w);
                        if (f.Phase == Phase.Ending)
                            return;
                    }
                    if (w != null)
                        Clocks(host, f, w, dt);
                    if (f.Phase == Phase.Orbit) Orbit(host, f, w, time, dt);
                    else if (f.Phase == Phase.ToMiddle) ToMiddle(host, f, time, dt);
                    else if (f.Phase == Phase.Middle) Middle(host, f, time, dt);
                    else FromMiddle(host, f, time, dt);
                    return;
                case Phase.Ending: Ending(host, f, time, dt); return;
                case Phase.Sinking: Sinking(host, f, time, dt); return;
                case Phase.Rising: Rising(host, f); return;
                case Phase.Survival: Survival(host, f, time, dt); return;
                case Phase.Copies: Copies(host, e, f, w, dt); return;
                case Phase.Final: Final(host, e, f, w, time, dt); return;
                case Phase.Singularity: Singularity(host, e, f, w, time, dt); return;
                case Phase.Dying: Dying(host, e, f, w, dt); return;
                case Phase.Flame: Flame(host, e, f, time, dt); return;
            }
        }

        private static void Go(Entity host, Fight f, Phase p)
        {
            f.Phase = p;
            f.Ms = 0;
            (host.World as VoidWorld)?.Log($"{host.ObjectDesc.IdName}: {p} at {100 * Interregnum.HpShare(host):0} %");
        }

        private static bool Cross(Fight f, int dt, int at) => f.Ms >= at && f.Ms - dt < at;
        private static void After(Fight f, int ms, Action a) => f.Later.Add((f.Total + ms, a));
        private static string Pick(string[] lines) => lines[Random.Next(lines.Length)];

        /// <summary>No hit, however hard, takes it past the next mark.</summary>
        private static void Floor(Enemy e, double mark) => e.HpFloor = mark <= 0 ? 0 : Math.Max(1, (int)(e.MaxHealth * mark) - 1);

        // ---- unseen, two lines, the rise (raised, or outside the Void, only the rise)
        private static void Hidden(Entity host, Enemy e, Fight f, VoidWorld w, int dt)
        {
            var quick = f.Alone || f.Raised;
            // (a raised one's platform takes 3.8 s to widen: VoidArena)
            int rise = quick ? 400 : 21260, line = f.Alone ? 2200 : f.Raised ? 4200 : 33420;
            if (!quick && Cross(f, dt, 11240))
                Abyss.Say(host, "Those who enter my realm hold little value of their lives.");
            if (f.Ms >= rise && f.Ms - dt < rise + Abyss.RiseMs)
                Abyss.Rise(host, f.Ms - rise);
            if (!quick && Cross(f, dt, 23260))
                Abyss.Say(host, "Ah, heroes, blessed souls. I shall destroy you with the power of shadow!");
            if (Cross(f, dt, line))
            {
                Abyss.Say(host, Pick(Lines[0]));
                w?.Begin();
                f.ShrinkMs = 0;
                f.Wait = PatternGap;
            }
            if (f.Ms < line + 200)
                return;
            FightShots.Invincible(host, false);
            Floor(e, f.Alone ? 0 : Marks[0]);
            f.Radius = Math.Sqrt((host.X - f.Cx) * (host.X - f.Cx) + (host.Y - f.Cy) * (host.Y - f.Cy));
            f.Angle = f.Radius < 0.5 ? -Math.PI / 2 : Math.Atan2(host.Y - f.Cy, host.X - f.Cx);
            Go(host, f, Phase.Orbit);
        }

        // ---- the marks
        private static void NextStage(Entity host, Enemy e, Fight f, VoidWorld w)
        {
            f.Stage++;
            if (f.Stage == 5 && !f.Alone)
            {
                StartEnding(host, e, f);
                return;
            }
            Abyss.Say(host, Pick(Lines[f.Stage + 1]));
            f.Pattern = -1;
            f.Wait = AfterLine;
            if (f.Alone)
                return;
            Floor(e, Marks[f.Stage + 1]);
            if (f.Stage == 0)
                f.CornerWait = f.Cornered = 0;
            if (f.Stage >= 2)
                f.ThrowWait = 200;
            if (f.Stage is 1 or 3)
            {
                var down = f.Stage == 1;
                After(f, 200, () => w.Landmarks(down));
                After(f, down ? 1660 : 1600, () => w.Banks(down));
            }
        }

        // what goes on whatever it is doing until ALL NOW ENDS: the corners' Fragments and the rings
        private static void Clocks(Entity host, Fight f, VoidWorld w, int dt)
        {
            if (f.CornerWait >= 0 && (f.CornerWait -= dt) <= 0)
            {
                // none while eight of its minions stand
                if (Abyss.Minions(w).Count() < CornerCap)
                {
                    var (x, y) = Corners[f.Cornered++ / 2 % 4];
                    Abyss.Bring(w, host, Abyss.Fragment, w.MidX + x, w.MidY + y);
                }
                f.CornerWait = Math.Max(0, f.CornerWait + CornerEvery);
            }
            if (f.ShrinkMs >= 0 && (f.ShrinkMs += dt) >= ShrinkEvery)
            {
                f.ShrinkMs -= ShrinkEvery;
                if (w.Shrinks < VoidLayout.Rings)
                    w.Shrink();
                else if (w.Shrinks == VoidLayout.Rings)
                {
                    w.Consume();
                    Abyss.Say(host, "YOUR SOULS ARE MINE!");
                }
            }
        }

        // ---- going round
        private static void OnRing(Entity host, Fight f) =>
            host.Move((float)(f.Cx + f.Radius * Math.Cos(f.Angle)), (float)(f.Cy + f.Radius * Math.Sin(f.Angle)));

        private static void Orbit(Entity host, Fight f, VoidWorld w, TickTime time, int dt)
        {
            // it eases in after a ring (and out, where it rose in the middle)
            var want = w?.Orbit ?? ArenaOrbit;
            f.Radius += Math.Sign(want - f.Radius) * Math.Min(Math.Abs(want - f.Radius), (Math.Abs(want - f.Radius) > 2 ? 5 : 1) * dt / 1000.0);
            var before = f.Angle;
            f.Angle += Interregnum.Speed(host, Speeds[f.Stage + 1]) * dt / 1000.0 / Math.Max(3, f.Radius);
            OnRing(host, f);
            if (f.ThrowWait >= 0 && (f.ThrowWait -= dt) <= 0)
            {
                Abyss.ThrowAtNearest(host, Abyss.Fragment);
                f.ThrowWait = ThrowEvery;
            }
            Patterns(host, f, time, dt);
            // past a river's end, one time in eight, it goes under
            if (w is not { Split: true })
                return;
            foreach (var end in w.SplitAgain ? EndsFour : EndsTwo)
            {
                if (!Passed(before, f.Angle, end * Math.PI / 180) || Random.Next(8) != 0)
                    continue;
                f.Entry = end * Math.PI / 180;
                f.Pattern = -1;
                FightShots.Invincible(host, true);
                Go(host, f, Phase.ToMiddle);
                return;
            }
        }

        internal static bool Passed(double from, double to, double end)
        {
            var e = end + 2 * Math.PI * Math.Ceiling((from - end) / (2 * Math.PI));
            if (e <= from)
                e += 2 * Math.PI;
            return e <= to;
        }

        private static void Patterns(Entity host, Fight f, TickTime time, int dt)
        {
            if (f.Pattern < 0)
            {
                if (f.Wait < 0 || (f.Wait -= dt) > 0)
                    return;
                int p;
                do
                    p = Random.Next(PatternCount);
                while (p == f.LastPattern);
                f.Pattern = f.LastPattern = p;
                f.PatternAt = f.Step = f.C0 = f.C1 = 0;
            }
            f.PatternAt += dt;
            if (f.PatternAt > PatternMs)
            {
                f.Pattern = -1;
                f.Wait = PatternGap;
                return;
            }
            Pattern(host, f, time, dt);
        }

        private static void Pattern(Entity host, Fight f, TickTime time, int dt)
        {
            bool Every(ref int clock, int ms) => Abyss.Every(ref clock, Marble.Cd(host, ms), dt);
            void Fan(int id, int count = 1, double gap = 0)
            {
                if (Abyss.Aim(host) is { } a)
                    Cult.Fan(host, time, id, a, count, gap);
            }
            switch (f.Pattern)
            {
                case 0: // one or two bullets, and with every third volley five wheels
                    if (!Every(ref f.C0, 600))
                        return;
                    if (f.Step++ % 3 == 0)
                        Fan(4, 5, 20);
                    var k = Random.Next(3);
                    Fan(0, k == 0 ? 1 : 2, k == 1 ? 15 : 25);
                    return;
                case 1: // eight wavy bullets, three times, then a rest
                    if (Every(ref f.C0, f.Step % 3 == 2 ? 2420 : 800))
                    {
                        f.Step++;
                        Fan(6, 8, 20);
                    }
                    return;
                case 2: // waves, a large bullet with each third or fourth
                    if (Every(ref f.C0, 600))
                        Fan(8);
                    if (Every(ref f.C1, 2000))
                        Fan(10);
                    return;
                case 3: // a stream of rings sweeping across the platform and back, and a ring of 16 bullets
                    if (f.Step == 0)
                        f.Sweep = Math.Atan2(f.Cy - host.Y, f.Cx - host.X) * 180 / Math.PI + 88;
                    if (Every(ref f.C0, 200))
                    {
                        int leg = f.Step / 19, i = f.Step % 19;
                        Interregnum.Volley(host, time, 11, 1, 0, f.Sweep + (leg % 2 == 0 ? -i : i - 18) * 5.65);
                        f.Step++;
                    }
                    if (Every(ref f.C1, 2000))
                        Interregnum.Volley(host, time, 0, 16, 22.5, 270);
                    return;
                case 4: // pairs of spins, a ring of 16 wheels
                    if (Every(ref f.C0, 600))
                        Fan(5, 2, 15);
                    if (Every(ref f.C1, 1400))
                        Fan(4, 16, 22.5);
                    return;
                case 5: // 5, 4, 7 and 6 bullets in turn
                    if (Every(ref f.C0, 1000))
                        Fan(0, new[] { 5, 4, 7, 6 }[f.Step++ % 4], 20);
                    return;
                case 6: // four shurikens, then three, and pairs of wavy spins
                    if (Every(ref f.C0, f.Step % 2 == 0 ? 600 : 400))
                        Fan(3, f.Step++ % 2 == 0 ? 4 : 3, 50);
                    if (Every(ref f.C1, 800))
                        Fan(16, 2, 10);
                    return;
                case 7: // three wavy blasts, then a rest, and five small shurikens
                    if (Every(ref f.C0, f.Step % 3 == 2 ? 2800 : 400))
                    {
                        f.Step++;
                        Fan(14);
                    }
                    if (Every(ref f.C1, 1200))
                        Fan(15, 5, 10);
                    return;
                case 8: // four wavy waves, two blasts either side
                    if (Every(ref f.C0, 400))
                        Fan(12, 4, 30);
                    if (Every(ref f.C1, 1000))
                        Fan(1, 2, 75);
                    return;
            }
        }

        // ---- under at a river's end, up in the middle for 18 volleys, under, and up on the far side
        private static void ToMiddle(Entity host, Fight f, TickTime time, int dt)
        {
            Abyss.Sink(host, f.Ms - dt);
            if (f.Ms < 800 || !Interregnum.StepTo(host, time, f.Cx, f.Cy, Speeds[f.Stage + 1]))
                return;
            FightShots.Invulnerable(host, true);
            FightShots.Invincible(host, false);
            f.Attack = f.LastAttack = f.LastAttack is 0 or 1 ? 1 - f.LastAttack : Random.Next(2);
            f.Volley = 0;
            Go(host, f, Phase.Middle);
        }

        // eight lasers turned anyhow, or eight vortexes in two rings by turns
        private static void Lasers(Entity host, TickTime time) => Interregnum.Volley(host, time, 19, 8, 45, 180 + 5 * Random.Next(9));
        private static void Vortexes(Entity host, TickTime time, int volley) => Interregnum.Volley(host, time, 18, 8, 45, volley % 2 == 0 ? 270 : 202.5);

        private static void Middle(Entity host, Fight f, TickTime time, int dt)
        {
            if (f.Ms - dt < Abyss.RiseMs)
                Abyss.Rise(host, f.Ms);
            if (f.Ms >= 2200 + 400 * f.Volley && f.Volley < 18)
            {
                if (f.Attack == 0)
                    Lasers(host, time);
                else
                    Vortexes(host, time, f.Volley);
                f.Volley++;
            }
            if (Cross(f, dt, 2400))
                host.SetCondition(ConditionEffectIndex.Armored, true);
            if (Cross(f, dt, 3000))
                FightShots.Invulnerable(host, false);
            if (f.Ms < 11460)
                return;
            FightShots.Invincible(host, true);
            FightShots.Invulnerable(host, false);
            host.SetCondition(ConditionEffectIndex.Armored, false);
            f.Arrived = -1;
            Go(host, f, Phase.FromMiddle);
        }

        private static void FromMiddle(Entity host, Fight f, TickTime time, int dt)
        {
            var exit = f.Entry + Math.PI;
            if (f.Arrived < 0)
            {
                Abyss.Sink(host, f.Ms - 200);
                if (f.Ms >= 1000 && Interregnum.StepTo(host, time, (float)(f.Cx + f.Radius * Math.Cos(exit)),
                        (float)(f.Cy + f.Radius * Math.Sin(exit)), Speeds[f.Stage + 1]))
                    f.Arrived = f.Ms;
                return;
            }
            var up = f.Ms - f.Arrived - 500;
            Abyss.Rise(host, up);
            if (up < Abyss.RiseMs)
                return;
            FightShots.Invincible(host, false);
            f.Angle = exit;
            if (f.Stage >= 2)
                f.ThrowWait = 0;
            f.Wait = PatternGap;
            Go(host, f, Phase.Orbit);
        }

        // ---- ALL NOW ENDS: healed, round to a river's end, under, and up in the middle
        private static void StartEnding(Entity host, Enemy e, Fight f)
        {
            Abyss.Say(host, Lines[6][0]);
            Floor(e, LastMark);
            Interregnum.SetShare(host, HealedTo);
            f.Pattern = f.CornerWait = f.ThrowWait = f.ShrinkMs = -1;
            host.Look("");
            host.SetCondition(ConditionEffectIndex.Armored, false);
            FightShots.Invincible(host, false);
            FightShots.Invulnerable(host, true);
            f.End = EndingEnd(Math.Atan2(host.Y - f.Cy, host.X - f.Cx));
            Go(host, f, Phase.Ending);
        }

        /// <summary>Where it goes under then: the next river's end clockwise more than a quarter turn ahead.</summary>
        internal static double EndingEnd(double angle)
        {
            foreach (var end in EndsFour)
            {
                double e = end * Math.PI / 180, ahead = (e - angle) % (2 * Math.PI);
                if (ahead < 0)
                    ahead += 2 * Math.PI;
                if (ahead > Math.PI / 2 && ahead <= Math.PI)
                    return e;
            }
            return -Math.PI / 2;
        }

        private static void Ending(Entity host, Fight f, TickTime time, int dt)
        {
            float x = (float)(f.Cx + f.Radius * Math.Cos(f.End)), y = (float)(f.Cy + f.Radius * Math.Sin(f.End));
            double dx = host.X - f.Cx, dy = host.Y - f.Cy;
            if (Math.Abs(Math.Sqrt(dx * dx + dy * dy) - f.Radius) > 0.5)
                Interregnum.StepTo(host, time, x, y, 5); // caught in the middle: straight out
            else
            {
                var before = f.Angle = Math.Atan2(dy, dx);
                f.Angle += 5.0 * dt / 1000 / f.Radius;
                if (Passed(before, f.Angle, f.End))
                    f.Angle = f.End;
                OnRing(host, f);
            }
            if (f.Ms < 400 || !Abyss.At(host, x, y, 0.2))
                return;
            FightShots.Invincible(host, true);
            FightShots.Invulnerable(host, false);
            Go(host, f, Phase.Sinking);
        }

        private static void Sinking(Entity host, Fight f, TickTime time, int dt)
        {
            Abyss.Sink(host, f.Ms - dt);
            if (f.Ms < 800 || !Interregnum.StepTo(host, time, f.Cx, f.Cy, 5))
                return;
            FightShots.Invulnerable(host, true);
            FightShots.Invincible(host, false);
            Go(host, f, Phase.Rising);
        }

        private static void Rising(Entity host, Fight f)
        {
            Abyss.Rise(host, f.Ms);
            if (f.Ms < Abyss.RiseMs + 2210)
                return;
            Abyss.Say(host, "As your existence fades, remember it is an honor to have it ended by my hands!");
            f.Attack = f.LastAttack = -1;
            Go(host, f, Phase.Survival);
        }

        private static void ThrowOut(Entity host, Fight f, string id)
        {
            foreach (var (x, y) in Diagonals)
                Abyss.Throw(host, id, f.Cx + x, f.Cy + y);
        }

        // ---- four attacks from the middle, out of reach, Greater Shades thrown out with the first and before the last
        private static void Survival(Entity host, Fight f, TickTime time, int dt)
        {
            for (var k = 0; k < 4; k++)
            {
                if (!Cross(f, dt, 5010 * k + 1))
                    continue;
                int a;
                do
                    a = Random.Next(3);
                while (a == f.LastAttack);
                f.Attack = f.LastAttack = a;
                f.AttackMs = f.Volley = 0;
                f.Blue = 5;
            }
            if (Cross(f, dt, 1) || Cross(f, dt, 14030))
                ThrowOut(host, f, Abyss.Greater);
            f.AttackMs += dt;
            int every = f.Attack == 0 ? 200 : 400, count = f.Attack == 0 ? 16 : 8;
            while (f.Volley < count && f.AttackMs >= every * f.Volley + dt)
            {
                if (f.Attack == 0)
                    Interregnum.Volley(host, time, 20, 6, 60, 180 + 10 * (f.Blue++ % 6));
                else if (f.Attack == 1)
                    Lasers(host, time);
                else
                    Vortexes(host, time, f.Volley);
                f.Volley++;
            }
            if (f.Ms < 19850)
                return;
            Abyss.Say(host, "Brace yourselves, for this shall be the last battle your precious realm will ever see!");
            Go(host, f, Phase.Copies);
        }

        // ---- its copies
        private static readonly string[] Riddle =
        {
            "A fallen king, an imprisoned queen, an effigy of gold.", "A glacial elder who knows more than you think, and a necromancer of old.",
            "An experiment that surpassed its master, a ventriloquist's final show.", "And a white titan to conquer the Mad God..."
        };

        private static void Copies(Entity host, Enemy e, Fight f, VoidWorld w, int dt)
        {
            if (Cross(f, dt, 200))
            {
                FightShots.Invincible(host, true);
                FightShots.Invulnerable(host, false);
            }
            if (f.DownAt < 0)
                Abyss.Sink(host, f.Ms - 2200);
            if (Cross(f, dt, 3010))
            {
                w.Copies.Down = 0;
                w.Copies.Still = w.Copies.Quiet = w.Copies.Sink = false;
                f.Copies.Clear();
                foreach (var id in VoidLayout.Copies)
                    f.Copies.Add(Abyss.Bring(w, host, id, f.Cx, f.Cy));
                f.NextShade = 9420;
                f.NextGreater = 19440;
                f.DownAt = -1;
            }
            if (f.DownAt < 0)
            {
                // from the middle, unseen: a Shade to each diagonal, and a Greater one where it is
                if (f.Ms >= f.NextShade && f.NextShade > 0)
                {
                    ThrowOut(host, f, Abyss.Shade);
                    f.NextShade += 20050;
                }
                if (f.Ms >= f.NextGreater && f.NextGreater > 0)
                {
                    Abyss.Bring(w, host, Abyss.Greater, f.Cx, f.Cy);
                    f.NextGreater += 20040;
                }
                // (one gone another way counts as down)
                if (f.Copies.Count == 4 && w.Copies.Down + f.Copies.Count(c => FightShots.Gone(c)) >= 4)
                {
                    f.DownAt = f.Ms;
                    w.Copies.Still = w.Copies.Quiet = true;
                }
                return;
            }
            var t = f.Ms - f.DownAt;
            bool At(int ms) => t >= ms && t - dt < ms;
            for (var i = 0; i < 4; i++)
                if (At(2400 + 1600 * i))
                    Abyss.Say(FightShots.Gone(f.Copies[i]) ? host : f.Copies[i], Riddle[i]);
            if (At(8820))
                foreach (var c in f.Copies.Where(c => !FightShots.Gone(c)))
                    Abyss.ThrowAtNearest(c, Abyss.Fragment);
            Abyss.Rise(host, t - 9020);
            if (At(9220))
                w.Copies.Still = false;
            if (At(10020))
                w.Copies.Quiet = false;
            if (t < 10420)
                return;
            Abyss.Say(host, "ALL UNDER MY CONTROL!");
            host.Look("");
            Floor(e, LastMark);
            Go(host, f, Phase.Final);
        }

        // ---- the last phase: twelve volleys of large bullets and two Greater Shades, out of reach, then ten seconds open; and again
        private const int FinalCycle = 19430, FinalOpens = 9430;

        private static void Final(Entity host, Enemy e, Fight f, VoidWorld w, TickTime time, int dt)
        {
            int c = f.Ms % FinalCycle, before = c - dt;
            bool At(int ms) => before < ms && c >= ms;
            if (At(200))
            {
                FightShots.Invulnerable(host, true);
                FightShots.Invincible(host, false);
            }
            if (At(1000) || At(6020))
                Abyss.ThrowAtNearest(host, Abyss.Greater);
            if (At(2200) || At(3410))
                Interregnum.Volley(host, time, 21, 24, 15, 180);
            if (At(2810))
                Interregnum.Volley(host, time, 21, 24, 15, 187.5);
            for (var k = 0; k < 9; k++)
            {
                if (!At(4210 + 600 * k))
                    continue;
                var first = Abyss.Aim(host) ?? Random.Next(360);
                for (var q = 0; q < 4; q++)
                    Cult.Fan(host, time, 21, first + 90 * q, 4, 20);
            }
            if (At(FinalOpens))
                FightShots.Invulnerable(host, false);
            if (c < FinalOpens || Interregnum.HpShare(host) > LastMark)
                return;
            if (!Marble.Elder(host))
            {
                StartDying(host, e, f, w);
                return;
            }
            Abyss.Say(host, "NOTHING REMAINS. NOT EVEN YOU.");
            FightShots.Flash(host, 0x000000, 0.4f, 10);
            FightShots.Invulnerable(host, false);
            Floor(e, ElderLastMark);
            f.C0 = 1500;
            f.C1 = 1800;
            f.Step = f.Volley = 0;
            Go(host, f, Phase.Singularity);
        }

        // ---- the Elder one's own: two spirals turning against each other, its laser on whoever stands still
        private static void Singularity(Entity host, Enemy e, Fight f, VoidWorld w, TickTime time, int dt)
        {
            if (Abyss.Every(ref f.C0, 700, dt))
                Interregnum.Volley(host, time, 12, 6, 60, 11 * f.Step++);
            if (Abyss.Every(ref f.C1, 900, dt))
                Interregnum.Volley(host, time, 6, 6, 60, 30 - 8 * f.Volley++);
            if (f.Ms / 1500 > (f.Ms - dt) / 1500 && Abyss.Aim(host) is { } a)
                Cult.Fan(host, time, 19, a);
            if (f.Ms / 12000 > (f.Ms - dt) / 12000 && Abyss.Minions(w).Count() < CornerCap)
                Abyss.ThrowAtNearest(host, Abyss.Greater);
            if (Interregnum.HpShare(host) <= ElderLastMark)
                StartDying(host, e, f, w);
        }

        // ---- dying: five other bosses and their floors, its own again, the flame
        private static readonly int[] Forms = { 7, 9, 8, 10, 6, 0 }, Ins = { 13, 15, 14, 16, 12, 17 }, FormMs = { 810, 3820, 6840, 9840, 12860, 15880 };
        private const int FlameLastMs = 20000;

        private static void StartDying(Entity host, Enemy e, Fight f, VoidWorld w)
        {
            FightShots.Invulnerable(host, true);
            e.HpFloor = 1;
            Abyss.Say(host, "...");
            w.Copies.Sink = true;
            foreach (var m in Abyss.Minions(w).ToList())
                w.LeaveWorld(m);
            Go(host, f, Phase.Dying);
        }

        private static void Dying(Entity host, Enemy e, Fight f, VoidWorld w, int dt)
        {
            for (var k = 0; k < Forms.Length; k++)
            {
                var at = FormMs[k];
                if (Cross(f, dt, at - 610))
                    host.Look("SetAlt" + (k == 0 ? 17 : Ins[k - 1]));
                if (Cross(f, dt, at - 410))
                    host.Look("SetAlt11");
                if (Cross(f, dt, at - 210))
                {
                    host.Look("SetAlt" + Ins[k]);
                    if (k == 4)
                        w.SetCrown();
                }
                if (Cross(f, dt, at))
                {
                    host.Look(Forms[k] == 0 ? "" : "SetAlt" + Forms[k]);
                    w.Paint(k);
                }
            }
            if (Cross(f, dt, 17490))
                Abyss.Say(host, "No... NO! THIS IS NOT THE END!");
            if (Cross(f, dt, 17690))
                host.Look("SetAlt1");
            for (var s = 2; s <= 5; s++)
                if (Cross(f, dt, 19700 + 200 * (s - 2)))
                    host.Look("SetAlt" + s);
            if (Cross(f, dt, 20100))
                Abyss.Say(host, "You fools... You can never truly defeat me! I am in all of you! I AM all of you!");
            if (Cross(f, dt, 25140))
                Abyss.Say(host, "I am the embodiment of your own sin! To destroy me would be to destroy yourselves!");
            if (f.Ms < 25340)
                return;
            FightShots.Invulnerable(host, false);
            e.HpFloor = 0;
            (f.FlameX, f.FlameY) = (host.X, host.Y);
            Go(host, f, Phase.Flame);
        }

        // it flickers about within a tile of the middle; 20 seconds on, any hit puts it out
        private static void Flame(Entity host, Enemy e, Fight f, TickTime time, int dt)
        {
            if (Cross(f, dt, FlameLastMs))
                e.Health = 1;
            if (Interregnum.StepTo(host, time, (float)f.FlameX, (float)f.FlameY, 2.2))
            {
                double a = Random.NextDouble() * 2 * Math.PI, r = Random.NextDouble();
                f.FlameX = f.Cx + r * Math.Cos(a);
                f.FlameY = f.Cy + r * Math.Sin(a);
            }
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World is VoidWorld)
                Abyss.Say(host, "Naivety! You really think you have won? The inevitable has merely been delayed. One day you shall all be slain, and on that day I will claim your souls in vengeance.");
        }
    }

    /// <summary>
    /// One of the Void Entity's four copies: up out of the middle unseen, out its own way, and round the platform clockwise, for 11
    /// seconds at a time turning bolts, lasers at a player (1, 4, 7 and 2 of them) or three vortexes at one. At half its health it throws
    /// a Fragment, has its say and fights on out of reach; the Entity stills them and sinks them (VoidWorld.Copies).
    /// </summary>
    internal sealed class VoidCopyFight : Behavior
    {
        private const int BlockMs = 11220;

        // by the order they go down in
        private static readonly string[] DownLines =
        {
            "Oryx will kneel before me!", "You putrid pawns really think you can defy fate? Laughable!",
            "The end of the world is upon us! Relinquish your spirits to the Void, and watch helplessly as your universe is eradicated!",
            "Eons of meticulous planning have lead to this moment. I will not let such a mindless crowd get in my way!"
        };

        private sealed class Copy
        {
            public double Way, Angle;
            public int Ms, Block = -1, BlockAt, Wait, Step, SinkMs = -1;
            public bool Down, Out;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var way = Array.FindIndex(VoidLayout.Copies, id => host.ObjectDesc.IdName.EndsWith(id)) * 90 - 90;
            var c = new Copy { Way = way * Math.PI / 180 };
            c.Angle = c.Way;
            state = c;
            host.SetCondition(ConditionEffectIndex.ArmorBrokenImmune, true);
            if (host.World is not VoidWorld)
                return;
            host.Look("SetAlt30");
            FightShots.Invincible(host, true);
            ((Enemy)host).HpFloor = 1;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Copy c || host is not Enemy e || host.World is not VoidWorld w)
                return;
            var dt = time.ElapsedMsDelta;
            if (w.Copies.Sink)
            {
                if (c.SinkMs < 0)
                {
                    c.SinkMs = 0;
                    FightShots.Invulnerable(host, true);
                }
                c.SinkMs += dt;
                Abyss.Sink(host, c.SinkMs - 200);
                if (c.SinkMs >= 1210)
                    w.LeaveWorld(host);
                return;
            }
            c.Ms += dt;
            bool Cross(int at) => c.Ms >= at && c.Ms - dt < at;
            if (!c.Down && c.Ms > 5810 && e.Health <= e.MaxHealth / 2)
            {
                c.Down = true;
                Abyss.ThrowAtNearest(host, Abyss.Fragment);
                Abyss.Say(host, DownLines[Math.Min(3, w.Copies.Down)]);
                w.Copies.Down++;
                FightShots.Invulnerable(host, true);
                e.Health = e.MaxHealth;
            }
            var r = w.Orbit;
            if (!c.Out)
            {
                if (c.Ms >= 400)
                    c.Out = Interregnum.StepTo(host, time, (float)(w.MidX + r * Math.Cos(c.Way)), (float)(w.MidY + r * Math.Sin(c.Way)), 5);
            }
            else if (c.Ms >= 6810 && !w.Copies.Still)
            {
                c.Angle += Interregnum.Speed(host, 5) * dt / 1000 / r;
                host.Move((float)(w.MidX + r * Math.Cos(c.Angle)), (float)(w.MidY + r * Math.Sin(c.Angle)));
            }
            if (c.Ms - dt < 4200 + Abyss.RiseMs)
                Abyss.Rise(host, c.Ms - 4200);
            if (Cross(5810))
                FightShots.Invincible(host, false);
            if (Cross(6410))
                Abyss.Say(host, "Join us, heroes! The Void lusts for your souls!");
            if (c.Ms < 7610)
                return;
            if (w.Copies.Quiet)
            {
                c.Block = -1;
                return;
            }
            if (c.Block < 0 || c.BlockAt >= BlockMs)
            {
                c.Block = Random.Next(3);
                c.BlockAt = c.Wait = c.Step = 0;
            }
            c.BlockAt += dt;
            if (!Abyss.Every(ref c.Wait, Marble.Cd(host, c.Block == 0 ? 1000 : c.Block == 1 ? 1200 : 1800), dt))
                return;
            if (c.Block == 0)
                Interregnum.Volley(host, time, 2, 6, 60, 180 + 10 * (c.Step++ % 6));
            else if (Abyss.Aim(host) is { } a)
            {
                if (c.Block == 1)
                    Cult.Fan(host, time, 1, a, new[] { 1, 4, 7, 2 }[c.Step++ % 4], 45);
                else
                    Cult.Fan(host, time, 0, a, 3, 45);
            }
        }
    }

    /// <summary>A Fragment or a Shade: from a corner it runs in until it is 14 tiles from the middle, then it goes after the nearest
    /// player at its own pace, to a tile away.</summary>
    internal sealed class VoidMinionWalk : Behavior
    {
        private readonly double _pace;

        public VoidMinionWalk(double tilesPerSecond) => _pace = tilesPerSecond;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state == null)
            {
                if (host.World is VoidWorld w && !Abyss.At(host, w.MidX, w.MidY, 14))
                {
                    Interregnum.StepTo(host, time, w.MidX, w.MidY, 6);
                    return;
                }
                state = true;
            }
            if (Abyss.Nearest(host, 40) is not { } p)
                return;
            var d = p.DistTo(host);
            if (d <= 1)
                return;
            // (over the evil as over the platform; elsewhere not through walls)
            var step = Math.Min(Interregnum.Speed(host, _pace) * time.ElapsedMsDelta / 1000, d - 1);
            float x = (float)(host.X + (p.X - host.X) / d * step), y = (float)(host.Y + (p.Y - host.Y) / d * step);
            if (host.World is VoidWorld)
                host.Move(x, y);
            else
                host.ValidateAndMove(x, y);
        }
    }
}
