Release 2.7.1: bids on auctions announced in game and on Discord, and an auctions filter in the Marketplace. Deploys the world server, client and Discord bot; nobody is disconnected.

## For players

### Marketplace
- **Bids are announced:** each bid on an auction is told to everyone like a listing or a sale: a Marketplace line in chat on every world server ("Some_one bid 6,000 fame on Staff of the Cosmic Whole at Tester's auction.") and the same in Discord's #marketplace. Offers below a fixed price stay private between the bidder and the seller.
- **An auctions filter:** the Browse tab's top row has **Fixed price** and **Auctions** chips on its right, showing only that kind of sale; clicking the lit one again shows both.

## Details

### Auctions filter
- **What and why:** with auctions and fixed prices mixed in one list, there was no way to see only the auctions. `market.rs` adds a sale filter (`Sale`, `Hit::Sale`, `sale_shown`, applied in `refilter`) drawn as two chips at the right of the search row, only where the server has auctions (`deals`); with an older server the filter lets everything through, as there are no chips to undo it. New translated line "Auctions" in every `app/lang/*.json` ("Fixed price" was there). Also: the sort chips now start after the "Sort" label's measured width, as in Russian ("Сортировка") the first chip covered it.
- **Files:** `client-rs/app/src/market.rs` (and a unit test), `client-rs/app/lang/*.json`, `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`.
- **Deploys:** client only. No message change; nobody is disconnected.

### Bid announcements
- **What and why:** listings, auctions, buy orders, sales and auction wins were announced, but bids weren't, so nobody heard an auction was contested. `Marketplace.Offer` now calls `AnnounceBid` after a bid on an auction goes through: a `ChatType.Market` line over the inter-server chat (skipped by anyone who ignores the bidder) and a `market.feed` entry with `kind` "bid", the bidder as `buyer`, the seller and the amount, its id fresh from `market.NextId` like a sale's. A hidden admin's bids aren't announced; offers on fixed-price listings aren't either.
- **Files:** `source/WorldServer/core/market/Marketplace.Deals.cs`, `source/Shared/database/market/MarketStore.cs` (comment), `tools/discord/dodmg.py` (`market_line` words "bid"), `tools/discord/bot.py` (the dry run's made-up bid, docstring), `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server (rolling, nobody disconnected) and the Discord bot. A bot older than this would word a "bid" entry as a new listing, so they go out together. No client or message change; Redis: nothing new beyond the feed entries.

## Checks
- Bid announcements: server solution build and the Marketplace tests; `bot.py --dry-run` shows the bid line in #marketplace.
- Auctions filter: `cargo test -p bsk-client` market and translation tests (a new test for the filter); a `--lang ru --npc MarketNPC:browse` shot on an isolated stack: both chips fit at the search row's right beside the categories, and the Sort label is whole.
