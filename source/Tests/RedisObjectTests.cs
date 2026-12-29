using System.Linq;
using System.Threading.Tasks;
using Shared.database.account;
using Shared.database.character;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // What a character's or an account's save writes (Shared.database.RedisObject): fields that
    // changed and no others, except items and their data, which are always written.
    public class RedisObjectTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public RedisObjectTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        private async Task<DbChar> Saved()
        {
            var chr = new DbChar(new DbAccount(_db, 1), 1) { Level = 20, Health = 500, Stats = new[] { 1, 2, 3 }, Items = new ushort[] { 7, 0xffff } };
            await chr.FlushAsync();
            return new DbChar(chr.Account, 1);
        }

        [Fact]
        public async Task AnUnchangedFieldIsLeftAsRedisHasIt()
        {
            var chr = await Saved();
            _db.HashSet(chr.Key, "level", 15); // changed elsewhere since the character was read

            chr.Level = 20;
            chr.Stats = new[] { 1, 2, 3 };
            chr.Health = 480;
            await chr.FlushAsync();

            Assert.Equal(15, (int)_db.HashGet(chr.Key, "level"));
            Assert.Equal(480, (int)_db.HashGet(chr.Key, "hp"));
        }

        [Fact]
        public async Task AChangeAndTheWayBackAreBothWritten()
        {
            var chr = await Saved();
            foreach (var hp in new[] { 480, 500, 0 })
            {
                chr.Health = hp;
                await chr.FlushAsync();
                Assert.Equal(hp, (int)_db.HashGet(chr.Key, "hp"));
            }
        }

        [Fact]
        public async Task AFieldTheObjectNeverHadIsWritten()
        {
            var chr = await Saved();
            chr.Tex1 = 0;
            await chr.FlushAsync();
            Assert.True(_db.HashExists(chr.Key, "tex1"));
        }

        // An item listed on the Marketplace and taken back before the next save: the script took it
        // out of Redis, and the character, which still has it, must put it back.
        [Fact]
        public async Task ItemsAreWrittenEvenWhenTheyLookUnchanged()
        {
            var chr = await Saved();
            var had = chr.Items;
            _db.HashSet(chr.Key, "items", new byte[] { 0xff, 0xff, 0xff, 0xff });

            chr.Items = had;
            await chr.FlushAsync();

            Assert.True(new DbChar(chr.Account, 1).Items.SequenceEqual(had));
        }
    }
}
