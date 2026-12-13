using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Nest's fights (BehaviorDb.Nest.cs), after Exalted Sanctum's (logic/behaviors/TheNest.cs,
    // AGPL-3.0, as this repository): the Killer Bee Queen, her hives and Beehemoths, the Beekeeper,
    // the Soldier Bees, and the bees' hops and broods. Angles are in degrees, the shots by each
    // monster's own projectiles (EmbeddedData_epicHiveObjectsCXML.xml).
    internal static class NestFire
    {
        [ThreadStatic] private static Random _rand;
        internal static Random Rand => _rand ??= new Random();

        public static void Fan(Entity host, int id, double centre, int count, double gap) => FightShots.Fire(host, id, centre, count, gap, Rand);

        public static Entity Nearest(Entity host, double range) => host.GetNearestEntity(range, null);

        // `count` shots centred on the nearest player within range; the angle, or NaN with none there
        public static double Aimed(Entity host, int id, int count, double gap, double range = 20)
        {
            var p = Nearest(host, range);
            if (p == null)
                return double.NaN;
            var a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            Fan(host, id, a, count, gap);
            return a;
        }

        // a bomb thrown from the host, landing on (x, y) after the client's throw of 1.5 s
        public static void Bomb(Entity host, double x, double y, uint color, float radius, int damage, ConditionEffectIndex effect, int effectMs)
        {
            var w = host.World;
            if (w == null)
                return;
            var at = new Position((float)x, (float)y);
            w.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(color),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(host.X, host.Y),
                Duration = 0,
            }, host);
            w.StartNewTimer(1500, (world, t) => ThicketFights.Blast(world, host, at, radius, damage, color, effect, effectMs));
        }

        public static Entity Make(World w, string name, double x, double y)
        {
            if (w == null)
                return null;
            return w.CreateNewEntity(name, (float)x, (float)y);
        }

        public static void Flash(Entity e, uint color, double period, int repeats) => FightShots.Flash(e, 0xff000000 | color, (float)period, repeats);

        public static void Say(Entity host, string name, string text, int bubble) =>
            host.World?.Broadcast(new Text
            {
                Name = "#" + name,
                ObjectId = host.Id,
                NumStars = -1,
                BubbleTime = (byte)bubble,
                Recipient = "",
                Txt = text,
            });

        public static void On(Entity host, ConditionEffectIndex effect, bool on)
        {
            if (on) host.ApplyConditionEffect(effect, -1);
            else host.RemoveCondition(effect);
        }

        public static void Heal(Entity host, int amount)
        {
            if (host is not Enemy e || amount <= 0 || e.Health >= e.MaxHealth)
                return;
            e.Health = Math.Min(e.MaxHealth, e.Health + amount);
            host.World?.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Potion, TargetObjectId = host.Id, Color = new ARGB(0xffffffff) }, host);
        }

        public static double Share(Entity host) => host is Enemy e && e.MaxHealth > 0 ? (double)e.Health / e.MaxHealth : 1;

        public static void Toward(Entity host, int dtMs, double x, double y, double speed)
        {
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (host.HasConditionEffect(ConditionEffectIndex.Slowed))
                speed /= 2;
            var step = speed * dtMs / 1000.0;
            if (d < 0.01)
                return;
            if (d <= step) host.ValidateAndMove((float)x, (float)y);
            else host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
        }

        public static void Log(Entity host, string text) => (host.World as NestWorld)?.Log(text);
    }

    // something done at `start` ms and then every `period` ms after (once, with no period)
    internal sealed class NestRhythm
    {
        private readonly int _period;
        private readonly Action<int> _act;
        private int _next, _count;

        public NestRhythm(int start, int period, Action<int> act)
        {
            _period = period;
            _act = act;
            _next = start;
        }

        public void Run(int ms)
        {
            while (ms >= _next && (_period > 0 || _count == 0))
            {
                _act(_count++);
                if (_period <= 0)
                {
                    _next = int.MaxValue;
                    break;
                }
                _next += _period;
            }
        }
    }

    // The Killer Bee Queen. Asleep and untouchable until a player comes within 8 tiles; she wakes
    // over 4 s, then fights in eight phases by her health, each change flashing her and making her
    // untouchable for a moment:
    // 1 (to 90%): round her pool, aimed spreads of red, yellow and blue stingers, blue bombs about
    //    her (Quiet) and a dazing white bomb on the nearest player. Her room floods: the way in
    //    turns to venom and the ring round her pool closes (NestWorld).
    // 2 (to 75%): she chases, calling Killer Bees and workers, with blue streams and stasis rings.
    // 3 (to 60%): untouchable in the middle, a ring of armour-breaking glaives every 6 s, crossing
    //    streams of balls, bee shots and white bombs at the compass points.
    // 4 (to 45%): slowly round the middle, rings of yellow, red and blue glaives.
    // 5 (to 25%): she throws her Killer Bees out, then sweeps of red balls and hive spirals.
    // 6: untouchable, her three hives grow along the walls and send out workers; break one below
    //    90% and it dies to a shell. After two are gone (or 29 s), those left hatch Adolescent
    //    Beehemoths.
    // 7 (to 12.5%): she swells, armoured, the Beehemoths healing her every 10 s, with red rings,
    //    spirals and bombs. 8: red bombs and slow yellow rings to the end.
    internal class KingBeeFight : Behavior
    {
        internal enum Phase { Asleep, Waking, One, ToTwo, Two, ToThree, Three, ToFour, Four, ToFive, Five, ToSix, Six, Seven, ToEight, Eight }

        internal const double WakeRange = 8;
        private const int Red = 0;
        private const int RedBig = 1;
        private const int YellowSmall = 2;
        private const int YellowBig = 3;
        private const int BlueSmall = 4;
        private const int BlueBig = 5;
        private const int RedGlaiveBreak = 6;
        private const int BlueStasis = 7;
        private const int BlueBall = 8;
        private const int YellowBall = 9;
        private const int YellowGlaive = 10;
        private const int RedGlaive = 11;
        private const int BlueGlaive = 12;
        private const int RedBall = 13;
        private const int HiveSpiral = 14;
        private const int RedBigSlow = 20;
        private const int YellowSmallSlow = 21;
        private const int RedBig22 = 22;
        private const int BeeShot = 23;

        // where her hives grow, from her place, when the world doesn't say (ES's boss room)
        private static readonly (double x, double y, string name)[] HomeHives =
        {
            (8.4, 0.4, "EH Queen Blue Hive"), (-4.2, 7.67, "EH Queen Red Hive"), (-4.2, -6.37, "EH Queen Yellow Hive"),
        };

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms, PhaseMs;
            public double HomeX, HomeY;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public readonly List<Entity> Bees = new List<Entity>(), Hives = new List<Entity>(), Corpses = new List<Entity>(), Beehemoths = new List<Entity>();
            public readonly List<string> DeadColors = new List<string>();
            public int InvulnerableUntil, BroodAt = -1, HealNext, HatchedMs = -1;
            public bool Sealed, Brood;
            public int Players;
        }

        private static readonly ConditionalWeakTable<Entity, Fight> Fights = new ConditionalWeakTable<Entity, Fight>();

        internal static Fight Of(Entity host) => Fights.TryGetValue(host, out var f) ? f : null;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var f = new Fight { HomeX = host.X, HomeY = host.Y };
            state = f;
            Fights.AddOrUpdate(host, f);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.InvulnerableUntil > 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = 0;
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            var share = NestFire.Share(host);
            switch (f.Phase)
            {
                case Phase.Asleep:
                    if (NestFire.Nearest(host, WakeRange) != null)
                    {
                        Enter(host, f, Phase.Waking);
                        NestFire.Flash(host, 0xffffff, 0.8, 5);
                    }
                    return;
                case Phase.Waking:
                    if (f.PhaseMs >= 4000) EnterOne(host, f);
                    break;
                case Phase.One:
                    Circle(host, dt, f, 5.5, -8.4);
                    if (share <= 0.90) EnterShift(host, f, Phase.ToTwo, 0x0000ff, 4600, time);
                    break;
                case Phase.ToTwo:
                    if (f.PhaseMs >= 4600) EnterTwo(host, f);
                    else Home(host, dt, f, 5);
                    break;
                case Phase.Two:
                    Chase(host, dt, f, 5.0);
                    if (share <= 0.75) EnterShift(host, f, Phase.ToThree, 0xffffff, 2600, time);
                    break;
                case Phase.ToThree:
                    Home(host, dt, f, 5.5);
                    if (f.PhaseMs >= 2600) EnterThree(host, f);
                    break;
                case Phase.Three:
                    if (share <= 0.60) EnterShift(host, f, Phase.ToFour, 0xffffff, 2800, time);
                    break;
                case Phase.ToFour:
                    if (f.PhaseMs >= 2800) EnterFour(host, f);
                    break;
                case Phase.Four:
                    Circle(host, dt, f, 0.8, -1.24);
                    if (share <= 0.45) EnterShift(host, f, Phase.ToFive, 0xffff00, 5000, time);
                    break;
                case Phase.ToFive:
                    if (f.PhaseMs >= 5000) EnterFive(host, f);
                    else Home(host, dt, f, 3);
                    break;
                case Phase.Five:
                    if (share <= 0.25) EnterSix(host, f);
                    break;
                case Phase.Six:
                    Home(host, dt, f, 5);
                    SixWatch(host, f);
                    break;
                case Phase.Seven:
                    FanOut(host, f, dt);
                    Circle(host, dt, f, 4.6, 3.5);
                    BeehemothHeals(host, f);
                    if (share <= 0.125) EnterShift(host, f, Phase.ToEight, 0xffffff, 2000, time);
                    break;
                case Phase.ToEight:
                    Home(host, dt, f, 4);
                    if (f.PhaseMs >= 2000) EnterEight(host, f);
                    break;
                case Phase.Eight:
                    Home(host, dt, f, 2);
                    break;
            }
            for (var i = 0; i < f.Rhythms.Count; i++)
                f.Rhythms[i].Run(f.PhaseMs);
        }

        public override void OnDeath(Entity host, ref TickTime time) => Died(host);

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            NestFire.Log(host, $"the Queen: {phase} at {NestFire.Share(host) * 100:0.0}%");
        }

        private static readonly int[][] Cross = { new[] { -1, 0 }, new[] { 0, -1 }, new[] { 0, 1 }, new[] { 1, 0 } };

        private static void EnterShift(Entity host, Fight f, Phase phase, uint color, int ms, TickTime time)
        {
            Enter(host, f, phase);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.Rhythms.Add(new NestRhythm(Math.Max(0, ms - 2000), 0, n => NestFire.Flash(host, color, 0.5, 4)));
            if (phase == Phase.ToTwo && !f.Sealed)
            {
                f.Sealed = true;
                (host.World as NestWorld)?.Flood(host, time);
            }
            if (phase == Phase.ToThree || phase == Phase.ToFive)
                DespawnBees(f);
            if (phase == Phase.ToFive)
            {
                string[] kinds = { "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees" };
                for (var k = 0; k < kinds.Length; k++)
                {
                    var kind = kinds[k];
                    f.Rhythms.Add(new NestRhythm(3400 + 600 * k, 0, n =>
                    {
                        foreach (var d in Cross)
                        {
                            var r = 0.7 + 2 * NestFire.Rand.NextDouble();
                            f.Bees.Add(NestFire.Make(host.World, kind, f.HomeX + r * d[0], f.HomeY + r * d[1]));
                        }
                    }));
                }
            }
        }

        private static void EnterOne(Entity host, Fight f)
        {
            Enter(host, f, Phase.One);
            f.InvulnerableUntil = f.Ms + 4200;
            f.Rhythms.Add(new NestRhythm(0, 2004, n =>
            {
                var a = NestFire.Aimed(host, RedBig, 6, 236);
                if (double.IsNaN(a))
                    return;
                NestFire.Fan(host, YellowSmall, a, 4, 232);
                NestFire.Fan(host, BlueBig, a, 3, 9);
            }));
            f.Rhythms.Add(new NestRhythm(0, 800, n => BlueCross(host)));
            f.Rhythms.Add(new NestRhythm(0, 3000, n => WhiteAt(host, 3, 120, 2000)));
        }

        private static void EnterTwo(Entity host, Fight f)
        {
            Enter(host, f, Phase.Two);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.On(host, ConditionEffectIndex.Armored, true);
            f.Rhythms.Add(new NestRhythm(2000, 0, n => NestFire.On(host, ConditionEffectIndex.Armored, false)));
            for (var i = 0; i < 4; i++)
                f.Bees.Add(NestFire.Make(host.World, "EH Blue Fat Bees", host.X, host.Y));
            f.Rhythms.Add(new NestRhythm(0, 2000, n =>
            {
                for (var i = 0; i < 3; i++)
                    f.Bees.Add(NestFire.Make(host.World, "EH Small Bees", host.X, host.Y));
            }));
            f.Rhythms.Add(new NestRhythm(5000, 5000, n => f.Bees.Add(NestFire.Make(host.World, "EH Blue Fat Bees", host.X, host.Y))));
            f.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, BlueBig, 9, 128)));
            f.Rhythms.Add(new NestRhythm(1800, 200, n => NestFire.Fan(host, BlueSmall, 240 - 15 * (n % 8) + 120, 3, 120)));
            f.Rhythms.Add(new NestRhythm(1800, 800, n => NestFire.Fan(host, BlueStasis, 270 + 165, 12, 30)));
            f.Rhythms.Add(new NestRhythm(0, 800, n => BlueCross(host)));
        }

        private static void EnterThree(Entity host, Fight f)
        {
            Enter(host, f, Phase.Three);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.InvulnerableUntil = f.Ms + 2200;
            f.Rhythms.Add(new NestRhythm(0, 6000, n => NestFire.Fan(host, RedGlaiveBreak, 270 + 177, 60, 6)));
            f.Rhythms.Add(new NestRhythm(1000, 400, n =>
            {
                double a = 240 + 15 * n, b = 300 - 15 * n;
                NestFire.Fan(host, BlueBall, a + 120, 3, 120);
                if (((a - b) % 120 + 120) % 120 > 0.5)
                    NestFire.Fan(host, BlueBall, b + 120, 3, 120);
            }));
            f.Rhythms.Add(new NestRhythm(1000, 400, n => NestFire.Fan(host, RedBall, 270 + 11 * n + 90, 2, 180)));
            f.Rhythms.Add(new NestRhythm(1000, 2500, n => NestFire.Aimed(host, YellowBall, 9, 40)));
            f.Rhythms.Add(new NestRhythm(1000, 3000, n => NestFire.Aimed(host, BeeShot, 11, 92)));
            f.Rhythms.Add(new NestRhythm(1000, 3200, n => WhiteCompass(host, f, n % 2 == 1)));
        }

        private static void EnterFour(Entity host, Fight f)
        {
            Enter(host, f, Phase.Four);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            f.Rhythms.Add(new NestRhythm(0, 1400, n =>
            {
                double c = 271 - 45 * n;
                NestFire.Fan(host, YellowGlaive, c, 20, 88);
                NestFire.Fan(host, RedGlaive, c + 23, 20, 88);
                NestFire.Fan(host, BlueGlaive, c + 45, 20, 88);
            }));
            f.Rhythms.Add(new NestRhythm(0, 3200, n => WhiteCompass(host, f, n % 2 == 1)));
        }

        private static void EnterFive(Entity host, Fight f)
        {
            Enter(host, f, Phase.Five);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Fan(host, RedGlaive, 192 + 168, 15, 24);
            f.Rhythms.Add(new NestRhythm(1260, 200, n =>
            {
                var k = n % 16;
                NestFire.Fan(host, RedBall, 180 + 8 * (k < 8 ? k : 16 - k) + 135, 4, 90);
            }));
            f.Rhythms.Add(new NestRhythm(1260, 3000, n => NestFire.Aimed(host, HiveSpiral, 7, 122)));
            f.Rhythms.Add(new NestRhythm(1260, 4000, n => NestFire.Aimed(host, RedBig, 6, 230)));
        }

        private static void EnterSix(Entity host, Fight f)
        {
            Enter(host, f, Phase.Six);
            DespawnBees(f);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Flash(host, 0xff0000, 0.5, 4);
            f.Rhythms.Add(new NestRhythm(2400, 0, n => SpawnHives(host, f)));
            f.Rhythms.Add(new NestRhythm(3800, 200, n =>
            {
                if (n >= 145)
                    return;
                var count = n < 10 ? 1 + 2 * (n / 2) : 10;
                double first = 270 + 8 * Math.Max(0, n - 9);
                NestFire.Fan(host, Red, first + 10 * (count - 1) / 2.0, count, 10);
                NestFire.Fan(host, Red, first + 180 + 10 * (count - 1) / 2.0, count, 10);
            }));
        }

        private static void SpawnHives(Entity host, Fight f)
        {
            var layout = (host.World as NestWorld)?.Layout;
            if (layout != null && layout.Hives.Count > 0)
            {
                for (var i = 0; i < layout.Hives.Count; i++)
                    f.Hives.Add(NestFire.Make(host.World, layout.HiveNames[i], layout.Hives[i].x + 0.5, layout.Hives[i].y + 0.5));
            }
            else
            {
                foreach (var (x, y, name) in HomeHives)
                    f.Hives.Add(NestFire.Make(host.World, name, f.HomeX + x, f.HomeY + y));
            }
            f.Hives.RemoveAll(h => h == null);
        }

        internal static void HiveFell(Entity hive)
        {
            var king = FindKing(hive.World);
            var f = king == null ? null : Of(king);
            if (f == null)
                return;
            var name = hive.ObjectDesc.IdName;
            if (!f.DeadColors.Contains(name))
                f.DeadColors.Add(name);
            f.Hives.Remove(hive);
            f.Corpses.Add(NestFire.Make(hive.World, Corpse(name), hive.X, hive.Y));
        }

        internal static string Corpse(string hive) =>
            hive == "EH Queen Blue Hive" ? "EH QBH Corpse" : hive == "EH Queen Red Hive" ? "EH QRH Corpse" : "EH QYH Corpse";

        private static string Beehemoth(string hive) =>
            hive == "EH Queen Blue Hive" ? "EH QLB Blue" : hive == "EH Queen Red Hive" ? "EH QLB Red" : "EH QLB Yellow";

        internal static Entity FindKing(World w) => ThicketFights.Find(w, "EH King Bee");

        private static void SixWatch(Entity host, Fight f)
        {
            f.Hives.RemoveAll(FightShots.Gone);
            if (f.BroodAt < 0 && f.PhaseMs >= 2400 && (f.DeadColors.Count >= 2 || f.Hives.Count == 0 || f.PhaseMs >= 2400 + 29000))
            {
                f.BroodAt = f.PhaseMs + (f.DeadColors.Count >= 2 ? 2400 : 0);
                foreach (var h in f.Hives)
                    NestFire.Flash(h, Color(h.ObjectDesc.IdName), 0.8, 3);
            }
            if (f.BroodAt >= 0 && f.PhaseMs >= f.BroodAt && !f.Brood)
                Hatch(host, f);
        }

        private static void Hatch(Entity host, Fight f)
        {
            f.Brood = true;
            var alive = new List<Entity>(f.Hives);
            if (alive.Count == 0)
            {
                EnterSeven(host, f);
                return;
            }
            for (var i = 0; i < 3; i++)
            {
                var hive = alive[i < alive.Count ? i : NestFire.Rand.Next(alive.Count)];
                var b = NestFire.Make(host.World, Beehemoth(hive.ObjectDesc.IdName), hive.X, hive.Y);
                if (b == null)
                    continue;
                NestFire.Flash(b, Color(hive.ObjectDesc.IdName), 0.5, 6);
                f.Beehemoths.Add(b);
            }
            f.HatchedMs = f.Ms;
            foreach (var hive in alive)
            {
                f.Corpses.Add(NestFire.Make(host.World, Corpse(hive.ObjectDesc.IdName), hive.X, hive.Y));
                if (!FightShots.Gone(hive))
                    hive.World.LeaveWorld(hive);
            }
            f.Hives.Clear();
            f.Players = Math.Max(1, host.World.Players.Count);
            EnterSeven(host, f);
        }

        private static uint Color(string hive) =>
            hive == "EH Queen Blue Hive" ? 0x0000ffu : hive == "EH Queen Red Hive" ? 0xff0000u : 0xffff00u;

        private static void EnterSeven(Entity host, Fight f)
        {
            Enter(host, f, Phase.Seven);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.InvulnerableUntil = f.Ms + 5000;
            f.HealNext = 1000;
            var size = host.Size;
            f.Rhythms.Add(new NestRhythm(0, 200, n =>
            {
                if (n < 10)
                    host.Size = size + 2 * (n + 1);
            }));
            f.Rhythms.Add(new NestRhythm(2800, 3426, n => NestFire.Fan(host, RedGlaive, 147 + 150, 6, 60)));
            f.Rhythms.Add(new NestRhythm(2800, 4430, n => NestFire.Aimed(host, RedBig22, 5, 45)));
            f.Rhythms.Add(new NestRhythm(3000, 803, n => NestFire.Fan(host, HiveSpiral, 180 + 30 * n + 150, 6, 60)));
            f.Rhythms.Add(new NestRhythm(3400, 803, n => NestFire.Fan(host, RedBall, 195 + 30 * n + 150, 6, 60)));
            f.Rhythms.Add(new NestRhythm(5400, 3600, n => NestFire.Fan(host, RedBigSlow, 270 + 162, 10, 36)));
            f.Rhythms.Add(new NestRhythm(2800, 800, n => RedBombs(host, true)));
            f.Rhythms.Add(new NestRhythm(3400, 800, n => RedBombs(host, false)));
        }

        private static void EnterEight(Entity host, Fight f)
        {
            Enter(host, f, Phase.Eight);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            NestFire.On(host, ConditionEffectIndex.StunImmune, false);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.Rhythms.Add(new NestRhythm(800, 2400, n => NestFire.Fan(host, YellowSmallSlow, 270 + 162, 10, 36)));
            f.Rhythms.Add(new NestRhythm(0, 800, n => RedBombs(host, true)));
            f.Rhythms.Add(new NestRhythm(600, 800, n => RedBombs(host, false)));
        }

        // every 10 s each Beehemoth still alive heals her, more with more players
        private static void BeehemothHeals(Entity host, Fight f)
        {
            if (f.PhaseMs < f.HealNext)
                return;
            f.HealNext += 10000;
            var each = f.Players < 5 ? 600 : f.Players < 10 ? 3000 : f.Players <= 20 ? 6000 : 15000;
            var n = f.Beehemoths.FindAll(b => !FightShots.Gone(b)).Count;
            if (n > 0)
                NestFire.Heal(host, each * n);
        }

        private static readonly double[][] Nudge = { new[] { 0.0, 2.0 }, new[] { 2.0, 0.0 }, new[] { 1.4, 1.4 } };
        private static readonly double[] FanSpeed = { 2.3, 2.8, 3.2 };

        // the newly hatched Beehemoths step out of their shells and fly to her
        private static void FanOut(Entity host, Fight f, int dt)
        {
            if (f.HatchedMs < 0)
                return;
            var t = f.Ms - f.HatchedMs;
            if (t > 2400)
            {
                f.HatchedMs = -1;
                return;
            }
            if (t < 200)
                return;
            for (var i = 0; i < f.Beehemoths.Count && i < 3; i++)
            {
                var b = f.Beehemoths[i];
                if (FightShots.Gone(b))
                    continue;
                if (t < 600)
                {
                    var step = dt / 1000.0;
                    b.ValidateAndMove((float)(b.X + Nudge[i][0] * step), (float)(b.Y + Nudge[i][1] * step));
                }
                else
                    NestFire.Toward(b, dt, host.X, host.Y, FanSpeed[i]);
            }
        }

        private static void Home(Entity host, int dt, Fight f, double speed) => NestFire.Toward(host, dt, f.HomeX, f.HomeY, speed);

        private static void Circle(Entity host, int dt, Fight f, double radius, double tilesPerSecond)
        {
            double dx = host.X - f.HomeX, dy = host.Y - f.HomeY;
            var r = Math.Sqrt(dx * dx + dy * dy);
            if (Math.Abs(r - radius) > 0.6)
            {
                var a0 = r < 0.01 ? 0 : Math.Atan2(dy, dx);
                NestFire.Toward(host, dt, f.HomeX + radius * Math.Cos(a0), f.HomeY + radius * Math.Sin(a0), Math.Abs(tilesPerSecond));
                return;
            }
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var a = Math.Atan2(dy, dx) + tilesPerSecond / radius * dt / 1000.0;
            host.ValidateAndMove((float)(f.HomeX + radius * Math.Cos(a)), (float)(f.HomeY + radius * Math.Sin(a)));
        }

        private static void Chase(Entity host, int dt, Fight f, double speed)
        {
            var p = NestFire.Nearest(host, 20);
            if (p == null)
            {
                Home(host, dt, f, speed);
                return;
            }
            double dx = p.X - host.X, dy = p.Y - host.Y;
            if (dx * dx + dy * dy < 4)
                return;
            NestFire.Toward(host, dt, p.X, p.Y, speed);
        }

        private static void BlueCross(Entity host)
        {
            foreach (var d in Cross)
                NestFire.Bomb(host, host.X + 2 * d[0], host.Y + 2 * d[1], 0xff0000ff, 2, 80, ConditionEffectIndex.Quiet, 1000);
        }

        private static void WhiteAt(Entity host, float radius, int damage, int dazedMs)
        {
            var p = NestFire.Nearest(host, 20);
            if (p != null)
                NestFire.Bomb(host, p.X, p.Y, 0xffffffff, radius, damage, ConditionEffectIndex.Dazed, dazedMs);
        }

        private static void WhiteCompass(Entity host, Fight f, bool diagonal)
        {
            for (var i = 0; i < 4; i++)
            {
                var a = ((diagonal ? 45 : 0) + 90 * i) * Math.PI / 180;
                NestFire.Bomb(host, f.HomeX + 5.5 * Math.Cos(a), f.HomeY + 5.5 * Math.Sin(a), 0xffffffff, 2.5f, 100, ConditionEffectIndex.Dazed, 2000);
            }
        }

        private static void RedBombs(Entity host, bool three)
        {
            if (three)
                foreach (var d in new[] { new[] { -1, 0 }, new[] { 0, -1 }, new[] { 1, 0 } })
                    NestFire.Bomb(host, host.X + 2 * d[0], host.Y + 2 * d[1], 0xffff0000, 2, 80, ConditionEffectIndex.ArmorBroken, 3000);
            else
                NestFire.Bomb(host, host.X, host.Y + 2, 0xffff0000, 2, 80, ConditionEffectIndex.ArmorBroken, 3000);
        }

        private static void DespawnBees(Fight f)
        {
            foreach (var b in f.Bees)
                if (!FightShots.Gone(b))
                    b.World.LeaveWorld(b);
            f.Bees.Clear();
        }

        // her room drains, her shells crumble and her Beehemoths burst
        internal static void Died(Entity host)
        {
            var w = host.World;
            if (w == null)
                return;
            (w as NestWorld)?.Drain();
            var f = Of(host);
            if (f == null)
                return;
            var corpses = new List<Entity>(f.Corpses);
            w.StartNewTimer(900, (world, t) =>
            {
                foreach (var c in corpses)
                {
                    if (FightShots.Gone(c))
                        continue;
                    NestFire.Make(world, "EH QH Fake Corpse", c.X, c.Y);
                    world.LeaveWorld(c);
                }
            });
            foreach (var b in f.Beehemoths)
            {
                if (FightShots.Gone(b))
                    continue;
                NestFire.Flash(b, 0xffffff, 0.5, 6);
                var bee = b;
                w.StartNewTimer(3000, (world, t) =>
                {
                    if (FightShots.Gone(bee))
                        return;
                    NestFire.Fan(bee, 1, 157.5, 8, 45);
                    world.LeaveWorld(bee);
                });
            }
            DespawnBees(f);
        }
    }

    // one of the Queen's hives (phase 6): untouchable for 5.2 s while it swells, then sends out a
    // worker every 2 s and spins rings of shots; hurt below 90%, it falls to a shell
    internal class QueenHive : Behavior
    {
        private sealed class Clock
        {
            public int Ms;
            public bool Fell;
            public NestRhythm Shots, Bees;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var c = new Clock
            {
                Shots = new NestRhythm(3000, 400, n => NestFire.Fan(host, 0, 240 - 10 * (n % 6) + 150, 6, 60)),
                Bees = new NestRhythm(0, 2000, n => NestFire.Make(host.World, "EH Small Bees", host.X, host.Y)),
            };
            state = c;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            var id = host.ObjectDesc.IdName;
            NestFire.Flash(host, id == "EH Queen Blue Hive" ? 0x0000ffu : id == "EH Queen Red Hive" ? 0xff0000u : 0xffff00u, 5, 3);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Clock c || c.Fell || host.World == null)
                return;
            var was = c.Ms;
            c.Ms += time.ElapsedMsDelta;
            if (was < 5200 && c.Ms >= 5200)
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            if (c.Ms / 200 != was / 200 && c.Ms < 29000)
                host.Size += 1;
            c.Shots.Run(c.Ms);
            c.Bees.Run(c.Ms);
            if (NestFire.Share(host) <= 0.90)
            {
                c.Fell = true;
                KingBeeFight.HiveFell(host);
                host.World.LeaveWorld(host);
            }
        }
    }

    // The Beekeeper, woken when someone reaches his laboratory (NestWorld). Untouchable while he
    // comes out, then in four phases by his health:
    // 1 (to 80%): he chases, with a flamethrower, spreads of bees and blasts, leaving flames.
    // 2 (to 60%): his Killer Bees come in threes from the corners and heal him; four-way flame
    //    spirals while he circles the room.
    // 3 (to 30%): back to his place, armoured, a bullet spawner, flames all round the room.
    // 4: he heals and calls two Experimental Soldier Bees of one colour, which burst when he dies.
    // He taunts anyone who has left the laboratory for 10 s.
    internal class BeekeeperFight : Behavior
    {
        private enum Phase { Coming, One, Two, Three, Four }

        internal const string Name = "The Beekeeper";
        private const int SilentMs = 10000;
        private const double Reach = 18;
        private const int FireA = 0;
        private const int FirePair = 1;
        private const int FireB = 2;
        private const int Bee = 3;
        private const int Blast = 4;

        private sealed class Fight
        {
            public Phase Phase = Phase.Coming;
            public int Ms, PhaseMs, InvulnerableUntil, SilentMs;
            public double HomeX, HomeY;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public NestHealOver Heal;
            public int HealFrom;
        }

        private static readonly ConditionalWeakTable<Entity, Fight> Fights = new ConditionalWeakTable<Entity, Fight>();

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var f = new Fight { HomeX = host.X, HomeY = host.Y };
            state = f;
            Fights.AddOrUpdate(host, f);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Say(host, Name, "Who goes there! Oryx... have you come for me at last?", 5);
            f.Rhythms.Add(new NestRhythm(4800, 0, n => NestFire.Flash(host, 0xffffff, 2, 2)));
            f.Rhythms.Add(new NestRhythm(6800, 0, n => NestFire.Flash(host, 0xffffff, 2, 2)));
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.InvulnerableUntil > 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = 0;
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            var share = NestFire.Share(host);
            switch (f.Phase)
            {
                case Phase.Coming:
                    if (f.PhaseMs >= 7800) EnterOne(host, f);
                    break;
                case Phase.One:
                    Chase(host, dt, 3.0);
                    if (share <= 0.80) EnterTwo(host, f);
                    break;
                case Phase.Two:
                    Circle(host, dt, f, 2.5, 2.8);
                    if (share <= 0.60) EnterThree(host, f);
                    break;
                case Phase.Three:
                    NestFire.Toward(host, dt, f.HomeX, f.HomeY, 5);
                    if (share <= 0.30) EnterFour(host, f);
                    break;
                case Phase.Four:
                    if (f.PhaseMs > 2200) Circle(host, dt, f, 6.5, 4.0);
                    break;
            }
            if (host.World is NestWorld nest && !nest.AnyoneInLab())
            {
                f.SilentMs += dt;
                if (f.SilentMs >= SilentMs && f.Phase != Phase.Coming)
                {
                    f.SilentMs = int.MinValue;
                    NestFire.Say(host, Name, "Show yourself you lousy rat!", 10);
                }
            }
            else if (f.SilentMs > 0)
                f.SilentMs = 0;
            for (var i = 0; i < f.Rhythms.Count; i++)
                f.Rhythms[i].Run(f.PhaseMs);
            if (f.Heal != null && f.Ms >= f.HealFrom && f.Heal.Step(host, dt))
                f.Heal = null;
        }

        public override void OnDeath(Entity host, ref TickTime time) => Died(host);

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            NestFire.Log(host, $"the Beekeeper: {phase} at {NestFire.Share(host) * 100:0.0}%");
        }

        private static void Flamethrower(Entity host, Fight f, int start)
        {
            f.Rhythms.Add(new NestRhythm(start, 200, n => NestFire.Aimed(host, (n / 3) % 2 == 0 ? FireA : FireB, 1, 0)));
            f.Rhythms.Add(new NestRhythm(start, 400, n => NestFire.Aimed(host, FirePair, 2, 6)));
        }

        private static void EnterOne(Entity host, Fight f)
        {
            Enter(host, f, Phase.One);
            NestFire.Say(host, Name, "You... You will not stop me again!", 5);
            f.InvulnerableUntil = f.Ms + 2200;
            Flamethrower(host, f, 0);
            f.Rhythms.Add(new NestRhythm(1000, 2000, n =>
            {
                var a = NestFire.Aimed(host, Bee, 7, 25);
                if (!double.IsNaN(a))
                    NestFire.Fan(host, Blast, a, 6, 30);
            }));
            f.Rhythms.Add(new NestRhythm(1000, 2400, n => f.Helpers.Add(NestFire.Make(host.World, "EH Beekeeper Flame", host.X, host.Y))));
        }

        private static readonly string[] SecretBees = { "EH Secret Fat Bees", "EH Secret Red Fat Bees", "EH Secret Blue Fat Bees" };
        private static readonly double[][] Spots = { new[] { -7.5, 4.5 }, new[] { 7.5, 10.5 }, new[] { 7.5, 4.5 }, new[] { -7.5, 10.5 } };

        private static void EnterTwo(Entity host, Fight f)
        {
            Enter(host, f, Phase.Two);
            NestFire.Say(host, Name, "Enough! Come forth my insect children, and make them beg for death!", 10);
            NestFire.Flash(host, 0x0000ff, 2, 4);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            f.InvulnerableUntil = f.Ms + 2000;
            foreach (var s in Spots)
                for (var i = 0; i < 3; i++)
                    f.Helpers.Add(NestFire.Make(host.World, SecretBees[NestFire.Rand.Next(3)], f.HomeX + s[0], f.HomeY + s[1]));
            f.Rhythms.Add(new NestRhythm(6000, 6000, n =>
            {
                var s = Spots[NestFire.Rand.Next(Spots.Length)];
                for (var i = 0; i < 3; i++)
                    f.Helpers.Add(NestFire.Make(host.World, SecretBees[NestFire.Rand.Next(3)], f.HomeX + s[0], f.HomeY + s[1]));
            }));
            f.Rhythms.Add(new NestRhythm(5000, 5000, n =>
            {
                var bees = 0;
                foreach (var h in f.Helpers)
                    if (!FightShots.Gone(h) && h.ObjectDesc.IdName.StartsWith("EH Secret"))
                        bees++;
                NestFire.Heal(host, 200 * bees);
            }));
            f.Rhythms.Add(new NestRhythm(2000, 200, n =>
            {
                double a = 24 + 10 * (n % 9);
                var id = (n / 3) % 2 == 0 ? FireA : FireB;
                for (var i = 0; i < 4; i++)
                    NestFire.Fan(host, id, a + 90 * i, 1, 0);
                if (n % 2 == 0)
                    for (var i = 0; i < 4; i++)
                        NestFire.Fan(host, FirePair, a + 90 * i, 2, 6);
            }));
        }

        private static readonly double[][] FlameSets =
        {
            new[] { 7.0, 6, 7, 1, -7, 1, -7, 11, 7, 11, -7, 6 },
            new[] { -7.0, 9, 7, 9, -7, 4, 7, 4 },
            new[] { 7.0, 10, -7, 2, 7, 2, -7, 10 },
            new[] { 5.0, 7, -5, 7, 2, 2, -2, 2 },
            new[] { 6.0, 5, -6, 5 },
        };

        private static void EnterThree(Entity host, Fight f)
        {
            Enter(host, f, Phase.Three);
            NestFire.Say(host, Name, "I am the creator of a perfect insect race! You WILL kneel beefore me RIGHT NOW!!", 10);
            NestFire.Flash(host, 0xff0000, 2, 999);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            f.InvulnerableUntil = f.Ms + 4000;
            f.Rhythms.Add(new NestRhythm(2800, 0, n => f.Helpers.Add(NestFire.Make(host.World, "EH Secret Bullet Spawner", f.HomeX, f.HomeY))));
            f.Rhythms.Add(new NestRhythm(3000, 0, n => NestFire.On(host, ConditionEffectIndex.Armored, true)));
            f.Rhythms.Add(new NestRhythm(4600, 1400, n =>
            {
                var set = FlameSets[n % FlameSets.Length];
                for (var i = 0; i + 1 < set.Length; i += 2)
                    f.Helpers.Add(NestFire.Make(host.World, "EH Beekeeper Flame Short", f.HomeX + set[i], f.HomeY + set[i + 1]));
            }));
            Flamethrower(host, f, 4000);
        }

        private static void EnterFour(Entity host, Fight f)
        {
            Enter(host, f, Phase.Four);
            NestFire.Say(host, Name, "Augh! No...I cannot...My experiments...", 10);
            NestFire.Flash(host, 0xff0000, 1, 999999);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.InvulnerableUntil = f.Ms + 4400;
            string[] kinds = { "EH SLBY", "EH SLBR", "EH SLBB" };
            var kind = kinds[NestFire.Rand.Next(kinds.Length)];
            f.Rhythms.Add(new NestRhythm(600, 0, n =>
            {
                f.Helpers.Add(NestFire.Make(host.World, kind, host.X - 7.5, host.Y + 7.5));
                f.Helpers.Add(NestFire.Make(host.World, kind, host.X + 7.5, host.Y + 7.5));
            }));
            f.Rhythms.Add(new NestRhythm(2000, 0, n =>
            {
                var queen = KingBeeFight.FindKing(host.World) != null;
                NestFire.Say(host, Name, queen ? "I WILL NOT LET YOU DESTROY THE QUEEN!" : "YOU WILL PAY FOR DESTROYING THE QUEEN!", 10);
            }));
            f.Heal = new NestHealOver(20000, 400);
            f.HealFrom = f.Ms + 2000;
            Flamethrower(host, f, 2800);
        }

        private static void Chase(Entity host, int dt, double speed)
        {
            var p = NestFire.Nearest(host, Reach);
            if (p == null)
                return;
            double dx = p.X - host.X, dy = p.Y - host.Y;
            if (dx * dx + dy * dy < 9)
                return;
            NestFire.Toward(host, dt, p.X, p.Y, speed);
        }

        // round a spot 7 tiles below his place
        private static void Circle(Entity host, int dt, Fight f, double radius, double speed)
        {
            double cx = f.HomeX, cy = f.HomeY + 7;
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy);
            if (Math.Abs(r - radius) > 0.6)
            {
                var a0 = r < 0.01 ? Math.PI / 2 : Math.Atan2(dy, dx);
                NestFire.Toward(host, dt, cx + radius * Math.Cos(a0), cy + radius * Math.Sin(a0), speed);
                return;
            }
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var a = Math.Atan2(dy, dx) + speed / radius * dt / 1000.0;
            host.ValidateAndMove((float)(cx + radius * Math.Cos(a)), (float)(cy + radius * Math.Sin(a)));
        }

        // the lab's computer wakes; his Experimental Soldier Bees burst, his other helpers go
        internal static void Died(Entity host)
        {
            var w = host.World;
            if (w == null)
                return;
            (w as NestWorld)?.Computer();
            if (!Fights.TryGetValue(host, out var f))
                return;
            foreach (var h in f.Helpers)
            {
                if (FightShots.Gone(h))
                    continue;
                var id = h.ObjectDesc.IdName;
                if (id.StartsWith("EH SLB"))
                {
                    NestFire.Flash(h, 0xffffff, 0.5, 6);
                    var bee = h;
                    w.StartNewTimer(3200, (world, t) =>
                    {
                        if (FightShots.Gone(bee))
                            return;
                        NestFire.Fan(bee, 2, 0, 12, 30);
                        world.LeaveWorld(bee);
                    });
                }
                else if (!id.StartsWith("EH Secret Fat") && !id.StartsWith("EH Secret Red") && !id.StartsWith("EH Secret Blue"))
                    w.LeaveWorld(h);
            }
        }
    }

    // A Soldier Bee of one colour ('Y', 'R' or 'B'). Idle (a ring of glaives now and then) until a
    // player comes within 10 tiles or it's hurt; then it loops through an opening (aimed stingers
    // and a ring), an armoured spiral calling workers, and a chase in its colour's way, lunging at
    // players within 7.6 tiles. It calls a Killer Bee of its colour every 5 s (yellow and blue ones
    // also two angry Queen's bees every 6 s). Below 30% it rages: three Killer Bees, and it flies to
    // the nearest Mini Killer Bee Nest (or a nest's remains) within 12 tiles to heal, more from a
    // live one.
    internal class SoldierBee : Behavior
    {
        private readonly char _color;

        private enum Stage { Idle, Opening, Spiral, Chase }

        private sealed class Bee
        {
            public Stage Stage = Stage.Idle;
            public int Ms, StageMs, InvulnerableUntil;
            public bool Raged;
            public int RageMs = -1, Healed, LungeAt, LungeUntil;
            public int Phase = NestFire.Rand.Next(0, 3) * 200;
            public Entity Hive;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public NestRhythm Breed, Enraged;
        }

        private const double RageReach = 12;
        private const double FlySpeed = 10;
        private const double ChaseSpeed = 4.5;
        private const double LungeSpeed = 9.8;
        private const double LungeReach = 7.6;
        private const double CloseIn = 3;
        private const int LungeMs = 600;
        private const int LungeEvery = 1900;
        private static readonly int[] HealSteps = { 300, 150, 300, 75, 300 };
        private const double LiveNestHeal = 1.9;

        public SoldierBee(char color) => _color = color;

        private string Killer => _color == 'Y' ? "EH Fat Bees" : _color == 'R' ? "EH Red Fat Bees" : "EH Blue Fat Bees";
        private string Angry => _color == 'Y' ? "EH Queen Yellow Bees" : _color == 'B' ? "EH Queen Blue Bees" : null;

        private static Entity NearestHive(Entity host, double range)
        {
            Entity best = null;
            var bd = range;
            foreach (var e in host.World.Enemies.Values)
            {
                if (FightShots.Gone(e) || e.ObjectDesc.IdName != "EH Mini Hive")
                    continue;
                var d = e.DistTo(host);
                if (d <= bd)
                {
                    bd = d;
                    best = e;
                }
            }
            foreach (var e in host.World.StaticObjects.Values)
            {
                if (FightShots.Gone(e) || e.ObjectDesc.IdName != "EH Fake Hive")
                    continue;
                var d = e.DistTo(host);
                if (d <= bd)
                {
                    bd = d;
                    best = e;
                }
            }
            return best;
        }

        private bool Rage(Entity host, Bee b, int dt)
        {
            var t = b.Ms - b.RageMs;
            var size = Math.Min(118, 100 + 2 * (t / 200));
            if (host.Size < size)
                host.Size = size;
            if (b.Hive == null)
            {
                if (t >= 1600)
                    b.RageMs = -1;
                return false;
            }
            NestFire.Toward(host, dt, b.Hive.X, b.Hive.Y, FlySpeed);
            var live = b.Hive.ObjectDesc.IdName == "EH Mini Hive" && !FightShots.Gone(b.Hive);
            while (b.Healed < HealSteps.Length && t >= 1400 + 200 * b.Healed)
                NestFire.Heal(host, (int)(HealSteps[b.Healed++] * (live ? LiveNestHeal : 1)));
            if (b.Healed < HealSteps.Length)
                return true;
            b.RageMs = -1;
            b.Hive = null;
            ToStage(host, b, Stage.Chase);
            return false;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var b = new Bee();
            state = b;
            ToStage(host, b, Stage.Idle);
            b.StageMs = -b.Phase;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Bee b || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            b.Ms += dt;
            b.StageMs += dt;
            if (b.InvulnerableUntil > 0 && b.Ms >= b.InvulnerableUntil)
            {
                b.InvulnerableUntil = 0;
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (!b.Raged && NestFire.Share(host) <= 0.30)
            {
                b.Raged = true;
                b.RageMs = b.Ms;
                NestFire.Flash(host, 0xff0000, 0.3, 6);
                NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                NestFire.On(host, ConditionEffectIndex.Armored, true);
                b.InvulnerableUntil = b.Ms + 2000;
                for (var i = 0; i < 3; i++)
                    NestFire.Make(host.World, Killer, host.X, host.Y);
                b.Hive = NearestHive(host, RageReach);
                if (b.Hive != null)
                    b.InvulnerableUntil = b.Ms + 1400 + 200 * HealSteps.Length;
            }
            if (b.Raged && b.RageMs >= 0 && Rage(host, b, dt))
                return;
            var player = NestFire.Nearest(host, 12);
            switch (b.Stage)
            {
                case Stage.Idle:
                    if (NestFire.Nearest(host, 10) != null || NestFire.Share(host) < 1)
                    {
                        ToStage(host, b, Stage.Opening);
                        b.StageMs = -b.Phase;
                    }
                    break;
                case Stage.Opening:
                    Hunt(host, b, player, dt);
                    if (b.StageMs >= 2000)
                        ToStage(host, b, Stage.Spiral);
                    break;
                case Stage.Spiral:
                    if (b.StageMs >= 4000)
                        ToStage(host, b, Stage.Chase);
                    break;
                case Stage.Chase:
                    Hunt(host, b, player, dt);
                    if (b.StageMs >= 6000)
                        ToStage(host, b, player == null ? Stage.Idle : Stage.Opening);
                    break;
            }
            if (b.Stage != Stage.Idle)
            {
                b.Breed?.Run(b.Ms);
                b.Enraged?.Run(b.Ms);
            }
            for (var i = 0; i < b.Rhythms.Count; i++)
                b.Rhythms[i].Run(b.StageMs);
        }

        private static void Hunt(Entity host, Bee b, Entity player, int dt)
        {
            if (player == null)
                return;
            double dx = host.X - player.X, dy = host.Y - player.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (b.Ms < b.LungeUntil)
            {
                NestFire.Toward(host, dt, player.X, player.Y, LungeSpeed);
                return;
            }
            if (d <= LungeReach && d > 1 && b.Ms >= b.LungeAt)
            {
                b.LungeUntil = b.Ms + LungeMs;
                b.LungeAt = b.Ms + LungeEvery;
                NestFire.Toward(host, dt, player.X, player.Y, LungeSpeed);
                return;
            }
            var speed = b.Raged ? 5.1 : ChaseSpeed;
            if (d > CloseIn)
            {
                NestFire.Toward(host, dt, player.X, player.Y, speed);
                return;
            }
            var a = Math.Atan2(dy, dx) + speed * dt / 1000.0 / CloseIn;
            NestFire.Toward(host, dt, player.X + Math.Cos(a) * CloseIn, player.Y + Math.Sin(a) * CloseIn, speed);
        }

        private void ToStage(Entity host, Bee b, Stage stage)
        {
            b.Stage = stage;
            b.StageMs = 0;
            b.Rhythms.Clear();
            if (!b.Raged)
                NestFire.On(host, ConditionEffectIndex.Armored, stage == Stage.Spiral);
            int ring = _color == 'Y' ? 5 : 4, big = 1, small = 0, ball = 2, glaive = 3;
            switch (stage)
            {
                case Stage.Idle:
                    b.Rhythms.Add(new NestRhythm(0, 2000, n => NestFire.Fan(host, glaive, 270 + 150, 6, 60)));
                    break;
                case Stage.Opening:
                    if (b.Breed == null)
                    {
                        var killer = Killer;
                        var angry = Angry;
                        b.Breed = new NestRhythm(b.Ms + b.Phase + 5000, 5000, n => NestFire.Make(host.World, killer, host.X, host.Y));
                        if (angry != null)
                            b.Enraged = new NestRhythm(b.Ms + b.Phase + 6000, 6000, n =>
                            {
                                for (var i = 0; i < 2; i++)
                                    NestFire.Make(host.World, angry, host.X, host.Y);
                            });
                    }
                    b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, big, 2, _color == 'Y' ? 15 : 20, 14)));
                    b.Rhythms.Add(new NestRhythm(200, 900, n => NestFire.Fan(host, ring, 282 + 168, 15, 24)));
                    break;
                case Stage.Spiral:
                    b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, glaive, (n < 2 ? 240 + 20 * n : 280 + 20 * ((n - 2) % 6)) + 120, 3, 120)));
                    b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, small, 3, 90, 14)));
                    b.Rhythms.Add(new NestRhythm(0, 1000, n =>
                    {
                        for (var i = 0; i < 3; i++)
                            NestFire.Make(host.World, "EH Small Bees", host.X, host.Y);
                    }));
                    break;
                case Stage.Chase:
                    if (_color == 'R')
                    {
                        double[] firsts = { 180, 180, 210, 210, 240, 240 };
                        b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, ball, firsts[n % 6] + 135, 4, 90)));
                        b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, small, 3, 20, 14)));
                    }
                    else if (_color == 'B')
                    {
                        b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, ball, 180 + 15 * (n % 4) + 150, 6, 60)));
                        b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, big, 3, 70, 14)));
                    }
                    else
                    {
                        b.Rhythms.Add(new NestRhythm(0, 1600, n => NestFire.Aimed(host, small, 3, 45, 14)));
                        b.Rhythms.Add(new NestRhythm(400, 2000, n => NestFire.Aimed(host, big, 2, 15, 14)));
                        b.Rhythms.Add(new NestRhythm(4000, 0, n =>
                        {
                            NestFire.Aimed(host, big, 3, 90, 14);
                            NestFire.Fan(host, 4, 270 + 172.5, 16, 22.5);
                            NestFire.Aimed(host, small, 3, 12, 14);
                        }));
                    }
                    break;
            }
        }
    }

    // heals `amount` once as its health first falls to each of `shares`
    internal class NestSelfHeal : Behavior
    {
        private readonly int _amount;
        private readonly double[] _shares;

        public NestSelfHeal(int amount, params double[] shares)
        {
            _amount = amount;
            _shares = shares;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var done = (int)state;
            if (done >= _shares.Length || NestFire.Share(host) > _shares[done])
                return;
            NestFire.Heal(host, _amount);
            state = done + 1;
        }
    }

    // A newborn's hop: held where it appeared for `waitMs`, then `hopMs` at `speed` tiles a second
    // out from the spot, those born together fanning out round it; nothing more after `holdMs`.
    internal class NestScatter : Behavior
    {
        private static long _litterTick = -1;
        private static readonly Dictionary<long, double[]> Litters = new Dictionary<long, double[]>();
        private readonly int _waitMs, _hopMs, _holdMs;
        private readonly double _speed;

        private sealed class Hop
        {
            public int Ms;
            public double Dx, Dy;
            public float X, Y;
        }

        public NestScatter(int waitMs, int hopMs, double speed, int holdMs)
        {
            _waitMs = waitMs;
            _hopMs = hopMs;
            _speed = speed;
            _holdMs = holdMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            double a;
            lock (Litters)
            {
                if (_litterTick != time.TickCount)
                {
                    Litters.Clear();
                    _litterTick = time.TickCount;
                }
                var spot = (long)Math.Round(host.X * 4) << 32 | (uint)(int)Math.Round(host.Y * 4);
                if (!Litters.TryGetValue(spot, out var l))
                    Litters[spot] = l = new[] { 0, NestFire.Rand.NextDouble() * 2 * Math.PI };
                a = l[1] + l[0]++ * 137.508 * Math.PI / 180;
            }
            state = new Hop { Dx = Math.Cos(a), Dy = Math.Sin(a), X = host.X, Y = host.Y };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Hop h || h.Ms >= _holdMs)
                return;
            var from = h.Ms;
            h.Ms += time.ElapsedMsDelta;
            if (host.X != h.X || host.Y != h.Y)
                host.Move(h.X, h.Y);
            var ms = Math.Min(h.Ms, _waitMs + _hopMs) - Math.Max(from, _waitMs);
            if (ms <= 0)
                return;
            var step = _speed * ms / 1000.0;
            host.ValidateAndMove((float)(host.X + h.Dx * step), (float)(host.Y + h.Dy * step));
            h.X = host.X;
            h.Y = host.Y;
        }
    }

    // while a player is within `range`: every `everyMs`, `min` to `max` of one of `names`, so long
    // as fewer than `cap` of that kind are within 8 tiles
    internal class NestBrood : Behavior
    {
        private readonly string[] _names;
        private readonly int _min, _max, _everyMs, _cap;
        private readonly double _range;

        public NestBrood(int min, int max, int everyMs, double range, int cap, params string[] names)
        {
            _names = names;
            _min = min;
            _max = max;
            _everyMs = everyMs;
            _range = range;
            _cap = cap;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (int)state + time.ElapsedMsDelta;
            if (NestFire.Nearest(host, _range) == null)
            {
                state = 0;
                return;
            }
            if (ms < _everyMs)
            {
                state = ms;
                return;
            }
            state = ms - _everyMs;
            var name = _names[NestFire.Rand.Next(_names.Length)];
            var near = FightShots.Near(host, name, 8).Count;
            var n = NestFire.Rand.Next(_min, _max + 1);
            for (var i = 0; i < n && near + i < _cap; i++)
                NestFire.Make(host.World, name, host.X, host.Y);
        }
    }

    // `amount` healed evenly over `ms`
    internal sealed class NestHealOver
    {
        private readonly int _amount, _ms;
        private int _done, _elapsed;

        public NestHealOver(int amount, int ms)
        {
            _amount = amount;
            _ms = ms;
        }

        public bool Step(Entity host, int tickMs)
        {
            _elapsed = Math.Min(_ms, _elapsed + tickMs);
            var due = (int)((long)_amount * _elapsed / _ms);
            if (due > _done)
            {
                NestFire.Heal(host, due - _done);
                _done = due;
            }
            return _elapsed >= _ms;
        }
    }
}
