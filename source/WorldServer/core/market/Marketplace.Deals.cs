using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.objects;
using WorldServer.utils;

namespace WorldServer.core.market
{
    // The Marketplace's deals beyond buying at the asking price (2.6.12; MarketStore.Deals.cs):
    //
    // - Offers: anyone may offer less than a listing's price; the fame or gold is held, and the
    //   seller accepts (a sale at that price, the item to the bidder's box) or declines. Offers
    //   come back when declined, withdrawn, or the listing sells, ends or is taken back.
    // - Auctions: a listing with a starting bid and maybe a buy-now price. Each bid beats the top
    //   one by BidStepPercent and is held; the one outbid has theirs back. When it ends the top bid
    //   wins; a bid in its last SnipeSeconds pushes the end out.
    // - Buy orders: a player asks for up to MaxOrderQty of an item at a price each, paying it all
    //   up front; anyone with one sells it to them from their inventory or vault, and it waits in the
    //   buyer's box. What isn't bought comes back when the order ends or is cancelled.
    // - Prices: every sale is recorded; the window shows an item's last sales and their average.
    public sealed partial class Marketplace
    {
        private string Amount(int amount, CurrencyType currency) => $"{amount:N0} {Unit(currency)}";

        private void SetCurrency(Player player, CurrencyType currency, int value)
        {
            var acc = player.Client.Account;
            if (currency == CurrencyType.Gold)
            {
                acc.StoredCredits(value);
                player.Credits = value;
            }
            else
            {
                acc.StoredFame(value);
                player.CurrentFame = value;
            }
        }

        // --- offers and bids ------------------------------------------------------------------

