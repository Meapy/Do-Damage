using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.champions;
using Shared.quests;
using Shared.database.leaderboard;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Hard Mode week (DbHardModeWeek): the ten Hard Mode characters that earned the most fame
    // are paid 100, 75, 75, 50, 50, 40, 30, 20, 10, 10 gold, once.
    public class HardModeWeekTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public HardModeWeekTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void TheTopTenArePaidByPlaceOnce()
        {
            const int week = 3000;
            // twelve characters; account 5's two count apart, and fame adds up
            for (var i = 1; i <= 12; i++)
                DbHardModeWeek.Add(_db, week, i, 1, i * 100);
            DbHardModeWeek.Add(_db, week, 5, 2, 50);
            DbHardModeWeek.Add(_db, week, 5, 2, 50);
            DbHardModeWeek.Add(_db, week + 1, 1, 1, 99999); // another week

            var paid = new List<(int, int)>();
            var winners = DbHardModeWeek.Pay(_db, week, (acc, fame) => { paid.Add((acc, fame)); return acc != 4; });

            Assert.Equal(new[] { 100, 75, 75, 50, 50, 40, 30, 20, 10, 10 }, DbHardModeWeek.Rewards);
            Assert.Equal(10, paid.Count);
            Assert.Equal((12, 100), paid[0]);
            Assert.Equal((11, 75), paid[1]);
            Assert.Equal((10, 75), paid[2]);
            Assert.Equal((3, 10), paid[9]);
            // an account that couldn't be paid isn't listed as a winner
            Assert.Equal(9, winners.Count);
            Assert.Equal(9, DbHardModeWeek.PaidWinners(_db, week).Count);
            Assert.Equal((12, 1, 1200L, 100), DbHardModeWeek.PaidWinners(_db, week)[0]);

            // once only
            Assert.Empty(DbHardModeWeek.Pay(_db, week, (_, _) => true));

            Assert.Equal((2L, 1100L), DbHardModeWeek.PlaceOf(_db, week, 11, 1));
            Assert.Null(DbHardModeWeek.PlaceOf(_db, week, 99, 1));
        }

        // #hall-of-iron's feed: ids in order, the newest 50 kept, read after an id oldest first.
        [Fact]
        public void HardModeDeathsFeedDiscordInOrder()
        {
            Assert.Equal(0, DbHardModeDeaths.Newest(_db));
            for (var i = 1; i <= 55; i++)
                DbHardModeDeaths.Record(_db, new HardModeDeath { Name = "P" + i, Class = "Wizard", Fame = 1500 + i, Marks = 2 });
            Assert.Equal(55, DbHardModeDeaths.Newest(_db));
            var after = DbHardModeDeaths.After(_db, 52);
            Assert.Equal(new[] { 53, 54, 55 }, after.Select(d => d.Id).ToArray());
            Assert.Equal("P53", after[0].Name);
            // only the last 50 are kept
            Assert.Equal(50, DbHardModeDeaths.After(_db, 0).Count);
            Assert.Equal(1500, Shared.resources.HardMode.DiscordFame);
        }

        // The Legends' Hard Mode board: only Hard Mode deaths, by fame, alongside the time spans
        // every death goes on.
        [Fact]
        public void HardModeDeathsMakeTheirOwnLegends()
        {
            DbLegend.Insert(_db, 1, 1, 5000, hard: true);
            DbLegend.Insert(_db, 2, 1, 9000);
            DbLegend.Insert(_db, 3, 1, 7000, hard: true);
            // the inserts are fire-and-forget: wait for them
            for (var i = 0; i < 50 && _db.SortedSetLength("legends:all:byFame") < 3; i++)
                System.Threading.Thread.Sleep(20);
            System.Threading.Thread.Sleep(50);

            var hard = DbLegend.Get(_db, DbLegend.Hard);
            Assert.Equal(new[] { 3, 1 }, hard.Select(e => e.AccId).ToArray());
            Assert.Equal(new[] { 2, 3, 1 }, DbLegend.Get(_db, "all").Select(e => e.AccId).ToArray());
            Assert.Empty(DbLegend.Get(_db, "nonsense"));
        }

        // The Hall of Champions' Hard Mode Week board: each character its own place, shown as
        // itself under its account's name; a hidden account's left off.
        [Fact]
        public void TheHallRanksTheWeeksCharacters()
        {
            var quests = QuestData.Load(Path.Combine(System.AppContext.BaseDirectory, "resources", "data", "quests.json"));
            var week = QuestPeriods.WeekKey(DbChampions.Now(0));
            _db.StringSet("nextAccId", 3);
            _db.HashSet("account.1", new HashEntry[] { new("name", "Ana"), new("lastSeen", "1") });
            _db.HashSet("account.2", new HashEntry[] { new("name", "Bo"), new("lastSeen", "1") });
            _db.HashSet("account.3", new HashEntry[] { new("name", "Hid"), new("lastSeen", "1"), new("hidden", new byte[] { 1 }) });
            _db.HashSet("char.1.1", new HashEntry[] { new("charType", "782"), new("level", "20"), new("skin", "0") });
            _db.HashSet("char.1.2", new HashEntry[] { new("charType", "775"), new("level", "12"), new("skin", "0") });
            _db.HashSet("char.2.1", new HashEntry[] { new("charType", "784"), new("level", "20"), new("skin", "0") });
            DbHardModeWeek.Add(_db, week, 1, 1, 500);
            DbHardModeWeek.Add(_db, week, 1, 2, 300);
            DbHardModeWeek.Add(_db, week, 2, 1, 400);
            DbHardModeWeek.Add(_db, week, 3, 1, 900);
            DbHardModeWeek.Add(_db, week - 1, 2, 1, 5000);

            var board = new ChampionSweep(_db, quests).Run(0).Boards[(int)ChampionTab.HardModeWeek];

            Assert.Equal(new[] { ("Ana", 500L, (ushort)782, 1), ("Bo", 400L, (ushort)784, 2), ("Ana", 300L, (ushort)775, 3) },
                board.Select(r => (r.Name, r.Value, r.ObjectType, r.Rank)).ToArray());
            Assert.Equal("#2 on Hard Mode Week: 75 gold when the week ends",
                ChampionPlaces.None.With(ChampionTab.HardModeWeek, 2).Describe().Single());
            var def = ChampionBoards.Of(ChampionTab.HardModeWeek);
            Assert.Equal(new[] { "100 gold", "75 gold", "50 to 10 gold" }, Enumerable.Range(0, 3).Select(def.RewardText).ToArray());
        }
    }
}
