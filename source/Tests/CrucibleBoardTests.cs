using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.champions;
using Shared.crucible;
using Shared.database.leaderboard;
using Shared.quests;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Crucible's leaderboard (DbCrucibleRuns), on a Redis of its own.
    public class CrucibleBoardTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public CrucibleBoardTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        private static CrucibleStanding Climb(int floor, int seconds, params string[] players) => new(floor, seconds, players.ToList());

        // a climb of its own, saved once
        private void Add(bool group, int floor, int seconds, params string[] players) =>
            DbCrucibleRuns.Save(_db, new HashSet<string>(), new[] { Climb(floor, seconds, players) }, group);

        private string Board(bool solo, int count = 10) => string.Join("; ",
            DbCrucibleRuns.Top(_db, count, solo).Select(r => $"{r.Floors} {r.Seconds} {string.Join(",", r.Players)}"));

        // saved as each floor falls: the climb's entries take the place of its earlier ones, and only those
        [Fact]
        public void AClimbReplacesWhatItSavedBefore()
        {
            Add(true, 5, 400, "Di", "Ed");
            var saved = new HashSet<string>();
            DbCrucibleRuns.Save(_db, saved, new[] { Climb(5, 500, "Ann", "Bo") }, true);
            Assert.Equal("5 400 Di,Ed; 5 500 Ann,Bo", Board(false));

            DbCrucibleRuns.Save(_db, saved, new[] { Climb(6, 700, "Ann", "Bo") }, true);
            Assert.Equal("6 700 Ann,Bo; 5 400 Di,Ed", Board(false));
            Assert.Equal(2, _db.SortedSetLength(DbCrucibleRuns.Key));

            // Bo left at the sixth
            var split = new[] { Climb(7, 900, "Ann"), Climb(6, 700, "Ann", "Bo") };
            DbCrucibleRuns.Save(_db, saved, split, true);
            DbCrucibleRuns.Save(_db, saved, split, true); // and again as the climb ends
            Assert.Equal("7 900 Ann; 6 700 Ann,Bo; 5 400 Di,Ed", Board(false));
            Assert.Equal(3, _db.SortedSetLength(DbCrucibleRuns.Key));

            // an admin came in: off the board, and nobody else's climb with it
            DbCrucibleRuns.Save(_db, saved, new List<CrucibleStanding>(), true);
            Assert.Equal("5 400 Di,Ed", Board(false));
        }

        // one player's many climbs hold one place, however many there are
        [Fact]
        public void NobodyFillsTheBoard()
        {
            for (var i = 0; i < 30; i++)
                Add(false, 5, 300 + i, "Ann");
            Add(false, 5, 900, "Bo");
            Add(false, 2, 100, "Cy");
            Add(false, 7, 2000, "Bo");
            Add(true, 6, 600, "Ann", "Bo");
            Assert.Equal("7 2000 Bo; 5 300 Ann; 2 100 Cy", Board(true));
            Assert.Equal("6 600 Ann,Bo", Board(false));
        }

        // the Hall of Champions' boards go by the same places
        [Fact]
        public void TheHallAgreesWithTheBoard()
        {
            var names = new[] { "Ann", "Bo", "Cy" };
            _db.StringSet("nextAccId", names.Length + 1);
            for (var i = 1; i <= names.Length; i++)
            {
                _db.HashSet($"account.{i}", new HashEntry[] { new("name", names[i - 1]), new("lastSeen", "1") });
                _db.HashSet("names", names[i - 1].ToUpperInvariant(), i.ToString());
            }
            Add(true, 10, 3000, "Ann", "Bo");
            Add(true, 7, 1500, "Ann", "Bo", "Cy");
            Add(true, 6, 900, "Bo", "Ann", "Cy");
            Add(true, 6, 950, "Bo");
            Add(false, 5, 400, "Cy");
            Add(false, 5, 300, "Cy");

            var quests = QuestData.Load(Path.Combine(System.AppContext.BaseDirectory, "resources", "data", "quests.json"));
            var boards = new ChampionSweep(_db, quests).Run(0).Boards;

            Assert.Equal(new[] { (1, 10L, "Ann, Bo"), (2, 7L, "Ann, Bo, Cy") },
                boards[(int)ChampionTab.CrucibleGroup].Select(r => (r.Rank, r.Value, r.Name)).ToArray());
            Assert.Equal("10 3000 Ann,Bo; 7 1500 Ann,Bo,Cy", Board(false));
            Assert.Equal("Cy", boards[(int)ChampionTab.CrucibleSolo].Single().Name);
        }
    }
}
