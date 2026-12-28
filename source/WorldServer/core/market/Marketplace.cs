using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.database.character.inventory;
using Shared.database.market;
using Shared.isc;
using Shared.isc.data;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.objects;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.utils;

namespace WorldServer.core.market
{
    // The Marketplace in the Nexus: players list items for fame or gold and others buy them, from the
    // Market Broker's window (the Rust client's market.rs) or the market stalls (MarketStall).
    // Every change is one script in MarketStore, so nothing is duplicated or lost when two buyers
    // race, a buyer races the seller taking the item back, or two world servers sweep at once.
    //
    // - Listing takes the item out of the inventory (or a vault chest) in the same script that
    //   writes the listing; each account has at most MaxListings at once, and the slots it has
    //   bought for fame on top (BuySlot, at most MaxExtraSlots).
    // - Buying moves the fame (the seller gets the price less TaxPercent, as before 2.3.3, even
    //   while away) or the gold (less GoldTaxPercent) and puts the item in the buyer's inventory,
    //   or their Marketplace box when it's full. Taking a listing back works the same way for the
    //   seller.
    // - A Hard Mode character sells (listings, auctions, buy orders) but never buys, and the Broker
    //   keeps HardModeTaxPercent of its sales in either currency (DbMarketData.Tax). What it lists
    //   and doesn't sell is its own until it dies (HardModeRules.MarketHolds).
    // - Listings end after their time (1, 3 or 7 days): the sweeper puts the item in the seller's
    //   box. Items wait in the box, imprints and all, until collected from the window.
    // - Sellers hear of sales and expiries at once if they're playing, else when they next come
    //   to the Nexus (OnEnterNexus).
    public sealed partial class Marketplace
    {
        // the Market Broker's class (Shared/resources/xml/custom/CustomObjects.xml): walking up
        // to it opens the window in the Rust client
        public const string BrokerClass = "MarketNPC";
        public const int TaxPercent = 5;
        // the tax on a sale for gold
        public const int GoldTaxPercent = 10;
        // the tax on what a Hard Mode character sells, in either currency
        public const int HardModeTaxPercent = 50;
        public const int MaxListings = 10;
        // Listing slots players can buy on top of MaxListings, for fame: the first SlotPriceStep,
        // each one after SlotPriceStep more than the last.
        public const int MaxExtraSlots = 10;
        public const int SlotPriceStep = 500;
        public const int MinPrice = 1;
        public const int MaxPrice = 10_000_000;
        public const int DefaultHours = 72;
        public const int MaxHours = 168;
        // the most listings sent to a client at once
        public const int MaxSent = 2000;
        // Offers and bids an account may have out at once, and buy orders; the most items one
        // order may want.
        public const int MaxOffers = 10;
        public const int MaxOrders = 10;
        public const int MaxOrderQty = 20;
        // A bid must beat the top bid by this much (in percent, at least 1); a bid this close to
        // an auction's end pushes the end out to this many seconds away, so it can be answered.
        public const int BidStepPercent = 5;
        public const int SnipeSeconds = 300;

        // Seconds between checks of the listings' version, and between expiry sweeps.
        private const double VersionCheck = 1.0;

        private readonly GameServer _server;
        public MarketStore Store { get; }

        private readonly object _cacheLock = new object();
        private long _version = -1;
        private DbMarketData[] _listings = Array.Empty<DbMarketData>();
        private MarketOffer[] _offers = Array.Empty<MarketOffer>();
        private MarketOrder[] _orders = Array.Empty<MarketOrder>();
        private MarketPrice[] _prices = Array.Empty<MarketPrice>();
        private DateTime _checked = DateTime.MinValue;

        // Per account: actions (selling, buying, taking back, collecting) and window refreshes.
        private readonly ConcurrentDictionary<int, Bucket> _actions = new ConcurrentDictionary<int, Bucket>();
        private readonly ConcurrentDictionary<int, Bucket> _views = new ConcurrentDictionary<int, Bucket>();
        // When each account was last reminded of its box, so it's once a sign-in rather than at
        // every Nexus visit.
        private readonly ConcurrentDictionary<int, DateTime> _reminded = new ConcurrentDictionary<int, DateTime>();

        public Marketplace(GameServer server)
        {
            _server = server;
            Store = new MarketStore(server.Database.Conn);
        }

        public void Init()
        {
            _server.InterServerManager.AddHandler<MarketMsg>(Channel.Market, OnMarketMsg);
            // listings from before the sellers' sets: count them in the listing limit
            Store.IndexSellers(Listings().Listings);
            // what items sold for before the prices were kept: from the sellers' histories, once
            try
            {
                var seeded = Store.SeedPrices(Now);
                if (seeded > 0)
                {
                    Changed();
                    StaticLogger.Instance.Info($"Marketplace: prices worked out from {seeded} earlier sales");
                }
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: working out earlier prices failed: {e.Message}");
            }
        }

        private static int Now => DateTime.UtcNow.ToUnixTimestamp();

