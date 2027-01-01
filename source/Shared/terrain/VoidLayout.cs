using System.Collections.Generic;

namespace Shared.terrain
{
    /// <summary>
    /// The Void's platform and what the Void Entity does to it (from Exalted Sanctum's realm/worlds/TheVoid.cs, AGPL-3.0, as this
    /// repository): two rivers of Pure Evil cut it in four, and its rim goes under ring by ring. The world is VoidWorld.
    /// </summary>
    public static class VoidLayout
    {
        public const string Boss = "LH Void Entity", Platform = "LH Void Platform", Evil = "Pure Evil";
        public const string Landmark = "LH Void Landmark", Middle = "LH Void Landmark C";
        /// <summary>A river's ends: the up-and-down one's, then the level one's.</summary>
        public static readonly string[] Ends = { "LH Void Landmark N", "LH Void Landmark S", "LH Void Landmark W", "LH Void Landmark E" };
        /// <summary>The Entity's four copies, and the way each goes: north, east, south, west.</summary>
        public static readonly string[] Copies = { "LH Void Entity N", "LH Void Entity E", "LH Void Entity S", "LH Void Entity W" };
        /// <summary>Rings that go under before the whole platform does.</summary>
        public const int Rings = 5;

        /// <summary>The platform's rim: each of its squares with one beside it, diagonals too, that isn't.</summary>
        public static List<(int x, int y)> Rim(bool[,] disc)
        {
            int w = disc.GetLength(0), h = disc.GetLength(1);
            bool At(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && disc[x, y];
            var rim = new List<(int x, int y)>();
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    if (!disc[x, y])
                        continue;
                    var inner = true;
                    for (var dy = -1; dy <= 1 && inner; dy++)
                        for (var dx = -1; dx <= 1 && inner; dx++)
                            inner = At(x + dx, y + dy);
                    if (!inner)
                        rim.Add((x, y));
                }
            return rim;
        }

        // the pentagram on Malus's floor (LH Pent 1 to 49 in reading order): each row's offset from the middle, its first and last x
        private static readonly (int y, int from, int to)[] PentRows =
        {
            (-3, -2, 2), (-2, -3, -1), (-2, 1, 3), (-1, -3, 3), (0, -3, 4), (1, -3, 3), (2, -3, 3), (3, -2, 3), (4, -1, 1)
        };

        public static IEnumerable<(int n, int x, int y)> Pentagram()
        {
            var n = 0;
            foreach (var (y, from, to) in PentRows)
                for (var x = from; x <= to; x++)
                    yield return (++n, x, y);
        }
    }
}
