using System;
using System.Threading.Tasks;
using Shared.database.character;
using Shared.database.account;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class CharacterRevivalTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;

        public CharacterRevivalTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public async Task RevivalRestoresHealthAndMovesCharacterIntoLivingRosterAtomically()
        {
            var account = new DbAccount(_db, 17) { Name = "Player" };
            await account.FlushAsync();
            var character = new DbChar(account, 4)
            {
                Dead = true,
                Health = 0,
                MP = 0,
                Stats = new[] { 850, 420, 10, 10, 10, 10, 10, 10 }
            };
            await character.FlushAsync();
            var charId = BitConverter.GetBytes(character.CharId);
            _db.ListLeftPush("dead.17", charId);
            _db.StringSet("lock:17", "admin-revival");

            Assert.True(CharacterRevival.TryRevive(_db, account, character, "admin-revival"));

            var revived = new DbChar(account, character.CharId);
            Assert.False(revived.Dead);
            Assert.Equal(850, revived.Health);
            Assert.Equal(420, revived.MP);
            Assert.True(_db.SetContains("alive.17", charId));
            Assert.Empty(_db.ListRange("dead.17", 0, -1));
        }

        [Fact]
        public async Task RevivalDoesNotChangeCharacterWhenAccountLockDoesNotMatch()
        {
            var account = new DbAccount(_db, 17) { Name = "Player" };
            await account.FlushAsync();
            var character = new DbChar(account, 4) { Dead = true, Health = 0 };
            await character.FlushAsync();
            _db.ListLeftPush("dead.17", BitConverter.GetBytes(character.CharId));
            _db.StringSet("lock:17", "different-lock");

            Assert.False(CharacterRevival.TryRevive(_db, account, character, "admin-revival"));

            Assert.True(new DbChar(account, character.CharId).Dead);
            Assert.Empty(_db.SetMembers("alive.17"));
            Assert.Single(_db.ListRange("dead.17", 0, -1));
        }
    }
}