        // --- the listings, cached --------------------------------------------------------------

        // Every listing, reread from Redis only when the version moved (checked at most once a
        // second), so a busy window costs one GET rather than reading the whole market.
        public (long Version, DbMarketData[] Listings) Listings()
        {
            lock (_cacheLock)
            {
                if ((DateTime.UtcNow - _checked).TotalSeconds >= VersionCheck)
                {
                    _checked = DateTime.UtcNow;
                    var v = Store.Version();
                    if (v != _version)
                    {
                        _listings = Store.All().OrderByDescending(l => l.StartTime).ThenByDescending(l => l.Id).ToArray();
                        _offers = Store.Offers().OrderBy(o => o.Time).ToArray();
                        _orders = Store.Orders().OrderByDescending(o => o.StartTime).ThenByDescending(o => o.Id).ToArray();
                        _prices = Store.Prices().ToArray();
                        _version = v;
                    }
                }
                return (_version, _listings);
            }
        }

        // The offers, buy orders and prices, read with the listings (the same version).
        public (MarketOffer[] Offers, MarketOrder[] Orders, MarketPrice[] Prices) Deals()
        {
            Listings();
            lock (_cacheLock)
                return (_offers, _orders, _prices);
        }

        // After a change of ours: the next read rereads.
        private void Changed()
        {
            lock (_cacheLock)
                _checked = DateTime.MinValue;
        }

        public DbMarketData Listing(int id) => Listings().Listings.FirstOrDefault(l => l.Id == id);

        public IEnumerable<DbMarketData> ListingsOf(int accountId) => Listings().Listings.Where(l => l.SellerId == accountId);

        // --- checks --------------------------------------------------------------------------

        private sealed class Bucket
        {
            public double Tokens;
            public DateTime At = DateTime.UtcNow;
        }

        // A token bucket per account: `burst` at once, `perSecond` after that.
        private static bool Take(ConcurrentDictionary<int, Bucket> buckets, int accountId, double burst, double perSecond)
        {
            var b = buckets.GetOrAdd(accountId, _ => new Bucket { Tokens = burst });
            lock (b)
            {
                var now = DateTime.UtcNow;
                b.Tokens = Math.Min(burst, b.Tokens + (now - b.At).TotalSeconds * perSecond);
                b.At = now;
                if (b.Tokens < 1)
                    return false;
                b.Tokens -= 1;
                return true;
            }
        }

        // Whether the window may refresh now: a few a second at most.
        public bool MayView(Player player) => Take(_views, player.AccountId, 4, 2);

        // Why this player can't use the Marketplace now, or null. rate: count it as an action;
        // buying: a purchase, offer, bid or buy order, which a Hard Mode character can't make.
        public string Refusal(Player player, bool rate = true, bool buying = false)
        {
            var acc = player.Client?.Account;
            if (acc == null)
                return "Not signed in.";
            if (!_server.WorldManager.Nexus.MarketEnabled)
                return "The Marketplace is closed for now.";
            if (!(player.World is NexusWorld))
                return "The Marketplace is in the Nexus: /market takes you to it.";
            if (acc.Guest)
                return "Register an account to trade on the Marketplace.";
            if (buying && player.IsHardMode)
                return HardModeRules.NoMarket;
            if (!acc.NameChosen)
                return "Choose a name before trading on the Marketplace.";
            if (player.TradeTarget != null)
                return "Finish your trade first.";
            if (rate && !Take(_actions, player.AccountId, 5, 1.5))
                return "Slow down a little.";
            return null;
        }

        // Why this item can't be listed, or null.
        public static string CantList(Item item)
        {
            if (item == null)
                return "There's no item there.";
            if (item.Untradeable)
                return $"{item.DisplayName} can't be traded.";
            return null;
        }

        public static string CheckPrice(int price, int hours, CurrencyType currency = CurrencyType.Fame, bool auction = false, int buyout = 0)
        {
            if (price < MinPrice || price > MaxPrice)
                return auction
                    ? $"Set a starting bid from {MinPrice} to {MaxPrice:N0} {Unit(currency)}."
                    : $"Set a price from {MinPrice} to {MaxPrice:N0} {Unit(currency)}.";
            if (hours < 1 || hours > MaxHours)
                return "Listings last from an hour to 7 days.";
            if (auction && buyout != 0 && (buyout <= price || buyout > MaxPrice))
                return $"A buy-now price must be more than the starting bid, up to {MaxPrice:N0} {Unit(currency)}.";
            return null;
        }

        // A new listing, fixed-price or an auction.
        private DbMarketData NewListing(Player player, Item item, ItemData data, int price, int now, int hours, CurrencyType currency, bool auction, int buyout,
            bool noOffers)
        {
            var listing = MarketStore.NewListing(Store.NextId(), player.AccountId, player.Name, item.ObjectType, data, price, now, now + hours * 3600, currency);
            listing.Auction = auction;
            listing.Buyout = auction ? buyout : 0;
            listing.NoOffers = !auction && noOffers;
            if (player.IsHardMode)
            {
                listing.HardChar = player.Client.Character.CharId;
                listing.Tax = HardModeTaxPercent;
            }
            return listing;
        }

