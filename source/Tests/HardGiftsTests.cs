using System;
using System.Linq;
using System.Threading.Tasks;
using Shared.database.account;
using Shared.database.character;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // A Hard Mode character's own rewards (HardGifts): kept on it, taken once, and freed with it.
    public class HardGiftsTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private readonly DbAccount _account;
        private readonly DbChar _char;

        public HardGiftsTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
            _account = new DbAccount(_db, 17) { Name = "Player" };
            _account.FlushAsync().Wait();
            _char = new DbChar(_account, 4) { HardMode = true };
            _char.FlushAsync().Wait();
            _db.SetAdd("alive.17", BitConverter.GetBytes(4));
        }

        private ushort[] Stored => new DbChar(_account, 4).HardGifts;

        [Fact]
        public void RewardsAddUpAndLeaveOneByOne()
        {
            Assert.Empty(Stored);
            Assert.True(HardGifts.Add(_db, _char, new ushort[] { 10, 11, 10 }));
            Assert.True(HardGifts.Add(_db, _char, new ushort[] { 12 }));
            Assert.Equal(new ushort[] { 10, 11, 10, 12 }, Stored);
            Assert.Equal(Stored, _char.HardGifts);
            // a save of the character meanwhile doesn't put anything back
            var playing = new DbChar(_account, 4);

            var t = _db.CreateTransaction();
            Assert.True(HardGifts.Remove(_db, t, _char, 10));
            Assert.True(t.Execute());
            Assert.Equal(new ushort[] { 11, 10, 12 }, Stored);
            t = _db.CreateTransaction();
            Assert.False(HardGifts.Remove(_db, t, _char, 99));

            playing.Fame = 5;
            playing.FlushAsync().Wait();
            Assert.Equal(new ushort[] { 11, 10, 12 }, Stored);
        }

        [Fact]
        public void OneItemIsNeverTakenTwice()
        {
            HardGifts.Add(_db, _char, new ushort[] { 10 });
            var a = _db.CreateTransaction();
            var b = _db.CreateTransaction();
            Assert.True(HardGifts.Remove(_db, a, _char, 10));
            Assert.True(HardGifts.Remove(_db, b, _char, 10));
            Assert.True(a.Execute());
            Assert.False(b.Execute());
            Assert.Empty(Stored);
        }

        [Fact]
        public async Task ManyAtOnceLoseNothing()
        {
            var added = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Factory.StartNew(
                () => HardGifts.Add(_db, new DbChar(_account, 4), new[] { (ushort)(100 + i) }), TaskCreationOptions.LongRunning)));
            Assert.Equal(added.Count(ok => ok), Stored.Length);
            Assert.All(added, Assert.True);
        }

        [Fact]
        public void TheDeadLeaveThemToTheAccount()
        {
            _account.Gifts = new ushort[] { 1 };
            _account.FlushAsync().Wait();
            HardGifts.Add(_db, _char, new ushort[] { 10, 11 });
            _db.SetRemove("alive.17", BitConverter.GetBytes(4));
            Assert.Equal(2, HardGifts.Free(_db, _account, 4));
            Assert.Equal(new ushort[] { 1, 10, 11 }, new DbAccount(_db, 17).Gifts);
            Assert.Equal(new ushort[] { 1, 10, 11 }, _account.Gifts);
            Assert.Empty(Stored);
            // once only, and nothing more is given to it
            Assert.Equal(0, HardGifts.Free(_db, _account, 4));
            Assert.False(HardGifts.Add(_db, _char, new ushort[] { 12 }));
            Assert.Equal(3, new DbAccount(_db, 17).Gifts.Length);
        }
    }
}
