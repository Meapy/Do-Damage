using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.structures;

namespace WorldServer.core.worlds.realm2
{
    /// <summary>
    /// One of Realm 2's camps: a small boss with its own place, out between the event lands
    /// (RealmManager.Camps.cs puts them there). `On` are the areas it may come in, `Followers` who
    /// stands with the boss and where, `Paint` its ground and scenery, round (0, 0).
    /// </summary>
    public sealed class Realm2Camp
    {
        public string Key;
        public string Name;
        public string Boss;
        public int Radius;
        public string[] On;
        public string Ground, Patches;
        public (string Id, double X, double Y)[] Followers = Array.Empty<(string, double, double)>();
        public Action<Realm2Canvas, IntPoint> Paint;
        public string Seals;                    // a guardian's: the waystone it holds shut, by name
    }

    public static class Realm2Camps
    {
        public const int Wanted = 11;           // a fresh realm's camps: one of each, the rest in the Godlands
        public const double Apart = 42;         // camps this far from each other
        private const double FromStart = 40;    // and from where players arrive
        private const double FromLucky = 34;    // and from the Lucky gods' clearings

        private static readonly string[] Low = { Realm2Themes.Starter, Realm2Themes.Midlands };
        private static readonly string[] Mid = { Realm2Themes.Midlands };
        private static readonly string[] High = { Realm2Themes.Midlands, Realm2Themes.Godlands };
        private static readonly string[] Gods = { Realm2Themes.Godlands };

