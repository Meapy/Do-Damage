Release 2.7.1: bids on auctions announced in game and on Discord. Deploys the world server and Discord bot; nobody is disconnected.

## For players

### Marketplace
- **Bids are announced:** each bid on an auction is told to everyone like a listing or a sale: a Marketplace line in chat on every world server ("Some_one bid 6,000 fame on Staff of the Cosmic Whole at Tester's auction.") and the same in Discord's #marketplace. Offers below a fixed price stay private between the bidder and the seller.

## Details

### Bid announcements
- **What and why:** listings, auctions, buy orders, sales and auction wins were announced, but bids weren't, so nobody heard an auction was contested. `Marketplace.Offer` now calls `AnnounceBid` after a bid on an auction goes through: a `ChatType.Market` line over the inter-server chat (skipped by anyone who ignores the bidder) and a `market.feed` entry with `kind` "bid", the bidder as `buyer`, the seller and the amount, its id fresh from `market.NextId` like a sale's. A hidden admin's bids aren't announced; offers on fixed-price listings aren't either.
- **Files:** `source/WorldServer/core/market/Marketplace.Deals.cs`, `source/Shared/database/market/MarketStore.cs` (comment), `tools/discord/dodmg.py` (`market_line` words "bid"), `tools/discord/bot.py` (the dry run's made-up bid, docstring), `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server (rolling, nobody disconnected) and the Discord bot. A bot older than this would word a "bid" entry as a new listing, so they go out together. No client or message change; Redis: nothing new beyond the feed entries.

## Checks
- Bid announcements: server solution build and the Marketplace tests; `bot.py --dry-run` shows the bid line in #marketplace.
