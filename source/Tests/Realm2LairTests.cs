using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds.realm2;
using Xunit;

namespace Tests
{
    // The lairs of Realm 2's lands (Realm2EventPainter.MakeLairs): one for each of a land's quests,
    // inside the land, clear of its arena, dressed with what the game has, and open to walk into.
    public class Realm2LairTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        public static IEnumerable<object[]> Lands() => Realm2Themes.Events.Select(t => new object[] { t.Key });

        // a later land may be drawn over an earlier one's lair: its quest must not go there, on
        // ground that isn't its land's
        [Fact]
        public void ALairUnderALaterLandIsGone()
        {
            var theme = Realm2Themes.Events.First(t => t.Quests.Contains("R2 Hornet Queen"));
            var layout = new Realm2Layout { Width = 40, Height = 40, AreaOf = new int[40, 40] };
            var first = new Realm2Area { Index = 0, Theme = theme, Lairs = { new IntPoint(10, 10), new IntPoint(30, 30) } };
            layout.Areas.Add(first);
            layout.Areas.Add(new Realm2Area { Index = 1, Theme = Realm2Themes.Events.First(t => t != theme) });
            Assert.Equal(first.Lairs[0], layout.LairOf(first, theme.Quests[0]));
            Assert.Equal(first.Lairs[1], layout.LairOf(first, theme.Quests[1]));
            layout.AreaOf[30, 30] = 1;
            Assert.Equal(first.Lairs[0], layout.LairOf(first, theme.Quests[0]));
            Assert.Null(layout.LairOf(first, theme.Quests[1]));
            Assert.Null(layout.LairOf(first, "Pirate"));
        }

        [Theory]
        [MemberData(nameof(Lands))]
        public void EveryQuestHasALairToWalkInto(string key)
        {
            var data = Res.Value.GameData;
            var theme = Realm2Themes.Events.First(t => t.Key == key);
            foreach (var id in new[] { theme.Lair.Floor, theme.Lair.Landmark, theme.Lair.Round })
                Assert.True(data.IdToObjectType.ContainsKey(id), $"{key}: no {id}");
            for (var seed = 1; seed <= 12; seed++)
            {
                var at = new IntPoint(200, 200);
                var painter = new Realm2EventPainter(data, seed, theme, at, 47 + seed % 10);
                painter.Paint((_, _) => true, null, false);
                Assert.True(painter.Lairs.Count == theme.Quests.Length, $"{key}, seed {seed}: {painter.Lairs.Count} lairs");
                var c = painter.Canvas;
                var own = new HashSet<(int, int)>(painter.Tiles.Select(t => (t.X, t.Y)));
                bool Open(int x, int y) => own.Contains((x, y)) && c.Walkable(x, y)
                    && !(c.At(x, y).TileObj is string o && data.ObjectDescs[data.IdToObjectType[o]].EnemyOccupySquare);
                var seen = new HashSet<(int, int)> { (at.X, at.Y) };
                var queue = new Queue<(int, int)>(seen);
                while (queue.Count > 0)
                {
                    var (x, y) = queue.Dequeue();
                    foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                        if (Open(n.Item1, n.Item2) && seen.Add(n))
                            queue.Enqueue(n);
                }
                foreach (var p in painter.Lairs)
                {
                    Assert.True(seen.Contains((p.X, p.Y)), $"{key}, seed {seed}: a lair is walled in");
                    Assert.Equal(theme.Lair.Floor, c.At(p.X, p.Y).TileObj);
                    Assert.True(Realm2Canvas.Dist(p, at.X, at.Y) > 19 + 8);
                    // dry, safe ground right across it
                    for (var x = p.X - 8; x <= p.X + 8; x++)
                        for (var y = p.Y - 8; y <= p.Y + 8; y++)
                            if (Realm2Canvas.Dist(p, x, y) <= 8)
                                Assert.True(c.Walkable(x, y), $"{key}, seed {seed}: {x - p.X}, {y - p.Y} in a lair can't be walked on");
                }
                if (painter.Lairs.Count > 1)
                    Assert.True(Realm2Canvas.Dist(painter.Lairs[0], painter.Lairs[1].X, painter.Lairs[1].Y) >= 24);
            }
        }
    }
}
