using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.terrain;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // The Crucible's floors changing shape through their champions' fights (ArenaForm, on each
    // Heart's "Fight" state in BehaviorDb.Crucible.cs): for each of a Heart's states, what each square
    // round its middle is (`ms` into the form: the forms that once turned still take it; the game asks for 0). A state with no form here (or null) is
    // the floor as the map has it.
    public static class ArenaForms
    {
        // what a form puts on a square: its ground (null: the sky), what stands on it, and whether it
        // is only to be seen (a shard floating off the floor, nobody is thrown onto it)
        public readonly record struct Look(string Ground, string Obj = null, bool Decor = false);

        public static readonly Dictionary<string, Dictionary<string, string>> ByHeart = new()
        {
            // Ferrogrim: the keep, then its towers with the drawbridges raised, an iron gear, a star fort,
            // and at the last the inner keep, square, its walls closing in
            ["Bastion Heart"] = new() { ["Lockdown"] = "towers", ["Blades"] = "gear",["Tempest"] = "starfort", ["Bastion"] = "keep" },
            // Nerissa: the atoll, then a wheel of isles and channels, arms of coral, a ring round a
            // vortex, and at the last a lagoon, an islet in it and a ring of reef round it
            ["Sanctum Heart"] = new() { ["Flood"] = "wheel", ["Whirlpool"] = "spiral", ["Maelstrom"] = "maelstrom", ["Tsunami"] = "lagoon" },
            // Pyrrhax: the cross, then a grate over the sky, an anvil, the crucible itself (filling
            // with molten metal at the last)
            ["Foundry Heart"] = new() { ["Meteors"] = "grate", ["Hammer"] = "anvil", ["Broken"] = "crucible" },
            // Chronarch: the orrery, then twelve hours as petals, an hourglass, a coil, and the petals
            // again at zero hour
            ["Orrery Heart"] = new() { ["Chime"] = "petals", ["Fracture"] = "hourglass", ["Reversal"] = "coil", ["Zero"] = "petals" },
            // Vaelith: each echo's floor in turn, then shattered, then a halo round the void (still
            // for the final aria)
            ["Apex Heart"] = new()
            {
                ["Decree"] = null, ["Iron"] = "fort", ["Tide"] = "isles", ["Forge"] = "cross",
                ["Hours"] = "orrery", ["Breaks"] = "shards", ["Unbound"] = "halo", ["Aria"] = "halo",
            },
            // Tavrex: the pinwheel, then a dynamo's wheel, the thundercloud under the deck, and at the
            // last its eye, the rest of the cloud adrift round it
            ["Stormspire Heart"] = new() { ["Static"] = null, ["Blackout"] = null, ["Wires"] = "dynamo", ["Thunderhead"] = "thunderhead", ["Grounded"] = "eye" },
            // Nocthul: the gallery round his canvas, then his palette, a blot of ink, and at the last an
            // iris, open in the dark. The canvas itself is the same in all of them (InkFloor paints it)
            ["Gallery Heart"] = new() { ["Stroke"] = null, ["Portraits"] = null, ["Negative"] = "palette", ["Blot"] = "blot", ["Dark"] = "iris" },
            // Ouroveth: his ring of stone, down his throat, then spat back out on what he has left of the
            // floor, and at the last a round of it for him to close his jaws about
            ["Wyrmcoil Heart"] = new() { ["Sky"] = null, ["Coiled"] = null, ["Throat"] = "gullet", ["Thrash"] = "bitten", ["Ring"] = "ring" },
            // Mirabel: her table, then her wheel, a club with a card dealt on each leaf, and the last
            // chip she has
            ["Table Heart"] = new() { ["Bets"] = null, ["Wheel"] = "roulette", ["Stakes"] = "club", ["AllIn"] = "chip" },
            // Caedryn: the mountain's top, then a compass of it, a rose of nine petals for the nine
            // below, the last stair (Summit.cs SummitRules), and the crown it leads to
            ["Summit Heart"] = new() { ["Duel"] = null, ["Relics"] = "compass", ["Tower"] = "rose", ["Stair"] = "ascent", ["Crown"] = "crown" },
        };

        // The forms below are drawn at the floors' design size and grown this many times onto the
        // floor (each square takes the nearest design square's look; a pillar stands only on the
        // square nearest its own), as tools/build_crucible.py (GROW) grows the floors themselves:
        // change both together.
        public const double Grow = 1.4;

        // The forms that keep moving once they've formed, so a floor changes through a phase too:
        // their squares crack a moment before they go (ArenaForm). Some turn by their own drawing
        // (`ms` into the form: the gear, the whirlpool's arms...); the rest in Spin turn whole round
        // the middle, this many degrees a second. Lockdown's towers (its grates stand on the
        // bridges), the petals (each an hour the chime strikes) and the Apex's fort and cross (their
        // corners would swing past the floor's reach) hold still.
        private static readonly HashSet<string> TurnsItself = new() { "gear", "spiral", "maelstrom", "hourglass", "coil", "orrery" };

        public static readonly Dictionary<string, double> Spin = new()
        {
            ["starfort"] = 3, ["wheel"] = 2.5, ["grate"] = 2.5, ["anvil"] = 3, ["crucible"] = 4,
            ["shards"] = 5, ["halo"] = 3, ["dynamo"] = 4, ["thunderhead"] = 2, ["eye"] = -3,
        };

        public static bool Moves(string form) => form != null && (TurnsItself.Contains(form) || Spin.ContainsKey(form));

        // rounded half up, as build_crucible.py's near()
        private static int Near(double v) => (int)Math.Floor(v + 0.5);

        // a floor square's offset from its middle, in the design's squares
        public static int Design(int d) => Near(d / Grow);

        public static IEnumerable<string> All => ByHeart.Values.SelectMany(f => f.Values).Where(f => f != null).Distinct();

        internal static string FormOf(Entity host)
        {
            if (!ByHeart.TryGetValue(host.ObjectDesc.IdName, out var forms))
                return null;
            for (var st = host.CurrentState; st != null; st = st.Parent)
                if (forms.TryGetValue(st.Name, out var f))
                    return f;
            return null;
        }

        private static double Ang(double a, double b)
        {
            var d = (a - b) % (2 * Math.PI);
            if (d < -Math.PI) d += 2 * Math.PI;
            if (d > Math.PI) d -= 2 * Math.PI;
            return Math.Abs(d);
        }

        private static double Hyp(double x, double y) => Math.Sqrt(x * x + y * y);

        // ---- Ferrogrim's Iron Bastion ----

        // Lockdown: the yard falls in, leaving a dais in the middle, a tower at each corner, the walls
        // between them and four drawbridges (Rampart raises grates across them)
        private static bool Towers(int dx, int dy)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            if (Hyp(dx, dy) <= 5.5 || Math.Max(Math.Abs(ax - 10), Math.Abs(ay - 10)) <= 3)
                return true;
            return major >= 11 && major <= 13 || minor <= 1 && major <= 11;
        }

        // Grinding Blades: an iron gear, ten teeth and five holes, turning five degrees a second
        private static bool Gear(int dx, int dy, int ms)
        {
            var r = Hyp(dx, dy);
            if (r > 15.5)
                return false;
            var a = Math.Atan2(dy, dx);
            var turn = ms / 1000.0 * Math.PI / 36;
            if (r > 12)
            {
                for (var k = 0; k < 10; k++)
                    if (Ang(a, turn + 2 * Math.PI * k / 10) * r <= 1.7)
                        return true;
                return false;
            }
            for (var k = 0; k < 5; k++)
            {
                var h = turn + 2 * Math.PI * k / 5 + Math.PI / 5;
                if (Hyp(dx - Math.Cos(h) * 8, dy - Math.Sin(h) * 8) <= 2.3)
                    return false;
            }
            return true;
        }

        // Iron Tempest: a star fort, a keep in a dry moat crossed at its gates, the curtain round it,
        // a bastion pointing out from each corner and a ravelin before each gate
        private static bool StarFort(int dx, int dy)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            if (major <= 5)
                return true;
            if (major < 8)
                return minor <= 1;
            if (major <= 10 && minor <= 8)
                return true;
            var (u, v) = ((ax + ay) / Math.Sqrt(2), Math.Abs(ax - ay) / Math.Sqrt(2));
            if (u <= 22 && v <= (22 - u) * 0.62)
                return true;
            return major <= 14 && minor <= 14 - major;
        }

        // Last Bastion: the inner keep, square, a round tower at each corner
        private static bool Keep(int dx, int dy)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            return Math.Max(ax, ay) <= 9 || Hyp(ax - 9, ay - 9) <= 2.6;
        }

        // ---- Nerissa's Drowned Sanctum ----

        // Tsunami: an islet in the middle, a lagoon of deep sea round it crossed by four shallows,
        // and a ring of reef round that, out to the rim
        private static bool Lagoon(int dx, int dy) => Hyp(dx, dy) <= 15;

        private static bool WheelIsle(int dx, int dy) =>
            Hyp(dx, dy) <= 4.2 || Hyp(Math.Abs(dx) - 9, Math.Abs(dy) - 9) <= 3.6;

        // Rising Tide: a wheel, five dry isles (one in the middle, four on the rim) in the sky, a ring
        // of deep sea round the rim, deep channels out to the isles and shallows between them
        private static bool Wheel(int dx, int dy)
        {
            if (WheelIsle(dx, dy))
                return true;
            var r = Hyp(dx, dy);
            if (r >= 11 && r <= 14.5)
                return true;
            if (r >= 11)
                return false;
            var a = Math.Atan2(dy, dx);
            for (var k = 0; k < 8; k++)
                if (Ang(a, Math.PI / 4 * k) * r <= 1.3)
                    return true;
            return false;
        }

        // the Whirlpool: three arms of coral wheeling round the middle, four degrees a second
        private static bool Spiral(int dx, int dy, int ms, out double off)
        {
            off = 99;
            var r = Hyp(dx, dy);
            if (r <= 5)
                return true;
            if (r > 17)
                return false;
            var a = Math.Atan2(dy, dx);
            var turn = ms / 1000.0 * Math.PI / 45;
            for (var k = 0; k < 3; k++)
                off = Math.Min(off, Ang(a, turn + 2 * Math.PI * k / 3 + 0.21 * (r - 5)) * r);
            return off <= (r <= 12 ? Math.Max(2.4, 0.5 * r) : Math.Max(2.2, 6 - (r - 12) * 0.9));
        }

        // Maelstrom: a ring of coral round the vortex, an islet in its eye, three shallows to it
        // wheeling round (six degrees a second)
        private static bool Maelstrom(int dx, int dy, int ms, out bool bridge)
        {
            bridge = false;
            var r = Hyp(dx, dy);
            var a = Math.Atan2(dy, dx);
            if (r <= 3.6)
                return true;
            if (r >= 8.5)
                return r <= 16 + 0.8 * Math.Sin(3 * a + 0.6) + 0.5 * Math.Sin(5 * a + 2.1);
            var turn = ms / 1000.0 * Math.PI / 30;
            for (var k = 0; k < 3; k++)
                if (Ang(a, turn + 2 * Math.PI * k / 3) * r <= 1.3)
                    return bridge = true;
            return false;
        }

        // ---- Pyrrhax's Molten Foundry ----

        // Meteor Storm: the floor a grate of iron beams over the sky, a plate in the middle, four
        // furnaces floating off it
        private static bool Grate(int dx, int dy, out bool furnace)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            furnace = Math.Min(ax, ay) <= 2 && Hyp(Math.Min(ax, ay), Math.Max(ax, ay) - 19) <= 2.2;
            if (furnace)
                return true;
            if (Math.Max(ax, ay) > 15 || Hyp(dx, dy) > 19)
                return false;
            return Math.Max(ax, ay) <= 3 || ax % 5 <= 1 || ay % 5 <= 1;
        }

        // Hammer: an anvil, its face round the middle, the horn out west, the heel east and the hardy
        // hole through it
        private static bool Anvil(int dx, int dy)
        {
            var ay = Math.Abs(dy);
            if (dx >= -7 && dx <= 11 && ay <= 7)
                return !(dx >= 6 && dx <= 8 && ay <= 1);
            if (dx > 11 && dx <= 14)
                return ay <= 5;
            if (dx < -7 && dx >= -19)
                return ay <= 7 * Math.Pow((dx + 19) / 12.0, 0.75) + 0.3;
            return false;
        }

        // The Crucible Pours: the forge gone but for its crucible, its spout to the north, plates of
        // the forge drifting round it
        private static bool Crucible(int dx, int dy, out bool plate, out bool spout)
        {
            plate = spout = false;
            if (Hyp(dx, dy) <= 9.5)
                return true;
            if (dy >= -14 && dy <= -9 && Math.Abs(dx) <= 2.2 - (-9 - dy) * 0.3)
                return spout = true;
            for (var k = 0; k < 6; k++)
            {
                var a = Math.PI / 3 * k;
                if (Hyp(dx - Math.Cos(a) * 15, dy - Math.Sin(a) * 15) <= (k % 2 == 0 ? 2.4 : 1.8))
                    return plate = true;
            }
            return false;
        }

        // ---- Chronarch's Orrery ----

        // how far round its hour (Midnight Chime's: twelve o'clock up, clockwise) a square is, from
        // -0.5 to 0.5
        private static double HourOff(double a)
        {
            var hours = (a + Math.PI / 2) / (2 * Math.PI) * 12 + 0.5;
            return hours - Math.Floor(hours) - 0.5;
        }

        // Midnight Chime: the dial split into its twelve hours, petals round the hub, so each hour that
        // burns is a petal of its own
        private static bool Petals(int dx, int dy)
        {
            var r = Hyp(dx, dy);
            if (r <= 5.5)
                return true;
            var off = Math.Abs(HourOff(Math.Atan2(dy, dx)));
            if ((0.5 - off) * Math.PI / 6 * r <= 0.65)
                return false;
            return r <= 15.8 - 3.0 * (2 * off) * (2 * off);
        }

        // Time Fracture: an hourglass turning end over end, three degrees a second
        private static bool Hourglass(int dx, int dy, int ms, out double u, out double v)
        {
            var t = ms / 1000.0 * Math.PI / 60;
            u = dx * Math.Cos(t) + dy * Math.Sin(t);
            v = -dx * Math.Sin(t) + dy * Math.Cos(t);
            if (Math.Abs(v) > 16.5)
                return false;
            if (Math.Abs(v) >= 15)
                return Math.Abs(u) <= 12.5;
            return Math.Abs(u) <= 1.8 + Math.Abs(v) * 0.62;
        }

        // Reversal: a coil winding out from the hub to the dial's rim, turning backwards (twelve
        // degrees a second)
        private static bool Coil(int dx, int dy, int ms, out double along)
        {
            along = -1;
            var r = Hyp(dx, dy);
            if (r <= 5.2)
                return true;
            if (r > 17.5)
                return false;
            if (r >= 15.8)
                return true;
            const double pitch = 6;
            var turn = -ms / 1000.0 * Math.PI / 15;
            var d = (r - 4.0 - pitch / (2 * Math.PI) * (Math.Atan2(dy, dx) - turn)) % pitch;
            if (d < 0)
                d += pitch;
            along = d;
            return d < 3.4;
        }

        // ---- Vaelith's Apex ----

        private static bool Fort(int dx, int dy)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            if (Math.Max(Math.Abs(ax - 7), Math.Abs(ay - 7)) <= 1)
                return false; // the yard's pits
            if (Math.Sqrt((ax - 14) * (ax - 14) + (ay - 14) * (ay - 14)) <= 6)
                return true;
            return Math.Max(ax, ay) <= 14 && !(Math.Min(ax, ay) <= 2 && Math.Max(ax, ay) >= 12);
        }

        private static bool Isle(int dx, int dy, out bool middle)
        {
            middle = Math.Sqrt(dx * dx + dy * dy) <= 5.5;
            if (middle)
                return true;
            for (var k = 0; k < 6; k++)
            {
                var a = Math.PI / 3 * k + Math.PI / 6;
                double ix = Math.Cos(a) * 14, iy = Math.Sin(a) * 14;
                if ((dx - ix) * (dx - ix) + (dy - iy) * (dy - iy) <= 4.6 * 4.6)
                    return true;
            }
            return false;
        }

        private static bool Cross(int dx, int dy, out bool furnace)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            furnace = Math.Sqrt((ax - 15) * (ax - 15) + (ay - 15) * (ay - 15)) <= 3.2;
            if (furnace)
                return true;
            if (Math.Max(ax, ay) <= 7)
                return true;
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            return minor <= 3 && (major <= 18 || Math.Sqrt(minor * minor + (major - 18) * (major - 18)) <= 3.4);
        }

        // the orrery at `ms` into its form: its spokes turning
        private static bool Orrery(int dx, int dy, int ms, out bool spoke)
        {
            spoke = false;
            var r = Math.Sqrt(dx * dx + dy * dy);
            var a = Math.Atan2(dy, dx);
            if (r <= 5 || r >= 8 && r <= 12 || r >= 15 && r <= 21)
                return true;
            if (r > 21)
                return false;
            var t = ms / 1000.0;
            var inner = r < 8;
            var turn = inner ? t * Math.PI / 20 : -t * Math.PI / 26; // 9 and about 7 degrees a second
            var count = inner ? 3 : 4;
            for (var k = 0; k < count; k++)
                if (Ang(a, turn + 2 * Math.PI * k / count) * r <= 1.4)
                    return spoke = true;
            return false;
        }

        private static bool Shards(int dx, int dy, out bool shard)
        {
            shard = false;
            if (Math.Sqrt(dx * dx + dy * dy) <= 8)
                return true;
            for (var k = 0; k < 8; k++)
            {
                var a = Math.PI / 4 * k + Math.PI / 8;
                var rr = 15 + (k % 3) * 1.5;
                double sx = Math.Cos(a) * rr, sy = Math.Sin(a) * rr;
                if ((dx - sx) * (dx - sx) + (dy - sy) * (dy - sy) <= (k % 2 == 0 ? 2.4 * 2.4 : 1.8 * 1.8))
                    return shard = true;
            }
            return false;
        }

        private static bool Halo(int dx, int dy, out bool obelisk)
        {
            obelisk = false;
            var r = Math.Sqrt(dx * dx + dy * dy);
            if (r >= 5 && r <= 16)
                return true;
            for (var k = 0; k < 8; k++)
            {
                var a = Math.PI / 4 * k;
                if (Math.Abs(dx - Math.Round(Math.Cos(a) * 19.5)) <= 0 && Math.Abs(dy - Math.Round(Math.Sin(a) * 19.5)) <= 0)
                    return obelisk = true;
            }
            return false;
        }

        // ---- Tavrex's Stormspire ----

        // Live Wires: a hub and a rim, six poles between them
        private static bool Dynamo(int dx, int dy)
        {
            var r = Hyp(dx, dy);
            if (r <= 10 || r >= 12.6 && r <= 15.6)
                return true;
            if (r > 15.6)
                return false;
            var a = Math.Atan2(dy, dx);
            for (var k = 0; k < 6; k++)
                if (Ang(a, Math.PI / 3 * k) * r <= 2)
                    return true;
            return false;
        }

        // Thunderhead: the cloud the deck stood on, its edge billowing
        private static bool Cloud(int dx, int dy) => Hyp(dx, dy) <= 12 + 1.1 * Math.Sin(7 * Math.Atan2(dy, dx));

        // Grounded: the eye of the storm; past it pieces of the cloud adrift
        private static bool Eye(int dx, int dy, out bool adrift)
        {
            adrift = false;
            if (Hyp(dx, dy) <= 10)
                return true;
            for (var k = 0; k < 7; k++)
            {
                var a = 2 * Math.PI / 7 * k;
                var d = 14.5 + k % 3;
                if (Hyp(dx - Math.Cos(a) * d, dy - Math.Sin(a) * d) <= 1.3 + k % 2 * 0.8)
                    return adrift = true;
            }
            return false;
        }

        // ---- Nocthul's Lightless Gallery: every one of them whole over the canvas, 12 squares out ----

        // Negative: a painter's palette, its thumb hole off to one side and wells of colour round it
        private static bool Palette(int dx, int dy) =>
            Hyp(dx / 17.0, dy / 13.2) <= 1 && Hyp(dx - 14, dy - 2) > 1.6 && Hyp(dx - 12, dy - 12.5) > 5;

        // Blot: a splash, five arms run out from it and a drop flung off past each
        private static bool Splash(int dx, int dy, out bool drop)
        {
            var (r, a) = (Hyp(dx, dy), Math.Atan2(dy, dx));
            drop = false;
            if (r <= 12.4 + 3.4 * Math.Pow(Math.Max(0, Math.Cos(5 * a + 0.4)), 3))
                return true;
            for (var k = 0; k < 5; k++)
            {
                var b = (2 * Math.PI * k - 0.4) / 5;
                if (Hyp(dx - Math.Cos(b) * 18.6, dy - Math.Sin(b) * 18.6) <= 1.3 + k % 2 * 0.6)
                    return drop = true;
            }
            return false;
        }

        // Lights Out: an iris, and four empty frames adrift in the dark round it
        private static bool Iris(int dx, int dy, out bool frame)
        {
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            frame = Hyp(dx, dy) > 13.6 && Math.Max(Math.Abs(ax - 13), Math.Abs(ay - 13)) <= 2;
            if (frame)
                return Math.Max(Math.Abs(ax - 13), Math.Abs(ay - 13)) == 2;
            return Hyp(dx, dy) <= 13.4;
        }

        // ---- Ouroveth's Wyrmcoil ----

        // his throat: a long gut, narrowing and swelling by its ribs
        private static bool Gullet(int dx, int dy) =>
            Math.Abs(dx) <= 16 && Math.Abs(dy) <= 10.4 + 1.5 * Math.Cos(dx * Math.PI / 4) - Math.Max(0, Math.Abs(dx) - 12) * 1.1;

        // Thrash: the floor with bites out of its edge, the crumbs still falling round it
        private static bool Bitten(int dx, int dy, out bool crumb)
        {
            crumb = false;
            for (var k = 0; k < 5; k++)
            {
                var a = 2 * Math.PI * k / 5 + 0.3;
                var (x, y) = (dx - Math.Cos(a) * 14, dy - Math.Sin(a) * 14);
                if (Hyp(x - Math.Cos(a) * 1.5, y - Math.Sin(a) * 1.5) <= 0.8)
                    return crumb = true;
                // round, with teeth marks along it
                if (Hyp(x, y) <= 3.9 + 0.7 * Math.Cos(9 * Math.Atan2(y, x)))
                    return false;
            }
            return Hyp(dx, dy) <= 13;
        }

        // ---- Mirabel's Gilded Table ----

        // High Stakes: a club, a leaf under each of the three cards she deals (WagerRules.Spot), its
        // stem running out between the lower two
        private static bool Club(int dx, int dy)
        {
            for (var k = 0; k < 3; k++)
            {
                var a = (-90 + 120 * k) * Math.PI / 180;
                if (Hyp(dx - Math.Cos(a) * 6.6, dy - Math.Sin(a) * 6.6) <= 5.6)
                    return true;
            }
            return Hyp(dx, dy) <= 5 || dy > 0 && dy <= 13 && Math.Abs(dx) <= 1.6 + Math.Max(0, dy - 8) * 0.7;
        }

        // All In: a chip, notched round its edge
        private static bool Chip(int dx, int dy) =>
            Hyp(dx, dy) <= 9.6 + (Math.Cos(8 * Math.Atan2(dy, dx)) > 0 ? 1.4 : 0);

        // ---- Caedryn's Summit ----

        // Five Relics: a compass, its four quarters longer than the points between
        private static bool Compass(int dx, int dy)
        {
            var (r, a) = (Hyp(dx, dy), Math.Atan2(dy, dx));
            return r <= 11.6 + 4.6 * Math.Pow(Math.Max(0, Math.Cos(4 * a)), 2) || r <= 13 + 2 * Math.Cos(8 * a);
        }

        // The Tower Remembers: a rose, a petal for each floor under this one
        private static double Petal(int dx, int dy) => 13.7 + 1.5 * Math.Abs(Math.Cos(4.5 * (Math.Atan2(dy, dx) + Math.PI / 2)));

        // The Last Ascent: the stair with its gaps, and the crown it winds in to
        private static bool Ascent(int dx, int dy) =>
            Hyp(dx, dy) <= SummitRules.CrownReach || SummitRules.On(dx, dy) is var (s, off) && !SummitRules.Gone(s, off);

        // The Crown: six points round it
        private static bool Crown(int dx, int dy) =>
            Hyp(dx, dy) <= 8.4 + 2.2 * Math.Pow(Math.Max(0, Math.Cos(6 * Math.Atan2(dy, dx))), 1.5);

        private static bool Inside(string form, int dx, int dy, int ms) => form switch
        {
            "compass" => Compass(dx, dy),
            "rose" => Hyp(dx, dy) <= Petal(dx, dy),
            "ascent" => Ascent(dx, dy),
            "crown" => Crown(dx, dy),
            "roulette" => Hyp(dx, dy) <= 13.4,
            "club" => Club(dx, dy),
            "chip" => Chip(dx, dy),
            "palette" => Palette(dx, dy),
            "blot" => Splash(dx, dy, out _),
            "iris" => Iris(dx, dy, out _),
            "gullet" => Gullet(dx, dy),
            "bitten" => Bitten(dx, dy, out _),
            "ring" => Hyp(dx, dy) <= 9.2,
            "dynamo" => Dynamo(dx, dy),
            "thunderhead" => Cloud(dx, dy),
            "eye" => Eye(dx, dy, out _),
            "towers" => Towers(dx, dy),
            "gear" => Gear(dx, dy, ms),
            "starfort" => StarFort(dx, dy),
            "keep" => Keep(dx, dy),
            "wheel" => Wheel(dx, dy),
            "lagoon" => Lagoon(dx, dy),
            "spiral" => Spiral(dx, dy, ms, out _),
            "maelstrom" => Maelstrom(dx, dy, ms, out _),
            "grate" => Grate(dx, dy, out _),
            "anvil" => Anvil(dx, dy),
            "crucible" => Crucible(dx, dy, out _, out _),
            "petals" => Petals(dx, dy),
            "hourglass" => Hourglass(dx, dy, ms, out _, out _),
            "coil" => Coil(dx, dy, ms, out _),
            "fort" => Fort(dx, dy),
            "isles" => Math.Sqrt(dx * dx + dy * dy) <= 21,
            "cross" => Cross(dx, dy, out _),
            "orrery" => Orrery(dx, dy, ms, out _),
            "shards" => Shards(dx, dy, out _),
            "halo" => Halo(dx, dy, out _),
            _ => false,
        };

        // the whole form `ms` in, every square within `reach` of the middle that isn't sky; floor
        // that can't be walked to from the middle is left to the sky (`dropped` of it: a sliver at
        // the end of an arm, cut off as it turns)
        public static Dictionary<(int, int), Look> Layout(string form, int ms, int reach, out int dropped)
        {
            var all = new Dictionary<(int, int), Look>();
            for (var dy = -reach; dy <= reach; dy++)
                for (var dx = -reach; dx <= reach; dx++)
                {
                    var look = Want(form, dx, dy, ms);
                    if (look.Ground != null)
                        all[(dx, dy)] = look;
                }
            dropped = 0;
            var floor = all.Where(e => !e.Value.Decor).Select(e => e.Key).ToList();
            if (floor.Count == 0)
                return all;
            var start = floor.OrderBy(k => k.Item1 * k.Item1 + k.Item2 * k.Item2).First();
            var seen = new HashSet<(int, int)> { start };
            var todo = new Queue<(int, int)>(seen);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (all.TryGetValue(q, out var l) && !l.Decor && seen.Add(q))
                        todo.Enqueue(q);
            }
            foreach (var k in floor)
                if (!seen.Contains(k))
                {
                    all.Remove(k);
                    dropped++;
                }
            return all;
        }

        // what the form puts on the floor's square (dx, dy) `ms` into it, grown from its design (Grow)
        // and turned as far as it has spun (Spin)
        public static Look Want(string form, int dx, int dy, int ms)
        {
            var turn = Spin.TryGetValue(form, out var degPerSec) ? degPerSec * ms / 1000.0 * Math.PI / 180 : 0;
            var (cos, sin) = (Math.Cos(turn), Math.Sin(turn));
            // back from the floor to the design as it was drawn, then to its nearest square
            var (ux, uy) = (dx / Grow, dy / Grow);
            var (sx, sy) = (Near(ux * cos + uy * sin), Near(-ux * sin + uy * cos));
            var look = Designed(form, sx, sy, 0 == turn ? ms : 0);
            // a pillar only on the floor's square nearest where its own has turned to
            if (look.Obj != null && (dx != Near((sx * cos - sy * sin) * Grow) || dy != Near((sx * sin + sy * cos) * Grow)))
                look = look with { Obj = null };
            return look;
        }

        private static Look Designed(string form, int dx, int dy, int ms)
        {
            if (!Inside(form, dx, dy, ms))
                return new Look(null);
            var edge = !Inside(form, dx + 1, dy, ms) || !Inside(form, dx - 1, dy, ms) || !Inside(form, dx, dy + 1, ms) || !Inside(form, dx, dy - 1, ms);
            var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
            var (minor, major) = (Math.Min(ax, ay), Math.Max(ax, ay));
            var r = Math.Sqrt(dx * dx + dy * dy);
            var a = Math.Atan2(dy, dx);
            switch (form)
            {
                case "dynamo":
                    if (edge)
                        return new Look("Storm Rim");
                    // windings of storm-glass round the hub and along the rim
                    return new Look(Math.Abs(r - 4) < 0.5 || Math.Abs(r - 8.5) < 0.5 || r > 12.6 && (int)Math.Floor((a + Math.PI) / (Math.PI / 12)) % 2 == 0
                        ? "Storm Glass" : "Storm Deck");
                case "thunderhead":
                case "eye":
                {
                    var adrift = false;
                    if (form == "eye")
                        Eye(dx, dy, out adrift);
                    // lit from within along two arms of a spiral
                    var arm = (a + r * 0.42 + 2 * Math.PI) % Math.PI;
                    return new Look(!adrift && !edge && r > 2 && arm < 0.42 ? "Lit Thunderhead" : "Packed Thunderhead", Decor: adrift);
                }
                // (the canvas is ink from the moment it forms; round it, the gallery's marble)
                case "palette":
                {
                    if (edge)
                        return new Look("Gallery Rim");
                    // wells of paint along its far side
                    for (var k = 0; k < 4; k++)
                        if (r > 12 && Hyp(dx + 14.2 - k * 0.4 * k, dy - (k * 4 - 6)) <= 1.2)
                            return new Look("Gallery Inlay");
                    return new Look(r <= 12 ? "Bare Canvas" : "Gallery Marble");
                }
                case "blot":
                {
                    Splash(dx, dy, out var drop);
                    return new Look(r <= 12 ? "Bare Canvas" : "Gallery Inlay", Decor: drop);
                }
                case "iris":
                {
                    Iris(dx, dy, out var frame);
                    return new Look(frame || edge ? "Gallery Rim" : r <= 12 ? "Bare Canvas" : "Gallery Inlay", Decor: frame);
                }
                case "gullet":
                    // rings of gristle, the flesh between them
                    return new Look(edge || (dx % 4 + 4) % 4 == 0 ? "Throat Rib" : "Throat Flesh");
                case "bitten":
                {
                    Bitten(dx, dy, out var crumb);
                    return new Look(crumb ? "Coil Stone" : edge ? "Coil Scale" : Math.Abs(r - 6) < 0.6 ? "Coil Scale" : "Coil Stone", Decor: crumb);
                }
                // (twelve pockets, red and black by turns, WagerRules.Pocket; the hub inside them)
                case "roulette":
                    return new Look(edge ? "Table Rail" : r <= 3.2 ? r < 1.6 ? "Table Felt" : "Table Inlay" : r > 11.9 ? "Table Inlay"
                        : ((int)Math.Floor(a / (Math.PI / 6)) & 1) == 0 ? "Wheel Red" : "Wheel Black");
                case "club":
                {
                    if (edge)
                        return new Look("Table Rail");
                    for (var k = 0; k < 3; k++)
                    {
                        var s = (-90 + 120 * k) * Math.PI / 180;
                        if (Math.Abs(Hyp(dx - Math.Cos(s) * 5.7, dy - Math.Sin(s) * 5.7) - 2) < 0.5)
                            return new Look("Table Inlay");
                    }
                    return new Look("Table Felt");
                }
                case "chip":
                    return new Look(edge ? "Table Rail" : r > 8 ? Math.Cos(8 * a) > 0 ? "Wheel Red" : "Wheel Black"
                        : Math.Abs(r - 7.4) < 0.6 || r < 1.6 ? "Table Inlay" : "Table Felt");
                case "compass":
                {
                    if (edge)
                        return new Look("Summit Snow");
                    // its needles: gold down the middle of each quarter, a ring round the hub
                    var needle = Ang(a, Math.Round(a / (Math.PI / 2)) * (Math.PI / 2)) * r <= Math.Max(0.4, 2.2 - r * 0.15) && r > 4 && r < 14;
                    var between = Ang(a, Math.Round((a - Math.PI / 4) / (Math.PI / 2)) * (Math.PI / 2) + Math.PI / 4) * r <= 0.5 && r > 6 && r < 11;
                    return new Look(needle || between || Math.Abs(r - 3.2) < 0.6 || Math.Abs(r - 9.5) < 0.45 ? "Summit Sigil" : "Summit Stone");
                }
                case "rose":
                {
                    if (edge)
                        return new Look("Summit Snow");
                    // each petal's outline in gold, and the round they grow from
                    var petal = Math.Abs(Math.Cos(4.5 * (a + Math.PI / 2)));
                    var seam = r > 4.4 && r < 12.4 && petal * r < 0.75;
                    return new Look(seam || Math.Abs(r - 3.8) < 0.6 || Math.Abs(r - (10.6 + 1.6 * petal)) < 0.5 ? "Summit Sigil" : r <= 3.2 ? "Crown Stone" : "Summit Stone");
                }
                case "ascent":
                {
                    if (r <= SummitRules.CrownReach)
                        return new Look(Math.Abs(r - 4.4) < 0.6 ? "Summit Sigil" : "Crown Stone");
                    // snow along both its edges, treads between, the light down the middle every few
                    var (up, off) = SummitRules.On(dx, dy) ?? default;
                    return new Look(Math.Abs(off) > 1.75 ? "Summit Snow" : Math.Abs(off) < 0.55 && up % 6 < 2.2 ? "Summit Sigil" : "Ascent Step");
                }
                case "crown":
                    return new Look(edge ? "Summit Sigil" : Math.Abs(r - 5.4) < 0.55 || r < 1.6 || r > 5.6 && Ang(a, Math.Round(a / (Math.PI / 3)) * (Math.PI / 3)) * r < 0.5 ? "Summit Sigil" : "Crown Stone");
                case "ring":
                    return new Look(edge ? "Coil Rim" : Math.Abs(r - 7) < 0.6 || r < 1.5 ? "Coil Scale" : "Coil Stone");
                case "towers":
                {
                    var obj = ax == 13 && ay == 13 ? "Bastion Pillar" : null;
                    if (edge)
                        return new Look("Bastion Rim", obj);
                    var inlay = Math.Abs(r - 3.5) < 0.5 || Math.Max(Math.Abs(ax - 10), Math.Abs(ay - 10)) == 1 && major < 11;
                    return new Look(inlay ? "Bastion Inlay" : "Bastion Flagstone", obj);
                }
                case "gear":
                {
                    if (edge)
                        return new Look("Bastion Rim");
                    return new Look(Math.Abs(r - 3.5) < 0.5 || Math.Abs(r - 11) < 0.5 ? "Bastion Inlay" : "Bastion Flagstone");
                }
                case "starfort":
                {
                    var obj = ax == 8 && ay == 8 ? "Bastion Pillar" : null;
                    if (edge)
                        return new Look("Bastion Rim", obj);
                    var inlay = major == 9 && minor >= 3 || major == 3 && minor <= 3 || ax == ay && major >= 12;
                    return new Look(inlay ? "Bastion Inlay" : "Bastion Flagstone", obj);
                }
                case "keep":
                {
                    var obj = ax == 9 && ay == 9 ? "Bastion Pillar" : null;
                    if (edge)
                        return new Look("Bastion Rim", obj);
                    var inlay = major == 5 || ax == ay && major >= 2 && major <= 7;
                    return new Look(inlay ? "Bastion Inlay" : "Bastion Flagstone", obj);
                }
                case "lagoon":
                {
                    if (edge)
                        return new Look("Sanctum Rim");
                    if (r <= 4)
                        return new Look(r > 3.2 ? "Coral Isle" : "Sanctum Mosaic");
                    if (r < 8.5)
                    {
                        for (var k = 0; k < 4; k++)
                            if (Ang(a, Math.PI / 2 * k + Math.PI / 4) * r <= 1.2)
                                return new Look("Sanctum Shallows");
                        return new Look("Deep Tide");
                    }
                    string spire = null;
                    for (var k = 0; k < 4; k++)
                        if (dx == (int)Math.Round(Math.Cos(Math.PI / 2 * k) * 12) && dy == (int)Math.Round(Math.Sin(Math.PI / 2 * k) * 12))
                            spire = "Coral Spire";
                    return new Look(r < 9.3 ? "Coral Isle" : "Sanctum Mosaic", spire);
                }
                case "wheel":
                {
                    if (WheelIsle(dx, dy))
                    {
                        var coast = !WheelIsle(dx + 1, dy) || !WheelIsle(dx - 1, dy) || !WheelIsle(dx, dy + 1) || !WheelIsle(dx, dy - 1);
                        return new Look(coast ? "Coral Isle" : "Sanctum Mosaic", ax == 9 && ay == 9 ? "Coral Spire" : null);
                    }
                    if (r >= 11)
                        return new Look(r >= 13.6 ? "Sanctum Rim" : "Deep Tide");
                    // deep channels out to the isles, shallows between them
                    return new Look(Ang(a, Math.PI / 4) < 0.4 || Ang(a, 3 * Math.PI / 4) < 0.4 || Ang(a, -Math.PI / 4) < 0.4 || Ang(a, -3 * Math.PI / 4) < 0.4
                        ? "Deep Tide" : "Sanctum Shallows");
                }
                case "spiral":
                {
                    Spiral(dx, dy, ms, out var off);
                    if (edge)
                        return new Look("Coral Isle");
                    return new Look(off <= 0.6 ? "Sanctum Shallows" : "Sanctum Mosaic");
                }
                case "maelstrom":
                {
                    Maelstrom(dx, dy, ms, out var bridge);
                    if (bridge)
                        return new Look("Sanctum Shallows");
                    if (r <= 3.6)
                        return new Look(edge ? "Coral Isle" : "Sanctum Mosaic");
                    if (edge)
                        return new Look(r < 10 ? "Coral Isle" : "Sanctum Rim");
                    string spire = null;
                    for (var k = 0; k < 6; k++)
                    {
                        var ka = Math.PI / 3 * k;
                        if (dx == (int)Math.Round(Math.Cos(ka) * 12.5) && dy == (int)Math.Round(Math.Sin(ka) * 12.5))
                            spire = "Coral Spire";
                    }
                    var swirl = false;
                    for (var k = 0; k < 6; k++)
                        swirl |= Ang(a, Math.PI / 3 * k + 0.3 * r) * r <= 0.6;
                    return new Look(swirl ? "Sanctum Shallows" : "Sanctum Mosaic", spire);
                }
                case "grate":
                {
                    Grate(dx, dy, out var furnace);
                    if (furnace)
                        return new Look(edge ? "Foundry Rim" : "Foundry Plate", minor == 0 && major == 19 ? "Foundry Brazier" : null, Decor: true);
                    if (major == 15 || r > 18)
                        return new Look("Foundry Rim");
                    return new Look(ax % 5 <= 1 && ay % 5 <= 1 && major > 3 ? "Cooling Slag" : "Foundry Plate");
                }
                case "anvil":
                {
                    var obj = dx == 14 && ay == 5 ? "Foundry Brazier" : null;
                    if (edge)
                        return new Look("Foundry Rim", obj);
                    return new Look(dy == 0 && dx < -8 || ay == 4 && dx >= -5 && dx <= 3 ? "Cooling Slag" : "Foundry Plate", obj);
                }
                case "crucible":
                {
                    Crucible(dx, dy, out var plate, out var spout);
                    if (plate)
                        return new Look(edge ? "Foundry Rim" : "Foundry Plate", Hyp(Math.Abs(dx) - 7.5, Math.Abs(dy) - 13) < 0.8 ? "Foundry Brazier" : null, Decor: true);
                    if (edge)
                        return new Look("Foundry Rim");
                    return new Look(spout || Math.Abs(r - 7) < 0.5 ? "Cooling Slag" : "Foundry Plate");
                }
                case "petals":
                {
                    if (r > 13.5 && edge)
                        return new Look("Orrery Rim");
                    var mark = Math.Abs(HourOff(a)) * Math.PI / 6 * r < 0.6 && r >= 11.5 && r <= 13;
                    return new Look(mark || Math.Abs(r - 4) < 0.5 ? "Dial Numeral" : "Orrery Dial");
                }
                case "hourglass":
                {
                    Hourglass(dx, dy, ms, out var u, out var v);
                    if (Math.Abs(v) >= 15)
                        return new Look("Dial Numeral");
                    var sand = v > 8 && Math.Abs(u) < (v - 8) * 1.1 || Math.Abs(u) <= 0.5 && Math.Abs(v) <= 3;
                    return new Look(sand ? "Dial Numeral" : "Orrery Dial");
                }
                case "coil":
                {
                    Coil(dx, dy, ms, out var along);
                    if (r > 16.5 && edge)
                        return new Look("Orrery Rim");
                    return new Look(along >= 0 && Math.Abs(along - 1.7) < 0.5 || Math.Abs(r - 3) < 0.5 ? "Dial Numeral" : "Orrery Dial");
                }
                case "fort":
                {
                    string obj = null;
                    if (ax == 14 && ay == 14 || minor == 3 && major == 12)
                        obj = "Bastion Pillar";
                    if (edge)
                        return new Look("Bastion Rim", obj);
                    return new Look(major == 10 && minor >= 4 || major == 4 ? "Bastion Inlay" : "Bastion Flagstone", obj);
                }
                case "isles":
                {
                    if (r > 20)
                        return new Look("Sanctum Rim");
                    if (!Isle(dx, dy, out var middle))
                    {
                        // shallows out from the middle isle to each of the others, the rest deep sea
                        for (var k = 0; k < 6; k++)
                            if (r < 11 && Ang(a, Math.PI / 3 * k + Math.PI / 6) * r <= 1.3)
                                return new Look("Sanctum Shallows");
                        return new Look("Deep Tide");
                    }
                    var coast = !Isle(dx + 1, dy, out _) || !Isle(dx - 1, dy, out _) || !Isle(dx, dy + 1, out _) || !Isle(dx, dy - 1, out _);
                    string spire = null;
                    for (var k = 0; k < 6; k++)
                    {
                        var ka = Math.PI / 3 * k + Math.PI / 6;
                        if (dx == (int)Math.Round(Math.Cos(ka) * 16) && dy == (int)Math.Round(Math.Sin(ka) * 16))
                            spire = "Coral Spire";
                    }
                    return new Look(coast ? "Coral Isle" : "Sanctum Mosaic", spire);
                }
                case "cross":
                {
                    Cross(dx, dy, out var furnace);
                    if (furnace)
                        return new Look(edge ? "Foundry Rim" : "Foundry Plate", ax == 15 && ay == 15 ? "Foundry Brazier" : null, Decor: true);
                    var obj = minor == 2 && major == 19 ? "Foundry Brazier" : null;
                    if (edge)
                        return new Look("Foundry Rim", obj);
                    var slag = minor == 0 && major >= 9 && major <= 19 || ax == ay && ax >= 2 && ax <= 6;
                    return new Look(slag ? "Cooling Slag" : "Foundry Plate", obj);
                }
                case "orrery":
                {
                    Orrery(dx, dy, ms, out var spoke);
                    if (spoke)
                        return new Look("Dial Numeral");
                    if (r > 20.3)
                        return new Look("Orrery Rim");
                    var numeral = Math.Abs(r - 18) < 0.6 && Ang(a, Math.Round(a / (Math.PI / 6)) * (Math.PI / 6)) * r < 0.6;
                    var pylon = r >= 9.5 && r <= 10.5 && Ang(a, Math.Round((a - Math.PI / 4) / (Math.PI / 2)) * (Math.PI / 2) + Math.PI / 4) * r < 0.5;
                    return new Look(numeral || Math.Abs(r - 4) < 0.5 ? "Dial Numeral" : "Orrery Dial", pylon ? "Orrery Pylon" : null);
                }
                case "shards":
                {
                    Shards(dx, dy, out var shard);
                    return new Look(edge ? "Apex Rim" : "Apex Marble", null, Decor: shard);
                }
                default: // halo
                {
                    Halo(dx, dy, out var obelisk);
                    if (obelisk)
                        return new Look("Unbound Rim", "Apex Obelisk", Decor: true);
                    var ray = r >= 7 && r <= 15 && Ang(a, Math.Round(a / (Math.PI / 4)) * (Math.PI / 4)) * r <= 0.5;
                    return new Look(edge ? "Unbound Rim" : ray ? "Apex Sigil" : "Unbound Marble");
                }
            }
        }
    }

    // A floor changing shape through its champion's fight (BehaviorDb.Crucible.cs: on each Heart's
    // "Fight" state, ArenaForms has the shapes): each of the Heart's states has a form of its own,
    // and as the Heart moves into one, the floor turns into it round the Heart's spawn point
    // (FloorMorph does the changing; `reach` is at design size, ArenaForms.Grow). When the fight
    // ends, the floor goes back as the map has it.
    internal class ArenaForm : Behavior
    {
        private readonly int _reach, _spreadMs, _warnMs, _damage, _beatMs;
        private readonly bool _moveFoes;

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, FloorMorph> Now = new();

        // the floor of the fight on in `world`, for what bites pieces out of it (Wyrmcoil.cs)
        public static FloorMorph Of(World world) => world != null && Now.TryGetValue(world, out var m) ? m : null;

        public ArenaForm(int reach = 22, int spreadMs = 2400, int warnMs = 1600, int damage = 50, bool moveFoes = true, int beatMs = 4000)
        {
            _reach = (int)Math.Ceiling(reach * ArenaForms.Grow);
            _spreadMs = spreadMs;
            _warnMs = warnMs;
            _damage = damage;
            _moveFoes = moveFoes;
            _beatMs = beatMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World?.Map == null || host.SpawnPoint == null)
                return;
            var reach = _reach;
            state = new FloorMorph(host.World, host.SpawnPoint.Value, reach,
                (form, ms) => ArenaForms.Layout(form, ms, reach, out _), ArenaForms.Moves,
                _spreadMs, _warnMs, _damage, _moveFoes, _beatMs);
            Now.AddOrUpdate(host.World, (FloorMorph)state);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is FloorMorph morph && host.World != null)
                morph.Tick(time, ArenaForms.FormOf(host), host);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            // the fight over: the floor as the map has it
            if (state is FloorMorph morph && host.World != null)
            {
                morph.Restore();
                if (Of(host.World) == morph)
                    Now.Remove(host.World);
            }
            state = null;
        }
    }
}
