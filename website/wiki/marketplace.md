---
title: Marketplace
nav: 35
section: Things to do
sprite: chest
eyebrow: Players selling to players
summary: The Marketplace in the Nexus: listing items from your inventory or vault for fame or gold, browsing and buying, offers, auctions and buy orders, checking what items sell for, the market square's stalls, the taxes and limits, and your box and history.
blurb: Buy from and sell to other players for fame or gold.
image: marketplace
image_alt: The Marketplace: browse what players are selling, filter by kind and tier, or sell your own.
---
> **In short:**
> - Players sell items to each other for fame or gold, even while the seller is offline.
> - Type `/market` to go to the **Market Broker** in the Nexus and open it.
> - Search, filter by kind and tier, then **Buy** and **Confirm**, make an **Offer**, or **Bid** on auctions. Sell from the **Sell** tab or with `/sell`.
> - Want something nobody is selling? Post a **buy order** on the **Wanted** tab.
> - The Sell tab's **price check** shows what an item sold for, what didn't sell, and its average price.

The **Marketplace** is where players sell items to each other for fame or gold. You list an item
at your price; anyone can buy it, even while you're offline, and the fame (or gold) is yours the
moment it sells.

## Finding it

Cross the wooden bridge west from the Nexus spawn to the market island; the **market square** is
just over it, two rows of stalls round a courtyard. The **Market Broker** strolls about the courtyard, and greets you with how much is for sale (or how many of your items are) as you come by: stand by it and press **View** (or <kbd>0</kbd>) to open the Marketplace window. `/market`
takes you to the Broker from anywhere.

Either side of the square, two pavilions of **stalls** show what players are selling, the newest
first. Walk onto a stall to see its item, its price and how long it has left, and buy it there as
you would at a shop. With more listings than stalls, the stalls take turns every 30 seconds; the
window always has them all.

The Marketplace works in the Nexus. Guests can't use it until they register.

## Buying

The window's **Browse** tab lists everything for sale:

- **Search** by an item's name or a seller's name.
- **Filter** by kind (weapons, abilities, armor, rings, other) and by tier (UT, T12 and up, T8 to
  T11, T7 and below), and by sale: **Auctions** or **Fixed price** only (click the lit one again
  for both).
- **Equipable** shows only gear the character you're playing can wear (its weapon, ability, armor
  and ring); click it again for everything.
- **Sort** by newest, cheapest, dearest, or ending soon.
- Hover over an item for its full tooltip, imprints included.

Each listing shows its price in fame or in gold (in gold's colour), and the item's **average**
sale price when it has sold before. Click **Buy**, then
**Confirm**. The price comes off your fame, or your gold for a listing in gold, and the item goes
into your inventory. If your inventory is full, it waits in your **box** (below), so a purchase is never
lost. If someone else bought it first, or its seller took it back, the window says so and you pay
nothing.

## Offers

Think a price is too high? Click **Offer** on a listing, type how much you'd pay (less than the
asking price) and **Send offer**. The fame or gold is **held** at once, so the seller knows you can
pay, and the seller hears of it. They can **Accept** it on their **Offers** tab (it's sold to
you at your price, and waits in your box) or **Decline** it. Your offer comes back to you when it's
turned down, when you **Take back** it, or when the item is bought by someone else, taken back or
ends unsold.

A seller can untick **Accept offers** when listing, and that listing shows **No offers**. You can
have **{{v:market_max_offers}} offers and bids** out at once; the **Offers** tab lists yours and
those on your listings.

## Auctions

Some listings are **auctions**, marked with a gold **Auction** tag (the **Auctions** filter shows
only them). They show the top bid so far
(or the starting bid) and how many bids there have been. **Click an auction's row** to see who's
bidding: each bid, newest first, with who made it, how much and when; the top one is marked. Click
the row again, its **×** or <kbd>Esc</kbd> to close it. Click **Bid**: the window fills in the
least you can bid, each bid at least **{{v:market_bid_step}}%** above the last. Your bid is held;
if someone outbids you, it comes back to you at once and you're told. When the auction ends,
**the highest bid wins**: the item goes to the winner's box and the seller is paid. A bid in an
auction's last {{v:market_snipe_minutes}} minutes pushes its end out to
{{v:market_snipe_minutes}} minutes away, so everyone can answer it. Every bid is announced: a
**Marketplace** line in chat and the Discord server's **#marketplace** channel say who bid how
much on what.

