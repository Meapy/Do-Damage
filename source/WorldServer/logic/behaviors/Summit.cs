using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.net.datas;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.crucible;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Summit, the Crucible's tenth floor (BehaviorDb.CrucibleUpper.cs): Caedryn, the First
    // Climber. His rule: he knows your craft. Every so often he looks at who came up, names one of
    // their crafts and fights with it (FirstClimber); if it hits nobody he is thrown off balance, his
    // guard down. Then the five relics of the lower floors turned on their owners (FiveRelics), the
    // four champions above them as the tower remembers them (Remembers and what goes with each), and
    // the last stair, which falls away behind whoever climbs it (LastAscent).
    public enum Craft { Blade, Bow, Arcane, Shadow, Faith }

    // What needs no world: tested (CrucibleTests)
    public static class SummitRules
    {
        // whose craft an ability is, by its slot type
        public static Craft Of(int ability) => ability switch
        {
            15 or 20 or 32 => Craft.Bow,                       // quivers, traps, the Mechanic's tools
            11 or 19 or 21 or 23 or 128 or 140 or 5000 => Craft.Arcane, // spells, skulls, orbs, scepters, summons, grafts, the maw
            13 or 18 or 22 or 25 or 130 or 138 => Craft.Shadow,  // cloaks, poisons, prisms, stars, the Monk's and Adept's
            4 or 12 or 28 or 30 or 126 or 132 => Craft.Faith,    // tomes, seals, lutes, pearls, fields, censers
            _ => Craft.Blade,                                    // shields, helms, wakizashis, and whoever comes next
        };

        public const double FromTheParty = 0.7;

        // the next he calls: one of the party's more often than not, never the last again
        public static Craft Next(IReadOnlyCollection<Craft> party, Craft? last, Random rng)
        {
            var theirs = party.Where(c => c != last).Distinct().ToList();
            var from = theirs.Count > 0 && rng.NextDouble() < FromTheParty ? theirs
                : Enum.GetValues<Craft>().Where(c => c != last).ToList();
            return from[rng.Next(from.Count)];
        }

        // whether a craft that struck `hit` of `climbers` was beaten: nobody alone, fewer than half of a group
        public static bool Beaten(int hit, int climbers) => hit == 0 || hit * 2 < climbers;

        // whether (px, py) is on the lane from (x, y) along `angle`, `half` to each side
        public static bool OnLane(double px, double py, double x, double y, double angle, double length, double half)
        {
            var (dx, dy) = (px - x, py - y);
            var along = dx * Math.Cos(angle) + dy * Math.Sin(angle);
            return along >= -half && along <= length + half && Math.Abs(-dx * Math.Sin(angle) + dy * Math.Cos(angle)) <= half;
        }

        // ---- the last stair: a spiral in from the floor's edge to the crown, `Laps` round. Drawn at
        // the forms' design size (ArenaForms.Grow); how far up it is counted in squares of the floor. ----

        public const double Laps = 1.5, Outer = 18.4, Inner = 7.2, Half = 2.2, CrownReach = 6;
        private const double Start = Math.PI / 2, Sweep = 2 * Math.PI * Laps;
        // half of it missing, one side then the other, every so many squares
        private const double GapFrom = 30, GapEvery = 24, GapLong = 5;

        private static double Radius(double turn) => Outer - (Outer - Inner) * turn / Sweep;

        private static readonly double[] Lengths = Measure();

        private static double[] Measure()
        {
            const int n = 720;
            var all = new double[n + 1];
            var fall = (Outer - Inner) / Sweep;
            for (var i = 1; i <= n; i++)
            {
                var r = Radius((i - 0.5) / n * Sweep);
                all[i] = all[i - 1] + Math.Sqrt(r * r + fall * fall) * Sweep / n * ArenaForms.Grow;
            }
            return all;
        }

        public static double Length => Lengths[^1];

        // how far up the stair a design square is and how far off its middle line, null off it
        public static (double S, double Off)? On(double x, double y)
        {
            var (r, a) = (Math.Sqrt(x * x + y * y), Math.Atan2(y, x) - Start);
            a = (a % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI);
            (double S, double Off)? best = null;
            for (; a <= Sweep; a += 2 * Math.PI)
            {
                var off = r - Radius(a);
                if (Math.Abs(off) <= Half && (best == null || Math.Abs(off) < Math.Abs(best.Value.Off)))
                    best = (Lengths[(int)Math.Round(a / Sweep * (Lengths.Length - 1))], off);
            }
            return best;
        }

        public static bool Gone(double s, double off)
        {
            var k = (int)Math.Floor((s - GapFrom) / GapEvery);
            return s >= GapFrom && s < Length - 12 && s - GapFrom - k * GapEvery < GapLong && (k % 2 == 0 ? off > 0.1 : off < -0.1);
        }

        // where its middle line is `s` squares up (offsets on the floor), `off` design squares to its
        // outer side, and which way it goes there
        public static (double X, double Y, double Way) At(double s, double off = 0)
        {
            var i = Array.BinarySearch(Lengths, Math.Clamp(s, 0, Length));
            if (i < 0)
                i = Math.Min(~i, Lengths.Length - 1);
            var turn = (double)i / (Lengths.Length - 1) * Sweep;
            var (r, a) = ((Radius(turn) + off) * ArenaForms.Grow, turn + Start);
            return (r * Math.Cos(a), r * Math.Sin(a), a + Math.PI / 2);
        }

        // the lights on it: before each gap, on the side about to go
        public static IEnumerable<(double S, double Off)> Lights()
        {
            for (var k = 0; GapFrom + k * GapEvery < Length - 14; k++)
                yield return (GapFrom + k * GapEvery - 6, k % 2 == 0 ? 1.4 : -1.4);
        }
    }

    // What the fight on in a world keeps: whose craft was last, what's painted on the floor, whether
    // the stair has been climbed. The Heart opens it (SummitFloor)
    internal sealed class Summit
    {
        public const string Champion = "Caedryn, the First Climber", Emblem = "Craft Emblem", Ghost = "Memory of the Tower",
            Turret = "Iron Memory", Lamp = "Dawn Light";

        // ShowEffect Relic, look 136 (client-rs/app/src/particles/summit.rs): the kinds, in ObjectType
        public const int Look = 136;
        public const int Called = 0, Lane = 1, Dash = 2, Vanish = 3, Slash = 4, Stumble = 5, Loosed = 6, Spell = 7, Prayer = 8,
            Haven = 9, Verse = 10, Risen = 11, Taken = 12, Steps = 13, Noon = 14, Wave = 15;
        public const uint Dawn = 0xFFFFB04A, Gold = 0xFFFFE07A, Steel = 0xFF6CB4FF, Leaf = 0xFF5CE07C, Star = 0xFFB07CFF, Blood = 0xFFFF4A6C,
            Page = 0xFFFFD860, Echo = 0xFF7CC4FF, Red = 0xFFFF5A3C;
        public static readonly uint[] Colors = { Steel, Leaf, Star, Blood, Page };

        private static readonly ConditionalWeakTable<World, Summit> Open_ = new();

        public static Summit Of(World world) => world != null && Open_.TryGetValue(world, out var s) ? s : null;
        public static void Open(World world, Summit s) => Open_.AddOrUpdate(world, s);
        public static void Close(World world) => Open_.Remove(world);

        public Summit(Position middle) => Middle = middle;

        public readonly Position Middle;
        public int Now;
        public Craft? Last;
        public bool Told;      // the first time he's been thrown off balance
        public int BusyUntil;  // a relic at work: his crafts wait
        public bool Climbed;   // the last stair is behind them

        // ground painted for a while: which squares (offsets from the middle), as what, from when until when
        public sealed record Paint(Func<int, int, int, bool> On, string Tile, int From, int Until);
        public readonly List<Paint> Paints = new();

        public void Round(Position at, double radius, string tile, int inMs, int forMs)
        {
            var (x, y) = (at.X - Middle.X, at.Y - Middle.Y);
            Paints.Add(new Paint((dx, dy, _) => (dx - x) * (dx - x) + (dy - y) * (dy - y) <= radius * radius, tile, Now + inMs, Now + inMs + forMs));
        }

        public Position At(double x, double y) => new((float)(Middle.X + x), (float)(Middle.Y + y));

        public static void Fx(World world, int kind, Position at, float radius, int target, int ms = 0, uint color = Dawn, int told = 0) =>
            world?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = target, Pos1 = at, Pos2 = new Position(radius, Look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)kind, SourceId = told,
            }, ref at);

        // a lane on the floor, filling as it's about to be struck: its angle in thousandths of a radian
        // and its half width in tenths, told together
        public static void Marks(Entity host, Position from, double angle, double length, double half, int ms, uint color)
        {
            var a = (int)(((angle % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI) * 1000);
            Fx(host.World, Lane, from, (float)length, host.Id, ms, color, a + 10000 * (int)Math.Round(half * 10));
        }

        public static double Angle(Entity from, Entity to) => Math.Atan2(to.Y - from.Y, to.X - from.X);

        // how far it can be walked from `from` along `angle`, `most` at most
        public static double Reach(Entity host, Position from, double angle, double most)
        {
            var d = 0.0;
            while (d < most && Strike.Walkable(host, from.X + Math.Cos(angle) * (d + 0.5), from.Y + Math.Sin(angle) * (d + 0.5)))
                d += 0.5;
            return d;
        }

        public static Entity Put(World world, string id, Position at, int look = 0)
        {
            var e = Entity.Resolve(world.GameServer, id);
            e.Move(at.X, at.Y);
            world.EnterWorld(e);
            if (look > 0)
                e.AltTextureIndex = look;
            return e;
        }

        public static void Gone(Entity e)
        {
            if (e?.World != null && !e.Dead)
                e.World.LeaveWorld(e);
        }

        public static void Say(Entity host, string line) =>
            host.World?.Broadcast(new Text
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.IdName), ObjectId = host.Id, NumStars = -1, BubbleTime = 0,
                Recipient = "", Txt = line,
            });
    }

    // On the Summit Heart, all through the fight: the Summit itself, and what's painted on its stone
    internal class SummitFloor : CrucibleFloor
    {
        public SummitFloor() : base(100) { }

        protected internal override void Begin(Entity host, Run r)
        {
            var middle = new Position((int)host.SpawnPoint.Value.X + 0.5f, (int)host.SpawnPoint.Value.Y + 0.5f);
            Summit.Open(host.World, new Summit(middle));
            // (Mirabel's table, as the tower remembers it)
            House.Open(host.World, new House(middle));
        }

        protected internal override void Shape(Entity host, Run r)
        {
            if (Summit.Of(host.World) is not { } s)
                return;
            s.Now = r.Elapsed;
            var floor = ArenaForm.Of(host.World)?.Squares;
            if (floor == null)
                return;
            if (House.Of(host.World) is { } h)
            {
                h.Now = r.Elapsed;
                if (h.Price(Card.HighTide))
                    foreach (var (x, y) in floor)
                        if (WagerRules.On(x, y) < 0)
                            r.Want[(x, y)] = Tile(host, "Sliding Felt");
            }
            s.Paints.RemoveAll(p => s.Now >= p.Until);
            foreach (var p in s.Paints.Where(p => s.Now >= p.From).ToList())
            {
                var tile = Tile(host, p.Tile);
                foreach (var (x, y) in floor)
                    if (p.On(x, y, s.Now - p.From))
                        r.Want[(x, y)] = tile;
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            base.OnStateExit(host, time, ref state);
            foreach (var e in host.World.Enemies.Values.Concat(host.World.StaticObjects.Values.OfType<Entity>())
                         .Where(e => e.ObjectDesc.IdName is House.Dealt or House.Knave or Summit.Emblem or Summit.Ghost or Summit.Turret or Summit.Lamp).ToList())
                host.World.LeaveWorld(e);
            (host.World as CrucibleWorld)?.Cards(CrucibleMessage.Hand, 0, 0, 0);
            House.Close(host.World);
            Summit.Close(host.World);
        }
    }

    // On Caedryn: how he fights when nothing else is happening, and his crafts. Between them he
    // dashes from spot to spot, a volley from each. Every `everyMs` (none for 0) he calls a craft:
    // its emblem over his head, a line about whoever practises it, then the craft itself, every blow
    // of it marked. `level` makes each longer, `chain` calls that many in a row. If they've hit
    // nobody (fewer than half of a group) by the end he is off balance: a share of him, and his guard
    // down for StumbleMs.
    internal class FirstClimber : Behavior
    {
        public const int StumbleMs = 2600, CallMs = 1000;
        public const double Share = 0.012;

        private readonly int _everyMs, _firstMs, _level, _chain;
        private readonly double _pace, _reach;

        public FirstClimber(int everyMs, int firstMs, int level = 0, int chain = 1, double pace = 1, double reach = 9)
        {
            _everyMs = everyMs;
            _firstMs = firstMs;
            _level = level;
            _chain = chain;
            _pace = pace;
            _reach = reach;
        }

        private sealed class Mind
        {
            public bool Over;                 // the state is behind him: what was still to come doesn't
            public bool Busy;
            public int Craft, Dash = 900, Lance = 5200, Volley;
            public int Left;                  // of the chain
            public readonly HashSet<int> Hit = new();
            public bool Broke;                // his prayer
            public Entity Emblem;
            public int Turn;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Mind { Craft = _firstMs };

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Mind m)
            {
                m.Over = true;
                Summit.Gone(m.Emblem);
            }
            state = null;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Mind m || host is not Enemy he || Summit.Of(host.World) is not { } s)
                return;
            if (m.Emblem?.World != null)
                m.Emblem.Move(he.X, he.Y);
            var dt = time.ElapsedMsDelta;
            var climbers = Gallery.Climbers(host.World);
            if (climbers.Count == 0 || m.Busy)
                return;
            if (_everyMs > 0 && (m.Craft -= dt) <= 0 && s.Now >= s.BusyUntil)
            {
                m.Busy = true;
                m.Hit.Clear();
                m.Left = _chain;
                Call(he, s, m);
                return;
            }
            if ((m.Lance -= dt) <= 0)
            {
                m.Lance = (int)(8600 * _pace);
                Lance(he, m, climbers[Random.Next(climbers.Count)]);
                m.Dash = Math.Max(m.Dash, 1300);
                return;
            }
            if ((m.Dash -= dt) > 0)
                return;
            m.Dash = (int)(2300 * _pace);
            Dash(he, s, m, climbers[Random.Next(climbers.Count)]);
        }

        private static bool Still(Enemy he, World w, Mind m) => !m.Over && !he.Dead && he.World == w;

        private static void After(Enemy he, Mind m, int ms, Action<TickTime> then) =>
            he.World.StartNewTimer(ms, (w, t) =>
            {
                if (Still(he, w, m))
                    then(t);
            });

        // ---- between his crafts ----

        private void Dash(Enemy he, Summit s, Mind m, Player at)
        {
            for (var i = 0; i < 24; i++)
            {
                var a = Random.NextDouble() * 2 * Math.PI;
                var d = _reach * Math.Sqrt(Random.NextDouble());
                var to = s.At(Math.Cos(a) * d, Math.Sin(a) * d);
                var far = at.DistTo(to.X, to.Y);
                if (far < 4.5 || far > 10 || he.DistTo(to.X, to.Y) < 3 || !Strike.Walkable(he, to.X, to.Y))
                    continue;
                Summit.Fx(he.World, Summit.Dash, to, 1, he.Id, 280, Summit.Dawn);
                Strike.Glide(he, to, 280, () => { });
                After(he, m, 430, _ => Volley(he, m, at));
                return;
            }
            Volley(he, m, at);
        }

        private void Volley(Enemy he, Mind m, Player at)
        {
            if (m.Busy)
                return;
            var a = Summit.Angle(he, at);
            switch (m.Volley++ % 4)
            {
                case 0: // a fan of cuts, and a second between them
                    Strike.Fire(he, 0, a, 5, Math.PI / 13);
                    After(he, m, 380, _ => Strike.Fire(he, 0, a, 4, Math.PI / 13));
                    break;
                case 1: // three pairs of arrows, straight
                    for (var i = 0; i < 3; i++)
                        After(he, m, 60 + i * 170, _ => Strike.Fire(he, 1, Summit.Angle(he, at), 2, 0.16));
                    break;
                case 2: // the sunrise
                    Strike.Fire(he, 5, Random.NextDouble() * 6, 18, Math.PI / 9);
                    break;
                default: // what he remembers, three ways
                    for (var k = -1; k <= 1; k++)
                        Strike.Fire(he, 6, a + k * 0.7, 3, 0.13);
                    break;
            }
        }

        // the sun lance: its line shows, then it's thrown
        private void Lance(Enemy he, Mind m, Player at)
        {
            var a = Summit.Angle(he, at);
            Summit.Marks(he, new Position(he.X, he.Y), a, 18, 0.45, 900, Summit.Gold);
            After(he, m, 900, _ =>
            {
                Strike.Fire(he, 4, a, 1, 0);
                Strike.Fire(he, 5, a, 6, 0.32);
                Crucible.ShakeNear(he.World, new Position(he.X, he.Y), 14);
            });
        }

        // ---- his crafts ----

        private static readonly string[][] Lines =
        {
            new[] { "A {class}! Then you'll know THIS one.", "Shield up, {class}. Mine's coming through." },
            new[] { "I was an archer too, {class}. For about four floors.", "Mind the gaps, {class}. I taught that shot." },
            new[] { "{class}, is it? Watch your feet.", "Stars, {class}. You never look down in time." },
            new[] { "Behind you, {class}.", "Now you see me, {class}..." },
            new[] { "A moment's prayer, {class}. Interrupt me if you can.", "Faith got me up here, {class}. Shake it." },
        };

        private void Call(Enemy he, Summit s, Mind m)
        {
            var climbers = Gallery.Climbers(he.World);
            if (climbers.Count == 0)
            {
                Rest(m);
                return;
            }
            Craft Theirs(Player p) => SummitRules.Of(p.SlotTypes.Length > 1 ? p.SlotTypes[1] : 0);
            var craft = SummitRules.Next(climbers.Select(Theirs).ToList(), s.Last, Random);
            s.Last = craft;
            m.Left--;
            Summit.Gone(m.Emblem);
            m.Emblem = Summit.Put(he.World, Summit.Emblem, new Position(he.X, he.Y), (int)craft);
            Summit.Fx(he.World, Summit.Called, new Position(he.X, he.Y), 2.6f, he.Id, CallMs, Summit.Colors[(int)craft], (int)craft);
            var whose = climbers.Where(p => Theirs(p) == craft).ToList();
            if (whose.Count > 0 && _chain == 1)
            {
                var line = Lines[(int)craft][Random.Next(2)];
                Summit.Say(he, line.Replace("{class}", whose[Random.Next(whose.Count)].ObjectDesc.IdName));
            }
            After(he, m, _chain > 1 ? 700 : CallMs, _ =>
            {
                switch (craft)
                {
                    case Craft.Blade: Charge(he, s, m, 1 + Math.Min(_level, 2)); break;
                    case Craft.Bow: Quiver(he, s, m, 0, 2 + _level); break;
                    case Craft.Arcane: Spellburst(he, s, m, 0, 3 + _level); break;
                    case Craft.Shadow: FromBehind(he, s, m, 1 + Math.Min(_level, 2)); break;
                    default: Pray(he, s, m); break;
                }
            });
        }

        // a craft finished: the next of the chain, or what came of it
        private void Done(Enemy he, Summit s, Mind m, TickTime time)
        {
            Summit.Gone(m.Emblem);
            m.Emblem = null;
            if (m.Left > 0)
            {
                Call(he, s, m);
                return;
            }
            if (!SummitRules.Beaten(m.Hit.Count, Gallery.Climbers(he.World).Count))
            {
                Rest(m);
                return;
            }
            Gallery.Hurt(he, Share * (_chain > 1 ? 2 : 1), StumbleMs, Summit.Stumble, ref time, Summit.Look);
            if (!s.Told)
            {
                s.Told = true;
                (he.World as CrucibleWorld)?.Cue(he, 94);
                Summit.Say(he, "Ha! ...Not bad. Nobody's dodged that one in a very long time.");
            }
            After(he, m, StumbleMs, _ => Rest(m));
        }

        private void Rest(Mind m) => (m.Busy, m.Craft, m.Dash, m.Broke) = (false, _everyMs, 500, false);

        private static int Scaled(Enemy he, int damage) => (int)(damage * he.DamageScale);

        // everyone on the lane struck
        private static void Cut(Enemy he, Mind m, Position from, double angle, double length, double half, int damage)
        {
            foreach (var p in Gallery.Climbers(he.World))
                if (SummitRules.OnLane(p.X, p.Y, from.X, from.Y, angle, length, half))
                {
                    m.Hit.Add(p.Id);
                    p.Damage(Scaled(he, damage), he);
                }
        }

        // Blade: his shield down and straight at somebody, a slam where he stops
        private void Charge(Enemy he, Summit s, Mind m, int left)
        {
            const double half = 1.35;
            const int warn = 1250, run = 240;
            var climbers = Gallery.Climbers(he.World);
            if (climbers.Count == 0)
            {
                Rest(m);
                return;
            }
            var at = climbers[m.Turn++ % climbers.Count];
            var from = new Position(he.X, he.Y);
            var a = Summit.Angle(he, at);
            var length = Math.Max(2, Summit.Reach(he, from, a, Math.Min(17, he.DistTo(at) + 6)));
            Summit.Marks(he, from, a, length, half, warn, Summit.Steel);
            After(he, m, warn, _ =>
            {
                var to = new Position(from.X + (float)(Math.Cos(a) * length), from.Y + (float)(Math.Sin(a) * length));
                Summit.Fx(he.World, Summit.Dash, to, 2, he.Id, run, Summit.Steel);
                Cut(he, m, from, a, length, half, 330);
                Strike.Glide(he, to, run, () => { });
                After(he, m, run + 40, t =>
                {
                    Summit.Fx(he.World, Summit.Wave, to, 3, he.Id, 0, Summit.Steel);
                    Crucible.ShakeNear(he.World, to, 20);
                    Strike.Fire(he, 5, a, 12, Math.PI / 6);
                    if (left > 1)
                        After(he, m, 250, _ => Charge(he, s, m, left - 1));
                    else
                        After(he, m, 300, t2 => Done(he, s, m, t2));
                });
            });
        }

        // Bow: lanes at everyone and to either side of them, and an arrow storm down each; then again
        // through the gaps between them
        private void Quiver(Enemy he, Summit s, Mind m, int volley, int volleys)
        {
            const double half = 0.75, length = 20;
            var climbers = Gallery.Climbers(he.World);
            var warn = volley == 0 ? 1250 : 1000;
            var from = new Position(he.X, he.Y);
            var spread = climbers.Count == 1 ? 0.33 : 0.36;
            var lanes = new List<double>();
            foreach (var p in climbers)
            {
                var a = Summit.Angle(he, p);
                var ways = climbers.Count == 1 ? new[] { -2, -1, 0, 1, 2 } : new[] { -1, 0, 1 };
                foreach (var k in ways)
                {
                    var b = a + (k + (volley % 2 == 0 ? 0 : 0.5)) * spread;
                    if (lanes.All(q => Math.Abs(Math.IEEERemainder(q - b, 2 * Math.PI)) > 0.16))
                        lanes.Add(b);
                }
            }
            foreach (var b in lanes)
                Summit.Marks(he, from, b, length, half, warn, Summit.Leaf);
            After(he, m, warn, _ =>
            {
                var struck = m.Hit.Count;
                foreach (var b in lanes)
                {
                    Summit.Fx(he.World, Summit.Loosed, from, (float)length, he.Id, 260, Summit.Leaf, (int)((b % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI) * 1000));
                    Cut(he, m, from, b, length, half, 250);
                }
                if (volley + 1 < volleys)
                    After(he, m, 150, _ => Quiver(he, s, m, volley + 1, volleys));
                else
                    After(he, m, 400, t => Done(he, s, m, t));
            });
        }

        // Arcane: a circle under everyone, over and over, each bursting into a ring of stars
        private void Spellburst(Enemy he, Summit s, Mind m, int round, int rounds)
        {
            const double radius = 2.3;
            const int warn = 1250;
            foreach (var p in Gallery.Climbers(he.World))
            {
                var at = new Position(p.X, p.Y);
                Strike.Mark(he, at, radius, warn, Summit.Star);
                After(he, m, warn, _ =>
                {
                    Summit.Fx(he.World, Summit.Spell, at, (float)radius, he.Id, 0, Summit.Star);
                    foreach (var q in Gallery.Climbers(he.World).Where(q => q.DistTo(at.X, at.Y) <= radius))
                    {
                        m.Hit.Add(q.Id);
                        q.Damage(Scaled(he, 290), he);
                    }
                    Strike.FireFrom(he, at.X, at.Y, 2, round * 0.4, 7 + _level, 2 * Math.PI / (7 + _level));
                });
            }
            if (round + 1 < rounds)
                After(he, m, 850, _ => Spellburst(he, s, m, round + 1, rounds));
            else
                After(he, m, warn + 450, t => Done(he, s, m, t));
        }

        // Shadow: gone in smoke, and out of it behind somebody, both knives across where they stood
        private void FromBehind(Enemy he, Summit s, Mind m, int left)
        {
            const double half = 1.0, length = 9;
            const int gone = 900, warn = 1350;
            var climbers = Gallery.Climbers(he.World);
            if (climbers.Count == 0)
            {
                Rest(m);
                return;
            }
            var at = climbers[m.Turn++ % climbers.Count];
            var a = Summit.Angle(he, at);
            var spot = new Position(at.X, at.Y);
            var to = new Position(spot.X + (float)Math.Cos(a) * 2.4f, spot.Y + (float)Math.Sin(a) * 2.4f);
            if (!Strike.Walkable(he, to.X, to.Y))
                to = new Position(spot.X - (float)Math.Cos(a) * 2.4f, spot.Y - (float)Math.Sin(a) * 2.4f);
            if (!Strike.Walkable(he, to.X, to.Y))
                to = new Position(he.X, he.Y);
            Summit.Fx(he.World, Summit.Vanish, new Position(he.X, he.Y), 1.6f, he.Id, gone + 60, Summit.Blood);
            foreach (var side in new[] { -1, 1 })
            {
                var b = a + side * Math.PI / 4;
                Summit.Marks(he, new Position(spot.X - (float)(Math.Cos(b) * length / 2), spot.Y - (float)(Math.Sin(b) * length / 2)), b, length, half, warn, Summit.Blood);
            }
            Strike.Arrival(he, to, gone, Summit.Blood);
            After(he, m, gone - 60, _ => Strike.Glide(he, to, 50, () => { }));
            After(he, m, warn, _ =>
            {
                foreach (var side in new[] { -1, 1 })
                {
                    var b = a + side * Math.PI / 4;
                    var from = new Position(spot.X - (float)(Math.Cos(b) * length / 2), spot.Y - (float)(Math.Sin(b) * length / 2));
                    Summit.Fx(he.World, Summit.Slash, from, (float)length, he.Id, 220, Summit.Blood, (int)((b % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI) * 1000));
                    foreach (var p in Gallery.Climbers(he.World))
                        if (SummitRules.OnLane(p.X, p.Y, from.X, from.Y, b, length, half) && (side < 0 || !SummitRules.OnLane(p.X, p.Y, spot.X, spot.Y, a - Math.PI / 4, length / 2, half)))
                        {
                            m.Hit.Add(p.Id);
                            p.Damage(Scaled(he, 300), he);
                        }
                }
                Strike.Fire(he, 3, a + Math.PI, 7, 0.26);
                if (left > 1)
                    After(he, m, 350, _ => FromBehind(he, s, m, left - 1));
                else
                    After(he, m, 450, t => Done(he, s, m, t));
            });
        }

        // Faith: he kneels and mends himself. Enough hits and he loses his place; else it's the light for
        // whoever is beside him, and he has back what he prayed for
        private void Pray(Enemy he, Summit s, Mind m)
        {
            const double radius = 5;
            const double mends = 0.025;
            var ms = _chain > 1 ? 3400 : 4400;
            var climbers = Gallery.Climbers(he.World).Count;
            var need = (int)((9 + 2 * _level) * ms / 4400.0) * Math.Max(1, climbers);
            var hits = he.HitsTaken;
            Summit.Fx(he.World, Summit.Prayer, new Position(he.X, he.Y), (float)radius, he.Id, ms, Summit.Page);
            Strike.Mark(he, new Position(he.X, he.Y), radius, ms, Summit.Page);
            void Kneel(int past)
            {
                if (he.HitsTaken - hits >= need)
                {
                    Summit.Fx(he.World, Summit.Prayer, new Position(he.X, he.Y), 0, he.Id, 0, Summit.Page);
                    After(he, m, 30, t => Done(he, s, m, t));
                    return;
                }
                if (past >= ms)
                {
                    he.Health = Math.Min(he.MaxHealth, he.Health + (int)(he.MaxHealth * mends));
                    Summit.Fx(he.World, Summit.Verse, new Position(he.X, he.Y), (float)radius, he.Id, 0, Summit.Page);
                    // (whoever wasn't in it is no better off: he had his prayer)
                    foreach (var p in Gallery.Climbers(he.World))
                    {
                        m.Hit.Add(p.Id);
                        if (p.DistTo(he) <= radius)
                            p.Damage(Scaled(he, 270), he);
                    }
                    After(he, m, 300, t => Done(he, s, m, t));
                    return;
                }
                if (past % 800 == 0)
                    Strike.Fire(he, 5, past * 0.00041, 12, Math.PI / 6);
                After(he, m, 200, _ => Kneel(past + 200));
            }
            Kneel(0);
        }
    }

    // On Caedryn, Five Relics: every `everyMs` a champion of the lower floors stands at the edge of
    // the summit, and what they left behind them is turned on the climbers, each of the five before any
    // comes again. The Iron Warden's turret can be broken: that hurts him, as it was his to keep.
    internal class FiveRelics : Behavior
    {
        public const double TurretShare = 0.015;
        private const int TurretMs = 15000;
        private readonly int _everyMs, _firstMs;

        public FiveRelics(int everyMs, int firstMs) => (_everyMs, _firstMs) = (everyMs, firstMs);

        private sealed class Shelf
        {
            public int Cool, TurretLeft;
            public readonly List<int> Next = new();
            public Entity Ghost, Turret;
            public bool Over;
        }

        private static readonly string[] Lines =
        {
            "Ferrogrim built that turret to keep ME out.",
            "Nerissa gave me her pearl. I gave her my word. She kept hers.",
            "Pyrrhax never aimed. He never had to.",
            "Chronarch still owes me an afternoon.",
            "Vaelith sang for me once. Find the light, or hear all of it.",
        };

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Shelf { Cool = _firstMs };

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Shelf q)
            {
                q.Over = true;
                Summit.Gone(q.Ghost);
                Summit.Gone(q.Turret);
            }
            state = null;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Shelf q || host is not Enemy he || Summit.Of(host.World) is not { } s)
                return;
            if (q.Turret != null)
            {
                if (q.Turret.Dead)
                {
                    q.Turret = null;
                    Gallery.Hurt(he, TurretShare, 3500, Summit.Stumble, ref time, Summit.Look);
                }
                else if ((q.TurretLeft -= time.ElapsedMsDelta) <= 0)
                {
                    Summit.Fx(he.World, Summit.Risen, new Position(q.Turret.X, q.Turret.Y), 2, 0, 0, Summit.Echo);
                    Summit.Gone(q.Turret);
                    q.Turret = null;
                }
            }
            if ((q.Cool -= time.ElapsedMsDelta) > 0)
                return;
            q.Cool = _everyMs;
            if (q.Next.Count == 0)
                q.Next.AddRange(Enumerable.Range(0, 5).OrderBy(_ => Random.Next()));
            var k = q.Next[0];
            q.Next.RemoveAt(0);
            Summit.Gone(q.Ghost);
            var a = Random.NextDouble() * 2 * Math.PI;
            var at = Edge(he, s, a, 13);
            q.Ghost = Summit.Put(he.World, Summit.Ghost, at, k);
            Summit.Fx(he.World, Summit.Risen, at, 3, q.Ghost.Id, 0, Summit.Echo);
            Summit.Say(he, Lines[k]);
            var ghost = q.Ghost;
            void After(int ms, Action<TickTime> then) => he.World.StartNewTimer(ms, (w, t) =>
            {
                if (!q.Over && !he.Dead && he.World == w)
                    then(t);
            });
            After(_everyMs - 700, _ =>
            {
                if (ghost.World != null)
                    Summit.Fx(he.World, Summit.Risen, at, 2.4f, 0, 0, Summit.Echo);
                Summit.Gone(ghost);
            });
            switch (k)
            {
                case 0:
                    Summit.Gone(q.Turret);
                    q.Turret = Summit.Put(he.World, Summit.Turret, Edge(he, s, a, 8));
                    q.Turret.SummonedBy(he);
                    q.TurretLeft = TurretMs;
                    if (q.Turret is Enemy turret)
                        turret.Health = turret.MaxHealth = (int)(turret.MaxHealth * (0.6 + 0.4 * Math.Max(1, Gallery.Climbers(he.World).Count)));
                    break;
                case 1: // three waves out of the pearl, the way through each a step on from the last
                    s.BusyUntil = s.Now + 4200;
                    var gap = Math.Atan2(s.Middle.Y - at.Y, s.Middle.X - at.X) + (Random.NextDouble() - 0.5);
                    for (var i = 0; i < 4; i++)
                    {
                        After(900 + i * 950, _ =>
                        {
                            Summit.Fx(he.World, Summit.Wave, at, 3, 0, 0, Summit.Echo);
                            Strike.FireFrom(he, at.X, at.Y, 6, gap + Math.PI, 31, 2 * Math.PI / 36);
                            gap += (Random.Next(2) * 2 - 1) * 0.45;
                        });
                    }
                    break;
                case 2: // shells on everyone, and the melt they leave
                    s.BusyUntil = s.Now + 5200;
                    for (var i = 0; i < 4; i++)
                        After(500 + i * 1000, _ =>
                        {
                            foreach (var p in Gallery.Climbers(he.World))
                            {
                                var on = new Position(p.X, p.Y);
                                Strike.Mark(he, on, 2.2, 1500, Summit.Red);
                                Strike.Throw(ghost, on, Summit.Red);
                                After(1500, _ =>
                                {
                                    Strike.Land(he.World, he, on, 2.2, 270, Summit.Red);
                                    s.Round(on, 1.9, "Forge Lava", 0, 3600);
                                });
                            }
                        });
                    break;
                case 3: // the two hands of his clock: where they start shows first
                    s.BusyUntil = s.Now + 3000;
                    var from = Random.NextDouble() * Math.PI;
                    var way = Random.Next(2) * 2 - 1;
                    const int still = 1400, sweep = 6800;
                    bool Hand(int dx, int dy, double turn)
                    {
                        var r = Math.Sqrt(dx * dx + dy * dy);
                        var off = Math.IEEERemainder(Math.Atan2(dy, dx) - turn, Math.PI);
                        return r > 2.2 && Math.Abs(off) * r <= 0.9;
                    }
                    s.Paints.Add(new Summit.Paint((x, y, _) => Hand(x, y, from), "Crucible Warning", s.Now, s.Now + still));
                    s.Paints.Add(new Summit.Paint((x, y, ms) => Hand(x, y, from + way * ms / 1000.0 * 0.46), "Hour Hand", s.Now + still, s.Now + still + sweep));
                    break;
                default: // her aria: a light to stand in, and all of it for whoever doesn't
                    s.BusyUntil = s.Now + 4600;
                    var havens = new List<Position>();
                    var many = Gallery.Climbers(he.World).Count > 1 ? 2 : 1;
                    for (var tries = 0; tries < 40 && havens.Count < many; tries++)
                    {
                        var (b, d) = (Random.NextDouble() * 2 * Math.PI, 3 + Random.NextDouble() * 8);
                        var h = s.At(Math.Cos(b) * d, Math.Sin(b) * d);
                        if (Strike.Walkable(he, h.X, h.Y) && havens.All(o => Math.Abs(o.X - h.X) + Math.Abs(o.Y - h.Y) > 9))
                            havens.Add(h);
                    }
                    foreach (var h in havens)
                        Summit.Fx(he.World, Summit.Haven, h, 2.7f, 0, 3800, Summit.Gold);
                    After(3800, _ =>
                    {
                        Summit.Fx(he.World, Summit.Noon, s.Middle, 20, 0, 0, Summit.Gold);
                        Crucible.Shake(he.World);
                        foreach (var p in Gallery.Climbers(he.World).Where(p => havens.All(h => p.DistTo(h.X, h.Y) > 2.9)))
                            p.Damage((int)(340 * he.DamageScale), he);
                    });
                    break;
            }
        }

        internal static Position Edge(Enemy he, Summit s, double angle, double most)
        {
            var d = Math.Max(3, Summit.Reach(he, s.At(Math.Cos(angle) * 2, Math.Sin(angle) * 2), angle, most - 2) + 1);
            return s.At(Math.Cos(angle) * d, Math.Sin(angle) * d);
        }
    }

    // On Caedryn, The Tower Remembers: the ghost of floor `k`'s champion (6 to 9) at the edge of the
    // summit for as long as the state
    internal class Remembers : Behavior
    {
        private readonly int _floor;
        private readonly string _line;
        public Remembers(int floor, string line) => (_floor, _line) = (floor, line);

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = null;
            if (host is not Enemy he || Summit.Of(host.World) is not { } s)
                return;
            var at = FiveRelics.Edge(he, s, -Math.PI / 2 + (Random.NextDouble() - 0.5) * 2.4, 16);
            var e = Summit.Put(host.World, Summit.Ghost, at, _floor - 1);
            Summit.Fx(host.World, Summit.Risen, at, 4, e.Id, 0, Summit.Echo);
            Summit.Say(host, _line);
            state = e;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Entity { World: not null } e)
            {
                Summit.Fx(e.World, Summit.Risen, new Position(e.X, e.Y), 3, 0, 0, Summit.Echo);
                Summit.Gone(e);
            }
            state = null;
        }
    }

    // Nocthul's ink as the tower remembers it: every `everyMs`, pools of it gathering. Stand in one a
    // moment and it's light again; left for FuseMs it bursts, and what's left of it lies there.
    // A round wiped clean costs Caedryn a share.
    internal class InkRemembered : Behavior
    {
        public const int FuseMs = 3600, WipeMs = 450;
        public const double Radius = 2, Clean = 0.012;
        private readonly int _everyMs;
        public InkRemembered(int everyMs) => _everyMs = everyMs;

        private sealed class Pool
        {
            public Position At;
            public int Wiped;
            public Summit.Paint Paint;
        }

        private sealed class Page
        {
            public int Cool = 1300, Left, Bad;
            public readonly List<Pool> Pools = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Page();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Page g || host is not Enemy he || Summit.Of(host.World) is not { } s)
                return;
            var dt = time.ElapsedMsDelta;
            var climbers = Gallery.Climbers(host.World);
            if (g.Pools.Count > 0)
            {
                g.Left -= dt;
                foreach (var p in g.Pools.ToList())
                {
                    p.Wiped = climbers.Any(q => q.DistTo(p.At.X, p.At.Y) <= Radius + 0.2) ? p.Wiped + dt : p.Wiped;
                    if (p.Wiped >= WipeMs)
                    {
                        g.Pools.Remove(p);
                        s.Paints.Remove(p.Paint);
                        s.Round(p.At, Radius, "Gallery Light", 0, 900);
                        Summit.Fx(host.World, Summit.Taken, p.At, (float)Radius, 0, 0, Summit.Gold);
                    }
                    else if (g.Left <= 0)
                    {
                        g.Pools.Remove(p);
                        g.Bad++;
                        s.Paints.Remove(p.Paint);
                        s.Round(p.At, Radius + 0.6, "Living Ink", 0, 6000);
                        Strike.Land(host.World, he, p.At, Radius + 1, 260, Summit.Star);
                        Strike.FireFrom(he, p.At.X, p.At.Y, 6, Random.NextDouble() * 6, 10, Math.PI / 5);
                    }
                }
                if (g.Pools.Count == 0 && g.Bad == 0)
                    Gallery.Hurt(he, Clean, 2500, Summit.Stumble, ref time, Summit.Look);
            }
            if ((g.Cool -= dt) > 0 || climbers.Count == 0)
                return;
            g.Cool = _everyMs;
            (g.Left, g.Bad) = (FuseMs, 0);
            g.Pools.Clear();
            for (var tries = 0; tries < 60 && g.Pools.Count < 2 + climbers.Count / 2; tries++)
            {
                var near = climbers[Random.Next(climbers.Count)];
                var (a, d) = (Random.NextDouble() * 2 * Math.PI, 3 + Random.NextDouble() * 5);
                var at = new Position(near.X + (float)(Math.Cos(a) * d), near.Y + (float)(Math.Sin(a) * d));
                if (!Strike.Walkable(host, at.X, at.Y) || Math.Sqrt((at.X - s.Middle.X) * (at.X - s.Middle.X) + (at.Y - s.Middle.Y) * (at.Y - s.Middle.Y)) > 15
                    || g.Pools.Any(p => p.At.X - at.X is var x && p.At.Y - at.Y is var y && x * x + y * y < 36))
                    continue;
                var (px, py) = (at.X - s.Middle.X, at.Y - s.Middle.Y);
                var paint = new Summit.Paint((dx, dy, _) => (dx - px) * (dx - px) + (dy - py) * (dy - py) <= Radius * Radius, "Ink Omen", s.Now, s.Now + FuseMs + 200);
                s.Paints.Add(paint);
                g.Pools.Add(new Pool { At = at, Paint = paint });
                Strike.Mark(host, at, Radius, FuseMs, Summit.Star);
            }
        }
    }

    // Ouroveth's jaws as the tower remembers them: every `everyMs` a slice of the summit shows his
    // teeth, and is gone; the oldest of them grows back
    internal class BiteRemembered : Behavior
    {
        private const int WarnMs = 1500, GoneMs = 7000, Slices = 9;
        private readonly int _everyMs;
        public BiteRemembered(int everyMs) => _everyMs = everyMs;

        private sealed class Teeth
        {
            public int Cool = 900;
            public bool Over;
            public readonly Dictionary<int, (int X, int Y)[]> Out = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Teeth();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Teeth q || host is not Enemy he || Summit.Of(host.World) is not { } s || (q.Cool -= time.ElapsedMsDelta) > 0)
                return;
            q.Cool = _everyMs;
            var floor = ArenaForm.Of(host.World);
            var climbers = Gallery.Climbers(host.World);
            if (floor is not { Formed: true } || climbers.Count == 0)
                return;
            static int Of(double x, double y) => (int)Math.Floor((Math.Atan2(y, x) / (2 * Math.PI) + 1) % 1 * Slices) % Slices;
            // under somebody, but never two side by side
            var at = climbers[Random.Next(climbers.Count)];
            var k = Of(at.X - s.Middle.X, at.Y - s.Middle.Y);
            bool Free(int j) => !q.Out.ContainsKey(j) && !q.Out.ContainsKey((j + 1) % Slices) && !q.Out.ContainsKey((j + Slices - 1) % Slices);
            if (!Free(k))
            {
                var open = Enumerable.Range(0, Slices).Where(Free).ToList();
                if (open.Count == 0)
                    return;
                k = open[Random.Next(open.Count)];
            }
            var squares = floor.Squares.Where(p => p.X * p.X + p.Y * p.Y > 30 && Of(p.X, p.Y) == k).ToArray();
            q.Out[k] = squares;
            var set = squares.ToHashSet();
            s.Paints.Add(new Summit.Paint((x, y, _) => set.Contains((x, y)), "Fang Mark", s.Now, s.Now + WarnMs));
            var world = host.World;
            world.StartNewTimer(WarnMs, (w, _) =>
            {
                if (q.Over || he.Dead || he.World != w)
                    return;
                floor.Cut(squares, 0);
                var mid = (k + 0.5) * 2 * Math.PI / Slices;
                var from = s.At(Math.Cos(mid) * 16, Math.Sin(mid) * 16);
                Summit.Fx(w, Summit.Wave, s.At(Math.Cos(mid) * 11, Math.Sin(mid) * 11), 6, 0, 0, Summit.Echo);
                Crucible.Shake(w);
                Strike.FireFrom(he, from.X, from.Y, 6, mid + Math.PI, 7, 0.2);
            });
            world.StartNewTimer(WarnMs + GoneMs, (w, _) =>
            {
                if (q.Over || he.World != w)
                    return;
                floor.Mend(squares, 200);
                q.Out.Remove(k);
            });
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Teeth q)
            {
                q.Over = true;
                if (ArenaForm.Of(host.World) is { } floor)
                    foreach (var squares in q.Out.Values)
                        floor.Mend(squares, 300);
            }
            state = null;
        }
    }

    // On Caedryn, The Last Ascent (the Summit Heart's "Stair", ArenaForms' "ascent"): the stair is only
    // there from a little behind the climbers to a little ahead. It moves on by itself, faster when
    // they're all well up it, and he keeps to the front of it, throwing back what he has. Each light
    // left on it that's reached costs him. Whoever it leaves behind falls, and is set on what's left.
    internal class LastAscent : Behavior
    {
        public const double Ahead = 30, Behind = 12, Pace = 5, LightShare = 0.008;
        private const int WaitMs = 4200, LightHeal = 100;

        private sealed class Stair
        {
            public bool Begun, Up;
            public double At = 7;
            public int Wait = WaitMs, Cuts = 1500, Marks = 2600, Lance = 5200, Side = 1;
            public List<(double S, (int, int)[] Squares)> Coming, Going;
            public readonly List<(Entity Lamp, double S)> Lamps = new();
            public Queue<(double S, double Off)> Lights = new(SummitRules.Lights());
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Stair();
            if (Summit.Of(host.World) is { } s)
                s.Climbed = false;
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Stair q)
                foreach (var (lamp, _) in q.Lamps)
                    Summit.Gone(lamp);
            state = null;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Stair q || host is not Enemy he || Summit.Of(host.World) is not { } s
                || ArenaForm.Of(host.World) is not { Form: "ascent" } floor)
                return;
            var dt = time.ElapsedMsDelta;
            if (!q.Begun)
            {
                q.Begun = true;
                q.Coming = floor.Squares.GroupBy(p => (int)Math.Floor(Along(p.X, p.Y)))
                    .OrderBy(g => g.Key).Select(g => ((double)g.Key, g.Select(p => (p.X, p.Y)).ToArray())).ToList();
                q.Going = q.Coming.ToList();
                // (all of it was on its way in with the form: only the first of it comes now)
                floor.Cut(floor.Squares.Select(p => (p.X, p.Y)), 1700);
                Mend(floor, q, 500);
            }
            var climbers = Gallery.Climbers(host.World);
            if ((q.Wait -= dt) <= 0 && !q.Up)
            {
                var last = climbers.Count == 0 ? 0 : climbers.Min(p => Along((p.X - s.Middle.X), (p.Y - s.Middle.Y)));
                q.At += Pace * (last > q.At + 9 ? 1.7 : 1) * dt / 1000.0;
                Mend(floor, q, 150);
                while (q.Going.Count > 0 && q.Going[0].S < q.At - Behind && q.Going[0].S < SummitRules.Length - 6)
                {
                    floor.Cut(q.Going[0].Squares, 1100);
                    q.Going.RemoveAt(0);
                }
            }
            // at the front of it, the length of a throw ahead
            var front = Math.Min(SummitRules.Length, q.At + Ahead - 9);
            var (x, y, way) = SummitRules.At(front);
            var to = front >= SummitRules.Length - 0.5 ? s.Middle : s.At(x, y);
            if (q.Wait > WaitMs - 1900)
                return;
            if (he.DistTo(to.X, to.Y) > 6)
            {
                Summit.Fx(host.World, Summit.Dash, to, 1.4f, he.Id, 300, Summit.Dawn);
                Strike.Glide(he, to, 300, () => { });
            }
            else
                he.Move(he.X + (to.X - he.X) * 0.5f, he.Y + (to.Y - he.Y) * 0.5f);
            Lamps(he, s, q, climbers, ref time);
            if (q.At >= SummitRules.Length + 3)
            {
                q.Up = s.Climbed = true;
                return;
            }
            if (climbers.Count == 0)
                return;
            var lead = climbers.OrderByDescending(p => Along(p.X - s.Middle.X, p.Y - s.Middle.Y)).First();
            if ((q.Cuts -= dt) <= 0)
            {
                q.Cuts = 1650;
                Strike.Fire(he, 0, Summit.Angle(he, climbers[Random.Next(climbers.Count)]), 3, 0.3);
            }
            if ((q.Marks -= dt) <= 0)
            {
                // half the stair ahead of whoever leads, one side then the other
                q.Marks = 2100;
                q.Side = -q.Side;
                var at = Along(lead.X - s.Middle.X, lead.Y - s.Middle.Y) + 8;
                foreach (var on in new[] { at, at + 4 }.Where(on => on < SummitRules.Length - 4 && on < q.At + Ahead - 2))
                {
                    var (mx, my, _) = SummitRules.At(on, q.Side * 1.15);
                    var spot = s.At(mx, my);
                    Strike.Mark(he, spot, 1.7, 1400, Summit.Red);
                    host.World.StartNewTimer(1400, (w, _) =>
                    {
                        if (!he.Dead && he.World == w)
                            Strike.Land(w, he, spot, 1.7, 280, Summit.Dawn);
                    });
                }
            }
            if ((q.Lance -= dt) <= 0)
            {
                q.Lance = 6400;
                var a = Summit.Angle(he, lead);
                Summit.Marks(he, new Position(he.X, he.Y), a, 16, 0.45, 900, Summit.Gold);
                host.World.StartNewTimer(900, (w, _) =>
                {
                    if (!he.Dead && he.World == w)
                        Strike.Fire(he, 4, a, 1, 0);
                });
            }
        }

        private static double Along(double dx, double dy) =>
            SummitRules.On(dx / ArenaForms.Grow, dy / ArenaForms.Grow)?.S ?? (dx * dx + dy * dy < 110 ? SummitRules.Length + 1 : 0);

        private static void Mend(FloorMorph floor, Stair q, int inMs)
        {
            while (q.Coming.Count > 0 && q.Coming[0].S <= q.At + Ahead)
            {
                floor.Mend(q.Coming[0].Squares, inMs);
                q.Coming.RemoveAt(0);
            }
        }

        private static void Lamps(Enemy he, Summit s, Stair q, List<Player> climbers, ref TickTime time)
        {
            while (q.Lights.Count > 0 && q.Lights.Peek().S <= q.At + Ahead - 2)
            {
                var (on, off) = q.Lights.Dequeue();
                var (x, y, _) = SummitRules.At(on, off);
                q.Lamps.Add((Summit.Put(he.World, Summit.Lamp, s.At(x, y)), on));
            }
            foreach (var (lamp, on) in q.Lamps.ToList())
            {
                var by = climbers.FirstOrDefault(p => p.DistTo(lamp) <= 1.4);
                if (by == null && on > q.At - Behind)
                    continue;
                q.Lamps.Remove((lamp, on));
                Summit.Gone(lamp);
                if (by == null)
                    continue;
                Summit.Fx(he.World, Summit.Taken, new Position(lamp.X, lamp.Y), 1.8f, he.Id, 420, Summit.Gold);
                foreach (var p in climbers)
                    Player.HealDiscrete(p, LightHeal, false);
                by.ApplyConditionEffect(ConditionEffectIndex.Speedy, 2500);
                he.Damage(by, ref time, (int)(he.MaxHealth * LightShare), true);
            }
        }
    }
}

namespace WorldServer.logic.transitions
{
    // once the last stair has been climbed (LastAscent)
    internal class ClimbedTransition : Transition
    {
        public ClimbedTransition(string target) : base(target) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            behaviors.Summit.Of(host.World)?.Climbed == true;
    }
}
