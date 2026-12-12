using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.worlds.impl;
using Xunit;

namespace Tests
{
    // The Secluded Thicket's map against what SecludedThicketWorld counts on: the three bosses, its
    // doors and the masks' places, and the way from each boss to the next only through its door.
    public class SecludedThicketTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private sealed class Square
        {
            public string Ground, Object, Region;
        }

        private static Square[,] Map()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "Secluded Thicket.jm");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            int w = root.GetProperty("width").GetInt32(), h = root.GetProperty("height").GetInt32();
            string First(JsonElement e, string name) =>
                e.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() > 0 ? list[0].GetProperty("id").GetString() : null;
            var dict = root.GetProperty("dict").EnumerateArray().Select(e => new Square
            {
                Ground = e.TryGetProperty("ground", out var g) ? g.GetString() : null, Object = First(e, "objs"), Region = First(e, "regions")
            }).ToArray();
            using var data = new MemoryStream();
            using (var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(root.GetProperty("data").GetString())), CompressionMode.Decompress))
                z.CopyTo(data);
            var bytes = data.ToArray();
            var map = new Square[w, h];
            for (var i = 0; i < w * h; i++)
                map[i % w, i / w] = dict[bytes[i * 2] << 8 | bytes[i * 2 + 1]];
            return map;
        }

        private static HashSet<(int, int)> Reached(Square[,] map, XmlData data, params int[] openRows)
        {
            bool Walk(int x, int y)
            {
                var s = map[x, y];
                if (s.Ground == null || data.Tiles[data.IdToTileType[s.Ground]].NoWalk)
                    return false;
                if (openRows.Contains(y) && x >= SecludedThicketWorld.DoorLeft && x <= SecludedThicketWorld.DoorRight || s.Object == null)
                    return true;
                var desc = data.ObjectDescs[data.IdToObjectType[s.Object]];
                return !desc.OccupySquare && !desc.FullOccupy && !desc.EnemyOccupySquare && !desc.Static || desc.Enemy;
            }
            var seen = new HashSet<(int, int)>();
            var queue = new Queue<(int X, int Y)>();
            for (var x = 0; x < map.GetLength(0); x++)
                for (var y = 0; y < map.GetLength(1); y++)
                    if (map[x, y].Region == "Spawn")
                    {
                        Assert.True(Walk(x, y));
                        seen.Add((x, y));
                        queue.Enqueue((x, y));
                    }
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (nx >= 0 && ny >= 0 && nx < map.GetLength(0) && ny < map.GetLength(1) && Walk(nx, ny) && seen.Add((nx, ny)))
                        queue.Enqueue((nx, ny));
            }
            return seen;
        }

        [Fact]
        public void EachDoorLeadsToTheNextBoss()
        {
            var data = Res.Value.GameData;
            var map = Map();
            (int, int) Where(string id)
            {
                var at = (from x in Enumerable.Range(0, map.GetLength(0)) from y in Enumerable.Range(0, map.GetLength(1)) where map[x, y].Object == id select (x, y)).ToList();
                Assert.Single(at);
                return at[0];
            }
            var tez = Where(SecludedThicketWorld.Tezcacoatl);
            var dorado = Where(SecludedThicketWorld.Dorado);
            var xolotl = Where(SecludedThicketWorld.Xolotl);
            Assert.Equal((SecludedThicketWorld.MiddleX, SecludedThicketWorld.MiddleY), dorado);
            Assert.Equal(((int)SecludedThicketWorld.XolotlX, (int)SecludedThicketWorld.XolotlY), xolotl);

            var shut = Reached(map, data);
            Assert.Contains(tez, shut);
            Assert.DoesNotContain(dorado, shut);
            var first = Reached(map, data, SecludedThicketWorld.TezDoorRow);
            Assert.Contains(dorado, first);
            Assert.DoesNotContain(xolotl, first);
            var all = Reached(map, data, SecludedThicketWorld.TezDoorRow, SecludedThicketWorld.NorthDoorRow);
            Assert.Contains(xolotl, all);
            foreach (var (name, x, y) in SecludedThicketWorld.Masks)
            {
                Assert.True(data.IdToObjectType.ContainsKey(name), name);
                Assert.Contains(((int)x, (int)y), all);
            }
            // where players caught in a doorway are put
            Assert.Contains((64, 77), all);
            Assert.Contains((64, 50), all);
            // the four totems' places
            foreach (var dx in new[] { -7, 7 })
                foreach (var dy in new[] { -7, 7 })
                    Assert.Contains((xolotl.Item1 + dx, xolotl.Item2 + dy), all);
        }
    }
}
