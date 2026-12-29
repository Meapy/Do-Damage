using System.Linq;
using Shared;
using WorldServer.core.market;
using WorldServer.core.worlds;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing.market;

namespace WorldServer.core.net.handlers.market
{
    // The Marketplace window (Rust client 2.3.3, market.rs): see Marketplace.

    // The listings when they changed since the version the client has, its box and its history.
    public class MarketBrowseHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.MARKET_BROWSE;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var known = rdr.ReadInt32();
            // a client that knows listings in gold says so (1); an older one sees only fame's
            var knowsGold = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 1;
            // A separate flag keeps the new totals out of replies to older gold-aware clients.
            var knowsTaxTotals = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 1;
            // and one for offers, auctions, buy orders and prices (2.6.12); an older client is never
            // sent auctions, which it would show as fixed prices
            var knowsDeals = knowsTaxTotals && rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 1;
            var player = client.Player;
            if (player == null || !client.GameServer.Marketplace.MayView(player))
                return;
            var market = client.GameServer.Marketplace;
            var (version, all) = market.Listings();
            var listings = knowsGold ? all : all.Where(l => l.Currency != Shared.resources.CurrencyType.Gold);
            if (!knowsDeals)
                listings = listings.Where(l => !l.Auction);
            var id = client.Account.AccountId;
            var history = market.Store.History(id);
            if (!knowsDeals)
                history = history.Where(h => MarketListings.Kind(h.Kind) <= 5).ToList();
            var sent = listings.Take(Marketplace.MaxSent).ToArray();
            var (offers, orders, prices) = knowsDeals ? market.Deals() : (null, null, null);
            var sentIds = knowsDeals ? sent.Select(l => l.Id).ToHashSet() : null;
            var (fameTaxRemoved, goldTaxRemoved) = knowsTaxTotals ? market.Store.TaxRemoved() : (0L, 0L);
            client.SendPacket(new MarketListings
            {
                Version = (int)version,
                Now = System.DateTime.UtcNow.ToUnixTimestamp(),
                Unchanged = known == (int)version && version >= 0,
                Tax = (byte)Marketplace.Tax(player, Shared.resources.CurrencyType.Fame),
                Limit = (byte)Marketplace.Limit(client.Account),
                SlotPrice = Marketplace.SlotPrice(client.Account),
                Listings = sent,
                Box = market.Store.Box(id).Select(b => b.Item).ToArray(),
                History = (knowsGold ? history : history.Where(h => h.Currency != Shared.resources.CurrencyType.Gold)).ToArray(),
                GoldTax = (byte)Marketplace.Tax(player, Shared.resources.CurrencyType.Gold),
                FameTaxRemoved = fameTaxRemoved,
                GoldTaxRemoved = goldTaxRemoved,
                KnowsGold = knowsGold,
                KnowsTaxTotals = knowsTaxTotals,
                KnowsDeals = knowsDeals,
                Orders = orders,
                Prices = prices,
                MyTaxes = sent.Where(l => l.SellerId == id).Select(l => (l.Id, (byte)Marketplace.Tax(l))).ToArray(),
                MyOffers = offers?.Where(o => o.BidderId == id).ToArray(),
                OffersToMe = offers?.Where(o => sentIds.Contains(o.ListingId) && sent.First(l => l.Id == o.ListingId).SellerId == id).ToArray()
            });
        }
    }

    // Lists an item: from an inventory slot, or a vault chest's slot.
    public class MarketSellHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.MARKET_SELL;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var fromVault = rdr.ReadBoolean();
            var chest = rdr.ReadInt32();
            var slot = rdr.ReadByte();
            var price = rdr.ReadInt32();
            var hours = rdr.ReadInt32();
            // the price's currency (0 gold, 1 fame), when the client sends one: fame without
            var currency = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 0
                ? Shared.resources.CurrencyType.Gold
                : Shared.resources.CurrencyType.Fame;
            // from a 2.6.12 client: an auction (1) with this buy-now price (0: none), and whether a
            // fixed price takes offers (1) or not (0)
            var auction = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 1;
            var buyout = rdr.BaseStream.Length - rdr.BaseStream.Position >= 4 ? rdr.ReadInt32() : 0;
            var noOffers = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 && rdr.ReadByte() == 0;
            var player = client.Player;
            if (player == null)
                return;
            var market = client.GameServer.Marketplace;
            var (ok, message) = fromVault
                ? market.SellFromVault(player, chest, slot, price, hours, currency, auction, buyout, noOffers)
                : market.Sell(player, slot, price, hours, currency: currency, auction: auction, buyout: buyout, noOffers: noOffers);
            MarketActHandler.Answer(client, ok, message);
        }
    }

    // 1 buys a listing (at the price the client saw), 2 takes one back, 3 collects a box item
    // (id 0: all that fit), 4 buys another listing slot (at the price the client saw; id unused).
    public class MarketActHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.MARKET_ACT;

        public const byte Buy = 1, Cancel = 2, Collect = 3, BuySlot = 4;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var action = rdr.ReadByte();
            var id = rdr.ReadInt32();
            var price = rdr.ReadInt32();
            var player = client.Player;
            if (player == null)
                return;
            var market = client.GameServer.Marketplace;
            var (ok, message) = action switch
            {
                Buy => market.Buy(player, id, price),
                Cancel => market.Cancel(player, id),
                Collect => market.Collect(player, id),
                BuySlot => market.BuySlot(player, price),
                _ => (false, "Unknown action.")
            };
            Answer(client, ok, message);
        }

        public static void Answer(Client client, bool ok, string message) => client.SendPacket(new MarketResult
        {
            Ok = ok,
            Message = message,
            Fame = client.Player?.CurrentFame ?? 0,
            Gold = client.Player?.Credits ?? 0
        });
    }

    // The deals (2.6.12): 1 offers or bids `amount` on listing `id`, 2 takes our offer `id` back,
    // 3 accepts offer `id` on our listing (at the `amount` we saw), 4 turns it down, 5 posts a buy
    // order for item type `id`, `qty` of them at `amount` each for `hours` in `currency` (0 gold,
    // 1 fame), 6 sells the item in inventory `slot` to order `id` (at the `amount` we saw), 7
    // cancels our order `id`, 8 asks for item type `id`'s last sales (answered by MARKET_PRICES),
    // 9 (2.7.1) asks for auction `id`'s bids (answered by MARKET_BIDS), 10 (2.7.3) sells the item
    // in vault chest `qty`'s `slot` to order `id` (at the `amount` we saw).
    public class MarketDealHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.MARKET_DEAL;

        public const byte Offer = 1, Withdraw = 2, Accept = 3, Decline = 4, Order = 5, Fill = 6, CancelOrder = 7, Prices = 8, Bids = 9, FillVault = 10;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var action = rdr.ReadByte();
            var id = rdr.ReadInt32();
            var amount = rdr.ReadInt32();
            var slot = rdr.ReadByte();
            var qty = rdr.ReadInt16();
            var hours = rdr.ReadInt32();
            var currency = rdr.ReadByte() == 0 ? Shared.resources.CurrencyType.Gold : Shared.resources.CurrencyType.Fame;
            var player = client.Player;
            if (player == null)
                return;
            var market = client.GameServer.Marketplace;
            if (action == Prices)
            {
                if (market.MayView(player))
                    client.SendPacket(new MarketPrices { ItemType = (ushort)id, Sales = market.Sales((ushort)id).ToArray() });
                return;
            }
            if (action == Bids)
            {
                if (market.MayView(player))
                    client.SendPacket(new MarketBids { ListingId = id, Bids = market.Bids(id).ToArray() });
                return;
            }
            var (ok, message) = action switch
            {
                Offer => market.Offer(player, id, amount),
                Withdraw => market.DropOffer(player, id, true),
                Accept => market.Accept(player, id, amount),
                Decline => market.DropOffer(player, id, false),
                Order => market.PostOrder(player, (ushort)id, amount, qty, hours, currency),
                Fill => market.FillOrder(player, id, slot, amount),
                FillVault => market.FillOrder(player, id, slot, amount, System.Math.Max(0, (int)qty)),
                CancelOrder => market.CancelOrder(player, id),
                _ => (false, "Unknown action.")
            };
            MarketActHandler.Answer(client, ok, message);
        }
    }
}
