using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// The Cultist Hideout's fights, from Exalted Sanctum's CultistHideout.cs (AGPL-3.0, as this repository); BehaviorDb.Cult.cs
// gives them to their monsters, with what each drops. Angles are degrees, 0 east and 90 south. The Elder versions bring the
// Elder helpers and attack a third more often.
namespace WorldServer.logic.behaviors
{
    internal static class Cult
    {
        public const string Malus = "LH Malus", Argus = "LH Argus", Gaius = "LH Gaius", Basaran = "LH Basaran", Dirge = "LH Dirge",
            Malus2 = "LH Malus 2", Molek = "LH Molek", Flame = "LH Molek Flame", Balaam = "LH Balaam", Circle = "LH Cultists Spawner";
        /// <summary>From the middle of the pentagram's room to its walls, and how far its shots and chases reach.</summary>
        public const double Room = 20.5, Range = 30;

        // the cultists' shapes, x along the aim and y to its right; each point looses the volley's shots
        public static readonly double[][] Circle8 = Ring(8, 0), Pentagon = Ring(5, 90);
        public static readonly double[][] Triangle = { new[] { 0.0, -1 }, new[] { 0.0, 0 }, new[] { 0.0, 1 }, new[] { 0.5, -0.5 }, new[] { 0.5, 0.5 }, new[] { 1.0, 0 } };
        public static readonly double[][] Cross =
        {
            new[] { 0.0, 0 }, new[] { 0.5, 0.5 }, new[] { 0.5, -0.5 }, new[] { -0.5, 0.5 }, new[] { -0.5, -0.5 },
            new[] { 1.0, 1 }, new[] { 1.0, -1 }, new[] { -1.0, 1 }, new[] { -1.0, -1 }
        };
        public static readonly double[][] Square =
        {
            new[] { 1.0, 1 }, new[] { 1.0, 0 }, new[] { 1.0, -1 }, new[] { 0.0, 1 }, new[] { 0.0, -1 }, new[] { -1.0, 1 }, new[] { -1.0, 0 }, new[] { -1.0, -1 }
        };

        private static double[][] Ring(int n, double first) =>
            Enumerable.Range(0, n).Select(i => (first + 360.0 * i / n) * Math.PI / 180).Select(a => new[] { Math.Cos(a), Math.Sin(a) }).ToArray();

        /// <summary>A shape turned `turn` degrees round the host, each of its points loosing `count` shots, `gap` apart, round `aim`.</summary>
        public static void Shape(Entity host, TickTime time, int id, double[][] points, double turn, double aim, int count = 1, double gap = 0)
        {
            double r = turn * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r);
            foreach (var p in points)
                Interregnum.Volley(host, time, id, count, gap, aim - gap * (count - 1) / 2,
                    new Position((float)(host.X + p[0] * c - p[1] * s), (float)(host.Y + p[0] * s + p[1] * c)));
        }

        /// <summary>`count` shots, `gap` apart, round `aim`.</summary>
        public static void Fan(Entity host, TickTime time, int id, double aim, int count = 1, double gap = 0) =>
            Interregnum.Volley(host, time, id, count, gap, aim - gap * (count - 1) / 2);

        public static Entity Nearest(Entity host) => host.GetNearestEntity(Range, null);

        public static double Aim(Entity host) => Nearest(host) is { } p ? Interregnum.AngleTo(host, p) : 90;

        /// <summary>A cultist's words, in its own name.</summary>
        public static void Say(Entity host, string text)
        {
            FightShots.Say(host, text);
            (host.World as CultistHideoutWorld)?.Log($"{host.ObjectDesc.IdName}: {text}");
        }

        /// <summary>The look of the last of these steps the clock has reached.</summary>
        public static void Looks(Entity host, int t, params (int at, string look)[] steps)
        {
            for (var i = steps.Length - 1; i >= 0; i--)
                if (t >= steps[i].at)
                {
                    host.Look(steps[i].look);
                    return;
                }
        }

        /// <summary>The fight is the Hideout's, led from its middle; anywhere else (the Arena) each of them fights by itself.</summary>
        public static bool Led(Entity host) => host.World is CultistHideoutWorld;

        /// <summary>A spot min to max steps of 1.8 tiles away in one of eight directions, over floor and within `room` tiles of the
        /// middle; the host's own where none will do.</summary>
        public static (float x, float y) Hop(Entity host, double cx, double cy, double room, int min, int max)
        {
            var rng = Interregnum.Rand;
            for (var tries = 0; tries < 24; tries++)
            {
                var a = rng.Next(8) * Math.PI / 4;
                var steps = rng.Next(min, max + 1);
                double x = host.X, y = host.Y;
                var clear = true;
                for (var k = 0; k < steps && clear; k++)
                {
                    x += Math.Cos(a) * 1.8;
                    y += Math.Sin(a) * 1.8;
                    clear = Math.Abs(x - cx) <= room - 1.5 && Math.Abs(y - cy) <= room - 1.5 && host.World.IsPassable(x, y);
                }
                if (clear)
                    return ((float)x, (float)y);
            }
            return (host.X, host.Y);
        }

        private static readonly ConditionalWeakTable<World, CultFight.Fight> Fights = new ConditionalWeakTable<World, CultFight.Fight>();

        public static CultFight.Fight FightIn(World w) => w != null && Fights.TryGetValue(w, out var f) ? f : null;

        public static void Register(World w, CultFight.Fight f) => Fights.AddOrUpdate(w, f);

