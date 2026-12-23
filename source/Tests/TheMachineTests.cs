using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Shared.resources;
using WorldServer.core.worlds.impl;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    // The Machine: its map, the places the fight uses (MachineWorld.cs, BehaviorDb.TheMachine.cs) and its
    // objects agree.
    public class TheMachineTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() => new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static (string Ground, string Object, string Region)[,] Map()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "worlds", "Dungeons", "The Machine.jm")));
            var r = doc.RootElement;
            int w = r.GetProperty("width").GetInt32(), h = r.GetProperty("height").GetInt32();
            using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(r.GetProperty("data").GetString())), CompressionMode.Decompress);
            var raw = new MemoryStream();
            z.CopyTo(raw);
            var data = raw.ToArray();
            string Id(JsonElement e, string key) => e.TryGetProperty(key, out var list) && list.GetArrayLength() > 0 ? list[0].GetProperty("id").GetString() : null;
            var kinds = r.GetProperty("dict").EnumerateArray()
                .Select(e => (e.TryGetProperty("ground", out var g) ? g.GetString() : null, Id(e, "objs"), Id(e, "regions"))).ToArray();
            var map = new (string, string, string)[w, h];
            for (var i = 0; i < w * h; i++)
                map[i % w, i / w] = kinds[data[2 * i] << 8 | data[2 * i + 1]];
            return map;
        }

        private static bool Solid(string id) =>
            id != null && Res.Value.GameData.ObjectDescs[Res.Value.GameData.IdToObjectType[id]] is { } d && (d.OccupySquare || d.EnemyOccupySquare || d.FullOccupy);

        [Fact]
        public void TheRoomHoldsTheFight()
        {
            var map = Map();
            var data = Res.Value.GameData;
            var spawns = new List<(int X, int Y)>();
            bool Floor(double x, double y) => map[(int)x, (int)y] is { Ground: not null } t && !Solid(t.Object);
            for (var x = 0; x < map.GetLength(0); x++)
                for (var y = 0; y < map.GetLength(1); y++)
                {
                    var t = map[x, y];
                    Assert.True(t.Ground == null || data.IdToTileType.ContainsKey(t.Ground), t.Ground);
                    Assert.True(t.Object == null || data.IdToObjectType.ContainsKey(t.Object), t.Object);
                    if (t.Region == "Spawn")
                        spawns.Add((x, y));
                    // where they walk (Machine.OnFloor) and where the floor turns and goes
                    if (Math.Sqrt(Math.Pow(x + 0.5 - MachineWorld.CentreX, 2) + Math.Pow(y + 0.5 - MachineWorld.CentreY, 2)) <= 16)
                        Assert.True(Floor(x, y), $"{x},{y}: {t}");
                    if (t.Ground != null && !Solid(t.Object))
                        Assert.True(x >= MachineWorld.Lo && x <= MachineWorld.Hi && y >= MachineWorld.Lo && y <= MachineWorld.Hi, $"{x},{y}");
                }
            Assert.NotEmpty(spawns);
            Assert.All(spawns, s => Assert.True(Floor(s.X, s.Y)));
            Assert.All(MachineWorld.ServerSpots.Values.Concat(MachineWorld.Rifts), p => Assert.True(Floor(p.X, p.Y), $"{p.X},{p.Y}"));
            for (var i = 0; i < 400; i++)
                Assert.True(Machine.OnFloor(MachineWorld.CentreX + MachinePath.At(i).X, MachineWorld.CentreY + MachinePath.At(i).Y), $"petal {i}");
        }

        // each square of the floor has a plate to flash as (one that doesn't would never go or come back)
        [Fact]
        public void EveryPlateFlashes()
        {
            Assert.Equal(MachineWorld.Hi - MachineWorld.Lo + 1, MachineWorld.Surge.Length);
            Assert.All(MachineWorld.Surge, row => Assert.Equal(MachineWorld.Hi - MachineWorld.Lo + 1, row.Length));
            Assert.All(string.Concat(MachineWorld.Surge).Distinct(), c => Assert.Contains(c, "abcdefghijklmnopqrstuvwxyzABCDS. "));
            var tiles = Res.Value.GameData.IdToTileType;
            foreach (var t in Map())
                if (t.Ground != null && !Solid(t.Object))
                    Assert.True(tiles.ContainsKey(t.Ground.Replace("Machine ", "Machine Surge ")), t.Ground);
        }

        // each call is of servers that have a place to sleep, and every one of them is in a call
        [Fact]
        public void EveryServerIsCalled()
        {
            Assert.Equal(MachineWorld.ServerSpots.Keys.OrderBy(i => i), BehaviorDb.MachGroups.Values.SelectMany(g => g).OrderBy(i => i));
            Assert.Equal(BehaviorDb.MachGroups.Keys.OrderBy(i => i), BehaviorDb.MachCalls.SelectMany(c => c).OrderBy(i => i));
        }

        // every shot the fight fires is one its monster has (a missing one would just not be fired)
        [Fact]
        public void EveryoneHasTheirShots()
        {
            var want = new Dictionary<string, int[]>
            {
                [MachineWorld.Boss] = Enumerable.Range(0, 9).ToArray(),
                ["Firewall North Spawner"] = new[] { 0 }, ["Firewall South Spawner"] = new[] { 0 }, ["Firewall"] = new[] { 0 },
                ["The Glitch"] = new[] { 0, 1 }, ["Glitch Corpse"] = new[] { 2 },
            };
            foreach (var id in MachineWorld.ServerSpots.Keys)
                want[id] = id == "EUWest2" ? Array.Empty<int>()
                    : id.StartsWith("USWest") || id is "USNorthWest" or "USSouthWest" || id.StartsWith("USEast") ? new[] { 0, 1 } : new[] { 0 };
            var data = Res.Value.GameData;
            foreach (var (id, shots) in want)
            {
                var d = data.ObjectDescs[data.IdToObjectType[id]];
                Assert.All(shots, s => Assert.True(d.Projectiles.ContainsKey(s), $"{id} {s}"));
            }
            Assert.Equal(new[] { MachineWorld.Boss }, want.Keys.Where(id => data.ObjectDescs[data.IdToObjectType[id]].Quest));
        }
    }
}
