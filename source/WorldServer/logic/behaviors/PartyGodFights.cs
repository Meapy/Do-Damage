using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

// The Masked Party God's dances (the states are BehaviorDb.Beachzone.cs's, the floor BeachzoneWorld's).
// Off his own floor (the Arena, an Empowered one elsewhere) he calls people into spotlights instead of
// onto a colour.
namespace WorldServer.logic.behaviors
{
    // he starts once the three torches are lit; away from his island, at once
    internal class TorchesLit : Transition
    {
        public TorchesLit(string target) : base(target)
        {
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state) => host.World is not BeachzoneWorld w || !w.Waits(host);
    }

    // he lights the fourth torch himself
    internal class LightTheLast : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            (host.World as BeachzoneWorld)?.LightTorch(BeachzoneWorld.Torches.Length - 1);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // "Everybody on PINK!": he calls a colour, its squares light and the rest go dark; when the beat
    // drops, everyone within 13 tiles who isn't on it is burnt. `calls` of them (0: for as long as the
    // state lasts), `firstMs` to get there at first and `quicker` less each time, no less than
    // `leastMs`. With `bluff`, now and then he changes his mind halfway. Away from his dance floor he
    // lights three spotlights by the players instead.
    internal class DanceFloor : Behavior
    {
        public const double Reach = 13, Spot = 2.3;
        private const int BurnMs = 700, BluffPercent = 45;
        private static readonly uint[] Tints = { 0xFFFF5FB0, 0xFF3A8CF0, 0xFF4ED04A, 0xFFFFE45A };
        private readonly int _calls, _firstMs, _quicker, _leastMs, _damage, _everyMs;
        private readonly bool _bluff;

        private enum Beat { Wait, Called, Burnt }

        private sealed class Dance
        {
            public Beat Beat;
            public int Ms, Calls, Colour = -1, Time, ChangeAt;
            public List<Position> Spots;
        }

        public DanceFloor(int calls, int firstMs, int quicker, int leastMs, int damage, int everyMs = 500, bool bluff = false)
        {
            _calls = calls;
            _firstMs = firstMs;
            _quicker = quicker;
            _leastMs = leastMs;
            _damage = damage;
            _everyMs = everyMs;
            _bluff = bluff;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Dance();

        protected override void OnStateExit(Entity host, TickTime time, ref object state) => Floor(host)?.ResetFloor();

        // his own floor, with him by it
        private static BeachzoneWorld Floor(Entity host) =>
            host.World is BeachzoneWorld w && Beach.Within(host, BeachzoneWorld.GodSpot.X, BeachzoneWorld.GodSpot.Y, 14) ? w : null;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Dance d || host.World == null)
                return;
            d.Ms += time.ElapsedMsDelta;
            switch (d.Beat)
            {
                case Beat.Wait:
                    if (d.Ms < _everyMs || _calls > 0 && d.Calls >= _calls)
                        return;
                    d.Time = Math.Max(_leastMs, _firstMs - _quicker * d.Calls);
                    d.Calls++;
                    d.ChangeAt = _bluff && d.Calls > 1 && Random.Next(100) < BluffPercent ? d.Time / 2 : 0;
                    Call(host, d, false);
                    return;
                case Beat.Called:
                    if (d.ChangeAt > 0 && d.Ms >= d.ChangeAt)
                    {
                        // a new colour, with the whole of the time it takes to cross the floor
                        d.ChangeAt = 0;
                        d.Time = Math.Max(_leastMs, 2000);
                        Call(host, d, true);
                    }
                    else if (d.Ms >= d.Time)
                        Burn(host, d);
                    return;
                default:
                    if (d.Ms < BurnMs)
                        return;
                    Floor(host)?.ResetFloor();
                    Go(d, Beat.Wait);
                    return;
            }
        }

        private static void Go(Dance d, Beat beat)
        {
            d.Beat = beat;
            d.Ms = 0;
        }