        // What a new listing's seller is told.
        private static string Listed(DbMarketData l, string name, string where)
        {
            var unit = Unit(l.Currency);
            if (!l.Auction)
                return $"Listed {name}{where} for {l.Price:N0} {unit}. You'll get {Net(l.Price, Tax(l)):N0} when it sells.";
            return l.Buyout > 0
                ? $"Put {name}{where} up for auction from {l.Price:N0} {unit}, or {l.Buyout:N0} to buy it now. The highest bid wins when it ends."
                : $"Put {name}{where} up for auction from {l.Price:N0} {unit}. The highest bid wins when it ends.";
        }

        // How many listings the account may have at once, with the slots it bought.
        public static int Limit(Shared.database.account.DbAccount acc) => MaxListings + Math.Clamp(acc.MarketSlots, 0, MaxExtraSlots);

        // What the account's next slot costs, or 0 when it has them all.
        public static int SlotPrice(Shared.database.account.DbAccount acc) =>
            acc.MarketSlots >= MaxExtraSlots ? 0 : SlotPriceStep * (Math.Max(acc.MarketSlots, 0) + 1);

        // The tax on a sale in this currency, in percent.
        public static int Tax(CurrencyType currency) => currency == CurrencyType.Gold ? GoldTaxPercent : TaxPercent;

        // The tax on what this player sells now.
        public static int Tax(Player player, CurrencyType currency) => player.IsHardMode ? HardModeTaxPercent : Tax(currency);

        // The tax on this listing's sale: its own, or its currency's.
        public static int Tax(DbMarketData listing) => listing.Tax > 0 ? listing.Tax : Tax(Paid(listing.Currency));

        // The seller's share of a price at this tax.
        public static int Net(int price, int tax) => (int)(price - (long)price * tax / 100);

        // "fame" or "gold", as the messages name a price's currency.
        public static string Unit(CurrencyType currency) => currency == CurrencyType.Gold ? "gold" : "fame";

        // What a listing's buyer pays in: gold or fame (every other value).
        public static CurrencyType Paid(CurrencyType currency) => currency == CurrencyType.Gold ? CurrencyType.Gold : CurrencyType.Fame;

        // The inventory slots items come from and go to: the 8 below the equipment, and the
        // backpack's 8 with one.
        private static IEnumerable<int> Slots(Player player) =>
            Enumerable.Range(4, 8).Concat(player.HasBackpack ? Enumerable.Range(12, 8) : Enumerable.Empty<int>());

        private static int FreeSlot(Player player) => Slots(player).Where(s => player.Inventory[s] == null).DefaultIfEmpty(-1).First();

        private Item ItemOf(ushort type) => _server.Resources.GameData.Items.TryGetValue(type, out var item) ? item : null;

        public string Name(ushort type) => ItemOf(type)?.DisplayName ?? "an item";

        // An item's name as players read it, a Shiny one's saying so: "Shiny Doom Bow (87%)"
        private static string Named(Item item, ItemData data) =>
            data?.IsShiny == true ? $"Shiny {item.DisplayName} ({data.ShinyOf(ShinyRolls.Quality) / 10}%)" : item.DisplayName;

        private string Name(DbMarketData listing) =>
            ItemOf(listing.ItemType) is { } item ? Named(item, DataOf(listing.ItemData)) : Name(listing.ItemType);

        private static ItemData DataOf(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            try { return ItemData.CreateData(json); }
            catch (Newtonsoft.Json.JsonException) { return null; }
        }

        // The inventory as the character record holds it, with `slot` changed to this item.
        private static (ushort[] Items, ItemData[] Datas) WithSlot(Player player, int slot, Item item, ItemData data)
        {
            player.SaveToCharacter();
            var items = player.Inventory.GetItemTypes();
            var datas = player.Inventory.Data.GetDatas();
            items[slot] = item?.ObjectType ?? 0xffff;
            datas[slot] = data;
            return (items, datas);
        }

        private static void SetSlot(Player player, int slot, Item item, ItemData data)
        {
            player.Inventory[slot] = item;
            player.Inventory.Data[slot] = data;
            player.SaveToCharacter();
        }

