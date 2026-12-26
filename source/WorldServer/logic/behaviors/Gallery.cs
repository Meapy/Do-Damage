using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.crucible;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Lightless Gallery, the Crucible's seventh floor (BehaviorDb.CrucibleUpper.cs): Nocthul's
    // canvas is flooded with living ink, and wherever a climber walks it turns to light. Ink slows
    // them and arms him (InkBlots: the more of it, the more it throws); light quickens them, and
    // with enough of the canvas lit he is unveiled: a share of his health, his guard down, until he
    // spills it all again. The canvas (InkCanvas) is painted by the Gallery Heart (InkFloor), whose
    // state says what the ink does now; Nocthul's own behaviours change it through `Of`.
    internal sealed class Gallery
    {
        public const string Champion = "Nocthul, the Unlit";
        public const uint Glow = 0xFF7AF0FF, Violet = 0xFF8A5CFF, Gold = 0xFFFFD860;

        // drawn by the Rust client (particles/ink.rs): its look in pos2.y, the kind in objectType. A
        // brush stroke racing from the target to pos1 (radius: half its width), a blot bursting, the
        // champion unveiled, the canvas turned over, a portrait wiped, the champion burnt in a ring,
        // ink spilling out from pos1, and Nocthul's Brush's paint (Player.CruciblePowers.cs)
        public const int Look = 133;
        public const int Stroke = 0, Blot = 1, Unveiled = 2, Turned = 3, Wiped = 4, Burnt = 5, Spill = 6, Trail = 7;

        public const int BareMs = 8000;
        private const int SpillMs = 1500;

        private static readonly ConditionalWeakTable<World, Gallery> All = new();

        public static Gallery Of(World world) => world != null && All.TryGetValue(world, out var g) ? g : null;
        public static void Open(World world, Gallery g) => All.AddOrUpdate(world, g);
        public static void Close(World world) => All.Remove(world);

        public readonly InkCanvas Canvas;
        public readonly (int X, int Y) Middle;
        public int Now;             // ms into the fight
        public int FrozenUntil;     // Negative: feet leave no light until then
        public int BareUntil;       // unveiled until then
        public int ReadyAt;         // and not again before this
        public (double X, double Y, int At)? Spilling;
        public int Portraits;       // still to be wiped (UnfinishedPortraits)
        public bool Stepped;        // whether any has stepped out of its frame
        public readonly List<(HashSet<(int X, int Y)> Squares, string Ground, int Until)> Over = new(); // shown over the paint

        public Gallery(InkCanvas canvas, (int, int) middle)
        {
            Canvas = canvas;
            Middle = middle;
        }

        public bool Bare => Now < BareUntil;

        public (double X, double Y) Local(double x, double y) => (x - Middle.X - 0.5, y - Middle.Y - 0.5);

        // ink pouring out over the canvas from a point
        public void SpillFrom(World world, Entity from)
        {
            var (x, y) = Local(from.X, from.Y);
            Spilling = (x, y, Now);
            Fx(world, Spill, new Position(from.X, from.Y), 12, from.Id, SpillMs);
        }

        // the ring of ink that has poured out since `last` (ms), SpillMs to cross it all
        public void Pour(int last, double far)
        {
            if (Spilling is not var (x, y, at))
                return;
            var (r0, r1) = ((last - at) * far / SpillMs, (Now - at) * far / SpillMs);
            Canvas.SetAll(Canvas.Squares.Keys.Where(q =>
            {
                var d = Math.Sqrt((q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y));
                return d >= r0 - 1 && d <= r1;
            }), InkCanvas.Paint.Ink, Now);
            if (Now - at >= SpillMs)
                Spilling = null;
        }

        // enough of it lit: he is unveiled
        public void Unveil(Enemy champion, ref TickTime time)
        {
            BareUntil = Now + BareMs;
            ReadyAt = BareUntil + SpillMs + 2000;
            Spilling = null;
            Over.Clear();
            Canvas.Fill(InkCanvas.Paint.Light, Now);
            Hurt(champion, 0.03, BareMs, Unveiled, ref time);
            (champion.World as CrucibleWorld)?.Cue(champion, 75);
        }

        // light on him: a share of his health, his armour broken for a while; the nearest climber's
        public static void Hurt(Enemy champion, double share, int guardMs, int look, ref TickTime time, int of = Look)
        {
            if (champion.Dead || champion.World == null)
                return;
            var at = new Position(champion.X, champion.Y);
            Fx(champion.World, look, at, 5, champion.Id, guardMs, Gold, of);
            Crucible.ShakeNear(champion.World, at, 24);
            var by = champion.World.Players.Values.Where(p => !p.Dead).OrderBy(p => p.DistTo(champion)).FirstOrDefault();
            champion.ForceConditionEffect(ConditionEffectIndex.ArmorBroken, guardMs);
            champion.DamageCounter?.DebuffedBy(by, guardMs);
            if (by != null)
                champion.Damage(by, ref time, (int)Math.Round(champion.MaxHealth * share), true);
        }

        public static void Fx(World world, int kind, Position at, float radius, int target, int ms = 0, uint color = Violet, int of = Look) =>
            world?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = target, Pos1 = at, Pos2 = new Position(radius, of),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)kind, SourceId = target,
            }, ref at);

        public static List<Player> Climbers(World world) =>
            world == null ? new List<Player>() : world.Players.Values.Where(p => !p.Dead).OrderBy(p => p.Id).ToList();
    }

    // On the Gallery Heart, all through the fight: the canvas, `reach` squares out, painted as it
    // stands. The Heart's state is what the ink does: "Stroke", "Portraits" and "Negative" it lies
    // where it's put; in "Blot" pools of it devour and spread; in "Dark" light fades behind whoever
    // left it, and a ring of it closed round Nocthul burns him.
    internal class InkFloor : CrucibleFloor
    {
        public const double Needed = 0.66, NeededInBlot = 0.52; // of the canvas lit, to unveil him
        public const int FadeMs = 5500;
        private const int SpreadMs = 350, OmenMs = 1200, BurnRestMs = 2500;
        private const double PoolCap = 0.40, FeetReach = 1.8, BurnShare = 0.018;
        private readonly double _reach;

        public InkFloor(double reach) : base(100) => _reach = reach;

        private sealed class Memory
        {
            public Gallery G;
            public string Mode;
            public int Last, SpreadAt, BurnAt, ToldAt, Told = -2;
            public double PoolTurn;
            public Enemy Unveil, Burn; // to do once the floor is painted (After has the time)
        }

        protected internal override void Begin(Entity host, Run r)
        {
            var c = host.SpawnPoint.Value;
            var canvas = new InkCanvas(Disc(0, _reach).Select(d => (d.Dx, d.Dy)));
            r.Data = new Memory { G = new Gallery(canvas, ((int)c.X, (int)c.Y)), PoolTurn = r.Rng.NextDouble() * Math.PI };
            Gallery.Open(host.World, ((Memory)r.Data).G);
        }

        private static bool Untouchable(Entity e) =>
            e.HasConditionEffect(ConditionEffectIndex.Invulnerable) || e.HasConditionEffect(ConditionEffectIndex.Invincible);

        protected internal override void Shape(Entity host, Run r)
        {
            var m = (Memory)r.Data;
            var g = m.G;
            var canvas = g.Canvas;
            g.Now = r.Elapsed;
            var dt = r.Elapsed - m.Last;
            var mode = host.CurrentState?.Name;
            if (mode != m.Mode)
            {
                m.Mode = mode;
                canvas.Fill(InkCanvas.Paint.Ink, g.Now);
                g.Over.Clear();
                (g.BareUntil, g.FrozenUntil, g.ReadyAt, g.Spilling) = (0, 0, g.Now + 3000, null);
            }
            g.Pour(m.Last, _reach * 1.6);

            var champion = host.World.Enemies.Values.FirstOrDefault(e => !e.Dead && e.ObjectDesc.IdName == Gallery.Champion);
            var climbers = Gallery.Climbers(host.World).Select(p => g.Local(p.X, p.Y)).ToList();
            var foot = InkCanvas.Reach(climbers.Count);
            if (g.Now >= g.FrozenUntil)
                foreach (var (x, y) in climbers)
                    canvas.Walk(x, y, foot, g.Now, dt);
            if (champion != null && !g.Bare)
            {
                var (nx, ny) = g.Local(champion.X, champion.Y);
                canvas.SetAll(canvas.Near(nx, ny, FeetReach), InkCanvas.Paint.Ink, g.Now);
            }

            if (mode == "Blot" && !g.Bare && g.Now >= m.SpreadAt)
            {
                m.SpreadAt = g.Now + SpreadMs;
                var seeds = Enumerable.Range(0, 3).Select(k => m.PoolTurn + 2 * Math.PI * k / 3)
                    .Select(a => ((int)Math.Round(Math.Cos(a) * _reach * 0.6), (int)Math.Round(Math.Sin(a) * _reach * 0.6)));
                canvas.Spread(9, PoolCap, climbers, seeds, r.Rng, g.Now, OmenMs);
            }
            if (mode == "Dark")
            {
                canvas.Fade(g.Now, FadeMs);
                if (champion != null && g.Now >= m.BurnAt && !Untouchable(champion))
                {
                    var (nx, ny) = g.Local(champion.X, champion.Y);
                    if (canvas.Ringed(nx, ny) is { Count: >= 5 } inside)
                    {
                        m.BurnAt = g.Now + BurnRestMs;
                        canvas.Fill(InkCanvas.Paint.Ink, g.Now);
                        g.Over.Add((inside.ToHashSet(), "Gallery Light", g.Now + 900));
                        m.Burn = champion;
                    }
                }
            }
            else if (champion != null && mode is ("Stroke" or "Negative" or "Blot"))
            {
                var need = mode == "Blot" ? NeededInBlot : Needed;
                if (!g.Bare && g.Now >= g.ReadyAt && !Untouchable(champion) && canvas.Lit >= need)
                    m.Unveil = champion;
                else if (g.BareUntil > 0 && !g.Bare)
                {
                    g.BareUntil = 0;
                    g.SpillFrom(host.World, champion);
                }
            }
            Tell(host.World, m, mode);
            m.Last = r.Elapsed;

            foreach (var (q, p) in canvas.Squares)
                r.Want[q] = Tile(host, p switch
                {
                    InkCanvas.Paint.Light => "Gallery Light",
                    InkCanvas.Paint.Omen => "Ink Omen",
                    InkCanvas.Paint.Devouring => "Devouring Ink",
                    _ => "Living Ink",
                });
            g.Over.RemoveAll(o => g.Now >= o.Until);
            foreach (var (squares, ground, _) in g.Over)
                foreach (var q in squares)
                    if (r.Want.ContainsKey(q))
                        r.Want[q] = Tile(host, ground);
            // a square about to fall away as the floor changes shape shows that instead
            var (map, falling) = (host.World.Map, Tile(host, "Crumbling Floor"));
            foreach (var q in r.Want.Keys.ToList())
                if (map.Contains(g.Middle.X + q.X, g.Middle.Y + q.Y) && map[g.Middle.X + q.X, g.Middle.Y + q.Y].TileId == falling)
                    r.Want.Remove(q);
        }

        protected internal override void After(Entity host, Run r, TickTime time)
        {
            var m = (Memory)r.Data;
            if (m.Unveil != null)
                m.G.Unveil(m.Unveil, ref time);
            if (m.Burn != null)
                Gallery.Hurt(m.Burn, BurnShare, 4000, Gallery.Burnt, ref time);
            m.Unveil = m.Burn = null;
        }

        // the bar of light against ink over the floor (CrucibleMessage.Canvas), as it changes
        private static void Tell(World world, Memory m, string mode)
        {
            var g = m.G;
            if (g.Now < m.ToldAt || world is not CrucibleWorld crucible)
                return;
            var shown = mode is "Stroke" or "Negative" or "Blot" ? (int)Math.Round(g.Canvas.Lit * 100) : -1;
            if (shown == m.Told)
                return;
            (m.Told, m.ToldAt) = (shown, g.Now + 300);
            crucible.Canvas(shown, (int)Math.Round((mode == "Blot" ? NeededInBlot : Needed) * 100));
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            base.OnStateExit(host, time, ref state);
            Gallery.Close(host.World);
            (host.World as CrucibleWorld)?.Canvas(-1, 0);
        }
    }

    // On Nocthul: every `everyMs` a stroke of his great brush across the canvas, from him through a
    // climber to its edge, shown for WarnMs: `damage` to whoever is still in it, and it's ink again.
    // `count` of them fan out from him.
    internal class BrushStrokes : Behavior
    {
        public const int WarnMs = 1300;
        private readonly int _everyMs, _damage, _count, _firstMs;
        private readonly double _half;

        public BrushStrokes(int everyMs, int count = 1, double width = 3.4, int damage = 320, int firstMs = 2200)
        {
            _everyMs = everyMs;
            _count = count;
            _half = width / 2;
            _damage = damage;
            _firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _firstMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _firstMs) - time.ElapsedMsDelta;
            var g = Gallery.Of(host.World);
            if (cool <= 0 && g != null && !g.Bare && g.Now >= g.FrozenUntil && host is Enemy champion)
            {
                cool = _everyMs;
                var climbers = Gallery.Climbers(host.World);
                if (climbers.Count > 0)
                {
                    var at = climbers[Random.Next(climbers.Count)];
                    var a = Math.Atan2(at.Y - host.Y, at.X - host.X);
                    for (var i = 0; i < _count; i++)
                        Sweep(champion, g, a + (i - (_count - 1) / 2.0) * Math.PI / 4);
                }
            }
            state = Math.Max(cool, 0);
        }

        private void Sweep(Enemy champion, Gallery g, double a)
        {
            var (x, y) = g.Local(champion.X, champion.Y);
            var band = g.Canvas.Band(x, y, x + Math.Cos(a), y + Math.Sin(a), _half).ToHashSet();
            if (band.Count == 0)
                return;
            var from = new Position(champion.X, champion.Y);
            var far = band.Max(q => (q.X - x) * Math.Cos(a) + (q.Y - y) * Math.Sin(a));
            var end = new Position((float)(from.X + Math.Cos(a) * far), (float)(from.Y + Math.Sin(a) * far));
            g.Over.Add((band, "Ink Omen", g.Now + WarnMs));
            champion.World.StartNewTimer(WarnMs, (w, t) =>
            {
                if (champion.Dead || champion.World != w || Gallery.Of(w) != g || g.Bare)
                    return;
                Gallery.Fx(w, Gallery.Stroke, end, (float)_half, champion.Id, 420, Gallery.Glow);
                g.Canvas.SetAll(band, InkCanvas.Paint.Ink, g.Now);
                foreach (var p in Gallery.Climbers(w))
                {
                    var (px, py) = g.Local(p.X, p.Y);
                    if (!band.Contains(((int)Math.Round(px), (int)Math.Round(py))))
                        continue;
                    p.Damage((int)(_damage * champion.DamageScale), champion);
                    p.ApplyConditionEffect(ConditionEffectIndex.Slowed, 1200);
                }
            });
        }
    }

    // On Nocthul: the ink fights for him. Every `everyMs` blots swell out of it near the climbers and
    // burst, one and up to three more the more of the canvas is ink; none out of light.
    internal class InkBlots : Behavior
    {
        private const int WarnMs = 1250;
        private const double Radius = 1.7;
        private readonly int _everyMs, _damage;

        public InkBlots(int everyMs, int damage = 250)
        {
            _everyMs = everyMs;
            _damage = damage;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _everyMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _everyMs) - time.ElapsedMsDelta;
            var g = Gallery.Of(host.World);
            if (cool <= 0)
            {
                cool = _everyMs;
                var climbers = Gallery.Climbers(host.World);
                if (g != null && !g.Bare && climbers.Count > 0 && host is Enemy champion)
                    for (var i = 0; i < 1 + (int)Math.Round(3 * (1 - g.Canvas.Lit)); i++)
                    {
                        var (x, y) = g.Local(climbers[i % climbers.Count].X, climbers[i % climbers.Count].Y);
                        var ink = g.Canvas.Near(x, y, 7).Where(q => !g.Canvas.Is(q, InkCanvas.Paint.Light)).ToList();
                        if (ink.Count > 0)
                            Swell(champion, g, ink[Random.Next(ink.Count)]);
                    }
            }
            state = cool;
        }

        private void Swell(Enemy champion, Gallery g, (int X, int Y) q)
        {
            var at = new Position(g.Middle.X + q.X + 0.5f, g.Middle.Y + q.Y + 0.5f);
            behaviors.Strike.Mark(champion, at, Radius, WarnMs, Gallery.Violet);
            champion.World.StartNewTimer(WarnMs, (w, t) =>
            {
                if (champion.Dead || champion.World != w || Gallery.Of(w) != g || g.Bare)
                    return;
                Gallery.Fx(w, Gallery.Blot, at, (float)Radius, champion.Id);
                behaviors.Strike.Land(w, champion, at, Radius, _damage, Gallery.Violet);
                g.Canvas.SetAll(g.Canvas.Near(q.X, q.Y, Radius), InkCanvas.Paint.Ink, g.Now);
            });
        }
    }

    // On Nocthul, in Negative: every `everyMs` light and ink change places. WarnMs before, the light
    // cracks (what's lit then is what will burn) and feet leave no more of it; the ink is where to
    // stand. Then the light burns, whoever is on it with it, and turns to ink, the ink to light.
    internal class TurnOver : Behavior
    {
        public const int WarnMs = 2000;
        // the most of the canvas a turn leaves lit: the rest of what unveils him is for the climbers
        // to win, or a canvas nobody had lit would turn all light and unveil him by itself
        public const double LeavesLit = 0.45;
        private readonly int _everyMs, _damage;

        public TurnOver(int everyMs, int damage = 330)
        {
            _everyMs = everyMs;
            _damage = damage;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _everyMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _everyMs) - time.ElapsedMsDelta;
            var g = Gallery.Of(host.World);
            if (cool <= 0 && g != null && !g.Bare && g.Spilling == null && host is Enemy champion)
            {
                cool = _everyMs;
                var climbers = Gallery.Climbers(host.World);
                var burning = g.Canvas.Omen(climbers.Select(p => g.Local(p.X, p.Y)), Random.NextDouble, g.Now).ToHashSet();
                g.FrozenUntil = g.Now + WarnMs + 200;
                g.ReadyAt = Math.Max(g.ReadyAt, g.Now + WarnMs + 3500);
                g.Over.Add((burning, "Ink Omen", g.Now + WarnMs));
                champion.World.StartNewTimer(WarnMs, (w, t) =>
                {
                    if (champion.Dead || champion.World != w || Gallery.Of(w) != g || g.Bare)
                        return;
                    Turn(w, champion, g, burning);
                });
            }
            state = Math.Max(cool, 0);
        }

        private void Turn(World world, Enemy champion, Gallery g, HashSet<(int X, int Y)> burning)
        {
            champion.AltTextureIndex = champion.AltTextureIndex == 1 ? 0 : 1;
            Gallery.Fx(world, Gallery.Turned, new Position(g.Middle.X + 0.5f, g.Middle.Y + 0.5f), 16, champion.Id, color: 0xFFFFFFFF);
            foreach (var p in Gallery.Climbers(world))
            {
                var (x, y) = g.Local(p.X, p.Y);
                if (burning.Contains(((int)Math.Round(x), (int)Math.Round(y))))
                    p.Damage((int)(_damage * champion.DamageScale), champion);
            }
            g.Canvas.Swap(g.Now);
            g.Over.Add((burning, "Ink Turning", g.Now + 400));
            var (nx, ny) = g.Local(champion.X, champion.Y);
            g.Canvas.WellUp(nx, ny, LeavesLit, g.Now);
        }
    }

    // On Nocthul: four unfinished portraits round the canvas, painting themselves. Each is wiped by
    // keeping the floor before it lit for HoldMs (it spits ink back onto it); any left when `ms` is
    // up steps out of its frame, a Half-Painted Shade. Gone with the state.
    internal class UnfinishedPortraits : Behavior
    {
        public const string Portrait = "Unfinished Portrait", Shade = "Half-Painted Shade";
        public const double Before = 3.0, Lit = 0.8; // how much floor before it, and how much of that lit
        private const int HoldMs = 1800, SpitMs = 750;
        private readonly double _radius;
        private readonly int _ms;

        public UnfinishedPortraits(double radius, int ms)
        {
            _radius = radius;
            _ms = ms;
        }

        private sealed class Easel
        {
            public Entity Body;
            public (double X, double Y) Floor;
            public int Held, Spit;
        }

        private sealed class Show
        {
            public int Elapsed;
            public readonly List<Easel> Easels = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var show = new Show();
            state = show;
            if (Gallery.Of(host.World) is not { } g)
                return;
            (g.Portraits, g.Stepped) = (4, false);
            var c = host.SpawnPoint.Value;
            for (var k = 0; k < 4; k++)
            {
                var a = Math.PI / 4 + Math.PI / 2 * k;
                var e = Entity.Resolve(host.GameServer, Portrait);
                e.Move((float)(c.X + Math.Cos(a) * _radius), (float)(c.Y + Math.Sin(a) * _radius));
                host.World.EnterWorld(e);
                show.Easels.Add(new Easel { Body = e, Floor = (c.X + Math.Cos(a) * (_radius - 2.2), c.Y + Math.Sin(a) * (_radius - 2.2)) });
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var g = Gallery.Of(host.World);
            if (state is not Show show || g == null)
                return;
            show.Elapsed += time.ElapsedMsDelta;
            foreach (var e in show.Easels.ToList())
            {
                var (x, y) = g.Local(e.Floor.X, e.Floor.Y);
                var floor = g.Canvas.Near(x, y, Before).ToList();
                var lit = floor.Count(q => g.Canvas.Is(q, InkCanvas.Paint.Light)) >= Lit * floor.Count;
                e.Held = lit ? e.Held + time.ElapsedMsDelta : Math.Max(0, e.Held - time.ElapsedMsDelta / 2);
                if (e.Held >= HoldMs)
                {
                    show.Easels.Remove(e);
                    g.Portraits--;
                    e.Body.AltTextureIndex = 3;
                    Gallery.Fx(host.World, Gallery.Wiped, new Position(e.Body.X, e.Body.Y), 2.5f, e.Body.Id, color: Gallery.Gold);
                    host.World.StartNewTimer(1400, (w, t) => w.LeaveWorld(e.Body));
                    continue;
                }
                if ((e.Spit += time.ElapsedMsDelta) >= SpitMs && floor.Count > 0)
                {
                    e.Spit = 0;
                    var (sx, sy) = floor[Random.Next(floor.Count)];
                    g.Canvas.SetAll(g.Canvas.Near(sx, sy, 0.8), InkCanvas.Paint.Ink, g.Now);
                }
                e.Body.AltTextureIndex = Math.Min(2, show.Elapsed * 3 / _ms);
                if (show.Elapsed < _ms)
                    continue;
                show.Easels.Remove(e);
                g.Portraits--;
                g.Stepped = true;
                var shade = Entity.Resolve(host.GameServer, Shade);
                shade.Move((float)e.Floor.X, (float)e.Floor.Y);
                shade.SummonedBy(host);
                host.World.EnterWorld(shade);
                Gallery.Fx(host.World, Gallery.Blot, new Position(shade.X, shade.Y), 2, shade.Id);
                host.World.LeaveWorld(e.Body);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Show show && host.World != null)
                foreach (var e in show.Easels)
                    host.World.LeaveWorld(e.Body);
            state = null;
        }
    }

    // every portrait wiped as he comes out of them: unveiled at once
    internal class Unveil : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (Gallery.Of(host.World) is { } g && host is Enemy champion)
                g.Unveil(champion, ref time);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }
}

namespace WorldServer.logic.transitions
{
    // once Nocthul is unveiled, or (`bare` false) once he no longer is
    internal class UnveiledTransition : Transition
    {
        private readonly bool _bare;

        public UnveiledTransition(string targetState, bool bare = true) : base(targetState) => _bare = bare;

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            (behaviors.Gallery.Of(host.World)?.Bare ?? false) == _bare;
    }

    // once every unfinished portrait has been wiped, or stepped out of its frame (`stepped`: only then)
    internal class PortraitsTransition : Transition
    {
        private readonly bool _stepped;

        public PortraitsTransition(string targetState, bool stepped = false) : base(targetState) => _stepped = stepped;

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            behaviors.Gallery.Of(host.World) is { Portraits: 0 } g && g.Stepped == _stepped;
    }
}