        private void Call(Entity host, Dance d, bool changed)
        {
            // never the colour they're on already
            d.Colour = d.Colour < 0 ? Random.Next(4) : (d.Colour + 1 + Random.Next(3)) % 4;
            Go(d, Beat.Called);
            var floor = Floor(host);
            if (floor != null)
            {
                var name = BeachzoneWorld.Colours[d.Colour].ToUpperInvariant();
                FightShots.Say(host, changed ? $"Ha, fooled you! {name}! {name}!" : $"Everybody on {name}!");
                floor.CallColour(d.Colour);
                d.Spots = null;
            }
            else
            {
                FightShots.Say(host, changed ? "Ha, fooled you! Over there!" : "Into the spotlights, everybody!");
                d.Spots = Spotlights(host);
                foreach (var s in d.Spots)
                    Beach.Mark(host, s.X, s.Y, Spot, d.Time, Tints[d.Colour]);
            }
            FightShots.Flash(host, Tints[d.Colour] & 0xFFFFFF, 0.3f, 3);
        }

        // three, each within a few steps of someone, on ground one can stand on
        private static List<Position> Spotlights(Entity host)
        {
            var spots = new List<Position>();
            var players = Beach.PlayersNear(host, Reach).ToList();
            for (var tries = 0; spots.Count < 3 && tries < 60; tries++)
            {
                Entity from = players.Count > 0 ? players[Random.Next(players.Count)] : host;
                double a = Random.NextDouble() * Math.PI * 2, r = 2 + Random.NextDouble() * 4;
                double x = from.X + Math.Cos(a) * r, y = from.Y + Math.Sin(a) * r;
                if (Beach.Within(host, x, y, Reach - 2) && host.World.IsPassable(x, y, true) && spots.All(s => Math.Abs(s.X - x) + Math.Abs(s.Y - y) > 4))
                    spots.Add(new Position((float)x, (float)y));
            }
            if (spots.Count == 0)
                spots.Add(new Position(host.X, host.Y));
            return spots;
        }

        private void Burn(Entity host, Dance d)
        {
            Go(d, Beat.Burnt);
            var floor = d.Spots == null ? Floor(host) : null;
            if (floor == null && d.Spots == null)
                return;
            floor?.Burn(d.Colour);
            foreach (var p in Beach.PlayersNear(host, floor != null ? 30 : Reach).ToList())
            {
                // (a little grace: a player's place here is a tick old)
                var safe = floor != null
                    ? !Beach.Within(p, BeachzoneWorld.GodSpot.X, BeachzoneWorld.GodSpot.Y, Reach) || OnColour(p.X, p.Y, d.Colour)
                    : d.Spots.Any(s => Beach.Within(p, s.X, s.Y, Spot + 0.4));
                if (safe)
                    continue;
                p.Damage(Beach.Damage(host, _damage), host);
                Beach.Burst(p, p.X, p.Y, 1.5, Tints[d.Colour]);
            }
        }