        private static string Describe(MarketStore.Result r) => r switch
        {
            MarketStore.Result.Gone => "That listing is gone: someone bought it, or it ended.",
            MarketStore.Result.OwnListing => "That's your own listing: take it back from My listings.",
            MarketStore.Result.PriceChanged => "That listing's price isn't what you saw: look again.",
            MarketStore.Result.Expired => "That listing has ended.",
            MarketStore.Result.NotEnoughFame => "You haven't enough fame.",
            MarketStore.Result.NotYours => "That isn't your listing.",
            MarketStore.Result.NotOwner => "Your character is busy elsewhere: try again in a moment.",
            MarketStore.Result.TooMany => "Your listing slots are all in use: take one back, wait for a sale, or buy another slot on the Sell tab.",
            MarketStore.Result.VaultChanged => "Your vault changed meanwhile: try again.",
            MarketStore.Result.ItemChanged => "That listing isn't what you saw: look again.",
            MarketStore.Result.TooManyOffers => $"You have {MaxOffers} offers and bids out already: take one back, or wait for an answer.",
            MarketStore.Result.NotForSale => "That's an auction: bid on it, and the highest bid wins when it ends.",
            MarketStore.Result.HasBids => "Someone has bid on that auction: it can't be taken back now.",
            MarketStore.Result.CantWithdraw => "A bid stands until someone outbids it.",
            MarketStore.Result.NoOffers => "Its seller takes no offers on that one: buy it at its price.",
            _ => "Something went wrong: try again."
        };

        // --- listing -------------------------------------------------------------------------

