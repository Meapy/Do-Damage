using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.utils;

// The Lost Halls' two bosses, the Marble Defender and the Marble Colossus, from Exalted Sanctum's
// MarbleColossus.cs (AGPL-3.0, as this repository); BehaviorDb.LostHalls.cs gives them to their
// monsters, with what each drops. Angles are degrees, 0 east and 90 south; a volley's angle is its
// first shot's, the rest follow `gap` degrees apart. The Elder versions bring the Elder helpers and
// attack a third more often.
namespace WorldServer.logic.behaviors
{
    /// <summary>What the Colossus's helpers share with it: the room's middle, the phase, how the pillars shoot.</summary>
    internal sealed class ColossusRoom
    {
        public Entity Boss;
        public float Cx, Cy;
        public PillarMode Mode = PillarMode.Fixed;
        /// <summary>The fight's clock when the pillars were told to change (a flash, then the new shots).</summary>
        public int ModeChangedAt = -1;
        /// <summary>Milliseconds since the Colossus woke.</summary>
        public int Clock;
        public bool Dead;

        /// <summary>Its fight is over: it has fallen, or left the world another way.</summary>
        public bool Over => Dead || FightShots.Gone(Boss);
    }

    internal enum PillarMode { Fixed, Turning, Strong, Gold, Void }

    internal static class Marble
    {
        /// <summary>The room is 31 tiles across; its shots and chases reach anyone in it.</summary>
        public const double Range = 30;
        public const string Colossus = "LH Marble Colossus", Defender = "LH Marble Defender", Statue = "LH Marble Defender S",
            Pillar = "LH Colossus Pillar", LaserA = "LH Marble Colossus Laser A", LaserB = "LH Marble Colossus Laser B", Rift = "LH Vial Effect";
        /// <summary>The pillars' and coloured rocks' seven colours, by look. A colour's shots are ids 2c and 2c + 1 on a pillar, c on a rock.</summary>
        public static readonly int[] Colours = { 0, 1, 2, 3, 4, 6, 7 };

        private static readonly ConditionalWeakTable<Entity, object> Orders = new ConditionalWeakTable<Entity, object>();

        public static bool Elder(Entity host) => host.ObjectDesc.IdName.Contains("Elder ");

        /// <summary>The host's version of a helper: its Elder copy beside an Elder host, where there is one.</summary>
        public static string Id(Entity host, string id) =>
            Elder(host) && host.GameServer.Resources.GameData.IdToObjectType.ContainsKey("Elder " + id) ? "Elder " + id : id;

        /// <summary>The time between two of the host's attacks.</summary>
        public static int Cd(Entity host, int ms) => Elder(host) ? ms * 3 / 4 : ms;

        public static T OrderOf<T>(Entity e) where T : class => Orders.TryGetValue(e, out var o) ? o as T : null;

        public static Entity Spawn(Entity host, string id, double x, double y, object order = null)
        {
            var e = Entity.Resolve(host.GameServer, Id(host, id));
            if (order != null)
                Orders.Add(e, order);
            e.Move((float)x, (float)y);
            host.World.EnterWorld(e);
            return e;
        }

        public static Entity Nearest(Entity host) => host.GetNearestEntity(Range, null);

        public static void Look(Entity e, int colour) => e.Look(colour <= 0 ? "" : "SetAlt" + colour);

        public static void Fire(Entity host, TickTime time, int id, double first, int count, double gap) =>
            Interregnum.Volley(host, time, id, count, gap, first);

        /// <summary>count shots, gap apart, centred on the nearest player (and offset further round).</summary>
        public static void Aimed(Entity host, TickTime time, int id, int count, double gap, double offset = 0)
        {
            if (Nearest(host) is { } p)
                Fire(host, time, id, Interregnum.AngleTo(host, p) + offset - gap * (count - 1) / 2, count, gap);
        }

