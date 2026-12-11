using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    // Season 3 of the Arena ("The Shifting Ring", ARENA-SEASON-3-PLAN.md): the ring's floor takes a
    // new shape every tenth wave, a stage, and holds it still until the next. Waves 1 to 10 are the
    // Proving Ground, the floor as the map has it (Arena Sky.jm, tools/build_arena_sky.py); each
    // ten after is a stage drawn at random from a pool that gets harder as the waves go up
    // (TierOf). DoomedBattleArena runs the change (FloorMorph) in the break before the stage's
    // first wave.
    //
    // Every stage keeps a solid dais of DaisRadius round the middle with nothing standing on it, so
    // the chests, the Oryxes and the Empowered bosses always have floor. Each has a size of its own
    // (Size), from 18 squares out to 29.5: the floor within OwnRadius of the middle is the stage's;
    // the moat, the walls and the gateways beyond never change. Nothing opens to the sky: what a
    // stage leaves, between its shapes and round it out to the moat, is the moat's lava (Fill),
    // and a causeway of the stage's floor (5 wide) on each axis joins it to the gateways.
    public enum ArenaStage : byte
    {
        ProvingGround = 0,
        // tier 1: open layouts
        ShatteredIsles = 1,
        Crossroads = 2,
        Bloom = 3,
        // tier 2: hurting and hindering ground
        MoltenCross = 4,
        TidalRing = 5,
        Frostglass = 6,
        // tier 3: little floor
        NarrowHalo = 7,
        SerpentCoil = 8,
        ShatteredCrown = 9,
    }

    public static class ArenaStages
    {
        // the floor the stages own: within this of the middle (the moat and walls lie beyond)
        public const double OwnRadius = 30.5;
        // the morph's square of squares round the middle
        public const int MorphReach = 31;
        public const double DaisRadius = 6;
        // the causeways: this many squares either side of the axis
        public const int CausewayHalf = 2;
        // what fills the floor a stage leaves: the moat's lava
        public const string Fill = "Crystal Lava";

        // how far from the middle the stage reaches (the Proving Ground: out to the walls)
        public static double Size(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles => 26.5,
            ArenaStage.Crossroads => 29.5,
            ArenaStage.Bloom => 18,
            ArenaStage.MoltenCross => 29.5,
            ArenaStage.TidalRing => 24,
            ArenaStage.Frostglass => 20,
            ArenaStage.NarrowHalo => 19.6,
            ArenaStage.SerpentCoil => 28,
            ArenaStage.ShatteredCrown => 25.5,
            _ => OwnRadius,
        };

        public static readonly ArenaStage[] All = Enum.GetValues<ArenaStage>().Where(s => s != ArenaStage.ProvingGround).ToArray();

        public static int Tier(ArenaStage s) => s switch
        {
            ArenaStage.ProvingGround => 0,
            ArenaStage.ShatteredIsles or ArenaStage.Crossroads or ArenaStage.Bloom => 1,
            ArenaStage.MoltenCross or ArenaStage.TidalRing or ArenaStage.Frostglass => 2,
            _ => 3,
        };

        public static string Title(ArenaStage s) => s switch
        {
            ArenaStage.ProvingGround => "The Proving Ground",
            ArenaStage.ShatteredIsles => "The Shattered Isles",
            ArenaStage.Crossroads => "The Crossroads",
            ArenaStage.Bloom => "The Bloom",
            ArenaStage.MoltenCross => "The Molten Cross",
            ArenaStage.TidalRing => "The Tidal Ring",
            ArenaStage.Frostglass => "The Frostglass",
            ArenaStage.NarrowHalo => "The Narrow Halo",
            ArenaStage.SerpentCoil => "The Serpent Coil",
            ArenaStage.ShatteredCrown => "The Shattered Crown",
            _ => "",
        };

        // what the stage asks of players, for the chat line (the Rust client words its own)
        public static string Hint(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles => "The ring breaks into isles.",
            ArenaStage.Crossroads => "Four roads and a ring to run.",
            ArenaStage.Bloom => "Pillars rise in petals.",
            ArenaStage.MoltenCross => "Lava splits the ring in four.",
            ArenaStage.TidalRing => "The deep water slows and stings.",
            ArenaStage.Frostglass => "The ice won't let you stop.",
            ArenaStage.NarrowHalo => "Only a thin halo remains.",
            ArenaStage.SerpentCoil => "One long road, lava beside it.",
            ArenaStage.ShatteredCrown => "Small isles, the narrowest bridges.",
            _ => "",
        };

        // the stage that waves `wave` fall in: 0 for waves 1 to 10, 1 for 11 to 20...
        public static int IndexOf(int wave) => Math.Max(0, (Math.Max(1, wave) - 1) / 10);

        public static int FirstWave(int index) => index * 10 + 1;

        // which pool a stage is drawn from by its first wave: tier 1 to wave 30, tier 2 to 50,
        // tier 3 after; from wave 71 tiers 2 and 3 together
        public static int[] PoolFor(int index)
        {
            var wave = FirstWave(index);
            if (index <= 0)
                return Array.Empty<int>();
            return wave <= 30 ? new[] { 1 } : wave <= 50 ? new[] { 2 } : wave <= 70 ? new[] { 3 } : new[] { 2, 3 };
        }

        public static ArenaStage[] Pool(int index)
        {
            var tiers = PoolFor(index);
            return All.Where(s => tiers.Contains(Tier(s))).ToArray();
        }

        // ---- the shapes ----

        private enum Kind { Sky, Floor, Accent, Hazard, Water, Shallow, Ice, Pillar }

        // a stage's grounds: floor, accent, rim (floor beside the sky), hazard, water, shallows, ice
        private sealed record Palette(string Floor, string Accent, string Rim, string Hazard = null,
            string Water = null, string Shallow = null, string Ice = null, string Pillar = null);

        private static Palette PaletteOf(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles or ArenaStage.ShatteredCrown => new("Apex Marble", "Apex Sigil", "Apex Rim"),
            ArenaStage.Crossroads => new("Orrery Dial", "Dial Numeral", "Orrery Rim"),
            ArenaStage.Bloom => new("Bastion Flagstone", "Bastion Inlay", "Bastion Rim", Pillar: "Bastion Pillar"),
            ArenaStage.MoltenCross or ArenaStage.SerpentCoil => new("Foundry Plate", "Cooling Slag", "Foundry Rim", Hazard: "Forge Lava"),
            ArenaStage.TidalRing => new("Sanctum Mosaic", "Coral Isle", "Sanctum Rim", Water: "Deep Tide", Shallow: "Sanctum Shallows"),
            ArenaStage.Frostglass => new("Threshold Stone", "Threshold Stone", "Threshold Rim", Ice: "LH Ice Tile"),
            _ => new("Unbound Marble", "Apex Sigil", "Unbound Rim"),
        };

        private static double Ang(double a, double b)
        {
            var d = (a - b) % (2 * Math.PI);
            if (d < -Math.PI) d += 2 * Math.PI;
            if (d > Math.PI) d -= 2 * Math.PI;
            return Math.Abs(d);
        }

        private static double Hyp(double x, double y) => Math.Sqrt(x * x + y * y);

        // how far (dx, dy) is from the segment a-b
        private static double ToSegment(double dx, double dy, (double X, double Y) a, (double X, double Y) b)
        {
            var (vx, vy) = (b.X - a.X, b.Y - a.Y);
            var t = Math.Clamp(((dx - a.X) * vx + (dy - a.Y) * vy) / (vx * vx + vy * vy), 0, 1);
            return Hyp(dx - (a.X + t * vx), dy - (a.Y + t * vy));
        }

        private static (double X, double Y) Polar(double r, double a) => (Math.Cos(a) * r, Math.Sin(a) * r);

        // what the stage makes of the square (dx, dy) from the middle
        private static Kind Shape(ArenaStage s, int dx, int dy)
        {
            var r = Hyp(dx, dy);
            if (r > Size(s))
                return Kind.Sky;
            var a = Math.Atan2(dy, dx);
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            // the dais, its ring of accent
            if (r <= DaisRadius)
                return s == ArenaStage.Bloom && Math.Abs(r - 3) < 0.5 || s != ArenaStage.Bloom && Math.Abs(r - 4.5) < 0.5 ? Kind.Accent : Kind.Floor;
            switch (s)
            {
                case ArenaStage.ShatteredIsles:
                {
                    for (var k = 0; k < 6; k++)
                    {
                        var ka = Math.PI / 3 * k + Math.PI / 6;
                        var c = Polar(21, ka);
                        var d = Hyp(dx - c.X, dy - c.Y);
                        if (d <= 5.5)
                            return d <= 1.5 ? Kind.Accent : Kind.Floor;
                        // the bridge out to it, 3 wide
                        if (r < 17 && Ang(a, ka) * r <= 1.5)
                            return Kind.Floor;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.Crossroads:
                {
                    var ring = r >= 25;
                    if (minor <= 4)
                        return minor == 0 && major % 3 == 0 ? Kind.Accent : Kind.Floor;
                    if (ring)
                        return Math.Abs(r - 27.2) < 0.5 && Ang(a, Math.Round(a / (Math.PI / 6)) * (Math.PI / 6)) * r < 0.6 ? Kind.Accent : Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.Bloom:
                {
                    // two rings of petals: eight walls of pillars at 10 (each 30 degrees, gaps of
                    // 15), and eight at 15 turned half a petal
                    if (Math.Abs(r - 10) < 0.5 && Ang(a, Math.Round((a - Math.PI / 8) / (Math.PI / 4)) * (Math.PI / 4) + Math.PI / 8) <= Math.PI / 12)
                        return Kind.Pillar;
                    if (Math.Abs(r - 15) < 0.5 && Ang(a, Math.Round(a / (Math.PI / 4)) * (Math.PI / 4)) <= Math.PI / 12)
                        return Kind.Pillar;
                    return Math.Abs(r - 12.5) < 0.5 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.MoltenCross:
                {
                    // lava along both diagonals, 3 wide; a plate across them every fifth square
                    var diag = Math.Abs(dx - dy) <= 1 || Math.Abs(dx + dy) <= 1;
                    if (diag)
                        return major % 5 == 0 ? Kind.Accent : Kind.Hazard;
                    return Kind.Floor;
                }
                case ArenaStage.TidalRing:
                {
                    if (r < 9)
                        return r > 7.8 ? Kind.Accent : Kind.Floor;
                    if (r < 16)
                        return minor <= 1 ? Kind.Shallow : Kind.Water;
                    return Math.Abs(r - 16.5) < 0.5 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.Frostglass:
                {
                    // ice, with stone to stop on: a patch 3 squares across every 8
                    var px = ((dx + 1) % 8 + 8) % 8;
                    var py = ((dy + 1) % 8 + 8) % 8;
                    return px <= 2 && py <= 2 ? Kind.Floor : Kind.Ice;
                }
                case ArenaStage.NarrowHalo:
                {
                    if (r >= 17 && r <= 19.6)
                        return Math.Abs(r - 18.3) < 0.5 && major % 4 == 0 ? Kind.Accent : Kind.Floor;
                    if (r < 17 && minor <= 1)
                        return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.SerpentCoil:
                {
                    // a coil out from the dais, its turns 8 apart: the road 4 wide, lava on its inner edge
                    const double pitch = 8;
                    var turn = (a + Math.PI) / (2 * Math.PI); // 0 to 1 round
                    var best = double.MaxValue;
                    for (var n = 0; n < 3; n++)
                    {
                        var at = DaisRadius + pitch * (turn + n);
                        var off = r - at;
                        if (Math.Abs(off) < Math.Abs(best))
                            best = off;
                    }
                    if (best >= -1.5 && best <= 2.5)
                        return Math.Abs(best - 0.5) < 0.5 && major % 6 == 0 ? Kind.Accent : Kind.Floor;
                    if (best >= -2.5 && best < -1.5)
                        return Kind.Hazard;
                    // the road's start, from the dais
                    if (r < DaisRadius + 2 && turn < 0.2)
                        return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.ShatteredCrown:
                {
                    var inner = Enumerable.Range(0, 4).Select(k => Polar(12, Math.PI / 4 + Math.PI / 2 * k)).ToArray();
                    var outer = Enumerable.Range(0, 4).Select(k => Polar(22, Math.PI / 2 * k)).ToArray();
                    foreach (var c in inner.Concat(outer))
                    {
                        var d = Hyp(dx - c.X, dy - c.Y);
                        if (d <= 3.2)
                            return d <= 0.8 ? Kind.Accent : Kind.Floor;
                    }
                    for (var k = 0; k < 4; k++)
                    {
                        if (ToSegment(dx, dy, (0, 0), inner[k]) <= 0.75
                            || ToSegment(dx, dy, inner[k], outer[k]) <= 0.75
                            || ToSegment(dx, dy, inner[k], outer[(k + 1) % 4]) <= 0.75)
                            return Kind.Floor;
                    }
                    return Kind.Sky;
                }
                default:
                    return Kind.Floor;
            }
        }

        private static bool Ground(Kind k) => k != Kind.Sky;

        // what the stage puts on (dx, dy): its ground (null: the sky) and what stands on it
        public static ArenaForms.Look Want(ArenaStage s, int dx, int dy)
        {
            var kind = Shape(s, dx, dy);
            if (kind == Kind.Sky)
                return new ArenaForms.Look(null);
            var p = PaletteOf(s);
            var edge = !Ground(Shape(s, dx + 1, dy)) || !Ground(Shape(s, dx - 1, dy)) || !Ground(Shape(s, dx, dy + 1)) || !Ground(Shape(s, dx, dy - 1));
            return kind switch
            {
                Kind.Hazard => new ArenaForms.Look(p.Hazard ?? p.Floor),
                Kind.Water => new ArenaForms.Look(p.Water ?? p.Floor),
                Kind.Shallow => new ArenaForms.Look(p.Shallow ?? p.Floor),
                Kind.Ice => new ArenaForms.Look(edge ? p.Rim : p.Ice ?? p.Floor),
                Kind.Pillar => new ArenaForms.Look(p.Floor, p.Pillar),
                Kind.Accent => new ArenaForms.Look(edge ? p.Rim : p.Accent),
                _ => new ArenaForms.Look(edge ? p.Rim : p.Floor),
            };
        }

        // whether the stage's square can be stood on (where a causeway ends)
        private static bool Footing(Kind k) => k is Kind.Floor or Kind.Accent or Kind.Ice or Kind.Shallow;

        // whether (dx, dy) is the stage's to change: within OwnRadius of the middle
        public static bool Owned(int dx, int dy) => Hyp(dx, dy) <= OwnRadius;

        // the whole stage, every square it owns: the shape, the moat's lava where it leaves sky,
        // then a causeway of its floor in from the moat on each axis to the first footing; floor
        // that can't be walked to from the middle is filled too
        public static Dictionary<(int, int), ArenaForms.Look> Layout(ArenaStage s)
        {
            var all = new Dictionary<(int, int), ArenaForms.Look>();
            var floor = PaletteOf(s).Floor;
            for (var dy = -MorphReach; dy <= MorphReach; dy++)
                for (var dx = -MorphReach; dx <= MorphReach; dx++)
                    if (Owned(dx, dy))
                        all[(dx, dy)] = Want(s, dx, dy) is { Ground: not null } look ? look : new ArenaForms.Look(Fill);
            foreach (var (ux, uy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                for (var d = (int)OwnRadius; d > DaisRadius; d--)
                {
                    if (Footing(Shape(s, ux * d, uy * d)))
                        break;
                    for (var across = -CausewayHalf; across <= CausewayHalf; across++)
                    {
                        var (x, y) = (ux * d + uy * across, uy * d + ux * across);
                        if (Owned(x, y))
                            all[(x, y)] = new ArenaForms.Look(floor);
                    }
                }
            var seen = new HashSet<(int, int)> { (0, 0) };
            var todo = new Queue<(int, int)>(seen);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (all.TryGetValue(q, out var l) && l.Ground != Fill && seen.Add(q))
                        todo.Enqueue(q);
            }
            foreach (var k in all.Keys.Where(k => !seen.Contains(k) && all[k].Ground != Fill).ToList())
                all[k] = new ArenaForms.Look(Fill);
            return all;
        }

        // the form's name, for FloorMorph (null: the floor as the map has it)
        public static string FormName(ArenaStage s) => s == ArenaStage.ProvingGround ? null : s.ToString();

        public static ArenaStage? Parse(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;
            var key = new string(name.Where(char.IsLetter).ToArray()).ToLowerInvariant();
            foreach (var s in Enum.GetValues<ArenaStage>())
            {
                var title = new string(Title(s).Where(char.IsLetter).ToArray()).ToLowerInvariant();
                var id = s.ToString().ToLowerInvariant();
                if (key == id || key == title || title.EndsWith(key) && key.Length >= 4)
                    return s;
            }
            return null;
        }

        private static readonly Dictionary<ArenaStage, Dictionary<(int, int), ArenaForms.Look>> Layouts = new();

        // a stage's layout by its form's name (FloorMorph's), worked out once
        public static Dictionary<(int, int), ArenaForms.Look> LayoutOf(string form)
        {
            if (form == null || !Enum.TryParse<ArenaStage>(form, out var s))
                return new Dictionary<(int, int), ArenaForms.Look>();
            lock (Layouts)
            {
                if (!Layouts.TryGetValue(s, out var layout))
                    Layouts[s] = layout = Layout(s);
                return layout;
            }
        }
    }

    // Draws an Arena game's stages, one for each ten waves and in order, so the break before a
    // shift can name what comes: each pool from a shuffled pile (none twice before the rest of it
    // have been), a new pile never starting with the stage just played.
    public sealed class ArenaStager
    {
        private readonly Random _rng;
        private readonly Dictionary<string, Queue<ArenaStage>> _piles = new();
        private readonly List<ArenaStage> _stages = new() { ArenaStage.ProvingGround };

        public ArenaStager(Random rng = null) => _rng = rng ?? new Random();

        public ArenaStage Stage(int index)
        {
            index = Math.Max(0, index);
            while (_stages.Count <= index)
                _stages.Add(Draw(_stages.Count));
            return _stages[index];
        }

        public ArenaStage ForWave(int wave) => Stage(ArenaStages.IndexOf(wave));

        // an admin's choice (/arenatest stage): the stage for this index from now on
        public void Set(int index, ArenaStage stage)
        {
            Stage(index);
            _stages[index] = stage;
        }

        private ArenaStage Draw(int index)
        {
            var pool = ArenaStages.Pool(index);
            var key = string.Join(",", ArenaStages.PoolFor(index));
            var last = _stages[^1];
            if (!_piles.TryGetValue(key, out var pile) || pile.Count == 0)
            {
                var all = pool.OrderBy(_ => _rng.Next()).ToList();
                if (all.Count > 1 && all[0] == last)
                    (all[0], all[^1]) = (all[^1], all[0]);
                _piles[key] = pile = new Queue<ArenaStage>(all);
            }
            return pile.Dequeue();
        }
    }
}
