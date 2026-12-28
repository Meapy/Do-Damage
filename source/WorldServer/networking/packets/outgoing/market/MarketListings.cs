using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.database.character.inventory;
using Shared.database.market;

namespace WorldServer.networking.packets.outgoing.market
{
    // The Marketplace window's contents (MARKET_LISTINGS): the listings' version and the server's
    // clock; whether the listings are as the client already has them (then none follow); the tax
    // and listing limit; then the listings, the account's box and its history; last, the next
    // listing slot's price. Each item comes with its stack count and imprints (Offensive,
    // Defensive, Misc), read from its data.
    public class MarketListings : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.MARKET_LISTINGS;

        public int Version;
        public int Now;
        public bool Unchanged;
        public byte Tax;
        public byte Limit;
        public DbMarketData[] Listings;
        public MarketBoxItem[] Box;
        public MarketHistoryEntry[] History;
        // What the account's next listing slot costs in fame, 0 when it has them all: last, so
        // older clients, which stop before it, are unaffected.
        public int SlotPrice;
        // For a client that knows listings in gold (MarketBrowse said so), after the rest: the tax
        // on a sale for gold, then each listing's and each history line's currency (0 gold, 1
        // fame), in the order they came. Newer clients can also request cumulative tax totals.
        public bool KnowsGold;
        public byte GoldTax;
        public bool KnowsTaxTotals;
        public long FameTaxRemoved;
        public long GoldTaxRemoved;
        // For a 2.6.12 client (MarketBrowse said so), after the tax totals: the limits, then with
        // the listings (when they changed) each one's auction (bool, buy-now price, top bid, top
        // bidder, bids) and whether it takes offers, the buy orders and the items' average prices; and each time our offers
        // and the offers on our listings.
        public bool KnowsDeals;
        public MarketOrder[] Orders;
        public MarketPrice[] Prices;
        public MarketOffer[] MyOffers;
        public MarketOffer[] OffersToMe;
        // The tax on each of our own listings, in percent (a Hard Mode character's is its own).
        public (int Id, byte Tax)[] MyTaxes;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Version);
            wtr.Write(Now);
            wtr.Write(Unchanged);
            wtr.Write(Tax);
            wtr.Write(Limit);
            wtr.Write((short)(Unchanged ? 0 : Listings.Length));
            if (!Unchanged)
                foreach (var l in Listings)
                {
                    wtr.Write(l.Id);
                    wtr.Write(l.ItemType);
                    wtr.Write(l.Price);
                    wtr.WriteUTF16(l.SellerName ?? "");
                    wtr.Write(l.StartTime);
                    wtr.Write(l.TimeLeft);
                    WriteData(wtr, l.ItemData);
                }
            wtr.Write((short)Box.Length);
            foreach (var b in Box)
            {
                wtr.Write(b.BoxId);
                wtr.Write(b.ItemType);
                WriteData(wtr, b.ItemData);
                wtr.Write(Why(b.Why));
                wtr.Write(b.Time);
            }
            wtr.Write((short)History.Length);
            foreach (var h in History)
            {
                wtr.Write(Kind(h.Kind));
                wtr.Write(h.ItemType);
                wtr.Write(h.Price);
                wtr.Write(h.Net);
                wtr.WriteUTF16(h.Other ?? "");
                wtr.Write(h.Time);
            }
            wtr.Write(SlotPrice);
            if (!KnowsGold)
                return;
            wtr.Write(GoldTax);
            wtr.Write((short)(Unchanged ? 0 : Listings.Length));
            if (!Unchanged)
                foreach (var l in Listings)
                    wtr.Write(Currency(l.Currency));
            wtr.Write((short)History.Length);
            foreach (var h in History)
                wtr.Write(Currency(h.Currency));
            if (!KnowsTaxTotals)
                return;
            wtr.Write(FameTaxRemoved);
            wtr.Write(GoldTaxRemoved);
            if (!KnowsDeals)
                return;
            wtr.Write((byte)WorldServer.core.market.Marketplace.MaxOffers);
            wtr.Write((byte)WorldServer.core.market.Marketplace.MaxOrders);
            wtr.Write((byte)WorldServer.core.market.Marketplace.MaxOrderQty);
            wtr.Write((byte)WorldServer.core.market.Marketplace.BidStepPercent);
            if (Unchanged)
            {
                wtr.Write((short)0);
                wtr.Write((short)0);
                wtr.Write((short)0);
            }
            else
            {
                wtr.Write((short)Listings.Length);
                foreach (var l in Listings)
                {
                    wtr.Write(l.Auction);
                    wtr.Write(l.Buyout);
                    wtr.Write(l.TopBid);
                    wtr.WriteUTF16(l.TopBidder ?? "");
                    wtr.Write((short)l.Bids);
                    wtr.Write(!l.Auction && !l.NoOffers);
                }
                var orders = Orders ?? System.Array.Empty<MarketOrder>();
                wtr.Write((short)orders.Length);
                foreach (var o in orders)
                {
                    wtr.Write(o.Id);
                    wtr.Write(o.ItemType);
                    wtr.Write(o.Price);
                    wtr.Write((byte)o.Currency);
                    wtr.Write((short)o.Qty);
                    wtr.Write((short)o.Filled);
                    wtr.WriteUTF16(o.BuyerName ?? "");
                    wtr.Write(o.EndTime);
                }
                var prices = Prices ?? System.Array.Empty<MarketPrice>();
                wtr.Write((short)prices.Length);
                foreach (var p in prices)
                {
                    wtr.Write(p.ItemType);
                    wtr.Write(p.Currency);
                    wtr.Write(p.Average);
                    wtr.Write((byte)System.Math.Min(p.Count, 255));
                    wtr.Write(p.Last);
                    wtr.Write(p.LastTime);
                }
            }
            var mine = MyOffers ?? System.Array.Empty<MarketOffer>();
            wtr.Write((short)mine.Length);
            foreach (var o in mine)
            {
                wtr.Write(o.Id);
                wtr.Write(o.ListingId);
                wtr.Write(o.Amount);
                wtr.Write(o.Time);
            }
            var tome = OffersToMe ?? System.Array.Empty<MarketOffer>();
            wtr.Write((short)tome.Length);
            foreach (var o in tome)
            {
                wtr.Write(o.Id);
                wtr.Write(o.ListingId);
                wtr.WriteUTF16(o.BidderName ?? "");
                wtr.Write(o.Amount);
                wtr.Write(o.Time);
            }
            // last, for a newer client still, the Shiny items' data (ItemData, whole): the
            // listings' (when they changed), by listing id, then the box's, by box id
            WriteShiny(wtr, Unchanged ? System.Array.Empty<(int, string)>() : Listings.Select(l => (l.Id, l.ItemData)));
            WriteShiny(wtr, Box.Select(b => (b.BoxId, b.ItemData)));
            // and, last (2.7.10), the tax on each of our listings, every time
            var taxes = MyTaxes ?? System.Array.Empty<(int, byte)>();
            wtr.Write((short)taxes.Length);
            foreach (var (id, tax) in taxes)
            {
                wtr.Write(id);
                wtr.Write(tax);
            }
        }

        private static void WriteShiny(NetworkWriter wtr, IEnumerable<(int Id, string Data)> items)
        {
            var shiny = items.Where(i => i.Data != null && i.Data.Contains("\"Shiny\":[")).ToArray();
            wtr.Write((short)shiny.Length);
            foreach (var (id, data) in shiny)
            {
                wtr.Write(id);
                wtr.WriteUTF16(data);
            }
        }

        private static byte Currency(Shared.resources.CurrencyType c) => (byte)(c == Shared.resources.CurrencyType.Gold ? 0 : 1);

        // The stack's count (0 for a single item) and the three imprints.
        private static void WriteData(NetworkWriter wtr, string json)
        {
            ItemData data = null;
            if (!string.IsNullOrEmpty(json))
                try { data = ItemData.CreateData(json); }
                catch (Newtonsoft.Json.JsonException) { }
            wtr.Write((short)(data?.Stack ?? 0));
            for (var i = 0; i < 3; i++)
                wtr.Write((byte)(data?.Imprints != null && i < data.Imprints.Length ? data.Imprints[i] : 0));
        }

        // 1 bought, 2 taken back, 3 ended
        private static byte Why(string why) => why switch { "bought" => 1, "cancelled" => 2, "expired" => 3, "death" => 4, _ => 0 };

        // 1 listed, 2 sold, 3 bought, 4 taken back, 5 ended; 2.6.12: 6 offered, 7 bid, 8 outbid,
        // 9 declined, 10 an offer back (the listing went), 11 withdrawn, 12 buy order posted (net:
        // how many), 13 buy order ended (net: how many unfilled)
        public static byte Kind(string kind) => kind switch
        {
            "listed" => 1, "sold" => 2, "bought" => 3, "cancelled" => 4, "expired" => 5,
            "offered" => 6, "bid" => 7, "outbid" => 8, "declined" => 9, "offer_back" => 10, "withdrawn" => 11,
            "ordered" => 12, "order_ended" => 13,
            _ => 0
        };
    }

    // An item's last sales, newest first (MARKET_PRICES, after MARKET_DEAL 8): its type, then each
    // sale's price, currency (0 gold, 1 fame), time, and whether it was a listing that ended
    // unsold instead (1, at its asking price).
    public class MarketPrices : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.MARKET_PRICES;

        public ushort ItemType;
        public MarketSale[] Sales;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(ItemType);
            wtr.Write((short)Sales.Length);
            foreach (var s in Sales)
            {
                wtr.Write(s.Price);
                wtr.Write((byte)s.Currency);
                wtr.Write(s.Time);
                wtr.Write((byte)s.Expired);
            }
        }
    }

    // An auction's bids, newest first (MARKET_BIDS, after MARKET_DEAL 9; 2.7.1): the listing,
    // then each bid's bidder, amount and time. Bids from before 2.7.1 weren't kept.
    public class MarketBids : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.MARKET_BIDS;

        public int ListingId;
        public MarketBid[] Bids;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(ListingId);
            wtr.Write((short)Bids.Length);
            foreach (var b in Bids)
            {
                wtr.WriteUTF16(b.Bidder ?? "");
                wtr.Write(b.Amount);
                wtr.Write(b.Time);
            }
        }
    }

    // How a Marketplace action went (MARKET_RESULT): what to tell the player, and their fame now,
    // then their gold (an older client stops before it).
    public class MarketResult : OutgoingMessage
    {
        public override MessageId MessageId => MessageId.MARKET_RESULT;

        public bool Ok;
        public string Message;
        public int Fame;
        public int Gold;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Ok);
            wtr.WriteUTF16(Message ?? "");
            wtr.Write(Fame);
            wtr.Write(Gold);
        }
    }
}