        public static readonly Realm2Camp[] All =
        {
            new Realm2Camp
            {
                Key = "tavern", Name = "the Pirate's Tavern", Boss = "R2 Haunted Piano", Radius = 10, On = Low,
                Ground = "R2 Tavern Boards",
                Followers = Circle("R2 Tavern Brawler", 4, 4.5, 0.5).Concat(Circle("R2 Tavern Cutlass", 2, 5.5, 0)).ToArray(),
                // a roofless common room: a compass painted on its boards, the bar at the back, tables to
                // dodge round, kegs in the corners, and the masts its roof hung from at the door
                Paint = (c, at) =>
                {
                    const int half = 9;
                    c.Square(at, half, "R2 Tavern Boards");
                    for (var i = -half; i <= half; i++)
                        if (Math.Abs(i) > 2)
                            foreach (var (x, y) in new[] { (i, -half), (i, half), (-half, i), (half, i) })
                                c.Place(at.X + x, at.Y + y, "R2 Tavern Wall");
                    c.Place(at.X, at.Y, "R2 Tavern Compass");
                    Solid(c, at, 0, -6, "R2 Tavern Bar", 2, 1);
                    foreach (var (x, y) in new[] { (-6, -2), (6, -2), (-6, 4), (6, 4) })
                        c.Place(at.X + x, at.Y + y, "R2 Tavern Table");
                    foreach (var (x, y) in new[] { (-7, -7), (7, -7), (-8, 7), (8, 7) })
                        c.Place(at.X + x, at.Y + y, "R2 Keg Stack");
                    foreach (var (x, y) in new[] { (-8, -5), (8, -5), (-7, 8), (7, 8) })
                        c.Place(at.X + x, at.Y + y, "R2 Ale Keg");
                    c.Place(at.X - 4, at.Y + 11, "R2 Ship Mast");
                    c.Place(at.X + 4, at.Y + 11, "R2 Ship Mast");
                },
            },
            new Realm2Camp
            {
                Key = "wolves", Name = "the Werewolf Pack's den", Boss = "R2 Pack Alpha", Radius = 11, On = Mid,
                Ground = "R2 Trampled Earth",
                Followers = Circle("R2 Pack Wolf", 5, 4, 0),
                // a hollow under the moon stones, three dens round it, the bones of what they've caught
                Paint = (c, at) =>
                {
                    c.Place(at.X, at.Y, "R2 Moon Circle");
                    Solid(c, at, 0, -9, "R2 Wolf Den", 1, 1);
                    Solid(c, at, -9, -2, "R2 Wolf Den", 1, 1);
                    Solid(c, at, 9, -2, "R2 Wolf Den", 1, 1);
                    foreach (var (x, y) in new[] { (-5, -7), (5, -7), (-8, 5), (8, 5) })
                        c.Place(at.X + x, at.Y + y, "R2 Moon Stone");
                    Strew(c, at, 9, "R2 Gnawed Bones", 12);
                },
            },
            new Realm2Camp
            {
                Key = "merchant", Name = "the Illegal Animal Merchant", Boss = "R2 Beast Merchant", Radius = 11, On = Mid,
                Ground = "R2 Trampled Earth",
                Followers = new[] { ("R2 Smuggled Tiger", -5.0, 2.0), ("R2 Smuggled Basilisk", 0.0, -5.0), ("R2 Smuggled Unicorn", 5.0, 2.0) },
                // a show ring strewn with straw, each beast before its burst cage; his wagons behind
                Paint = (c, at) =>
                {
                    c.Place(at.X, at.Y, "R2 Show Ring");
                    Solid(c, at, -4, -9, "R2 Merchant Wagon", 1, 1);
                    Solid(c, at, 4, -9, "R2 Merchant Wagon", 1, 1);
                    foreach (var (x, y) in new[] { (-8, 1), (-8, 4), (0, -8), (8, 1), (8, 4), (-9, -4), (9, -4) })
                        c.Place(at.X + x, at.Y + y, "R2 Beast Cage");
                    foreach (var (x, y) in new[] { (-7, -7), (7, -7), (-5, 9), (5, 9) })
                        c.Place(at.X + x, at.Y + y, "R2 Ale Keg");
                },
            },
            new Realm2Camp
            {
                Key = "sword", Name = "the False Sword in the Stone", Boss = "R2 False Sword", Radius = 12, On = Mid,
                Ground = "R2 Old Stones",
                // the circle it holds the stone with, standing stones round that, and the knights who tried it
                Paint = (c, at) =>
                {
                    c.Annulus(at, 8, 9.4, "R2 Waystone Floor");
                    c.Place(at.X, at.Y, "R2 Sword Circle");
                    c.Ring(at, 10.4, 8, "R2 Rune Stone", 0.5);
                    foreach (var (x, y) in new[] { (-6, 4), (6, 3), (0, 8), (-7, -3), (7, -4) })
                        c.Place(at.X + x, at.Y + y, "R2 Fallen Knight");
                },
            },
            new Realm2Camp
            {
                Key = "rebels", Name = "the Rebel Outpost", Boss = "R2 Rebel Commander", Radius = 13, On = High,
                Ground = "R2 Trampled Earth",
                Followers = new[]
                {
                    ("R2 Rebel Engineer", 0.0, 3.0), ("R2 Rebel Sharpshooter", -8.0, -4.0),
                    ("R2 Rebel Sharpshooter", 8.0, -4.0), ("R2 Rebel Brawler", 3.0, 5.0),
                },
                // the parade ground with the rebels' star, tents behind, lookouts at the sharpshooters'
                // posts, sandbags either side of the way in
                Paint = (c, at) =>
                {
                    c.Place(at.X, at.Y, "R2 Rebel Star");
                    foreach (var (x, y) in new[] { (-5, -9), (0, -10), (5, -9) })
                        Solid(c, at, x, y, "R2 War Tent", 1, 1);
                    foreach (var (x, y) in new[] { (-10, -5), (10, -5) })
                        c.Place(at.X + x, at.Y + y, "R2 Watchtower");
                    foreach (var (x, y) in new[] { (-9, -2), (-10, 0), (9, -2), (10, 0), (-6, 10), (-5, 10), (-4, 10), (4, 10), (5, 10), (6, 10) })
                        c.Place(at.X + x, at.Y + y, "R2 Sandbags");
                    foreach (var (x, y) in new[] { (-3, 10), (3, 10), (-8, 7), (8, 7) })
                        c.Place(at.X + x, at.Y + y, "R2 Rebel Banner");
                },
            },
            new Realm2Camp
            {
                Key = "brood", Name = "the Giant Critter Brood", Boss = "R2 Critter Brood", Radius = 13, On = Gods,
                Ground = "R2 Nest Mulch",
                Followers = Circle("R2 Critter Egg", 8, 7, 0.5),
                // her web, spires of chewed earth round it, clutches of eggs between them
                Paint = (c, at) =>
                {
                    c.Place(at.X, at.Y, "R2 Brood Web");
                    c.Ring(at, 11.2, 7, "R2 Hive Spire", 0.25);
                    c.Ring(at, 9.6, 7, "R2 Egg Pod", 0.7);
                    Strew(c, at, 10, "R2 Gnawed Bones", 6);
                },
            },
            new Realm2Camp
            {
                Key = "smith", Name = "the Infernal Ironsmith", Boss = "R2 Infernal Ironsmith", Radius = 13, On = Gods,
                Ground = "R2 Forge Cinders",
                Followers = new[] { ("R2 Infernal Anvil", 0.0, 0.0) },
                // a seal run with molten iron, a furnace on three sides, racks of his work, quenching troughs
                Paint = (c, at) =>
                {
                    c.Place(at.X, at.Y, "R2 Forge Seal");
                    Solid(c, at, 0, -10, "R2 Great Furnace", 1, 1);
                    Solid(c, at, -10, -3, "R2 Great Furnace", 1, 1);
                    Solid(c, at, 10, -3, "R2 Great Furnace", 1, 1);
                    foreach (var (x, y) in new[] { (-4, -9), (4, -9), (-6, -8), (6, -8), (-9, 5), (9, 5) })
                        c.Place(at.X + x, at.Y + y, "R2 Forge Rack");
                    foreach (var (x, y) in new[] { (-7, 8), (7, 8), (-9, 1), (9, 1) })
                        c.Place(at.X + x, at.Y + y, "R2 Lava Trough");
                },
            },
            new Realm2Camp
            {
                Key = "dragon", Name = "the Slumbering Dragon", Boss = "R2 Slumbering Dragon", Radius = 14, On = Gods,
                Ground = "R2 Obsidian Ground",
                Followers = new[] { ("R2 Dragon's Treasure", 0.0, -2.0) },
                // its hoard, fangs of obsidian round it, the hall's broken pillars, and who came before
                Paint = (c, at) =>
                {
                    c.Disc(at, 5, "R2 Dragon Gold");
                    c.Place(at.X, at.Y, "R2 Hoard Floor");
                    Solid(c, at, 0, -10, "R2 Dragon Skull", 1, 1);
                    c.Ring(at, 12.2, 9, "R2 Obsidian Fang", 0.5);
                    foreach (var (x, y) in new[] { (-7, -6), (7, -6), (-8, 4), (8, 4) })
                        c.Place(at.X + x, at.Y + y, "R2 Gold Pillar");
                    Strew(c, at, 11, "R2 Dragon Bones", 5);
                },
            },
        };