        // Lists the item in this inventory slot. Returns (done, what to tell the player).
        public (bool Ok, string Message) Sell(Player player, int slot, int price, int hours, bool rate = true, CurrencyType currency = CurrencyType.Fame,
            bool auction = false, int buyout = 0, bool noOffers = false)
        {
            currency = Paid(currency);
            var refusal = Refusal(player, rate) ?? CheckPrice(price, hours, currency, auction, buyout);
            if (refusal != null)
                return (false, refusal);
            if (!Slots(player).Contains(slot))
                return (false, "Pick an item from your inventory.");
            var item = player.Inventory[slot];
            var data = player.Inventory.Data[slot];
            var why = CantList(item);
            if (why != null)
                return (false, why);

            var acc = player.Client.Account;
            var now = Now;
            var listing = NewListing(player, item, data, price, now, hours, currency, auction, buyout, noOffers);
            var (items, datas) = WithSlot(player, slot, null, null);
            MarketStore.Result r;
            try
            {
                r = Store.ListFromInventory(MarketStore.Of(acc, player.Client.Character), items, datas, listing, Limit(acc), now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: listing failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was listed. Try again.");
            }
            if (r != MarketStore.Result.Ok)
                return (false, Describe(r));
            SetSlot(player, slot, null, null);
            Changed();
            Announce(player, listing, item, hours, now);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> listed {item.ObjectId} for {price} {Unit(currency)} ({listing.Id}, {hours} h{(auction ? $", auction, buy now {buyout}" : "")})");
            return (true, Listed(listing, Named(item, DataOf(listing.ItemData)), ""));
        }

        // Lists the item in a vault chest's slot, from Redis (as the Divine Forge takes from the
        // vault): not while its owner is in the vault, whose world holds the chests.
        public (bool Ok, string Message) SellFromVault(Player player, int chest, int slot, int price, int hours, CurrencyType currency = CurrencyType.Fame,
            bool auction = false, int buyout = 0, bool noOffers = false)
        {
            currency = Paid(currency);
            var refusal = Refusal(player) ?? CheckPrice(price, hours, currency, auction, buyout);
            if (refusal != null)
                return (false, refusal);
            var acc = player.Client.Account;
            var (v, refused) = FromVault(player, chest, slot, "list");
            if (refused != null)
                return (false, refused);
            var item = v.Item;
            var data = v.Data;
            var why = CantList(item);
            if (why != null)
                return (false, why);
            var now = Now;
            var listing = NewListing(player, item, data, price, now, hours, currency, auction, buyout, noOffers);
            MarketStore.Result r;
            try
            {
                r = Store.ListFromVault(acc.AccountId, v.ItemsField, v.DatasField, v.Items, v.Datas, v.NewItems, v.NewDatas, listing, Limit(acc), now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: vault listing failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was listed. Try again.");
            }
            if (r != MarketStore.Result.Ok)
                return (false, Describe(r));
            Changed();
            Announce(player, listing, item, hours, now);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> listed {item.ObjectId} from vault chest {chest} for {price} {Unit(currency)} ({listing.Id}, {hours} h{(auction ? $", auction, buy now {buyout}" : "")})");
            return (true, Listed(listing, Named(item, DataOf(listing.ItemData)), " from your vault"));
        }

        // A vault chest's item as Redis holds it, and the chest's fields as they were (Items,
        // Datas: null for none) and as they'd be without it (NewDatas null: leave them).
        private sealed class VaultItem
        {
            public Item Item;
            public ItemData Data;
            public string ItemsField, DatasField;
            public byte[] Items, Datas, NewItems, NewDatas;
        }

        // Reads a vault chest's slot for selling it (`doing`: "list" or "sell", for the refusal):
        // not while its owner is in the vault, whose world holds the chests.
        private (VaultItem Item, string Refusal) FromVault(Player player, int chest, int slot, string doing)
        {
            var acc = player.Client.Account;
            if (chest < 0 || chest >= acc.VaultCount || slot < 0 || slot >= 8)
                return (null, "Pick an item from your vault.");
            if (_server.WorldManager.GetWorlds().Any(w => w is VaultWorld v && v.AccountId == player.AccountId && v.Players.Count > 0))
                return (null, $"Your vault is open: {doing} from it once you've left it.");

            var db = _server.Database.Conn;
            var key = "vault." + acc.AccountId;
            string itemsField = "vault." + chest, datasField = "vaultData." + chest;
            var raw = db.HashGet(key, new RedisValue[] { itemsField, datasField });
            if (raw[0].IsNull)
                return (null, "There's no item there.");
            var bytes = (byte[])raw[0];
            var types = new ushort[bytes.Length / 2];
            Buffer.BlockCopy(bytes, 0, types, 0, types.Length * 2);
            if (slot >= types.Length || types[slot] == 0xffff)
                return (null, "There's no item there.");
            var datas = raw[1].IsNull ? null : Newtonsoft.Json.JsonConvert.DeserializeObject<ItemData[]>((string)raw[1]);
            var item = ItemOf(types[slot]);
            var data = datas != null && slot < datas.Length ? datas[slot] : null;
            // a Hard Mode character sells what it put in itself, others what no living one sealed
            if (player.IsHardMode && !HardModeRules.Own(player, data))
                return (null, HardModeRules.NoTake);
            if (!player.IsHardMode && HardModeRules.SealHolds(player, data))
                return (null, HardModeRules.Sealed);
            data = HardModeRules.Unseal(data);

            types[slot] = 0xffff;
            var newBytes = new byte[bytes.Length];
            Buffer.BlockCopy(types, 0, newBytes, 0, newBytes.Length);
            byte[] newDatas = null;
            if (datas != null && slot < datas.Length)
            {
                datas[slot] = null;
                newDatas = System.Text.Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(datas));
            }
            return (new VaultItem
            {
                Item = item,
                Data = data,
                ItemsField = itemsField,
                DatasField = datasField,
                Items = bytes,
                Datas = raw[1].IsNull ? null : (byte[])raw[1],
                NewItems = newBytes,
                NewDatas = newDatas
            }, null);
        }

        // A new listing, told to everyone: a Marketplace line in every world server's chat, and the
        // feed the Discord bot posts to #marketplace. Not for a hidden admin's listings.
        private void Announce(Player player, DbMarketData listing, Item item, int hours, int now)
        {
            if (player.Client.Account.Hidden)
                return;
            var name = Named(item, DataOf(listing.ItemData));
            var unit = Unit(listing.Currency);
            _server.ChatManager.MarketListed(player.AccountId, !listing.Auction
                ? $"{player.Name} listed {name} for {listing.Price:N0} {unit}."
                : listing.Buyout > 0
                    ? $"{player.Name} put {name} up for auction from {listing.Price:N0} {unit} (buy now {listing.Buyout:N0})."
                    : $"{player.Name} put {name} up for auction from {listing.Price:N0} {unit}.");
            Store.RecordListed(new MarketFeedEntry
            {
                Id = listing.Id,
                Kind = listing.Auction ? "auction" : null,
                Item = name,
                Price = listing.Price,
                Buyout = listing.Auction && listing.Buyout > 0 ? listing.Buyout : null,
                Currency = listing.Currency == CurrencyType.Gold ? "gold" : null,
                Seller = player.Name,
                Hours = hours,
                Time = now
            });
        }

        // A purchase, told to everyone like a listing: a chat line and a feed entry for #marketplace.
        // Not when the buyer is a hidden admin.
        private void AnnounceSale(Player buyer, DbMarketData listing, Item item, int price) =>
            AnnounceSale(buyer.AccountId, buyer.Name, buyer.Client.Account.Hidden, listing.SellerName, Named(item, DataOf(listing.ItemData)), price, Paid(listing.Currency));

        // A sale however it came about (bought, an offer taken, a buy order filled, or an auction
        // won: `won`), told as a purchase: who bought what from whom, and for how much.
        private void AnnounceSale(int buyerId, string buyerName, bool hidden, string sellerName, string itemName, int price, CurrencyType currency, bool won = false)
        {
            if (hidden)
                return;
            _server.ChatManager.MarketListed(buyerId, won
                ? $"{buyerName} won {itemName} at auction from {sellerName} for {price:N0} {Unit(currency)}."
                : $"{buyerName} bought {itemName} from {sellerName} for {price:N0} {Unit(currency)}.");
            Store.RecordListed(new MarketFeedEntry
            {
                Id = Store.NextId(),
                Kind = won ? "won" : "sold",
                Item = itemName,
                Price = price,
                Currency = currency == CurrencyType.Gold ? "gold" : null,
                Seller = sellerName,
                Buyer = buyerName,
                Time = Now
            });
        }

        // Whether this account is a hidden admin's (whose deals aren't announced).
        private bool HiddenAccount(int accountId)
        {
            try { return _server.Database.GetAccount(accountId)?.Hidden ?? false; }
            catch (RedisException) { return false; }
        }

        // --- listing slots ------------------------------------------------------------------

        // Buys another listing slot for fame (expectedPrice: what the window showed, 0 for any).
        public (bool Ok, string Message) BuySlot(Player player, int expectedPrice)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var acc = player.Client.Account;
            var have = Math.Max(acc.MarketSlots, 0);
            var price = SlotPrice(acc);
            if (price == 0)
                return (false, $"You have every listing slot there is: {Limit(acc)}.");
            if (expectedPrice > 0 && expectedPrice != price)
                return (false, $"Your next listing slot costs {price:N0} fame: look again.");
            if (player.CurrentFame < price)
                return (false, $"Another listing slot costs {price:N0} fame, and you have {player.CurrentFame:N0}.");
            (MarketStore.Result Result, int Fame, int Slots) r;
            try
            {
                r = Store.BuySlot(acc.AccountId, have, MaxExtraSlots, price);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: buying a slot failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was bought. Try again.");
            }
            switch (r.Result)
            {
                case MarketStore.Result.Ok:
                    acc.StoredFame(r.Fame);
                    player.CurrentFame = r.Fame;
                    acc.StoredMarketSlots(r.Slots);
                    StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> bought listing slot {r.Slots} for {price} fame");
                    return (true, $"Bought a listing slot for {price:N0} fame: you can have {Limit(acc)} listings at once.");
                case MarketStore.Result.NotEnoughFame:
                    acc.StoredFame(r.Fame);
                    player.CurrentFame = r.Fame;
                    return (false, Describe(r.Result));
                default:
                    // bought meanwhile (another window): show the new count and price
                    acc.StoredMarketSlots(r.Slots);
                    return (false, SlotPrice(acc) == 0
                        ? $"You have every listing slot there is: {Limit(acc)}."
                        : $"Your listing slots changed meanwhile: the next costs {SlotPrice(acc):N0} fame.");
            }
        }

