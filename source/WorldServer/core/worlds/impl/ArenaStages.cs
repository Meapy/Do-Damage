using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    // Season 3 of the Arena ("The Shifting Ring", docs/plans/arena-season-3.md): the ring's floor takes a
    // new shape every tenth wave, a stage, and holds it still until the next. Waves 1 to 10 are the
    // Proving Ground, the floor as the map has it (Arena Sky.jm, tools/build_arena_sky.py); each
    // ten after is a stage drawn at random from a pool that gets harder as the waves go up
    // (PoolFor). DoomedBattleArena runs the change (FloorMorph) in the break before the stage's
    // first wave.
    //
    // No two draws look alike: each stage is drawn with a seed that turns and mirrors it, sizes it
    // (Size, give or take a tenth), and picks its counts (isles, petals, arms, rivers, gaps...),
    // its stone (Palette) and what stands on it (Variant). The form FloorMorph runs is
    // "<stage>:<seed>" (FormName).
    //
    // Every stage keeps a solid dais of DaisRadius round the middle with nothing standing on it, and
    // a step of floor out to StepReach along each axis, so the chests, the Oryxes and the Empowered
    // bosses always have floor. The floor within OwnRadius of the middle is the stage's; the moat,
    // the walls and the gateways beyond never change. Nothing opens to the sky: what a stage
    // leaves, between its shapes and round it out to the moat, is the moat's lava (Fill).
    public enum ArenaStage : byte
    {
        ProvingGround = 0,
        // tier 1: open layouts
        ShatteredIsles = 1,
        Crossroads = 2,
        Bloom = 3,
        TwinMoons = 10,
        Colonnade = 11,
        Orbits = 12,
        Courtyard = 13,
        // tier 2: hurting and hindering ground
        MoltenCross = 4,
        TidalRing = 5,
        Frostglass = 6,
        LavaRivers = 14,
        EmberSteps = 15,
        Marsh = 16,
        GlacierMaze = 17,
        // tier 3: little floor
        NarrowHalo = 7,
        SerpentCoil = 8,
        ShatteredCrown = 9,
        Galaxy = 18,
        Needle = 19,
        BrokenRim = 20,
        Archipelago = 21,
    }

    public static class ArenaStages
    {
        // the floor the stages own: within this of the middle (the moat and walls lie beyond)
        public const double OwnRadius = 30.5;
        // the morph's square of squares round the middle
        public const int MorphReach = 31;
        public const double DaisRadius = 6;
        // the steps out from the dais along each axis (the Oryxes stand 8 out)
        public const double StepReach = 9.5;
        // what fills the floor a stage leaves: the moat's lava
        public const string Fill = "Crystal Lava";
        // the stages that leave lava between their shapes keep solid floor this far out from the
        // middle (Cored), so a wave is fought there rather than balanced through
        public const double CoreRadius = 11;
        // the largest a stage may be (inside the moat)
        public const double MaxSize = 29.5;

        public static readonly ArenaStage[] All = Enum.GetValues<ArenaStage>().Where(s => s != ArenaStage.ProvingGround).ToArray();

        public static int Tier(ArenaStage s) => s switch
        {
            ArenaStage.ProvingGround => 0,
            ArenaStage.ShatteredIsles or ArenaStage.Crossroads or ArenaStage.Bloom or ArenaStage.TwinMoons
                or ArenaStage.Colonnade or ArenaStage.Orbits or ArenaStage.Courtyard => 1,
            ArenaStage.MoltenCross or ArenaStage.TidalRing or ArenaStage.Frostglass or ArenaStage.LavaRivers
                or ArenaStage.EmberSteps or ArenaStage.Marsh or ArenaStage.GlacierMaze => 2,
            _ => 3,
        };

        public static string Title(ArenaStage s) => s switch
        {
            ArenaStage.ProvingGround => "The Proving Ground",
            ArenaStage.ShatteredIsles => "The Shattered Isles",
            ArenaStage.Crossroads => "The Crossroads",
            ArenaStage.Bloom => "The Bloom",
            ArenaStage.TwinMoons => "The Twin Moons",
            ArenaStage.Colonnade => "The Colonnade",
            ArenaStage.Orbits => "The Orbits",
            ArenaStage.Courtyard => "The Courtyard",
            ArenaStage.MoltenCross => "The Molten Cross",
            ArenaStage.TidalRing => "The Tidal Ring",
            ArenaStage.Frostglass => "The Frostglass",
            ArenaStage.LavaRivers => "The Lava Rivers",
            ArenaStage.EmberSteps => "The Ember Steps",
            ArenaStage.Marsh => "The Marsh",
            ArenaStage.GlacierMaze => "The Glacier Maze",
            ArenaStage.NarrowHalo => "The Narrow Halo",
            ArenaStage.SerpentCoil => "The Serpent Coil",
            ArenaStage.ShatteredCrown => "The Shattered Crown",
            ArenaStage.Galaxy => "The Galaxy",
            ArenaStage.Needle => "The Needle",
            ArenaStage.BrokenRim => "The Broken Rim",
            ArenaStage.Archipelago => "The Archipelago",
            _ => "",
        };

        // what the stage asks of players, for the chat line (the Rust client words its own)
        public static string Hint(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles => "The ring breaks into isles.",
            ArenaStage.Crossroads => "Four roads and a ring to run.",
            ArenaStage.Bloom => "Pillars rise in petals.",
            ArenaStage.TwinMoons => "Great moons, and roads between them.",
            ArenaStage.Colonnade => "Rows of columns to fight between.",
            ArenaStage.Orbits => "Rings within rings, the roads turned.",
            ArenaStage.Courtyard => "Deep pools to go round, not through.",
            ArenaStage.MoltenCross => "Lava splits the ring.",
            ArenaStage.TidalRing => "The deep water slows and stings.",
            ArenaStage.Frostglass => "The ice won't let you stop.",
            ArenaStage.LavaRivers => "Rivers of lava wind across the floor.",
            ArenaStage.EmberSteps => "Stone steps over burning seams.",
            ArenaStage.Marsh => "Deep water lies in pools all round.",
            ArenaStage.GlacierMaze => "Ice and walls: mind your slide.",
            ArenaStage.NarrowHalo => "Only a thin halo remains.",
            ArenaStage.SerpentCoil => "One long road, lava beside it.",
            ArenaStage.ShatteredCrown => "Small isles, the narrowest bridges.",
            ArenaStage.Galaxy => "Arms curl out from the middle.",
            ArenaStage.Needle => "Thin roads and nothing else.",
            ArenaStage.BrokenRim => "A broken ring, a long way round.",
            ArenaStage.Archipelago => "Scattered isles on narrow paths.",
            _ => "",
        };

        // the stage that waves `wave` fall in: 0 for waves 1 to 10, 1 for 11 to 20...
        public static int IndexOf(int wave) => Math.Max(0, (Math.Max(1, wave) - 1) / 10);

        public static int FirstWave(int index) => index * 10 + 1;

        // which pool a stage is drawn from by its first wave: tier 1 to wave 30, tier 2 to 50,
        // tier 3 to 70; after that tiers 2 and 3 together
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

        private enum Kind { Sky, Floor, Accent, Hazard, Water, Shallow, Ice, Pillar, Pool }

        // a stone: its floor, accent, rim (floor beside the lava) and what stands on it
        private sealed record Palette(string Floor, string Accent, string Rim, string Obstacle);

        private static readonly Palette Apex = new("Apex Marble", "Apex Sigil", "Apex Rim", "Apex Obelisk");
        private static readonly Palette Orrery = new("Orrery Dial", "Dial Numeral", "Orrery Rim", "Orrery Pylon");
        private static readonly Palette Bastion = new("Bastion Flagstone", "Bastion Inlay", "Bastion Rim", "Bastion Pillar");
        private static readonly Palette Foundry = new("Foundry Plate", "Cooling Slag", "Foundry Rim", "Foundry Brazier");
        private static readonly Palette Sanctum = new("Sanctum Mosaic", "Coral Isle", "Sanctum Rim", "Threshold Brazier");
        private static readonly Palette Threshold = new("Threshold Stone", "Apex Sigil", "Threshold Rim", "Threshold Brazier");
        private static readonly Palette Unbound = new("Unbound Marble", "Apex Sigil", "Unbound Rim", "Apex Obelisk");

        private const string Lava = "Forge Lava";
        private const string Grate = "Molten Grate";
        public const string Tide = "Deep Tide";
        private const string Shallows = "Sanctum Shallows";
        private const string Ice = "LH Ice Tile";
        private const string Pond = "Deep Pool";

        // the stones a stage may be drawn in
        private static Palette[] Stones(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles or ArenaStage.ShatteredCrown or ArenaStage.Archipelago => new[] { Apex, Unbound, Threshold },
            ArenaStage.Crossroads or ArenaStage.Orbits or ArenaStage.Galaxy => new[] { Orrery, Unbound, Apex },
            ArenaStage.Bloom or ArenaStage.Colonnade or ArenaStage.Courtyard => new[] { Bastion, Threshold, Sanctum },
            ArenaStage.TwinMoons or ArenaStage.Needle or ArenaStage.BrokenRim => new[] { Unbound, Apex, Orrery, Bastion },
            ArenaStage.MoltenCross or ArenaStage.SerpentCoil or ArenaStage.LavaRivers or ArenaStage.EmberSteps => new[] { Foundry, Bastion, Threshold },
            ArenaStage.TidalRing or ArenaStage.Marsh => new[] { Sanctum, Threshold },
            ArenaStage.Frostglass or ArenaStage.GlacierMaze => new[] { Threshold, Unbound },
            ArenaStage.NarrowHalo => new[] { Unbound, Orrery, Apex },
            _ => new[] { Bastion },
        };

        // how far from the middle the stage reaches before it's sized (the Proving Ground: out to
        // the walls)
        public static double Size(ArenaStage s) => s switch
        {
            ArenaStage.ShatteredIsles => 26.5,
            ArenaStage.Crossroads => 29.5,
            ArenaStage.Bloom => 24,
            ArenaStage.TwinMoons => 28,
            ArenaStage.Colonnade => 24,
            ArenaStage.Orbits => 27,
            ArenaStage.Courtyard => 26,
            ArenaStage.MoltenCross => 29.5,
            ArenaStage.TidalRing => 24,
            ArenaStage.Frostglass => 23,
            ArenaStage.LavaRivers => 28,
            ArenaStage.EmberSteps => 26,
            ArenaStage.Marsh => 27,
            ArenaStage.GlacierMaze => 25,
            ArenaStage.NarrowHalo => 19.6,
            ArenaStage.SerpentCoil => 28,
            ArenaStage.ShatteredCrown => 25.5,
            ArenaStage.Galaxy => 27,
            ArenaStage.Needle => 26,
            ArenaStage.BrokenRim => 23.5,
            ArenaStage.Archipelago => 27,
            _ => OwnRadius,
        };

        // stages laid on a square grid turn by quarters only; the rest turn freely
        private static bool Square(ArenaStage s) => s is ArenaStage.Crossroads or ArenaStage.Frostglass
            or ArenaStage.Colonnade or ArenaStage.Courtyard or ArenaStage.EmberSteps;

        // One draw of a stage: everything its seed decides.
        private sealed class Variant
        {
            public readonly ArenaStage Stage;
            public readonly int Seed;
            public readonly double Turn, R, A, B;
            public readonly bool Flip;
            // a count (isles, petals, arms...) and a second one where a stage needs it
            public readonly int Count, Count2;
            public readonly Palette P;
            public readonly string Hazard;
            // isles and the paths between them, gaps and turns: worked out once
            public readonly List<(double X, double Y, double Rad)> Spots = new();
            public readonly List<((double X, double Y) From, (double X, double Y) To)> Links = new();
            public readonly List<(int Ring, double Angle)> Angles = new();

            public Variant(ArenaStage s, int seed)
            {
                Stage = s;
                Seed = seed;
                var rng = new Random(unchecked(seed * 31 + (int)s * 7919));
                Turn = Square(s) ? rng.Next(4) * Math.PI / 2 : rng.NextDouble() * 2 * Math.PI;
                Flip = rng.Next(2) == 0;
                R = Math.Min(MaxSize, Size(s) * (0.9 + 0.2 * rng.NextDouble()));
                A = rng.NextDouble();
                B = rng.NextDouble();
                var stones = Stones(s);
                P = stones[rng.Next(stones.Length)];
                Hazard = rng.Next(3) == 0 ? Grate : Lava;
                (Count, Count2) = s switch
                {
                    ArenaStage.ShatteredIsles => (rng.Next(5, 8), 0),
                    ArenaStage.Crossroads => (rng.Next(3), 0),
                    ArenaStage.Bloom => (rng.Next(6, 11), 0),
                    ArenaStage.TwinMoons => (rng.Next(3, 5), 0),
                    ArenaStage.Colonnade => (rng.Next(4, 7), 0),
                    ArenaStage.Orbits => (rng.Next(2, 4), rng.Next(3, 5)),
                    ArenaStage.MoltenCross => (rng.Next(2, 4), 0),
                    ArenaStage.TidalRing => (rng.Next(3, 6), 0),
                    ArenaStage.Frostglass => (rng.Next(7, 10), 0),
                    ArenaStage.LavaRivers => (rng.Next(2, 4), 0),
                    ArenaStage.EmberSteps => (rng.Next(6, 8), 0),
                    ArenaStage.GlacierMaze => (rng.Next(3, 5), 0),
                    ArenaStage.NarrowHalo => (rng.Next(3, 6), 0),
                    ArenaStage.ShatteredCrown => (rng.Next(3, 6), 0),
                    ArenaStage.Galaxy => (rng.Next(3, 6), 0),
                    ArenaStage.Needle => (rng.Next(3, 7), 0),
                    ArenaStage.BrokenRim => (rng.Next(3, 6), rng.Next(3, 5)),
                    _ => (0, 0),
                };
                switch (s)
                {
                    case ArenaStage.Orbits:
                    case ArenaStage.LavaRivers:
                        // each level's spokes, or each river, turned its own way
                        for (var i = 0; i <= Count; i++)
                            Angles.Add((i, rng.NextDouble() * 2 * Math.PI));
                        break;
                    case ArenaStage.GlacierMaze:
                        // the gaps in each of three rings of walls
                        for (var ring = 0; ring < 3; ring++)
                            for (var i = 0; i < Count; i++)
                                Angles.Add((ring, rng.NextDouble() * 2 * Math.PI));
                        break;
                    case ArenaStage.BrokenRim:
                        // the rim's gaps spread round it, then the spokes out to it, each as far
                        // from a gap as a few tries find
                        for (var i = 0; i < Count; i++)
                            Angles.Add((0, (i + 0.15 + 0.7 * rng.NextDouble()) * 2 * Math.PI / Count));
                        var gaps = Angles.Select(g => g.Angle).ToList();
                        for (var i = 0; i < Count2; i++)
                        {
                            var (best, room) = (0.0, -1.0);
                            for (var tries = 0; tries < 24; tries++)
                            {
                                var a = rng.NextDouble() * 2 * Math.PI;
                                var r = gaps.Concat(Angles.Where(g => g.Ring == 1).Select(g => g.Angle)).Min(g => Ang(g, a));
                                if (r > room)
                                    (best, room) = (a, r);
                            }
                            Angles.Add((1, best));
                        }
                        break;
                    case ArenaStage.Archipelago:
                        Scatter(rng);
                        break;
                }
            }

            // isles scattered over the floor, each joined to the nearest of those already joined
            // (a tree from the dais) by a path about 5 wide
            private void Scatter(Random rng)
            {
                var nodes = new List<(double X, double Y, double Rad)> { (0, 0, CoreRadius) };
                for (var tries = 0; tries < 400 && nodes.Count < 16; tries++)
                {
                    var r = 15 + (R - 4 - 15) * Math.Sqrt(rng.NextDouble());
                    var (x, y) = Polar(r, rng.NextDouble() * 2 * Math.PI);
                    var rad = 4 + 1.5 * rng.NextDouble();
                    if (nodes.All(n => Hyp(n.X - x, n.Y - y) >= n.Rad + rad + 3))
                        nodes.Add((x, y, rad));
                }
                var joined = new List<int> { 0 };
                var left = Enumerable.Range(1, nodes.Count - 1).ToList();
                while (left.Count > 0)
                {
                    var (from, to) = joined.SelectMany(j => left.Select(l => (j, l)))
                        .OrderBy(p => Hyp(nodes[p.j].X - nodes[p.l].X, nodes[p.j].Y - nodes[p.l].Y)).First();
                    Links.Add(((nodes[from].X, nodes[from].Y), (nodes[to].X, nodes[to].Y)));
                    joined.Add(to);
                    left.Remove(to);
                }
                Spots.AddRange(nodes.Skip(1));
            }
        }

        private static double Ang(double a, double b)
        {
            var d = (a - b) % (2 * Math.PI);
            if (d < -Math.PI) d += 2 * Math.PI;
            if (d > Math.PI) d -= 2 * Math.PI;
            return Math.Abs(d);
        }

        private static double Hyp(double x, double y) => Math.Sqrt(x * x + y * y);

        private static int Mod(int a, int m) => (a % m + m) % m;

        // how far (x, y) is from the segment a-b
        private static double ToSegment(double x, double y, (double X, double Y) a, (double X, double Y) b)
        {
            var (vx, vy) = (b.X - a.X, b.Y - a.Y);
            var len = vx * vx + vy * vy;
            var t = len == 0 ? 0 : Math.Clamp(((x - a.X) * vx + (y - a.Y) * vy) / len, 0, 1);
            return Hyp(x - (a.X + t * vx), y - (a.Y + t * vy));
        }

        private static (double X, double Y) Polar(double r, double a) => (Math.Cos(a) * r, Math.Sin(a) * r);

        // the nearest of `count` angles evenly round the circle, starting at `from`
        private static double Nearest(double a, int count, double from = 0) =>
            Math.Round((a - from) / (2 * Math.PI / count)) * (2 * Math.PI / count) + from;

        // smooth noise from 0 to 1, in blobs about `cell` squares across
        private static double Noise(int seed, double x, double y, double cell)
        {
            var (gx, gy) = (Math.Floor(x / cell), Math.Floor(y / cell));
            var (fx, fy) = (x / cell - gx, y / cell - gy);
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            double H(double i, double j)
            {
                unchecked
                {
                    var h = (uint)seed * 374761393u + (uint)(int)i * 668265263u + (uint)(int)j * 2246822519u;
                    h = (h ^ (h >> 13)) * 1274126177u;
                    return (h ^ (h >> 16)) / (double)uint.MaxValue;
                }
            }
            var top = H(gx, gy) * (1 - fx) + H(gx + 1, gy) * fx;
            var bottom = H(gx, gy + 1) * (1 - fx) + H(gx + 1, gy + 1) * fx;
            return top * (1 - fy) + bottom * fy;
        }

        // the stages made of shapes over the lava, which keep a solid core (CoreRadius)
        private static bool Cored(ArenaStage s) => s is ArenaStage.ShatteredIsles or ArenaStage.Crossroads
            or ArenaStage.TwinMoons or ArenaStage.Orbits or ArenaStage.NarrowHalo or ArenaStage.SerpentCoil
            or ArenaStage.ShatteredCrown or ArenaStage.Galaxy or ArenaStage.Needle or ArenaStage.BrokenRim
            or ArenaStage.Archipelago;

        // what the draw makes of the square (dx, dy) from the middle
        private static Kind Shape(Variant v, int dx, int dy)
        {
            // turned and mirrored
            var (fx, fy) = v.Flip ? (-(double)dx, (double)dy) : (dx, (double)dy);
            var (c, sn) = (Math.Cos(v.Turn), Math.Sin(v.Turn));
            var (x, y) = (fx * c + fy * sn, -fx * sn + fy * c);
            var r = Hyp(x, y);
            var R = v.R;
            if (r > R)
                return Kind.Sky;
            var a = Math.Atan2(y, x);
            var (ix, iy) = ((int)Math.Round(x), (int)Math.Round(y));
            var (ax, ay) = (Math.Abs(ix), Math.Abs(iy));
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            // the dais, its ring of accent
            if (r <= DaisRadius)
                return Math.Abs(r - 4.5) < 0.5 ? Kind.Accent : Kind.Floor;
            // the solid floor round it, its edge picked out
            if (Cored(v.Stage) && r <= CoreRadius)
                return Math.Abs(r - (CoreRadius - 0.5)) < 0.5 && Ang(a, Nearest(a, 12)) * r < 0.6 ? Kind.Accent : Kind.Floor;
            switch (v.Stage)
            {
                case ArenaStage.ShatteredIsles:
                {
                    var rad = 6 + 1.5 * v.A;
                    var ring = R - rad;
                    for (var k = 0; k < v.Count; k++)
                    {
                        var ka = 2 * Math.PI * k / v.Count;
                        var (cx, cy) = Polar(ring, ka);
                        var d = Hyp(x - cx, y - cy);
                        if (d <= rad)
                            return d <= 1.5 ? Kind.Accent : Kind.Floor;
                        // the bridge out to it, 5 wide
                        if (r < ring - rad + 1 && Ang(a, ka) * r <= 2.5)
                            return Kind.Floor;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.Crossroads:
                {
                    var w = 4 + v.Count;
                    if (minor <= w)
                        return minor == 0 && major % 3 == 0 ? Kind.Accent : Kind.Floor;
                    var inner = R - 7 - v.B;
                    if (r >= inner)
                        return Math.Abs(r - (inner + R) / 2) < 0.5 && Ang(a, Nearest(a, 12)) * r < 0.6 ? Kind.Accent : Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.Bloom:
                {
                    // two rings of petals, the outer turned half a petal; each petal a third of its share
                    var n = v.Count;
                    var width = Math.PI / n / 1.5;
                    var (r1, r2) = (R * 0.55, R * 0.83);
                    if (Math.Abs(r - r1) < 0.5 && Ang(a, Nearest(a, n, Math.PI / n)) <= width)
                        return Kind.Pillar;
                    if (Math.Abs(r - r2) < 0.5 && Ang(a, Nearest(a, n)) <= width)
                        return Kind.Pillar;
                    return Math.Abs(r - (r1 + r2) / 2) < 0.5 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.TwinMoons:
                {
                    var mr = 10 + 2 * v.A;
                    for (var k = 0; k < v.Count; k++)
                    {
                        var (cx, cy) = Polar(R - mr, 2 * Math.PI * k / v.Count);
                        var d = Hyp(x - cx, y - cy);
                        if (d <= mr)
                            return Math.Abs(d - (mr - 2)) < 0.5 || d < 1.2 ? Kind.Accent : Kind.Floor;
                        if (ToSegment(x, y, (0, 0), (cx, cy)) <= 5)
                            return Kind.Floor;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.Colonnade:
                {
                    var g = v.Count;
                    if (Mod(ix, g) == 0 && Mod(iy, g) == 0 && r > DaisRadius + 1.5 && r < R - 1.5)
                        return Kind.Pillar;
                    return Math.Abs(r - (R - 3)) < 0.5 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.Orbits:
                {
                    // up to `Count` rings out to the rim, about 5 wide and at least 7 apart (no
                    // thread of lava between them; where only one fits, one broad band), each
                    // joined to what's inside it by `Count2` spokes turned their own way
                    var (first, last) = (CoreRadius + 7, R - 2.4);
                    var n = Math.Max(1, Math.Min(v.Count, 1 + (int)((last - first) / 7)));
                    var half = n == 1 ? (last - first) / 2 + 2.4 : 2.4;
                    var inside = CoreRadius;
                    for (var i = 0; i < n; i++)
                    {
                        var ring = n == 1 ? (first + last) / 2 : first + (last - first) * i / (n - 1);
                        if (Math.Abs(r - ring) <= half)
                            return Math.Abs(r - ring) < 0.5 && Ang(a, Nearest(a, 16)) * r < 0.6 ? Kind.Accent : Kind.Floor;
                        if (r > inside && r < ring && Ang(a, Nearest(a, v.Count2, v.Angles[i].Angle)) * r <= 2.5)
                            return Kind.Floor;
                        inside = ring;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.Courtyard:
                {
                    var half = R * 0.8;
                    if (major > half)
                        return Kind.Sky;
                    var cc = R * 0.42;
                    var p = 3.5 + 1.5 * v.A;
                    foreach (var (sx, sy) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                    {
                        var d = Hyp(Math.Max(Math.Abs(x - sx * cc) - p + 1.5, 0), Math.Max(Math.Abs(y - sy * cc) - p + 1.5, 0));
                        if (d <= 1.5)
                            return Kind.Pool;
                        if (d <= 2.5)
                            return Kind.Accent;
                    }
                    // braziers at the corners
                    if (ax == (int)half - 2 && ay == (int)half - 2)
                        return Kind.Pillar;
                    return major == (int)half ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.MoltenCross:
                {
                    // lava along `Count` lines through the middle, 3 wide; a plate across every fifth square
                    for (var k = 0; k < v.Count; k++)
                    {
                        var t = Math.PI * k / v.Count + Math.PI / 4;
                        if (Math.Abs(x * Math.Sin(t) - y * Math.Cos(t)) <= 1.3)
                            return (int)Math.Round(r) % 5 == 0 ? Kind.Accent : Kind.Hazard;
                    }
                    return Kind.Floor;
                }
                case ArenaStage.TidalRing:
                {
                    var (w0, w1) = (9.0, R - 7.5);
                    if (r < w0)
                        return r > w0 - 1.2 ? Kind.Accent : Kind.Floor;
                    if (r < w1)
                        return Ang(a, Nearest(a, v.Count)) * r <= 1.3 ? Kind.Shallow : Kind.Water;
                    return Math.Abs(r - (w1 + 0.5)) < 0.5 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.Frostglass:
                {
                    // ice, with stone to stop on: a patch 3 squares across every few
                    var s = v.Count;
                    return Mod(ix + 1, s) <= 2 && Mod(iy + 1, s) <= 2 ? Kind.Floor : Kind.Ice;
                }
                case ArenaStage.LavaRivers:
                {
                    for (var k = 0; k < v.Count; k++)
                    {
                        var t = Math.PI * k / v.Count + v.Angles[k].Angle * 0.2;
                        var along = x * Math.Cos(t) + y * Math.Sin(t);
                        var across = -x * Math.Sin(t) + y * Math.Cos(t);
                        var amp = 3 + 2.5 * v.B;
                        var wave = amp * Math.Sin(along / (4.5 + 1.5 * v.A) + v.Angles[k].Angle);
                        if (Math.Abs(across - wave) <= 1.3 && r > DaisRadius + 1.5)
                            return Mod((int)Math.Round(along), 7) <= 1 ? Kind.Accent : Kind.Hazard; // a ford 2 thick
                    }
                    return Kind.Floor;
                }
                case ArenaStage.EmberSteps:
                {
                    // burning seams round square cells, a stone step over each side's middle (so
                    // the monsters, who keep off the lava, can cross too)
                    var cell = v.Count + 1;
                    var (sx, sy) = (Mod(ix, cell) == 0, Mod(iy, cell) == 0);
                    if (sx && sy)
                        return Kind.Hazard;
                    if (sx || sy)
                        return Mod(sx ? iy : ix, cell) == cell / 2 ? Kind.Accent : Kind.Hazard;
                    return Mod(ix, cell) == cell / 2 && Mod(iy, cell) == cell / 2 ? Kind.Accent : Kind.Floor;
                }
                case ArenaStage.Marsh:
                {
                    var n = Noise(v.Seed, x, y, 5.5);
                    var deep = 0.62 - 0.06 * v.A;
                    if (r > DaisRadius + 1.5 && n > deep)
                        return Kind.Water;
                    if (r > DaisRadius + 1.5 && n > deep - 0.07)
                        return Kind.Shallow;
                    return Kind.Floor;
                }
                case ArenaStage.GlacierMaze:
                {
                    for (var ring = 0; ring < 3; ring++)
                    {
                        var rr = R * (0.45 + 0.225 * ring);
                        if (Math.Abs(r - rr) < 0.5)
                        {
                            var gap = v.Angles.Where(g => g.Ring == ring).Any(g => Ang(a, g.Angle) * r <= 2.2);
                            return gap ? Kind.Floor : Kind.Pillar;
                        }
                    }
                    return Kind.Ice;
                }
                case ArenaStage.NarrowHalo:
                {
                    if (r >= R - 4.5)
                        return Math.Abs(r - (R - 2.2)) < 0.5 && Ang(a, Nearest(a, 16)) * r < 0.6 ? Kind.Accent : Kind.Floor;
                    if (Ang(a, Nearest(a, v.Count)) * r <= 2.5)
                        return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.SerpentCoil:
                {
                    // a coil out from the dais, its turns `pitch` apart: the road 6 wide, lava on its inner edge
                    var pitch = 9 + 1.5 * v.A;
                    var turn = (a + Math.PI) / (2 * Math.PI); // 0 to 1 round
                    var best = double.MaxValue;
                    for (var n = 0; n < 4; n++)
                    {
                        var off = r - (DaisRadius + pitch * (turn + n));
                        if (Math.Abs(off) < Math.Abs(best))
                            best = off;
                    }
                    if (best >= -2.5 && best <= 3.5)
                        return Math.Abs(best - 0.5) < 0.5 && major % 6 == 0 ? Kind.Accent : Kind.Floor;
                    if (best >= -3.5 && best < -2.5)
                        return Kind.Hazard;
                    // the road's start, from the dais
                    if (r < DaisRadius + 2 && turn < 0.2)
                        return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.ShatteredCrown:
                {
                    var n = v.Count;
                    var outerR = R - 4.5;
                    var innerR = Math.Max(15.5, outerR * 0.6);
                    var inner = Enumerable.Range(0, n).Select(k => Polar(innerR, Math.PI / n + 2 * Math.PI * k / n)).ToArray();
                    var outer = Enumerable.Range(0, n).Select(k => Polar(outerR, 2 * Math.PI * k / n)).ToArray();
                    foreach (var p in inner.Concat(outer))
                    {
                        var d = Hyp(x - p.X, y - p.Y);
                        if (d <= 4.5)
                            return d <= 0.8 ? Kind.Accent : Kind.Floor;
                    }
                    for (var k = 0; k < n; k++)
                        if (ToSegment(x, y, (0, 0), inner[k]) <= 1.5
                            || ToSegment(x, y, inner[k], outer[k]) <= 1.5
                            || ToSegment(x, y, inner[k], outer[(k + 1) % n]) <= 1.5)
                            return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.Galaxy:
                {
                    // arms curling out from the dais, about 7 wide
                    var twist = 0.07 + 0.05 * v.A;
                    for (var k = 0; k < v.Count; k++)
                    {
                        var off = Ang(a, 2 * Math.PI * k / v.Count + twist * (r - DaisRadius)) * r;
                        if (off <= 3.5)
                            return off < 0.5 && Mod((int)Math.Round(r), 4) == 0 ? Kind.Accent : Kind.Floor;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.Needle:
                {
                    var end = R - 5;
                    for (var k = 0; k < v.Count; k++)
                    {
                        var (cx, cy) = Polar(end, 2 * Math.PI * k / v.Count);
                        var d = Hyp(x - cx, y - cy);
                        if (d <= 5)
                            return d <= 1 ? Kind.Accent : Kind.Floor;
                        if (ToSegment(x, y, (0, 0), (cx, cy)) <= 3)
                            return Kind.Floor;
                    }
                    return Kind.Sky;
                }
                case ArenaStage.BrokenRim:
                {
                    var rim = R - 3;
                    if (Math.Abs(r - rim) <= 3)
                    {
                        if (v.Angles.Where(g => g.Ring == 0).Any(g => Ang(a, g.Angle) * rim <= 2.5))
                            return Kind.Sky;
                        return Math.Abs(r - rim) < 0.5 && Ang(a, Nearest(a, 20)) * r < 0.6 ? Kind.Accent : Kind.Floor;
                    }
                    if (r < rim && v.Angles.Where(g => g.Ring == 1).Any(g => Ang(a, g.Angle) * r <= 3))
                        return Kind.Floor;
                    return Kind.Sky;
                }
                case ArenaStage.Archipelago:
                {
                    foreach (var (sx, sy, rad) in v.Spots)
                    {
                        var d = Hyp(x - sx, y - sy);
                        if (d <= rad)
                            return d <= 0.8 ? Kind.Accent : Kind.Floor;
                    }
                    foreach (var (from, to) in v.Links)
                        if (ToSegment(x, y, from, to) <= 2.5)
                            return Kind.Floor;
                    return Kind.Sky;
                }
                default:
                    return Kind.Floor;
            }
        }

        private static bool Ground(Kind k) => k != Kind.Sky;

        // whether the square can be stood on and walked over (the steps leave these be)
        private static bool Footing(Kind k) => k is Kind.Floor or Kind.Accent or Kind.Ice or Kind.Shallow;

        // whether (dx, dy) is the stage's to change: within OwnRadius of the middle
        public static bool Owned(int dx, int dy) => Hyp(dx, dy) <= OwnRadius;

        // what the draw puts on (dx, dy): its ground (null: the lava) and what stands on it
        private static ArenaForms.Look Want(Variant v, int dx, int dy)
        {
            var kind = Shape(v, dx, dy);
            // the steps out from the dais along each axis
            if (!Footing(kind) && Math.Min(Math.Abs(dx), Math.Abs(dy)) <= 1 && Math.Max(Math.Abs(dx), Math.Abs(dy)) <= StepReach)
                kind = Kind.Floor;
            if (kind == Kind.Sky)
                return new ArenaForms.Look(null);
            var p = v.P;
            var edge = !Ground(Shape(v, dx + 1, dy)) || !Ground(Shape(v, dx - 1, dy)) || !Ground(Shape(v, dx, dy + 1)) || !Ground(Shape(v, dx, dy - 1));
            return kind switch
            {
                Kind.Hazard => new ArenaForms.Look(v.Hazard),
                Kind.Water => new ArenaForms.Look(Tide),
                Kind.Shallow => new ArenaForms.Look(Shallows),
                Kind.Pool => new ArenaForms.Look(Pond),
                Kind.Ice => new ArenaForms.Look(edge ? p.Rim : Ice),
                Kind.Pillar => new ArenaForms.Look(p.Floor, p.Obstacle),
                Kind.Accent => new ArenaForms.Look(edge ? p.Rim : p.Accent),
                _ => new ArenaForms.Look(edge ? p.Rim : p.Floor),
            };
        }

        // a draw of the stage, every square it owns: the shape, and the moat's lava where it leaves
        // nothing; floor that can't be walked to from the middle is lava too
        public static Dictionary<(int, int), ArenaForms.Look> Layout(ArenaStage s, int seed)
        {
            var v = new Variant(s, seed);
            var all = new Dictionary<(int, int), ArenaForms.Look>();
            for (var dy = -MorphReach; dy <= MorphReach; dy++)
                for (var dx = -MorphReach; dx <= MorphReach; dx++)
                    if (Owned(dx, dy))
                        all[(dx, dy)] = Want(v, dx, dy) is { Ground: not null } look ? look : new ArenaForms.Look(Fill);
            bool Open(ArenaForms.Look l) => l.Ground != Fill && l.Ground != Pond;
            var seen = new HashSet<(int, int)> { (0, 0) };
            var todo = new Queue<(int, int)>(seen);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (all.TryGetValue(q, out var l) && Open(l) && seen.Add(q))
                        todo.Enqueue(q);
            }
            foreach (var k in all.Keys.Where(k => !seen.Contains(k) && Open(all[k])).ToList())
                all[k] = new ArenaForms.Look(Fill);
            return all;
        }

        // the form's name, for FloorMorph (null: the floor as the map has it)
        public static string FormName(ArenaStage s, int seed) => s == ArenaStage.ProvingGround ? null : $"{s}:{seed}";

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

        // the last layouts worked out, by form (a game draws a few; past this many they're let go)
        private static readonly Dictionary<string, Dictionary<(int, int), ArenaForms.Look>> Layouts = new();
        private const int Kept = 48;

        // a draw's layout by its form's name (FloorMorph's), worked out once
        public static Dictionary<(int, int), ArenaForms.Look> LayoutOf(string form)
        {
            var parts = form?.Split(':');
            if (parts == null || parts.Length != 2 || !Enum.TryParse<ArenaStage>(parts[0], out var s) || !int.TryParse(parts[1], out var seed))
                return new Dictionary<(int, int), ArenaForms.Look>();
            lock (Layouts)
            {
                if (!Layouts.TryGetValue(form, out var layout))
                {
                    if (Layouts.Count >= Kept)
                        Layouts.Clear();
                    Layouts[form] = layout = Layout(s, seed);
                }
                return layout;
            }
        }
    }

    // Draws an Arena game's stages, one for each ten waves and in order, so the break before a
    // shift can name what comes: each pool from a shuffled pile (none twice before the rest of it
    // have been), a new pile never starting with the stage just played; each with a seed of its
    // own, so a stage drawn again is laid out anew.
    public sealed class ArenaStager
    {
        private readonly Random _rng;
        private readonly Dictionary<string, Queue<ArenaStage>> _piles = new();
        private readonly List<(ArenaStage Stage, int Seed)> _stages = new() { (ArenaStage.ProvingGround, 0) };

        public ArenaStager(Random rng = null) => _rng = rng ?? new Random();

        public ArenaStage Stage(int index) => Pick(index).Stage;

        public (ArenaStage Stage, int Seed) Pick(int index)
        {
            index = Math.Max(0, index);
            while (_stages.Count <= index)
                _stages.Add((Draw(_stages.Count), _rng.Next()));
            return _stages[index];
        }

        public ArenaStage ForWave(int wave) => Stage(ArenaStages.IndexOf(wave));

        // the floor's form for a stage's waves (null: the Proving Ground)
        public string Form(int index)
        {
            var (stage, seed) = Pick(index);
            return ArenaStages.FormName(stage, seed);
        }

        // an admin's choice (/arenatest stage): the stage for this index from now on, a new draw of it
        public void Set(int index, ArenaStage stage)
        {
            Pick(index);
            _stages[index] = (stage, _rng.Next());
        }

        private ArenaStage Draw(int index)
        {
            var pool = ArenaStages.Pool(index);
            var key = string.Join(",", ArenaStages.PoolFor(index));
            var last = _stages[^1].Stage;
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
