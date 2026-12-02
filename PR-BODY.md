Release 2.7.1: bids on auctions announced in game and on Discord, who's bidding on an auction, and an auctions filter in the Marketplace. Deploys the world server, client and Discord bot; nobody is disconnected.

## For players

### Game
- **Updated /pause and /afk mechanics.**

### Marketplace
- **Bids are announced:** each bid on an auction is told to everyone like a listing or a sale: a Marketplace line in chat on every world server ("Some_one bid 6,000 fame on Staff of the Cosmic Whole at Tester's auction.") and the same in Discord's #marketplace. Offers below a fixed price stay private between the bidder and the seller.
- **See who's bidding:** click an auction's row on the Browse tab and a panel opens at the foot of the list with its bids, newest first: who, how much and how long ago, the top bid marked and your own in green (the five newest, then how many more). It refreshes by itself when someone bids, and closes with its ×, the row again or Esc. Bids made before this release weren't kept, so an auction from before shows only its top bidder.
- **An auctions filter:** the Browse tab's top row has **Fixed price** and **Auctions** chips on its right, showing only that kind of sale; clicking the lit one again shows both.

## Details

### Who's bidding
- **What and why:** an auction kept only its top bid (`market.offer`, the outbid ones refunded and deleted), so nobody could see who was bidding. The bid script (`MarketStore.Deals.cs`, `OfferScript`) now also pushes each auction bid onto `market.bids.<listing>` (JSON `{b, a, t}`: bidder, amount, time; newest first, the last 50, expiring 14 days after the last bid), atomically with the bid. `MarketDeal` action 9 asks for an auction's bids, answered by the new message `MARKET_BIDS` (180: listing id, then each bid's name, amount and time). The Rust client (`market.rs`) makes an auction's row clickable outside its buttons (`Hit::Bids`), asks when the panel opens and again whenever the listing's bid count changes, and draws the panel above the bid bar. With no kept bids but a top bid (an auction from before this release) it names the top bidder from the listing.
- **Files:** `source/Shared/database/market/MarketStore.Deals.cs`, `source/WorldServer/core/market/Marketplace.Deals.cs`, `source/WorldServer/core/net/handlers/market/MarketHandlers.cs`, `source/WorldServer/networking/packets/outgoing/market/MarketListings.cs` (`MarketBids`), `source/WorldServer/networking/packets/MessageIds.cs`, `source/Tests/MarketDealsTests.cs`; `client-rs/crates/proto/src/{data,messages,tests}.rs`, `client-rs/app/src/{market,game}.rs`, `client-rs/app/lang/*.json` (six new lines); `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server and client together (a new message). A new client on a 2.7.0 world server gets "Unknown action." when it opens the panel; an old client never asks. Rolling deploy, nobody disconnected. Redis: new `market.bids.<listing>` lists, nothing migrated.

### Auctions filter
- **What and why:** with auctions and fixed prices mixed in one list, there was no way to see only the auctions. `market.rs` adds a sale filter (`Sale`, `Hit::Sale`, `sale_shown`, applied in `refilter`) drawn as two chips at the right of the search row, only where the server has auctions (`deals`); with an older server the filter lets everything through, as there are no chips to undo it. New translated line "Auctions" in every `app/lang/*.json` ("Fixed price" was there). Also: the sort chips now start after the "Sort" label's measured width, as in Russian ("Сортировка") the first chip covered it.
- **Files:** `client-rs/app/src/market.rs` (and a unit test), `client-rs/app/lang/*.json`, `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`.
- **Deploys:** client only. No message change; nobody is disconnected.

### Bid announcements
- **What and why:** listings, auctions, buy orders, sales and auction wins were announced, but bids weren't, so nobody heard an auction was contested. `Marketplace.Offer` now calls `AnnounceBid` after a bid on an auction goes through: a `ChatType.Market` line over the inter-server chat (skipped by anyone who ignores the bidder) and a `market.feed` entry with `kind` "bid", the bidder as `buyer`, the seller and the amount, its id fresh from `market.NextId` like a sale's. A hidden admin's bids aren't announced; offers on fixed-price listings aren't either.
- **Files:** `source/WorldServer/core/market/Marketplace.Deals.cs`, `source/Shared/database/market/MarketStore.cs` (comment), `tools/discord/dodmg.py` (`market_line` words "bid"), `tools/discord/bot.py` (the dry run's made-up bid, docstring), `client-rs/CHANGELOG.md`, `website/wiki/marketplace.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server (rolling, nobody disconnected) and the Discord bot. A bot older than this would word a "bid" entry as a new listing, so they go out together. No client or message change; Redis: nothing new beyond the feed entries.

### /pause and /afk
- **What and why:** pausing made players untouchable with monsters still close (the check reached 6 tiles for /pause, 8 for /afk), and it worked in the Black Between. `DoomedPause` now refuses both with an enemy within 10 tiles (`RADIUS`; not checked in the Nexus, whose garden XP Ducks are harmless enemies that would otherwise block the spawn), and in the Black Between always refuses: the Mysterious One appears beside the player (`Mysterious One Apparition`, 0x8D4F: his look, no `<Enemy/>`, invulnerable, flashes and is gone after 3.5 s; one at a time per player), the player is paralysed 2 s, and he says "<name> attempted to take privileges in my realm that he did not have" to the world (chat and a bubble over him). Unpausing is unchanged; the Arena still refuses as before. Admin `/god` and `/hide` aren't touched.
- **Files:** `source/WorldServer/core/commands/doomed/DoomedEconomyCommands.cs`, `source/WorldServer/logic/db/BehaviorDb.BlackBetween.cs`, `tools/build_black_between.py` (rerun: `BlackBetweenObjects.xml` server and client copies, `tools/black_between/types.json`; the sheets and map came out unchanged), `tools/build_wiki.py` (the /afk line), `client-rs/CHANGELOG.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server and client (the new object's XML). Rolling, nobody disconnected. No Redis change. An older client doesn't draw the apparition but shows the line.

## Checks
- /pause and /afk: world server build, `dotnet test source/Tests` (603 passed). On an isolated stack the bot's `/pause` paused and resumed in the Nexus, was refused in the Godlands ("Not safe to pause: enemies are nearby."), and in the Black Between `/pause` and `/afk` were both refused with the Mysterious One's line in chat; no errors in the world log. The apparition and the paralysis weren't seen on screen (the bot only logs chat).
- Bid announcements: server solution build and the Marketplace tests; `bot.py --dry-run` shows the bid line in #marketplace.
- Auctions filter: `cargo test -p bsk-client` market and translation tests (a new test for the filter); a `--lang ru --npc MarketNPC:browse` shot on an isolated stack: both chips fit at the search row's right beside the categories, and the Sort label is whole.
- Who's bidding: a server test (`AnAuctionKeepsEveryBidForWhosBiddingButAnOfferIsntOne`: every bid kept newest first with its expiry, none for a too-low bid or an offer), a golden-bytes test for `MarketBids`, and a client test for opening, asking, asking again after a new bid and closing. On an isolated stack with a seeded auction (7 bids in `market.bids.<listing>`) the Browse tab shows it with its bids; the panel itself wasn't seen in game, as the Marketplace window doesn't take the client's scripted mouse (noted in client-rs/AGENTS.md).