Some auctions have a **buy-now price**: **Buy now** takes the item at that price straight away,
and gives the bidders their bids back. A bid stands until it's beaten: you can't take it back, and
a seller can't take back an auction someone has bid on.

## Buy orders

The **Wanted** tab lists what players want to buy: an item, how many and what they pay for each.
If you have one in your inventory or your vault, click **Sell one**, then **Confirm**: it goes to
the buyer, and the fame or gold to you, less the tax. One in your inventory is sold first; an
order you'd sell to from your vault says "yours is in your vault", and it can't be sold from there
while you're in your vault (sell it from your inventory, or once you've left). **Ones I can sell
to** shows only the orders you can fill.

To post your own, find the item by name on the right (any item that can be traded), pick it, set
the price for each (**Use it** puts in its average), how many (up to
{{v:market_max_order_qty}}) and how long. You pay for them all **up front**; each one sold to you
waits in your box, and whatever isn't bought comes back when the order ends or you **Cancel** it.
You can have **{{v:market_max_orders}} buy orders** at a time.

## Selling

On the **Sell** tab, pick where the item comes from, your **Inventory** or your **Vault** (you
needn't go there), and click it. Then:

- choose **Fame** or **Gold** beside the price, and set the **price**, up to
  {{v:market_max_price}};
- choose how long it lasts: **1, 3 or 7 days**;
- tick or untick **Accept offers**;
- click **List on the Marketplace**.

Or choose **Auction** and set a **starting bid** and, if you like, a **buy-now price**; the highest
bid when it ends wins it (**Start the auction**). With no bids, it comes back to your box.

**What to charge:** the **price check** under your items shows, for the item you picked, its last
sales and the listings of it that **didn't sell** (at the price they asked), the **average** of its
sales in fame and in gold, and the cheapest one on sale now. **Use average** or **Undercut** (one
less than the cheapest) puts that price in for you.

The item leaves your inventory or vault at once and is held by the Marketplace until it sells,
ends or you take it back. Everyone hears about it: a **Marketplace** line in chat tells every
player in the game who listed what and for how much, and the bot posts the same in the Discord
server's **#marketplace** channel. Every purchase is announced the same way, with who bought what from whom. The window shows what you'll get: the Broker keeps
**{{v:market_tax}}%** of each sale for fame and **{{v:market_gold_tax}}%** of each sale for gold as
its fee. You can have **{{v:market_limit}} listings** at a
time.

The Browse tab also shows cumulative fame and gold sales tax since tracking began. Earlier sales
aren't included.

**More listing slots:** the button beside "listings in use" on the Sell tab buys another slot for
fame (click it, then again to confirm). The first extra slot costs **{{v:market_slot_step}}
fame**, and each one after it {{v:market_slot_step}} more than the last, up to
**{{v:market_max_extra}} extra** ({{v:market_max_slots}} listings at once). Slots are for your
whole account and stay yours for good.

`/sell <slot> <price> [gold] [days]` lists from your inventory without opening the window: slots
1-8, 9-16 for the backpack, for fame, or gold with `gold` after the price, for
{{v:market_default_days}} days unless you say (1 to {{v:market_max_days}}).

Untradeable items can't be listed (their tooltips say "Untradeable").

**When it sells**, the fame or gold is added to your account straight away, whether you're online
or not.
You get a message in the chat, or when you next come to the Nexus if you were away.

## My listings, the box and the history

- **My listings** shows what you're selling, its price, what you'll get, the time left, and its
  offers or top bid. **Take back** returns an item to your inventory.
- **Offers** shows the offers on your listings, to accept or decline, and your own offers and bids.
- The **box** holds items waiting for you: bought with a full inventory, taken back with a full
  inventory, **listings that ended without selling**, auctions you won, offers accepted and items
  sold to your buy orders. Each keeps its imprints. **Collect** one,
  or **Collect all that fit**. The Nexus reminds you when something is waiting.
- The **history** lists your last 50 Marketplace events: what you listed, sold (and to whom),
  bought, took back and what ended unsold, your offers, bids and buy orders, and what came back to
  you.

## Good to know

- The price you see is the price you pay: a seller can't change a listing's price after you've
  seen it. To change your price, take the item back and list it again.
- You can't buy your own listings.
- Fame from sales counts towards your account's fame like any other.
- Gold you get from sales spends like gold from the [Gold Store](../gold.html).
