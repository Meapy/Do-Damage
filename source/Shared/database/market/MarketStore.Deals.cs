using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Shared.database.character.inventory;
using StackExchange.Redis;

namespace Shared.database.market
{
    // The Marketplace's deals beyond buying at the asking price (2.6.12): offers and auction bids,
    // buy orders, and what items have sold for. Each is one Lua script, as the rest of MarketStore.
    //
    //   market.offer              hash: offer id -> MarketOffer JSON; the offer's fame or gold was
    //                             taken from the bidder when it was made, and goes back to them
    //                             when it's declined, withdrawn, outbid or the listing goes
    //   market.offers.<listing>   set of the listing's offer ids (an auction's: its top bid only)
    //   market.bidder.<acc>       set of the account's offer ids (the offer limit)
    //   market.order              hash: order id -> MarketOrder JSON; a buy order's fame or gold
    //                             for every item it wants was taken when it was posted
    //   market.orders.<acc>       set of the account's order ids (the order limit)
    //   market.sales.<type>       list of {p, c, t} JSON: the item's last 20 sales, newest first
    //   market.prices             hash: <type>:<currency> -> avg|count|last|time over those
    //   market.sales.seeded       set once the prices were first worked out from the histories
    //   market.bids.<listing>     list of {b, a, t} JSON: an auction's last 50 bids (bidder,
    //                             amount, time), newest first, 14 days after the last (2.7.1)
    //
    // Offers and orders raise `market.version` as listings do, so the windows reread them with
    // the listings.
    public sealed partial class MarketStore
    {
        public const string OfferKey = "market.offer";
        public const string OrderKey = "market.order";
        public const string PricesKey = "market.prices";
        public const string SeededKey = "market.sales.seeded";
        public const int SalesKept = 20;
        // An auction's bids kept for who's bidding, and for how long after the last (its
        // longest run is 7 days, a late bid pushing it a little further).
        public const int BidsKept = 50;
        public const int BidsTtlSeconds = 14 * 86400;

        public static string OffersOf(int listingId) => "market.offers." + listingId;
        public static string BidsKey(int listingId) => "market.bids." + listingId;
        public static string BidderKey(int accountId) => "market.bidder." + accountId;
        public static string OrdersKey(int accountId) => "market.orders." + accountId;
        public static string SalesKey(ushort itemType) => "market.sales." + itemType;

        // An offer on a listing, or a bid on an auction: its fame or gold is held until it's
        // accepted, declined, withdrawn, outbid or the listing goes. An auction's highest bid
        // wins when it ends. step: how much more than the top bid a bid must be, in percent;
        // snipe: a bid this close to the end pushes the end out to this many seconds away.
        private static readonly LuaScript OfferScript = LuaScript.Prepare(Lib + @"
local json = redis.call('HGET', 'market', @id)
if not json then return {-1} end
local o = cjson.decode(json)
if tostring(o.sellerId) == @bidderId then return {-2} end
local now = tonumber(@now)
if o.timeLeft <= now then return {-4} end
local amount = tonumber(@amount)
if o.auction then
  local min = o.price
  local top = o.topBid or 0
  if top > 0 then min = top + math.max(1, math.floor(top * tonumber(@step) / 100)) end
  if amount < min then return {-13, min} end
  if (o.buyout or 0) > 0 and amount >= o.buyout then return {-14, o.buyout} end
else
  if o.noOffers then return {-19} end
  if amount >= o.price then return {-14, o.price} end
end
local mineAmount, mine = offered(@id, @bidderId)
local bidderSet = 'market.bidder.' .. @bidderId
if not mine and redis.call('SCARD', bidderSet) >= tonumber(@limit) then return {-15} end
local field = 'fame'
if o.currency == 0 then field = 'credits' end
local acc = 'account.' .. @bidderId
local have = tonumber(redis.call('HGET', acc, field) or '0') or 0
if have + mineAmount < amount then return {-5, have} end
-- our earlier offer is replaced: its fame or gold back first
if mine then
  redis.call('HINCRBY', acc, field, mine.amount)
  redis.call('HDEL', 'market.offer', tostring(mine.id))
  redis.call('SREM', bidderSet, tostring(mine.id))
  redis.call('SREM', 'market.offers.' .. @id, tostring(mine.id))
end
local touched = {}
-- an auction keeps its top bid only: the one outbid has theirs back
if o.auction then refund_offers(@id, 'outbid', now, touched, '') end
local left = redis.call('HINCRBY', acc, field, -amount)
local oid = @offerId
local c = cur(o)
redis.call('HSET', 'market.offer', oid, cjson.encode({id = tonumber(oid), listingId = tonumber(@id), bidderId = tonumber(@bidderId), bidderName = @bidderName,
  sellerName = o.sellerName, amount = amount, currency = c, itemType = o.itemType, time = now}))
redis.call('SADD', 'market.offers.' .. @id, oid)
redis.call('SADD', bidderSet, oid)
local kind = 'offered'
if o.auction then
  kind = 'bid'
  o.topBid = amount
  o.topBidderId = tonumber(@bidderId)
  o.topBidder = @bidderName
  o.bids = (o.bids or 0) + 1
  if o.timeLeft - now < tonumber(@snipe) then o.timeLeft = now + tonumber(@snipe) end
  redis.call('HSET', 'market', @id, cjson.encode(o))
  -- every bid, for who's bidding (the outbid ones aren't kept in market.offer)
  local bids = 'market.bids.' .. @id
  redis.call('LPUSH', bids, cjson.encode({b = @bidderName, a = amount, t = now}))
  redis.call('LTRIM', bids, 0, tonumber(@bidsKept) - 1)
  redis.call('EXPIRE', bids, tonumber(@bidsTtl))
end
redis.call('INCR', 'market.version')
hist(@bidderId, entry(kind, o, amount, 0, o.sellerName, now))
news(o.sellerId, entry(kind == 'bid' and 'bid_in' or 'offer_in', o, amount, 0, @bidderName, now))
return {1, left, o.sellerId, unpack(touched)}
");

