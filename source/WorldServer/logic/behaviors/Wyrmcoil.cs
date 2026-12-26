using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.crucible;

namespace WorldServer.logic.behaviors
{
    // The rules of the Wyrmcoil's floor and its serpent's body, no game in them: the tests cover them.
    public static class WyrmRules
    {
        public const int Slices = 10;       // the floor's, round its middle
        public const int MostEaten = 3;     // of them gone at once, never two side by side
        public const double Heart = 6.5;    // the middle he never bites

        public static int SliceOf(double dx, double dy) =>
            (int)Math.Floor((Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1 * Slices) % Slices;

        public static bool InSlice(int slice, double dx, double dy) =>
            dx * dx + dy * dy >= Heart * Heart && SliceOf(dx, dy) == slice;

        public static double AngleOf(int slice) => (slice + 0.5) * 2 * Math.PI / Slices;

        // whether `slice` may go too: not one that's gone, nor beside one, nor one too many
        public static bool MayEat(int slice, ICollection<int> eaten) =>
            eaten.Count < MostEaten && eaten.All(e => Apart(e, slice) > 1);

        private static int Apart(int a, int b)
        {
            var d = Math.Abs(a - b) % Slices;
            return Math.Min(d, Slices - d);
        }

        // his body along the way he came: `count` places, `spacing` apart, from the end of the trail
        // (its newest point: his head) back; past the trail's start they lie on in a line
        public static List<(double X, double Y)> Along(IReadOnlyList<(double X, double Y)> trail, double spacing, int count)
        {
            var at = new List<(double, double)>(count);
            var (want, gone) = (spacing, 0.0);
            for (var i = trail.Count - 1; i > 0 && at.Count < count; i--)
            {
                var ((x0, y0), (x1, y1)) = (trail[i], trail[i - 1]);
                var len = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                while (len > 0 && gone + len >= want && at.Count < count)
                {
                    var t = (want - gone) / len;
                    at.Add((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t));
                    want += spacing;
                }
                gone += len;
            }
            if (at.Count < count && trail.Count > 0)
            {
                var (x, y) = trail[0];
                var (dx, dy) = trail.Count > 1 ? (x - trail[1].X, y - trail[1].Y) : (-1.0, 0.0);
                var l = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy));
                for (; at.Count < count; want += spacing)
                    at.Add((x + dx / l * (want - gone), y + dy / l * (want - gone)));
            }
            return at;
        }

        // the acid's tides through his throat: a band `Band` wide crossing the floor at `Speed`, a
        // way through it `Gap` either side of `through`, `Froth` of warning running ahead
        public const double Speed = 4.0, Band = 2.6, Gap = 3.2, Froth = 5.2;