        // --- buying, taking back, collecting ---------------------------------------------------

        // Buys a listing (expectedPrice: what the player saw, 0 for any). The item goes into the
        // inventory, or the box when it's full.
        public (bool Ok, string Message) Buy(Player player, int id, int expectedPrice)
        {
            var refusal = Refusal(player, buying: true);
            if (refusal != null)
                return (false, refusal);
            var listing = Listing(id);
            if (listing == null)
            {
                // maybe newer than our copy
                Changed();
                listing = Listing(id);
                if (listing == null)
                    return (false, Describe(MarketStore.Result.Gone));
            }
            var acc = player.Client.Account;
            if (listing.SellerId == acc.AccountId)
                return (false, Describe(MarketStore.Result.OwnListing));
            var item = ItemOf(listing.ItemType);
            if (item == null)
                return (false, "That item no longer exists.");
            var currency = Paid(listing.Currency);
            var unit = Unit(currency);
            if (listing.Auction && listing.Buyout <= 0)
                return (false, Describe(MarketStore.Result.NotForSale));
            var mine = Deals().Offers.Where(o => o.ListingId == id && o.BidderId == acc.AccountId).Sum(o => o.Amount);
            if (player.GetCurrency(currency) + mine < listing.BuyNow)
                return (false, $"You need {listing.BuyNow:N0} {unit} for that, and have {player.GetCurrency(currency):N0}.");

            var data = DataOf(listing.ItemData);
            var slot = FreeSlot(player);
            var (items, datas) = slot >= 0 ? WithSlot(player, slot, item, data) : (null, null);
            MarketStore.BuyResult r;
            try
            {
                r = Store.Buy(MarketStore.Of(acc, player.Client.Character), player.Name, id, listing.ItemType, expectedPrice, TaxPercent, GoldTaxPercent, items, datas, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: buying failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was bought. Try again.");
            }
            Changed();
            if (r.Result != MarketStore.Result.Ok)
            {
                if (r.Result == MarketStore.Result.NotEnoughFame)
                {
                    RefreshFame(player);
                    if (currency == CurrencyType.Gold)
                        return (false, "You haven't enough gold.");
                }
                return (false, Describe(r.Result));
            }
            if (currency == CurrencyType.Gold)
            {
                acc.StoredCredits(r.FameLeft);
                player.Credits = r.FameLeft;
            }
            else
            {
                acc.StoredFame(r.FameLeft);
                player.CurrentFame = r.FameLeft;
            }
            if (r.InInventory)
                SetSlot(player, slot, item, data);
            Notify(r.SellerId);
            NotifyAll(r.Touched.Where(t => t != acc.AccountId));
            AnnounceSale(player, listing, item, r.Price);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> bought {item.ObjectId} ({id}) for {r.Price} {unit} from <{listing.SellerName} {listing.SellerId}>");
            return (true, r.InInventory
                ? $"Bought {Named(item, data)} for {r.Price:N0} {unit}."
                : $"Bought {Named(item, data)} for {r.Price:N0} {unit}. Your inventory is full: it's waiting in your Marketplace box.");
        }

        // Takes one of the player's listings back, into the inventory or the box.
        public (bool Ok, string Message) Cancel(Player player, int id)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var listing = Listing(id) ?? ReadListing(id);
            if (listing == null)
                return (false, Describe(MarketStore.Result.Gone));
            var acc = player.Client.Account;
            if (listing.SellerId != acc.AccountId)
                return (false, Describe(MarketStore.Result.NotYours));
            var item = ItemOf(listing.ItemType);
            var data = DataOf(listing.ItemData);
            // one another character listed waits in the box for it (HardModeRules.MarketHolds)
            var held = HardModeRules.MarketHolds(player, listing.HardChar) != null;
            var slot = item != null && !held ? FreeSlot(player) : -1;
            var (items, datas) = slot >= 0 ? WithSlot(player, slot, item, data) : (null, null);
            (MarketStore.Result Result, bool InInventory, int[] Touched) r;
            try
            {
                r = Store.Cancel(MarketStore.Of(acc, player.Client.Character), id, items, datas, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: taking back failed: {e.Message}");
                return (false, "The Marketplace didn't answer: try again.");
            }
            Changed();
            if (r.Result != MarketStore.Result.Ok)
                return (false, Describe(r.Result));
            if (r.InInventory)
                SetSlot(player, slot, item, data);
            NotifyAll(r.Touched);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> took back {listing.ItemType:x4} ({id})");
            if (held)
                return (true, $"Took back {Name(listing)}: it's in your Marketplace box, for {(listing.HardChar != 0 ? "the Hard Mode character that listed it" : "a character that isn't Hard Mode")}.");
            return (true, r.InInventory ? $"Took back {Name(listing)}." : $"Took back {Name(listing)}: your inventory is full, so it's in your Marketplace box.");
        }

        private DbMarketData ReadListing(int id)
        {
            var json = _server.Database.Conn.HashGet(MarketStore.MarketKey, id);
            if (json.IsNullOrEmpty)
                return null;
            try { return Newtonsoft.Json.JsonConvert.DeserializeObject<DbMarketData>(json); }
            catch (Newtonsoft.Json.JsonException) { return null; }
        }

        // Takes items out of the box into the inventory: this entry, or as many as fit (boxId 0).
        public (bool Ok, string Message) Collect(Player player, int boxId)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var acc = player.Client.Account;
            var box = Store.Box(acc.AccountId).Where(e => boxId == 0 || e.Item.BoxId == boxId).ToList();
            if (box.Count == 0)
                return (false, boxId == 0 ? "Your Marketplace box is empty." : "That item has already been collected.");
            // what's another character's to collect stays
            var holds = box.Select(e => HardModeRules.MarketHolds(player, e.Item.HardChar)).ToList();
            var why = holds.FirstOrDefault(h => h != null);
            box = box.Where((_, i) => holds[i] == null).ToList();
            if (box.Count == 0)
                return (false, why);
            var took = new List<string>();
            foreach (var (entry, raw) in box)
            {
                var item = ItemOf(entry.ItemType);
                if (item == null)
                    continue;
                var slot = FreeSlot(player);
                if (slot < 0)
                    break;
                var data = DataOf(entry.ItemData);
                var (items, datas) = WithSlot(player, slot, item, data);
                MarketStore.Result r;
                try
                {
                    r = Store.Collect(MarketStore.Of(acc, player.Client.Character), raw, items, datas);
                }
                catch (RedisException e)
                {
                    StaticLogger.Instance.Error($"Marketplace: collecting failed: {e.Message}");
                    break;
                }
                if (r == MarketStore.Result.Ok)
                {
                    SetSlot(player, slot, item, data);
                    took.Add(Named(item, data));
                }
                else if (r == MarketStore.Result.NotOwner)
                    return (false, Describe(r));
            }
            if (took.Count == 0)
                return (false, "Your inventory is full: make room first.");
            var left = box.Count - took.Count;
            return (true, $"Collected {string.Join(", ", took)}." + (left > 0 ? $" {left} more wait in your box: make room for them." : ""));
        }

        // --- news ----------------------------------------------------------------------------

        // Tells the server the account plays on that its fame (or gold) and news changed.
        private void Notify(int accountId) =>
            _server.InterServerManager.Publish(Channel.Market, new MarketMsg { AccountId = accountId });

        private void NotifyAll(IEnumerable<int> accountIds)
        {
            foreach (var id in accountIds.Distinct())
                Notify(id);
        }

        private void OnMarketMsg(object sender, InterServerEventArgs<MarketMsg> e)
        {
            var id = e.Content.AccountId;
            foreach (var client in _server.ConnectionManager.Clients.Keys.Where(c => c.Player != null && c.Account?.AccountId == id).ToList())
            {
                var player = client.Player;
                player.World?.Post(() =>
                {
                    if (player.Client?.Account == null || player.World == null)
                        return;
                    RefreshFame(player);
                    TellNews(player);
                });
            }
        }

        // The fame and gold Redis holds, after a sale paid it from elsewhere.
        private void RefreshFame(Player player)
        {
            var acc = player.Client.Account;
            var both = _server.Database.Conn.HashGet(acc.Key, new RedisValue[] { "fame", "credits" });
            var fame = (int)both[0];
            acc.StoredFame(fame);
            player.CurrentFame = fame;
            var gold = (int)both[1];
            acc.StoredCredits(gold);
            player.Credits = gold;
        }

        private void TellNews(Player player)
        {
            List<MarketHistoryEntry> news;
            try { news = Store.TakeNews(player.AccountId); }
            catch (RedisException) { return; }
            foreach (var n in news)
            {
                var line = NewsLine(n);
                if (line != null)
                    player.SendInfo("<Marketplace> " + line);
            }
        }

        // What a player is told of something that happened while they weren't looking.
        private string NewsLine(MarketHistoryEntry n)
        {
            var item = Name(n.ItemType);
            var price = $"{n.Price:N0} {Unit(Paid(n.Currency))}";
            return n.Kind switch
            {
                "sold" => $"{n.Other} bought your {item} for {price}: you got {n.Net:N0} after the {(n.Tax > 0 ? n.Tax : Tax(Paid(n.Currency)))}% tax.",
                "expired" => $"Your {item} didn't sell in time: it's waiting in your Marketplace box.",
                "bought" => $"You bought {item} from {n.Other} for {price}: it's waiting in your Marketplace box.",
                "offer_in" => $"{n.Other} offered {price} for your {item}: accept or decline it on the Marketplace's Offers tab.",
                "bid_in" => $"{n.Other} bid {price} on your {item}.",
                "outbid" => $"You were outbid on {item}: your {price} came back to you.",
                "declined" => $"{n.Other} turned down your offer of {price} for {item}: it came back to you.",
                "offer_back" => $"{item} is no longer for sale: your offer of {price} came back to you.",
                "order_ended" => n.Net > 0
                    ? $"Your buy order for {item} ended: {n.Net} unfilled, {(long)n.Net * n.Price:N0} {Unit(Paid(n.Currency))} came back to you."
                    : $"Your buy order for {item} ended.",
                _ => null
            };
        }

        // A player came into the Nexus: what sold or ended while they were away, and, once a
        // sign-in, what waits in their box.
        public void OnEnterNexus(Player player)
        {
            if (player.Client?.Account == null)
                return;
            try
            {
                TellNews(player);
                var count = Store.BoxCount(player.AccountId);
                var now = DateTime.UtcNow;
                if (count > 0 && (!_reminded.TryGetValue(player.AccountId, out var at) || (now - at).TotalHours > 1))
                {
                    _reminded[player.AccountId] = now;
                    player.SendInfo($"<Marketplace> {count} item{(count == 1 ? "" : "s")} wait{(count == 1 ? "s" : "")} for you in your Marketplace box: collect {(count == 1 ? "it" : "them")} at the Market Broker.");
                }
            }
            catch (RedisException) { }
        }

        // --- expiry --------------------------------------------------------------------------

        // Ends the listings whose time is up (every minute, MarketSweeper; any world server may,
        // and only one ends each). force: all of them (/forcecleanmarket).
        public int Sweep(bool force = false)
        {
            var now = Now;
            var ended = 0;
            foreach (var l in Listings().Listings.Where(l => force || l.TimeLeft <= now))
            {
                try
                {
                    var r = Store.Expire(l.Id, now, force, TaxPercent, GoldTaxPercent);
                    if (r.Result != MarketStore.Result.Ok)
                        continue;
                    ended++;
                    Notify(l.SellerId);
                    NotifyAll(r.Touched);
                    if (r.WinnerId > 0)
                    {
                        Notify(r.WinnerId);
                        AnnounceSale(r.WinnerId, l.TopBidder ?? "?", HiddenAccount(r.WinnerId), l.SellerName, Name(l), r.Price, Paid(l.Currency), won: true);
                        StaticLogger.Instance.Info($"Marketplace: auction {l.Id} ({l.ItemType:x4}) won by {r.WinnerId} for {r.Price} {Unit(l.Currency)}");
                    }
                }
                catch (RedisException e)
                {
                    StaticLogger.Instance.Error($"Marketplace: expiring {l.Id} failed: {e.Message}");
                }
            }
            foreach (var o in Deals().Orders.Where(o => force || o.EndTime <= now))
            {
                try
                {
                    var r = Store.EndOrder(o.Id, 0, false, now, force);
                    if (r.Result == MarketStore.Result.Ok)
                    {
                        ended++;
                        Notify(o.BuyerId);
                    }
                }
                catch (RedisException e)
                {
                    StaticLogger.Instance.Error($"Marketplace: ending buy order {o.Id} failed: {e.Message}");
                }
            }
            if (ended > 0)
            {
                Changed();
                StaticLogger.Instance.Info($"Marketplace: {ended} listing{(ended == 1 ? "" : "s")} and buy order{(ended == 1 ? "" : "s")} ended");
            }
            return ended;
        }
    }
}
