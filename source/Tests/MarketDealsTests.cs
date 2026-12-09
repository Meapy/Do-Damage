using System;
using System.Linq;
using Shared.database;
using Shared.database.character.inventory;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;
using Xunit;

namespace Tests
{
    // The Marketplace's offers, auctions, buy orders and prices (MarketStore.Deals.cs), on a Redis
    // of their own (MarketRedis).
    public class MarketDealsTests : IClassFixture<MarketRedis>
    {
        private const ushort Sword = 0x0a00, Bow = 0x0a01, Empty = 0xffff;
        private const int Now = 1_800_000_000;
        private const int Limit = 10, Step = 5, Snipe = 300;

        private readonly IDatabase _db;
        private readonly MarketStore _store;

        public MarketDealsTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
            _store = new MarketStore(_db);
        }

        private MarketStore.Owner Player(int id, int fame, params ushort[] items)
        {
            _db.StringSet($"lock:{id}", "token" + id);
            _db.HashSet($"account.{id}", "fame", fame);
            var (bytes, datas) = MarketStore.CharacterFields(Inv(items), new ItemData[28]);
            _db.HashSet($"char.{id}.1", new[] { new HashEntry("items", bytes), new HashEntry("datas", datas) });
            return new MarketStore.Owner(id, "token" + id, $"char.{id}.1");
        }

        private static ushort[] Inv(params ushort[] items)
        {
            var inv = Enumerable.Repeat(Empty, 28).ToArray();
            items.CopyTo(inv, 4);
            return inv;
        }

        private ushort[] Items(MarketStore.Owner o)
        {
            var bytes = (byte[])_db.HashGet(o.CharKey, "items");
            var items = new ushort[bytes.Length / 2];
            Buffer.BlockCopy(bytes, 0, items, 0, bytes.Length);
            return items;
        }

        private int Fame(int id) => (int)_db.HashGet($"account.{id}", "fame");

