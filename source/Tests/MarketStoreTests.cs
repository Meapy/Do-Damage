using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Shared.database;
using Shared.database.character.inventory;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // A Redis of its own for the Marketplace tests, on a free port, with no data on disk: the
    // bundled Windows build (source/Redis), or `redis-server` on the PATH (the CI installs it).
    public sealed class MarketRedis : IDisposable
    {
        private readonly Process _process;
        public ConnectionMultiplexer Conn { get; }
        public IDatabase Db => Conn.GetDatabase();

        public MarketRedis()
        {
            var port = 0;
            var exe = "redis-server";
            for (var dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
            {
                var bundled = Path.Combine(dir, "source", "Redis", "redis-server.exe");
                if (OperatingSystem.IsWindows() && File.Exists(bundled))
                {
                    exe = bundled;
                    break;
                }
            }
            for (var i = 0; ; i++)
            {
                // none yet, or its port was taken between finding it free and Redis starting on it
                if (_process == null || _process.HasExited)
                {
                    _process?.Dispose();
                    port = FreePort();
                    _process = Start(exe, port);
                }
                try
                {
                    Conn = ConnectionMultiplexer.Connect($"127.0.0.1:{port},allowAdmin=true,connectTimeout=2000");
                    break;
                }
                catch (RedisConnectionException) when (i < 40) { Thread.Sleep(100); }
            }
        }

        private static Process Start(string exe, int port)
        {
            var info = new ProcessStartInfo(exe, $"--port {port} --save \"\" --appendonly no")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath()
            };
            try
            {
                var process = Process.Start(info);
                process.OutputDataReceived += (_, _) => { };
                process.BeginOutputReadLine();
                return process;
            }
            catch (Exception e) { throw new InvalidOperationException($"The Marketplace tests need a Redis server ({exe}): {e.Message}"); }
        }

        private static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            var port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        public void Dispose()
        {
            Conn?.Dispose();
            try { _process.Kill(); } catch (InvalidOperationException) { }
            _process.Dispose();
        }
    }

    public class MarketStoreTests : IClassFixture<MarketRedis>
    {
        private const ushort Sword = 0x0a00, Bow = 0x0a01, Empty = 0xffff;
        private const int Now = 1_800_000_000;

        private readonly IDatabase _db;
        private readonly MarketStore _store;

        public MarketStoreTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
            _store = new MarketStore(_db);
        }

        // An account playing on "this server": its lock, a character with these items, fame.
        private MarketStore.Owner Player(int id, int fame, params ushort[] items)
        {
            _db.StringSet($"lock:{id}", "token" + id);
            _db.HashSet($"account.{id}", "fame", fame);
            var inv = Enumerable.Repeat(Empty, 28).ToArray();
            items.CopyTo(inv, 4);
            var (bytes, datas) = MarketStore.CharacterFields(inv, new ItemData[28]);
            _db.HashSet($"char.{id}.1", new[] { new HashEntry("items", bytes), new HashEntry("datas", datas) });
            return new MarketStore.Owner(id, "token" + id, $"char.{id}.1");
        }

        private ushort[] Items(MarketStore.Owner o)
        {
            var bytes = (byte[])_db.HashGet(o.CharKey, "items");
            var items = new ushort[bytes.Length / 2];
            Buffer.BlockCopy(bytes, 0, items, 0, bytes.Length);
            return items;
        }

        private int Fame(int id) => (int)_db.HashGet($"account.{id}", "fame");

        private static ushort[] Inv(params ushort[] items)
        {
            var inv = Enumerable.Repeat(Empty, 28).ToArray();
            items.CopyTo(inv, 4);
            return inv;
        }

        private DbMarketData List(MarketStore.Owner seller, ushort item, int price, ItemData data = null, int hours = 24)
        {
            var l = MarketStore.NewListing(_store.NextId(), seller.AccountId, "Seller" + seller.AccountId, item, data, price, Now, Now + hours * 3600);
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 10, Now));
            return l;
        }

        // A Shiny item's price isn't the plain one's: neither its sale nor its ending unsold counts
        [Fact]
        public void AShinyItemsPriceIsntRecorded()
        {
            var shiny = new ItemData { ObjectId = "Sword", Shiny = new[] { 1, 80, 50, 50, 0, 0, 500 }, ShinyNo = 3 };
            var seller = Player(1, 0);
            var buyer = Player(2, 5000);
            var l = List(seller, Sword, 900, shiny);
            Assert.Equal(MarketStore.Result.Ok, _store.Buy(buyer, "Buyer", l.Id, Sword, 900, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Empty(_store.Prices());
            var plain = List(seller, Sword, 100);
            Assert.Equal(MarketStore.Result.Ok, _store.Buy(buyer, "Buyer", plain.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(100, Assert.Single(_store.Prices()).Last);
        }

        // What a death gives back with its data on it
        [Fact]
        public void TheBoxTakesAnItemWithItsData()
        {
            _store.PutInBox(1, Sword, new ItemData { ObjectId = "Sword", Imprints = new[] { 1, 0, 21, 0 } }, "death", Now);
            var entry = Assert.Single(_store.Box(1)).Item;
            Assert.Equal((Sword, "death"), (entry.ItemType, entry.Why));
            Assert.Equal(new[] { 1, 0, 21, 0 }, ItemData.CreateData(entry.ItemData).Imprints);
        }

        [Fact]
        public void TheFeedKeepsTheNewestListingsForTheDiscordBot()
        {
            Assert.Equal(0, _store.FeedNewest());
            for (var id = 1; id <= MarketStore.FeedLength + 5; id++)
                _store.RecordListed(new MarketFeedEntry { Id = id, Item = "Sword", Price = id * 10, Seller = "Seller", Hours = 24, Time = Now });

            Assert.Equal(MarketStore.FeedLength + 5, _store.FeedNewest());
            Assert.Equal(MarketStore.FeedLength, _db.ListLength(MarketStore.FeedKey));
            var after = _store.FeedAfter(MarketStore.FeedLength + 2);
            Assert.Equal(new[] { 103, 104, 105 }, after.Select(e => e.Id));
            Assert.Equal(1040, after[1].Price);
            Assert.Equal(6, _store.FeedAfter(0).First().Id);  // the oldest ones are trimmed
            Assert.Empty(_store.FeedAfter(MarketStore.FeedLength + 5));
        }

        [Fact]
        public void ASaleGoesInTheFeedAfterTheListing()
        {
            var listed = _store.NextId();
            _store.RecordListed(new MarketFeedEntry { Id = listed, Item = "Sword", Price = 50, Seller = "S", Hours = 24, Time = Now });
            _store.RecordListed(new MarketFeedEntry { Id = _store.NextId(), Kind = "sold", Item = "Sword", Price = 50, Seller = "S", Buyer = "B", Time = Now });

            var after = _store.FeedAfter(listed);
            Assert.Single(after);
            Assert.Equal("sold", after[0].Kind);
            Assert.Equal("B", after[0].Buyer);
        }

        [Fact]
        public void ListingTakesTheItemOutOfTheCharacterInTheSameStep()
        {
            var seller = Player(1, 0, Sword);
            var l = List(seller, Sword, 100);
            Assert.Equal(Empty, Items(seller)[4]);
            Assert.Single(_store.All());
            Assert.Equal(1, _store.ListingCount(1));
            Assert.Equal("listed", _store.History(1).Single().Kind);
            Assert.True(_store.Version() > 0);
            Assert.Equal(l.Id, _store.All()[0].Id);
        }

        [Fact]
        public void ListingRefusesWithoutTheAccountLockAndWritesNothing()
        {
            var seller = Player(1, 0, Sword);
            var stale = new MarketStore.Owner(1, "someone else's token", seller.CharKey);
            var l = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 100, Now, Now + 3600);
            Assert.Equal(MarketStore.Result.NotOwner, _store.ListFromInventory(stale, Inv(), new ItemData[28], l, 10, Now));
            Assert.Equal(Sword, Items(seller)[4]);
            Assert.Empty(_store.All());
        }

        [Fact]
        public void TheListingLimitHolds()
        {
            var seller = Player(1, 0);
            for (var i = 0; i < 3; i++)
                List(seller, Sword, 10);
            var l = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 10, Now, Now + 3600);
            Assert.Equal(MarketStore.Result.TooMany, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 3, Now));
            Assert.Equal(3, _store.All().Count);
        }

        [Fact]
        public void BuyingASlotTakesTheFameAndCountsItOnceOnly()
        {
            Player(1, 1200);
            var r = _store.BuySlot(1, 0, 2, 500);
            Assert.Equal((MarketStore.Result.Ok, 700, 1), r);
            Assert.Equal(700, Fame(1));
            // priced for the slots before that one: refused, and the count it has comes back
            Assert.Equal((MarketStore.Result.SlotsChanged, 0, 1), _store.BuySlot(1, 0, 2, 500));
            // too little fame: nothing changes
            Assert.Equal((MarketStore.Result.NotEnoughFame, 700, 1), _store.BuySlot(1, 1, 2, 1000));
            Assert.Equal(700, Fame(1));
            Assert.Equal(1, (int)_db.HashGet("account.1", "marketSlots"));
            Assert.Equal(500L, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 1)["fame.spent.marketplace"]);
            // all bought
            _db.HashSet("account.1", "fame", 5000);
            Assert.Equal(MarketStore.Result.Ok, _store.BuySlot(1, 1, 2, 1000).Result);
            Assert.Equal((MarketStore.Result.NoMoreSlots, 0, 2), _store.BuySlot(1, 2, 2, 1500));
            Assert.Equal(4000, Fame(1));
            Assert.Equal(1500L, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 1)["fame.spent.marketplace"]);
        }

        [Fact]
        public void BuyingMovesFameLessTheTaxAndDeliversIntoTheInventory()
        {
            var seller = Player(1, 50);
            var buyer = Player(2, 1000);
            var l = List(seller, Sword, 200);
            var r = _store.Buy(buyer, "Buyer", l.Id, Sword, 200, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.True(r.InInventory);
            Assert.Equal(800, r.FameLeft);
            Assert.Equal(800, Fame(2));
            Assert.Equal(50 + 190, Fame(1));        // 5% of 200 kept as tax
            Assert.Equal(190, r.Net);
            Assert.Equal((10L, 0L), _store.TaxRemoved());
            Assert.Equal(Sword, Items(buyer)[4]);
            Assert.Empty(_store.All());
            Assert.Equal(0, _store.ListingCount(1));
            Assert.Empty(_store.Box(2));
            // the seller, away, is told when they come back; once
            var news = _store.TakeNews(1);
            Assert.Equal("sold", news.Single().Kind);
            Assert.Equal("Buyer", news.Single().Other);
            Assert.Empty(_store.TakeNews(1));
            Assert.Equal("bought", _store.History(2).Single().Kind);
            var economy = AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date);
            Assert.Equal(200L, economy["fame.spent.marketplace"]);
            Assert.Equal(190L, economy["fame.earned.marketplace"]);
            Assert.Equal(200L, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 2)["fame.spent.marketplace"]);
            Assert.Equal(190L, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 1)["fame.earned.marketplace"]);
            Assert.Empty(AdminAnalytics.ReadGoldItemSpending(_db, DateTime.UtcNow.Date, DateTime.UtcNow.Date));
        }

        [Fact]
        public void AnAdminsSalesAndSlotsAreNotInTheAnalytics()
        {
            var seller = Player(1, 50);
            var buyer = Player(2, 1000);
            _db.HashSet("account.2", "admin", new byte[] { 1 });
            var l = List(seller, Sword, 200);
            Assert.Equal(MarketStore.Result.Ok, _store.Buy(buyer, "Buyer", l.Id, Sword, 200, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(800, Fame(2));
            // the admin buyer's spend isn't logged; the seller's earnings are
            var economy = AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date);
            Assert.False(economy.ContainsKey("fame.spent.marketplace"));
            Assert.Equal(190L, economy["fame.earned.marketplace"]);
            Assert.Empty(AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 2));

            // an admin by rank selling: nothing logged for them, and slots bought aren't either
            _db.HashSet("account.2", "admin", new byte[] { 0 });
            _db.HashSet("account.1", "rank", 6);
            _db.HashSet("account.1", "fame", 5000);
            var l2 = List(seller, Sword, 100);
            Assert.Equal(MarketStore.Result.Ok, _store.Buy(buyer, "Buyer", l2.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(MarketStore.Result.Ok, _store.BuySlot(1, 0, 2, 500).Result);
            economy = AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date);
            Assert.Equal(100L, economy["fame.spent.marketplace"]);
            Assert.Equal(190L, economy["fame.earned.marketplace"]);
            Assert.Equal(190L, AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date, 1)["fame.earned.marketplace"]);
        }

        [Fact]
        public void AListingInGoldMovesGoldLessItsOwnTaxAndLeavesFameAlone()
        {
            var seller = Player(1, 50);
            var buyer = Player(2, 1000);
            _db.HashSet("account.1", "credits", 5);
            _db.HashSet("account.2", "credits", 150);
            var l = MarketStore.NewListing(_store.NextId(), 1, "Seller1", Sword, null, 200, Now, Now + 3600, CurrencyType.Gold);
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 10, Now));
            Assert.Equal(CurrencyType.Gold, _store.All().Single().Currency);

            // 150 gold isn't enough, whatever the fame
            Assert.Equal(MarketStore.Result.NotEnoughFame, _store.Buy(buyer, "Buyer", l.Id, Sword, 200, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            _db.HashSet("account.2", "credits", 250);
            var r = _store.Buy(buyer, "Buyer", l.Id, Sword, 200, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.Equal(50, r.FameLeft);                                   // the gold left
            Assert.Equal(50, (int)_db.HashGet("account.2", "credits"));
            Assert.Equal(5 + 180, (int)_db.HashGet("account.1", "credits")); // 10% of 200 kept as tax
            Assert.Equal(180, (int)_db.HashGet("account.1", "totalCredits"));
            Assert.Equal(180, r.Net);
            Assert.Equal((0L, 20L), _store.TaxRemoved());
            Assert.Equal((50, 1000), (Fame(1), Fame(2)));
            var news = _store.TakeNews(1).Single();
            Assert.Equal((CurrencyType.Gold, 180), (news.Currency, news.Net));
            Assert.Equal(CurrencyType.Gold, _store.History(2).Single().Currency);
            var economy = AdminAnalytics.ReadEconomy(_db, DateTime.UtcNow.Date);
            Assert.Equal(200L, economy["gold.spent.marketplace"]);
            Assert.Equal(180L, economy["gold.earned.marketplace"]);
            Assert.Equal(("item", (ushort)Sword, 1L, 200L),
                AdminAnalytics.ReadGoldItemSpending(_db, DateTime.UtcNow.Date, DateTime.UtcNow.Date).Single());
            Assert.Equal(("item", (ushort)Sword, 1L, 200L),
                AdminAnalytics.ReadGoldItemSpending(_db, DateTime.UtcNow.Date, DateTime.UtcNow.Date, 2).Single());
        }

        [Fact]
        public void HistoryFromBeforeGoldListingsReadsAsFame()
        {
            _db.ListLeftPush(MarketStore.HistoryKey(3), "{\"kind\":\"sold\",\"itemType\":1,\"price\":10,\"net\":9,\"other\":\"B\",\"time\":1}");
            Assert.Equal(CurrencyType.Fame, _store.History(3).Single().Currency);
        }

        [Fact]
        public void BuyingWithAFullInventoryPutsTheItemInTheBoxWithItsData()
        {
            var seller = Player(1, 0);
            var buyer = Player(2, 1000);
            var data = new ItemData { ObjectId = "Sword", Imprints = new[] { 3, 0, 1 } };
            var l = List(seller, Sword, 100, data);
            var r = _store.Buy(buyer, "Buyer", l.Id, Sword, 100, 5, 10, null, null, Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.False(r.InInventory);
            var box = _store.Box(2).Single();
            Assert.Equal(Sword, box.Item.ItemType);
            Assert.Equal("bought", box.Item.Why);
            Assert.Equal(new[] { 3, 0, 1 }, ItemData.CreateData(box.Item.ItemData).Imprints);
            // collecting takes it out once
            Assert.Equal(MarketStore.Result.Ok, _store.Collect(buyer, box.Raw, Inv(Sword), new ItemData[28]));
            Assert.Equal(MarketStore.Result.Gone, _store.Collect(buyer, box.Raw, Inv(Sword, Sword), new ItemData[28]));
            Assert.Equal(Sword, Items(buyer)[4]);
            Assert.Equal(Empty, Items(buyer)[5]);
        }

        [Fact]
        public void ABuyerWhoseLockMovedStillGetsTheItemInTheBox()
        {
            var seller = Player(1, 0);
            var buyer = Player(2, 1000);
            var l = List(seller, Sword, 100);
            var moved = new MarketStore.Owner(2, "old token", buyer.CharKey);
            var r = _store.Buy(moved, "Buyer", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.False(r.InInventory);
            Assert.Equal(Empty, Items(buyer)[4]);
            Assert.Single(_store.Box(2));
        }

        [Fact]
        public void BuyingRefusesWhatItShouldAndChangesNothing()
        {
            var seller = Player(1, 0);
            var poor = Player(2, 99);
            var l = List(seller, Sword, 100);
            Assert.Equal(MarketStore.Result.NotEnoughFame, _store.Buy(poor, "P", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(MarketStore.Result.OwnListing, _store.Buy(seller, "S", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            var rich = Player(3, 1000);
            var changed = _store.Buy(rich, "R", l.Id, Sword, 50, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal(MarketStore.Result.PriceChanged, changed.Result);
            Assert.Equal(100, changed.Price);
            Assert.Equal(MarketStore.Result.ItemChanged, _store.Buy(rich, "R", l.Id, Bow, 100, 5, 10, Inv(Bow), new ItemData[28], Now).Result);
            Assert.Equal(MarketStore.Result.Expired, _store.Buy(rich, "R", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now + 25 * 3600).Result);
            Assert.Equal(MarketStore.Result.Gone, _store.Buy(rich, "R", 999999, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(99, Fame(2));
            Assert.Equal(1000, Fame(3));
            Assert.Equal(0, Fame(1));
            Assert.Equal((0L, 0L), _store.TaxRemoved());
            Assert.Single(_store.All());
            Assert.Equal(Empty, Items(rich)[4]);
        }

        // Many buyers (as on several world servers) race for one listing: exactly one gets it and
        // pays; nobody else loses fame or gets an item.
        [Fact]
        public void RacingBuyersExactlyOneWins()
        {
            var seller = Player(1, 0);
            var l = List(seller, Sword, 100);
            var buyers = Enumerable.Range(10, 40).Select(id => Player(id, 500)).ToList();
            var start = new ManualResetEventSlim();
            var results = new MarketStore.BuyResult[buyers.Count];
            var threads = buyers.Select((b, i) => new Thread(() =>
            {
                start.Wait();
                results[i] = new MarketStore(_db).Buy(b, "B" + b.AccountId, l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now);
            })).ToList();
            threads.ForEach(t => t.Start());
            start.Set();
            threads.ForEach(t => t.Join());

            Assert.Equal(1, results.Count(r => r.Result == MarketStore.Result.Ok));
            Assert.All(results.Where(r => r.Result != MarketStore.Result.Ok), r => Assert.Equal(MarketStore.Result.Gone, r.Result));
            var winner = buyers[Array.FindIndex(results, r => r.Result == MarketStore.Result.Ok)];
            Assert.Equal(400, Fame(winner.AccountId));
            Assert.Equal(95, Fame(1));
            var withSword = buyers.Count(b => Items(b)[4] == Sword) + buyers.Sum(b => _store.Box(b.AccountId).Count);
            Assert.Equal(1, withSword);
            Assert.Equal((buyers.Count - 1) * 500, buyers.Where(b => b.AccountId != winner.AccountId).Sum(b => Fame(b.AccountId)));
        }

        // A buyer, the seller taking it back and two expiry sweeps race: the item goes exactly one
        // way, and fame moves only if a buyer won.
        [Fact]
        public void BuyCancelAndExpiryRacingHandTheItemOutOnce()
        {
            for (var round = 0; round < 25; round++)
            {
                _db.Multiplexer.GetServer(_db.Multiplexer.GetEndPoints()[0]).FlushDatabase();
                var seller = Player(1, 0);
                var buyer = Player(2, 500);
                var l = List(seller, Sword, 100, hours: 1);
                var end = Now + 3600;
                var start = new ManualResetEventSlim();
                var outcomes = new List<string>();
                var tasks = new List<Thread>
                {
                    new Thread(() => { start.Wait(); if (_store.Buy(buyer, "B", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], end - 1).Result == MarketStore.Result.Ok) lock (outcomes) outcomes.Add("bought"); }),
                    new Thread(() => { start.Wait(); if (_store.Cancel(seller, l.Id, Inv(Sword), new ItemData[28], end).Result == MarketStore.Result.Ok) lock (outcomes) outcomes.Add("cancelled"); }),
                    new Thread(() => { start.Wait(); if (_store.Expire(l.Id, end).Result == MarketStore.Result.Ok) lock (outcomes) outcomes.Add("expired"); }),
                    new Thread(() => { start.Wait(); if (_store.Expire(l.Id, end).Result == MarketStore.Result.Ok) lock (outcomes) outcomes.Add("expired"); }),
                };
                tasks.ForEach(t => t.Start());
                start.Set();
                tasks.ForEach(t => t.Join());

                Assert.Single(outcomes);
                var swords = (Items(seller)[4] == Sword ? 1 : 0) + (Items(buyer)[4] == Sword ? 1 : 0) + _store.Box(1).Count + _store.Box(2).Count;
                Assert.Equal(1, swords);
                Assert.Equal(outcomes[0] == "bought" ? 400 : 500, Fame(2));
                Assert.Equal(outcomes[0] == "bought" ? 95 : 0, Fame(1));
                Assert.Empty(_store.All());
                Assert.Equal(0, _store.ListingCount(1));
            }
        }

        // A Hard Mode character's listing is taxed at its own rate however it sells, in either
        // currency, and what doesn't sell says in the box whose it is; a buyer's item is anyone's.
        [Fact]
        public void AHardModeListingKeepsItsOwnTaxAndWhatItDoesntSellStaysItsOwn()
        {
            var seller = Player(1, 0);
            var buyer = Player(2, 1000);
            _db.HashSet("account.2", "credits", 1000);
            DbMarketData Hard(CurrencyType currency, bool auction = false)
            {
                var l = MarketStore.NewListing(_store.NextId(), 1, "Seller1", Sword, null, 201, Now, Now + 3600, currency);
                l.HardChar = 7;
                l.Tax = 50;
                l.Auction = auction;
                Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 10, Now));
                return l;
            }

            // bought, for fame and for gold
            Assert.Equal(101, _store.Buy(buyer, "Buyer", Hard(CurrencyType.Fame).Id, Sword, 201, 5, 10, null, null, Now).Net);
            Assert.Equal(101, _store.Buy(buyer, "Buyer", Hard(CurrencyType.Gold).Id, Sword, 201, 5, 10, null, null, Now).Net);
            Assert.Equal((100L, 100L), _store.TaxRemoved());
            Assert.All(_store.TakeNews(1), n => Assert.Equal(50, n.Tax));
            Assert.All(_store.Box(2), b => Assert.Equal(0, b.Item.HardChar));

            // an offer taken, and an auction won
            var l = Hard(CurrencyType.Fame);
            Assert.Equal(MarketStore.Result.Ok, _store.Offer(2, "Buyer", l.Id, 100, 10, 5, 300, Now).Result);
            Assert.Equal(50, _store.Accept(1, _store.Offers().Single().Id, 100, 5, 10, Now).Net);
            var auction = Hard(CurrencyType.Fame, auction: true);
            Assert.Equal(MarketStore.Result.Ok, _store.Offer(2, "Buyer", auction.Id, 300, 10, 5, 300, Now).Result);
            Assert.Equal(2, _store.Expire(auction.Id, Now + 3600).WinnerId);
            Assert.Equal(101 + 50 + 150, Fame(1));

            // unsold and taken back
            Assert.Equal(MarketStore.Result.Ok, _store.Expire(Hard(CurrencyType.Fame).Id, Now + 3600).Result);
            Assert.Equal(MarketStore.Result.Ok, _store.Cancel(seller, Hard(CurrencyType.Fame).Id, null, null, Now).Result);
            Assert.Equal(new[] { 7, 7 }, _store.Box(1).Select(b => b.Item.HardChar));

            // anyone else's listing is as it was
            var plain = List(seller, Sword, 200);
            Assert.Equal(190, _store.Buy(buyer, "Buyer", plain.Id, Sword, 200, 5, 10, null, null, Now).Net);
        }

        [Fact]
        public void TakingBackOnlyYourOwnAndExpiryWaitsForTheEnd()
        {
            var seller = Player(1, 0);
            var other = Player(2, 0);
            var l = List(seller, Sword, 100);
            Assert.Equal(MarketStore.Result.NotYours, _store.Cancel(other, l.Id, Inv(Sword), new ItemData[28], Now).Result);
            Assert.Equal(MarketStore.Result.Expired, _store.Expire(l.Id, Now + 10).Result);
            Assert.Equal(MarketStore.Result.Ok, _store.Expire(l.Id, Now + 24 * 3600).Result);
            Assert.Equal("expired", _store.Box(1).Single().Item.Why);
            Assert.Equal("expired", _store.TakeNews(1).Single().Kind);
            // a taken-back item with no room waits in the box too
            var l2 = List(seller, Bow, 5);
            var (r, inInventory, _) = _store.Cancel(seller, l2.Id, null, null, Now);
            Assert.Equal(MarketStore.Result.Ok, r);
            Assert.False(inInventory);
            Assert.Equal(2, _store.Box(1).Count);
        }

        [Fact]
        public void ListingFromTheVaultChecksTheChestIsAsRead()
        {
            var vault = "vault.1";
            var chest = new ushort[] { Sword, Bow, Empty, Empty, Empty, Empty, Empty, Empty };
            var bytes = new byte[16];
            Buffer.BlockCopy(chest, 0, bytes, 0, 16);
            _db.HashSet(vault, "vault.0", bytes);
            var after = (ushort[])chest.Clone();
            after[0] = Empty;
            var afterBytes = new byte[16];
            Buffer.BlockCopy(after, 0, afterBytes, 0, 16);

            var stale = (byte[])bytes.Clone();
            stale[2] = 0x42;
            var l = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 10, Now, Now + 3600);
            Assert.Equal(MarketStore.Result.VaultChanged, _store.ListFromVault(1, "vault.0", "vaultData.0", stale, null, afterBytes, null, l, 10, Now));
            Assert.Empty(_store.All());
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromVault(1, "vault.0", "vaultData.0", bytes, null, afterBytes, null, l, 10, Now));
            Assert.Equal(afterBytes, (byte[])_db.HashGet(vault, "vault.0"));
            // the same read can't list the same sword twice
            var l2 = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 10, Now, Now + 3600);
            Assert.Equal(MarketStore.Result.VaultChanged, _store.ListFromVault(1, "vault.0", "vaultData.0", bytes, null, afterBytes, null, l2, 10, Now));
            Assert.Single(_store.All());
        }

        [Fact]
        public void OldListingsJoinTheLimitAndGoneOnesLeaveIt()
        {
            // a listing from before 2.3.3: in the hash, in no seller set
            var old = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 10, Now, Now + 3600);
            _db.HashSet(MarketStore.MarketKey, old.Id, Newtonsoft.Json.JsonConvert.SerializeObject(old));
            _store.IndexSellers(_store.All());
            Assert.Equal(1, _store.ListingCount(1));
            // a stray id whose listing is gone doesn't count against the limit
            _db.SetAdd(MarketStore.SellerKey(1), 424242);
            var seller = Player(1, 0);
            var l = MarketStore.NewListing(_store.NextId(), 1, "S", Sword, null, 10, Now, Now + 3600);
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 2, Now));
            Assert.Equal(2, _store.ListingCount(1));
        }
    }
}