        // An offer on a listing for less than its price, or a bid on an auction.
        public (bool Ok, string Message) Offer(Player player, int listingId, int amount)
        {
            var refusal = Refusal(player, buying: true);
            if (refusal != null)
                return (false, refusal);
            var listing = Listing(listingId);
            if (listing == null)
                return (false, Describe(MarketStore.Result.Gone));
            var acc = player.Client.Account;
            if (listing.SellerId == acc.AccountId)
                return (false, "That's your own listing.");
            var currency = Paid(listing.Currency);
            if (amount < MinPrice || amount > MaxPrice)
                return (false, $"Offer from {MinPrice} to {MaxPrice:N0} {Unit(currency)}.");
            MarketStore.DealResult r;
            try
            {
                r = Store.Offer(acc.AccountId, player.Name, listingId, amount, MaxOffers, BidStepPercent, SnipeSeconds, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: offering failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was offered. Try again.");
            }
            Changed();
            var name = Name(listing);
            switch (r.Result)
            {
                case MarketStore.Result.Ok:
                    SetCurrency(player, currency, r.Left);
                    Notify(r.Other);
                    NotifyAll(r.Touched.Where(t => t != acc.AccountId));
                    if (listing.Auction)
                        AnnounceBid(player, listing, name, amount, currency);
                    StaticLogger.Instance.Info($"Marketplace: <{player.Name} {acc.AccountId}> {(listing.Auction ? "bid" : "offered")} {amount} {Unit(currency)} on {listingId}");
                    return (true, listing.Auction
                        ? $"You bid {Amount(amount, currency)} on {name}. It's held until you're outbid, or it's yours when the auction ends."
                        : $"You offered {Amount(amount, currency)} for {name}. It's held until {listing.SellerName} answers, or you take it back.");
                case MarketStore.Result.TooLow:
                    return (false, $"Bid at least {Amount(r.Amount, currency)} on {name}.");
                case MarketStore.Result.TooHigh:
                    return (false, listing.Auction
                        ? $"That's the buy-now price or more: buy {name} now for {Amount(r.Amount, currency)} instead."
                        : $"That's the asking price or more: buy {name} for {Amount(r.Amount, currency)} instead.");
                case MarketStore.Result.NotEnoughFame:
                    RefreshFame(player);
                    return (false, $"You haven't {Amount(amount, currency)}.");
                default:
                    return (false, Describe(r.Result));
            }
        }

        // A bid on an auction, told to everyone like a listing: a Marketplace line in every world
        // server's chat and a feed entry for #marketplace. Offers on fixed-price listings stay
        // between bidder and seller; a hidden admin's bids aren't told.
        private void AnnounceBid(Player player, DbMarketData listing, string itemName, int amount, CurrencyType currency)
        {
            if (player.Client.Account.Hidden)
                return;
            _server.ChatManager.MarketListed(player.AccountId,
                $"{player.Name} bid {Amount(amount, currency)} on {itemName} at {listing.SellerName}'s auction.");
            Store.RecordListed(new MarketFeedEntry
            {
                Id = Store.NextId(),
                Kind = "bid",
                Item = itemName,
                Price = amount,
                Currency = currency == CurrencyType.Gold ? "gold" : null,
                Seller = listing.SellerName,
                Buyer = player.Name,
                Time = Now
            });
        }

        // The seller takes an offer: sold at its amount (expected: what the window showed).
        public (bool Ok, string Message) Accept(Player player, int offerId, int expected)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var offer = Deals().Offers.FirstOrDefault(o => o.Id == offerId);
            if (offer == null)
                return (false, "That offer has gone.");
            var listing = Listing(offer.ListingId);
            MarketStore.DealResult r;
            try
            {
                r = Store.Accept(player.AccountId, offerId, expected, TaxPercent, GoldTaxPercent, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: accepting failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was sold. Try again.");
            }
            Changed();
            if (r.Result == MarketStore.Result.PriceChanged)
                return (false, "That offer changed: look again.");
            if (r.Result != MarketStore.Result.Ok)
                return (false, r.Result == MarketStore.Result.Gone ? "That offer has gone." : Describe(r.Result));
            var currency = offer.Currency == 0 ? CurrencyType.Gold : CurrencyType.Fame;
            RefreshFame(player);
            Notify(r.Other);
            NotifyAll(r.Touched);
            var name = Name(offer.ItemType);
            AnnounceSale(offer.BidderId, offer.BidderName, HiddenAccount(offer.BidderId), player.Name, name, r.Amount, currency);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {player.AccountId}> accepted {offer.BidderName}'s {r.Amount} {Unit(currency)} for {offer.ItemType:x4} ({offer.ListingId})");
            return (true, $"Sold {name} to {offer.BidderName} for {Amount(r.Amount, currency)}: you got {r.Net:N0} after the {(listing != null ? Tax(listing) : Tax(currency))}% tax.");
        }

        // The seller turns an offer down, or the bidder takes theirs back.
        public (bool Ok, string Message) DropOffer(Player player, int offerId, bool byBidder)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var offer = Deals().Offers.FirstOrDefault(o => o.Id == offerId);
            MarketStore.DealResult r;
            try
            {
                r = Store.DropOffer(player.AccountId, offerId, byBidder, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: dropping an offer failed: {e.Message}");
                return (false, "The Marketplace didn't answer: try again.");
            }
            Changed();
            if (r.Result != MarketStore.Result.Ok)
                return (false, r.Result == MarketStore.Result.Gone ? "That offer has gone." : Describe(r.Result));
            var currency = offer?.Currency == 0 ? CurrencyType.Gold : CurrencyType.Fame;
            var amount = offer != null ? Amount(offer.Amount, currency) : "the offer";
            var name = offer != null ? Name(offer.ItemType) : "the item";
            if (byBidder)
            {
                SetCurrency(player, currency, r.Left);
                return (true, $"Took back your offer for {name}: {amount} came back to you.");
            }
            Notify(r.Other);
            return (true, offer != null ? $"Turned down {offer.BidderName}'s offer of {amount} for {name}." : "Turned down the offer.");
        }

        // --- buy orders -----------------------------------------------------------------------

        // Asks for `qty` of an item at `price` each, paid now.
        public (bool Ok, string Message) PostOrder(Player player, ushort itemType, int price, int qty, int hours, CurrencyType currency)
        {
            currency = Paid(currency);
            var refusal = Refusal(player, buying: true) ?? CheckPrice(price, hours, currency);
            if (refusal != null)
                return (false, refusal);
            var item = ItemOf(itemType);
            if (item == null)
                return (false, "There's no such item.");
            if (item.Untradeable)
                return (false, $"{item.DisplayName} can't be traded.");
            if (qty < 1 || qty > MaxOrderQty)
                return (false, $"Ask for 1 to {MaxOrderQty} at a time.");
            var total = (long)price * qty;
            if (total > int.MaxValue)
                return (false, "That's more than anyone can pay.");
            if (player.GetCurrency(currency) < total)
                return (false, $"That order needs {Amount((int)total, currency)} up front, and you have {player.GetCurrency(currency):N0}.");
            var now = Now;
            var order = new MarketOrder
            {
                Id = Store.NextId(),
                BuyerId = player.AccountId,
                BuyerName = player.Name,
                ItemType = itemType,
                Price = price,
                Currency = currency == CurrencyType.Gold ? 0 : 1,
                Qty = qty,
                StartTime = now,
                EndTime = now + hours * 3600
            };
            MarketStore.DealResult r;
            try
            {
                r = Store.PostOrder(order, MaxOrders);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: posting an order failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was posted. Try again.");
            }
            Changed();
            switch (r.Result)
            {
                case MarketStore.Result.Ok:
                    SetCurrency(player, currency, r.Left);
                    break;
                case MarketStore.Result.TooMany:
                    return (false, $"You have {MaxOrders} buy orders already: cancel one, or wait for one to end.");
                case MarketStore.Result.NotEnoughFame:
                    RefreshFame(player);
                    return (false, $"That order needs {Amount((int)total, currency)} up front.");
                default:
                    return (false, Describe(r.Result));
            }
            if (!player.Client.Account.Hidden)
            {
                _server.ChatManager.MarketListed(player.AccountId, qty == 1
                    ? $"{player.Name} wants to buy {item.DisplayName} for {Amount(price, currency)}."
                    : $"{player.Name} wants to buy {qty} {item.DisplayName} for {Amount(price, currency)} each.");
                Store.RecordListed(new MarketFeedEntry
                {
                    Id = Store.NextId(),
                    Kind = "wanted",
                    Item = item.DisplayName,
                    Price = price,
                    Qty = qty,
                    Currency = currency == CurrencyType.Gold ? "gold" : null,
                    Buyer = player.Name,
                    Hours = hours,
                    Time = now
                });
            }
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {player.AccountId}> wants {qty} {item.ObjectId} at {price} {Unit(currency)} ({order.Id}, {hours} h)");
            return (true, qty == 1
                ? $"Posted a buy order for {item.DisplayName} at {Amount(price, currency)}: it's held until someone sells you one."
                : $"Posted a buy order for {qty} {item.DisplayName} at {Amount(price, currency)} each: {Amount((int)total, currency)} is held until they sell.");
        }

        // Sells the item in this inventory slot to a buy order (expected: the price the window
        // showed); with a vault chest (2.7.3), the item in that chest's slot.
        public (bool Ok, string Message) FillOrder(Player player, int orderId, int slot, int expected, int chest = -1)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var order = Deals().Orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null)
                return (false, "That buy order has ended.");
            if (order.BuyerId == player.AccountId)
                return (false, "That's your own buy order.");
            if (chest >= 0)
                return FillFromVault(player, order, chest, slot, expected);
            if (!Slots(player).Contains(slot) || player.Inventory[slot]?.ObjectType != order.ItemType)
            {
                // the first slot holding one, a plain one before a Shiny
                slot = Slots(player).Where(s => player.Inventory[s]?.ObjectType == order.ItemType)
                    .OrderBy(s => player.Inventory.Data[s]?.IsShiny == true).DefaultIfEmpty(-1).First();
                if (slot < 0)
                    return (false, $"You have no {Name(order.ItemType)} in your inventory.");
            }
            if (player.Inventory.Data[slot]?.IsShiny == true)
                return (false, ShinyForOrder);
            var item = player.Inventory[slot];
            var data = player.Inventory.Data[slot];
            var why = CantList(item);
            if (why != null)
                return (false, why);
            var (items, datas) = WithSlot(player, slot, null, null);
            MarketStore.DealResult r;
            try
            {
                r = Store.FillOrder(MarketStore.Of(player.Client.Account, player.Client.Character), player.Name, orderId, item.ObjectType, data, expected,
                    items, datas, Tax(player, CurrencyType.Fame), Tax(player, CurrencyType.Gold), Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: filling an order failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was sold. Try again.");
            }
            Changed();
            if (r.Result == MarketStore.Result.PriceChanged)
                return (false, "That buy order changed: look again.");
            if (r.Result != MarketStore.Result.Ok)
                return (false, r.Result == MarketStore.Result.Gone ? "That buy order has ended." : Describe(r.Result));
            SetSlot(player, slot, null, null);
            return Sold(player, order, item, r, "");
        }

