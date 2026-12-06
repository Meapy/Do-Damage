using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Rebirth (his finale, after the last keeper): he rises again, a fifth of his health back,
    // and everyone on the dais is Silenced. Then, round and round, about eighteen seconds each:
    // - his power escaping him: from where he stands in the middle, cracks run out across the dais,
    //   each square red, flashing twice, then cyan (it slows) or lime (it breaks armour) for a
    //   moment, hurting whoever is on it: spokes turning a little each time, or spiral arms; and
    //   slow rings of his orbs between;
    // - the chase: three times a scarab's ring under someone, then he gathers himself to jump (out
    //   of reach), his shadow following them to where he'll land, fixed a moment before he does; he
    //   lands in a ring of shots with gaps (the third, two rings and narrower gaps), stands a
    //   second, then runs after them, a little slower than they are, scorching the floor behind him
    //   (it burns, two seconds); someone else each jump where there's more than one;
    // - rolling the sun: the sun he rolls, out on its own, rolling across the dais in arcs and
    //   off its edge, leaving the floor behind it void a while, and he follows it. It flares six
    //   ways, turning each time: the flares stop, point at the nearest player, then fly at them;
    //   and it drops embers that burst a little later where it's been. After three bounces it rolls
    //   to the middle and falls in on itself: rings of shots in from the dais's edge, then a burst
    //   out.
    // All through, as the Mysterious One fought his last in the Black Between: fans of flame aimed at
    // someone, a slow ring of orbs turning, and stars falling under people (marked, then bursting);
    // and his two flames (FlamePair) circling the dais's rim, opposite ways, Djet's sending slow
    // fans of shards in across it and Neheh's throwing flames at the nearest, both bursting where
    // they cross.
    // Down to 15%, Dawn: he goes back to the middle; for three seconds all of the dais but a circle
    // of light round him flashes, the circle's edge marked, and nothing new is fired, so everyone
    // can come in, his flames closing in to circle just outside the light; then the dark takes the
    // rest (it burns), the Silence lifts, and his cracks run out at their fastest, cyan and lime by
    // turns, his flames firing in from the dark, down to the end (HpLessTransition beside it).
    // When it's over, every square he changed is put back. Past four minutes of it he loses
    // patience: everything comes a quarter sooner.
    internal class Rebirth : Behavior
    {
        private enum Part { Words, Escape, Chase, Sun, Dawn }

        private const int WordsMs = 3000, PartMs = 18000, RageMs = 240000;
        private const double Heal = 0.2, DawnAt = 0.15;
        private const string Red = "Duat Dais Danger", CyanTile = "Duat Light Cyan", LimeTile = "Duat Light Lime", Warning = "Duat Lake Warning";
        private const string VoidTile = "Duat Void", Scorch = "Duat Dais Fire", SunId = "Sun of Khepri";
        // a crack's square: red, dark, red, then his colour (when it hurts), then back
        private static readonly int[] CrackSteps = { 300, 450, 750, 1350 };
        private static readonly int[] DawnSteps = { 200, 300, 500, 1000 };
        private const int CrackDamage = 200, SlowMs = 2500, BrokenMs = 3000;
        private const int WaveEvery = 2600, DawnWaveEvery = 1300, RingEvery = 1500, DawnRingEvery = 1200;
        private const float LightR = 7f;
        // Dawn's warning: the dark-to-be flashing, the light's edge marked
        private const int DawnWarnMs = 3000;
        // all through (the Black Between's last fight): a fan aimed at someone, a slow ring
        // turning, stars falling under people
        private const int FanEvery = 1000, DawnFanEvery = 900, FanShots = 5, EclipseEvery = 2400, EclipseShots = 10;
        private const int FallEvery = 2000, DawnFallEvery = 1600, FallWarnMs = 1400, FallDamage = 300;
        private const float FallR = 1.5f;
        // the chase: the mark, gathering to jump (the landing fixed LockMs before), the leap, the
        // pause, the run
        private const int MarkMs = 1000, ChargeMs = 1300, LockMs = 400, LeapMs = 300, StillMs = 1000, RunMs = 3500;
        private const int LandDamage = 350, ContactDamage = 300, ScorchMs = 2000;
        private const double RunShare = 0.85;
        // the sun
        private const float SunSpeed = 4f, Follow = 5f, SunReach = 1.2f;
        private const int FlareEvery = 1600, EmberEvery = 2200, EmberWarnMs = 2500, EmberDamage = 320, BurntMs = 4000, Bounces = 3;
        private const float EmberR = 2f;
        // his projectiles (BehaviorDb.Duat.cs, tools/build_duat.py): 3 a shard hanging (harmless, an
        // arrow), 4 a shard's first leg (five tiles), 16 the flare going on at a player, 17 the slow
        // rings, 18 and 19 the landing's rings, 20 the shots falling in, 21 the burst
        private const int Waiting = 3, FirstLeg = 4, Flare = 16, RingShot = 17, Land1 = 18, Land2 = 19, Inward = 20, Burst = 21;
        // 5 the fans' fast flames, 10 the slow ring's orbs
        private const int FanShot = 5, EclipseShot = 10;
        private const float FirstLegTiles = 4.98f;
        private const int FirstLegMs = 830, WaitingMs = 700;
        // his flames: round the rim RimIn inside its edge, at Dawn DawnOut outside the light,
        // turning so many radians a second; Djet's fans of slow shards in across the dais every
        // DjetEvery, Neheh's at the nearest every NehehEvery; where they cross, rings of CrossShots
        private const float RimIn = 2.5f, DawnOut = 1.8f;
        private const double RimTurn = 0.33, DawnTurn = 0.55, DjetInc = 14 * Math.PI / 180, NehehInc = 10 * Math.PI / 180;
        private const int DjetEvery = 2400, DawnDjetEvery = 2000, DjetShots = 5, DawnDjetShots = 3, NehehEvery = 1500, DawnNehehEvery = 1700,
            NehehShots = 3, CrossShots = 10;

        private class Crack { public int X, Y, At, Shown = -1; public bool Lime; public readonly HashSet<int> Hit = new(); }

        private class S
        {
            public Part Part = Part.Words;
            public int Ms, Clock, SilenceCool, RingCool = 800, WaveCool = 600, Waves, Rings;
            public double Spin;
            public bool Raged, DawnLime;
            public int FanCool = 1500, EclipseCool = 1000, FallCool = 2500, Fans, DawnWarn = -1, DawnFlash;
            public double EclipseA;
            public bool DawnLit;
            public readonly DaisFloor Floor = new();
            public readonly List<Crack> Cracks = new();
            // the chase
            public int Jump, Step, StepMs, LastTarget = -1, ContactCool;
            public Player Target;
            public float FromX, FromY, LandX, LandY;
            public readonly Dictionary<(int X, int Y), int> Scorched = new();
            // the sun
            public Entity Sun;
            public float VX, VY;
            public double Curve, FlareA;
            public int Bounced, FlareCool = 1000, EmberCool = 1500, ImplodeMs = -1;
            public readonly Dictionary<(int X, int Y), int> Burnt = new();
            // his flames
            public FlamePair Pair;
            public int DjetCool = 2000, NehehCool = 2600;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S();
            state = s;
            if (host is not Enemy k || host.World == null)
                return;
            // he rises again
            k.Health = Math.Min(k.MaxHealth, k.Health + (int)(k.MaxHealth * Heal));
            k.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, WordsMs));
            DuatUtil.Flash(k, 0xFFFFFFFF);
            DuatUtil.Blast(k.World, k, 10, DuatUtil.Gold);
            DuatUtil.Say(k.World, k, DuatUtil.Kheperu, "Did you think the sun stays down? Every night it is swallowed. Every dawn it rises.");
            s.Pair = FlamePair.Loose(k);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s && host.World != null)
            {
                Clear(host, s);
                s.Pair?.Gone(host);
            }
            state = null;
        }

        // whatever the part left: the sun, the floor
        private static void Clear(Entity host, S s)
        {
            if (s.Sun?.World != null)
                s.Sun.World.LeaveWorld(s.Sun);
            s.Sun = null;
            s.Cracks.Clear();
            s.Scorched.Clear();
            s.Burnt.Clear();
            s.ImplodeMs = -1;
            s.Floor.Restore(host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || host is not Enemy k)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            s.Clock += dt;
            if (!s.Raged && s.Clock >= RageMs)
            {
                s.Raged = true;
                DuatUtil.Say(world, host, DuatUtil.Kheperu, "Enough. I have waited ages for you; I will not wait for this.");
            }
            if (s.Part != Part.Dawn && (s.SilenceCool -= dt) <= 0)
            {
                s.SilenceCool = 500;
                DaisFloor.Silence(world, 1200);
            }
            // down to 15%: Dawn
            if (s.Part != Part.Dawn && s.Part != Part.Words && k.Health <= k.MaxHealth * DawnAt)
            {
                Dawn(host, s);
                return;
            }
            Cracks(host, s);
            Volleys(host, s, dt);
            Flames(host, s, dt);

            switch (s.Part)
            {
                case Part.Words:
                    if (s.Ms >= WordsMs)
                        Next(host, s, Part.Escape);
                    break;

                case Part.Escape:
                    Rings(host, s, dt, RingEvery);
                    if ((s.WaveCool -= dt) <= 0)
                    {
                        s.WaveCool = Cool(s, WaveEvery);
                        Wave(host, s);
                    }
                    if (s.Ms >= PartMs && s.Cracks.Count == 0)
                        Next(host, s, Part.Chase);
                    break;

                case Part.Chase:
                    Chase(host, s, dt);
                    break;

                case Part.Sun:
                    Sun(host, s, dt);
                    break;

                case Part.Dawn:
                    if (s.DawnWarn >= 0)
                    {
                        DawnWarning(host, s, dt);
                        break;
                    }
                    Rings(host, s, dt, DawnRingEvery);
                    if ((s.WaveCool -= dt) <= 0)
                    {
                        s.WaveCool = Cool(s, DawnWaveEvery);
                        s.DawnLime = !s.DawnLime;
                        Spokes(s, 6, s.DawnLime, s.DawnLime, 30, LightR);
                        s.Spin += 15 * Math.PI / 180;
                    }
                    break;
            }
        }

        private static int Cool(S s, int ms) => s.Raged ? ms * 3 / 4 : ms;

        private void Next(Entity host, S s, Part part)
        {
            Clear(host, s);
            s.Part = part;
            s.Ms = 0;
            s.WaveCool = 600;
            s.Jump = 0;
            s.Step = 0;
            s.StepMs = 0;
            s.Bounced = 0;
            switch (part)
            {
                case Part.Escape:
                    if (host.DistTo(DuatLayout.CentreX, DuatLayout.CentreY) > 0.5f)
                        Strike.Glide(host, new Position(DuatLayout.CentreX, DuatLayout.CentreY), 800, () => { });
                    DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "My power will not stay in me. Mind where it runs.");
                    break;
                case Part.Chase:
                    DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "Run, little things. The scarab does not tire.");
                    break;
                case Part.Sun:
                    Roll(host, s);
                    DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "Every day I roll the sun across the sky. Today, across you.");
                    break;
            }
        }

        // ---- his power escaping him: the cracks ----

        // slow rings of his orbs out of him, turning
        private static void Rings(Entity host, S s, int dt, int every)
        {
            if ((s.RingCool -= dt) > 0)
                return;
            s.RingCool = Cool(s, every);
            const int n = 12;
            Strike.Fire(host, RingShot, s.Rings++ * 0.21, n, Math.PI * 2 / n);
        }

        // the next pattern of cracks: four spokes, spiral arms, eight spokes, and round again
        private static void Wave(Entity host, S s)
        {
            var reach = DuatLayout.Platform(DuatLayout.Dais).R - 0.5f;
            switch (s.Waves++ % 3)
            {
                case 0:
                case 2:
                    Spokes(s, s.Waves % 3 == 1 ? 4 : 8, false, true, 40, reach);
                    s.Spin += 11 * Math.PI / 180;
                    break;
                default:
                    Spiral(s, reach);
                    break;
            }
        }

        // straight lines out of him, cyan and lime by turns (or all of `lime` when not `mixed`), the
        // crack running `msPerTile` out
        private static void Spokes(S s, int n, bool lime, bool mixed, int msPerTile, float reach)
        {
            var seen = new HashSet<(int, int)>();
            for (var k = 0; k < n; k++)
            {
                var a = s.Spin + k * Math.PI * 2 / n;
                for (var r = 1.5f; r <= reach; r += 0.45f)
                    Add(s, seen, a, r, mixed ? k % 2 == 1 : lime, (int)(r * msPerTile));
            }
        }

        // an arm curling out from him, its colour changing every few tiles
        private static void Spiral(S s, float reach)
        {
            var seen = new HashSet<(int, int)>();
            var arms = 2;
            for (var arm = 0; arm < arms; arm++)
                for (var r = 1.5f; r <= reach; r += 0.3f)
                    Add(s, seen, s.Spin + arm * Math.PI + r * 0.33, r, (int)(r / 3) % 2 == arm, (int)(r * 45));
            s.Spin += 23 * Math.PI / 180;
        }

        private static void Add(S s, HashSet<(int, int)> seen, double a, float r, bool lime, int delay)
        {
            var (x, y) = ((int)Math.Floor(DuatLayout.CentreX + Math.Cos(a) * r), (int)Math.Floor(DuatLayout.CentreY + Math.Sin(a) * r));
            if (DaisFloor.Far(x, y) > DuatLayout.Platform(DuatLayout.Dais).R || !seen.Add((x, y)))
                return;
            s.Cracks.Add(new Crack { X = x, Y = y, At = s.Clock + delay, Lime = lime });
        }

        // every crack on its way: red, dark, red, his colour (whoever is on it is hurt, once), back
        private void Cracks(Entity host, S s)
        {
            if (s.Cracks.Count == 0)
                return;
            var steps = s.Part == Part.Dawn ? DawnSteps : CrackSteps;
            var paint = new Dictionary<ushort, List<(int, int)>>();
            var world = host.World;
            var on = DuatUtil.Living(world).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
            var red = DaisFloor.Ground(host, Red);
            foreach (var c in s.Cracks)
            {
                var e = s.Clock - c.At;
                if (e < 0)
                    continue;
                var step = 0;
                while (step < steps.Length && e >= steps[step])
                    step++;
                if (step != c.Shown)
                {
                    c.Shown = step;
                    var ground = step switch
                    {
                        0 or 2 => red,
                        3 => DaisFloor.Ground(host, c.Lime ? LimeTile : CyanTile),
                        _ => (ushort)0,
                    };
                    if (!paint.TryGetValue(ground, out var list))
                        paint[ground] = list = new List<(int, int)>();
                    list.Add((c.X, c.Y));
                }
                if (step == 3)
                    foreach (var p in on)
                        if ((int)p.X == c.X && (int)p.Y == c.Y && c.Hit.Add(p.Id))
                            Struck(host, p, c.Lime);
            }
            foreach (var (ground, list) in paint)
                s.Floor.Paint(host, list, ground);
            s.Cracks.RemoveAll(c => c.Shown >= steps.Length);
        }

        // a crack's hurt: cyan slows, lime breaks armour
        private static void Struck(Entity host, Player p, bool lime)
        {
            DuatUtil.Hurt(p, (int)(CrackDamage * ((host as Enemy)?.DamageScale ?? 1)), host);
            if (p.HasConditionEffect(ConditionEffectIndex.Invincible) || p.HasConditionEffect(ConditionEffectIndex.Stasis))
                return;
            p.ApplyConditionEffect(lime
                ? new ConditionEffect(ConditionEffectIndex.ArmorBroken, BrokenMs)
                : new ConditionEffect(ConditionEffectIndex.Slowed, SlowMs));
        }

        // ---- the chase ----

        private void Chase(Entity host, S s, int dt)
        {
            var world = host.World;
            s.StepMs += dt;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            Unscorch(host, s, dt);
            if (s.Target != null && (s.Target.World != world || s.Target.Health <= 0))
                s.Target = null;
            switch (s.Step)
            {
                case 0:
                    // someone marked: a scarab's ring under them
                    if (s.StepMs == dt || s.Target == null)
                    {
                        s.Target = Pick(host, s);
                        if (s.Target == null)
                            return;
                        s.LastTarget = s.Target.Id;
                    }
                    if (s.StepMs / 250 != (s.StepMs - dt) / 250 || s.StepMs == dt)
                    {
                        var at = new Position(s.Target.X, s.Target.Y);
                        Strike.Mark(host, at, 1.1, 300, DuatUtil.Gold, KeeperMark.Ring);
                        Strike.Mark(host, at, 0.6, 300, DuatUtil.Lime, KeeperMark.Tint);
                    }
                    if (s.StepMs >= MarkMs)
                        Go(s, 1);
                    break;
                case 1:
                    // he gathers himself, out of reach; his shadow follows them, fixed a moment before
                    host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 300));
                    if (s.StepMs / 400 != (s.StepMs - dt) / 400 || s.StepMs == dt)
                        DuatUtil.Flash(host, s.Jump == 2 ? 0xFFFFFFFF : DuatUtil.Gold);
                    var locked = s.StepMs >= ChargeMs - LockMs;
                    if (!locked && s.Target != null)
                    {
                        (s.LandX, s.LandY) = Inside(s.Target.X, s.Target.Y, dais.R - 1.5f);
                        if (s.StepMs / 200 != (s.StepMs - dt) / 200 || s.StepMs == dt)
                            Strike.Mark(host, new Position(s.LandX, s.LandY), 1.8, 250, 0xFF141024, KeeperMark.Tint);
                    }
                    else if (locked && s.StepMs - dt < ChargeMs - LockMs)
                        Strike.Mark(host, new Position(s.LandX, s.LandY), 1.8, LockMs + LeapMs, 0xFFE04A1A);
                    if (s.StepMs >= ChargeMs)
                    {
                        (s.FromX, s.FromY) = (host.X, host.Y);
                        Go(s, 2);
                    }
                    break;
                case 2:
                {
                    host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 200));
                    var t = Math.Min(1f, s.StepMs / (float)LeapMs);
                    host.Move(s.FromX + (s.LandX - s.FromX) * t, s.FromY + (s.LandY - s.FromY) * t);
                    if (t >= 1)
                    {
                        Landing(host, s);
                        Go(s, 3);
                    }
                    break;
                }
                case 3:
                    // he stands a second: hit him now
                    if (s.StepMs >= StillMs)
                    {
                        if (s.Jump == 2)
                        {
                            Next(host, s, Part.Sun);
                            return;
                        }
                        Go(s, 4);
                    }
                    break;
                case 4:
                    Run(host, s, dt, dais);
                    if (s.StepMs >= RunMs)
                    {
                        s.Jump++;
                        Go(s, 0);
                    }
                    break;
            }
        }

        private static void Go(S s, int step)
        {
            s.Step = step;
            s.StepMs = 0;
        }

        // someone on the dais, not the last one marked where there's anyone else
        private static Player Pick(Entity host, S s)
        {
            var on = DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
            if (on.Count == 0)
                return null;
            var others = on.Where(p => p.Id != s.LastTarget).ToList();
            var from = others.Count > 0 ? others : on;
            return from[Random.Next(from.Count)];
        }

        private static (float X, float Y) Inside(float x, float y, float r)
        {
            var (dx, dy) = (x - DuatLayout.CentreX, y - DuatLayout.CentreY);
            var d = MathF.Sqrt(dx * dx + dy * dy);
            return d <= r ? (x, y) : (DuatLayout.CentreX + dx / d * r, DuatLayout.CentreY + dy / d * r);
        }

        // he lands: whoever is under him is crushed, and a ring of shots with gaps goes out (the
        // third jump, two rings, the gaps narrower)
        private static void Landing(Entity host, S s)
        {
            var world = host.World;
            var at = new Position(host.X, host.Y);
            world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
            Strike.Land(world, host, at, 1.6, LandDamage, DuatUtil.Gold);
            var big = s.Jump == 2;
            Gapped(host, Land1, 24, 3, big ? 1 : 2, Random.NextDouble() * Math.PI * 2);
            if (big)
                Gapped(host, Land2, 24, 3, 1, Random.NextDouble() * Math.PI * 2);
        }

        // a ring of `n` shots with `gaps` gaps `width` shots wide, evenly round
        private static void Gapped(Entity host, int index, int n, int gaps, int width, double from)
        {
            var inc = Math.PI * 2 / n;
            var arc = n / gaps - width;
            for (var g = 0; g < gaps; g++)
            {
                var start = from + g * (n / gaps) * inc;
                Strike.Fire(host, index, start + (arc - 1) * inc / 2, arc, inc);
            }
        }

        // after them, a little slower than they are, scorching the floor behind; whoever he runs
        // into is hurt
        private static void Run(Entity host, S s, int dt, (string Name, float X, float Y, float R, int Floor) dais)
        {
            var world = host.World;
            if (s.Target == null)
                s.Target = Pick(host, s);
            if (s.Target == null)
                return;
            // a player's speed in tiles a second (Player.GetMoveSpeed's range: 4 to 9.6)
            var spd = Math.Min(75, Math.Max(0, s.Target.Stats[4]));
            var speed = (float)((4 + 5.6 * spd / 75) * RunShare);
            var (dx, dy) = (s.Target.X - host.X, s.Target.Y - host.Y);
            var far = MathF.Sqrt(dx * dx + dy * dy);
            if (far > 0.3f)
            {
                var step = Math.Min(far, speed * dt / 1000f);
                var (nx, ny) = Inside(host.X + dx / far * step, host.Y + dy / far * step, dais.R - 1.5f);
                host.Move(nx, ny);
            }
            var sq = ((int)host.X, (int)host.Y);
            if (!s.Scorched.ContainsKey(sq))
                s.Floor.Paint(host, new[] { sq }, DaisFloor.Ground(host, Scorch));
            s.Scorched[sq] = ScorchMs;
            if ((s.ContactCool -= dt) <= 0)
                foreach (var p in DuatUtil.Living(world))
                    if (p.DistTo(host.X, host.Y) <= 1.0f)
                    {
                        DuatUtil.Hurt(p, (int)(ContactDamage * ((host as Enemy)?.DamageScale ?? 1)), host);
                        s.ContactCool = 1000;
                    }
        }

        private static void Unscorch(Entity host, S s, int dt)
        {
            var back = new List<(int, int)>();
            foreach (var sq in s.Scorched.Keys.ToList())
                if ((s.Scorched[sq] -= dt) <= 0)
                {
                    s.Scorched.Remove(sq);
                    back.Add(sq);
                }
            if (back.Count > 0)
                s.Floor.Paint(host, back, 0);
        }

        // ---- rolling the sun ----

        private static void Roll(Entity host, S s)
        {
            var world = host.World;
            var a = Random.NextDouble() * Math.PI * 2;
            s.Sun = world.CreateNewEntity(SunId, host.X + (float)Math.Cos(a) * 2, host.Y + (float)Math.Sin(a) * 2, DuatLayout.DaisHeight);
            (s.VX, s.VY) = ((float)Math.Cos(a) * SunSpeed, (float)Math.Sin(a) * SunSpeed);
            s.Curve = (Random.Next(2) == 0 ? 1 : -1) * 28 * Math.PI / 180;
            s.FlareCool = 1000;
            s.EmberCool = 1500;
            if (s.Sun != null)
                DuatUtil.Blast(world, s.Sun, 3, DuatUtil.Gold);
        }

        private void Sun(Entity host, S s, int dt)
        {
            var world = host.World;
            var sun = s.Sun;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            Unburn(host, s, dt);
            if (sun?.World != world)
            {
                Next(host, s, Part.Escape);
                return;
            }
            if (s.ImplodeMs >= 0)
            {
                Implode(host, s, dt);
                return;
            }
            // it rolls in an arc, and off the dais's edge
            var turn = s.Curve * dt / 1000;
            (s.VX, s.VY) = ((float)(s.VX * Math.Cos(turn) - s.VY * Math.Sin(turn)), (float)(s.VX * Math.Sin(turn) + s.VY * Math.Cos(turn)));
            var (nx, ny) = (sun.X + s.VX * dt / 1000f, sun.Y + s.VY * dt / 1000f);
            var (ox, oy) = (nx - dais.X, ny - dais.Y);
            var far = MathF.Sqrt(ox * ox + oy * oy);
            if (far > dais.R - 2f)
            {
                var (ux, uy) = (ox / far, oy / far);
                var dot = s.VX * ux + s.VY * uy;
                if (dot > 0)
                {
                    (s.VX, s.VY) = (s.VX - 2 * dot * ux, s.VY - 2 * dot * uy);
                    s.Curve = -s.Curve;
                    s.Bounced++;
                    DuatUtil.Blast(world, sun, 2, DuatUtil.Gold);
                }
                (nx, ny) = (dais.X + ux * (dais.R - 2f), dais.Y + uy * (dais.R - 2f));
            }
            sun.Move(nx, ny);
            // the floor behind it goes to void a while
            var burn = new List<(int, int)>();
            for (var y = (int)(ny - SunReach); y <= (int)(ny + SunReach); y++)
                for (var x = (int)(nx - SunReach); x <= (int)(nx + SunReach); x++)
                    if ((x + 0.5f - nx) * (x + 0.5f - nx) + (y + 0.5f - ny) * (y + 0.5f - ny) <= SunReach * SunReach && DaisFloor.Far(x, y) <= dais.R)
                    {
                        if (!s.Burnt.ContainsKey((x, y)))
                            burn.Add((x, y));
                        s.Burnt[(x, y)] = BurntMs;
                    }
            if (burn.Count > 0)
                s.Floor.Paint(host, burn, DaisFloor.Ground(host, VoidTile));
            // he follows behind it
            var speed = MathF.Sqrt(s.VX * s.VX + s.VY * s.VY);
            var (bx, by) = Inside(nx - s.VX / speed * 3, ny - s.VY / speed * 3, dais.R - 1.5f);
            var (dx, dy) = (bx - host.X, by - host.Y);
            var d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > 0.2f)
            {
                var step = Math.Min(d, Follow * dt / 1000f);
                host.Move(host.X + dx / d * step, host.Y + dy / d * step);
            }
            // flares that stop, point and go on at someone; embers that burst where it's been
            if ((s.FlareCool -= dt) <= 0)
            {
                s.FlareCool = Cool(s, FlareEvery);
                Flares(host, s, sun);
            }
            if ((s.EmberCool -= dt) <= 0)
            {
                s.EmberCool = Cool(s, EmberEvery);
                Ember(host, new Position(sun.X, sun.Y));
            }
            if (s.Bounced >= Bounces || s.Ms >= PartMs)
            {
                s.ImplodeMs = 0;
                Strike.Glide(sun, new Position(dais.X, dais.Y), 1200, () => { });
                DuatUtil.Say(world, host, DuatUtil.Kheperu, "And at dusk, it is swallowed.");
            }
        }

        // six flares, turning each time: a shard's first leg out of the sun, then it hangs, an
        // arrow pointing at the nearest player, then goes on at them
        private static void Flares(Entity host, S s, Entity sun)
        {
            var world = host.World;
            s.FlareA += 15 * Math.PI / 180;
            for (var i = 0; i < 6; i++)
            {
                var a = s.FlareA + i * Math.PI / 3;
                var (sx, sy) = (sun.X, sun.Y);
                Strike.FireFrom(host, sx, sy, FirstLeg, a);
                var (ex, ey) = (sx + (float)Math.Cos(a) * FirstLegTiles, sy + (float)Math.Sin(a) * FirstLegTiles);
                world.StartNewTimer(FirstLegMs, (w, t) =>
                {
                    if (host.World != w)
                        return;
                    var p = DuatUtil.Living(w).Where(q => DuatLayout.OnPlatform(q, DuatLayout.Dais, 1)).OrderBy(q => q.DistTo(ex, ey)).FirstOrDefault();
                    var aim = p == null ? a : Math.Atan2(p.Y - ey, p.X - ex);
                    Strike.FireFrom(host, ex, ey, Waiting, aim);
                    w.StartNewTimer(WaitingMs, (w2, t2) =>
                    {
                        if (host.World == w2)
                            Strike.FireFrom(host, ex, ey, Flare, aim);
                    });
                });
            }
        }

        // an ember: marked where it falls, bursting a little later
        private static void Ember(Entity host, Position at)
        {
            var world = host.World;
            Strike.Mark(host, at, EmberR, EmberWarnMs, 0xFFF29A2A);
            world.StartNewTimer(EmberWarnMs, (w, t) =>
            {
                if (host.World == w)
                    Strike.Land(w, host, at, EmberR, EmberDamage, 0xFFF29A2A);
            });
        }

        // it falls in on itself in the middle: rings of shots in from the edge, then a burst out
        private void Implode(Entity host, S s, int dt)
        {
            var world = host.World;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            var before = s.ImplodeMs;
            s.ImplodeMs += dt;
            const int n = 20;
            for (var wave = 0; wave < 3; wave++)
            {
                var at = 1300 + wave * 450;
                if (before < at && s.ImplodeMs >= at)
                    for (var i = 0; i < n; i++)
                    {
                        var a = (i + (wave % 2) * 0.5) * Math.PI * 2 / n;
                        var (x, y) = (dais.X + (float)Math.Cos(a) * (dais.R - 3), dais.Y + (float)Math.Sin(a) * (dais.R - 3));
                        Strike.FireFrom(host, x, y, Inward, a + Math.PI);
                    }
            }
            if (before < 3300 && s.ImplodeMs >= 3300 && s.Sun?.World == world)
            {
                DuatUtil.Blast(world, s.Sun, 6, 0xFFFFFFFF);
                world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
                Strike.FireFrom(host, s.Sun.X, s.Sun.Y, Burst, Random.NextDouble() * Math.PI * 2, 28, Math.PI * 2 / 28);
            }
            if (s.ImplodeMs >= 4300)
                Next(host, s, Part.Escape);
        }

        private static void Unburn(Entity host, S s, int dt)
        {
            var back = new List<(int, int)>();
            foreach (var sq in s.Burnt.Keys.ToList())
                if ((s.Burnt[sq] -= dt) <= 0)
                {
                    s.Burnt.Remove(sq);
                    back.Add(sq);
                }
            if (back.Count > 0)
                s.Floor.Paint(host, back, 0);
        }

        // ---- Dawn ----

        // Down to 15%: he goes back to the middle, and the dark-to-be flashes a while (DawnWarning)
        // before it comes, so no one is caught at the edge
        private void Dawn(Entity host, S s)
        {
            Clear(host, s);
            s.Part = Part.Dawn;
            s.Ms = 0;
            s.WaveCool = 1500;
            s.DawnWarn = 0;
            s.DawnFlash = 0;
            s.DawnLit = false;
            var world = host.World;
            if (host.DistTo(DuatLayout.CentreX, DuatLayout.CentreY) > 0.5f)
                Strike.Glide(host, new Position(DuatLayout.CentreX, DuatLayout.CentreY), 800, () => { });
            host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, DawnWarnMs));
            DuatUtil.Flash(host, 0xFFFFFFFF);
            DuatBanner.Cue(world, DawnCue, host.ObjectType);
            DuatUtil.Say(world, host, DuatUtil.Kheperu, "Come into the light, little things. The dark is coming for the rest.");
        }

        private static List<(int X, int Y)> Dark() =>
            DaisFloor.Squares().Where(q => DaisFloor.Far(q.X, q.Y) > LightR).ToList();

        // the dark-to-be flashing, the light's edge marked; then the dark comes
        private static void DawnWarning(Entity host, S s, int dt)
        {
            var world = host.World;
            s.DawnWarn += dt;
            if ((s.DawnFlash -= dt) <= 0)
            {
                s.DawnLit = !s.DawnLit;
                s.DawnFlash = s.DawnLit ? 450 : 200;
                s.Floor.Paint(host, Dark(), s.DawnLit ? DaisFloor.Ground(host, Warning) : (ushort)0);
                var c = new Position(DuatLayout.CentreX, DuatLayout.CentreY);
                Strike.Mark(host, c, LightR, 650, DuatUtil.Gold, KeeperMark.Ring);
            }
            if (s.DawnWarn < DawnWarnMs)
                return;
            s.DawnWarn = -1;
            s.Floor.Paint(host, Dark(), DaisFloor.Ground(host, VoidTile));
            foreach (var p in DuatUtil.Living(world))
                p.RemoveCondition(ConditionEffectIndex.Silenced);
            DuatUtil.Flash(host, 0xFFFFFFFF);
            DuatUtil.Blast(world, host, (int)LightR, DuatUtil.Gold);
            DuatUtil.Say(world, host, DuatUtil.Kheperu, "Dawn. All the light I have left, and you stand in it. Take what you can.");
        }

        // ---- all through: his flames, round the rim (at Dawn, round the light) ----

        private static void Flames(Entity host, S s, int dt)
        {
            var pair = s.Pair;
            if (pair == null || !pair.Out)
                return;
            var world = host.World;
            var dawn = s.Part == Part.Dawn;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            var crossed = pair.Circle(DuatLayout.CentreX, DuatLayout.CentreY, dawn ? LightR + DawnOut : dais.R - RimIn, dawn ? DawnTurn : RimTurn, dt);
            // not while he speaks, nor while Dawn's dark comes
            if (s.Part == Part.Words || dawn && s.DawnWarn >= 0)
                return;
            if (pair.Djet is { } d && d.World == world && (s.DjetCool -= dt) <= 0)
            {
                s.DjetCool = Cool(s, dawn ? DawnDjetEvery : DjetEvery);
                Strike.FireFrom(d, d.X, d.Y, FlamePair.Shard, Math.Atan2(DuatLayout.CentreY - d.Y, DuatLayout.CentreX - d.X),
                    dawn ? DawnDjetShots : DjetShots, DjetInc);
            }
            if (pair.Neheh is { } n && n.World == world && (s.NehehCool -= dt) <= 0)
            {
                var on = DuatUtil.Living(world).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
                if (FlamePair.Nearest(n, on) is { } t)
                {
                    s.NehehCool = Cool(s, dawn ? DawnNehehEvery : NehehEvery);
                    Strike.FireFrom(n, n.X, n.Y, FlamePair.Spark, Math.Atan2(t.Y - n.Y, t.X - n.X), NehehShots, NehehInc);
                }
            }
            if (crossed && !dawn)
                pair.Burst(world, CrossShots);
        }

        // ---- all through: the Black Between's last fight ----

        // a fan of flames at someone on the dais, a slow ring of orbs turning out of him, and stars
        // falling under people; not while he gathers himself or leaps, nor while Dawn's dark comes
        private static void Volleys(Entity host, S s, int dt)
        {
            if (s.Part == Part.Words || s.Part == Part.Dawn && s.DawnWarn >= 0 || s.Part == Part.Chase && s.Step is 1 or 2
                || s.Part == Part.Sun && s.ImplodeMs >= 0)
                return;
            var dawn = s.Part == Part.Dawn;
            var on = DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
            if ((s.FanCool -= dt) <= 0 && on.Count > 0)
            {
                s.FanCool = Cool(s, dawn ? DawnFanEvery : FanEvery);
                var p = on[s.Fans++ % on.Count];
                // centred on them (Fire spreads the fan either side of the angle)
                Strike.Fire(host, FanShot, Math.Atan2(p.Y - host.Y, p.X - host.X), FanShots, 12 * Math.PI / 180);
            }
            if ((s.EclipseCool -= dt) <= 0)
            {
                s.EclipseCool = Cool(s, EclipseEvery);
                s.EclipseA += 9 * Math.PI / 180;
                Strike.Fire(host, EclipseShot, s.EclipseA, EclipseShots, Math.PI * 2 / EclipseShots);
            }
            if ((s.FallCool -= dt) <= 0 && on.Count > 0)
            {
                s.FallCool = Cool(s, dawn ? DawnFallEvery : FallEvery);
                var world = host.World;
                foreach (var p in on)
                {
                    var at = new Position(p.X, p.Y);
                    Strike.Mark(host, at, FallR, FallWarnMs, DuatUtil.Lime);
                    world.StartNewTimer(FallWarnMs, (w, t) =>
                    {
                        if (host.World == w)
                            Strike.Land(w, host, at, FallR, (int)(FallDamage * ((host as Enemy)?.DamageScale ?? 1)), DuatUtil.Lime);
                    });
                }
            }
        }

        // Dawn's banner (CrucibleCues)
        private const byte DawnCue = 63;
    }
}
