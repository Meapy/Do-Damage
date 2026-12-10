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
    // Squares of the dais painted for one of Kheperu's boss phases: what each was is kept the first
    // time, painting with 0 puts squares back, and Restore puts every one back at the end. Squares
    // of void, of ground no one walks on, or under a solid object are left alone. Over a damaging
    // ground, its squares still count as damaging for a moment (hits on their way: World.
    // GroundPaintedOver).
    internal sealed class DaisFloor
    {
        private readonly Dictionary<(int X, int Y), ushort> _before = new();

        public static ushort Ground(Entity host, string id) =>
            host.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        public void Paint(Entity host, IEnumerable<(int X, int Y)> squares, ushort ground)
        {
            var world = host.World;
            if (world == null)
                return;
            var map = world.Map;
            var data = host.GameServer.Resources.GameData;
            foreach (var (x, y) in squares)
            {
                if (!map.Contains(x, y))
                    continue;
                var tile = map[x, y];
                if (!_before.TryGetValue((x, y), out var was))
                {
                    if (ground == 0 || tile.TileId == 0xFF || !data.Tiles.TryGetValue(tile.TileId, out var desc) || desc.NoWalk
                        || tile.ObjType != 0 && tile.ObjDesc?.FullOccupy == true)
                        continue;
                    _before[(x, y)] = was = tile.TileId;
                }
                var to = ground == 0 ? was : ground;
                if (tile.TileId == to)
                    continue;
                if (data.Tiles.TryGetValue(tile.TileId, out var now) && now.MaxDamage > 0)
                    world.GroundPaintedOver(x, y, tile.TileId);
                tile.TileId = to;
                tile.UpdateCount++;
            }
            Floor.Refresh(host);
        }

        public void Restore(Entity host)
        {
            Paint(host, _before.Keys.ToList(), 0);
            _before.Clear();
        }

        // the dais's squares, rim and all, and how far each one's middle is from his
        public static IEnumerable<(int X, int Y)> Squares()
        {
            var d = DuatLayout.Platform(DuatLayout.Dais);
            for (var y = (int)(d.Y - d.R); y <= (int)(d.Y + d.R); y++)
                for (var x = (int)(d.X - d.R); x <= (int)(d.X + d.R); x++)
                    if (Far(x, y) <= d.R)
                        yield return (x, y);
        }

        public static float Far(int x, int y)
        {
            var (dx, dy) = (x + 0.5f - DuatLayout.CentreX, y + 0.5f - DuatLayout.CentreY);
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        // everyone on the dais, Silenced a little longer (the Many Forms, the Rebirth): no healing
        // or teleporting abilities while it lasts
        public static void Silence(World world, int ms)
        {
            foreach (var p in DuatUtil.Living(world).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 2)))
                p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Silenced, ms));
        }

        // a line of small marks on the floor from (x0, y0) to (x1, y1), each lasting `ms`: where a
        // stream of shots or a wall is about to be
        public static void Line(Entity host, float x0, float y0, float x1, float y1, int ms, uint color, float r = 0.55f, float step = 1.3f)
        {
            var len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            if (len < 0.1f)
                return;
            for (var d = 0f; d <= len; d += step)
                Strike.Mark(host, new Position(x0 + (x1 - x0) * d / len, y0 + (y1 - y0) * d / len), r, ms, color, KeeperMark.Tint);
        }

        // whoever is on the dais within `r` of (x, y), healed by `amount`: a light on the floor
        public static void Heal(World world, float x, float y, float r, int amount)
        {
            foreach (var p in DuatUtil.Living(world))
            {
                if (p.DistTo(x, y) > r || p.HasConditionEffect(ConditionEffectIndex.Sick))
                    continue;
                var to = Math.Min(p.Health + amount, p.Stats[0]);
                if (to <= p.Health)
                    continue;
                var n = to - p.Health;
                p.Health = to;
                world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Potion, TargetObjectId = p.Id, Color = new ARGB(0xFFF2C14E) }, p);
                world.BroadcastIfVisible(new Notification { ObjectId = p.Id, Message = "+" + n, Color = new ARGB(0xFF00FF00) }, p);
            }
        }
    }

    // the ground marks that neither fill nor flash (KeeperTrial's): a tint, and a ring
    internal static class KeeperMark
    {
        public const int Tint = -2, Ring = -3;
    }

    // The Many Forms (his fourth boss phase, always the last before the last keeper). He splits into
    // four forms of himself that circle the dais, and all that stays at its middle is the sun he
    // rolls (alt texture 4), out of reach;
    // what hurts a form hurts him (Enemy.PartOf, Share), so there's one health bar. The dais goes to void
    // (Duat Void, it burns) but for a ring round the void at its middle and four petals out from
    // it, north, south, east and west. Everyone on the dais is Silenced. The forms glow cyan or
    // lime, by turns round the circle; now and then they all flash white, and a second later they
    // turn back the other way. Between his attacks, slow rings with gaps out of each form, and all
    // the while a spiral of slow orbs out of the sun in the middle, turning as they go; his
    // attacks, a second or two apart:
    // - Crossfire: two forms opposite each other mark the line between them, then fire streams at
    //   each other across the dais, the line sweeping round as they go;
    // - Constellation: lines join each form to the next, a square, then become walls of shots;
    // - Collapse: the petals north and south light one of his colours, east and west the other,
    //   the forms all glow one of them, and the petals of the other flash red and go to void for
    //   three seconds (as in the Two Lights: stand on the colour he glows);
    // - Pull, now and then: all four fire slow fans in at the void, staggered.
    // His first attack is always the Crossfire, and until its streams fly he and his forms can't
    // be hurt (the forms walk out of him together, so a shot or a blast there struck all four).
    // A third of the way down to the round's mark the forms circle faster and keep up their rings
    // through his attacks; two thirds down, faster again, and both pairs fire Crossfire. Now and
    // then a light shows in the ring: standing in it heals. When it ends the forms slide into the
    // void and are gone, and he takes shape again in the middle, the floor back as it was.
    internal class ManyForms : Behavior
    {
        private const string Form = "Form of the Many-Formed";
        // his look while split: only the sun he rolls (tools/build_duat.py)
        private const int LoneSun = 4;
        private const string VoidTile = "Duat Void", Warning = "Duat Lake Warning", Danger = "Duat Dais Danger";
        private const string CyanTile = "Duat Light Cyan", LimeTile = "Duat Light Lime";
        // the void at the middle, the ring round it, the petals (ellipses, their middles PetalD out,
        // PetalA long either way and PetalB wide), and the circle the forms go round
        private const float VoidR = 4f, RingR = 8f, PetalD = 10f, PetalA = 6.8f, PetalB = 3.2f, OrbitR = 12.5f;
        private const int SplitMs = 2600, SlideMs = 1600, GlowMs = 400;
        // degrees a second round the circle, by stage; turning back after a warning this long
        private static readonly double[] Turn = { 9, 13, 17 };
        private const int ReverseWarnMs = 1000, ReverseMin = 8000, ReverseMax = 14000;
        private const int SprayEvery = 2200, SprayEveryLate = 1700, GapMin = 1000, GapMax = 2000;
        private const int CrossWarnMs = 1000, CrossMs = 2400, StarWarnMs = 1500, StarMs = 2400;
        private const int CollapseShowMs = 2500, CollapseRedMs = 1000, CollapseVoidMs = 3000, CollapseHit = 450;
        private const int PullWaves = 4, PullEvery = 600;
        private const int LightEvery = 14000, LightMs = 6000, LightHeal = 60, LightTickMs = 500;
        private const float LightR = 1.3f;
        // his projectiles (BehaviorDb.Duat.cs, tools/build_duat.py): 10 the rings' slow orbs, 13
        // and 14 the streams (cyan, lime), 15 the pull's; none pierce armour (Silenced, no heals)
        private const int SprayShot = 10, CyanStream = 13, LimeStream = 14, PullShot = 15;
        // the spiral out of the middle (the pull's slow orbs, 15), by stage
        private const int SpiralShot = 15;
        private const double SpiralTurn = 12;
        private static readonly int[] SpiralEvery = { 380, 320, 270 }, SpiralArms = { 3, 4, 4 };

        private enum Attack { None, Crossfire, Constellation, Collapse, Pull }

        private class S
        {
            public int Ms, SilenceCool, GlowCool, SprayCool = 1200, ReverseCool = ReverseMax, Reversing = -1;
            // whether his forms have fired at each other yet (until then nothing hurts him: Guard)
            public bool Opened;
            public int Gap = 2500, AtkMs, LightCool = 9000, LightLeft = -1, LightTick, Sprays;
            public double A = Math.PI / 4, Start;
            public int Dir = 1;
            public bool Split, Lit;
            public Attack Atk = Attack.None, Last = Attack.None;
            public int Pair;
            public bool NorthLime, GlowLime, CollapseRed, CollapseVoid;
            public float LightX, LightY;
            // the health the forms were last given (his): what they've lost since is his to lose
            public int Shown;
            // his own fire from the middle: a spiral out through the ring and the petals
            public int SpiralCool = 800;
            public double SpiralA;
            public readonly List<Enemy> Forms = new();
            public readonly DaisFloor Floor = new();
            public readonly List<(int X, int Y)> Void = new(), North = new(), East = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var s = new S();
            state = s;
            if (host is not Enemy k || host.World == null)
                return;
            s.Start = k.Health / (double)k.MaxHealth;
            var world = host.World;
            // the floor to be: void but for the ring and the petals
            foreach (var (x, y) in DaisFloor.Squares())
            {
                var (dx, dy) = (x + 0.5f - DuatLayout.CentreX, y + 0.5f - DuatLayout.CentreY);
                var far = MathF.Sqrt(dx * dx + dy * dy);
                var north = Petal(dy, dx) && far >= VoidR;
                var east = Petal(dx, dy) && far >= VoidR;
                if (far < VoidR || far > RingR && !north && !east)
                    s.Void.Add((x, y));
                else if (far > RingR && north)
                    s.North.Add((x, y));
                else if (far > RingR && east)
                    s.East.Add((x, y));
            }
            // he splits: four forms walk out of him to their circle, and what's left of him fades
            k.ApplyPermanentConditionEffect(ConditionEffectIndex.Invincible);
            k.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, GuardMs));
            k.AltTextureIndex = LoneSun;
            DuatUtil.Flash(k, 0xFFFFFFFF);
            DuatUtil.Blast(world, k, 6, 0xFFFFFFFF);
            for (var i = 0; i < 4; i++)
            {
                var f = world.CreateNewEntity(Form, k.X, k.Y, DuatLayout.DaisHeight) as Enemy;
                if (f == null)
                    continue;
                f.MakePartOf(k);
                s.Forms.Add(f);
            }
            Guard(k, s);
            Share(k, s);
        }

        // Out of reach, he and his forms, until the forms first fire at each other (renewed every
        // tick until then), or for good should a form be missing (the Crossfire needs all four)
        private const int GuardMs = 300;

        private static void Guard(Enemy k, S s)
        {
            if (s.Opened)
                return;
            if (s.Atk == Attack.Crossfire && s.AtkMs >= CrossWarnMs || s.Split && s.Forms.Count < 4)
            {
                s.Opened = true;
                k.RemoveCondition(ConditionEffectIndex.Invulnerable);
                foreach (var f in s.Forms)
                    f.RemoveCondition(ConditionEffectIndex.Invulnerable);
                return;
            }
            k.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, GuardMs));
            foreach (var f in s.Forms)
                f.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, GuardMs));
        }

        // One health bar: whatever the forms have lost since the last tick (to shots, pets, bleeds,
        // anything), he loses (unless he can't be hurt; his Invincible while split only keeps
        // shots off the lone sun), and they're given his health, so every bar shows his.
        private static void Share(Enemy k, S s)
        {
            var lost = 0;
            foreach (var f in s.Forms)
                if (s.Shown > 0 && f.Health < s.Shown)
                    lost += s.Shown - f.Health;
            if (lost > 0 && !k.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                k.Health = Math.Max(1, k.Health - lost);
            foreach (var f in s.Forms)
            {
                f.MaxHealth = k.MaxHealth;
                f.Health = k.Health;
            }
            s.Shown = k.Health;
        }

        // an ellipse along one axis: `along` the way it points (out from the middle, either side),
        // `across` sideways
        private static bool Petal(float along, float across)
        {
            var u = (Math.Abs(along) - PetalD) / PetalA;
            var v = across / PetalB;
            return u * u + v * v <= 1;
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
            {
                state = null;
                return;
            }
            var world = host.World;
            s.Floor.Restore(host);
            // the forms slide into the void and are gone; he takes shape again
            var home = new Position(DuatLayout.CentreX, DuatLayout.CentreY);
            if (host is Enemy whole)
                Share(whole, s);
            foreach (var f in s.Forms.Where(f => f.World == world))
            {
                f.MakePartOf(null);
                f.ApplyPermanentConditionEffect(ConditionEffectIndex.Invincible);
                Strike.Glide(f, home, 900, () =>
                {
                    if (f.World == world)
                        world.LeaveWorld(f);
                });
            }
            s.Forms.Clear();
            world.StartNewTimer(1000, (w, t) =>
            {
                if (host.World != w)
                    return;
                host.AltTextureIndex = 0;
                host.RemoveCondition(ConditionEffectIndex.Invincible);
                DuatUtil.Flash(host, 0xFFFFFFFF);
                DuatUtil.Blast(w, host, (int)VoidR + 2, 0xFFFFFFFF);
            });
            state = null;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || host is not Enemy k)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            s.Ms += dt;
            s.Forms.RemoveAll(f => f.World != world);
            Guard(k, s);
            Share(k, s);
            if ((s.SilenceCool -= dt) <= 0)
            {
                s.SilenceCool = 500;
                DaisFloor.Silence(world, 1200);
            }

            // the split: the forms walk out to their places on the circle, the void-to-be flashing
            if (!s.Split)
            {
                var t = Math.Min(1f, s.Ms / (float)SlideMs);
                for (var i = 0; i < s.Forms.Count; i++)
                {
                    var (fx, fy) = Spot(s, i, OrbitR * t);
                    s.Forms[i].Move(fx, fy);
                }
                if ((s.GlowCool -= dt) <= 0)
                {
                    s.Lit = !s.Lit;
                    s.GlowCool = s.Lit ? 450 : 200;
                    s.Floor.Paint(host, s.Void, s.Lit ? DaisFloor.Ground(host, Warning) : (ushort)0);
                }
                if (s.Ms >= SplitMs)
                {
                    s.Split = true;
                    s.Floor.Paint(host, s.Void, DaisFloor.Ground(host, VoidTile));
                    world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
                }
                return;
            }

            var stage = Stage(k, s);
            // round the circle, turning back after a warning now and then
            if (s.Reversing >= 0)
            {
                if ((s.Reversing -= dt) < 0)
                    s.Dir = -s.Dir;
            }
            else if ((s.ReverseCool -= dt) <= 0)
            {
                s.ReverseCool = Random.Next(ReverseMin, ReverseMax + 1);
                s.Reversing = ReverseWarnMs;
                foreach (var f in s.Forms)
                {
                    DuatUtil.Flash(f, 0xFFFFFFFF);
                    DuatUtil.Blast(world, f, 2, 0xFFFFFFFF);
                }
            }
            s.A += s.Dir * Turn[stage] * Math.PI / 180 * dt / 1000;
            for (var i = 0; i < s.Forms.Count; i++)
            {
                var (fx, fy) = Spot(s, i, OrbitR);
                s.Forms[i].Move(fx, fy);
            }
            // each glows its colour (in the Collapse, all of them his)
            if ((s.GlowCool -= dt) <= 0)
            {
                s.GlowCool = GlowMs * 3;
                for (var i = 0; i < s.Forms.Count; i++)
                    if (s.Reversing < 0)
                        DuatUtil.Flash(s.Forms[i], Lime(s, i) ? DuatUtil.Lime : DuatUtil.Cyan);
            }

            // the rings between attacks (through them too, once he's a third of the way down)
            if (s.Atk == Attack.None || stage >= 1)
                Spray(host, s, dt, stage);
            // and all the while, his spiral out of the middle
            Spiral(host, s, dt, stage);

            if (s.Atk == Attack.None)
            {
                if ((s.Gap -= dt) <= 0)
                    Begin(host, s);
            }
            else
            {
                s.AtkMs += dt;
                var done = s.Atk switch
                {
                    Attack.Crossfire => Crossfire(host, s, stage, dt),
                    Attack.Constellation => Constellation(host, s, dt),
                    Attack.Collapse => Collapse(host, s, dt),
                    _ => Pull(host, s, dt),
                };
                if (done)
                {
                    s.Last = s.Atk;
                    s.Atk = Attack.None;
                    s.Gap = Random.Next(GapMin, GapMax + 1);
                }
            }

            Light(host, s, dt);
        }

        // how far down to the round's mark he is: 0 at first, 1 past a third, 2 past two thirds
        private static int Stage(Enemy k, S s)
        {
            var until = DuatRun.Of(k.World).Until;
            var span = s.Start - until;
            if (span <= 0)
                return 0;
            var done = (s.Start - k.Health / (double)k.MaxHealth) / span;
            return done >= 2.0 / 3 ? 2 : done >= 1.0 / 3 ? 1 : 0;
        }

        private static (float X, float Y) Spot(S s, int i, float r)
        {
            var a = s.A + i * Math.PI / 2;
            return (DuatLayout.CentreX + (float)Math.Cos(a) * r, DuatLayout.CentreY + (float)Math.Sin(a) * r);
        }

        private static bool Lime(S s, int i) => s.Atk == Attack.Collapse ? s.GlowLime : i % 2 == 1;

        private static int Stream(S s, int i) => Lime(s, i) ? LimeStream : CyanStream;

        private static double At(Entity from, Entity to) => Math.Atan2(to.Y - from.Y, to.X - from.X);

        // slow rings out of each form in turn, two of every ten left out (a gap), aimed at no one
        private static void Spray(Entity host, S s, int dt, int stage)
        {
            if ((s.SprayCool -= dt) > 0 || s.Forms.Count == 0)
                return;
            s.SprayCool = (stage >= 2 ? SprayEveryLate : SprayEvery) / s.Forms.Count;
            var f = s.Forms[s.Sprays++ % s.Forms.Count];
            const int n = 10;
            var inc = Math.PI * 2 / n;
            Strike.FireFrom(host, f.X, f.Y, SprayShot, Random.NextDouble() * Math.PI * 2, n - 2, inc);
        }

        // the lone sun's spiral: arms of slow orbs out through the ring and the petals, turning the
        // way the forms go; more arms and quicker as he weakens
        private static void Spiral(Entity host, S s, int dt, int stage)
        {
            if ((s.SpiralCool -= dt) > 0)
                return;
            s.SpiralCool = SpiralEvery[stage];
            var arms = SpiralArms[stage];
            s.SpiralA += s.Dir * SpiralTurn * Math.PI / 180;
            Strike.FireFrom(host, host.X, host.Y, SpiralShot, s.SpiralA, arms, Math.PI * 2 / arms);
        }

        private void Begin(Entity host, S s)
        {
            var options = new List<Attack> { Attack.Crossfire, Attack.Crossfire, Attack.Constellation, Attack.Collapse };
            // the pull now and then, never twice running
            if (s.Last != Attack.Pull && Random.Next(4) == 0)
                options.Add(Attack.Pull);
            options.RemoveAll(a => a == s.Last && a != Attack.Crossfire);
            // the first, always the Crossfire (Guard)
            s.Atk = s.Opened ? options[Random.Next(options.Count)] : Attack.Crossfire;
            s.AtkMs = 0;
            s.Pair = Random.Next(2);
            s.CollapseRed = s.CollapseVoid = false;
            if (s.Atk == Attack.Collapse)
            {
                // north and south one colour, east and west the other; he glows one of the two
                s.NorthLime = Random.Next(2) == 0;
                s.GlowLime = Random.Next(2) == 0;
                s.Floor.Paint(host, s.North, DaisFloor.Ground(host, s.NorthLime ? LimeTile : CyanTile));
                s.Floor.Paint(host, s.East, DaisFloor.Ground(host, s.NorthLime ? CyanTile : LimeTile));
                foreach (var f in s.Forms)
                    DuatUtil.Flash(f, s.GlowLime ? DuatUtil.Lime : DuatUtil.Cyan);
            }
        }

        // two forms opposite each other mark the line between them, then fire at each other
        private static bool Crossfire(Entity host, S s, int stage, int dt)
        {
            if (s.Forms.Count < 4)
                return true;
            var pairs = stage >= 2 ? new[] { 0, 1 } : new[] { s.Pair };
            foreach (var p in pairs)
            {
                var (a, b) = (s.Forms[p], s.Forms[p + 2]);
                if (s.AtkMs < CrossWarnMs)
                {
                    // the line, following them as they go
                    if (s.AtkMs / 200 != (s.AtkMs - dt) / 200 || s.AtkMs == dt)
                        DaisFloor.Line(host, a.X, a.Y, b.X, b.Y, 300, 0xFFE8F0FF);
                }
                else
                {
                    Strike.FireFrom(host, a.X, a.Y, Stream(s, p), At(a, b));
                    Strike.FireFrom(host, b.X, b.Y, Stream(s, p + 2), At(b, a));
                }
            }
            return s.AtkMs >= CrossWarnMs + CrossMs;
        }

        // lines from each form to the next, a square; then walls of shots along them
        private static bool Constellation(Entity host, S s, int dt)
        {
            var n = s.Forms.Count;
            if (n < 2)
                return true;
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (s.Forms[i], s.Forms[(i + 1) % n]);
                if (s.AtkMs < StarWarnMs)
                {
                    if (s.AtkMs / 250 != (s.AtkMs - dt) / 250 || s.AtkMs == dt)
                        DaisFloor.Line(host, a.X, a.Y, b.X, b.Y, 350, 0xFFB4C4FF, 0.45f, 1.6f);
                }
                else
                    Strike.FireFrom(host, a.X, a.Y, Stream(s, i), At(a, b));
            }
            return s.AtkMs >= StarWarnMs + StarMs;
        }

        // the petals in his two colours: the others flash red, then go to void a while
        private static bool Collapse(Entity host, S s, int dt)
        {
            var world = host.World;
            var wrong = s.NorthLime == s.GlowLime ? s.East : s.North;
            if (s.AtkMs < CollapseShowMs)
            {
                if (s.AtkMs / GlowMs != (s.AtkMs - dt) / GlowMs)
                    foreach (var f in s.Forms)
                        DuatUtil.Flash(f, s.GlowLime ? DuatUtil.Lime : DuatUtil.Cyan);
                if (s.AtkMs == dt)
                    DuatUtil.Say(world, host, DuatUtil.Kheperu, s.GlowLime ? "Lime. Stand where I glow." : "Cyan. Stand where I glow.");
                return false;
            }
            if (s.AtkMs < CollapseShowMs + CollapseRedMs)
            {
                if (s.AtkMs / 200 != (s.AtkMs - dt) / 200)
                {
                    s.CollapseRed = !s.CollapseRed;
                    s.Floor.Paint(host, wrong, DaisFloor.Ground(host, s.CollapseRed ? Danger : (s.NorthLime == (wrong == s.North) ? LimeTile : CyanTile)));
                }
                return false;
            }
            if (!s.CollapseVoid)
            {
                s.CollapseVoid = true;
                s.Floor.Paint(host, wrong, DaisFloor.Ground(host, VoidTile));
                var hit = wrong.ToHashSet();
                foreach (var p in DuatUtil.Living(world))
                    if (hit.Contains(((int)p.X, (int)p.Y)))
                        DuatUtil.Hurt(p, (int)(CollapseHit * ((host as Enemy)?.DamageScale ?? 1)), host);
                world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
                return false;
            }
            if (s.AtkMs < CollapseShowMs + CollapseRedMs + CollapseVoidMs)
                return false;
            s.Floor.Paint(host, s.North, 0);
            s.Floor.Paint(host, s.East, 0);
            return true;
        }

        // all four fire slow fans in at the void, each wave turned half a gap from the last
        private static bool Pull(Entity host, S s, int dt)
        {
            var wave = s.AtkMs / PullEvery;
            if (wave < PullWaves && (s.AtkMs - dt) / PullEvery != wave || s.AtkMs == dt)
            {
                var off = (wave % 2) * 7 * Math.PI / 180;
                foreach (var f in s.Forms)
                {
                    var a = Math.Atan2(DuatLayout.CentreY - f.Y, DuatLayout.CentreX - f.X) + off;
                    Strike.FireFrom(host, f.X, f.Y, PullShot, a, 5, 14 * Math.PI / 180);
                }
            }
            return s.AtkMs >= PullWaves * PullEvery + 600;
        }

        // now and then a light in the ring: standing in it heals
        private static void Light(Entity host, S s, int dt)
        {
            if (s.LightLeft >= 0)
            {
                s.LightLeft -= dt;
                if ((s.LightTick -= dt) <= 0)
                {
                    s.LightTick = LightTickMs;
                    DaisFloor.Heal(host.World, s.LightX, s.LightY, LightR, LightHeal);
                }
                return;
            }
            if ((s.LightCool -= dt) > 0)
                return;
            s.LightCool = LightEvery;
            s.LightLeft = LightMs;
            var a = Random.NextDouble() * Math.PI * 2;
            var r = (VoidR + RingR) / 2;
            (s.LightX, s.LightY) = (DuatLayout.CentreX + (float)Math.Cos(a) * r, DuatLayout.CentreY + (float)Math.Sin(a) * r);
            Strike.Mark(host, new Position(s.LightX, s.LightY), LightR, LightMs, DuatUtil.Gold, KeeperMark.Tint);
            Strike.Mark(host, new Position(s.LightX, s.LightY), LightR, LightMs, DuatUtil.Gold, KeeperMark.Ring);
        }
    }
}