        // a buy order's price is a plain item's
        private const string ShinyForOrder = "That one is Shiny, worth more than a buy order for a plain one: list it instead.";

        // Sells a vault chest's item to a buy order, from Redis (as listing from the vault does).
        private (bool Ok, string Message) FillFromVault(Player player, MarketOrder order, int chest, int slot, int expected)
        {
            var (v, refused) = FromVault(player, chest, slot, "sell");
            if (refused != null)
                return (false, refused);
            if (v.Item?.ObjectType != order.ItemType)
                return (false, $"That isn't {Name(order.ItemType)}: look again.");
            if (v.Data?.IsShiny == true)
                return (false, ShinyForOrder);
            var why = CantList(v.Item);
            if (why != null)
                return (false, why);
            MarketStore.DealResult r;
            try
            {
                r = Store.FillOrderFromVault(player.AccountId, player.Name, order.Id, v.Item.ObjectType, v.Data, expected,
                    v.ItemsField, v.DatasField, v.Items, v.Datas, v.NewItems, v.NewDatas, Tax(player, CurrencyType.Fame), Tax(player, CurrencyType.Gold), Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: filling an order from the vault failed: {e.Message}");
                return (false, "The Marketplace didn't answer: nothing was sold. Try again.");
            }
            Changed();
            if (r.Result == MarketStore.Result.PriceChanged)
                return (false, "That buy order changed: look again.");
            if (r.Result != MarketStore.Result.Ok)
                return (false, r.Result == MarketStore.Result.Gone ? "That buy order has ended." : Describe(r.Result));
            return Sold(player, order, v.Item, r, $" from vault chest {chest}");
        }

        // A buy order filled: the seller's fame or gold, the buyer told, the sale announced.
        private (bool Ok, string Message) Sold(Player player, MarketOrder order, Item item, MarketStore.DealResult r, string from)
        {
            var currency = order.Currency == 0 ? CurrencyType.Gold : CurrencyType.Fame;
            RefreshFame(player);
            Notify(r.Other);
            AnnounceSale(order.BuyerId, order.BuyerName, HiddenAccount(order.BuyerId), player.Name, item.DisplayName, order.Price, currency);
            StaticLogger.Instance.Info($"Marketplace: <{player.Name} {player.AccountId}> sold {item.ObjectId}{from} to <{order.BuyerName} {order.BuyerId}>'s order {order.Id} for {order.Price} {Unit(currency)}");
            return (true, from == ""
                ? $"Sold {item.DisplayName} to {order.BuyerName} for {Amount(order.Price, currency)}: you got {r.Net:N0} after the {Tax(player, currency)}% tax."
                : $"Sold {item.DisplayName} from your vault to {order.BuyerName} for {Amount(order.Price, currency)}: you got {r.Net:N0} after the {Tax(player, currency)}% tax.");
        }

        public (bool Ok, string Message) CancelOrder(Player player, int orderId)
        {
            var refusal = Refusal(player);
            if (refusal != null)
                return (false, refusal);
            var order = Deals().Orders.FirstOrDefault(o => o.Id == orderId);
            MarketStore.DealResult r;
            try
            {
                r = Store.EndOrder(orderId, player.AccountId, true, Now);
            }
            catch (RedisException e)
            {
                StaticLogger.Instance.Error($"Marketplace: cancelling an order failed: {e.Message}");
                return (false, "The Marketplace didn't answer: try again.");
            }
            Changed();
            if (r.Result != MarketStore.Result.Ok)
                return (false, r.Result == MarketStore.Result.Gone ? "That buy order has ended." : Describe(r.Result));
            var currency = order?.Currency == 0 ? CurrencyType.Gold : CurrencyType.Fame;
            SetCurrency(player, currency, r.Left);
            if (order == null)
                return (true, "Cancelled your buy order.");
            var back = (order.Qty - order.Filled) * order.Price;
            return (true, $"Cancelled your buy order for {Name(order.ItemType)}: {Amount(back, currency)} came back to you.");
        }

        // --- prices ---------------------------------------------------------------------------

        // An auction's bids, newest first (who's bidding on it).
        public List<MarketBid> Bids(int listingId)
        {
            try { return Store.Bids(listingId); }
            catch (RedisException) { return new List<MarketBid>(); }
        }

        // The item's last sales, newest first (the window's price check).
        public List<MarketSale> Sales(ushort itemType)
        {
            try { return Store.Sales(itemType); }
            catch (RedisException) { return new List<MarketSale>(); }
        }
    }
}