        // on a colour's square, or within a third of a tile of one
        public static bool OnColour(double x, double y, int colour)
        {
            const double grace = 0.35;
            return BeachzoneWorld.ColourAt(x, y) == colour
                || BeachzoneWorld.ColourAt(x + grace, y) == colour || BeachzoneWorld.ColourAt(x - grace, y) == colour
                || BeachzoneWorld.ColourAt(x, y + grace) == colour || BeachzoneWorld.ColourAt(x, y - grace) == colour;
        }
    }

    // the conga line: `count` dancers (and one more for every two players past the first) fall in
    // behind him as he leads a figure of eight round his own place; on every third beat they all kick,
    // a shot to either side of the line
    internal class LeadTheConga : Behavior
    {
        private const double Period = 17, Wide = 7, Tall = 5.5, GapS = 0.62, Catch = 7;
        private const int KickMs = 2400, MostDancers = 12;
        private readonly string _dancer;
        private readonly int _count;

        private sealed class Line
        {
            public double T;
            public int Kick;
            public List<Entity> Dancers;
        }

        public LeadTheConga(string dancer, int count)
        {
            _dancer = dancer;
            _count = count;
        }

        public static (double X, double Y) Path(Position home, double t)
        {
            var a = t * Math.PI * 2 / Period;
            return (home.X + Wide * Math.Sin(a), home.Y + Tall * Math.Sin(2 * a));
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Line();

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Line { Dancers: not null } l)
                foreach (var d in l.Dancers.Where(d => !FightShots.Gone(d)))
                    d.World.LeaveWorld(d);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Line l || host.World == null)
                return;
            var home = Beach.Home(host);
            if (l.Dancers == null)
            {
                l.Dancers = new List<Entity>();
                var n = Math.Min(MostDancers, _count + Math.Max(0, Beach.PlayersNear(host, 25).Count() - 1) / 2);
                for (var i = 0; i < n; i++)
                {
                    var d = FightShots.Add(host, _dancer, host.X, host.Y);
                    d.AltTextureIndex = i % 4;
                    l.Dancers.Add(d);
                }
            }
            var dt = time.ElapsedMsDelta / 1000.0;
            l.T += dt;
            Step(host, Path(home, l.T), dt);
            for (var i = 0; i < l.Dancers.Count; i++)
                if (!FightShots.Gone(l.Dancers[i]))
                    Step(l.Dancers[i], Path(home, Math.Max(0, l.T - GapS * (i + 1))), dt);
            if ((l.Kick += time.ElapsedMsDelta) < KickMs)
                return;
            l.Kick = 0;
            for (var i = 0; i < l.Dancers.Count; i++)
            {
                var at = l.T - GapS * (i + 1);
                if (FightShots.Gone(l.Dancers[i]) || at <= 0)
                    continue;
                var (x0, y0) = Path(home, at - 0.1);
                var (x1, y1) = Path(home, at + 0.1);
                var way = Math.Atan2(y1 - y0, x1 - x0) * 180 / Math.PI;
                FightShots.Fire(l.Dancers[i], 0, way + 90);
                FightShots.Fire(l.Dancers[i], 0, way - 90);
            }
        }

        // from wherever it was, onto its place in the line
        private static void Step(Entity e, (double X, double Y) to, double dt)
        {
            double dx = to.X - e.X, dy = to.Y - e.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01)
                return;
            var step = Math.Min(d, Catch * dt);
            e.ValidateAndMove((float)(e.X + dx / d * step), (float)(e.Y + dy / d * step));
        }
    }

    // a party ball: bounces round where it was thrown from, within `radius`, for as long as it lives;
    // it hurts whoever it rolls over and throws a ring of confetti at every bounce
    internal class BounceAbout : Behavior
    {
        private const int AgainMs = 1200;
        private const double Reach = 0.95;
        private readonly double _speed, _radius;
        private readonly int _damage, _ring;

        private sealed class Ball
        {
            public double Vx, Vy;
            public int Ms;
            public readonly Dictionary<int, int> HitAt = new Dictionary<int, int>();
        }

        public BounceAbout(double speed, double radius, int damage, int ring)
        {
            _speed = speed;
            _radius = radius;
            _damage = damage;
            _ring = ring;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var a = Random.NextDouble() * Math.PI * 2;
            state = new Ball { Vx = Math.Cos(a) * _speed, Vy = Math.Sin(a) * _speed };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Ball b || host.World == null)
                return;
            b.Ms += time.ElapsedMsDelta;
            var dt = time.ElapsedMsDelta / 1000.0;
            var home = Beach.Home(host);
            double x0 = host.X, y0 = host.Y, x = x0 + b.Vx * dt, y = y0 + b.Vy * dt;
            double dx = x - home.X, dy = y - home.Y;
            if (dx * dx + dy * dy > _radius * _radius && b.Vx * dx + b.Vy * dy > 0 || !host.World.IsPassable(x, y))
            {
                // off the edge, towards somewhere on the other side
                var a = Math.Atan2(home.Y - y0, home.X - x0) + (Random.NextDouble() - 0.5) * 1.5;
                b.Vx = Math.Cos(a) * _speed;
                b.Vy = Math.Sin(a) * _speed;
                // two rings of `_ring`, the second colour between the first's
                var gap = 360.0 / _ring;
                var turn = Random.Next(360);
                FightShots.Fire(host, 0, turn, _ring, gap);
                FightShots.Fire(host, 1, turn + gap / 2, _ring, gap);
            }
            else
                host.Move((float)x, (float)y);
            foreach (var p in Beach.PlayersNear(host, 6).ToList())
            {
                if (b.HitAt.TryGetValue(p.Id, out var at) && b.Ms - at < AgainMs || !Beach.Crosses(x0, y0, host.X, host.Y, p, Reach))
                    continue;
                b.HitAt[p.Id] = b.Ms;
                p.Damage(Beach.Damage(host, _damage), host);
            }
        }
    }

    // keeps `count` party balls about (one more for every three players past the first), another
    // `againMs` after one is popped
    internal class ThrowPartyBalls : Behavior
    {
        private readonly string _ball;
        private readonly int _count, _againMs;

        private sealed class Balls
        {
            public readonly List<Entity> Up = new List<Entity>();
            public int Ms;
            public bool Thrown;
        }

        public ThrowPartyBalls(string ball, int count, int againMs)
        {
            _ball = ball;
            _count = count;
            _againMs = againMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Balls();

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Balls b)
                foreach (var e in b.Up.Where(e => !FightShots.Gone(e)))
                    e.World.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Balls b || host.World == null)
                return;
            b.Up.RemoveAll(FightShots.Gone);
            var most = _count + Math.Max(0, Beach.PlayersNear(host, 25).Count() - 1) / 3;
            if (b.Up.Count >= most)
            {
                b.Ms = 0;
                return;
            }
            if (b.Thrown && (b.Ms += time.ElapsedMsDelta) < _againMs)
                return;
            b.Ms = 0;
            // the first lot together
            do
            {
                var ball = FightShots.Add(host, _ball, host.X, host.Y);
                ball.SetSpawnPoint(Beach.Home(host));
                b.Up.Add(ball);
            } while (!b.Thrown && b.Up.Count < most);
            b.Thrown = true;
        }
    }

    // the last song, as Exalted Sanctum's god is beaten: what's left of him must go within the song, or
    // he's back at `part` for an encore, each `longerMs` longer than the one before
    internal class LastSong : Behavior
    {
        private readonly double _part;
        private readonly int _songMs, _longerMs;

        private sealed class Song { public int Ms, Songs, Told; }

        public LastSong(double part, int songMs, int longerMs)
        {
            _part = part;
            _songMs = songMs;
            _longerMs = longerMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Song();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Song s || host is not Enemy e || e.Health <= 0)
                return;
            s.Ms += time.ElapsedMsDelta;
            var left = _songMs + _longerMs * s.Songs - s.Ms;
            if (left > 0)
            {
                var tell = left <= 5000 ? 2 : left <= 10000 ? 1 : 0;
                if (tell > s.Told)
                    FightShots.Say(host, tell == 1 ? "Ten seconds left on this one!" : "Five! Four! Three...");
                s.Told = tell;
                return;
            }
            s.Songs++;
            s.Ms = s.Told = 0;
            e.Health = Math.Max(e.Health, (int)(e.MaxHealth * _part));
            FightShots.Say(host, s.Songs == 1 ? "ENCORE! One more time, from the top!" : "I could do this ALL NIGHT! Again!");
            FightShots.Flash(host, 0xFFE45A, 0.2f, 5);
        }
    }
}