        public static Realm2Camp Of(string key) => All.Concat(Waystones).FirstOrDefault(c => c.Key == key);

        private static (string, double, double)[] Circle(string id, int count, double r, double turn) =>
            Enumerable.Range(0, count).Select(i =>
            {
                var a = Math.PI * 2 * (i + turn) / count;
                return (id, Math.Cos(a) * r, Math.Sin(a) * r);
            }).ToArray();

        /// <summary>A model bigger than its tile, and what fills the ones beside (`side`) and behind it (`back`).</summary>
        public static void Solid(Realm2Canvas c, IntPoint at, int x, int y, string obj, int side, int back)
        {
            for (var i = -side; i <= side; i++)
                for (var j = -back; j <= 0; j++)
                    c.Place(at.X + x + i, at.Y + y + j, i == 0 && j == 0 ? obj : "R2 Blocker");
        }

        // ---- the sealed waystones: three in the Godlands from the start, each with a guardian who must
        // fall before it opens (RealmManager.Camps.cs)

        public const double WaystonesApart = 90;

        public static readonly Realm2Camp[] Waystones =
        {
            Sealed("marshal", "the Iron Marshal", "the Marshal's Waystone", "R2 Iron Marshal", Circle("R2 Marshal's Soldier", 8, 4, 0)),
            Sealed("magistrate", "the Gilded Magistrate", "the Magistrate's Waystone", "R2 Gilded Magistrate"),
            Sealed("prophet", "the Pale Prophet", "the Prophet's Waystone", "R2 Pale Prophet", ("R2 Orb of Dawn", -4, 0), ("R2 Orb of Dusk", 4, 0)),
        };