        // The seller takes an offer: a sale at the offer's price, the item to the bidder's box,
        // every other offer on the listing back. Not on an auction, which its top bid wins.
        private static readonly LuaScript AcceptScript = LuaScript.Prepare(Lib + @"
local j = redis.call('HGET', 'market.offer', @offerId)
if not j then return {-1} end
local f = cjson.decode(j)
if tonumber(@amount) > 0 and f.amount ~= tonumber(@amount) then return {-3, f.amount} end
local lid = tostring(f.listingId)
local json = redis.call('HGET', 'market', lid)
if not json then return {-1} end
local o = cjson.decode(json)
if tostring(o.sellerId) ~= @sellerId then return {-6} end
if o.auction then return {-16} end
local now = tonumber(@now)
redis.call('HDEL', 'market', lid)
redis.call('SREM', 'market.seller.' .. o.sellerId, lid)
redis.call('HDEL', 'market.offer', @offerId)
redis.call('SREM', 'market.bidder.' .. f.bidderId, @offerId)
redis.call('SREM', 'market.offers.' .. lid, @offerId)
redis.call('INCR', 'market.version')
local touched = {}
refund_offers(lid, 'offer_back', now, touched, '')
local net = settle(o, f.bidderId, f.bidderName, f.amount, now, @day, @ttl, @tax, @goldTax, tonumber(@boxId), false, true, false)
return {1, net, f.bidderId, f.amount, unpack(touched)}
");

        // An offer given back: the seller turning it down (byBidder 0), or the bidder taking it
        // back (1; not a bid on an auction, which stands until it's outbid).
        private static readonly LuaScript DropOfferScript = LuaScript.Prepare(Lib + @"
local j = redis.call('HGET', 'market.offer', @offerId)
if not j then return {-1} end
local f = cjson.decode(j)
local lid = tostring(f.listingId)
local json = redis.call('HGET', 'market', lid)
local o = json and cjson.decode(json)
local byBidder = tonumber(@byBidder) == 1
if byBidder then
  if tostring(f.bidderId) ~= @accountId then return {-6} end
  if o and o.auction then return {-18} end
else
  if not o or tostring(o.sellerId) ~= @accountId then return {-6} end
  if o.auction then return {-16} end
end
local field = 'fame'
if f.currency == 0 then field = 'credits' end
local left = redis.call('HINCRBY', 'account.' .. f.bidderId, field, f.amount)
redis.call('HDEL', 'market.offer', @offerId)
redis.call('SREM', 'market.bidder.' .. f.bidderId, @offerId)
redis.call('SREM', 'market.offers.' .. lid, @offerId)
redis.call('INCR', 'market.version')
local now = tonumber(@now)
local e = cjson.encode({kind = byBidder and 'withdrawn' or 'declined', itemType = f.itemType, price = f.amount, net = 0, other = f.sellerName or '', time = now, currency = f.currency})
hist(f.bidderId, e)
if not byBidder then news(f.bidderId, e) end
return {1, left, f.bidderId}
");

        // A buy order: `qty` of an item at `price` each, all of it taken now.
        private static readonly LuaScript PostOrderScript = LuaScript.Prepare(Lib + @"
local setKey = 'market.orders.' .. @buyerId
for _, id in ipairs(redis.call('SMEMBERS', setKey)) do
  if redis.call('HEXISTS', 'market.order', id) == 0 then redis.call('SREM', setKey, id) end
end
if redis.call('SCARD', setKey) >= tonumber(@limit) then return {-8} end
local d = cjson.decode(@json)
local total = d.price * d.qty
local field = 'fame'
if d.currency == 0 then field = 'credits' end
local acc = 'account.' .. @buyerId
local have = tonumber(redis.call('HGET', acc, field) or '0') or 0
if have < total then return {-5, have} end
local left = redis.call('HINCRBY', acc, field, -total)
redis.call('HSET', 'market.order', tostring(d.id), @json)
redis.call('SADD', setKey, tostring(d.id))
redis.call('INCR', 'market.version')
hist(@buyerId, cjson.encode({kind = 'ordered', itemType = d.itemType, price = d.price, net = d.qty, other = '', time = d.startTime, currency = d.currency}))
return {1, left}
");

        // Selling one of an order's items from the inventory (items/datas: the inventory without
        // it, written if this server still holds the seller's lock): the item to the buyer's box,
        // the price (held since the order was posted) to the seller less the tax.
        private static readonly LuaScript FillOrderScript = LuaScript.Prepare(Lib + @"
if redis.call('GET', @lockKey) ~= @token then return {-7} end
" + FillOrderCheck + @"
redis.call('HSET', @charKey, 'items', @items)
redis.call('HSET', @charKey, 'datas', @datas)
" + FillOrderSettle);

        // The same from a vault chest (2.7.3), if it's still as it was read (expect*: the raw
        // fields, '' for none): the chest written without the item.
        private static readonly LuaScript FillOrderFromVaultScript = LuaScript.Prepare(Lib + @"
local cur = redis.call('HGET', @vaultKey, @itemsField)
if cur == false then cur = '' end
if cur ~= @expectItems then return {-9} end
cur = redis.call('HGET', @vaultKey, @datasField)
if cur == false then cur = '' end
if cur ~= @expectDatas then return {-9} end
" + FillOrderCheck + @"
redis.call('HSET', @vaultKey, @itemsField, @items)
if @datas ~= '' then redis.call('HSET', @vaultKey, @datasField, @datas) end
" + FillOrderSettle);

        // Whether the order takes this item at this price now.
        private const string FillOrderCheck = @"
local j = redis.call('HGET', 'market.order', @orderId)
if not j then return {-1} end
local d = cjson.decode(j)
if tostring(d.buyerId) == @sellerId then return {-2} end
if d.itemType ~= tonumber(@itemType) then return {-10} end
if tonumber(@price) > 0 and d.price ~= tonumber(@price) then return {-3, d.price} end
local now = tonumber(@now)
if d.endTime <= now then return {-4} end
";

        // One more of the order bought: the item to the buyer's box, the price to the seller.
        private const string FillOrderSettle = @"
d.filled = (d.filled or 0) + 1
if d.filled >= d.qty then
  redis.call('HDEL', 'market.order', @orderId)
  redis.call('SREM', 'market.orders.' .. d.buyerId, @orderId)
else
  redis.call('HSET', 'market.order', @orderId, cjson.encode(d))
end
redis.call('INCR', 'market.version')
local o = {itemType = d.itemType, currency = d.currency, sellerId = tonumber(@sellerId), sellerName = @sellerName}
if @itemData ~= '' then o.itemData = @itemData end
local net = settle(o, d.buyerId, d.buyerName, d.price, now, @day, @ttl, @tax, @goldTax, tonumber(@boxId), false, true, false)
return {1, net, d.buyerId, d.qty - d.filled}
";

        // A buy order ended: by its buyer (byBuyer 1), or by the sweeper once its time is up (or
        // any, with force). What it didn't buy is paid back.
        private static readonly LuaScript EndOrderScript = LuaScript.Prepare(Lib + @"
local j = redis.call('HGET', 'market.order', @orderId)
if not j then return {-1} end
local d = cjson.decode(j)
local now = tonumber(@now)
local byBuyer = tonumber(@byBuyer) == 1
if byBuyer then
  if tostring(d.buyerId) ~= @accountId then return {-6} end
elseif tonumber(@force) == 0 and d.endTime > now then
  return {-4}
end
local unfilled = d.qty - (d.filled or 0)
local field = 'fame'
if d.currency == 0 then field = 'credits' end
local left = redis.call('HINCRBY', 'account.' .. d.buyerId, field, unfilled * d.price)
redis.call('HDEL', 'market.order', @orderId)
redis.call('SREM', 'market.orders.' .. d.buyerId, @orderId)
redis.call('INCR', 'market.version')
local e = cjson.encode({kind = 'order_ended', itemType = d.itemType, price = d.price, net = unfilled, other = '', time = now, currency = d.currency})
hist(d.buyerId, e)
if not byBuyer then news(d.buyerId, e) end
return {1, left, d.buyerId}
");

        // What items sold for (and what ended unsold) before 2.6.12, from the sellers' histories:
        // run once.
        private static readonly LuaScript SeedScript = LuaScript.Prepare(Lib + @"
if redis.call('SETNX', 'market.sales.seeded', @now) == 0 then return 0 end
local n = 0
local sales = cjson.decode(@json)
for _, s in ipairs(sales) do
  record(s.itemType, s.price, s.currency, s.time, s.expired == 1)
  n = n + 1
end
return n
");

        public sealed class DealResult
        {
            public Result Result;
            public int Left;        // the actor's fame or gold now (an offer or order: the bidder's or buyer's)
            public int Other;       // the other side: the seller (an offer), the buyer (an order fill), the bidder
            public int Amount;      // what it came to; TooLow/TooHigh/PriceChanged: the amount that would do
            public int Net;         // what the seller got
            public int Remaining;   // an order: how many more it wants
            public int[] Touched = Array.Empty<int>();
        }

        // Makes an offer on a listing, or a bid on an auction.
        public DealResult Offer(int bidderId, string bidderName, int listingId, int amount, int limit, int stepPercent, int snipeSeconds, int now)
        {
            var r = (RedisResult[])_db.ScriptEvaluate(OfferScript, new
            {
                id = listingId.ToString(),
                bidderId = bidderId.ToString(),
                bidderName,
                amount,
                limit,
                step = stepPercent,
                snipe = snipeSeconds,
                now,
                offerId = NextId().ToString(),
                bidsKept = BidsKept,
                bidsTtl = BidsTtlSeconds
            });
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (d.Result == Result.Ok)
            {
                d.Left = (int)r[1];
                d.Other = (int)r[2];
                d.Amount = amount;
                d.Touched = Rest(r, 3);
            }
            else if (r.Length > 1)
                d.Amount = (int)r[1];
            return d;
        }

        public DealResult Accept(int sellerId, int offerId, int expectedAmount, int taxPercent, int goldTaxPercent, int now)
        {
            var (day, ttl) = Analytics();
            var r = (RedisResult[])_db.ScriptEvaluate(AcceptScript, new
            {
                offerId = offerId.ToString(),
                sellerId = sellerId.ToString(),
                amount = expectedAmount,
                now,
                tax = taxPercent,
                goldTax = goldTaxPercent,
                day,
                ttl,
                boxId = NextId()
            });
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (d.Result == Result.Ok)
            {
                d.Net = (int)r[1];
                d.Other = (int)r[2];
                d.Amount = (int)r[3];
                d.Touched = Rest(r, 4);
            }
            else if (r.Length > 1)
                d.Amount = (int)r[1];
            return d;
        }

        // Turns an offer down (the seller) or takes it back (the bidder).
        public DealResult DropOffer(int accountId, int offerId, bool byBidder, int now)
        {
            var r = (RedisResult[])_db.ScriptEvaluate(DropOfferScript, new
            {
                offerId = offerId.ToString(),
                accountId = accountId.ToString(),
                byBidder = byBidder ? 1 : 0,
                now
            });
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (d.Result == Result.Ok)
            {
                d.Left = (int)r[1];
                d.Other = (int)r[2];
            }
            return d;
        }

        public DealResult PostOrder(MarketOrder order, int limit)
        {
            var r = (RedisResult[])_db.ScriptEvaluate(PostOrderScript, new
            {
                buyerId = order.BuyerId.ToString(),
                json = JsonConvert.SerializeObject(order),
                limit
            });
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (r.Length > 1)
                d.Left = (int)r[1];
            return d;
        }

        // Sells one item to a buy order from the inventory (items/datas: the inventory without it).
        public DealResult FillOrder(Owner seller, string sellerName, int orderId, ushort itemType, ItemData data, int expectedPrice,
            ushort[] items, ItemData[] datas, int taxPercent, int goldTaxPercent, int now)
        {
            var (bytes, json) = CharacterFields(items, datas);
            var (day, ttl) = Analytics();
            var r = (RedisResult[])_db.ScriptEvaluate(FillOrderScript, new
            {
                lockKey = (RedisKey)$"lock:{seller.AccountId}",
                charKey = (RedisKey)seller.CharKey,
                token = seller.LockToken,
                items = bytes,
                datas = json,
                orderId = orderId.ToString(),
                sellerId = seller.AccountId.ToString(),
                sellerName,
                itemType = (int)itemType,
                itemData = data?.GetData() ?? "",
                price = expectedPrice,
                now,
                tax = taxPercent,
                goldTax = goldTaxPercent,
                day,
                ttl,
                boxId = NextId()
            });
            return Filled(r);
        }

        // Sells one of an order's items out of a vault chest: the chest (items, datas: its fields
        // without the item, datas null to leave them) is written with the sale, if it's still as
        // it was read (expect*: the raw fields, null for none).
        public DealResult FillOrderFromVault(int sellerId, string sellerName, int orderId, ushort itemType, ItemData data, int expectedPrice,
            string itemsField, string datasField, byte[] expectItems, byte[] expectDatas, byte[] items, byte[] datas,
            int taxPercent, int goldTaxPercent, int now)
        {
            var (day, ttl) = Analytics();
            var r = (RedisResult[])_db.ScriptEvaluate(FillOrderFromVaultScript, new
            {
                vaultKey = (RedisKey)("vault." + sellerId),
                itemsField,
                datasField,
                expectItems = expectItems ?? Array.Empty<byte>(),
                expectDatas = expectDatas ?? Array.Empty<byte>(),
                items,
                datas = datas ?? Array.Empty<byte>(),
                orderId = orderId.ToString(),
                sellerId = sellerId.ToString(),
                sellerName,
                itemType = (int)itemType,
                itemData = data?.GetData() ?? "",
                price = expectedPrice,
                now,
                tax = taxPercent,
                goldTax = goldTaxPercent,
                day,
                ttl,
                boxId = NextId()
            });
            return Filled(r);
        }

        private static DealResult Filled(RedisResult[] r)
        {
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (d.Result == Result.Ok)
            {
                d.Net = (int)r[1];
                d.Other = (int)r[2];
                d.Remaining = (int)r[3];
            }
            else if (r.Length > 1)
                d.Amount = (int)r[1];
            return d;
        }

        // Ends a buy order: its buyer cancelling it (byBuyer), or once its time is up.
        public DealResult EndOrder(int orderId, int accountId, bool byBuyer, int now, bool force = false)
        {
            var r = (RedisResult[])_db.ScriptEvaluate(EndOrderScript, new
            {
                orderId = orderId.ToString(),
                accountId = accountId.ToString(),
                byBuyer = byBuyer ? 1 : 0,
                force = force ? 1 : 0,
                now
            });
            var d = new DealResult { Result = (Result)(int)r[0] };
            if (d.Result == Result.Ok)
            {
                d.Left = (int)r[1];
                d.Other = (int)r[2];
            }
            return d;
        }

        public List<MarketOffer> Offers() => ReadAll<MarketOffer>(OfferKey);

        public List<MarketOrder> Orders() => ReadAll<MarketOrder>(OrderKey);

        private List<T> ReadAll<T>(string key) where T : class =>
            _db.HashGetAll(key).Select(e => Parse<T>(e.Value)).Where(e => e != null).ToList();

        // Every item's average sale price in each currency (MarketPrice), from market.prices.
        public List<MarketPrice> Prices()
        {
            var list = new List<MarketPrice>();
            foreach (var e in _db.HashGetAll(PricesKey))
            {
                var key = ((string)e.Name).Split(':');
                var v = ((string)e.Value).Split('|');
                if (key.Length != 2 || v.Length != 4 || !ushort.TryParse(key[0], out var type) || !byte.TryParse(key[1], out var c))
                    continue;
                if (int.TryParse(v[0], out var avg) && int.TryParse(v[1], out var n) && int.TryParse(v[2], out var last) && int.TryParse(v[3], out var at))
                    list.Add(new MarketPrice { ItemType = type, Currency = c, Average = avg, Count = n, Last = last, LastTime = at });
            }
            return list;
        }

        // The item's last sales, newest first.
        public List<MarketSale> Sales(ushort itemType) =>
            _db.ListRange(SalesKey(itemType)).Select(v => Parse<MarketSale>(v)).Where(s => s != null).ToList();

        // An auction's bids, newest first (since 2.7.1: earlier ones weren't kept).
        public List<MarketBid> Bids(int listingId) =>
            _db.ListRange(BidsKey(listingId)).Select(v => Parse<MarketBid>(v)).Where(b => b != null).ToList();

        // Works the prices out once from what the sellers' histories remember ('sold' lines, and
        // 'expired' ones as unsold), oldest first; does nothing when that was done before. Returns
        // how many lines it took.
        public int SeedPrices(int now)
        {
            if (_db.KeyExists(SeededKey))
                return 0;
            var sales = new List<MarketHistoryEntry>();
            foreach (var endpoint in _db.Multiplexer.GetEndPoints())
            {
                var server = _db.Multiplexer.GetServer(endpoint);
                if (server.IsReplica)
                    continue;
                foreach (var key in server.Keys(_db.Database, "market.history.*", pageSize: 500))
                    sales.AddRange(History(int.TryParse(((string)key).Substring("market.history.".Length), out var id) ? id : -1)
                        .Where(h => h.Kind == "sold" || h.Kind == "expired"));
                break;
            }
            var json = JsonConvert.SerializeObject(sales.OrderBy(s => s.Time).Select(s => new
            {
                itemType = s.ItemType,
                price = s.Price,
                currency = s.Currency == resources.CurrencyType.Gold ? 0 : 1,
                time = s.Time,
                expired = s.Kind == "expired" ? 1 : 0
            }));
            return (int)_db.ScriptEvaluate(SeedScript, new { json, now });
        }
    }

    // An offer on a listing or a bid on an auction (market.offer).
    public sealed class MarketOffer
    {
        [JsonProperty("id")] public int Id;
        [JsonProperty("listingId")] public int ListingId;
        [JsonProperty("bidderId")] public int BidderId;
        [JsonProperty("bidderName")] public string BidderName;
        [JsonProperty("sellerName")] public string SellerName;
        [JsonProperty("amount")] public int Amount;
        // 0 gold, 1 fame
        [JsonProperty("currency")] public int Currency;
        [JsonProperty("itemType")] public ushort ItemType;
        [JsonProperty("time")] public int Time;
    }

    // A buy order (market.order): `Qty` of an item at `Price` each, `Filled` of them bought so far.
    public sealed class MarketOrder
    {
        [JsonProperty("id")] public int Id;
        [JsonProperty("buyerId")] public int BuyerId;
        [JsonProperty("buyerName")] public string BuyerName;
        [JsonProperty("itemType")] public ushort ItemType;
        [JsonProperty("price")] public int Price;
        // 0 gold, 1 fame
        [JsonProperty("currency")] public int Currency;
        [JsonProperty("qty")] public int Qty;
        [JsonProperty("filled")] public int Filled;
        [JsonProperty("startTime")] public int StartTime;
        [JsonProperty("endTime")] public int EndTime;
    }

    // An item's average sale price in a currency (0 gold, 1 fame) over its last sales.
    public sealed class MarketPrice
    {
        public ushort ItemType;
        public byte Currency;
        public int Average;
        public int Count;
        public int Last;
        public int LastTime;
    }

    // One bid on an auction (market.bids.<listing>): who, how much, when.
    public sealed class MarketBid
    {
        [JsonProperty("b")] public string Bidder;
        [JsonProperty("a")] public int Amount;
        [JsonProperty("t")] public int Time;
    }

    // One sale of an item (market.sales.<type>), or a listing of it that ended unsold (Expired, at
    // its asking price).
    public sealed class MarketSale
    {
        [JsonProperty("p")] public int Price;
        // 0 gold, 1 fame
        [JsonProperty("c")] public int Currency;
        [JsonProperty("t")] public int Time;
        [JsonProperty("x", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Expired;
    }
}
