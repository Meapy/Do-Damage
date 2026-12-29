using Newtonsoft.Json;
using Shared.resources;

namespace Shared.database.market
{
    // A Marketplace listing, as the `market` hash holds it (MarketStore): priced in fame or,
    // since 2026-11-19, gold (Currency; every older listing says fame).
    public class DbMarketData
    {
        [JsonProperty("currency")] public CurrencyType Currency;
        [JsonProperty("marketId")] public int Id;
        [JsonProperty("itemType")] public ushort ItemType;
        // a fixed price, or an auction's starting bid
        [JsonProperty("price")] public int Price;
        [JsonProperty("sellerId")] public int SellerId;
        [JsonProperty("sellerName")] public string SellerName;
        [JsonProperty("startTime")] public int StartTime;
        // when it ends (Unix time), despite the name
        [JsonProperty("timeLeft")] public int TimeLeft;
        // the item's ItemData JSON (imprints, a stack's count), or null
        [JsonProperty("itemData")] public string ItemData;

        // Since 2.6.12: an auction (the highest bid when it ends wins), with an optional price to
        // buy it at once (Buyout, 0 for none), its highest bid so far and who made it, and how
        // many bids it has had. Older listings have none of these: fixed prices.
        [JsonProperty("auction", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Auction;
        [JsonProperty("buyout", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Buyout;
        [JsonProperty("topBid", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TopBid;
        [JsonProperty("topBidderId", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TopBidderId;
        [JsonProperty("topBidder", NullValueHandling = NullValueHandling.Ignore)] public string TopBidder;
        [JsonProperty("bids", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Bids;
        // A fixed price its seller takes no offers on (2.6.12; every older listing takes them).
        [JsonProperty("noOffers", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool NoOffers;

        // Listed by a Hard Mode character (2.7.10): its id, 0 for any other. Unsold, the item is
        // that character's alone while it lives. Tax: what the Broker keeps of the sale in percent,
        // whichever currency it's in (0: the currency's own tax).
        [JsonProperty("hardChar", DefaultValueHandling = DefaultValueHandling.Ignore)] public int HardChar;
        [JsonProperty("tax", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Tax;

        // What buying it outright costs: the price, or an auction's buy-now price (0: it can't be).
        [JsonIgnore] public int BuyNow => Auction ? Buyout : Price;
    }
}