        private DbMarketData List(MarketStore.Owner seller, ushort item, int price, bool auction = false, int buyout = 0, int hours = 24)
        {
            var l = MarketStore.NewListing(_store.NextId(), seller.AccountId, "Seller" + seller.AccountId, item, null, price, Now, Now + hours * 3600);
            l.Auction = auction;
            l.Buyout = buyout;
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 100, Now));
            return l;
        }

        private MarketStore.DealResult Offer(int bidder, DbMarketData l, int amount, int now = Now) =>
            _store.Offer(bidder, "Bidder" + bidder, l.Id, amount, Limit, Step, Snipe, now);

        [Fact]
        public void AnOfferIsHeldAndTheSellerTakingItSellsAtThatPrice()
        {
            var seller = Player(1, 0, Sword);
            Player(2, 1000);
            Player(3, 1000);
            var l = List(seller, Sword, 500);

            var a = Offer(2, l, 300);
            Assert.Equal(MarketStore.Result.Ok, a.Result);
            Assert.Equal(700, a.Left);
            Assert.Equal(700, Fame(2));
            Assert.Equal(1, a.Other);
            Assert.Equal(MarketStore.Result.Ok, Offer(3, l, 350).Result);
            Assert.Equal(650, Fame(3));
            Assert.Equal("offer_in", _store.TakeNews(1).First().Kind);
            Assert.Equal(2, _store.Offers().Count);

            // at the asking price or more: buy it instead
            var high = Offer(3, l, 500);
            Assert.Equal(MarketStore.Result.TooHigh, high.Result);
            Assert.Equal(500, high.Amount);
            // another offer from the same bidder replaces theirs
            Assert.Equal(MarketStore.Result.Ok, Offer(3, l, 400).Result);
            Assert.Equal(600, Fame(3));
            Assert.Equal(2, _store.Offers().Count);

            var taken = _store.Offers().Single(o => o.BidderId == 3);
            Assert.Equal(MarketStore.Result.PriceChanged, _store.Accept(1, taken.Id, 350, 5, 10, Now).Result);
            Assert.Equal(MarketStore.Result.NotYours, _store.Accept(2, taken.Id, 400, 5, 10, Now).Result);
            var r = _store.Accept(1, taken.Id, 400, 5, 10, Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.Equal(380, r.Net);
            Assert.Equal(3, r.Other);
            Assert.Equal(new[] { 2 }, r.Touched);
            Assert.Equal(380, Fame(1));
            Assert.Equal(600, Fame(3));          // paid when the offer was made
            Assert.Equal(1000, Fame(2));         // the other offer came back
            Assert.Equal(Sword, _store.Box(3).Single().Item.ItemType);
            Assert.Empty(_store.All());
            Assert.Empty(_store.Offers());
            Assert.Equal(0L, _db.SetLength(MarketStore.BidderKey(2)));
            Assert.Equal("bought", _store.TakeNews(3).Single().Kind);
            Assert.Equal("offer_back", _store.TakeNews(2).Single().Kind);
            var price = _store.Prices().Single();
            Assert.Equal((Sword, (byte)1, 400, 1), (price.ItemType, price.Currency, price.Average, price.Count));
        }

        [Fact]
        public void AnOfferComesBackWhenDeclinedWithdrawnOrTheListingGoes()
        {
            var seller = Player(1, 0, Sword);
            Player(2, 1000);
            var l = List(seller, Sword, 500);
            Offer(2, l, 100);
            var o = _store.Offers().Single();
            Assert.Equal(MarketStore.Result.NotYours, _store.DropOffer(2, o.Id, false, Now).Result);
            Assert.Equal(MarketStore.Result.Ok, _store.DropOffer(1, o.Id, false, Now).Result);
            Assert.Equal(1000, Fame(2));
            Assert.Equal("declined", _store.TakeNews(2).Single().Kind);

            Offer(2, l, 200);
            o = _store.Offers().Single();
            var w = _store.DropOffer(2, o.Id, true, Now);
            Assert.Equal((MarketStore.Result.Ok, 1000), (w.Result, w.Left));
            Assert.Empty(_store.TakeNews(2));        // they took it back themselves

            Offer(2, l, 200);
            var (cancelled, _, touched) = _store.Cancel(seller, l.Id, null, null, Now);
            Assert.Equal(MarketStore.Result.Ok, cancelled);
            Assert.Equal(new[] { 2 }, touched);
            Assert.Equal(1000, Fame(2));
            Assert.Empty(_store.Offers());

            var l2 = List(seller, Bow, 500);
            Offer(2, l2, 200);
            var e = _store.Expire(l2.Id, Now + 24 * 3600);
            Assert.Equal(MarketStore.Result.Ok, e.Result);
            Assert.Equal(0, e.WinnerId);
            Assert.Equal(1000, Fame(2));
            Assert.Equal("expired", _store.Box(1).Last().Item.Why);
            // it's remembered as unsold at its price, and leaves the average alone
            var unsold = _store.Sales(Bow).Single();
            Assert.Equal((500, 1, 1), (unsold.Price, unsold.Currency, unsold.Expired));
            Assert.Empty(_store.Prices());
            // the admin's clean-up isn't a hint about prices
            var l3 = List(seller, Bow, 700);
            _store.Expire(l3.Id, Now, force: true);
            Assert.Single(_store.Sales(Bow));
        }

        [Fact]
        public void BuyingOutrightGivesEveryOfferBackAndCountsTheBuyersOwn()
        {
            var seller = Player(1, 0, Sword);
            var buyer = Player(2, 500);
            Player(3, 1000);
            var l = List(seller, Sword, 600);
            Offer(2, l, 200);   // 300 fame left, 200 held
            Offer(3, l, 250);
            // 300 + the 200 held covers 500, not 600
            Assert.Equal(MarketStore.Result.NotEnoughFame, _store.Buy(buyer, "Bidder2", l.Id, Sword, 600, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            _db.HashSet("account.2", "fame", 400);
            var r = _store.Buy(buyer, "Bidder2", l.Id, Sword, 600, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal(MarketStore.Result.Ok, r.Result);
            Assert.Equal(0, Fame(2));
            Assert.Equal(1000, Fame(3));
            Assert.Equal(new[] { 2, 3 }, r.Touched.OrderBy(t => t));
            Assert.Empty(_store.TakeNews(2));
            Assert.Equal("offer_back", _store.TakeNews(3).Single().Kind);
        }

        [Fact]
        public void AnAuctionKeepsItsTopBidAndGoesToItWhenItEnds()
        {
            var seller = Player(1, 0, Sword);
            Player(2, 1000);
            Player(3, 1000);
            var l = List(seller, Sword, 100, auction: true, buyout: 900);

            var low = Offer(2, l, 99);
            Assert.Equal((MarketStore.Result.TooLow, 100), (low.Result, low.Amount));
            Assert.Equal(MarketStore.Result.Ok, Offer(2, l, 100).Result);
            // the next must beat it by 5%
            Assert.Equal((MarketStore.Result.TooLow, 105), (Offer(3, l, 104).Result, Offer(3, l, 104).Amount));
            Assert.Equal(MarketStore.Result.TooHigh, Offer(3, l, 900).Result);
            var b = Offer(3, l, 200);
            Assert.Equal(MarketStore.Result.Ok, b.Result);
            Assert.Equal(new[] { 2 }, b.Touched);
            Assert.Equal(1000, Fame(2));          // outbid: theirs back
            Assert.Equal(800, Fame(3));
            Assert.Equal("outbid", _store.TakeNews(2).Single().Kind);
            var stored = _store.All().Single();
            Assert.Equal((200, 3, "Bidder3", 2), (stored.TopBid, stored.TopBidderId, stored.TopBidder, stored.Bids));
            Assert.Single(_store.Offers());

            // raising your own bid gives the first back
            Assert.Equal(MarketStore.Result.Ok, Offer(3, l, 300).Result);
            Assert.Equal(700, Fame(3));
            // a bid stands; an auction with bids can't be taken back
            Assert.Equal(MarketStore.Result.CantWithdraw, _store.DropOffer(3, _store.Offers().Single().Id, true, Now).Result);
            Assert.Equal(MarketStore.Result.HasBids, _store.Cancel(seller, l.Id, null, null, Now).Result);
            Assert.Equal(MarketStore.Result.NotForSale, _store.Accept(1, _store.Offers().Single().Id, 0, 5, 10, Now).Result);

            // a bid in the last minutes pushes the end out
            var late = l.TimeLeft - 60;
            Assert.Equal(MarketStore.Result.Ok, Offer(2, l, 400, late).Result);
            Assert.Equal(late + Snipe, _store.All().Single().TimeLeft);
            Assert.Equal(1000, Fame(3));
            Assert.Equal(MarketStore.Result.Expired, _store.Expire(l.Id, l.TimeLeft).Result);

            var e = _store.Expire(l.Id, late + Snipe);
            Assert.Equal((MarketStore.Result.Ok, 2, 400), (e.Result, e.WinnerId, e.Price));
            Assert.Equal(600, Fame(2));
            Assert.Equal(380, Fame(1));
            Assert.Equal(Sword, _store.Box(2).Single().Item.ItemType);
            Assert.Empty(_store.Box(1));
            Assert.Empty(_store.Offers());
            Assert.Equal(0L, _db.SetLength(MarketStore.BidderKey(2)));
            Assert.Contains(_store.TakeNews(2), n => n.Kind == "bought");
            Assert.Contains(_store.TakeNews(1), n => n.Kind == "sold");
            Assert.Equal(400, _store.Sales(Sword).Single().Price);
        }

        [Fact]
        public void AnAuctionKeepsEveryBidForWhosBiddingButAnOfferIsntOne()
        {
            var seller = Player(1, 0, Sword, Bow);
            Player(2, 1000);
            Player(3, 1000);
            var l = List(seller, Sword, 100, auction: true);
            Offer(2, l, 100, Now);
            Offer(3, l, 200, Now + 5);
            Offer(3, l, 99, Now + 6);   // too low: not a bid
            Offer(2, l, 300, Now + 9);
            var bids = _store.Bids(l.Id);
            Assert.Equal(new[] { ("Bidder2", 300, Now + 9), ("Bidder3", 200, Now + 5), ("Bidder2", 100, Now) },
                bids.Select(b => (b.Bidder, b.Amount, b.Time)));
            Assert.True(_db.KeyTimeToLive(MarketStore.BidsKey(l.Id)) > TimeSpan.FromDays(13));

            // an offer on a fixed price isn't a bid, and an auction no one bid on has none
            var fixedPrice = List(seller, Bow, 500);
            Offer(2, fixedPrice, 300);
            Assert.Empty(_store.Bids(fixedPrice.Id));
            Assert.Empty(_store.Bids(12345));
        }

        [Fact]
        public void AnAuctionIsBoughtAtItsBuyNowPriceOrNotAtAll()
        {
            var seller = Player(1, 0, Sword, Bow);
            var buyer = Player(2, 2000);
            Player(3, 1000);
            var plain = List(seller, Bow, 100, auction: true);
            Assert.Equal(MarketStore.Result.NotForSale, _store.Buy(buyer, "B", plain.Id, Bow, 100, 5, 10, Inv(Bow), new ItemData[28], Now).Result);
            // no bids: back to the seller when it ends
            var e = _store.Expire(plain.Id, plain.TimeLeft);
            Assert.Equal((MarketStore.Result.Ok, 0), (e.Result, e.WinnerId));
            Assert.Equal(Bow, _store.Box(1).Single().Item.ItemType);

            var l = List(seller, Sword, 100, auction: true, buyout: 1000);
            Offer(3, l, 150);
            Assert.Equal(MarketStore.Result.PriceChanged, _store.Buy(buyer, "B", l.Id, Sword, 100, 5, 10, Inv(Sword), new ItemData[28], Now).Result);
            var r = _store.Buy(buyer, "B", l.Id, Sword, 1000, 5, 10, Inv(Sword), new ItemData[28], Now);
            Assert.Equal((MarketStore.Result.Ok, 1000), (r.Result, r.Price));
            Assert.Equal(1000, Fame(2));
            Assert.Equal(1000, Fame(3));
            Assert.Equal(950, Fame(1));
        }

        [Fact]
        public void ASellerMayTakeNoOffers()
        {
            var seller = Player(1, 0);
            Player(2, 1000);
            var l = MarketStore.NewListing(_store.NextId(), 1, "Seller1", Sword, null, 500, Now, Now + 3600);
            l.NoOffers = true;
            Assert.Equal(MarketStore.Result.Ok, _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 10, Now));
            Assert.True(_store.All().Single().NoOffers);
            Assert.Equal(MarketStore.Result.NoOffers, Offer(2, l, 300).Result);
            Assert.Equal(1000, Fame(2));
            Assert.Empty(_store.Offers());
        }

        [Fact]
        public void TheOfferLimitHolds()
        {
            var seller = Player(1, 0);
            Player(2, 100_000);
            var listings = Enumerable.Range(0, Limit + 1).Select(_ => List(seller, Sword, 500)).ToList();
            foreach (var l in listings.Take(Limit))
                Assert.Equal(MarketStore.Result.Ok, Offer(2, l, 10).Result);
            Assert.Equal(MarketStore.Result.TooManyOffers, Offer(2, listings[Limit], 10).Result);
            // replacing one isn't another
            Assert.Equal(MarketStore.Result.Ok, Offer(2, listings[0], 20).Result);
            Assert.Equal(100_000 - Limit * 10 - 10, Fame(2));
        }

        private MarketOrder Order(int buyer, ushort item, int price, int qty, int hours = 24, int currency = 1) => new MarketOrder
        {
            Id = _store.NextId(),
            BuyerId = buyer,
            BuyerName = "Buyer" + buyer,
            ItemType = item,
            Price = price,
            Currency = currency,
            Qty = qty,
            StartTime = Now,
            EndTime = Now + hours * 3600
        };

        [Fact]
        public void ABuyOrderIsPaidUpFrontAndFilledFromSellersInventories()
        {
            Player(1, 1000);
            var seller = Player(2, 0, Sword, Bow, Sword);
            var o = Order(1, Sword, 200, 3);
            Assert.Equal(MarketStore.Result.NotEnoughFame, _store.PostOrder(Order(1, Sword, 400, 3), 10).Result);
            var posted = _store.PostOrder(o, 10);
            Assert.Equal((MarketStore.Result.Ok, 400), (posted.Result, posted.Left));
            Assert.Equal("ordered", _store.History(1).Single().Kind);

            // the wrong item, or a price that moved: refused, the inventory untouched
            Assert.Equal(MarketStore.Result.ItemChanged, _store.FillOrder(seller, "Seller2", o.Id, Bow, null, 200, Inv(Sword, Empty, Sword), new ItemData[28], 5, 10, Now).Result);
            Assert.Equal(MarketStore.Result.PriceChanged, _store.FillOrder(seller, "Seller2", o.Id, Sword, null, 150, Inv(Empty, Bow, Sword), new ItemData[28], 5, 10, Now).Result);
            Assert.Equal(Sword, Items(seller)[4]);
            Assert.Equal(MarketStore.Result.OwnListing, _store.FillOrder(Player(1, 400, Sword), "Buyer1", o.Id, Sword, null, 200, Inv(), new ItemData[28], 5, 10, Now).Result);

            var r = _store.FillOrder(seller, "Seller2", o.Id, Sword, null, 200, Inv(Empty, Bow, Sword), new ItemData[28], 5, 10, Now);
            Assert.Equal((MarketStore.Result.Ok, 190, 1, 2), (r.Result, r.Net, r.Other, r.Remaining));
            Assert.Equal(Empty, Items(seller)[4]);
            Assert.Equal(190, Fame(2));
            Assert.Equal(400, Fame(1));
            Assert.Equal(Sword, _store.Box(1).Single().Item.ItemType);
            Assert.Equal(1, _store.Orders().Single().Filled);
            Assert.Equal("bought", _store.TakeNews(1).Single().Kind);
            Assert.Equal(200, _store.Prices().Single().Average);

            // the buyer cancels: the one not bought comes back
            r = _store.FillOrder(seller, "Seller2", o.Id, Sword, null, 200, Inv(Empty, Bow, Empty), new ItemData[28], 5, 10, Now);
            Assert.Equal(1, r.Remaining);
            Assert.Equal(MarketStore.Result.NotYours, _store.EndOrder(o.Id, 2, true, Now).Result);
            var end = _store.EndOrder(o.Id, 1, true, Now);
            Assert.Equal((MarketStore.Result.Ok, 600), (end.Result, end.Left));
            Assert.Empty(_store.Orders());
            Assert.Equal(0L, _db.SetLength(MarketStore.OrdersKey(1)));
        }

        [Fact]
        public void ABuyOrderIsFilledFromAVaultChestOnlyIfTheChestIsAsItWasRead()
        {
            Player(1, 1000);
            Player(2, 0);
            var o = Order(1, Sword, 200, 2);
            _store.PostOrder(o, 10);
            static byte[] Chest(params ushort[] items)
            {
                var bytes = new byte[items.Length * 2];
                Buffer.BlockCopy(items, 0, bytes, 0, bytes.Length);
                return bytes;
            }
            var before = Chest(Bow, Sword, Empty, Empty, Empty, Empty, Empty, Empty);
            var after = Chest(Bow, Empty, Empty, Empty, Empty, Empty, Empty, Empty);
            _db.HashSet("vault.2", "vault.0", before);

            // the chest changed since it was read: refused, nothing sold
            Assert.Equal(MarketStore.Result.VaultChanged, _store.FillOrderFromVault(2, "Seller2", o.Id, Sword, null, 200,
                "vault.0", "vaultData.0", Chest(Sword), null, after, null, 5, 10, Now).Result);
            Assert.Equal(before, (byte[])_db.HashGet("vault.2", "vault.0"));
            Assert.Equal(0, _store.Orders().Single().Filled);

            var r = _store.FillOrderFromVault(2, "Seller2", o.Id, Sword, null, 200, "vault.0", "vaultData.0", before, null, after, null, 5, 10, Now);
            Assert.Equal((MarketStore.Result.Ok, 190, 1, 1), (r.Result, r.Net, r.Other, r.Remaining));
            Assert.Equal(after, (byte[])_db.HashGet("vault.2", "vault.0"));
            Assert.Equal(190, Fame(2));
            Assert.Equal(Sword, _store.Box(1).Single().Item.ItemType);
        }

        [Fact]
        public void ABuyOrderFilledToTheEndGoesAndOneThatRunsOutPaysBack()
        {
            Player(1, 1000);
            _db.HashSet("account.1", "credits", 100);
            var seller = Player(2, 0, Sword);
            var o = Order(1, Sword, 300, 1);
            _store.PostOrder(o, 10);
            Assert.Equal(MarketStore.Result.Ok, _store.FillOrder(seller, "Seller2", o.Id, Sword, null, 0, Inv(), new ItemData[28], 5, 10, Now).Result);
            Assert.Empty(_store.Orders());

            var gold = Order(1, Bow, 30, 3, hours: 1, currency: 0);
            var p = _store.PostOrder(gold, 10);
            Assert.Equal((MarketStore.Result.Ok, 10), (p.Result, p.Left));
            Assert.Equal(10, (int)_db.HashGet("account.1", "credits"));
            Assert.Equal(MarketStore.Result.Expired, _store.EndOrder(gold.Id, 0, false, Now).Result);
            var end = _store.EndOrder(gold.Id, 0, false, Now + 3600);
            Assert.Equal((MarketStore.Result.Ok, 100, 1), (end.Result, end.Left, end.Other));
            var news = _store.TakeNews(1).Last();
            Assert.Equal(("order_ended", 3, CurrencyType.Gold), (news.Kind, news.Net, news.Currency));
        }

        [Fact]
        public void TheOrderLimitHolds()
        {
            Player(1, 100_000);
            for (var i = 0; i < 2; i++)
                Assert.Equal(MarketStore.Result.Ok, _store.PostOrder(Order(1, Sword, 10, 1), 2).Result);
            Assert.Equal(MarketStore.Result.TooMany, _store.PostOrder(Order(1, Sword, 10, 1), 2).Result);
        }

        [Fact]
        public void PricesAverageTheLastSalesInEachCurrencyAndStartFromTheHistories()
        {
            // two sales recorded before prices were kept, in a seller's history
            _db.ListLeftPush(MarketStore.HistoryKey(7), Newtonsoft.Json.JsonConvert.SerializeObject(new MarketHistoryEntry { Kind = "sold", ItemType = Bow, Price = 100, Time = Now - 20, Currency = CurrencyType.Fame }));
            _db.ListLeftPush(MarketStore.HistoryKey(7), Newtonsoft.Json.JsonConvert.SerializeObject(new MarketHistoryEntry { Kind = "bought", ItemType = Bow, Price = 999, Time = Now - 15, Currency = CurrencyType.Fame }));
            _db.ListLeftPush(MarketStore.HistoryKey(8), Newtonsoft.Json.JsonConvert.SerializeObject(new MarketHistoryEntry { Kind = "sold", ItemType = Bow, Price = 201, Time = Now - 10, Currency = CurrencyType.Fame }));
            _db.ListLeftPush(MarketStore.HistoryKey(8), Newtonsoft.Json.JsonConvert.SerializeObject(new MarketHistoryEntry { Kind = "sold", ItemType = Bow, Price = 7, Time = Now - 5, Currency = CurrencyType.Gold }));
            _db.ListLeftPush(MarketStore.HistoryKey(8), Newtonsoft.Json.JsonConvert.SerializeObject(new MarketHistoryEntry { Kind = "expired", ItemType = Bow, Price = 5000, Time = Now - 2, Currency = CurrencyType.Fame }));
            Assert.Equal(4, _store.SeedPrices(Now));
            Assert.Equal(0, _store.SeedPrices(Now));     // once
            var fame = _store.Prices().Single(p => p.Currency == 1);
            Assert.Equal((151, 2, 201, Now - 10), (fame.Average, fame.Count, fame.Last, fame.LastTime));
            var gold = _store.Prices().Single(p => p.Currency == 0);
            Assert.Equal((7, 1), (gold.Average, gold.Count));
            Assert.Equal(new[] { 5000, 7, 201, 100 }, _store.Sales(Bow).Select(s => s.Price));
            Assert.Equal(1, _store.Sales(Bow)[0].Expired);

            // only the last 20 sales count
            var seller = Player(1, 0);
            var buyer = Player(2, 1_000_000);
            for (var i = 0; i < MarketStore.SalesKept; i++)
            {
                var l = MarketStore.NewListing(_store.NextId(), 1, "S", Bow, null, 50, Now, Now + 3600);
                _store.ListFromInventory(seller, Inv(), new ItemData[28], l, 100, Now);
                Assert.Equal(MarketStore.Result.Ok, _store.Buy(buyer, "B", l.Id, Bow, 50, 5, 10, null, null, Now).Result);
            }
            Assert.Equal(MarketStore.SalesKept, _store.Sales(Bow).Count);
            Assert.Equal((50, 20), (_store.Prices().Single(p => p.Currency == 1).Average, _store.Prices().Single(p => p.Currency == 1).Count));
            Assert.Null(_store.Prices().SingleOrDefault(p => p.Currency == 0));
        }
    }
}
