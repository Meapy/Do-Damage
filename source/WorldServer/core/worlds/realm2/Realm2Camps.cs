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
                Key = "tavern", Name = "the Pirate's Tavern", Boss = "R2 Haunted Piano", Radius = 9, On = Low,
                Ground = "R2 Tavern Boards",
                Followers = Circle("R2 Tavern Brawler", 4, 4.5, 0.5).Concat(Circle("R2 Tavern Cutlass", 2, 5.5, 0)).ToArray(),
                // a roofless common room: walls with a door on each side, tables to dodge round, kegs in the corners
                Paint = (c, at) =>
                {
                    const int half = 8;
                    c.Square(at, half, "R2 Tavern Boards");
                    for (var i = -half; i <= half; i++)
                        if (Math.Abs(i) > 2)
                            foreach (var (x, y) in new[] { (i, -half), (i, half), (-half, i), (half, i) })
                                c.Place(at.X + x, at.Y + y, "R2 Tavern Wall");
                    foreach (var (x, y) in new[] { (-5, -3), (5, -3), (-5, 4), (5, 4) })
                        c.Place(at.X + x, at.Y + y, "R2 Tavern Table");
                    foreach (var (x, y) in new[] { (-7, -7), (-6, -7), (7, -7), (7, -6), (-7, 7), (7, 7) })
                        c.Place(at.X + x, at.Y + y, "R2 Ale Keg");
                },
            },
            new Realm2Camp
            {
                Key = "wolves", Name = "the Werewolf Pack's den", Boss = "R2 Pack Alpha", Radius = 10, On = Mid,
                Ground = "R2 Trampled Earth",
                Followers = Circle("R2 Pack Wolf", 5, 4, 0),
                Paint = (c, at) =>
                {
                    c.Ring(at, 8, 5, "R2 Wolf Den", 0.1);
                    Strew(c, at, 8, "R2 Gnawed Bones", 10);
                },
            },
            new Realm2Camp
            {
                Key = "merchant", Name = "the Illegal Animal Merchant", Boss = "R2 Beast Merchant", Radius = 10, On = Mid,
                Ground = "R2 Trampled Earth",
                Followers = new[] { ("R2 Smuggled Tiger", -5.0, 2.0), ("R2 Smuggled Basilisk", 0.0, -5.0), ("R2 Smuggled Unicorn", 5.0, 2.0) },
                // each beast stands between two cages; the wagon behind
                Paint = (c, at) =>
                {
                    foreach (var (x, y) in new[] { (-7, 2), (-5, 4), (-1, -7), (1, -7), (7, 2), (5, 4) })
                        c.Place(at.X + x, at.Y + y, "R2 Beast Cage");
                    c.Place(at.X - 5, at.Y - 6, "R2 Merchant Wagon");
                    c.Place(at.X + 5, at.Y - 6, "R2 Merchant Wagon");
                    Strew(c, at, 8, "R2 Gnawed Bones", 4);
                },
            },
            new Realm2Camp
            {
                Key = "sword", Name = "the False Sword in the Stone", Boss = "R2 False Sword", Radius = 11, On = Mid,
                Ground = "R2 Old Stones",
                Paint = (c, at) =>
                {
                    c.Ring(at, 9.5, 10, "R2 Broken Pillar");
                    c.Circle(at, 6, "R2 Waystone Floor");
                },
            },
            new Realm2Camp
            {
                Key = "rebels", Name = "the Rebel Outpost", Boss = "R2 Rebel Commander", Radius = 12, On = High,
                Ground = "R2 Trampled Earth",
                Followers = new[]
                {
                    ("R2 Rebel Engineer", 0.0, 3.0), ("R2 Rebel Sharpshooter", -8.0, -4.0),
                    ("R2 Rebel Sharpshooter", 8.0, -4.0), ("R2 Rebel Brawler", 3.0, 5.0),
                },
                // tents behind, sandbags at the sharpshooters' posts and either side of the way in
                Paint = (c, at) =>
                {
                    foreach (var (x, y) in new[] { (-4, -8), (0, -9), (4, -8) })
                        c.Place(at.X + x, at.Y + y, "R2 Rebel Tent");
                    foreach (var (x, y) in new[] { (-9, -6), (-10, -4), (9, -6), (10, -4), (-5, 9), (-4, 9), (4, 9), (5, 9) })
                        c.Place(at.X + x, at.Y + y, "R2 Sandbags");
                    c.Place(at.X - 7, at.Y + 7, "R2 Rebel Banner");
                    c.Place(at.X + 7, at.Y + 7, "R2 Rebel Banner");
                },
            },
            new Realm2Camp
            {
                Key = "brood", Name = "the Giant Critter Brood", Boss = "R2 Critter Brood", Radius = 12, On = Gods,
                Ground = "R2 Nest Mulch",
                Followers = Circle("R2 Critter Egg", 8, 7, 0.5),
                Paint = (c, at) => c.Ring(at, 10, 14, "R2 Egg Cluster", 0.3),
            },
            new Realm2Camp
            {
                Key = "smith", Name = "the Infernal Ironsmith", Boss = "R2 Infernal Ironsmith", Radius = 12, On = Gods,
                Ground = "R2 Forge Cinders",
                Followers = new[] { ("R2 Infernal Anvil", 0.0, 0.0) },
                Paint = (c, at) =>
                {
                    foreach (var (x, y) in new[] { (-8, -6), (8, -6), (-8, 6), (8, 6) })
                        c.Place(at.X + x, at.Y + y, "R2 Coal Furnace");
                    foreach (var (x, y) in new[] { (-3, -10), (0, -10), (3, -10) })
                        c.Place(at.X + x, at.Y + y, "R2 Weapon Rack");
                },
            },
            new Realm2Camp
            {
                Key = "dragon", Name = "the Slumbering Dragon", Boss = "R2 Slumbering Dragon", Radius = 13, On = Gods,
                Ground = "R2 Obsidian Ground",
                Followers = new[] { ("R2 Dragon's Treasure", 0.0, -2.0) },
                Paint = (c, at) =>
                {
                    c.Disc(at, 6, "R2 Dragon Gold");
                    c.Ring(at, 11, 9, "R2 Obsidian Spire", 0.2);
                    Strew(c, at, 10, "R2 Dragon Bones", 5);
                },
            },
        };

        public static Realm2Camp Of(string key) => All.FirstOrDefault(c => c.Key == key);

        private static (string, double, double)[] Circle(string id, int count, double r, double turn) =>
            Enumerable.Range(0, count).Select(i =>
            {
                var a = Math.PI * 2 * (i + turn) / count;
                return (id, Math.Cos(a) * r, Math.Sin(a) * r);
            }).ToArray();

        private static void Strew(Realm2Canvas c, IntPoint at, double r, string obj, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var a = c.Rand.NextDouble() * Math.PI * 2;
                var d = 2 + c.Rand.NextDouble() * (r - 2);
                c.Place((int)(at.X + Math.Cos(a) * d), (int)(at.Y + Math.Sin(a) * d), obj);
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
