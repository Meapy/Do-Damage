using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// Belladonna's fight (the states are BehaviorDb.Belladonna.cs's), after the original's own. Everything is
// measured from where she was planted, so she fights the same in the Arena; what doesn't fit there is
// pulled in towards her (Garden.Open). What she shares with the Beachzone's hosts is Beach's.
namespace WorldServer.logic.behaviors
{
    internal static class Garden
    {
        // her grove's clearing (tools/build_garden.py) and the four beds her buds take root in
        public const double Radius = 16;
        public const double Bed = 10.5;
        public const string Seed = "Bella Seed";
        public static readonly string[] Buds = { "vlntns Bella Bud 1", "vlntns Bella Bud 2", "vlntns Bella Bud 3", "vlntns Bella Bud 4" };
        // the red ones hurt, the white ones quiet, the yellow ones slow
        public static readonly (string Name, uint Colour)[] Flowers = { ("vlntns Red", 0xFFFF5A5A), ("vlntns White", 0xFFE4F0FF), ("vlntns Yellow", 0xFFFFD45A) };
        public const uint Berry = 0xFF3A62E0, Pink = 0xFFFF7FB0;

        public static bool Flower(Entity e) => Flowers.Any(f => f.Name == e.ObjectDesc.IdName);

        public static bool Mine(Entity e) => e.ObjectDesc.IdName == Seed || Buds.Contains(e.ObjectDesc.IdName) || Flower(e);

        // the place asked for, or as far out from her home towards it as one can stand
        public static Position Open(Entity host, double dx, double dy)
        {
            var home = Beach.Home(host);
            for (var part = 1.0; part > 0.15; part -= 0.1)
                if (host.World.IsPassable(home.X + dx * part, home.Y + dy * part, true))
                    return new Position((float)(home.X + dx * part), (float)(home.Y + dy * part));
            return home;
        }

        // a step towards a place; whether it's there
        public static bool StepTo(Entity e, Position to, double speed, int ms)
        {
            double dx = to.X - e.X, dy = to.Y - e.Y, d = Math.Sqrt(dx * dx + dy * dy), step = speed * ms / 1000.0;
            if (d <= step || d < 0.02)
            {
                e.Move(to.X, to.Y);
                return true;
            }
            e.ValidateAndMove((float)(e.X + dx / d * step), (float)(e.Y + dy / d * step));
            return false;
        }

        public static double Angle(double x0, double y0, double x1, double y1) => Math.Atan2(y1 - y0, x1 - x0) * 180 / Math.PI;

        // how many players past the first she's up against
        public static int Extra(Entity host) => Math.Max(0, Beach.PlayersNear(host, 30).Count() - 1);
    }

