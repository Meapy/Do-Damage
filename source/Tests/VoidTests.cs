using System.Collections.Generic;
using System.Linq;
using Shared.terrain;
using Shared.terrain.rooms;
using WorldServer.logic.behaviors;
using Xunit;

namespace Tests
{
    [Collection("BehaviorDb")]
    public class VoidTests
    {
        // the floors the dying Entity paints: whole pictures, every ground known and every one with its Elder version
        [Fact]
        public void TheFloorsItPaintsAreWhole()
        {
            var tiles = LostHallsTests.Data.Value.Res.GameData.IdToTileType;
            Assert.Equal(5, VoidFloors.Steps.Length);
            foreach (var picture in VoidFloors.Steps)
            {
                Assert.Equal(2 * VoidFloors.Half + 1, picture.Length);
                Assert.All(picture, row => Assert.Equal(2 * VoidFloors.Half + 1, row.Length));
                Assert.All(picture.SelectMany(r => r).Where(c => c != '.'), c => Assert.Contains(c, VoidFloors.Grounds.Keys));
            }
            foreach (var id in VoidFloors.Grounds.Values.Concat(VoidLayout.Ends).Append(VoidLayout.Middle).Append(VoidLayout.Evil).Append(VoidLayout.Platform))
            {
                Assert.True(tiles.ContainsKey(id), id);
                Assert.True(tiles.ContainsKey("Elder " + id), $"no Elder {id}");
            }
            var objects = LostHallsTests.Data.Value.Res.GameData.IdToObjectType;
            Assert.Equal(49, VoidLayout.Pentagram().Count());
            Assert.All(VoidLayout.Pentagram(), p => Assert.True(objects.ContainsKey("LH Pent " + p.n)));
        }

        // the platform loses a ring at a time, and is still wide enough to fight on after the last
        [Theory]
        [InlineData(17.5)]
        [InlineData(23.5)]
        public void ThePlatformGoesUnderRingByRing(double rim)
        {
            var disc = new bool[65, 65];
            for (var y = 0; y < 65; y++)
                for (var x = 0; x < 65; x++)
                    disc[x, y] = (x - 32) * (x - 32) + (y - 32) * (y - 32) <= rim * rim;
            for (var k = 1; k <= VoidLayout.Rings; k++)
            {
                var ring = VoidLayout.Rim(disc);
                foreach (var (x, y) in ring)
                    disc[x, y] = false;
                // a tile or two off each way: the diagonals go a little faster
                for (var y = 0; y < 65; y++)
                    for (var x = 0; x < 65; x++)
                    {
                        var far = System.Math.Sqrt((x - 32) * (x - 32) + (y - 32) * (y - 32));
                        Assert.False(disc[x, y] && far > rim - k + 0.5, $"{x},{y} is left after ring {k}");
                        Assert.False(!disc[x, y] && far < rim - 1.45 * k, $"{x},{y} went with ring {k}");
                    }
            }
        }

        // it goes under at a river's end at least a quarter turn on, so it always passes players on the way
        [Fact]
        public void ItAlwaysFindsAnEndToGoUnderAt()
        {
            for (var deg = -360; deg <= 720; deg += 5)
            {
                var end = VoidEntityFight.EndingEnd(deg * System.Math.PI / 180);
                var ahead = ((end * 180 / System.Math.PI - deg) % 360 + 360) % 360;
                Assert.InRange(ahead, 89.9, 180.1);
            }
            Assert.True(VoidEntityFight.Passed(-0.1, 0.1, 0));
            Assert.True(VoidEntityFight.Passed(6.2, 6.4, 0));
            Assert.False(VoidEntityFight.Passed(0.1, 0.2, 0));
        }
    }
}