        /// <summary>Round (cx, cy) at a radius, so many degrees a second (negative: anticlockwise on the screen), sliding out or in to it at
        /// `radial` tiles a second.</summary>
        public static void Orbit(Entity host, double cx, double cy, double radius, double degrees, double radial, int ms)
        {
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx), step = radial * ms / 1000.0;
            r = r < radius ? Math.Min(radius, r + step) : Math.Max(radius, r - step);
            a += degrees * Math.PI / 180 * ms / 1000.0;
            host.Move((float)(cx + Math.Cos(a) * r), (float)(cy + Math.Sin(a) * r));
        }
    }

    /// <summary>Something done first at firstMs and then every periodMs (0: once), until lastMs; it is told how often it was done before.</summary>
    internal sealed class FightClock
    {
        private int _next, _count;
        private readonly int _period, _last;
        private readonly Action<int> _act;

        public FightClock(int firstMs, int periodMs, Action<int> act, int lastMs = int.MaxValue)
        {
            _next = firstMs;
            _period = periodMs;
            _act = act;
            _last = lastMs;
        }

        public bool Repeats => _period > 0;

        /// <summary>Does what's due by ms. What a clock does may change the list (a new phase clears it and adds its own): the walk stops
        /// there, and the new clocks run from the next tick.</summary>
        public static void Run(List<FightClock> clocks, int ms)
        {
            var count = clocks.Count;
            for (var i = 0; i < clocks.Count; i++)
            {
                var c = clocks[i];
                while (c._next <= ms && c._next <= c._last)
                {
                    c._next = c._period > 0 ? c._next + c._period : int.MaxValue;
                    c._act(c._count++);
                    if (clocks.Count != count || clocks[i] != c)
                        return;
                }
            }
        }
    }

    // ---- the Marble Defender --------------------------------------------------------------------------------------------

    /// <summary>
    /// The Marble Defender bars the way to the Colossus with his line of statues. Invulnerable until a player comes within 6 tiles and
    /// has heard him out, he fires a spear from every statue of the line straight into the room. First a gap of two rows that moves a
    /// row each wave; under two thirds of his health a line every second with one gap or two; under a third slower lines, and the two
    /// statues in the far corners fan spears across the room as well. His statues fall with him.
    /// </summary>
    internal sealed class MarbleDefenderFight : Behavior
    {
        public const double WakeRange = 6;
        public const int Rows = 17;

        private enum Phase { Asleep, Waking, One, Two, Three }

        /// <summary>The rows each later line leaves open.</summary>
        public static readonly int[][] Lines =
        {
            new[] { 2, 4, 6, 8, 10, 12, 14 }, new[] { 0, 1, 2, 3 }, new[] { 13, 14, 15, 16 }, new[] { 2, 3, 4, 12, 13, 14 }, new[] { 7, 8, 9 }
        };

        private sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms;
            // the way he faces, into the room
            public double Fx = -1, Fy;
            public readonly List<FightClock> Clocks = new List<FightClock>();
            public int Gap, GapStep = 1;
            public List<Entity> Corners = new List<Entity>();
            public TickTime Time;
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            var world = host.World;
            if (world == null)
                return;
            FightShots.Say(host, "I can protect your world no longer. You are now responsible for the fate of the realm.");
            var statues = Statues(host, 24);
            world.StartNewTimer(200, (w, t) =>
            {
                foreach (var s in statues)
                    if (!FightShots.Gone(s))
                        w.LeaveWorld(s);
            });
            (world as LostHallsWorld)?.DefenderDied(host);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invulnerable(host, true);
            state = new Fight();
        }

        private static List<Entity> Statues(Entity host, double range) =>
            host.World.StaticObjects.Values.Where(e => !FightShots.Gone(e) && e.ObjectDesc.IdName.EndsWith(Marble.Statue) && e.DistTo(host) <= range)
                .Cast<Entity>().ToList();

        // he faces the two statues in the room's far corners
        private static void Face(Entity host, Fight f)
        {
            var far = Statues(host, 20).Where(s => s.DistTo(host) > 12).ToList();
            if (far.Count > 0)
            {
                double mx = far.Average(s => s.X) - host.X, my = far.Average(s => s.Y) - host.Y;
                (f.Fx, f.Fy) = Math.Abs(mx) >= Math.Abs(my) ? (Math.Sign(mx), 0) : (0, Math.Sign(my));
            }
            f.Corners = far.OrderBy(s => s.DistTo(host)).Take(2).ToList();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy)
                return;
            f.Time = time;
            f.Ms += time.ElapsedMsDelta;
            var hp = Interregnum.HpShare(host);
            switch (f.Phase)
            {
                case Phase.Asleep:
                    f.Ms = 0;
                    if (host.GetNearestEntity(WakeRange, null) == null)
                        return;
                    Face(host, f);
                    (host.World as LostHallsWorld)?.DefenderWakes();
                    FightShots.Say(host, "You know not what awaits behind this wall. Please, turn back before you regret your actions.");
                    f.Phase = Phase.Waking;
                    return;
                case Phase.Waking:
                    if (f.Ms < 5000)
                        return;
                    FightShots.Say(host, "I wish only to protect you. Forgive me, but I have no other choice.");
                    Start(host, f, Phase.One);
                    return;
                case Phase.One when hp <= 2.0 / 3:
                    FightShots.Say(host, "Your confidence is gravely misplaced, heroes.");
                    Start(host, f, Phase.Two);
                    break;
                case Phase.Two when hp <= 1.0 / 3:
                    FightShots.Say(host, "Do not allow this evil to escape!");
                    Start(host, f, Phase.Three);
                    break;
            }
            FightClock.Run(f.Clocks, f.Ms);
        }

        private static void Start(Entity host, Fight f, Phase p)
        {
            f.Phase = p;
            f.Ms = 0;
            f.Clocks.Clear();
            if (p == Phase.One)
            {
                f.Clocks.Add(new FightClock(2200, 0, n => FightShots.Invulnerable(host, false)));
                f.Clocks.Add(new FightClock(800, Marble.Cd(host, 400), n => Wave(host, f, Sweep(f))));
                return;
            }
            f.Clocks.Add(new FightClock(200, 0, n => FightShots.Invulnerable(host, true)));
            f.Clocks.Add(new FightClock(2200, 0, n => FightShots.Invulnerable(host, false)));
            f.Clocks.Add(new FightClock(1400, Marble.Cd(host, p == Phase.Two ? 1000 : 1800), n => Wave(host, f, Lines[Random.Next(Lines.Length)])));
            if (p == Phase.Three)
                f.Clocks.Add(new FightClock(0, Marble.Cd(host, 3000), n => Fans(host, f)));
        }

        // the first lines' gap: a row open at first, then two, a row further each wave and back at the end
        private static int[] Sweep(Fight f)
        {
            var at = f.Gap;
            f.Gap += f.GapStep;
            if (f.Gap > Rows)
                (f.Gap, f.GapStep) = (Rows - 1, -1);
            else if (f.Gap < 0)
                (f.Gap, f.GapStep) = (1, 1);
            return new[] { at - 1, at };
        }

        private static void Wave(Entity host, Fight f, int[] open)
        {
            var angle = Math.Atan2(f.Fy, f.Fx) * 180 / Math.PI;
            for (var row = 0; row < Rows; row++)
            {
                if (open.Contains(row))
                    continue;
                // row 0 is 8 tiles to his right, which is (-Fy, Fx)
                var k = Rows / 2 - row;
                Interregnum.Volley(host, f.Time, 0, 1, 0, angle, new Position((float)(host.X - f.Fy * k), (float)(host.Y + f.Fx * k)));
            }
        }

        // each corner statue fans six spears across its quarter of the room
        private static void Fans(Entity host, Fight f)
        {
            var back = Math.Atan2(-f.Fy, -f.Fx) * 180 / Math.PI;
            foreach (var c in f.Corners)
            {
                if (FightShots.Gone(c))
                    continue;
                // over 0: the statue is on his right
                var side = Math.Sign((c.X - host.X) * -f.Fy + (c.Y - host.Y) * f.Fx);
                var other = Math.Atan2(-f.Fx * side, f.Fy * side) * 180 / Math.PI;
                var d = ((other - back) % 360 + 360) % 360;
                Interregnum.Volley(host, f.Time, 1, 6, 15, d < 180 ? back : other, new Position(c.X, c.Y));
            }
        }
    }

    // ---- the Marble Colossus --------------------------------------------------------------------------------------------

    /// <summary>
    /// The Marble Colossus lives twice. Each mark of its health ends a phase: its line, two seconds Invulnerable with its health set to
    /// the mark, and the next phase's shots. Four phases are its Marble Cores' (one, two, two and three of them): nothing hurts it while
    /// one is left. Four pillars rise at the room's corners every 35 seconds. At a tenth of its health the gold drains out of it; then it
    /// stands whole again, and rages: one of four attacks at a time, a part of its body turning void at each fifth of its health, until at
    /// a tenth the Void takes it. As it wakes it walls up the way in (LostHallsWorld.Seal).
    /// The Elder one stops once in its rage, at two fifths of its health, for its Reckoning. One raised by a Necromantic Relic wakes
    /// faster and seals nothing.
    /// </summary>
    internal sealed class MarbleColossusFight : Behavior
    {
        public const double WakeRange = 10;
        /// <summary>From its first eye to its first line.</summary>
        public const int WakingMs = 16000, RaisedWakingMs = 4000;
        public const int PillarsEveryMs = 35000, AttackMs = 9000, ReckoningMs = 13000;

        internal enum P
        {
            Asleep, Waking, Bulwark, Fatuus, CastOff, Begone, Insolentia, Brace, Core1, Call, Sanguis, Pestis, Pillars, Core2, Sunlight,
            Core3, Duty, Magia, Fear, Dying, Core4, Cannot, Regain, Rage, End
        }

        private static readonly Dictionary<P, string> Lines = new Dictionary<P, string>
        {
            [P.Bulwark] = "Look upon my mighty bulwark.",
            [P.Fatuus] = "You doubt my strength? FATUUS! I will destroy you!",
            [P.CastOff] = "I cast you off!",
            [P.Begone] = "Your fervent attacks are no match for my strength! BEGONE!",
            [P.Insolentia] = "INSOLENTIA! Darkness will consume you!",
            [P.Brace] = "Brace for your demise!",
            [P.Core1] = "Futility!",
            [P.Call] = "Call of voice, for naught. Plea of mercy, for naught. None may enter this chamber and live!",
            [P.Sanguis] = "SANGUIS! OSSE! CARO! Feel it rend from your body!",
            [P.Pestis] = "PESTIS! The darkness consumes!",
            [P.Pillars] = "Enough! Pillars, serve your purpose!",
            [P.Core2] = "Perish, blights upon this realm!",
            [P.Sunlight] = "You have seen your last glimpse of sunlight!",
            [P.Core3] = "PATI! The prohibited arts allow untold power!",
            [P.Duty] = "It is my duty to protect these catacombs! You dare threaten my purpose?",
            [P.Magia] = "Magia saps from my body... My immense physical strength STILL REMAINS!",
            [P.Fear] = "Fear the halls!",
            [P.Dying] = "I... I am... Dying...",
            [P.Core4] = "You... YOU WILL COME WITH ME!",
            [P.Cannot] = "No, I cannot...",
            [P.Regain] = "...!",
            [P.Rage] = "I CANNOT FAIL MY PURPOSE!",
        };
        private const string LastLine = "I feel myself... slipping... into the void... it is so... dark...";
        private const string ReckoningLine = "THESE HALLS WERE BUILT TO OUTLAST YOU. THEY WILL.";

        /// <summary>The mark that ends each phase of its first life; the Cores' phases end with the last Core.</summary>
        internal static readonly Dictionary<P, double> Ends = new Dictionary<P, double>
        {
            [P.Bulwark] = 0.94, [P.Fatuus] = 0.88, [P.CastOff] = 0.82, [P.Begone] = 0.76, [P.Insolentia] = 0.70, [P.Brace] = 0.64,
            [P.Call] = 0.58, [P.Sanguis] = 0.52, [P.Pestis] = 0.46, [P.Pillars] = 0.40, [P.Sunlight] = 0.34, [P.Duty] = 0.28,
            [P.Magia] = 0.22, [P.Fear] = 0.16, [P.Dying] = 0.10,
        };

        private static readonly HashSet<P> Armoured = new HashSet<P> { P.Bulwark, P.CastOff, P.Begone, P.Brace, P.Sunlight, P.Duty, P.Magia, P.Fear, P.Dying };
        private static readonly HashSet<P> CorePhases = new HashSet<P> { P.Core1, P.Core2, P.Core3, P.Core4 };

        private enum Going { Nowhere, Centre, Chase, Circle, Wander }
        internal enum RageAttack { Streams, Lunge, Wander, Chase, Reckoning }

        internal sealed class Fight
        {
            public P Phase = P.Asleep;
            public int Ms;
            public ColossusRoom Room;
            public readonly List<FightClock> Clocks = new List<FightClock>();
            public int Moves;
            public double Speed, WanderX, WanderY;
            public bool Roaming;
            public int NextPillars;
            public Entity LaserA, LaserB;
            public List<Entity> Cores = new List<Entity>();
            public readonly List<ColourOrder> Coloured = new List<ColourOrder>();
            public double RageMark = 0.8;
            /// <summary>The parts of its body gone void in the rage, 0 to 4.</summary>
            public int Voided;
            public int AttackLeft;
            public bool Attacking, Raised;
            public TickTime Time;
        }

        private static void Go(Fight f, Going to, double speed = 7)
        {
            f.Moves = (int)to;
            f.Speed = speed;
            f.Roaming = false;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invulnerable(host, true);
            // no hit ends it before its last phase has: that one decides when it falls
            if (host is Enemy e)
                e.HpFloor = 1;
            state = new Fight { Room = new ColossusRoom { Boss = host, Cx = host.X, Cy = host.Y } };
        }

        // however it falls, the tear into the Void is left in the middle and its helpers go
        public override void OnDeath(Entity host, ref TickTime time)
        {
            var world = host.World;
            if (world == null)
                return;
            var room = host.StateStorage.TryGetValue(this, out var s) && s is Fight f ? f.Room : new ColossusRoom { Cx = host.X, Cy = host.Y };
            room.Dead = true;
            (world as LostHallsWorld)?.ColossusDied(host);
            // (one raised where it fell may find the first one's tear still open)
            if (!host.Spawned && !world.IdName.Contains("Arena")
                && !world.StaticObjects.Values.Concat<Entity>(world.Enemies.Values).Any(e => !FightShots.Gone(e) && e.ObjectDesc.IdName.EndsWith(Marble.Rift)))
                Marble.Spawn(host, Marble.Rift, room.Cx, room.Cy);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy e)
                return;
            f.Time = time;
            f.Ms += time.ElapsedMsDelta;
            f.Room.Clock += time.ElapsedMsDelta;
            if (f.Phase == P.Asleep)
            {
                f.Ms = f.Room.Clock = 0;
                if (host.GetNearestEntity(WakeRange, null) != null)
                    Wake(host, f, e.Empowered != null);
                return;
            }
            Pillars(host, f);
            var hp = Interregnum.HpShare(host);
            if (f.Phase == P.Rage)
            {
                if (hp <= 0.10)
                    Enter(host, f, P.End);
                else if (hp <= f.RageMark)
                    LosePart(host, f);
            }
            else if (Ends.TryGetValue(f.Phase, out var end) ? hp <= end : CorePhases.Contains(f.Phase) && f.Ms > 400 && f.Cores.All(FightShots.Gone))
                Enter(host, f, f.Phase + 1);
            FightClock.Run(f.Clocks, f.Ms);
            if (FightShots.Gone(host))
                return;
            if (f.Phase == P.Rage && f.Attacking && (f.AttackLeft -= time.ElapsedMsDelta) <= 0)
                Attack(host, f, (RageAttack)Random.Next(4));
            Step(host, f);
        }

        // its eyes light one by one, two slow white flashes, and the way in walls up in three goes, the last as it speaks
        private static void Wake(Entity host, Fight f, bool raised)
        {
            f.Phase = P.Waking;
            f.Raised = raised;
            f.LaserA = Marble.Spawn(host, Marble.LaserA, host.X, host.Y);
            f.LaserB = Marble.Spawn(host, Marble.LaserB, host.X, host.Y);
            host.Look("SetAlt1");
            var eye = raised ? 400 : 1600;
            f.Clocks.Add(new FightClock(eye, eye, n => host.Look(n < 3 ? "SetAlt" + (n + 2) : ""), eye * 4));
            if (!raised)
            {
                f.Clocks.Add(new FightClock(6200, 3600, n => FightShots.Flash(host, 0xFFFFFF, 0.6f, 20), 9800));
                f.Clocks.Add(new FightClock(WakingMs - 6000, 3000, n => (host.World as LostHallsWorld)?.Seal(host, n + 1), WakingMs));
            }
            f.Clocks.Add(new FightClock(raised ? RaisedWakingMs : WakingMs, 0, n => Enter(host, f, P.Bulwark)));
        }

        private static void Later(Fight f, int ms, Action act) => f.Clocks.Add(new FightClock(ms, 0, n => act()));

        private static void Enter(Entity host, Fight f, P p)
        {
            var from = f.Phase;
            f.Phase = p;
            f.Ms = 0;
            f.Clocks.Clear();
            Go(f, Going.Nowhere);
            (host.World as LostHallsWorld)?.Log($"the Colossus: {p}");
            if (Lines.TryGetValue(p, out var line))
                FightShots.Say(host, line);
            // blue while its Cores guard it
            if (CorePhases.Contains(p))
                FightShots.Flash(host, 0x0000FF, p == P.Core4 ? 0.6f : 0.8f, 1000);
            else if (CorePhases.Contains(from) || p == P.Bulwark)
                FightShots.Flash(host, 0xFFFFFF, 0, 0);
            if (p == P.End)
            {
                End(host, f);
                return;
            }
            var opens = !CorePhases.Contains(p) && p != P.Cannot && p != P.Regain;
            Later(f, 200, () =>
            {
                FightShots.Invulnerable(host, true);
                host.SetCondition(ConditionEffectIndex.Armored, opens && (Armoured.Contains(p) || p == P.Rage));
                // each phase starts at the mark the one before ended at, whatever the last hits did past it
                if (Ends.TryGetValue(from, out var mark))
                    Interregnum.SetShare(host, mark);
            });
            if (opens)
                Later(f, p == P.Bulwark ? 1600 : 2200, () => FightShots.Invulnerable(host, false));
            Attacks(host, f, p);
        }

        // ---- each phase's shots and moves

        private static void Attacks(Entity host, Fight f, P p)
        {
            var room = f.Room;
            // an attack first at firstMs and then every periodMs, which the Elder one's hurries
            void Every(int firstMs, int periodMs, Action<int> act, int lastMs = int.MaxValue) =>
                f.Clocks.Add(new FightClock(firstMs, Marble.Cd(host, periodMs), act, lastMs));
            void Fire(int id, double first, int count, double gap) => Marble.Fire(host, f.Time, id, first, count, gap);
            void Aim(int id, int count, double gap, double offset = 0) => Marble.Aimed(host, f.Time, id, count, gap, offset);
            void SlowRings(int firstMs, int periodMs) => Every(firstMs, periodMs, n => Fire(10, n % 2 == 0 ? 180 : 185, 36, 10));
            void Rock(int n, double x, double y, ColourOrder order)
            {
                f.Coloured.Add(order);
                Marble.Spawn(host, "LH Colossus Rock " + n, x, y, order);
            }

            switch (p)
            {
                case P.Bulwark:
                    // the first four pillars with its line, then every 35 s; two rings by turns
                    f.NextPillars = 0;
                    Every(800, 1600, n => Fire(0, n % 2 == 0 ? 180 : 195, 12, 30));
                    break;
                case P.Fatuus:
                    // it chases, a cross of fans at the nearest player
                    Go(f, Going.Chase, 6);
                    Every(1200, 1600, n =>
                    {
                        for (var k = 0; k < 4; k++)
                            Aim(1, 5, 6, k * 90);
                    });
                    Every(1200, 3200, n => Fire(2, 180, 8, 45));
                    break;
                case P.CastOff:
                    // a fan that turns a quarter each time
                    Go(f, Going.Centre);
                    Every(2000, 5000, n => PopRocks(host, f, 3));
                    Every(2000, 1400, n => Fire(1, 324 + 90 * n, 12, 6));
                    break;
                case P.Begone:
                    // six laser arms turning
                    Every(0, 200, n => Lasers(f, 300 + 2.5 * n));
                    Every(1400, 2400, n => Fire(4, 180, 16, 22.5));
                    Every(1400, 2800, n => Aim(5, 3, 30));
                    break;
                case P.Insolentia:
                    // round the room, wheels flung back to back, bombs at the nearest player
                    Go(f, Going.Circle);
                    Every(1400, 400, n => Fire(7, 180 + 10 * n, 2, 180));
                    Every(1400, 1600, n => Fire(6, 90, 1, 0));
                    Every(1400, 1000, n => Bomb(host, 5));
                    break;
                case P.Brace:
                    Go(f, Going.Centre);
                    Every(1400, 5000, n => PopRocks(host, f, 4));
                    Every(1400, 400, n => Fire(8, 180 + 5 * n, 4, 90));
                    break;
                case P.Core1:
                    Go(f, Going.Centre);
                    Cores(host, f, 1, new CoreOrder(false, 9, -32));
                    Every(1800, 2600, n => Fire(9, 180, 36, 10));
                    SlowRings(1800, 2000);
                    Every(0, 2400, n => PopRocks(host, f, 2));
                    break;
                case P.Call:
                    // a coloured rock goes round the room, spinning out its colour's shots
                    Go(f, Going.Chase, 3);
                    Every(1200, 4000, n => Fire(11, 180, 16, 22.5));
                    Rock(10, host.X, host.Y, new ColourOrder(room, 2, 180, 20, 9, 180, 5400) { Radius = 6, Speed = -38 });
                    break;
                case P.Sanguis:
                    Go(f, Going.Chase, 3);
                    Every(1200, 4000, n => Fire(11, 180, 16, 22.5));
                    Every(1200, 1600, n => Fire(6, 72, 4, 9));
                    break;
                case P.Pestis:
                    Go(f, Going.Chase, 3);
                    Every(1200, 4000, n => Fire(11, 180, 16, 22.5));
                    Every(1200, 1600, n => Fire(6, 72, 4, 9));
                    Every(1200, 2000, n => Aim(5, 3, 30));
                    f.Coloured.ForEach(o => (o.Radius, o.Speed) = (10, -35));
                    break;
                case P.Pillars:
                    // the pillars' rings turn; it roams, and a new rock sits in the middle
                    ChangePillars(room, PillarMode.Turning);
                    BurstColoured(f);
                    Go(f, Going.Wander);
                    Later(f, 1400, () => Rock(11, room.Cx, room.Cy, new ColourOrder(room, 3, 120, 12, 10, 240, 6000)));
                    Every(2200, 2400, n => Aim(13, 4, 20));
                    Every(3400, 2400, n => Aim(12, 5, 25));
                    Every(1400, 2000, n => Bomb(host, 7));
                    break;
                case P.Core2:
                    Go(f, Going.Centre);
                    Cores(host, f, 2, new CoreOrder(false, 12, -24), new CoreOrder(false, 12, 24));
                    f.Coloured.ForEach(o => (o.Radius, o.Speed) = (10, -23));
                    Rock(12, room.Cx + 3.64, room.Cy - 10.38, new ColourOrder(room, 3, 120, 12, 10, 240, 6000) { Radius = 11, Speed = 21 });
                    Every(1200, 3000, n => Aim(5, 3, 30));
                    SlowRings(1200, 1600);
                    break;
                case P.Sunlight:
                    // three arms of its own, the coloured rocks close about it
                    Go(f, Going.Centre);
                    f.Coloured.ForEach(o => (o.OnBoss, o.Radius, o.Speed) = (true, 1, -520));
                    Every(1200, 200, n => Fire(3, 240 + 2.5 * n, 3, 120));
                    break;
                case P.Core3:
                    BurstColoured(f);
                    Cores(host, f, 4, new CoreOrder(true, 2, 200), new CoreOrder(false, 12, 34));
                    Dashes(host, f, 14, 4600);
                    break;
                case P.Duty:
                    Go(f, Going.Centre);
                    Every(2000, 800, n => Streams(host, f, 15, n));
                    Every(2000, 1600, n => Fire(6, 72, 4, 9));
                    break;
                case P.Magia:
                    // the pillars harden, and fire their stronger shots
                    ChangePillars(room, PillarMode.Strong);
                    Every(800, 5000, n => PopRocks(host, f, 3));
                    Every(0, 5000, n => Aim(5, 3, 30));
                    break;
                case P.Fear:
                    Every(800, 5000, n => PopRocks(host, f, 4));
                    Every(800, 5000, n => Aim(5, 3, 30));
                    Every(800, 6000, n => Fire(10, 180, 36, 10));
                    break;
                case P.Dying:
                    Rock(13, host.X, host.Y, new ColourOrder(room, 4, 90, 10, 9, 180, 5400) { OnBoss = true, Radius = 1, Speed = -402 });
                    Every(800, 5000, n => PopRocks(host, f, 2));
                    Every(800, 5000, n => Aim(5, 3, 30));
                    Every(800, 6000, n => Fire(10, 180, 36, 10));
                    break;
                case P.Core4:
                    Cores(host, f, 6, new CoreOrder(false, 13, 22), new CoreOrder(false, 10, -23), new CoreOrder(false, 7, -25));
                    Rock(14, host.X, host.Y, new ColourOrder(room, 4, 90, 10, 9, 180, 5400) { OnBoss = true, Radius = 1.4, Speed = -402 });
                    // the six arms one way, then back and forth
                    var laser = 297.5;
                    Every(200, 200, n => Lasers(f, laser += n < 49 || (n - 49) / 24 % 2 == 1 ? 2.5 : -2.5));
                    Every(800, 3000, n => PopRocks(host, f, n % 3 == 0 ? 3 : n % 3 == 1 ? 4 : 2));
                    Every(800, 5000, n => Aim(5, 3, 30));
                    Every(800, 6000, n => Fire(10, 180, 36, 10));
                    break;
                case P.Cannot:
                    // the gold drains out of it, a step at a time, its first life's shots once more
                    BurstColoured(f);
                    Every(3000, 600, n => Fire(14, n % 2 == 0 ? 180 : 191.25, 16, 22.5), 7800);
                    Every(8800, 1000, n => Fire(1, 324 + 90 * n, 12, 6), 13800);
                    Every(14600, 400, n => Fire(8, 180 + 5 * n, 4, 90), 19400);
                    Later(f, 3200, () => host.Look("SetAlt4"));
                    Later(f, 8200, () => host.Look("SetAlt3"));
                    Later(f, 14000, () => host.Look("SetAlt2"));
                    Later(f, 19800, () => host.Look("SetAlt1"));
                    Later(f, 25000, () => Enter(host, f, P.Regain));
                    break;
                case P.Regain:
                    // whole again, its eyes lit one by one
                    Later(f, 200, () =>
                    {
                        host.Look("SetAlt1");
                        Interregnum.SetShare(host, 1);
                    });
                    Later(f, 1800, () => host.Look("SetAlt2"));
                    Later(f, 3400, () => host.Look("SetAlt3"));
                    Later(f, 5000, () => host.Look("SetAlt4"));
                    Later(f, 6400, () => Enter(host, f, P.Rage));
                    break;
                case P.Rage:
                    // gold pillars from the next four
                    room.Mode = PillarMode.Gold;
                    room.ModeChangedAt = -1;
                    Later(f, 200, () => host.Look(""));
                    Later(f, 1200, () => Attack(host, f, RageAttack.Streams));
                    break;
            }
        }

        private static void ChangePillars(ColossusRoom room, PillarMode mode)
        {
            room.Mode = mode;
            room.ModeChangedAt = room.Clock;
        }

        // ---- the rage

        /// <summary>A fifth of its health gone: its legs, arms, chest and head turn void in turn, and another attack follows.</summary>
        private static void LosePart(Entity host, Fight f)
        {
            f.Voided++;
            f.RageMark -= 0.2;
            host.Look("SetAlt" + (4 + f.Voided));
            FightShots.Invulnerable(host, true);
            if (f.Voided == 2)
                ChangePillars(f.Room, PillarMode.Void);
            f.Clocks.Clear();
            f.Attacking = false;
            var next = f.Voided == 3 && Marble.Elder(host) ? RageAttack.Reckoning : (RageAttack)Random.Next(4);
            Later(f, f.Ms + 2000, () => FightShots.Invulnerable(host, false));
            if (next == RageAttack.Reckoning)
                Attack(host, f, next);
            else
                Later(f, f.Ms + 1000, () => Attack(host, f, next));
        }

        private static void Attack(Entity host, Fight f, RageAttack a)
        {
            f.Clocks.RemoveAll(c => c.Repeats);
            f.AttackLeft = a == RageAttack.Reckoning ? ReckoningMs : AttackMs;
            (host.World as LostHallsWorld)?.Log($"the Colossus rages: {a}, {f.Voided} parts void");
            f.Attacking = true;
            host.SetCondition(ConditionEffectIndex.Armored, a == RageAttack.Streams);
            var now = f.Ms;
            void Every(int firstMs, int periodMs, Action<int> act) => f.Clocks.Add(new FightClock(now + firstMs, Marble.Cd(host, periodMs), act));
            switch (a)
            {
                case RageAttack.Streams:
                    Go(f, Going.Centre);
                    Every(0, 400, n => Streams(host, f, f.Voided >= 1 ? 22 : 19, n));
                    break;
                case RageAttack.Chase:
                    Go(f, Going.Chase, 4);
                    Every(600, 1600, n =>
                    {
                        for (var k = 0; k < 4; k++)
                            Marble.Aimed(host, f.Time, f.Voided >= 3 ? 23 : 4, 8, 6, k * 90);
                    });
                    break;
                case RageAttack.Wander:
                    Go(f, Going.Wander);
                    Every(600, 2000, n => Marble.Fire(host, f.Time, f.Voided >= 2 ? 21 : 11, 180, 16, 22.5));
                    break;
                case RageAttack.Lunge:
                    Go(f, Going.Nowhere);
                    Dashes(host, f, -1, now + 2600);
                    break;
                // the Elder one's, once: in the middle of its hall, wheels of marble turn one way round it and
                // spikes the other, slow bullets rolling out between them. Walk with the wheels, between their arms
                case RageAttack.Reckoning:
                    Go(f, Going.Centre, 9);
                    FightShots.Say(host, ReckoningLine);
                    FightShots.Flash(host, 0xFFD700, 0.4f, 8);
                    f.Clocks.Add(new FightClock(now + 2500, 200, n => Marble.Fire(host, f.Time, 8, 7 * n, 4, 90)));
                    f.Clocks.Add(new FightClock(now + 2500, 500, n => Marble.Fire(host, f.Time, 18, 45 - 11 * n, 4, 90)));
                    f.Clocks.Add(new FightClock(now + 4000, 3000, n => Marble.Fire(host, f.Time, 3, 18 * n, 10, 36)));
                    break;
            }
        }

        // still, a dash at the nearest player, still again, three rings, then three spears three times over
        private static void Dashes(Entity host, Fight f, int ring, int firstRingMs)
        {
            void Every(int afterRing, Action act) => f.Clocks.Add(new FightClock(firstRingMs + afterRing, Marble.Cd(host, 6800), n => act()));
            Every(-1000, () => Go(f, Going.Chase, 11));
            Every(-600, () => Go(f, Going.Nowhere));
            for (var k = 0; k < 3; k++)
            {
                var first = k % 2 == 0 ? 180 : 191.25;
                Every(400 * k, () => Marble.Fire(host, f.Time, ring >= 0 ? ring : f.Voided >= 4 ? 24 : 20, first, 16, 22.5));
            }
            foreach (var ms in new[] { 1000, 2200, 3200 })
                Every(ms, () => Marble.Aimed(host, f.Time, 5, 3, 30));
        }

        // two rings of nine turning against each other, together at the start and half way
        private static void Streams(Entity host, Fight f, int id, int n)
        {
            var k = n % 8;
            Marble.Fire(host, f.Time, id, 5 * k, 9, 40);
            if (k != 0 && k != 4)
                Marble.Fire(host, f.Time, id, 160 - 5 * k, 9, 40);
        }

        private static void Lasers(Fight f, double angle)
        {
            if (!FightShots.Gone(f.LaserA))
                Marble.Fire(f.LaserA, f.Time, 0, angle, 3, 60);
            if (!FightShots.Gone(f.LaserB))
                Marble.Fire(f.LaserB, f.Time, 0, angle - 180, 3, 60);
        }

        private static void Bomb(Entity host, float radius)
        {
            if (Marble.Nearest(host) is not { } p)
                return;
            var at = new Position(p.X, p.Y);
            Interregnum.Throw(host, at, radius, 0xFF0000, 1600);
            host.World.StartNewTimer(1600, (w, t) =>
            {
                if (!FightShots.Gone(host))
                    Interregnum.Blast(host, at, radius, 120, ConditionEffectIndex.Nothing, 0, 0xFF0000);
            });
        }

        // rocks that crack beside a player: three or four out to all sides, or two fast ones either side of the nearest
        private static void PopRocks(Entity host, Fight f, int count)
        {
            if (count == 2)
            {
                var angle = Marble.Nearest(host) is { } p ? Interregnum.AngleTo(host, p) : 0;
                Marble.Spawn(host, "LH Colossus Rock 8", host.X, host.Y, new PopOrder(f.Room, angle - 15, 8, 600, 5));
                Marble.Spawn(host, "LH Colossus Rock 9", host.X, host.Y, new PopOrder(f.Room, angle + 15, 8, 600, 5));
                return;
            }
            for (var i = 0; i < count; i++)
                Marble.Spawn(host, "LH Colossus Rock " + ((count == 3 ? 1 : 4) + i), host.X, host.Y, new PopOrder(f.Room, 360.0 / count * i, 6, 800, 3));
        }

        private static void Cores(Entity host, Fight f, int first, params CoreOrder[] orders)
        {
            f.Cores = orders.Select((o, i) =>
            {
                o.Room = f.Room;
                return Marble.Spawn(host, "LH Marble Core " + (first + i), host.X, host.Y, o);
            }).ToList();
        }

        private static void BurstColoured(Fight f)
        {
            f.Coloured.ForEach(o => o.Burst = true);
            f.Coloured.Clear();
        }

        // four pillars, 8 tiles out each way, the eastern two first
        private static void Pillars(Entity host, Fight f)
        {
            if (f.Phase is < P.Bulwark or P.End || (f.NextPillars -= f.Time.ElapsedMsDelta) > 0)
                return;
            f.NextPillars = PillarsEveryMs;
            var room = f.Room;
            for (var k = 0; k < 4; k++)
            {
                int sx = k < 2 ? 1 : -1, sy = k % 2 == 0 ? -1 : 1;
                host.World.StartNewTimer(k < 2 ? 1 : 200, (w, t) =>
                {
                    if (room.Over)
                        return;
                    var colour = room.Mode == PillarMode.Gold ? 8 : room.Mode == PillarMode.Void ? 9 : Marble.Colours[Random.Next(Marble.Colours.Length)];
                    Marble.Spawn(host, Marble.Pillar, room.Cx + 8 * sx, room.Cy + 8 * sy, new PillarOrder { Colour = colour, Room = room });
                });
            }
        }

        private static void Step(Entity host, Fight f)
        {
            var room = f.Room;
            switch ((Going)f.Moves)
            {
                case Going.Centre:
                    Interregnum.StepTo(host, f.Time, room.Cx, room.Cy, f.Speed);
                    break;
                case Going.Chase:
                    if (Marble.Nearest(host) is { } p && p.DistTo(host) > 1)
                        Interregnum.StepTo(host, f.Time, p.X, p.Y, f.Speed);
                    break;
                case Going.Circle:
                    Marble.Orbit(host, room.Cx, room.Cy, 6, -Interregnum.Speed(host, f.Speed) / 6 * 180 / Math.PI, 7, f.Time.ElapsedMsDelta);
                    break;
                case Going.Wander:
                    if (!f.Roaming || Interregnum.StepTo(host, f.Time, (float)f.WanderX, (float)f.WanderY, f.Speed))
                    {
                        double a = Random.NextDouble() * Math.PI * 2, d = 3 + Random.NextDouble() * 6;
                        (f.WanderX, f.WanderY, f.Roaming) = (room.Cx + Math.Cos(a) * d, room.Cy + Math.Sin(a) * d, true);
                    }
                    break;
            }
        }

        // ---- the end: back to the middle, the rift opening under it in three steps, and one last burst of spikes as it goes
        private static void End(Entity host, Fight f)
        {
            FightShots.Invulnerable(host, true);
            Interregnum.SetShare(host, 0.10);
            host.SetCondition(ConditionEffectIndex.Armored, false);
            Go(f, Going.Centre);
            FightShots.Flash(host, 0x450D99, 0.6f, 1000);
            Later(f, 2000, () => FightShots.Say(host, LastLine));
            Later(f, 2200, () => OpenRift(host, f, 0));
            Later(f, 5200, () => OpenRift(host, f, 1));
            Later(f, 7800, () =>
            {
                Marble.Fire(host, f.Time, 17, 274, 45, 8);
                Marble.Fire(host, f.Time, 18, 189, 30, 12);
            });
            Later(f, 8000, () => Marble.Fire(host, f.Time, 16, 0, 45, 8));
            Later(f, 8200, () =>
            {
                OpenRift(host, f, 2);
                var e = (Enemy)host;
                e.HpFloor = 0;
                var time = f.Time;
                e.Death(ref time);
            });
        }

        // the rift's 36 pieces, by their place from its middle, in the steps they come
        private static readonly (int piece, int x, int y)[][] RiftSteps =
        {
            new[] { (0x10, -1, 0), (0x11, 0, 0), (0x12, 1, 0), (0x15, -1, 1), (0x16, 0, 1) },
            new[]
            {
                (0x13, -3, 1), (0x14, -2, 1), (0x1B, 0, 2), (0x8, -3, -1), (0x9, -2, -1), (0xA, -1, -1), (0xB, 0, -1), (0xC, 1, -1),
                (0xD, 2, -1), (0xE, -3, 0), (0xF, -2, 0)
            },
            new[]
            {
                (0x0, -4, -3), (0x1, -4, -2), (0x2, -3, -2), (0x3, -2, -2), (0x4, 0, -2), (0x5, 1, -2), (0x6, 2, -2), (0x7, 3, -2), (0x17, 1, 1),
                (0x18, -4, 2), (0x19, -3, 2), (0x1A, -2, 2), (0x1C, 1, 2), (0x1D, 2, 2), (0x1E, -4, 3), (0x1F, -2, 3), (0x20, 0, 3), (0x21, 1, 3),
                (0x22, 2, 3), (0x23, 3, 3)
            }
        };

        private static void OpenRift(Entity host, Fight f, int step)
        {
            foreach (var (piece, x, y) in RiftSteps[step])
                Marble.Spawn(host, "LH Rift " + piece.ToString("X"), f.Room.Cx + x, f.Room.Cy + y);
        }
    }

    // ---- its helpers ----------------------------------------------------------------------------------------------------

    internal sealed class PillarOrder
    {
        /// <summary>0 to 7 a colour (its look), 8 gold, 9 void.</summary>
        public int Colour;
        public ColossusRoom Room;
    }

    /// <summary>
    /// A pillar at a corner of the Colossus's room, for 30 s, Invulnerable for the first 3. It fires a ring of its colour's weaker shot;
    /// told to, the ring turns; later it is Armored and fires its stronger shot, as a turning ring, a wider one or a spiral, never the
    /// same twice running. In the rage the new ones are gold, and from half way every one is void.
    /// </summary>
    internal sealed class ColossusPillar : Behavior
    {
        public const int StandsMs = 30000, BlockMs = 6400;
        private enum Block { Ring8, Ring12, Spiral }

        private sealed class S
        {
            public int Ms, Colour, Wait, N, InBlock, Paused, Seen = -1;
            public PillarMode Mode;
            public Block Block;
            public bool Armoured;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var order = Marble.OrderOf<PillarOrder>(host);
            var s = new S { Colour = order?.Colour ?? 0, Mode = order?.Room.Mode ?? PillarMode.Fixed, Seen = order?.Room.ModeChangedAt ?? -1 };
            Marble.Look(host, s.Colour);
            FightShots.Invulnerable(host, true);
            s.Armoured = s.Mode >= PillarMode.Strong;
            s.Wait = s.Armoured ? 1400 : 1000;
            state = s;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s)
                return;
            var room = Marble.OrderOf<PillarOrder>(host)?.Room;
            var ms = time.ElapsedMsDelta;
            s.Ms += ms;
            if (s.Ms >= StandsMs || room is { Over: true })
            {
                host.World.LeaveWorld(host);
                return;
            }
            if (s.Armoured && s.Ms - ms < 1200 && s.Ms >= 1200)
                host.SetCondition(ConditionEffectIndex.Armored, true);
            if (s.Ms - ms < 3200 && s.Ms >= 3200)
                FightShots.Invulnerable(host, false);

            // told to change: a flash, a rest, then the new way
            if (room != null && room.ModeChangedAt != s.Seen && room.ModeChangedAt >= 0)
            {
                s.Seen = room.ModeChangedAt;
                s.Mode = room.Mode;
                if (s.Mode == PillarMode.Void)
                {
                    s.Colour = 9;
                    Marble.Look(host, 9);
                    (s.Wait, s.N, s.InBlock) = (1200, 0, 0);
                }
                else
                {
                    FightShots.Flash(host, 0xFFFFFF, 1, 3);
                    s.Paused = s.Mode == PillarMode.Strong ? 3400 : 3000;
                }
            }
            if (s.Paused > 0)
            {
                if ((s.Paused -= ms) > 0)
                    return;
                if (s.Mode == PillarMode.Strong && !s.Armoured)
                {
                    s.Armoured = true;
                    host.SetCondition(ConditionEffectIndex.Armored, true);
                }
                (s.Wait, s.N, s.InBlock, s.Block) = (0, 0, 0, Block.Ring8);
            }
            s.Wait -= ms;
            var strong = s.Mode >= PillarMode.Strong;
            if (strong && (s.InBlock += ms) >= BlockMs)
            {
                s.InBlock -= BlockMs;
                s.Block = (Block)(((int)s.Block + 1 + Random.Next(2)) % 3);
                (s.N, s.Wait) = (0, 0);
            }
            if (s.Wait > 0)
                return;
            var c = Math.Min(s.Colour, 7);
            int wait;
            if (!strong)
            {
                Marble.Fire(host, time, 2 * c, s.Mode == PillarMode.Turning ? 180 + 9 * (s.N % 5) : 180, 8, 45);
                wait = s.Mode == PillarMode.Turning ? 1800 : 2000;
            }
            else
            {
                var (ring8, ring12, spiral) = s.Mode == PillarMode.Strong ? (2 * c + 1, 2 * c + 1, 2 * c + 1) : s.Mode == PillarMode.Gold ? (17, 16, 18) : (20, 19, 21);
                var raging = s.Mode != PillarMode.Strong;
                switch (s.Block)
                {
                    case Block.Ring8:
                        Marble.Fire(host, time, ring8, 180 + 9 * (s.N % 5), 8, 45);
                        wait = raging ? 1200 : 1800;
                        break;
                    case Block.Ring12:
                        Marble.Fire(host, time, ring12, 180, 12, 30);
                        wait = 1800;
                        break;
                    default:
                        Marble.Fire(host, time, spiral, 180 + 20 * (s.N % 9), 2, 180);
                        wait = raging ? 200 : 400;
                        break;
                }
            }
            s.Wait += Marble.Cd(host, wait);
            s.N++;
        }
    }

    internal sealed class PopOrder
    {
        public readonly ColossusRoom Room;
        public readonly double Angle, OutSpeed, ChaseSpeed;
        public readonly int OutMs;

        public PopOrder(ColossusRoom room, double angle, double outSpeed, int outMs, double chaseSpeed)
        {
            Room = room;
            Angle = angle;
            OutSpeed = outSpeed;
            OutMs = outMs;
            ChaseSpeed = chaseSpeed;
        }
    }

    /// <summary>A rock that cracks: out from the Colossus, then after the nearest player. Beside one, or after 3.8 s, it flashes red, shows
    /// its cracks and bursts into eight spikes.</summary>
    internal sealed class PopRock : Behavior
    {
        private sealed class S
        {
            public int Ms, Crack = -1;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s)
                return;
            var order = Marble.OrderOf<PopOrder>(host) ?? new PopOrder(null, 0, 6, 800, 3);
            if (order.Room is { Over: true })
            {
                host.World.LeaveWorld(host);
                return;
            }
            var ms = time.ElapsedMsDelta;
            s.Ms += ms;
            if (s.Crack >= 0)
            {
                var before = s.Crack;
                s.Crack += ms;
                if (before < 200 && s.Crack >= 200)
                    host.Look("SetAlt1");
                if (before < 800 && s.Crack >= 800)
                    Marble.Fire(host, time, 0, 0, 8, 45);
                if (s.Crack >= 1000)
                    host.World.LeaveWorld(host);
                return;
            }
            if (s.Ms <= 200)
                return;
            if (s.Ms <= 200 + order.OutMs)
            {
                double step = order.OutSpeed * ms / 1000, a = order.Angle * Math.PI / 180;
                host.Move((float)(host.X + Math.Cos(a) * step), (float)(host.Y + Math.Sin(a) * step));
                return;
            }
            var p = Marble.Nearest(host);
            if (s.Ms >= 3800 || (p != null && p.DistTo(host) <= 1.5))
            {
                s.Crack = 0;
                FightShots.Flash(host, 0xFF0000, 0.2f, 3);
            }
            else if (p != null)
                Interregnum.StepTo(host, time, p.X, p.Y, order.ChaseSpeed);
        }
    }

    internal sealed class ColourOrder
    {
        public readonly ColossusRoom Room;
        public readonly int Count, Steps, BlockMs;
        public readonly double Gap, Turn, Start;
        /// <summary>Its circle, round the room's middle or the Colossus itself, and degrees a second.</summary>
        public double Radius, Speed;
        public bool OnBoss, Burst;

        public ColourOrder(ColossusRoom room, int count, double gap, double turn, int steps, double start, int blockMs)
        {
            Room = room;
            Count = count;
            Gap = gap;
            Turn = turn;
            Steps = steps;
            Start = start;
            BlockMs = blockMs;
        }
    }

    /// <summary>A coloured rock: two, three or four arms of its colour's shots turning as it goes where the Colossus sends it, in another
    /// colour every few seconds. Told to burst, it flashes red and goes in a ring of eight.</summary>
    internal sealed class ColouredRock : Behavior
    {
        private sealed class S
        {
            public int Wait = 200, N, InBlock, Colour, Burst = -1;
        }

        private static int Recolour(Entity host)
        {
            var colour = Marble.Colours[Random.Next(Marble.Colours.Length)];
            Marble.Look(host, colour);
            return colour;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { Colour = Recolour(host) };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || Marble.OrderOf<ColourOrder>(host) is not { } order)
                return;
            var ms = time.ElapsedMsDelta;
            var room = order.Room;
            if (room.Over)
            {
                host.World.LeaveWorld(host);
                return;
            }
            if (s.Burst >= 0)
            {
                if ((s.Burst += ms) < 600)
                    return;
                Marble.Fire(host, time, s.Colour, 0, 8, 45);
                host.World.LeaveWorld(host);
                return;
            }
            if (order.Burst)
            {
                s.Burst = 0;
                FightShots.Flash(host, 0xFF0000, 0.2f, 3);
                return;
            }
            if (order.OnBoss)
                Marble.Orbit(host, room.Boss.X, room.Boss.Y, order.Radius, order.Speed, 4, ms);
            else
                Marble.Orbit(host, room.Cx, room.Cy, order.Radius, order.Speed, 4, ms);
            s.InBlock += ms;
            if ((s.Wait -= ms) > 0)
                return;
            s.Wait += Marble.Cd(host, 200);
            if (s.InBlock >= order.BlockMs)
            {
                s.InBlock -= order.BlockMs;
                s.Colour = Recolour(host);
                s.N = 0;
            }
            Marble.Fire(host, time, s.Colour, order.Start + order.Turn * (s.N++ % order.Steps), order.Count, order.Gap);
        }
    }

    internal sealed class CoreOrder
    {
        public ColossusRoom Room;
        public readonly bool OnBoss;
        public readonly double Radius, Speed;

        public CoreOrder(bool onBoss, double radius, double speed)
        {
            OnBoss = onBoss;
            Radius = radius;
            Speed = speed;
        }
    }

    /// <summary>A Marble Core: round the room, or close round the Colossus, which nothing hurts while one is left. It doesn't shoot.</summary>
    internal sealed class MarbleCore : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (Marble.OrderOf<CoreOrder>(host) is not { } order)
                return;
            var room = order.Room;
            if (room.Over)
                host.World.LeaveWorld(host);
            else
                Marble.Orbit(host, order.OnBoss ? room.Boss.X : room.Cx, order.OnBoss ? room.Boss.Y : room.Cy, order.Radius, order.Speed, 4.5, time.ElapsedMsDelta);
        }
    }
}