        /// <summary>One raised by the circles round Malus's last form (Marble.Spawn's order): it wakes at once.</summary>
        public sealed class Raised { }
    }

    /// <summary>
    /// The whole fight, led by the unseen controller on the star's middle. Someone steps into the room: the five speak, then fight
    /// together for three rounds, of one shape a volley, three and five, each over once all five are down to 85, 65 and 25% of their
    /// health. They call Molek after the first and Balaam after the second, and are out of reach while either stands. After the third
    /// the four give themselves to Malus, who comes back as his last form (MalusFinal) with four followers out of the circles every
    /// 20 seconds, one a circle, unless the circle's last still lives.
    /// </summary>
    internal sealed class CultFight : Behavior
    {
        public enum Stage { Waiting, Intro, Round, RoundOver, Demon, AfterDemon, Combine, Final, Over }

        public sealed class Fight
        {
            public float Cx, Cy;
            public Stage Stage;
            /// <summary>Milliseconds into the stage, now and at the last tick.</summary>
            public int T, Was;
            /// <summary>1, 3 or 5 shapes.</summary>
            public int Round;
            public readonly Dictionary<string, CultistBoss.Cultist> Bosses = new Dictionary<string, CultistBoss.Cultist>();
            public readonly Entity[] Raised = new Entity[4];
            public Entity Demon, Final;
            public int Clear, SinceFinal, NextWave;

            public bool At(int ms) => Was < ms && T >= ms;
        }

        private static readonly double[] Cuts = { 0.85, 0.65, 0.25 };
        private static readonly string[] Followers = { "LH Red Cultist", "LH Blue Cultist", "LH Yellow Cultist", "LH White Cultist", "LH Purple Cultist" };
        private static readonly (int x, int y)[] Circles = { (-14, 0), (0, -14), (0, 14), (14, 0) };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invincible(host, true);
            var f = new Fight { Cx = host.X, Cy = host.Y };
            state = f;
            Cult.Register(host.World, f);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            f.Was = f.T;
            f.T += time.ElapsedMsDelta;
            switch (f.Stage)
            {
                case Stage.Waiting:
                    if (host.World.Players.Values.Any(p => Math.Abs(p.X - f.Cx) <= Cult.Room && Math.Abs(p.Y - f.Cy) <= Cult.Room))
                        Go(host, f, Stage.Intro);
                    break;
                case Stage.Intro:
                    Line(f, 2400, Cult.Argus, "What is this?");
                    Line(f, 2600, Cult.Gaius, "Intruders?!");
                    Line(f, 2800, Cult.Basaran, "Have they finally found us?");
                    Line(f, 3000, Cult.Dirge, "So there are still wandering souls in those accursed halls...");
                    Line(f, 5400, Cult.Malus, "SILENCE!");
                    Line(f, 7400, Cult.Malus, "These people are here to destroy us, followers of Azamoth! We cannot allow this to happen!");
                    if (f.T >= 10600)
                        StartRound(host, f, 1);
                    break;
                case Stage.Round:
                    if (f.Bosses.Values.All(c => c.Done || FightShots.Gone(c.Host)))
                        Go(host, f, Stage.RoundOver);
                    break;
                case Stage.RoundOver:
                    if (f.Round == 5)
                    {
                        Line(f, 800, Cult.Malus, "Argus, Gaius, Basaran, Dirge, we must combine our powers!");
                        if (f.T >= 800)
                            Go(host, f, Stage.Combine);
                        break;
                    }
                    Line(f, 600, Cult.Malus, f.Round == 1 ? "Deities of the underworld, grant us a champion to fight for us!"
                        : "Azamoth, we require the assistance of another warrior so that we may bring glory to you!");
                    if (f.T >= 3600)
                    {
                        f.Demon = Marble.Spawn(host, f.Round == 1 ? Cult.Molek : Cult.Balaam, f.Cx, f.Cy);
                        f.Clear = 0;
                        Go(host, f, Stage.Demon);
                    }
                    break;
                case Stage.Demon:
                    if (f.At(200))
                        foreach (var c in f.Bosses.Values)
                            c.Hide();
                    // (Balaam's three forms come a moment after he falls)
                    f.Clear = DemonGone(host, f) ? f.Clear + time.ElapsedMsDelta : 0;
                    if (f.Clear >= 300)
                        Go(host, f, Stage.AfterDemon);
                    break;
                case Stage.AfterDemon:
                    if (f.At(100))
                        foreach (var c in f.Bosses.Values)
                            c.Show();
                    Line(f, 300, Cult.Malus, f.Round == 1 ? "Our strength has only grown from this distraction!" : "We shall not let those gifts be in vain!");
                    if (f.T >= 1900)
                        StartRound(host, f, f.Round + 2);
                    break;
                case Stage.Combine:
                    Combine(host, f, time);
                    break;
                case Stage.Final:
                    LastForm(host, f, time);
                    break;
            }
        }

        private static void Combine(Entity host, Fight f, TickTime time)
        {
            f.Bosses.TryGetValue(Cult.Malus, out var malus);
            if (f.At(400))
                malus?.WalkTo(f.Cx, f.Cy);
            Line(f, 600, Cult.Gaius, "I pray that our sacrifices are worthy!");
            Line(f, 600, Cult.Dirge, "Defend the ritual!");
            Line(f, 600, Cult.Argus, "May this please Azamoth!");
            Line(f, 600, Cult.Basaran, "My essence is yours, Malus!");
            if (f.At(2800))
                foreach (var (name, c) in f.Bosses)
                    if (name != Cult.Malus)
                        c.Consume(time);
            Line(f, 3000, Cult.Malus, "This power... it is overwhelming! IT PULSES THROUGH ME!");
            if (f.At(5000))
                f.Final = Marble.Spawn(host, Cult.Malus2, f.Cx, f.Cy);
            if (f.T < 5200)
                return;
            malus?.Leave();
            f.SinceFinal = 200;
            f.NextWave = 6000;
            Go(host, f, Stage.Final);
        }

        private static void LastForm(Entity host, Fight f, TickTime time)
        {
            if (FightShots.Gone(f.Final))
            {
                Go(host, f, Stage.Over);
                return;
            }
            f.SinceFinal += time.ElapsedMsDelta;
            if (f.At(1000))
                foreach (var e in host.World.StaticObjects.Values)
                    if (e.ObjectDesc?.IdName.EndsWith(Cult.Circle) == true)
                        e.Look("");
            if (f.SinceFinal < f.NextWave)
                return;
            f.NextWave += Marble.Cd(host, 20000);
            for (var k = 0; k < Circles.Length; k++)
                if (FightShots.Gone(f.Raised[k]))
                {
                    f.Raised[k] = Marble.Spawn(host, Followers[Random.Next(Followers.Length)], f.Cx + Circles[k].x, f.Cy + Circles[k].y, new Cult.Raised());
                    // (they come for as long as he lives, so they carry nothing)
                    f.Raised[k].SpawnedByBehavior = true;
                }
        }

        private static void Go(Entity host, Fight f, Stage stage)
        {
            f.Stage = stage;
            f.T = f.Was = 0;
            (host.World as CultistHideoutWorld)?.Log($"{stage}{(stage is Stage.Round or Stage.RoundOver or Stage.Demon ? $", {f.Round} shapes" : "")}");
        }

        private static void Line(Fight f, int at, string who, string text)
        {
            if (f.At(at) && f.Bosses.TryGetValue(who, out var c) && !FightShots.Gone(c.Host))
                Cult.Say(c.Host, text);
        }

        private static void StartRound(Entity host, Fight f, int shapes)
        {
            f.Round = shapes;
            foreach (var c in f.Bosses.Values)
                c.StartRound(shapes, Cuts[shapes / 2]);
            Go(host, f, Stage.Round);
        }

        private static bool DemonGone(Entity host, Fight f) =>
            FightShots.Gone(f.Demon) && (f.Round == 1 || !host.World.Enemies.Values.Any(e => !e.Dead && e.ObjectDesc.IdName.Contains(Cult.Balaam)));
    }

    /// <summary>
    /// One of the five on the star. A volley in its own shape at the nearest player, then it fades, hops up to four steps and comes
    /// back. At the round's cut it goes home, says its piece and waits there, out of reach, for the rest. By itself it fights on to
    /// its death, with three shapes under 65% of its health and five under 35%.
    /// </summary>
    internal sealed class CultistBoss : Behavior
    {
        private const double ArenaRoom = 10;

        private readonly double[][] _shape;
        private readonly double _gap;
        private readonly string[] _lines;

        /// <param name="lines">its words as each of the three rounds ends for it</param>
        public CultistBoss(double[][] shape, double gap, params string[] lines)
        {
            _shape = shape;
            _gap = gap;
            _lines = lines;
        }

        public enum Mode { Home, Shooting, Fading, Hopping, Coming, Returning, Hiding, Hidden, Showing, Walking, Gone }

        public sealed class Cultist
        {
            public Entity Host;
            public float HomeX, HomeY, X, Y;
            public Mode Mode;
            /// <summary>Milliseconds into the mode.</summary>
            public int T;
            public int Wait, Shapes;
            public double Cut;
            public bool First, Fired, Spoke, Done, Alone;

            public void Go(Mode mode)
            {
                Mode = mode;
                T = 0;
            }

            public void StartRound(int shapes, double cut)
            {
                if (Mode == Mode.Gone)
                    return;
                Shapes = shapes;
                Cut = cut;
                Done = Spoke = Fired = false;
                First = true;
                Wait = 0;
                // (never below the cut, however hard the last hit)
                Floor();
                Go(Mode.Shooting);
            }

            public void Floor()
            {
                if (Host is Enemy e)
                    e.HpFloor = Alone ? 0 : Math.Max(1, (int)(e.MaxHealth * Cut) - 1);
            }

            public bool Below => !Alone && Host is Enemy e && e.Health < e.MaxHealth * Cut;

            public void Hide() => Go(Mode.Hiding);
            public void Show() => Go(Mode.Showing);

            public void WalkTo(float x, float y)
            {
                (X, Y) = (x, y);
                Go(Mode.Walking);
            }

            /// <summary>Given to Malus: a death like any other, for those who fought it.</summary>
            public void Consume(TickTime time)
            {
                Go(Mode.Gone);
                if (!FightShots.Gone(Host))
                    (Host as Enemy)?.Death(ref time);
            }

            public void Leave()
            {
                Go(Mode.Gone);
                if (!FightShots.Gone(Host))
                    Host.World.LeaveWorld(Host);
            }
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invincible(host, true);
            state = new Cultist { Host = host, HomeX = host.X, HomeY = host.Y };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Cultist c || host.World == null)
                return;
            double cx = c.HomeX, cy = c.HomeY, room = ArenaRoom;
            if (Cult.Led(host))
            {
                var f = Cult.FightIn(host.World);
                if (f == null)
                    return;
                f.Bosses.TryAdd(host.ObjectDesc.IdName.Replace("Elder ", ""), c);
                (cx, cy, room) = (f.Cx, f.Cy, Cult.Room);
            }
            else if (!c.Alone)
            {
                c.Alone = true;
                c.StartRound(1, 0);
            }
            c.T += time.ElapsedMsDelta;
            switch (c.Mode)
            {
                case Mode.Shooting:
                    c.Floor();
                    if (c.Alone)
                        c.Shapes = Interregnum.HpShare(host) switch { > 0.65 => 1, > 0.35 => 3, _ => 5 };
                    if (!c.Fired && c.T >= c.Wait && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
                    {
                        var aim = Cult.Aim(host);
                        Cult.Shape(host, time, 0, _shape, aim, aim, c.Shapes, _gap);
                        c.Fired = true;
                        c.T = 0;
                    }
                    if (c.First && c.Fired && c.T >= 200)
                    {
                        c.First = false;
                        FightShots.Invincible(host, false);
                    }
                    if (c.Below || (c.Fired && c.T >= Marble.Cd(host, 1000)))
                    {
                        FightShots.Invincible(host, true);
                        host.Look("SetAlt3");
                        c.Go(c.Below ? Mode.Returning : Mode.Fading);
                    }
                    break;
                case Mode.Fading:
                    Cult.Looks(host, c.T, (200, "SetAlt2"), (400, "SetAlt1"));
                    if (c.T < 1000)
                        break;
                    (c.X, c.Y) = Cult.Hop(host, cx, cy, room, 1, 4);
                    c.Go(Mode.Hopping);
                    break;
                case Mode.Hopping:
                    if (Interregnum.StepTo(host, time, c.X, c.Y, 9) && c.T >= 200)
                        c.Go(Mode.Coming);
                    break;
                case Mode.Coming:
                    Cult.Looks(host, c.T, (0, "SetAlt2"), (200, "SetAlt3"), (400, ""));
                    if (c.T < 400)
                        break;
                    FightShots.Invincible(host, false);
                    c.Wait = Marble.Cd(host, 800);
                    c.Fired = c.First = false;
                    c.Go(Mode.Shooting);
                    break;
                case Mode.Returning:
                    Cult.Looks(host, c.T, (200, "SetAlt2"), (400, "SetAlt4"), (3400, "SetAlt2"), (3600, "SetAlt3"), (3800, ""));
                    if (c.T >= 800)
                        Interregnum.StepTo(host, time, c.HomeX, c.HomeY, 10);
                    if (c.T >= 3600 && !c.Spoke)
                    {
                        c.Spoke = true;
                        if (_lines.Length > c.Shapes / 2)
                            Cult.Say(host, _lines[c.Shapes / 2]);
                    }
                    if (c.T < 3800)
                        break;
                    host.Move(c.HomeX, c.HomeY);
                    c.Done = true;
                    c.Go(Mode.Home);
                    break;
                case Mode.Hiding:
                    Cult.Looks(host, c.T, (0, "SetAlt3"), (200, "SetAlt2"), (400, "SetAlt4"));
                    if (c.T >= 400)
                        c.Go(Mode.Hidden);
                    break;
                case Mode.Showing:
                    Cult.Looks(host, c.T, (0, "SetAlt2"), (200, "SetAlt3"), (400, ""));
                    if (c.T >= 400)
                        c.Go(Mode.Home);
                    break;
                case Mode.Walking:
                    Interregnum.StepTo(host, time, c.X, c.Y, 9);
                    break;
            }
        }
    }

    /// <summary>
    /// Molek. Six seconds on the star's middle with rings of 24 shockwaves and fans of fire; then he comes after the nearest player,
    /// faster than he looks, with wider fans and a ring of ten. All along a fireball every three seconds where a player stands: a
    /// flame burns there until he falls.
    /// </summary>
    internal sealed class MolekFight : Behavior
    {
        private const int HuntAt = 6200, ChaseAt = 6600, FlightMs = 1600;
        private const double ChaseSpeed = 7, ChaseStop = 2;

        private sealed class Fight
        {
            public int T, NextRing = 1200, NextFan = 1200, NextThrow = 400, NextBig = 8600, Fans;
            public bool Hunting;
            public readonly List<Entity> Flames = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Fight();

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.StateStorage.TryGetValue(this, out var o) && o is Fight f)
                foreach (var flame in f.Flames)
                    if (!FightShots.Gone(flame))
                        flame.World.LeaveWorld(flame);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            f.T += time.ElapsedMsDelta;
            var target = Cult.Nearest(host);
            if (!f.Hunting && f.T >= HuntAt)
            {
                f.Hunting = true;
                f.NextFan = f.T;
            }
            if (f.Hunting)
            {
                if (f.T >= f.NextFan)
                {
                    f.NextFan += Marble.Cd(host, 1400);
                    Cult.Fan(host, time, 2, Cult.Aim(host), 4, 20);
                }
                if (f.T >= f.NextBig)
                {
                    f.NextBig += Marble.Cd(host, 4200);
                    Cult.Fan(host, time, 0, Cult.Aim(host), 10, 36);
                }
                if (f.T >= ChaseAt && target != null)
                {
                    double dx = target.X - host.X, dy = target.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > ChaseStop)
                    {
                        var step = Math.Min(Interregnum.Speed(host, ChaseSpeed) * time.ElapsedMsDelta / 1000, d - ChaseStop);
                        host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
                    }
                }
            }
            else
            {
                if (f.T >= f.NextRing)
                {
                    f.NextRing += Marble.Cd(host, 2800);
                    Cult.Fan(host, time, 0, Cult.Aim(host), 24, 15);
                }
                if (f.T >= f.NextFan)
                {
                    f.NextFan += Marble.Cd(host, 600);
                    Cult.Fan(host, time, 2, Cult.Aim(host), f.Fans++ % 2 == 0 ? 3 : 2, 40);
                }
            }
            if (f.T < f.NextThrow)
                return;
            f.NextThrow += Marble.Cd(host, 3000);
            if (target == null)
                return;
            var at = new Position(target.X, target.Y);
            Interregnum.Throw(host, at, 1, 0xFFA500, FlightMs);
            host.World.StartNewTimer(FlightMs, (w, t) =>
            {
                if (!FightShots.Gone(host) && host.World == w)
                    f.Flames.Add(Marble.Spawn(host, Cult.Flame, at.X, at.Y));
            });
        }
    }

    /// <summary>Balaam, whole: fans of five blue bolts, or, one time in four, three great red ones a third of the way round from each other.</summary>
    internal sealed class BalaamOpening : Behavior
    {
        private sealed class Fight
        {
            public int Wait = 1000;
            public bool Red;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Fight { Red = Random.Next(4) == 0 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || (f.Wait -= time.ElapsedMsDelta) > 0)
                return;
            f.Wait += Marble.Cd(host, f.Red ? 1400 : 800);
            if (f.Red)
                Cult.Fan(host, time, 2, Cult.Aim(host), 3, 144);
            else
                Cult.Fan(host, time, 1, Cult.Aim(host), 5, 28);
        }
    }

    /// <summary>Balaam's winged form: back to the star's middle, and there rings of twelve green shots, every other one between the last's.</summary>
    internal sealed class WingedRing : Behavior
    {
        private sealed class Fight
        {
            public int Wait = 800, Rings;
            public float X, Y;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Fight { X = host.X, Y = host.Y };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            var (x, y) = Cult.FightIn(host.World) is { } fight ? (fight.Cx, fight.Cy) : (f.X, f.Y);
            Interregnum.StepTo(host, time, x, y, 3.2);
            if ((f.Wait -= time.ElapsedMsDelta) > 0)
                return;
            f.Wait += Marble.Cd(host, 1600);
            Interregnum.Volley(host, time, 0, 12, 30, f.Rings++ % 2 == 0 ? 180 : 195);
        }
    }

    /// <summary>Balaam's horned form: round its nearest player, always by the same side, about three tiles off.</summary>
    internal sealed class SideStep : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (Cult.Nearest(host) is not { } p)
                return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            var off = Math.Clamp(90 + 30 * (3 - d), 18, 105);
            var a = Math.Atan2(dy, dx) - off * Math.PI / 180;
            var step = Interregnum.Speed(host, d < 2 ? 1.9 : d <= 3.8 ? 4.4 : 6) * time.ElapsedMsDelta / 1000;
            if (step > 0)
                host.ValidateAndMove((float)(host.X + Math.Cos(a) * step), (float)(host.Y + Math.Sin(a) * step));
        }
    }

    /// <summary>
    /// Malus with the others' powers in him. He takes one colour at a time, each its own attack, and is gone from sight and moves
    /// between two. At 60% of his health Azamoth heals him back to it and the colours become the five's own shapes, several shots a
    /// point. At 15% he goes back to the star's middle for his last words and five rings, one a colour, and can be hurt for 4.8
    /// seconds after them, again and again. The Elder one also draws the star in Molek's flames, as he passes 60% and after every
    /// third colour from there.
    /// </summary>
    internal sealed class MalusFinal : Behavior
    {
        private const int Red = 0, Purple = 1, Blue = 2, Yellow = 3, White = 4;
        private const int PentagramMs = 9000;
        private static readonly string[] Looks = { "", "SetAlt2", "SetAlt3", "SetAlt4", "SetAlt5" };
        private static readonly string[] Between = { "SetAlt7", "SetAlt8", "SetAlt9", "SetAlt10", "SetAlt11" };
        private static readonly int[] Early = { Red, Purple, Yellow, White };
        private static readonly int[] RingAt = { 2400, 3600, 4800, 6000, 7200 };
        private static readonly int[] RingColours = { Red, Purple, Yellow, Blue, White };
        // when a colour's volleys come, for those without a steady beat
        private static readonly int[] EarlyYellow = { 800, 2200, 3400 }, LatePurple = { 800, 1600, 2400 }, LateWhite = { 800, 1800, 2400, 3400 };

        private enum Phase { Opening, Colour, Change, Sixty, Pentagram, Fifteen, Rings, Open }

        private sealed class Fight
        {
            public Phase Phase;
            /// <summary>Milliseconds into the phase, now and at the last tick.</summary>
            public int T, Was = -1;
            public int Colour, NextColour = -1, Volleys, Next, SincePentagram;
            /// <summary>Past 60%.</summary>
            public bool Late;
            /// <summary>Invulnerable by his own doing (an Empowered one's shield is not).</summary>
            public bool Guarded, Star;
            public float Cx, Cy, X, Y;
            public double Turn;

            public bool At(int ms) => Was < ms && T >= ms;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Fight { Cx = host.X, Cy = host.Y };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy enemy || host.World == null)
                return;
            f.Was = f.T == 0 ? -1 : f.T;
            f.T += time.ElapsedMsDelta;
            switch (f.Phase)
            {
                case Phase.Opening:
                    if (f.At(200))
                        FightShots.Invincible(host, true);
                    if (f.At(800))
                        Cult.Say(host, "Rise, my friends! Strike them down!");
                    if (f.At(2000))
                    {
                        FightShots.Invincible(host, false);
                        Guard(host, f, true);
                    }
                    if (f.T >= 3200)
                    {
                        Go(host, f, Phase.Colour);
                        // (his first colour began as he came: 4 seconds of it are left)
                        f.T = f.Next = 800;
                    }
                    break;
                case Phase.Colour:
                    Colour(host, enemy, f, time);
                    break;
                case Phase.Change:
                    Cult.Looks(host, f.T, (200, "SetAlt6"), (400, "SetAlt1"), (1600, "SetAlt6"), (1800, f.Star ? "SetAlt7" : Between[f.NextColour]));
                    if (f.At(600))
                        (f.X, f.Y) = f.Star ? (f.Cx, f.Cy) : Cult.Hop(host, f.Cx, f.Cy, Cult.Led(host) ? Cult.Room : 10, 2, 4);
                    if (f.T >= 600)
                        Interregnum.StepTo(host, time, f.X, f.Y, f.Star ? 18 : 9);
                    if (f.T < 2000)
                        break;
                    if (f.Star)
                        StartStar(host, f);
                    else
                        SetColour(host, f);
                    break;
                case Phase.Sixty:
                    Sixty(host, f);
                    break;
                case Phase.Pentagram:
                    Pentagram(host, enemy, f, time);
                    break;
                case Phase.Fifteen:
                    Cult.Looks(host, f.T, (200, "SetAlt6"), (400, "SetAlt1"), (4600, "SetAlt6"), (4800, "SetAlt7"), (5000, ""));
                    if (f.T >= 400)
                        Interregnum.StepTo(host, time, f.Cx, f.Cy, 9);
                    if (f.At(1000))
                        Interregnum.SetShare(host, 0.15);
                    if (f.T < 5000)
                        break;
                    Cult.Say(host, "Even if you are victorious, that... that THING still crawls within the halls! You make an irredeemable mistake by defeating the only people keeping it suppressed!");
                    Go(host, f, Phase.Rings);
                    break;
                case Phase.Rings:
                    for (var k = 0; k < RingAt.Length; k++)
                    {
                        if (f.At(RingAt[k]))
                            Ring(host, time, k);
                        if (k > 0 && f.At(RingAt[k] + 200))
                            host.Look(Looks[RingColours[k]]);
                    }
                    if (f.T < 8600)
                        break;
                    host.Look("");
                    FightShots.Invincible(host, false);
                    enemy.HpFloor = 0;
                    Go(host, f, Phase.Open);
                    break;
                case Phase.Open:
                    if (f.T < 4800)
                        break;
                    FightShots.Invincible(host, true);
                    Go(host, f, Phase.Rings);
                    f.T = 2300;
                    break;
            }
        }

        private static void Go(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.T = f.Volleys = 0;
            (host.World as CultistHideoutWorld)?.Log($"{host.ObjectDesc.IdName}: {phase}{(phase == Phase.Colour ? " " + f.Colour : "")} at {Interregnum.HpShare(host):P0}");
        }

        private static void Guard(Entity host, Fight f, bool on)
        {
            if (f.Guarded == on)
                return;
            f.Guarded = on;
            FightShots.Invulnerable(host, on);
        }

        // out of sight and reach, on the way to the next phase
        private static void Fade(Entity host, Fight f, Phase phase)
        {
            host.Look(Between[f.Colour]);
            FightShots.Invincible(host, true);
            Guard(host, f, false);
            Go(host, f, phase);
        }

        // his next mark, and whether he is there
        private static bool AtMark(Entity host, Enemy enemy, Fight f)
        {
            var mark = f.Late ? 0.15 : 0.6;
            enemy.HpFloor = Math.Max(1, (int)(enemy.MaxHealth * mark) - 1);
            if (f.Guarded || enemy.Health >= enemy.MaxHealth * mark)
                return false;
            Fade(host, f, f.Late ? Phase.Fifteen : Phase.Sixty);
            return true;
        }

        private static void Colour(Entity host, Enemy enemy, Fight f, TickTime time)
        {
            if (AtMark(host, enemy, f))
                return;
            if (f.T >= f.Next)
                Attack(host, f, time);
            if (f.T < 4800)
                return;
            f.Star = f.Late && Marble.Elder(host) && ++f.SincePentagram >= 3;
            f.NextColour = Pick(f);
            Fade(host, f, Phase.Change);
        }

        private static int Pick(Fight f)
        {
            int c;
            do
                c = f.Late ? Random.Next(5) : Early[Random.Next(Early.Length)];
            while (c == f.Colour);
            return c;
        }

        private static void SetColour(Entity host, Fight f)
        {
            f.Colour = f.NextColour;
            host.Look(Looks[f.Colour]);
            FightShots.Invincible(host, false);
            f.Turn = 0;
            f.Next = 800;
            Go(host, f, Phase.Colour);
        }

        private static void Sixty(Entity host, Fight f)
        {
            if (f.At(100))
            {
                f.Late = true;
                f.NextColour = Pick(f);
            }
            Cult.Looks(host, f.T, (200, "SetAlt6"), (400, "SetAlt1"), (800, "SetAlt12"), (1000, "SetAlt6"), (1200, "SetAlt7"), (1400, ""),
                (2000, "SetAlt7"), (2200, "SetAlt6"), (2400, "SetAlt12"), (2600, "SetAlt1"), (3000, "SetAlt6"), (3200, Between[Math.Max(0, f.NextColour)]));
            if (f.At(800))
                Interregnum.SetShare(host, 0.6);
            if (f.At(1200))
                Cult.Say(host, "Azamoth will protect me!");
            if (f.At(1400))
            {
                FightShots.Invincible(host, false);
                Guard(host, f, true);
            }
            if (f.At(2000))
            {
                Guard(host, f, false);
                FightShots.Invincible(host, true);
            }
            if (f.T < 3400)
                return;
            if (Marble.Elder(host))
            {
                f.Star = true;
                Go(host, f, Phase.Change);
            }
            else
                SetColour(host, f);
        }

        // ---- the Elder one's own: flames on the star's five points, then on the five between, and two five-armed spirals through them

        private static void StartStar(Entity host, Fight f)
        {
            f.SincePentagram = 0;
            f.Star = false;
            f.Colour = Red;
            host.Look("");
            FightShots.Invincible(host, false);
            Cult.Say(host, "The star is drawn in fire. Stand in it, and burn with it!");
            FightShots.Flash(host, 0xFF0000, 0.3f, 6);
            Go(host, f, Phase.Pentagram);
        }

        private static void Pentagram(Entity host, Enemy enemy, Fight f, TickTime time)
        {
            if (AtMark(host, enemy, f))
                return;
            for (var k = 0; k < 5; k++)
            {
                if (f.At(500))
                    Flame(host, 270 + 72 * k, 6, PentagramMs - 500);
                if (f.At(2500))
                    Flame(host, 306 + 72 * k, 3, PentagramMs - 2500);
            }
            for (var k = 0; 2000 + 450 * k < PentagramMs; k++)
                if (f.At(2000 + 450 * k))
                    Interregnum.Volley(host, time, 5, 5, 72, 270 + 9 * k);
            for (var k = 0; 2000 + 700 * k < PentagramMs; k++)
                if (f.At(2000 + 700 * k))
                    Interregnum.Volley(host, time, 1, 5, 72, 306 - 6 * k);
            if (f.T < PentagramMs)
                return;
            f.NextColour = Pick(f);
            Fade(host, f, Phase.Change);
        }

        private static void Flame(Entity host, double angle, double radius, int left)
        {
            const int flight = 1500;
            var a = angle * Math.PI / 180;
            var at = new Position((float)(host.X + Math.Cos(a) * radius), (float)(host.Y + Math.Sin(a) * radius));
            Interregnum.Throw(host, at, 1, 0xFF4400, flight);
            host.World.StartNewTimer(flight, (w, t) =>
            {
                if (FightShots.Gone(host) || host.World != w)
                    return;
                var flame = Marble.Spawn(host, Cult.Flame, at.X, at.Y);
                w.StartNewTimer(left - flight, (w2, t2) =>
                {
                    if (!FightShots.Gone(flame))
                        w2.LeaveWorld(flame);
                });
            });
        }

        // ---- the colours

        private static void Beat(Entity host, Fight f, int ms) => f.Next += Marble.Cd(host, ms);

        private static void Beat(Entity host, Fight f, int[] at) =>
            f.Next = f.Volleys + 1 < at.Length ? 800 + Marble.Cd(host, at[f.Volleys + 1] - 800) : int.MaxValue;

        private static void Attack(Entity host, Fight f, TickTime time)
        {
            var aim = Cult.Aim(host);
            if (f.Late)
                AttackLate(host, f, time, aim);
            else
                switch (f.Colour)
                {
                    case Red:
                        Cult.Fan(host, time, 5, aim, f.Volleys % 2 == 0 ? 8 : 7, 20);
                        Beat(host, f, 400);
                        break;
                    case Purple:
                        Interregnum.Volley(host, time, 9, 16, 22.5, 270);
                        Beat(host, f, 1400);
                        break;
                    case White:
                        var k = f.Volleys % 10;
                        Cult.Fan(host, time, 8, 330 + 12 * (k <= 5 ? k : 10 - k), 6, 60);
                        Beat(host, f, 200);
                        break;
                    default:
                        Cult.Fan(host, time, 7, aim);
                        Cult.Fan(host, time, 7, aim);
                        Cult.Fan(host, time, 7, aim - 25);
                        Beat(host, f, EarlyYellow);
                        break;
                }
            f.Volleys++;
        }

        private static void AttackLate(Entity host, Fight f, TickTime time, double aim)
        {
            switch (f.Colour)
            {
                case Yellow:
                    Cult.Shape(host, time, 2, Cult.Pentagon, aim, aim, 3, 30);
                    Beat(host, f, 600);
                    if (f.Volleys >= 5)
                        f.Next = int.MaxValue;
                    break;
                case Blue:
                    for (var d = 0; d < 360; d += 45)
                        Cult.Shape(host, time, 3, Cult.Triangle, f.Turn + d, f.Turn + d);
                    f.Turn = f.Turn == 0 ? 22.5 : 0;
                    Beat(host, f, 1400);
                    break;
                case Red:
                    Cult.Shape(host, time, 0, Cult.Circle8, 0, 0, 7, 50);
                    Beat(host, f, 1200);
                    if (f.Volleys >= 3)
                        f.Next = int.MaxValue;
                    break;
                case Purple:
                    Cult.Shape(host, time, 1, Cult.Cross, aim, aim, 5, 40);
                    Beat(host, f, LatePurple);
                    break;
                default:
                    Cult.Shape(host, time, 4, Cult.Square, 45 * f.Volleys, 45 * f.Volleys + 135, 4, 90);
                    Beat(host, f, LateWhite);
                    break;
            }
        }

        // the five last rings, one in each of the five's shapes
        private static void Ring(Entity host, TickTime time, int k)
        {
            switch (k)
            {
                case 0: Cult.Shape(host, time, 0, Cult.Circle8, 0, 0, 7, 50); break;
                case 1: Cult.Shape(host, time, 1, Cult.Cross, 19.9, 20, 9, 40); break;
                case 2: Cult.Shape(host, time, 2, Cult.Pentagon, 0, 0, 5, 72); break;
                case 3:
                    for (var d = 0; d < 360; d += 45)
                        Cult.Shape(host, time, 3, Cult.Triangle, d, d);
                    break;
                default: Cult.Shape(host, time, 4, Cult.Square, 0, 330, 6, 60); break;
            }
        }
    }

    /// <summary>A follower in the corridors stands Invulnerable until someone comes within 11 tiles; one raised by a circle, or met
    /// outside the Hideout, only for a moment.</summary>
    internal sealed class CultistWake : Transition
    {
        private const double Near = 11;
        private const int RaisedMs = 400;

        public CultistWake(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var t = (state is int was ? was : 0) + time.ElapsedMsDelta;
            state = t;
            return Marble.OrderOf<Cult.Raised>(host) != null || !Cult.Led(host) ? t >= RaisedMs : host.GetNearestEntity(Near, null) != null;
        }
    }

    /// <summary>The White Cultist's cross: four shots, swinging 18 degrees a volley, five one way and five back.</summary>
    internal sealed class SwingingCross : Behavior
    {
        private sealed class Swing { public int Wait, Volleys; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Swing();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Swing s || (s.Wait -= time.ElapsedMsDelta) > 0 || host.HasConditionEffect(ConditionEffectIndex.Stunned))
                return;
            s.Wait = Marble.Cd(host, 400);
            if (host.GetNearestEntity(20, null) == null)
                return;
            var k = s.Volleys++ % 10;
            Interregnum.Volley(host, time, 0, 4, 90, 180 + 18 * (k <= 5 ? k : 10 - k));
        }
    }

    /// <summary>The White Cultist's care: every ten seconds, up to 1500 health to itself and each hurt follower within 8 tiles.</summary>
    internal sealed class CultistHeal : Behavior
    {
        private const int Amount = 1500, EveryMs = 10000, LookMs = 1000;
        private const double Reach = 8;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = EveryMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var wait = (state is int w ? w : EveryMs) - time.ElapsedMsDelta;
            if (wait <= 0)
            {
                var healed = false;
                foreach (var e in host.GetNearestEntitiesByGroup(Reach, "Cult Cultists").OfType<Enemy>().ToList())
                {
                    if (e.Dead || e.Health <= 0 || e.Health >= e.MaxHealth)
                        continue;
                    healed = true;
                    var n = Math.Min(Amount, e.MaxHealth - e.Health);
                    e.Health += n;
                    host.World.BroadcastIfVisible(new ShowEffect()
                    {
                        EffectType = EffectType.Trail, TargetObjectId = host.Id, Pos1 = new Position(e.X, e.Y), Color = new ARGB(0xffffffff)
                    }, host);
                    host.World.BroadcastIfVisible(new ShowEffect() { EffectType = EffectType.Potion, TargetObjectId = e.Id, Color = new ARGB(0xffffffff) }, e);
                    host.World.BroadcastIfVisible(new Notification() { ObjectId = e.Id, Message = "+" + n, Color = new ARGB(0xff00ff00) }, e);
                }
                wait = healed ? EveryMs : LookMs;
            }
            state = wait;
        }
    }

    /// <summary>The Black Cultist's three demons, one of each, by it while anyone is within 20 tiles; a fallen one is back in a moment.</summary>
    internal sealed class DemonKeeper : Behavior
    {
        private const int BackMs = 400;
        private static readonly string[] Kinds = { "LH Fire Demon", "LH Ice Demon", "LH Lightning Demon" };

        private sealed class Kept
        {
            public readonly Entity[] Demons = new Entity[3];
            public readonly int[] Wait = new int[3];
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Kept();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Kept s || host.World == null || host.GetNearestEntity(20, null) == null)
                return;
            for (var i = 0; i < Kinds.Length; i++)
            {
                if (!FightShots.Gone(s.Demons[i]) || (s.Wait[i] -= time.ElapsedMsDelta) > 0)
                    continue;
                double a = Random.NextDouble() * Math.PI * 2, r = 0.6 + Random.NextDouble() * 1.9, x = host.X + Math.Cos(a) * r, y = host.Y + Math.Sin(a) * r;
                if (!host.World.IsPassable(x, y))
                    (x, y) = (host.X, host.Y);
                s.Demons[i] = Marble.Spawn(host, Kinds[i], x, y);
                s.Wait[i] = BackMs;
            }
        }
    }
}