    // everything she grew goes with her
    internal class GardenWilts : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World == null)
                return;
            foreach (var e in host.World.Enemies.Values.Where(e => !FightShots.Gone(e) && Garden.Mine(e) && e.DistTo(host) < 40).ToList())
            {
                Beach.Burst(e, e.X, e.Y, 1, Garden.Pink);
                host.World.LeaveWorld(e);
            }
            Beach.Burst(host, host.X, host.Y, 6, Garden.Pink);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a plant opens: its looks (alternative textures, 0 its own) one after another over `ms`, then the last
    // stays; with `mend` it is whole again by then
    internal class Unfurl : Behavior
    {
        private readonly int _ms;
        private readonly bool _mend;
        private readonly int[] _looks;

        private sealed class Opening { public int Ms, From; }

        public Unfurl(int ms, bool mend, params int[] looks)
        {
            _ms = ms;
            _mend = mend;
            _looks = looks;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Opening { From = (host as Enemy)?.Health ?? 0 };
            host.AltTextureIndex = _looks[0];
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Opening o || o.Ms >= _ms)
                return;
            o.Ms = Math.Min(_ms, o.Ms + time.ElapsedMsDelta);
            var look = _looks[Math.Min(_looks.Length - 1, o.Ms * _looks.Length / _ms)];
            if (host.AltTextureIndex != look)
                host.AltTextureIndex = look;
            if (_mend && host is Enemy e && e.Health > 0)
                e.Health = Math.Max(e.Health, o.From + (int)((long)(e.MaxHealth - o.From) * o.Ms / _ms));
        }
    }

    // round and round a small circle on her own spot
    internal class Twirl : Behavior
    {
        private readonly double _radius, _periodMs;

        public Twirl(double radius, double periodMs)
        {
            _radius = radius;
            _periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            var home = Beach.Home(host);
            var a = ms / _periodMs * Math.PI * 2;
            Garden.StepTo(host, new Position((float)(home.X + Math.Cos(a) * _radius), (float)(home.Y + Math.Sin(a) * _radius)), 8, time.ElapsedMsDelta);
        }
    }

    // from one place in the garden to another
    internal class RoamGarden : Behavior
    {
        private const int GiveUpMs = 5000;
        private readonly double _speed, _radius;

        private sealed class Walk
        {
            public Position To;
            public int Ms;
        }

        public RoamGarden(double speed, double radius)
        {
            _speed = speed;
            _radius = radius;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = null;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            if (state is not Walk w)
            {
                double a = Random.NextDouble() * Math.PI * 2, r = _radius * (0.4 + 0.6 * Random.NextDouble());
                state = w = new Walk { To = Garden.Open(host, Math.Cos(a) * r, Math.Sin(a) * r) };
            }
            w.Ms += time.ElapsedMsDelta;
            if (Garden.StepTo(host, w.To, _speed, time.ElapsedMsDelta) || w.Ms > GiveUpMs)
                state = null;
        }
    }

    // "You will be as food to my children!": she throws `count` seeds (one more a player, at most `most`)
    // into a ring round her home. They sprout, then circle: petals inwards, straight at her and then
    // slanting so that they close a smaller ring, and spears outwards. The ring turns back now and then.
    // Nothing hurts them until SeedsOpen.
    internal class SeedRing : Behavior
    {
        private const double Radius = 7, DegreesPerSecond = 24;
        private const int ThrowMs = 1500, SproutMs = 2400, PetalMs = 1500, SpearMs = 2100;
        private const int Grown = 4;
        private readonly int _count, _most;

        private sealed class Ring
        {
            public int Ms, Petals, Spears = -600, TurnIn = 5000, Count;
            public double Angle, Way = 1, Pace;
            public bool Slant;
            public Entity[] Seeds;
        }

        public SeedRing(int count, int most)
        {
            _count = count;
            _most = most;
        }

        private static Position Place(Entity host, Ring r, int i)
        {
            var a = (r.Angle + 360.0 * i / r.Count) * Math.PI / 180;
            return Garden.Open(host, Math.Cos(a) * Radius, Math.Sin(a) * Radius);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var r = new Ring { Count = Math.Min(_most, _count + Garden.Extra(host)), Angle = Random.Next(360) };
            state = r;
            if (host.World == null)
                return;
            for (var i = 0; i < r.Count; i++)
            {
                var at = Place(host, r, i);
                host.World.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.Throw, Color = new ARGB(Garden.Pink), TargetObjectId = host.Id,
                    Pos1 = at, Pos2 = new Position(host.X, host.Y)
                }, host);
                Beach.Mark(host, at.X, at.Y, 0.8, ThrowMs, Garden.Pink);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Ring { Seeds: not null } r)
                foreach (var s in r.Seeds.Where(s => !FightShots.Gone(s)))
                    s.World.LeaveWorld(s);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Ring r || host.World == null)
                return;
            r.Ms += time.ElapsedMsDelta;
            if (r.Ms < ThrowMs)
                return;
            if (r.Seeds == null)
            {
                r.Seeds = new Entity[r.Count];
                for (var i = 0; i < r.Count; i++)
                {
                    var at = Place(host, r, i);
                    r.Seeds[i] = FightShots.Add(host, Garden.Seed, at.X, at.Y);
                    FightShots.Invulnerable(r.Seeds[i], true);
                }
                return;
            }
            var look = Math.Min(Grown, 1 + (r.Ms - ThrowMs) * (Grown - 1) / SproutMs);
            foreach (var s in r.Seeds)
                if (!FightShots.Gone(s) && s.AltTextureIndex != look)
                    s.AltTextureIndex = look;
            if (look < Grown)
                return;

            if ((r.TurnIn -= time.ElapsedMsDelta) <= 0)
            {
                r.Way = -r.Way;
                r.TurnIn = 4000 + Random.Next(3500);
            }
            // it slows, stops and turns rather than jumping back
            var ease = time.ElapsedMsDelta / 500.0;
            r.Pace += Math.Clamp(r.Way - r.Pace, -ease, ease);
            r.Angle += r.Pace * DegreesPerSecond * time.ElapsedMsDelta / 1000;
            for (var i = 0; i < r.Count; i++)
                if (!FightShots.Gone(r.Seeds[i]))
                    Garden.StepTo(r.Seeds[i], Place(host, r, i), 6, time.ElapsedMsDelta);

            var home = Beach.Home(host);
            if ((r.Petals += time.ElapsedMsDelta) >= PetalMs)
            {
                r.Petals = 0;
                r.Slant = !r.Slant;
                foreach (var s in r.Seeds)
                    if (!FightShots.Gone(s))
                        FightShots.Fire(s, 0, Garden.Angle(s.X, s.Y, home.X, home.Y) + (r.Slant ? 38 : 0));
            }
            if ((r.Spears += time.ElapsedMsDelta) >= SpearMs)
            {
                r.Spears = 0;
                foreach (var s in r.Seeds)
                    if (!FightShots.Gone(s))
                        FightShots.Fire(s, 1, Garden.Angle(home.X, home.Y, s.X, s.Y), 3, 16);
            }
        }

        public static bool IsGrown(Entity seed) => seed.AltTextureIndex == Grown;
    }

    // her grown seeds can be hurt
    internal class SeedsOpen : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            foreach (var s in FightShots.Near(host, Garden.Seed, 30))
                if (SeedRing.IsGrown(s) && s.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                {
                    FightShots.Invulnerable(s, false);
                    FightShots.Flash(s, 0xFFFFFF, 0.2f, 3);
                }
        }
    }

    // flowers come up all over the garden, `count` at a time (two more a player, at most `most`), every
    // `everyMs`: never under anyone, nor close to each other, and marked while they grow
    internal class GrowFlowers : Behavior
    {
        public const int BloomMs = 1800;
        private const int FirstMs = 1200;
        private const double Apart = 2.8, FromPlayers = 1.9, Circle = 1.6;
        private readonly int _count, _most, _everyMs;

        public GrowFlowers(int count, int most, int everyMs)
        {
            _count = count;
            _most = most;
            _everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _everyMs - FirstMs;

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (host.World != null)
                foreach (var e in host.World.Enemies.Values.Where(e => !FightShots.Gone(e) && Garden.Flower(e) && e.DistTo(host) < 40).ToList())
                    e.World.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            if (ms < _everyMs || host.World == null)
                return;
            state = 0;
            var home = Beach.Home(host);
            var players = Beach.PlayersNear(host, 40).ToList();
            var at = new List<Position>();
            var n = Math.Min(_most, _count + 2 * Garden.Extra(host));
            for (var tries = 0; at.Count < n && tries < n * 12; tries++)
            {
                double a = Random.NextDouble() * Math.PI * 2, r = Garden.Radius * Math.Sqrt(Random.NextDouble());
                float x = (float)Math.Floor(home.X + Math.Cos(a) * r) + 0.5f, y = (float)Math.Floor(home.Y + Math.Sin(a) * r) + 0.5f;
                if (!host.World.IsPassable(x, y, true) || Beach.Within(host, x, y, 2)
                    || at.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < Apart * Apart) || players.Any(p => Beach.Within(p, x, y, FromPlayers)))
                    continue;
                at.Add(new Position(x, y));
            }
            for (var i = 0; i < at.Count; i++)
            {
                // two reds, then one of each of the others
                var (name, colour) = Garden.Flowers[i % 4 == 3 ? 2 : i % 4 == 2 ? 1 : 0];
                FightShots.Add(host, name, at[i].X, at[i].Y);
                Beach.Mark(host, at[i].X, at[i].Y, Circle, BloomMs, colour);
            }
        }
    }

    // "My thorns will drive you away!": her four buds, for as long as the states under this one last. In the
    // state `orbits` they circle her, each at its own distance; after it they take root in the four beds
    // and send out arms of spears that sweep the garden clockwise, with petals at whoever hides behind
    // them. Nothing hurts them but in the state `open`.
    internal class BudGuard : Behavior
    {
        private const int SpearMs = 1500, ArmMs = 270, PetalMs = 1900, RootMs = 2600;
        private const double ArmTurn = 6.5;
        private readonly string _orbits, _open;

        private sealed class Guard
        {
            public int Ms, Rooted = -1, Shot, Petals;
            public double Arm;
            public Entity[] Buds;
            public Position[] Beds;
        }

        public BudGuard(string orbits, string open)
        {
            _orbits = orbits;
            _open = open;
        }

        // how far out bud `i` circles
        private static double Out(int i) => 4 + 2.6 * i;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Guard();

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Guard { Buds: not null } g)
                foreach (var b in g.Buds.Where(b => !FightShots.Gone(b)))
                    b.World.LeaveWorld(b);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Guard g || host.World == null)
                return;
            g.Ms += time.ElapsedMsDelta;
            g.Shot += time.ElapsedMsDelta;
            if (g.Buds == null)
            {
                g.Buds = Garden.Buds.Select(b => FightShots.Add(host, b, host.X, host.Y)).ToArray();
                // north-east, south-east, south-west, north-west
                g.Beds = new[] { (X: 1, Y: -1), (X: 1, Y: 1), (X: -1, Y: 1), (X: -1, Y: -1) }.Select(c => Garden.Open(host, c.X * Garden.Bed, c.Y * Garden.Bed)).ToArray();
                foreach (var b in g.Buds)
                    FightShots.Invincible(b, true);
            }
            var now = host.CurrentState?.Name;
            if (string.Equals(now, _orbits, StringComparison.OrdinalIgnoreCase))
                Orbit(host, g, time.ElapsedMsDelta);
            else
                Root(g, time.ElapsedMsDelta);
            if (!string.Equals(now, _open, StringComparison.OrdinalIgnoreCase))
                return;
            foreach (var b in g.Buds)
                if (!FightShots.Gone(b) && b.HasConditionEffect(ConditionEffectIndex.Invincible))
                {
                    FightShots.Invincible(b, false);
                    FightShots.Flash(b, 0xFFFFFF, 0.2f, 5);
                }
        }

        private static void Orbit(Entity host, Guard g, int ms)
        {
            for (var i = 0; i < g.Buds.Length; i++)
            {
                if (FightShots.Gone(g.Buds[i]))
                    continue;
                // the nearer go round quicker, every other one the other way
                var a = Math.PI / 2 * i + (i % 2 == 0 ? 1 : -1) * g.Ms / 1000.0 * 5.2 / Out(i);
                Garden.StepTo(g.Buds[i], Garden.Open(host, Math.Cos(a) * Out(i), Math.Sin(a) * Out(i)), 9, ms);
            }
            if (g.Shot < SpearMs)
                return;
            g.Shot = 0;
            g.Arm += 23;
            for (var i = 0; i < g.Buds.Length; i++)
                if (!FightShots.Gone(g.Buds[i]))
                    FightShots.Fire(g.Buds[i], 0, g.Arm + 45 * i, 5, 72);
        }

        private static void Root(Guard g, int ms)
        {
            if (g.Rooted < 0)
            {
                g.Rooted = 0;
                g.Arm = 0;
                for (var i = 0; i < g.Buds.Length; i++)
                    if (!FightShots.Gone(g.Buds[i]))
                        Beach.Mark(g.Buds[i], g.Beds[i].X, g.Beds[i].Y, 2, RootMs, Garden.Pink);
            }
            g.Rooted += ms;
            for (var i = 0; i < g.Buds.Length; i++)
                if (!FightShots.Gone(g.Buds[i]))
                    Garden.StepTo(g.Buds[i], g.Beds[i], 9, ms);
            if (g.Rooted < RootMs)
            {
                g.Shot = 0;
                return;
            }
            if (g.Shot >= ArmMs)
            {
                g.Shot = 0;
                g.Arm += ArmTurn;
                foreach (var b in g.Buds)
                    if (!FightShots.Gone(b))
                        FightShots.Fire(b, 2, g.Arm, 4, 90);
            }
            if ((g.Petals += ms) < PetalMs)
                return;
            g.Petals = 0;
            // away from her, into the corner behind each
            for (var i = 0; i < g.Buds.Length; i++)
                if (!FightShots.Gone(g.Buds[i]))
                    FightShots.Fire(g.Buds[i], 1, -45 + 90 * i, 5, 28);
        }
    }

    // "YOU WILL NOT LEAVE HERE ALIVE!": she draws herself in where she stands, untouchable, with one great
    // spear at somebody and a circle where they were; then she's there, in a burst of leaves, of spears or
    // of petals
    internal class Lunge : Behavior
    {
        private const double Speed = 17, Reach = 14;
        private const int LongestMs = 1500;
        private readonly int _aimMs, _restMs;

        private enum Step { Rest, Aim, Dash }

        private sealed class Plan
        {
            public Step Step;
            public int Ms, Last = -1;
            public Position To;
        }

        public Lunge(int aimMs, int restMs)
        {
            _aimMs = aimMs;
            _restMs = restMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Plan();

        protected override void OnStateExit(Entity host, TickTime time, ref object state) => FightShots.Invincible(host, false);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Plan p || host.World == null)
                return;
            p.Ms += time.ElapsedMsDelta;
            switch (p.Step)
            {
                case Step.Rest:
                    if (p.Ms >= _restMs)
                        Aim(host, p);
                    return;
                case Step.Aim:
                    if (p.Ms >= _aimMs)
                        Go(p, Step.Dash);
                    return;
                default:
                    if (!Garden.StepTo(host, p.To, Speed, time.ElapsedMsDelta) && p.Ms < LongestMs)
                        return;
                    Go(p, Step.Rest);
                    FightShots.Invincible(host, false);
                    Land(host, p);
                    return;
            }
        }

        private static void Go(Plan p, Step step)
        {
            p.Step = step;
            p.Ms = 0;
        }

        private void Aim(Entity host, Plan p)
        {
            var near = Beach.PlayersNear(host, 24).ToList();
            if (near.Count == 0)
                return;
            var at = near[Random.Next(near.Count)];
            var home = Beach.Home(host);
            double dx = at.X - home.X, dy = at.Y - home.Y, d = Math.Sqrt(dx * dx + dy * dy), part = d > Reach ? Reach / d : 1;
            p.To = Garden.Open(host, dx * part, dy * part);
            Go(p, Step.Aim);
            FightShots.Invincible(host, true);
            FightShots.Fire(host, 5, Garden.Angle(host.X, host.Y, at.X, at.Y));
            Beach.Mark(host, p.To.X, p.To.Y, 2, _aimMs, 0xFFFF4FA0);
        }

        private static void Land(Entity host, Plan p)
        {
            Beach.Burst(host, host.X, host.Y, 2, Garden.Pink);
            // never the same twice running
            p.Last = p.Last < 0 ? Random.Next(3) : (p.Last + 1 + Random.Next(2)) % 3;
            var turn = Random.Next(360);
            if (p.Last == 0)
                FightShots.Fire(host, 12, turn, 14, 360 / 14.0);
            else if (p.Last == 1)
                FightShots.Fire(host, 11, turn, 12, 30);
            else
            {
                FightShots.Fire(host, 13, turn, 10, 36);
                FightShots.Fire(host, 14, turn + 18, 10, 36);
            }
        }
    }
}
