using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// The Beachzone's behaviours: its three games and what its hosts share. The Masked Party God's dances
// are PartyGodFights.cs, the states they all run in BehaviorDb.Beachzone.cs, the dance floor and the
// torches BeachzoneWorld's. They work anywhere (the Arena's Party God, the Empowered one a relic
// raises).
namespace WorldServer.logic.behaviors
{
    internal static class Beach
    {
        // a circle on the ground filling in over `ms`
        public static void Mark(Entity host, double x, double y, double radius, int ms, uint colour)
        {
            var at = new Position((float)x, (float)y);
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark, TargetObjectId = host.Id, Pos1 = at,
                Pos2 = new Position((float)radius, 0), Color = new ARGB(colour), Duration = ms
            }, ref at);
        }

        public static void Burst(Entity host, double x, double y, double radius, uint colour)
        {
            var at = new Position((float)x, (float)y);
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Diffuse, TargetObjectId = host.Id, Pos1 = at,
                Pos2 = new Position((float)(x + radius), (float)y), Color = new ARGB(colour)
            }, ref at);
        }

        // damage no shot carries, raised as the shots' is: the Elder and Empowered versions' by 1.3
        // (tools/make_elder.py), and by the monster's own scale
        public static int Damage(Entity host, int damage)
        {
            double d = damage;
            if (host.ObjectDesc.IdName.Contains("Elder ", StringComparison.Ordinal))
                d *= 1.3;
            if (host is Enemy e)
                d *= e.DamageScale;
            return (int)d;
        }

        public static IEnumerable<Player> PlayersNear(Entity host, double range) =>
            host.World == null ? Enumerable.Empty<Player>() : host.World.Players.Values.Where(p => !p.Dead && p.DistTo(host) <= range);

        public static bool Within(Entity e, double x, double y, double radius) =>
            (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y) <= radius * radius;

        // whether something going from one place to the other comes within `radius` of `e`
        public static bool Crosses(double x0, double y0, double x1, double y1, Entity e, double radius)
        {
            double dx = x1 - x0, dy = y1 - y0, l = dx * dx + dy * dy;
            var t = l < 1e-6 ? 0 : Math.Clamp(((e.X - x0) * dx + (e.Y - y0) * dy) / l, 0, 1);
            return Within(e, x0 + dx * t, y0 + dy * t, radius);
        }

        public static Position Home(Entity host) => host.SpawnPoint.Value;

        // another monster's friends, whichever version they are
        public static string Plain(Entity e) => BeachzoneWorld.Plain(e.ObjectDesc.IdName.Replace("Empowered ", ""));
    }

    // tells the Beachzone a host, or the god, fell; elsewhere his own helpers leave with him
    internal class PartyOver : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World is BeachzoneWorld w)
                w.Fell(host);
            else if (host.World != null && BeachzoneWorld.Helpers.TryGetValue(Beach.Plain(host), out var helpers))
                foreach (var e in host.World.Enemies.Values.Where(e => !FightShots.Gone(e) && helpers.Contains(Beach.Plain(e)) && e.DistTo(host) < 30).ToList())
                    host.World.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // the host can't be taken below `part` of its health in this state: no dance is skipped
    internal class KeepHealth : Behavior
    {
        private readonly double _part;

        public KeepHealth(double part) => _part = part;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => TickCore(host, time, ref state);

        // (a little under it, or HpLessTransition would never see the mark passed)
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy e)
                e.HpFloor = Math.Max(1, (int)(e.MaxHealth * _part) - 2);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy e)
                e.HpFloor = 0;
        }
    }

    // who comes: a name, how many, how many more for each player past the first, at most `Most`
    internal readonly record struct Guests(string Name, int Count, double PerPlayer = 0, int Most = 12);

    // guests come once, on free squares `near` to `far` tiles round the host's own place (`dy` below
    // it), a mark first
    internal class InviteGuests : Behavior
    {
        private const int MarkMs = 900;
        private readonly double _near, _far, _dy;
        private readonly Guests[] _guests;

        // only where the ball can reach them (Court)
        public bool OnCourt { get; init; }

        private sealed class Plan
        {
            public int Ms;
            public bool Done;
            public List<(string Name, float X, float Y)> Places;
        }

        public InviteGuests(double near, double far, double dy, params Guests[] guests)
        {
            _near = near;
            _far = far;
            _dy = dy;
            _guests = guests;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Plan();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Plan { Done: false } p || host.World == null)
                return;
            if (p.Places == null)
            {
                p.Places = new List<(string, float, float)>();
                var home = Beach.Home(host);
                var players = Math.Max(1, Beach.PlayersNear(host, 25).Count());
                foreach (var g in _guests)
                    for (var i = Math.Min(g.Most, g.Count + (int)(g.PerPlayer * (players - 1))); i > 0; i--)
                        for (var tries = 0; tries < (OnCourt ? 200 : 30); tries++)
                        {
                            double a = Random.NextDouble() * Math.PI * 2, d = _near + Random.NextDouble() * (_far - _near);
                            float x = (float)Math.Floor(home.X + Math.Cos(a) * d) + 0.5f, y = (float)Math.Floor(home.Y + _dy + Math.Sin(a) * d) + 0.5f;
                            if (OnCourt && !Court.Of(host).Holds(x, y))
                                continue;
                            if (!host.World.IsPassable(x, y, true) || p.Places.Any(o => o.X == x && o.Y == y))
                                continue;
                            p.Places.Add((g.Name, x, y));
                            Beach.Mark(host, x, y, 0.8, MarkMs, 0xFFFFD24A);
                            break;
                        }
                return;
            }
            if ((p.Ms += time.ElapsedMsDelta) < MarkMs)
                return;
            foreach (var (name, x, y) in p.Places)
            {
                FightShots.Add(host, name, x, y);
                Beach.Burst(host, x, y, 1, 0xFFFFF0B0);
            }
            p.Done = true;
        }
    }

    // on once none of `names` is left round the host, `afterMs` into the state at the soonest
    internal class GuestsGone : Transition
    {
        private readonly int _afterMs;
        private readonly string[] _names;

        public GuestsGone(int afterMs, string target, params string[] names) : base(target)
        {
            _afterMs = afterMs;
            _names = names;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            if (ms < _afterMs || host.World == null)
                return false;
            foreach (var e in host.World.Enemies.Values)
                if (!FightShots.Gone(e) && _names.Contains(e.ObjectDesc.IdName) && e.DistTo(host) <= 40)
                    return false;
            state = null;
            return true;
        }
    }

    // ---- Captain Pinch's volleyball ------------------------------------------------------------------

    // where the ball rolls and the crabs stay, so it can always reach them: the Beachzone's court, or a
    // square round where Captain Pinch (or a ball or crab put there without him) started
    internal readonly record struct Court(double Left, double Top, double Right, double Bottom)
    {
        // a crab's middle keeps this far inside, the ball's `BallEdge`
        public const double CrabEdge = 1, BallEdge = 0.8;
        private const double Half = 9;

        public static Court Beachzone => new Court(BeachzoneWorld.CourtLeft, BeachzoneWorld.CourtTop, BeachzoneWorld.CourtRight, BeachzoneWorld.CourtBottom);

        public static Court Of(Entity host)
        {
            if (host.World is BeachzoneWorld)
                return Beachzone;
            var pinch = host.World?.Enemies.Values.Where(e => Beach.Plain(e) == BeachzoneWorld.Pinch && e.DistTo(host) < 30).MinBy(e => e.DistTo(host));
            var home = Beach.Home(pinch ?? host);
            return new Court(home.X - Half, home.Y - Half, home.X + Half, home.Y + Half);
        }

        public bool Holds(double x, double y, double edge = CrabEdge) =>
            x >= Left + edge && x <= Right - edge && y >= Top + edge && y <= Bottom - edge;

        public (double X, double Y) Keep(double x, double y, double edge = CrabEdge) =>
            (Math.Clamp(x, Left + edge, Right - edge), Math.Clamp(y, Top + edge, Bottom - edge));
    }

    // the ball: no shot hurts it, each only knocks it away from whoever fired it. It rolls until it
    // slows, bounces off the court's edges (Court), and
    // bowls over every crab it meets at speed (into their state "Flipped"); one it comes to slowly
    // spikes it back with a ring of shots. A ball nobody has touched for a while is served: the
    // nearest crab sends it to the nearest player
    internal class RollBall : Behavior
    {
        public const double Flips = 3.2, Reach = 1.5;
        private const double Kick = 3.4, Spike = 4.5, Serve = 6, Fastest = 12, Friction = 0.62;
        // a shot that sends it within this of a crab's way sends it at the crab (radians)
        private const double Steer = 0.4;
        private const int ServeMs = 4500;

        private sealed class Roll { public double Vx, Vy; public int Idle, ServedMs; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Roll();
            if (host is Enemy e)
                e.HpFloor = 1;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Roll r || host is not Enemy e || host.World == null)
                return;
            if (e.Health < e.MaxHealth)
            {
                e.Health = e.MaxHealth;
                var by = e.DamageCounter?.LastHitter;
                if (by != null && by.World == host.World)
                {
                    var (kx, ky) = Aimed(host, host.X - by.X, host.Y - by.Y);
                    Push(r, kx, ky, Kick);
                    r.Idle = 0;
                }
            }
            r.ServedMs -= time.ElapsedMsDelta;
            if ((r.Idle += time.ElapsedMsDelta) >= ServeMs)
                ServeIt(host, r);
            var dt = time.ElapsedMsDelta / 1000.0;
            var speed = Math.Sqrt(r.Vx * r.Vx + r.Vy * r.Vy);
            double x = host.X + r.Vx * dt, y = host.Y + r.Vy * dt;
            foreach (var c in host.World.Enemies.Values)
            {
                if (FightShots.Gone(c) || !IsCrab(c) || !ThicketFights.In(c, "Up") || !Beach.Crosses(host.X, host.Y, x, y, c, Reach))
                    continue;
                if (r.ServedMs > 0)
                    continue;
                if (speed >= Flips)
                {
                    if (!ThicketFights.Force(c, "Flipped"))
                        continue;
                    Beach.Burst(c, c.X, c.Y, 1.6, 0xFFFFFFFF);
                    r.Vx *= 0.8;
                    r.Vy *= 0.8;
                }
                else
                {
                    Push(r, host.X - c.X, host.Y - c.Y, Spike);
                    FightShots.Fire(c, 1, Random.Next(360), 8, 45);
                }
            }
            if (r.Vx * r.Vx + r.Vy * r.Vy < 0.01)
                return;
            Bounce(host, r, ref x, ref y);
            host.Move((float)x, (float)y);
            var slow = Math.Pow(Friction, dt);
            r.Vx *= slow;
            r.Vy *= slow;
        }

        private static IEnumerable<Enemy> Standing(Entity host) =>
            host.World.Enemies.Values.Where(c => !FightShots.Gone(c) && IsCrab(c) && ThicketFights.In(c, "Up") && c.DistTo(host) < 16);

        private static (double X, double Y) Aimed(Entity host, double dx, double dy)
        {
            var way = Math.Atan2(dy, dx);
            var best = Steer;
            foreach (var c in Standing(host))
            {
                var to = Math.Atan2(c.Y - host.Y, c.X - host.X);
                var off = Math.Abs(Math.IEEERemainder(to - Math.Atan2(dy, dx), Math.PI * 2));
                if (off < best)
                    (best, way) = (off, to);
            }
            return (Math.Cos(way), Math.Sin(way));
        }

        private static void ServeIt(Entity host, Roll r)
        {
            r.Idle = 0;
            var p = host.GetNearestEntity(22, null);
            var by = Standing(host).MinBy(c => c.DistTo(host));
            if (p == null || by == null)
                return;
            // (it bowls nobody over on its way out)
            r.ServedMs = 700;
            r.Vx = r.Vy = 0;
            Push(r, p.X - host.X, p.Y - host.Y, Serve);
            Beach.Burst(host, host.X, host.Y, 1.4, 0xFFFF9A5A);
        }

        public static bool IsCrab(Entity e) => Beach.Plain(e) is BeachzoneWorld.Pinch or "Party Crab";

        private static void Push(Roll r, double dx, double dy, double by)
        {
            var d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01)
                (dx, dy, d) = (1, 0, 1);
            r.Vx += dx / d * by;
            r.Vy += dy / d * by;
            var v = Math.Sqrt(r.Vx * r.Vx + r.Vy * r.Vy);
            if (v > Fastest)
                (r.Vx, r.Vy) = (r.Vx / v * Fastest, r.Vy / v * Fastest);
        }

        private static void Bounce(Entity host, Roll r, ref double x, ref double y)
        {
            var (inX, inY) = Court.Of(host).Keep(x, y, Court.BallEdge);
            if (x != inX)
                r.Vx = x < inX ? Math.Abs(r.Vx) : -Math.Abs(r.Vx);
            if (y != inY)
                r.Vy = y < inY ? Math.Abs(r.Vy) : -Math.Abs(r.Vy);
            (x, y) = (inX, inY);
        }
    }

    // sideways along the sand and back, as crabs go, keeping near its own row and on the court
    internal class Scuttle : Behavior
    {
        private readonly double _speed, _range;

        private sealed class Going { public int Way, Ms; public double Dy; }

        public Scuttle(double speed, double range)
        {
            _speed = speed;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Going { Way = Random.Next(2) == 0 ? 1 : -1 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Going g)
                return;
            var home = Beach.Home(host);
            if ((g.Ms -= time.ElapsedMsDelta) <= 0)
            {
                g.Ms = 700 + Random.Next(1100);
                g.Way = host.X > home.X + _range ? -1 : host.X < home.X - _range ? 1 : -g.Way;
                g.Dy = (Random.NextDouble() - 0.5) * 0.7 + (home.Y - host.Y) * 0.25;
            }
            var step = _speed * time.ElapsedMsDelta / 1000.0;
            double toX = host.X + g.Way * step, toY = host.Y + g.Dy * step;
            var (x, y) = Court.Of(host).Keep(toX, toY);
            // turned back at the line
            if (x != toX)
                g.Way = x < toX ? -1 : 1;
            host.ValidateAndMove((float)x, (float)y);
        }
    }

    // ---- the Tiki Barkeep ----------------------------------------------------------------------------

    // a round on the house: everyone by the bar is healed for a moment and quick for a while
    internal class RoundOnTheHouse : Behavior
    {
        private readonly int _healMs, _speedyMs;

        public RoundOnTheHouse(int healMs, int speedyMs)
        {
            _healMs = healMs;
            _speedyMs = speedyMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            foreach (var p in Beach.PlayersNear(host, 18).ToList())
            {
                p.ApplyConditionEffect(ConditionEffectIndex.Healing, _healMs);
                p.ApplyConditionEffect(ConditionEffectIndex.Speedy, _speedyMs);
                Beach.Burst(p, p.X, p.Y, 1.5, 0xFF7CFF8A);
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // over the bar: the host lands `dx`, `dy` from its own place, and that's its place from then on
    internal class HopTo : Behavior
    {
        private readonly float _dx, _dy;

        public HopTo(double dx, double dy)
        {
            _dx = (float)dx;
            _dy = (float)dy;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var home = Beach.Home(host);
            Beach.Burst(host, host.X, host.Y, 2, 0xFFFFE0A0);
            var to = new Position(home.X + _dx, home.Y + _dy);
            host.Move(to.X, to.Y);
            host.SetSpawnPoint(to);
            Beach.Burst(host, to.X, to.Y, 2, 0xFFFFE0A0);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // ---- the Big Kahuna ------------------------------------------------------------------------------

    // sets of surf: a wall of water as long as the beach rolls in from the sea (east of the host's own
    // place) with `ways` through it, marked on the sand first; `surfers` ride in behind it
    internal class SurfSets : Behavior
    {
        public const int WarnMs = 1400;
        private const double Out = 4.5, Half = 13, Step = 1.15, Wide = 2.1;
        private readonly int _sets, _everyMs, _wave, _ways, _surfers;
        private readonly string _surfer;

        private sealed class Sea
        {
            public int Ms, Sets;
            public double[] Ways;
        }

        // sets 0: for as long as the state lasts
        public SurfSets(int sets, int everyMs, int wave, int ways = 2, string surfer = null, int surfers = 0)
        {
            _sets = sets;
            _everyMs = everyMs;
            _wave = wave;
            _ways = ways;
            _surfer = surfer;
            _surfers = surfers;
        }

        // how long `sets` of them take to come
        public static int LengthMs(int sets, int everyMs) => sets * (everyMs + WarnMs + 400);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Sea { Ms = _everyMs - 600 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Sea s || host.World == null)
                return;
            s.Ms += time.ElapsedMsDelta;
            var home = Beach.Home(host);
            if (s.Ways == null)
            {
                if (s.Ms < _everyMs || _sets > 0 && s.Sets >= _sets)
                    return;
                s.Ms = 0;
                s.Sets++;
                // one way through in each part of the beach, so there's always one in reach
                s.Ways = new double[_ways];
                var part = 2 * (Half - 1) / _ways;
                for (var i = 0; i < _ways; i++)
                {
                    s.Ways[i] = home.Y - (Half - 1) + part * i + Wide + Random.NextDouble() * (part - 2 * Wide);
                    for (var k = 0; k < 3; k++)
                        Beach.Mark(host, home.X + 1.5 - k * 3.5, s.Ways[i], 1.6, WarnMs + 1200, 0xFF8CFFB0);
                }
                return;
            }
            if (s.Ms < WarnMs)
                return;
            s.Ms = 0;
            if (host.ObjectDesc.Projectiles.TryGetValue(_wave, out var desc))
                for (var y = home.Y - Half; y <= home.Y + Half; y += Step)
                    if (s.Ways.All(w => Math.Abs(w - y) > Wide))
                        EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, Random), new Position((float)(home.X + Out), (float)y), (float)Math.PI);
            s.Ways = null;
            if (_surfer == null)
                return;
            var count = _surfers + Beach.PlayersNear(host, 25).Count() / 2;
            for (var i = 0; i < count; i++)
            {
                float x = home.X + 2.5f, y = (float)(home.Y + (Random.NextDouble() * 2 - 1) * (Half - 3));
                if (host.World.IsPassable(x, y, true))
                    FightShots.Add(host, _surfer, x, y);
            }
        }
    }

    // rides the beach: a line marked to the nearest player's row and along it, then down it at speed,
    // throwing surf up and down the beach as he goes; `rides` of them, then he lies there
    internal class RideTheWave : Behavior
    {
        private const int AimMs = 1000, RestMs = 400;
        private const double Speed = 17, Reach = 1.7, West = 10.5, East = 1.5;
        private readonly int _rides, _damage, _spray;

        private sealed class Ride
        {
            public int Left, Ms;
            public double Y, ToX, Thrown;
            public bool Going;
            public readonly HashSet<int> Hit = new HashSet<int>();
        }

        public RideTheWave(int rides, int damage, int spray)
        {
            _rides = rides;
            _damage = damage;
            _spray = spray;
        }

        // how long they take at the longest
        public static int LengthMs(int rides) => rides * (AimMs + RestMs + 1500);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Ride { Left = _rides };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Ride r || host.World == null || r.Left <= 0)
                return;
            r.Ms += time.ElapsedMsDelta;
            var home = Beach.Home(host);
            if (!r.Going)
            {
                if (r.Ms < RestMs)
                    return;
                var p = host.GetNearestEntity(22, null);
                if (p == null)
                    return;
                r.Y = Math.Clamp(p.Y, home.Y - 12, home.Y + 12);
                r.ToX = host.X > home.X - 4.5 ? home.X - West : home.X + East;
                r.Going = true;
                r.Ms = 0;
                r.Hit.Clear();
                // as he'll go: onto the row at a slant, then along it
                double x = host.X, y = host.Y, way = Math.Sign(r.ToX - x);
                for (var i = 0; i < 12 && Math.Abs(r.ToX - x) > 0.1; i++)
                {
                    Beach.Mark(host, x, y, 1.4, AimMs, 0xFF3CC8FF);
                    x += way * Math.Min(1.6, Math.Abs(r.ToX - x));
                    y += Math.Clamp(r.Y - y, -1.6, 1.6);
                }
                return;
            }
            if (r.Ms < AimMs)
                return;
            var step = Speed * time.ElapsedMsDelta / 1000.0;
            double x0 = host.X, y0 = host.Y;
            host.ValidateAndMove((float)(x0 + Math.Clamp(r.ToX - x0, -step, step)), (float)(y0 + Math.Clamp(r.Y - y0, -step, step)));
            foreach (var p in Beach.PlayersNear(host, 12).ToList())
                if (Beach.Crosses(x0, y0, host.X, host.Y, p, Reach) && r.Hit.Add(p.Id))
                    p.Damage(Beach.Damage(host, _damage), host);
            if ((r.Thrown += step) >= 2.4)
            {
                r.Thrown = 0;
                FightShots.Fire(host, _spray, 90);
                FightShots.Fire(host, _spray, 270);
            }
            // there, or stopped by something on the sand
            if (Math.Abs(host.X - r.ToX) > 0.2 && Math.Abs(host.X - x0) > 0.01)
                return;
            r.Going = false;
            r.Ms = 0;
            r.Left--;
        }
    }
}