        // what a square is as the tide's front stands at `front`: 0 dry, 1 frothing, 2 acid
        public static int Tide(double along, double across, double front, double through) =>
            Math.Abs(across - through) <= Gap ? 0
            : along <= front && along > front - Band ? 2
            : along > front && along <= front + Froth ? 1 : 0;
    }

    // The Wyrmcoil, the Crucible's eighth floor (BehaviorDb.CrucibleUpper.cs): Ouroveth, a serpent
    // longer than the floor is wide. His head is the champion; his body follows wherever it goes
    // (SkySerpent), and shots pass through its scales. He eats slices of the floor (Devours): each
    // one swells a length of him, and that length can be burst: the slice comes back, and it costs
    // him. His other states fly him differently (WyrmCourse).
    internal sealed class Serpent
    {
        public const string Champion = "Ouroveth, the Sky-Eater", Coil = "Wyrmcoil", Tail = "Wyrmcoil Tail";
        public const uint Glow = 0xFF6EE4BC, Gold = 0xFFFFD23A, Blood = 0xFFEE4C42;

        // drawn by the Rust client (particles/wyrm.rs): a length of him bursting, his jaws shutting
        // over a slice of floor, a crash, his heart's beat, his coil closing, an artery burst, and
        // Ouroveth's Fang's wyrmling growing (Player.CruciblePowers.cs)
        public const int Look = 134;
        public const int Burst = 0, Bite = 1, Crash = 2, Beat = 3, Crush = 4, Bled = 5, Grew = 6;

        public const int Coils = 26, CoilHealth = 7000, HealMs = 9000;
        public const double Close = 1.6; // tiles between two lengths of him, flying free

        private static readonly ConditionalWeakTable<World, Serpent> All = new();
        public static Serpent Of(World world) => world != null && All.TryGetValue(world, out var s) ? s : null;

        public readonly Enemy Head;
        public readonly Position Middle;
        public readonly List<Length> Body = new();
        public readonly List<(HashSet<(int X, int Y)> Squares, string Ground, int Until)> Marks = new();
        public readonly HashSet<int> Eaten = new();
        public int Now;
        public double X, Y, Facing, Spacing = Close;
        public WyrmCourse Course;       // the state's
        public readonly Queue<WyrmCourse> Errands = new(); // first
        public bool Bared;              // every length open (Constricts, Ouroboros)
        public double Bleeds;           // the share of his health a bared one costs him, burst
        public int BurstSince;          // how many have burst since that was last cleared
        public bool Stalled;            // his heart has stopped (Arteries)
        private readonly List<(double X, double Y)> _trail = new();
        private readonly Dictionary<int, int> _cut = new();

        // one length of him, and what it's holding
        public sealed class Length
        {
            public Enemy Self;
            public int Slice = -1;      // of the floor, in its belly
            public int HealedAt;        // burst until then
            public bool Open;
        }

        public Serpent(Enemy head)
        {
            Head = head;
            Middle = head.SpawnPoint ?? new Position(head.X, head.Y);
            All.AddOrUpdate(head.World, this);
        }

        public World World => Head.World;
        public int Climbers => Math.Max(1, World?.Players.Values.Count(p => !p.Dead) ?? 1);
        public (double X, double Y) Local(double x, double y) => (x - Middle.X, y - Middle.Y);
        // (never off the map, however far out he flies)
        public Position Place(double x, double y) => new(
            (float)Math.Clamp(Middle.X + x, 1, World.Map.Width - 2), (float)Math.Clamp(Middle.Y + y, 1, World.Map.Height - 2));

        // ---- his body ----

        // grown out behind him from (x, y), trailing straight back from the middle
        public void Grow(double x, double y, double facing)
        {
            Shed();
            (X, Y, Facing) = (x, y, facing);
            Errands.Clear();
            Spacing = Close;
            _trail.Clear();
            _trail.Add((x - Math.Cos(facing) * 90, y - Math.Sin(facing) * 90));
            _trail.Add((x, y));
            Head.Move(Place(x, y).X, Place(x, y).Y);
            for (var i = 0; i <= Coils; i++)
                Body.Add(new Length { Self = Spawn(i == Coils ? Tail : Coil, x, y) });
            Lay();
        }

        // longer, to go all the way round the floor and reach his own tail: new lengths out of the last
        public void Stretch(int coils)
        {
            if (Body.Count < 2)
                return;
            var last = Body[^2].Self ?? Head;
            while (Body.Count <= coils)
                Body.Insert(Body.Count - 1, new Length { Self = Spawn(Coil, last.X - Middle.X, last.Y - Middle.Y) });
        }

        private Enemy Spawn(string id, double x, double y)
        {
            if (Entity.Resolve(Head.GameServer, id) is not Enemy e)
                return null;
            var at = Place(x, y);
            e.Move(at.X, at.Y);
            e.GivesNoXp = true;
            e.SummonedBy(Head);
            e.ApplyConditionEffect(ConditionEffectIndex.Invincible, -1);
            World.EnterWorld(e);
            return e;
        }

        public void Shed()
        {
            foreach (var l in Body)
                if (l.Self is { Dead: false } e && e.World != null)
                    e.World.LeaveWorld(e);
            Body.Clear();
            (Bared, Bleeds) = (false, 0);
        }

        // the fight over, or put back: his body goes, bursting from the neck down if he fell
        public void Close_(World world)
        {
            if (Head.Dead)
                for (var i = 0; i < Body.Count; i += 2)
                    if (Body[i].Self is { } e)
                    {
                        var at = new Position(e.X, e.Y);
                        world.StartNewTimer(1 + i * 45, (w, t) => Gallery.Fx(w, Burst, at, 2.4f, 0, 0, Gold, Look));
                    }
            Shed();
            All.Remove(world);
        }

        private void Lay()
        {
            var at = WyrmRules.Along(_trail, Spacing, Body.Count);
            for (var i = 0; i < Body.Count; i++)
            {
                var to = Place(at[i].X, at[i].Y);
                if (Body[i].Self is { Dead: false } e)
                    e.Move(to.X, to.Y);
            }
            // no more trail than he is long
            var (long_, n) = (Spacing * (Body.Count + 3), _trail.Count - 1);
            for (var d = 0.0; n > 0 && d < long_; n--)
                d += Math.Sqrt(Math.Pow(_trail[n].X - _trail[n - 1].X, 2) + Math.Pow(_trail[n].Y - _trail[n - 1].Y, 2));
            if (n > 0)
                _trail.RemoveRange(0, n);
        }

        // ---- each tick ----

        public void Tick(ref TickTime time)
        {
            var dt = time.ElapsedMsDelta;
            Now += dt;
            Marks.RemoveAll(m => Now >= m.Until);
            if (Body.Count == 0)
                return;
            // in short steps, so a fast dive leaves a trail as smooth as a slow turn
            var steps = Math.Max(1, (int)Math.Ceiling(dt / 25.0));
            for (var i = 0; i < steps; i++)
            {
                while (Errands.Count > 0 && Errands.Peek().Done)
                    Errands.Dequeue();
                var course = Errands.Count > 0 ? Errands.Peek() : Course;
                var (x, y) = (X, Y);
                course?.Fly(this, dt / 1000.0 / steps);
                var moved = Math.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y));
                if (moved > 0.0005)
                {
                    Facing = Math.Atan2(Y - y, X - x);
                    _trail.Add((X, Y));
                }
            }
            var head = Place(X, Y);
            Head.Move(head.X, head.Y);
            foreach (var l in Body)
                Tend(l, ref time);
            Lay();
        }

        private void Tend(Length l, ref TickTime time)
        {
            if (l.Self == null || l.Self.World == null && !l.Self.Dead)
                return;
            if (l.Self.Dead && l.Open)
            {
                Burst_(l, ref time);
                return;
            }
            if (l.HealedAt > 0 && Now >= l.HealedAt)
            {
                l.HealedAt = 0;
                l.Self.AltTextureIndex = 0;
            }
            var open = l.HealedAt == 0 && (l.Slice >= 0 || Bared) && l.Self.ObjectDesc.IdName == Coil;
            if (open == l.Open)
                return;
            l.Open = open;
            if (open)
            {
                l.Self.MaxHealth = (int)(CoilHealth * (1 + 0.6 * (Climbers - 1)));
                l.Self.Health = l.Self.MaxHealth;
                l.Self.ApplyConditionEffect(ConditionEffectIndex.Invincible, 0);
            }
            else
                l.Self.ApplyConditionEffect(ConditionEffectIndex.Invincible, -1);
        }

        // a length of him burst open: the floor in it falls back into place, and it costs him
        private void Burst_(Length l, ref TickTime time)
        {
            var at = new Position(l.Self.X, l.Self.Y);
            Gallery.Fx(World, Burst, at, 2.4f, Head.Id, 0, l.Slice >= 0 ? Gold : Blood, Look);
            if (l.Slice >= 0)
            {
                Eaten.Remove(l.Slice);
                ArenaForm.Of(World)?.Mend(Squares(l.Slice), 500);
                Gallery.Hurt(Head, 0.02, 3500, Burst, ref time, Look);
            }
            else if (Bleeds > 0)
                Gallery.Hurt(Head, Bleeds, 600, Burst, ref time, Look);
            (l.Slice, l.Open, l.HealedAt) = (-1, false, Now + HealMs);
            BurstSince++;
            var (x, y) = Local(at.X, at.Y);
            l.Self = Spawn(Coil, x, y);
            if (l.Self != null)
                l.Self.AltTextureIndex = 2;
        }

        // ---- the floor ----

        public List<(int, int)> Squares(int slice)
        {
            if (ArenaForm.Of(World) is not { } floor)
                return new List<(int, int)>();
            return floor.Squares.Where(q => WyrmRules.InSlice(slice, q.X, q.Y)).ToList();
        }

        // down he comes on it: whoever's still there is hurt, it's gone, and it's in his belly
        public void Eat(int slice, int damage)
        {
            if (!WyrmRules.MayEat(slice, Eaten))
                return;
            var squares = Squares(slice);
            var a = WyrmRules.AngleOf(slice);
            Gallery.Fx(World, Bite, Place(Math.Cos(a) * 12, Math.Sin(a) * 12), 7, Head.Id, (int)(a * 1000), Glow, Look);
            Crucible.ShakeNear(World, new Position(Head.X, Head.Y), 30);
            var set = squares.ToHashSet();
            foreach (var p in Gallery.Climbers(World))
                if (set.Contains(((int)p.X - (int)Middle.X, (int)p.Y - (int)Middle.Y)))
                    p.Damage((int)(damage * Head.DamageScale), Head);
            ArenaForm.Of(World)?.Cut(squares, 0);
            // the first length of him that isn't full or torn, some way down his throat
            var into = Body.Skip(3).Concat(Body).FirstOrDefault(l => l.Slice < 0 && l.HealedAt == 0 && l.Self is { Dead: false } e && e.ObjectDesc.IdName == Coil);
            if (into == null)
                return;
            into.Slice = slice;
            into.Self.AltTextureIndex = 1;
            Eaten.Add(slice);
        }

        // his heart where he was: his body gone, the climbers inside him (Throat)
        public void Swallow()
        {
            Disgorge();
            Shed();
            Marks.Clear();
            Head.Move(Middle.X, Middle.Y);
            (X, Y) = (0, 0);
        }

        // every slice back, his belly empty (a phase over)
        public void Disgorge()
        {
            foreach (var slice in Eaten.ToList())
                ArenaForm.Of(World)?.Mend(Squares(slice), 600);
            Eaten.Clear();
            foreach (var l in Body)
            {
                l.Slice = -1;
                if (l.HealedAt == 0 && l.Self is { Dead: false } e)
                    e.AltTextureIndex = 0;
            }
        }

        // his scales on whoever is under them (his coil closing, his ring): `damage`, each climber
        // at most every 800 ms
        public void Scrape(int damage, double reach = 1.05)
        {
            foreach (var p in Gallery.Climbers(World))
            {
                if (_cut.TryGetValue(p.Id, out var until) && Now < until)
                    continue;
                if (!Body.Any(l => l.Self is { Dead: false } e && e.DistTo(p.X, p.Y) <= reach))
                    continue;
                _cut[p.Id] = Now + 800;
                p.Damage((int)(damage * Head.DamageScale), Head);
            }
        }
    }

    // How he flies: `Fly` moves his head on by `dt` seconds. An errand is Done once.
    internal abstract class WyrmCourse
    {
        public bool Done { get; protected set; }
        public abstract void Fly(Serpent s, double dt);

        // on towards (x, y) at `speed` tiles a second, turning at most `turn` radians a second
        protected static void Steer(Serpent s, double x, double y, double speed, double turn, double dt)
        {
            var off = Math.IEEERemainder(Math.Atan2(y - s.Y, x - s.X) - s.Facing, 2 * Math.PI);
            var a = s.Facing + Math.Clamp(off, -turn * dt, turn * dt);
            s.Facing = a;
            s.X += Math.Cos(a) * speed * dt;
            s.Y += Math.Sin(a) * speed * dt;
        }
    }

    // round and over the floor, in and out
    internal sealed class Weave : WyrmCourse
    {
        private readonly double _speed, _out, _in;
        private double _t;

        public Weave(double speed, double inner, double outer) => (_speed, _in, _out) = (speed, inner, outer);

        public override void Fly(Serpent s, double dt)
        {
            _t += dt;
            var a = Math.Atan2(s.Y, s.X) + 0.75;
            var r = (_in + _out) / 2 + (_out - _in) / 2 * Math.Sin(_t * 0.85);
            Steer(s, Math.Cos(a) * r, Math.Sin(a) * r, _speed, 2.5, dt);
        }
    }

    // to a place, and then something
    internal sealed class GoTo : WyrmCourse
    {
        private readonly double _x, _y, _speed, _turn, _near;
        private readonly Action _then;
        private double _left;

        public GoTo(double x, double y, double speed, double turn = 6, double near = 1.6, double seconds = 4, Action then = null) =>
            (_x, _y, _speed, _turn, _near, _left, _then) = (x, y, speed, turn, near, seconds, then);

        public override void Fly(Serpent s, double dt)
        {
            Steer(s, _x, _y, _speed, _turn, dt);
            _left -= dt;
            if (_left > 0 && Math.Sqrt((s.X - _x) * (s.X - _x) + (s.Y - _y) * (s.Y - _y)) > _near)
                return;
            Done = true;
            _then?.Invoke();
        }
    }

    // stuck where he is
    internal sealed class Lie : WyrmCourse
    {
        private double _left;
        public Lie(double seconds) => _left = seconds;

        public override void Fly(Serpent s, double dt)
        {
            if ((_left -= dt) <= 0)
                Done = true;
        }
    }

    // round a ring that closes from `from` to `to` over `seconds`; with `whole` he spreads out
    // along it until his jaws are on his own tail
    internal sealed class Round : WyrmCourse
    {
        private readonly double _from, _to, _seconds, _speed;
        private readonly bool _whole;
        private double _t, _a = double.NaN;

        public Round(double from, double to, double seconds, double speed, bool whole) =>
            (_from, _to, _seconds, _speed, _whole) = (from, to, seconds, speed, whole);

        public double Radius => _from + (_to - _from) * Math.Clamp(_t / _seconds, 0, 1);
        public bool On { get; private set; }

        public override void Fly(Serpent s, double dt)
        {
            if (double.IsNaN(_a))
                _a = Math.Atan2(s.Y, s.X) + 0.5;
            var r = Radius;
            var (x, y) = (Math.Cos(_a) * r, Math.Sin(_a) * r);
            var (dx, dy) = (x - s.X, y - s.Y);
            var d = Math.Sqrt(dx * dx + dy * dy);
            var most = _speed * 1.9 * dt;
            if (d > most)
                (dx, dy) = (dx * most / d, dy * most / d);
            (s.X, s.Y) = (s.X + dx, s.Y + dy);
            On |= d < 1;
            if (On)
                _t += dt;
            if (d < 2.5)
                _a += _speed / r * dt;
            var want = _whole ? 2 * Math.PI * r / (s.Body.Count + 1.6) : Serpent.Close;
            s.Spacing += Math.Clamp(want - s.Spacing, -0.5 * dt, 0.5 * dt);
        }
    }

    // On Ouroveth, through his whole fight: his body, and everything about it each tick.
    internal class SkySerpent : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (state is Serpent || host is not Enemy head || host.World == null)
                return;
            var s = new Serpent(head) { Course = new Weave(9, 9, 15) };
            // down out of the sky, from the way the climbers didn't come
            s.Grow(0, -30, Math.PI / 2);
            state = s;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) => (state as Serpent)?.Tick(ref time);
    }

    // The flight of a state: his course through it. Errands (a bite, a dive) come first.
    internal class Flies : Behavior
    {
        private readonly Func<WyrmCourse> _course;

        public Flies(Func<WyrmCourse> course) => _course = course;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is not { } s)
                return;
            s.Errands.Clear();
            s.Spacing = Serpent.Close;
            s.Course = _course();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Something done to him as a state begins (his slices back, his body gone or grown again).
    internal class WyrmDo : Behavior
    {
        private readonly Action<Serpent> _what;
        public WyrmDo(Action<Serpent> what) => _what = what;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is { } s)
                _what(s);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Every `everyMs` he picks a slice of the floor near where he's flying, marks it for WarnMs, comes
    // round outside it and in along it, and it's gone (Serpent.Eat). Never more than MostEaten: full,
    // he keeps to his other attacks until one is burst out of him.
    internal class Devours : Behavior
    {
        public const int WarnMs = 2000;
        private readonly int _everyMs, _firstMs, _damage;

        public Devours(int everyMs, int firstMs, int damage = 400) => (_everyMs, _firstMs, _damage) = (everyMs, firstMs, damage);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _firstMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _firstMs) - time.ElapsedMsDelta;
            state = Math.Max(0, cool);
            if (cool > 0 || Serpent.Of(host.World) is not { } s || s.Errands.Count > 0)
                return;
            var ahead = Math.Atan2(s.Y, s.X) + 1.1;
            var open = Enumerable.Range(0, WyrmRules.Slices).Where(k => WyrmRules.MayEat(k, s.Eaten))
                .OrderBy(k => Math.Abs(Math.IEEERemainder(WyrmRules.AngleOf(k) - ahead, 2 * Math.PI))).ToList();
            if (open.Count == 0)
            {
                state = 1500;
                return;
            }
            state = _everyMs;
            var slice = open[0];
            var a = WyrmRules.AngleOf(slice);
            s.Marks.Add((s.Squares(slice).ToHashSet(), "Fang Mark", s.Now + WarnMs));
            s.Errands.Enqueue(new GoTo(Math.Cos(a) * 23, Math.Sin(a) * 23, 14, 5, 2.4, 1.35));
            s.Errands.Enqueue(new GoTo(Math.Cos(a) * 8, Math.Sin(a) * 8, 25, 14, 1.6, 0.8));
            var world = host.World;
            world.StartNewTimer(WarnMs, (w, t) =>
            {
                if (host.Dead || host.World != w || Serpent.Of(w) != s || s.Course is Round || s.Body.Count == 0)
                    return;
                s.Eat(slice, _damage);
                Strike.Fire(host, 0, a + Math.PI, 7, 0.32);
            });
        }
    }

    // Shots pouring from his flanks: every `everyMs` a ripple down his length, each `step`th length
    // firing projectile `index` out to both sides; with `inward` only towards the middle.
    internal class FlankRipple : Behavior
    {
        private readonly int _everyMs, _index, _step;
        private readonly bool _inward;

        public FlankRipple(int everyMs, int index, int step, bool inward = false) => (_everyMs, _index, _step, _inward) = (everyMs, index, step, inward);

        private sealed class Ripple
        {
            public int Cool, At = -1, Next;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Ripple { Cool = _everyMs / 2 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Ripple r || Serpent.Of(host.World) is not { } s || s.Body.Count == 0)
                return;
            r.Cool -= time.ElapsedMsDelta;
            if (r.Cool <= 0 && r.At < 0)
                (r.Cool, r.At, r.Next) = (_everyMs, Random.Next(_step), s.Now);
            while (r.At >= 0 && s.Now >= r.Next)
            {
                if (r.At >= s.Body.Count)
                {
                    r.At = -1;
                    return;
                }
                var l = s.Body[r.At];
                var ahead = r.At == 0 ? host : s.Body[r.At - 1].Self;
                r.At += _step;
                r.Next += 90;
                if (l.Self is not { Dead: false } e || ahead == null)
                    continue;
                var a = Math.Atan2(ahead.Y - e.Y, ahead.X - e.X);
                var (x, y) = s.Local(e.X, e.Y);
                if (_inward)
                    Strike.FireFrom(host, e.X, e.Y, _index, Math.Atan2(-y, -x));
                else
                    for (var side = -1; side <= 1; side += 2)
                        Strike.FireFrom(host, e.X, e.Y, _index, a + side * Math.PI / 2);
            }
        }
    }

    // Constrict: he coils round the climbers, his scales cutting whoever is under them, every length
    // of him open. `need` burst and the coil breaks; if it closes, whoever is inside is crushed.
    internal class Constricts : Behavior
    {
        public const double From = 13.5, To = 7.4;
        private readonly int _ms, _need, _scrape, _crush;

        public Constricts(int ms, int need = 3, int scrape = 130, int crush = 390) => (_ms, _need, _scrape, _crush) = (ms, need, scrape, crush);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is not { } s)
                return;
            s.Errands.Clear();
            s.Disgorge();
            s.Course = new Round(From, To, _ms / 1000.0, 9.5, false);
            (s.Bared, s.BurstSince) = (true, 0);
        }

        // 0 closing, 1 broken, 2 closed
        public static int Outcome(Serpent s, int need) =>
            s.BurstSince >= need ? 1 : s.Course is Round r && r.Radius <= To + 0.01 ? 2 : 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is not { } s || state is true)
                return;
            if (Outcome(s, _need) != 2)
            {
                if (s.Course is Round { On: true })
                    s.Scrape(_scrape);
                return;
            }
            state = true;
            Gallery.Fx(host.World, Serpent.Crush, s.Middle, (float)To, host.Id, 0, Serpent.Blood, Serpent.Look);
            Crucible.Shake(host.World);
            foreach (var p in Gallery.Climbers(host.World))
                if (p.DistTo(s.Middle.X, s.Middle.Y) <= To)
                {
                    p.Damage((int)(_crush * ((host as Enemy)?.DamageScale ?? 1)), host);
                    p.ApplyConditionEffect(ConditionEffectIndex.Slowed, 2500);
                }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is { } s)
                s.Bared = false;
        }
    }

    // Thrash: dives across the floor, each along a lane marked for WarnMs, aimed through a climber:
    // whoever his head meets is hurt, and stone flies off both sides. Every `stick`th he drives his
    // head into the floor and is stuck there for StuckMs, his guard down.
    internal class WyrmDives : Behavior
    {
        public const int WarnMs = 1400, StuckMs = 4500;
        private readonly int _stick, _damage;

        public WyrmDives(int stick = 3, int damage = 400) => (_stick, _damage) = (stick, damage);

        private sealed class Dive
        {
            public int Count, Next, Shocked;
            public bool Diving, Sticks;
            public double Px, Py, Ex, Ey;
            public readonly HashSet<int> Hit = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Dive { Next = (Serpent.Of(host.World)?.Now ?? 0) + 900 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Dive d || Serpent.Of(host.World) is not { } s || s.Body.Count == 0)
                return;
            if (d.Diving)
            {
                Tear(host, s, d);
                if (s.Errands.Count > 0)
                {
                    (d.Px, d.Py) = (s.X, s.Y);
                    return;
                }
                d.Diving = false;
                d.Next = s.Now + 500;
            }
            if (s.Errands.Count > 0 || s.Now < d.Next)
                return;

            // a lane through one of them, in from the side he's on
            var climbers = Gallery.Climbers(host.World);
            var (tx, ty) = (0.0, 0.0);
            if (climbers.Count > 0)
            {
                var p = climbers[Random.Next(climbers.Count)];
                (tx, ty) = s.Local(p.X, p.Y);
            }
            var a = Math.Atan2(ty - s.Y, tx - s.X) + (Random.NextDouble() - 0.5) * 0.3;
            var (ux, uy) = (Math.Cos(a), Math.Sin(a));
            var (sx, sy) = (tx - ux * 24, ty - uy * 24);
            d.Sticks = ++d.Count % _stick == 0;
            // it ends past the far side; stuck, a little beyond where they stood
            (d.Ex, d.Ey) = d.Sticks ? Within(tx + ux * 2, ty + uy * 2, 13) : (tx + ux * 25, ty + uy * 25);
            var lane = (ArenaForm.Of(host.World)?.Squares ?? new List<(int X, int Y)>()).Where(q =>
            {
                var (qx, qy) = (q.X - tx, q.Y - ty);
                var along = qx * ux + qy * uy;
                return Math.Abs(qx * uy - qy * ux) <= 1.7 && (!d.Sticks || along <= (d.Ex - tx) * ux + (d.Ey - ty) * uy + 1.5);
            }).ToHashSet();
            s.Marks.Add((lane, "Fang Mark", s.Now + WarnMs + 350));
            // round to the lane's start by the time it's up, then down it
            var far = Math.Sqrt((sx - s.X) * (sx - s.X) + (sy - s.Y) * (sy - s.Y));
            s.Errands.Enqueue(new GoTo(sx, sy, Math.Clamp(far / (WarnMs / 1000.0), 9, 34), 9, 2.2, WarnMs / 1000.0));
            s.Errands.Enqueue(new GoTo(d.Ex, d.Ey, 30, 16, 1.4, 1.9, () => d.Next = s.Now + 350));
            d.Hit.Clear();
            (d.Diving, d.Shocked, d.Px, d.Py) = (true, 0, s.X, s.Y);
            if (d.Sticks)
                s.Errands.Enqueue(new Lie(StuckMs / 1000.0));
        }

        private static (double, double) Within(double x, double y, double most)
        {
            var r = Math.Sqrt(x * x + y * y);
            return r <= most ? (x, y) : (x * most / r, y * most / r);
        }

        // what his head goes through on the way down the lane
        private void Tear(Entity host, Serpent s, Dive d)
        {
            var course = s.Errands.Count > 0 ? s.Errands.Peek() : null;
            var down = d.Sticks ? s.Errands.Count == 2 : s.Errands.Count == 1;
            if (course is Lie && !d.Hit.Contains(-1))
            {
                d.Hit.Add(-1);
                var at = new Position(host.X, host.Y);
                Gallery.Fx(host.World, Serpent.Crash, at, 5, host.Id, StuckMs, Serpent.Gold, Serpent.Look);
                Crucible.Shake(host.World);
                host.ForceConditionEffect(ConditionEffectIndex.ArmorBroken, StuckMs);
                Strike.Fire(host, 6, 0, 14, 2 * Math.PI / 14);
            }
            if (!down || course is Lie)
                return;
            var (ax, ay, bx, by) = (d.Px, d.Py, s.X, s.Y);
            foreach (var p in Gallery.Climbers(host.World))
            {
                var (x, y) = s.Local(p.X, p.Y);
                var l2 = Math.Max(1e-6, (bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                var t = Math.Clamp(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / l2, 0, 1);
                var (dx, dy) = (x - ax - t * (bx - ax), y - ay - t * (by - ay));
                if (dx * dx + dy * dy > 1.6 * 1.6 || !d.Hit.Add(p.Id))
                    continue;
                p.Damage((int)(_damage * ((host as Enemy)?.DamageScale ?? 1)), host);
            }
            // stone off both sides, wherever there is floor under him
            if (s.Now >= d.Shocked && ArenaForm.Of(host.World)?.Squares.Contains(((int)Math.Round(s.X), (int)Math.Round(s.Y))) == true)
            {
                d.Shocked = s.Now + 170;
                foreach (var side in new[] { -1, 1 })
                    Strike.FireFrom(host, host.X, host.Y, 6, s.Facing + side * 1.25);
            }
        }
    }

    // The last stand: round the floor's edge with his tail in his jaws, his scales cutting whoever is
    // under them.
    internal class Ouroboros : Behavior
    {
        private readonly int _scrape;
        public Ouroboros(int scrape = 130) => _scrape = scrape;

        // every length of him open now: each one burst costs him
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is { } s)
                (s.Bared, s.Bleeds) = (true, 0.01);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (Serpent.Of(host.World) is { Course: Round { On: true } } s)
                s.Scrape(_scrape);
        }
    }

    // His heart, from the inside: every beat a ring of blood with ways through it that step round,
    // and faster as he weakens. Nothing while it's stopped.
    internal class HeartBeat : Behavior
    {
        private readonly int _slowMs, _fastMs, _count, _gaps;
        private readonly double _from, _to;

        // from `slowMs` a beat at `from` of his health to `fastMs` at `to`
        public HeartBeat(int slowMs, int fastMs, double from, double to, int count = 30, int gaps = 3) =>
            (_slowMs, _fastMs, _from, _to, _count, _gaps) = (slowMs, fastMs, from, to, count, gaps);

        private sealed class Pulse
        {
            public int Cool, Beats;
            public double Turn;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Pulse { Cool = 1200, Turn = Random.NextDouble() * Math.PI };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Pulse p || host is not Enemy heart || Serpent.Of(host.World) is not { } s)
                return;
            if (s.Stalled)
            {
                p.Cool = 900;
                return;
            }
            if ((p.Cool -= time.ElapsedMsDelta) > 0)
                return;
            var left = Math.Clamp(((double)heart.Health / Math.Max(1, heart.MaxHealth) - _to) / (_from - _to), 0, 1);
            p.Cool = (int)(_fastMs + (_slowMs - _fastMs) * left);
            Gallery.Fx(host.World, Serpent.Beat, new Position(host.X, host.Y), 9, host.Id, p.Cool, Serpent.Blood, Serpent.Look);
            p.Turn += 0.42;
            for (var k = 0; k < _count; k++)
            {
                // three shots in a row missing at each way through
                if (k % (_count / _gaps) < 3)
                    continue;
                Strike.FireFrom(host, host.X, host.Y, 5, p.Turn + k * 2 * Math.PI / _count);
            }
            if (++p.Beats % 3 == 0)
                foreach (var c in Gallery.Climbers(host.World).Take(2))
                    Strike.Fire(host, 4, Math.Atan2(c.Y - host.Y, c.X - host.X), 3, 0.22);
        }
    }

    // The three arteries round his heart: burst them all and it stops for StallMs, a share of his
    // health gone and his guard down; then they grow back.
    internal class Arteries : Behavior
    {
        public const string Id = "Wyrm's Artery";
        public const int StallMs = 7000;
        private readonly double _radius;
        private readonly int _health;

        public Arteries(double radius, int health) => (_radius, _health) = (radius, health);

        private sealed class Vessels
        {
            public readonly List<Enemy> Live = new();
            public int GrowAt;
            public double Turn;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Vessels { GrowAt = 0, Turn = Math.PI / 6 };
            if (Serpent.Of(host.World) is { } s)
                s.Stalled = false;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Vessels v || host is not Enemy heart || Serpent.Of(host.World) is not { } s)
                return;
            foreach (var e in v.Live.Where(e => e.Dead).ToList())
            {
                v.Live.Remove(e);
                Gallery.Fx(host.World, Serpent.Bled, new Position(e.X, e.Y), 3, host.Id, 0, Serpent.Glow, Serpent.Look);
                if (v.Live.Count > 0)
                    continue;
                s.Stalled = true;
                v.GrowAt = s.Now + StallMs;
                Gallery.Hurt(heart, 0.03, StallMs, Serpent.Bled, ref time, Serpent.Look);
                (host.World as CrucibleWorld)?.Cue(heart, 82);
            }
            if (v.Live.Count > 0 || s.Now < v.GrowAt)
                return;
            s.Stalled = false;
            v.Turn += Math.PI / 3;
            for (var k = 0; k < 3; k++)
            {
                if (Entity.Resolve(host.GameServer, Id) is not Enemy e)
                    return;
                var a = v.Turn + k * 2 * Math.PI / 3;
                e.Move(host.X + (float)(Math.Cos(a) * _radius), host.Y + (float)(Math.Sin(a) * _radius));
                e.GivesNoXp = true;
                e.SummonedBy(host);
                e.MaxHealth = (int)(_health * (1 + 0.6 * (s.Climbers - 1)));
                e.Health = e.MaxHealth;
                host.World.EnterWorld(e);
                v.Live.Add(e);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Vessels v)
                foreach (var e in v.Live)
                    if (!e.Dead && e.World != null)
                        e.World.LeaveWorld(e);
            if (Serpent.Of(host.World) is { } s)
                s.Stalled = false;
            state = null;
        }
    }

    // On the Coil Heart, all through the fight: what's marked on the floor, and while the Heart is in
    // "Throat" the tides of acid through it, a new one every `EveryMs` from another side.
    internal class WyrmFloor : CrucibleFloor
    {
        public const int EveryMs = 6500;
        private const double Reach = 19;

        public WyrmFloor() : base(100) { }

        private sealed class Memory
        {
            public string Mode;
            public int Began, Waves;
            public readonly List<(int At, int Side, double Through)> Tides = new();
        }

        protected internal override void Begin(Entity host, Run r) => r.Data = new Memory();

        protected internal override void Shape(Entity host, Run r)
        {
            var m = (Memory)r.Data;
            if (host.CurrentState?.Name != m.Mode)
            {
                (m.Mode, m.Began, m.Waves) = (host.CurrentState?.Name, r.Elapsed, 0);
                m.Tides.Clear();
            }
            if (Serpent.Of(host.World) is not { } s)
                return;
            var floor = ArenaForm.Of(host.World)?.Squares;
            if (floor == null)
                return;
            if (m.Mode == "Throat")
            {
                // (the first once the throat has closed round them)
                if (r.Elapsed - m.Began >= 5000 + m.Waves * EveryMs)
                {
                    var last = m.Tides.Count > 0 ? m.Tides[^1].Through : 0;
                    var through = Math.Clamp(last + (r.Rng.Next(2) * 2 - 1) * (4 + r.Rng.NextDouble() * 4), -8, 8);
                    m.Tides.Add((r.Elapsed, (m.Waves++ * 3) % 4, through));
                }
                m.Tides.RemoveAll(t => (r.Elapsed - t.At) / 1000.0 * WyrmRules.Speed > 2 * Reach + WyrmRules.Froth + WyrmRules.Band + 2);
                foreach (var (at, side, through) in m.Tides)
                {
                    var front = -Reach - WyrmRules.Froth + (r.Elapsed - at) / 1000.0 * WyrmRules.Speed;
                    foreach (var (x, y) in floor)
                    {
                        var (along, across) = side switch { 0 => (x, y), 1 => (y, x), 2 => (-x, y), _ => (-y, x) };
                        var wet = WyrmRules.Tide(along, across, front, through);
                        if (wet == 2 || wet == 1 && !r.Want.ContainsKey((x, y)))
                            r.Want[(x, y)] = Tile(host, wet == 2 ? "Stomach Acid" : "Acid Froth");
                    }
                }
            }
            foreach (var (squares, ground, _) in s.Marks)
                foreach (var q in squares)
                    r.Want[q] = Tile(host, ground);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            base.OnStateExit(host, time, ref state);
            Serpent.Of(host.World)?.Close_(host.World);
        }
    }
}

namespace WorldServer.logic.transitions
{
    // once something is so of the Wyrmcoil's serpent
    internal class WyrmTransition : Transition
    {
        private readonly System.Func<behaviors.Serpent, bool> _when;

        public WyrmTransition(string targetState, System.Func<behaviors.Serpent, bool> when) : base(targetState) => _when = when;

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            behaviors.Serpent.Of(host.World) is { } s && _when(s);
    }
}
