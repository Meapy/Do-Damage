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
            var player = client.Player;
            if (player == null || !client.GameServer.Marketplace.MayView(player))
                return;
            var market = client.GameServer.Marketplace;
            var (version, all) = market.Listings();
            var listings = knowsGold ? all : all.Where(l => l.Currency != Shared.resources.CurrencyType.Gold);
            var id = client.Account.AccountId;
            var history = market.Store.History(id);
            var (fameTaxRemoved, goldTaxRemoved) = knowsTaxTotals ? market.Store.TaxRemoved() : (0L, 0L);
            client.SendPacket(new MarketListings
            {
                Version = (int)version,
                Now = System.DateTime.UtcNow.ToUnixTimestamp(),
                Unchanged = known == (int)version && version >= 0,
                Tax = Marketplace.TaxPercent,
                Limit = (byte)Marketplace.Limit(client.Account),
                SlotPrice = Marketplace.SlotPrice(client.Account),
                Listings = listings.Take(Marketplace.MaxSent).ToArray(),
                Box = market.Store.Box(id).Select(b => b.Item).ToArray(),
                History = (knowsGold ? history : history.Where(h => h.Currency != Shared.resources.CurrencyType.Gold)).ToArray(),
                GoldTax = Marketplace.GoldTaxPercent,
                FameTaxRemoved = fameTaxRemoved,
                GoldTaxRemoved = goldTaxRemoved,
                KnowsGold = knowsGold,
                KnowsTaxTotals = knowsTaxTotals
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
            var player = client.Player;
            if (player == null)
                return;
            var market = client.GameServer.Marketplace;
            var (ok, message) = fromVault
                ? market.SellFromVault(player, chest, slot, price, hours, currency)
                : market.Sell(player, slot, price, hours, currency: currency);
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
}
