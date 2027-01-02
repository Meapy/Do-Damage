using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shared.database;
using Shared.database.character;
using Shared.database.account;
using Shared.database.character.inventory;
using Shared.database.leaderboard;
using Shared.database.market;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    public class CharacterRevivalTests : IClassFixture<MarketRedis>
    {
        private readonly IDatabase _db;
        private readonly Action _redisFlush;

        public CharacterRevivalTests(MarketRedis redis)
        {
            _redisFlush = () => redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _redisFlush();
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

        private static readonly string[] Boards = { "week", "month", "all", DbLegend.Hard };

        private void Die(int accId, int charId)
        {
            _db.ListLeftPush("dead." + accId, BitConverter.GetBytes(charId));
            DbLegend.Insert(_db, accId, charId, 5000, hard: true);
            DbRecentDeaths.Insert(_db, new DbRecentDeath { AccountId = accId, CharId = charId, Name = "Player" });
            // the inserts don't wait for Redis
            Assert.True(SpinWait.SpinUntil(() => Boards.All(b => DbLegend.Get(_db, b).Any(e => e.AccId == accId && e.ChrId == charId)) &&
                DbRecentDeaths.Get(_db, DbRecentDeaths.Max).Any(d => d.AccountId == accId && d.CharId == charId), 5000));
        }

        private void AssertListed(params (int, int)[] expected)
        {
            foreach (var board in Boards)
                Assert.Equal(expected, DbLegend.Get(_db, board).Select(e => (e.AccId, e.ChrId)).OrderBy(e => e).ToArray());
            foreach (var span in new[] { "week", "month" })
                Assert.Equal(expected.Length, _db.SortedSetLength($"legends:{span}:byTimeOfDeath"));
            Assert.Equal(expected, DbRecentDeaths.Get(_db, DbRecentDeaths.Max).Select(d => (d.AccountId, d.CharId)).OrderBy(e => e).ToArray());
        }

        [Fact]
        public async Task RevivalTakesTheCharacterOffTheLegendsAndRecentDeaths()
        {
            var account = new DbAccount(_db, 17) { Name = "Player" };
            await account.FlushAsync();
            var character = new DbChar(account, 4) { Dead = true, Stats = new[] { 850, 420 } };
            await character.FlushAsync();
            Die(17, 4);
            Die(17, 5);
            Die(18, 4);
            AssertListed((17, 4), (17, 5), (18, 4));

            // refused: everything stays
            _db.StringSet("lock:17", "different-lock");
            Assert.False(CharacterRevival.TryRevive(_db, account, new DbChar(account, 4), "admin-revival"));
            AssertListed((17, 4), (17, 5), (18, 4));

            _db.StringSet("lock:17", "admin-revival");
            Assert.True(CharacterRevival.TryRevive(_db, account, new DbChar(account, 4), "admin-revival"));
            AssertListed((17, 5), (18, 4));
            Assert.Equal(BitConverter.GetBytes(5), (byte[])Assert.Single(_db.ListRange("dead.17")));

            // it dies again: listed again
            _db.SetRemove("alive.17", BitConverter.GetBytes(4));
            Die(17, 4);
            AssertListed((17, 4), (17, 5), (18, 4));
        }

        [Fact]
        public void CharactersRevivedBeforeAreTakenOffTheLegends()
        {
            Die(17, 4);
            Die(17, 5);
            _db.SetAdd("alive.17", BitConverter.GetBytes(4));

            Assert.Equal(1, CharacterRevival.ForgetRevived(_db));
            AssertListed((17, 5));
            Assert.Equal(0, CharacterRevival.ForgetRevived(_db));
        }

        [Fact]
        public async Task EveryRevivalAfterTheFirstTakesTheDeathsFameBack()
        {
            await new DbAccount(_db, 17) { Name = "Player", Fame = 1000, TotalFame = 4000 }.FlushAsync();
            _db.StringSet("lock:17", "admin-revival");
            await new DbChar(new DbAccount(_db, 17), 4) { Stats = new[] { 850, 420 } }.FlushAsync();

            // dies for this much fame, may spend some, and is revived
            async Task<int> DieAndRevive(int fame, int spent = 0)
            {
                _db.SetRemove("alive.17", BitConverter.GetBytes(4));
                _db.ListLeftPush("dead.17", BitConverter.GetBytes(4));
                await new DbChar(new DbAccount(_db, 17), 4) { Dead = true, FinalFame = fame }.FlushAsync();
                _db.HashIncrement("account.17", "fame", fame - spent);
                _db.HashIncrement("account.17", "totalFame", fame);

                var account = new DbAccount(_db, 17);
                // refused: nothing is taken or counted
                Assert.False(CharacterRevival.TryRevive(_db, account, new DbChar(account, 4), "different-lock", out var refused));
                Assert.Equal(0, refused.Fame);
                Assert.Equal(account.Fame, new DbAccount(_db, 17).Fame);
                Assert.True(CharacterRevival.TryRevive(_db, account, new DbChar(account, 4), "admin-revival", out var taken));
                return taken.Fame;
            }

            void AssertFame(int fame, int total, int revivals)
            {
                var account = new DbAccount(_db, 17);
                Assert.Equal((fame, total, revivals), (account.Fame, account.TotalFame, new DbChar(account, 4).Revivals));
            }

            // the first keeps it
            Assert.Equal(0, await DieAndRevive(5000));
            AssertFame(6000, 9000, 1);

            Assert.Equal(5200, await DieAndRevive(5200));
            AssertFame(6000, 9000, 2);

            Assert.Equal(5300, await DieAndRevive(5300));
            AssertFame(6000, 9000, 3);

            // spent already: what's left goes, and never below 0
            Assert.Equal(1400, await DieAndRevive(5400, spent: 10000));
            AssertFame(0, 9000, 4);

            Assert.Equal(5200 + 5300 + 1400, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow, 17)["fame.spent." + CharacterRevival.FameSource]);
        }

        private const ushort Sword = 0xa00, Robe = 0xa01, Ring = 0xa02, Gift = 0xa03, None = 0xffff;

        // A dead character with two Swords, the first imprinted, a Robe and a Ring. Its death gave back the
        // imprinted Sword (in the Marketplace box), the other one and the Ring (in the Gift Chest, among other things).
        private async Task<int> DieWithItems(int revivals)
        {
            var account = new DbAccount(_db, 17) { Name = "Player", Gifts = new[] { Gift, Sword, Ring, Gift } };
            await account.FlushAsync();
            _db.StringSet("lock:17", "admin-revival");
            var own = new ItemData { ObjectId = "Sword", Imprints = new[] { 1, 0, 21, 0 } };
            await new DbChar(account, 4)
            {
                Dead = true, Revivals = revivals, Stats = new[] { 850, 420 },
                Items = new[] { Sword, Robe, None, Sword, Ring },
                Datas = new[] { own, null, null, new ItemData { ObjectId = "Sword" }, null }
            }.FlushAsync();
            var store = new MarketStore(_db);
            store.PutInBox(17, Sword, own, "death", 1); // an earlier death's, which stays
            var boxId = store.PutInBox(17, Sword, own, "death", 2);
            await new DbDeath(account, 4) { Kept = $"{Sword},{Sword},{Ring}", KeptBoxed = $"{Sword}:{boxId}" }.FlushAsync();
            return boxId;
        }

        private RevivalTaken Revive(string token = "admin-revival")
        {
            var account = new DbAccount(_db, 17);
            Assert.Equal(token == "admin-revival", CharacterRevival.TryRevive(_db, account, new DbChar(account, 4), token, out var taken));
            return taken;
        }

        private void AssertItems(ushort[] gifts, int boxed, params ushort[] character)
        {
            var account = new DbAccount(_db, 17);
            Assert.Equal(gifts, account.Gifts);
            Assert.Equal(boxed, new MarketStore(_db).BoxCount(17));
            Assert.Equal(character, new DbChar(account, 4).Items);
        }

        [Fact]
        public async Task TheFirstRevivalLeavesTheItemsTheDeathGaveBack()
        {
            await DieWithItems(revivals: 0);
            Assert.Empty(Revive().Items);
            AssertItems(new[] { Gift, Sword, Ring, Gift }, 2, Sword, Robe, None, Sword, Ring);
        }

        [Fact]
        public async Task ALaterRevivalTakesTheItemsBackFromWhereTheyWerePut()
        {
            var boxId = await DieWithItems(revivals: 1);
            Assert.Empty(Revive("different-lock").Items);
            AssertItems(new[] { Gift, Sword, Ring, Gift }, 2, Sword, Robe, None, Sword, Ring);

            Assert.Equal(new[] { Sword, Sword, Ring }, Revive().Items);
            AssertItems(new[] { Gift, Gift }, 1, Sword, Robe, None, Sword, Ring);
            Assert.DoesNotContain(new MarketStore(_db).Box(17), e => e.Item.BoxId == boxId);
        }

        [Fact]
        public async Task ItemsAlreadyTakenOutComeOffTheCharacterInstead()
        {
            await DieWithItems(revivals: 1);
            _db.KeyDelete(MarketStore.BoxKey(17));
            _db.HashDelete("account.17", "gifts");

            // the imprinted Sword for the imprinted one, the plain for the plain; the Robe never came back
            Assert.Equal(new[] { Sword, Sword, Ring }, Revive().Items);
            AssertItems(Array.Empty<ushort>(), 0, None, Robe, None, None, None);
            Assert.All(new DbChar(new DbAccount(_db, 17), 4).Datas, Assert.Null);

            // and only the one whose copy is gone
            _redisFlush();
            await DieWithItems(revivals: 1);
            _db.HashSet("account.17", "gifts", new byte[] { 0x02, 0x0a });
            Revive();
            AssertItems(Array.Empty<ushort>(), 1, Sword, Robe, None, None, Ring);
            Assert.False(_db.HashExists("account.17", "gifts"));
        }

        [Theory]
        // the first revival leaves it; a later one takes it, one of the two there
        [InlineData(0, Gift, new[] { Gift, Sword, Ring, Gift }, false)]
        [InlineData(1, Gift, new[] { Gift }, true)]
        // gone from the chest: nothing else goes for it, not even the character's own of its kind
        [InlineData(1, Robe, new[] { Gift, Gift }, false)]
        // the one Ring there is the one given back
        [InlineData(1, Ring, new[] { Gift, Gift }, false)]
        public async Task ALaterRevivalTakesTheSpinsPrizeOnlyFromTheGiftChest(int revivals, ushort prize, ushort[] gifts, bool takenBack)
        {
            await DieWithItems(revivals);
            await new DbDeath(new DbAccount(_db, 17), 4) { SpinPrize = prize }.FlushAsync();

            var items = revivals == 0 ? Array.Empty<ushort>() : new[] { Sword, Sword, Ring };
            Assert.Equal(takenBack ? items.Append(prize) : items, Revive().Items);
            AssertItems(gifts, revivals == 0 ? 2 : 1, Sword, Robe, None, Sword, Ring);
        }

        [Fact]
        public async Task APrizeIsTakenWhenTheDeathGaveNothingElse()
        {
            await DieWithItems(revivals: 1);
            var death = new DbDeath(new DbAccount(_db, 17), 4);
            death.ClearRewards();
            death.SpinPrize = Gift;
            await death.FlushAsync();
            Assert.Equal(new[] { Gift }, Revive().Items);
            AssertItems(new[] { Sword, Ring, Gift }, 2, Sword, Robe, None, Sword, Ring);
        }

        [Fact]
        public async Task ADeathWithoutRewardsForgetsTheOnesBefore()
        {
            await DieWithItems(revivals: 1);
            var death = new DbDeath(new DbAccount(_db, 17), 4);
            death.ClearRewards();
            await death.FlushAsync();
            Assert.Empty(Revive().Items);
            AssertItems(new[] { Gift, Sword, Ring, Gift }, 2, Sword, Robe, None, Sword, Ring);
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