        // the waystone in chains in the middle of a broken ring of pylons, its guardian before it
        private static Realm2Camp Sealed(string key, string name, string seals, string boss, params (string, double, double)[] followers) => new Realm2Camp
        {
            Key = key, Name = name, Seals = seals, Boss = boss, Radius = 13, On = Gods, Ground = "R2 Old Stones",
            Followers = followers.Prepend(("R2 Sealed Waystone", 0, 0)).ToArray(),
            Paint = (c, at) =>
            {
                c.Disc(at, 8.6, "R2 Waystone Floor");
                c.Annulus(at, 10.2, 11.2, "R2 Waystone Floor");
                c.Place(at.X, at.Y, "R2 Sealed Circle");
                c.Ring(at, 10.7, 8, "R2 Waystone Pylon", Math.PI / 8);
            },
        };

        private static void Strew(Realm2Canvas c, IntPoint at, double r, string obj, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var a = c.Rand.NextDouble() * Math.PI * 2;
                var d = 2 + c.Rand.NextDouble() * (r - 2);
                int x = (int)(at.X + Math.Cos(a) * d), y = (int)(at.Y + Math.Sin(a) * d);
                if (c.Inside(x, y) && c.At(x, y).TileObj == null)
                    c.Place(x, y, obj);
            }
        }

        /// <summary>The kinds a fresh realm gets: one of each, then more of those that live in the Godlands.</summary>
        public static List<Realm2Camp> Fresh(Random random)
        {
            var list = All.ToList();
            var far = All.Where(c => c.On.Contains(Realm2Themes.Godlands)).OrderBy(_ => random.Next()).ToList();
            for (var i = 0; list.Count < Wanted; i++)
                list.Add(far[i % far.Count]);
            return list;
        }

        /// <summary>
        /// A place for a camp: open, dry ground (`stand`) of one of its areas all the way across, away from
        /// where players arrive, the Lucky gods and everything in `taken`. Null when none turned up.
        /// </summary>
        public static IntPoint? Site(Realm2Layout layout, Realm2Camp camp, Func<int, int, bool> stand, IReadOnlyCollection<IntPoint> taken, Random random,
            Func<int, int, bool> fits = null)
        {
            var lucky = layout.Areas.First(a => a.Kind == Realm2Themes.Midlands).Events.Select(e => e.At).ToList();
            var r = camp.Radius + 1;
            for (var tries = 0; tries < 12000; tries++)
            {
                int x = random.Next(r, layout.Width - r), y = random.Next(r, layout.Height - r);
                if (layout.AreaAt(x, y) is not Realm2Area area || area.Theme != null || !camp.On.Contains(area.Kind)
                    || Realm2Canvas.Dist(layout.Start, x, y) < FromStart || lucky.Any(l => Realm2Canvas.Dist(l, x, y) < FromLucky)
                    || taken.Any(t => Realm2Canvas.Dist(t, x, y) < Apart) || fits != null && !fits(x, y))
                    continue;
                var open = true;
                for (var dx = -r; open && dx <= r; dx += 2)
                    for (var dy = -r; open && dy <= r; dy += 2)
                        if (dx * dx + dy * dy <= r * r)
                            open = layout.AreaAt(x + dx, y + dy)?.Theme == null && layout.AreaAt(x + dx, y + dy) != null && stand(x + dx, y + dy);
                if (open)
                    return new IntPoint(x, y);
            }
            return null;
        }

        /// <summary>The camp's ground and scenery, on a canvas of its own.</summary>
        public static Realm2Canvas Draw(XmlData data, Realm2Camp camp, IntPoint at, int seed)
        {
            var half = camp.Radius + 3;
            var c = new Realm2Canvas(data, seed, at.X - half, at.Y - half, half * 2 + 1, half * 2 + 1, null);
            // a worn edge rather than a clean circle
            for (var x = at.X - half; x <= at.X + half; x++)
                for (var y = at.Y - half; y <= at.Y + half; y++)
                    if (Realm2Canvas.Dist(at, x, y) < camp.Radius + (c.Noise(x, y, 0.3, 3) - 0.5) * 4)
                        c.Set(x, y, camp.Ground);
            camp.Paint(c, at);
            return c;
        }
    }
}
