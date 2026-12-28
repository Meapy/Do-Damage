//! The Marketplace window, opened at the Market Broker in the Nexus's market square
//! (`MarketNPC`): players sell items to each other for fame or gold (`Marketplace.cs` on the
//! server).
//!
//! - Browse: every listing, searched by name, filtered by kind (weapons, abilities...) and
//!   tier, sorted by newest, price or time left; an item's tooltip on hover; Buy asks once more
//!   before it buys. With a 2.6.12 server: an offer below the price on any listing, bids on
//!   auctions (and Buy now at their buy-now price), and each item's average sale price.
//! - Wanted: everyone's buy orders, each sold to from the inventory (else the vault) in two clicks, and a form to
//!   post one (any tradeable item, found by name, so many at a price each, paid up front).
//! - Sell: pick an item from the inventory or the vault, set a price (or an auction's starting
//!   bid and buy-now price) and how long it lasts (1, 3 or 7 days); the window shows what you get
//!   after the tax, and a price check: what the item last sold for, its average and the
//!   cheapest listed now.
//! - My listings, with a button to take each back (and, on the Sell tab, more listing slots
//!   bought for fame, asking once more first); Offers: those on our listings to accept or turn
//!   down, and ours to take back; the Box, where bought, won, taken-back and unsold items wait
//!   (imprints and all); and the History.
//!
//! The window asks for everything when it opens and every few seconds while open
//! (`MarketBrowse`); the server sends the listings, orders and prices only when they changed (by
//! version), and the box, history and offers each time (`MarketListings`). Each action is answered
//! by `MarketResult`, shown at the foot of the window; an item's last sales by `MarketPrices`.

use crate::forge::Category;
use crate::hud::{Layout, SlotKind, Ui};
use crate::i18n::{mark, tf, tn, tr};
use crate::theme::{self, color, Kind};
use bsk_data::{GameData, ObjectClass};
use bsk_proto::{
    MarketAuction, MarketBoxItem, MarketHistory, MarketListing, MarketListings, MarketMyOffer, MarketOfferIn, MarketOrder, MarketPrice, MarketPrices, MarketResult,
    MarketSale, VaultContents, MarketBid, MarketBids,
};
use bsk_world::GameObj;
use std::collections::HashMap;
use winit::keyboard::KeyCode;

/// What the window asks of the server.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Act {
    /// The listings if they changed since this version, the box and the history.
    Browse(i32),
    /// List an item, for gold or fame; an auction from `price`, with `buyout` to buy it now (0: none);
    /// a fixed price taking offers or not. `deals`: the server has auctions and offers (else the
    /// last three aren't sent).
    Sell { from_vault: bool, chest: i32, slot: u8, price: i32, hours: i32, gold: bool, auction: bool, buyout: i32, offers: bool, deals: bool },
    /// Buy this listing at the price we saw (an auction's buy-now price).
    Buy(i32, i32),
    Cancel(i32),
    /// Collect a box item (0: all that fit).
    Collect(i32),
    /// The vault's contents (`VaultContentsRequest`), for selling from it.
    Vault,
    /// Buy another listing slot at the price we saw.
    BuySlot(i32),
    /// Offer (or bid on an auction) this much on a listing.
    Offer(i32, i32),
    /// Take our offer back.
    Withdraw(i32),
    /// Accept an offer on our listing, at the amount we saw.
    Accept(i32, i32),
    /// Turn an offer down.
    Decline(i32),
    /// Post a buy order: so many of an item at a price each, for so long.
    Order { item: u16, price: i32, qty: i16, hours: i32, gold: bool },
    /// Sell this inventory slot's (or vault chest slot's) item to a buy order, at the price we saw.
    Fill(i32, Pick, i32),
    CancelOrder(i32),
    /// An item's last sales (`MarketPrices`).
    Prices(u16),
    /// An auction's bids (`MarketBids`).
    Bids(i32),
}

/// What the server said.
#[derive(Clone, Debug)]
pub enum Event {
    Listings(MarketListings),
    Result(MarketResult),
    Prices(MarketPrices),
    Bids(MarketBids),
}

/// Bids the bids panel shows at once; the rest are counted.
const BIDS_SHOWN: usize = 5;

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Tab {
    #[default]
    Browse,
    Wanted,
    Sell,
    Mine,
    Offers,
    Box,
    History,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Sort {
    #[default]
    Newest,
    Cheapest,
    Dearest,
    EndingSoon,
}

const SORTS: [(Sort, &str); 4] = [(Sort::Newest, mark("Newest")), (Sort::Cheapest, mark("Cheapest")), (Sort::Dearest, mark("Dearest")), (Sort::EndingSoon, mark("Ending soon"))];

/// The tier filter: untiered gear (UT and set pieces), or a band of tiers.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Tier {
    #[default]
    Any,
    Untiered,
    High,
    Mid,
    Low,
}

const TIERS: [(Tier, &str); 5] = [(Tier::Any, mark("Any tier")), (Tier::Untiered, "UT"), (Tier::High, "T12+"), (Tier::Mid, "T8-11"), (Tier::Low, mark("T7 and below"))];

/// The sale filter: only fixed prices, or only auctions (none lit: both).
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Sale {
    #[default]
    Any,
    Fixed,
    Auction,
}

const SALES: [(Sale, &str); 2] = [(Sale::Fixed, mark("Fixed price")), (Sale::Auction, mark("Auctions"))];

const CATEGORIES: [(Category, &str); 6] = [
    (Category::All, mark("All")),
    (Category::Weapons, mark("Weapons")),
    (Category::Abilities, mark("Abilities")),
    (Category::Armor, mark("Armor")),
    (Category::Rings, mark("Rings")),
    (Category::Other, mark("Other")),
];

/// How long a listing or buy order lasts: the server takes 1 hour to 7 days.
const DAYS: [u8; 3] = [1, 3, 7];
/// How many a buy order may ask for (up to the server's most).
const QTYS: [u8; 6] = [1, 2, 3, 5, 10, 20];
/// How often the open window asks again, and how long it waits for a first answer before
/// taking it that the server doesn't know the Marketplace's messages (an older one).
const REFRESH: i32 = 3000;
const NO_ANSWER: i32 = 5000;
/// How long a Buy waits for its second click.
const CONFIRM_MS: i32 = 3000;
/// `FAME_STAT`: the account's fame; `CREDITS_STAT`: its gold.
const FAME_STAT: u8 = 39;
const CREDITS_STAT: u8 = 35;
/// Items a buy order's search shows at once.
const FOUND: usize = 8;

/// An item that can be listed: an inventory slot, or a vault chest's slot.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Pick {
    Inv(u8),
    Vault(i32, u8),
}

/// What a click asks to confirm with a second one.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Confirm {
    Buy(i32),
    Slot,
    Fill(i32),
    Accept(i32),
}

/// Where typing goes.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Focus {
    #[default]
    Search,
    Price,
    Buyout,
    Offer,
    OrderSearch,
    OrderPrice,
}

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Tab(Tab),
    Close,
    Focus(Focus),
    Category(Category),
    Tier(Tier),
    /// Show only what our class can wear; again, everything.
    Equipable,
    /// Show only Shiny items; again, everything.
    Shiny,
    /// Show only this kind of sale; again, both.
    Sale(Sale),
    Sort(Sort),
    Buy(i32),
    Cancel(i32),
    Collect(i32),
    CollectAll,
    Source(bool),
    Pick(Pick),
    Days(u8),
    /// Sell for gold (true) or fame.
    Currency(bool),
    /// Sell at auction (true) or a fixed price.
    Auction(bool),
    /// A fixed price takes offers, or not.
    TakeOffers,
    List,
    BuySlot,
    /// Open the offer (or bid) bar on a listing; send it; close it.
    Offer(i32),
    SendOffer,
    CloseOffer,
    /// Show who's bidding on an auction (its row); close that panel.
    Bids(i32),
    CloseBids,
    Withdraw(i32),
    Accept(i32),
    Decline(i32),
    /// A buy order: the item, how many, how long, in gold (true) or fame, post it.
    OrderPick(u16),
    OrderQty(u8),
    OrderDays(u8),
    OrderCurrency(bool),
    PostOrder,
    /// Sell to a buy order from this inventory or vault slot; cancel our own.
    Fill(i32, Pick),
    CancelOrder(i32),
    /// Show only the buy orders we can sell to.
    Fillable,
    /// The price check's suggestions: put this price (in gold, true, or fame) in the Sell tab's
    /// price, or the buy order's.
    SetPrice(i32, bool),
    SetOrderPrice(i32, bool),
    Up,
    Down,
}

/// The Marketplace window.
#[derive(Default)]
pub struct Market {
    pub open: bool,
    tab: Tab,
    query: String,
    focus: Focus,
    listings: Vec<MarketListing>,
    version: i32,
    /// The server's clock less ours (seconds), for the time left.
    offset: i64,
    tax: u8,
    /// The tax on a sale for gold; 0 from a server that has only fame.
    gold_tax: u8,
    /// The tax on each of our own listings, where the server says (a Hard Mode character's is its
    /// own, whoever we play now).
    taxes: HashMap<i32, i32>,
    /// Whether the character we play is Hard Mode: it sells only what it sealed itself out of the vault.
    hard: bool,
    /// Cumulative taxes withheld by the Marketplace, if the server supports them.
    fame_tax_removed: Option<i64>,
    gold_tax_removed: Option<i64>,
    /// The listings priced in gold, and which history lines were.
    gold: std::collections::HashSet<i32>,
    history_gold: Vec<bool>,
    /// Selling for gold rather than fame, at auction rather than a fixed price; the buy-now price.
    sell_gold: bool,
    sell_auction: bool,
    buyout: String,
    /// A fixed price takes no offers (the box unticked).
    sell_no_offers: bool,
    limit: u8,
    /// What our next listing slot costs, 0 when we have them all or the server doesn't sell them.
    slot_price: i32,
    boxed: Vec<MarketBoxItem>,
    history: Vec<MarketHistory>,
    /// The server has offers, auctions, buy orders and prices (2.6.12), and its limits.
    deals: bool,
    max_offers: u8,
    max_orders: u8,
    max_order_qty: u8,
    bid_step: u8,
    /// The listings that are auctions, by id; the fixed prices that take no offers.
    auctions: HashMap<i32, MarketAuction>,
    no_offers: std::collections::HashSet<i32>,
    orders: Vec<MarketOrder>,
    /// Each item's average price, in gold (true) or fame.
    prices: HashMap<(u16, bool), MarketPrice>,
    my_offers: Vec<MarketMyOffer>,
    offers_in: Vec<MarketOfferIn>,
    /// An item's last sales as the server sent them; the item the window wants them for and the
    /// one last asked about.
    sales: Option<(u16, Vec<MarketSale>)>,
    want_sales: Option<u16>,
    asked_sales: Option<u16>,
    /// The offer (or bid) bar: the listing and the amount typed.
    offering: Option<i32>,
    offer: String,
    /// The bids panel: the auction it's open on, its bids as the server last sent them, and
    /// the auction and bid count we last asked at (a new bid asks again).
    bids_for: Option<i32>,
    bids: Option<(i32, Vec<MarketBid>)>,
    bids_asked: Option<(i32, i16)>,
    /// The buy order being written: the search, the item, its price, how many, how long, in gold.
    order_query: String,
    order_item: Option<u16>,
    order_price: String,
    order_qty: u8,
    order_days: u8,
    order_gold: bool,
    fillable_only: bool,
    /// Every tradeable item (type, lower-case name), by name: a buy order's search.
    catalog: Vec<(u16, String)>,
    loaded: bool,
    /// Just opened: ask on the next tick.
    fresh: bool,
    /// When we last asked, and whether that's still unanswered.
    asked: i32,
    waiting: bool,
    unsupported: bool,
    category: Category,
    tier: Tier,
    /// Only what our class can wear, and the slot types its equipment slots take.
    equipable: bool,
    /// Only Shiny items (`crate::shiny`; its chip shows while one is for sale).
    only_shiny: bool,
    /// The Shiny items' data (`ItemData` JSON): the listings' by id, our box's by its ids, and the
    /// vault's by chest and slot.
    shiny: HashMap<i32, String>,
    shiny_box: HashMap<i32, String>,
    shiny_vault: HashMap<(i32, u8), String>,
    equip_slots: Vec<i32>,
    sale: Sale,
    sort: Sort,
    kinds: HashMap<i32, Category>,
    /// The listings that pass the search and filters, sorted (indices into `listings`); redone
    /// when `dirty`.
    shown: Vec<usize>,
    dirty: bool,
    /// The first row of the list drawn, and how many fit.
    row: usize,
    rows: usize,
    /// A click awaiting its second, and when.
    confirm: Option<(Confirm, i32)>,
    /// Selling: from the vault (else the inventory), the vault's items as the server sent them
    /// (chest, slot, item, imprints), whether we asked for them, the item picked, the price and
    /// the days.
    from_vault: bool,
    vault: Vec<(i32, u8, i32, [u32; 4])>,
    vault_asked: bool,
    pick: Option<(Pick, i32)>,
    price: String,
    days: u8,
    /// Our name, to tell our own listings apart.
    me: String,
    message: Option<(String, bool)>,
    rect: Option<[f32; 4]>,
    hits: Vec<(Hit, [f32; 4])>,
    hover: Option<(i32, [u32; 4], String, String)>,
    now: i32,
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

fn unix_now() -> i64 {
    web_time::SystemTime::now().duration_since(web_time::UNIX_EPOCH).map_or(0, |d| d.as_secs() as i64)
}

/// An amount of gold or fame, as the prices show it: "12,500 fame".
fn amount(n: i32, gold: bool) -> String {
    if gold { tn!(n, "{n} gold|{n} gold", n = fame(n)) } else { tn!(n, "{n} fame|{n} fame", n = fame(n)) }
}

/// A fame amount with thousands separated: 12,500.
pub fn fame(n: i32) -> String {
    format_amount(i64::from(n))
}

/// A cumulative Marketplace total, which can exceed the range of an account balance.
fn fame64(n: i64) -> String {
    format_amount(n)
}

fn format_amount(n: i64) -> String {
    let digits = n.unsigned_abs().to_string();
    let mut out = String::new();
    let sep = crate::i18n::current().thousands;
    for (i, c) in digits.chars().enumerate() {
        if i > 0 && (digits.len() - i).is_multiple_of(3) {
            out.push_str(sep);
        }
        out.push(c);
    }
    if n < 0 {
        format!("-{out}")
    } else {
        out
    }
}

/// Time left as players read it: "2d 4h", "5h 20m", "12m", "ended".
fn left(seconds: i64) -> String {
    if seconds <= 0 {
        tr("ended").into()
    } else if seconds >= 86400 {
        tf!("{d}d {h}h", d = seconds / 86400, h = seconds % 86400 / 3600)
    } else if seconds >= 3600 {
        tf!("{h}h {m}m", h = seconds / 3600, m = seconds % 3600 / 60)
    } else {
        tf!("{m}m", m = (seconds / 60).max(1))
    }
}

/// How long ago, as the history shows it.
fn ago(seconds: i64) -> String {
    if seconds < 60 {
        tr("just now").into()
    } else if seconds < 3600 {
        tf!("{n} min ago", n = seconds / 60)
    } else if seconds < 86400 {
        tf!("{n} h ago", n = seconds / 3600)
    } else {
        tn!(seconds / 86400, "{n} day ago|{n} days ago")
    }
}

/// An item's tier as the list shows it: "T12", "UT", or nothing for the rest.
fn tier_label(data: &GameData, item: i32) -> String {
    let Some(d) = data.objects.get(&(item as u16)) else { return String::new() };
    if let Some(t) = d.xml.text_of("Tier") {
        return format!("T{}", t.trim());
    }
    let slot = d.xml.int("SlotType", 0);
    if slot != 0 && slot != 10 && !d.xml.has("Consumable") {
        return "UT".into();
    }
    String::new()
}

fn name_of(data: &GameData, item: i32) -> String {
    data.objects.get(&(item as u16)).map_or_else(|| tr("Unknown item").into(), |d| d.display_id.clone())
}

/// Digits typed into an amount: no leading zero, at most 8.
fn type_amount(field: &mut String, c: char) {
    if c.is_ascii_digit() && field.len() < 8 && !(field.is_empty() && c == '0') {
        field.push(c);
    }
}

/// The smallest bid an auction takes now: its starting bid, or the top bid and `step`% more.
fn min_bid(price: i32, top: i32, step: u8) -> i32 {
    if top <= 0 {
        price
    } else {
        top + ((i64::from(top) * i64::from(step) / 100).max(1) as i32)
    }
}

impl Market {
    /// A new world: the search starts empty.
    pub fn clear_search(&mut self) {
        if !self.query.is_empty() {
            self.query.clear();
            self.dirty = true;
            self.row = 0;
        }
    }

    /// Opens the window; the next tick asks for the listings.
    pub fn show(&mut self, data: &GameData) {
        self.open = true;
        self.message = None;
        self.confirm = None;
        self.offering = None;
        self.bids_for = None;
        self.focus = self.default_focus();
        if self.kinds.is_empty() {
            self.kinds = crate::forge::slot_categories(data);
        }
        if self.days == 0 {
            self.days = 3;
        }
        if self.order_days == 0 {
            self.order_days = 3;
        }
        if self.order_qty == 0 {
            self.order_qty = 1;
        }
        self.fresh = !self.unsupported;
    }

    /// Opens at a tab by name (`--npc MarketNPC:<tab>`): browse, wanted, sell, mine, offers,
    /// box or history.
    pub fn open_tab(&mut self, name: &str) {
        self.tab = match name {
            "wanted" => Tab::Wanted,
            "sell" => Tab::Sell,
            "mine" => Tab::Mine,
            "offers" => Tab::Offers,
            "box" => Tab::Box,
            "history" => Tab::History,
            _ => Tab::Browse,
        };
        self.focus = self.default_focus();
    }

    /// Where typing goes when a tab opens.
    fn default_focus(&self) -> Focus {
        match self.tab {
            Tab::Sell => Focus::Price,
            Tab::Wanted => Focus::OrderSearch,
            _ => Focus::Search,
        }
    }

    fn ask(&mut self, now: i32, again: bool) -> Vec<Act> {
        self.asked = now;
        if !again {
            self.waiting = true;
        }
        vec![Act::Browse(if self.loaded { self.version } else { -1 })]
    }

    /// Asks again every few seconds while open; gives up on a server that never answers.
    pub fn tick(&mut self, now: i32) -> Vec<Act> {
        self.now = now;
        if let Some((_, at)) = self.confirm {
            if now - at > CONFIRM_MS {
                self.confirm = None;
            }
        }
        if !self.open || self.unsupported {
            return Vec::new();
        }
        if std::mem::take(&mut self.fresh) {
            let mut acts = self.ask(now, false);
            if self.uses_vault() {
                self.vault_asked = true;
                acts.push(Act::Vault);
            }
            return acts;
        }
        if self.waiting && now - self.asked > NO_ANSWER {
            self.waiting = false;
            if !self.loaded {
                self.unsupported = true;
                self.message = Some((tr("This server's Marketplace is out of date: it can't be used from here.").into(), true));
            }
            return Vec::new();
        }
        // a price check for the item picked
        if self.deals && self.want_sales.is_some() && self.want_sales != self.asked_sales {
            self.asked_sales = self.want_sales;
            return vec![Act::Prices(self.want_sales.unwrap_or(0))];
        }
        // the bids panel's auction: asked when it opens and again after each new bid
        if let Some(id) = self.bids_for.filter(|_| self.deals) {
            let count = self.auctions.get(&id).map_or(0, |a| a.bids);
            if self.bids_asked != Some((id, count)) {
                self.bids_asked = Some((id, count));
                return vec![Act::Bids(id)];
            }
        }
        if now - self.asked > REFRESH {
            return self.ask(now, true);
        }
        Vec::new()
    }

    /// Whether `--type` goes in now: into the price, once on the Sell tab.
    pub fn takes_typing(&self) -> bool {
        self.loaded && self.tab == Tab::Sell
    }

    /// Whether the tab shown sells from the vault: the Sell tab set to it, or the Wanted tab
    /// (a buy order is sold to from the inventory, else the vault).
    fn uses_vault(&self) -> bool {
        (self.tab == Tab::Sell && self.from_vault) || (self.tab == Tab::Wanted && self.deals)
    }

    /// Whether the window wants the vault's contents (selling from the vault).
    pub fn wants_vault(&self) -> bool {
        self.open && self.vault_asked
    }

    pub fn vault_contents(&mut self, v: VaultContents) {
        self.vault_asked = false;
        // what a living Hard Mode character sealed is its own to sell, and all it may sell from there
        let own: Vec<(u16, u8)> =
            v.seals.iter().flat_map(|s| s.iter()).zip(v.own.iter().flat_map(|o| o.iter())).filter(|(_, &own)| own).map(|(s, _)| (s.chest, s.slot)).collect();
        let sealed = |chest: u16, slot: u8| v.seals.iter().flat_map(|s| s.iter()).any(|s| s.alive && s.chest == chest && s.slot == slot);
        let hard = self.hard;
        let locked = |chest: u16, slot: u8| if hard { !own.contains(&(chest, slot)) } else { sealed(chest, slot) };
        self.shiny_vault = v.shiny.iter().flat_map(|s| s.iter()).map(|s| ((s.chest as i32, s.slot), s.data.clone())).collect();
        self.vault = v
            .items
            .0
            .iter()
            .filter(|g| (g.chest as usize) < v.chests.len() && !v.chests[g.chest as usize].gift && !locked(g.chest, g.slot))
            .map(|g| (g.chest as i32, g.slot, g.item as i32, [g.offensive as u32, g.defensive as u32, g.misc as u32, 0]))
            .collect();
    }

    /// The server's answers.
    pub fn event(&mut self, e: Event) -> Vec<Act> {
        match e {
            Event::Listings(m) => {
                self.waiting = false;
                self.offset = m.now as i64 - unix_now();
                self.tax = m.tax;
                self.limit = m.limit;
                self.slot_price = m.slot_price.unwrap_or(0);
                self.gold_tax = m.gold_tax.unwrap_or(0);
                self.fame_tax_removed = m.fame_tax_removed;
                self.gold_tax_removed = m.gold_tax_removed;
                if self.gold_tax == 0 {
                    self.sell_gold = false;
                    self.order_gold = false;
                }
                self.deals = m.max_offers.is_some();
                self.max_offers = m.max_offers.unwrap_or(0);
                self.max_orders = m.max_orders.unwrap_or(0);
                self.max_order_qty = m.max_order_qty.unwrap_or(0);
                self.bid_step = m.bid_step.unwrap_or(0);
                if !self.deals {
                    self.sell_auction = false;
                    if matches!(self.tab, Tab::Wanted | Tab::Offers) {
                        self.tab = Tab::Browse;
                    }
                }
                if !m.unchanged || !self.loaded {
                    let currencies = m.listing_currencies.map(|c| c.0).unwrap_or_default();
                    self.gold = m.listings.0.iter().zip(currencies).filter(|&(_, c)| c == 0).map(|(l, _)| l.id).collect();
                    let auctions = m.auctions.map(|a| a.0).unwrap_or_default();
                    self.no_offers = m.listings.0.iter().zip(auctions.iter()).filter(|(_, a)| !a.auction && !a.offers).map(|(l, _)| l.id).collect();
                    self.auctions = m.listings.0.iter().zip(auctions).filter(|(_, a)| a.auction).map(|(l, a)| (l.id, a)).collect();
                    self.listings = m.listings.0;
                    self.shiny = m.shiny.map(|s| s.0).unwrap_or_default().into_iter().map(|s| (s.id, s.data)).collect();
                    // (its chip goes with the last of them)
                    self.only_shiny &= !self.shiny.is_empty();
                    self.orders = m.orders.map(|o| o.0).unwrap_or_default();
                    self.prices = m.prices.map(|p| p.0).unwrap_or_default().into_iter().map(|p| ((p.item_type, p.currency == 0), p)).collect();
                    self.version = m.version;
                    self.dirty = true;
                    if self.offering.is_some_and(|id| !self.listings.iter().any(|l| l.id == id)) {
                        self.offering = None;
                        self.focus = self.default_focus();
                    }
                    // the auction sold or ended: its panel goes too
                    if self.bids_for.is_some_and(|id| !self.auctions.contains_key(&id)) {
                        self.bids_for = None;
                    }
                }
                self.loaded = true;
                self.boxed = m.boxed.0;
                self.shiny_box = m.shiny_box.map(|s| s.0).unwrap_or_default().into_iter().map(|s| (s.id, s.data)).collect();
                let currencies = m.history_currencies.map(|c| c.0).unwrap_or_default();
                self.history_gold = (0..m.history.0.len()).map(|i| currencies.get(i) == Some(&0)).collect();
                self.history = m.history.0;
                self.my_offers = m.my_offers.map(|o| o.0).unwrap_or_default();
                self.offers_in = m.offers_to_me.map(|o| o.0).unwrap_or_default();
                self.taxes = m.my_taxes.map(|t| t.0).unwrap_or_default().into_iter().map(|t| (t.id, t.tax as i32)).collect();
                Vec::new()
            }
            Event::Prices(p) => {
                self.sales = Some((p.item_type, p.sales.0));
                Vec::new()
            }
            Event::Bids(b) => {
                self.bids = Some((b.listing, b.bids.0));
                Vec::new()
            }
            Event::Result(r) => {
                self.message = Some((r.message, !r.ok));
                if r.ok {
                    self.pick = None;
                    self.price.clear();
                    self.buyout.clear();
                    self.offering = None;
                    self.offer.clear();
                    self.order_price.clear();
                    // a sale moves the prices: the next price check asks again
                    self.asked_sales = None;
                    if matches!(self.focus, Focus::Offer | Focus::Buyout) {
                        self.focus = self.default_focus();
                    }
                    if self.uses_vault() {
                        self.vault_asked = true;
                        let mut acts = self.ask(self.now, true);
                        acts.push(Act::Vault);
                        return acts;
                    }
                }
                self.ask(self.now, true)
            }
        }
    }

    /// The tax on a sale in gold or fame.
    fn tax_of(&self, gold: bool) -> i32 {
        if gold { self.gold_tax as i32 } else { self.tax as i32 }
    }

    /// The tax on one of our listings: its own, else its currency's.
    fn tax_on(&self, listing: i32) -> i32 {
        self.taxes.get(&listing).copied().unwrap_or_else(|| self.tax_of(self.gold.contains(&listing)))
    }

    fn server_now(&self) -> i64 {
        unix_now() + self.offset
    }

    fn mine(&self, l: &MarketListing) -> bool {
        !self.me.is_empty() && l.seller.eq_ignore_ascii_case(&self.me)
    }

    fn is_me(&self, name: &str) -> bool {
        !self.me.is_empty() && name.eq_ignore_ascii_case(&self.me)
    }

    /// What buying a listing outright costs: its price, or an auction's buy-now price (0: none).
    fn buy_now(&self, l: &MarketListing) -> i32 {
        self.auctions.get(&l.id).map_or(l.price, |a| a.buyout)
    }

    /// The least a bid on this auction may be now.
    fn next_bid(&self, l: &MarketListing) -> i32 {
        min_bid(l.price, self.auctions.get(&l.id).map_or(0, |a| a.top_bid), self.bid_step)
    }

    /// The cheapest listing of this item at a fixed price in gold or fame, if any.
    fn cheapest(&self, item: u16, gold: bool) -> Option<i32> {
        self.listings.iter().filter(|l| l.item_type == item && self.gold.contains(&l.id) == gold && !self.auctions.contains_key(&l.id)).map(|l| l.price).min()
    }

    /// "avg 1,200 fame" for an item in this currency, when it has sold before.
    fn average_note(&self, item: u16, gold: bool) -> Option<String> {
        self.prices.get(&(item, gold)).map(|p| tf!("avg {amount}", amount = amount(p.average, gold)))
    }

    /// Every tradeable item, by name, for a buy order's search (once).
    /// Items have new names (`content`): search by those.
    pub fn renamed(&mut self) {
        self.catalog.clear();
    }

    fn catalog(&mut self, data: &GameData) -> &[(u16, String)] {
        if self.catalog.is_empty() {
            let mut all: Vec<(u16, String)> = data
                .objects
                .values()
                .filter(|d| d.class == ObjectClass::Equipment && !d.untradeable() && !d.display_id.is_empty())
                .map(|d| (d.object_type, d.display_id.to_lowercase()))
                .collect();
            all.sort_by(|a, b| a.1.cmp(&b.1).then(a.0.cmp(&b.0)));
            self.catalog = all;
        }
        &self.catalog
    }

    /// The items a buy order's search finds: names starting with it first.
    fn found(&mut self, data: &GameData) -> Vec<u16> {
        let q = self.order_query.trim().to_lowercase();
        if q.chars().count() < 2 {
            return Vec::new();
        }
        let cat = self.catalog(data);
        let mut hits: Vec<(bool, u16)> = cat.iter().filter(|(_, n)| n.contains(&q)).map(|(t, n)| (!n.starts_with(&q), *t)).collect();
        hits.sort_by_key(|h| h.0);
        hits.into_iter().map(|h| h.1).take(FOUND).collect()
    }

    /// Whether the sale filter lets this listing through.
    fn sale_shown(&self, id: i32) -> bool {
        match self.sale {
            // a server without auctions shows no chips to undo the filter with
            _ if !self.deals => true,
            Sale::Any => true,
            Sale::Fixed => !self.auctions.contains_key(&id),
            Sale::Auction => self.auctions.contains_key(&id),
        }
    }

    /// Whether the equipable filter lets an item of this slot type through.
    fn equip_shown(&self, slot: i32) -> bool {
        !self.equipable || (slot != 0 && self.equip_slots.contains(&slot))
    }

    /// The listings that pass the search and filters, in order.
    fn refilter(&mut self, data: &GameData) {
        let q = self.query.trim().to_lowercase();
        let mut shown: Vec<usize> = (0..self.listings.len())
            .filter(|&i| {
                let l = &self.listings[i];
                if !self.sale_shown(l.id) || self.only_shiny && !self.shiny.contains_key(&l.id) {
                    return false;
                }
                let Some(d) = data.objects.get(&l.item_type) else { return false };
                if !q.is_empty() && !d.called(&q) && !l.seller.to_lowercase().contains(&q) {
                    return false;
                }
                let slot = d.xml.int("SlotType", 0);
                if !self.equip_shown(slot) {
                    return false;
                }
                let cat = self.kinds.get(&slot).copied().unwrap_or(Category::Other);
                if self.category != Category::All && cat != self.category {
                    return false;
                }
                let tier = d.xml.text_of("Tier").and_then(|t| t.trim().parse::<i32>().ok());
                match self.tier {
                    Tier::Any => true,
                    Tier::Untiered => tier.is_none() && cat != Category::Other,
                    Tier::High => tier.is_some_and(|t| t >= 12),
                    Tier::Mid => tier.is_some_and(|t| (8..=11).contains(&t)),
                    Tier::Low => tier.is_some_and(|t| t <= 7),
                }
            })
            .collect();
        // an auction sorts by what it would cost now: its top bid, else its starting bid
        let cost = |l: &MarketListing| self.auctions.get(&l.id).map_or(l.price, |a| a.top_bid.max(l.price));
        let ls = &self.listings;
        match self.sort {
            Sort::Newest => shown.sort_by_key(|&i| (std::cmp::Reverse(ls[i].start), std::cmp::Reverse(ls[i].id))),
            Sort::Cheapest => shown.sort_by_key(|&i| (cost(&ls[i]), std::cmp::Reverse(ls[i].start))),
            Sort::Dearest => shown.sort_by_key(|&i| (std::cmp::Reverse(cost(&ls[i])), std::cmp::Reverse(ls[i].start))),
            Sort::EndingSoon => shown.sort_by_key(|&i| ls[i].end),
        }
        self.shown = shown;
        self.row = self.row.min(self.shown.len().saturating_sub(1));
        self.dirty = false;
    }

    /// A click that asks for a second: true when this is the second.
    fn confirmed(&mut self, c: Confirm) -> bool {
        if self.confirm.is_some_and(|(x, _)| x == c) {
            self.confirm = None;
            true
        } else {
            self.confirm = Some((c, self.now));
            false
        }
    }

    pub fn click(&mut self, pos: (f64, f64), data: &GameData) -> Vec<Act> {
        if self.rect.is_some_and(|r| !inside(r, pos)) {
            self.open = false;
            return Vec::new();
        }
        let Some(hit) = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h) else { return Vec::new() };
        match hit {
            Hit::Tab(t) => {
                self.tab = t;
                self.row = 0;
                self.confirm = None;
                self.offering = None;
                self.bids_for = None;
                self.focus = self.default_focus();
                if self.uses_vault() {
                    self.vault_asked = true;
                    return vec![Act::Vault];
                }
            }
            Hit::Close => self.open = false,
            Hit::Focus(f) => self.focus = f,
            Hit::Category(c) => {
                self.category = c;
                self.dirty = true;
                self.row = 0;
            }
            Hit::Tier(t) => {
                self.tier = t;
                self.dirty = true;
                self.row = 0;
            }
            Hit::Equipable => {
                self.equipable = !self.equipable;
                self.dirty = true;
                self.row = 0;
            }
            Hit::Shiny => {
                self.only_shiny = !self.only_shiny;
                self.dirty = true;
                self.row = 0;
            }
            Hit::Sale(k) => {
                self.sale = if self.sale == k { Sale::Any } else { k };
                self.dirty = true;
                self.row = 0;
            }
            Hit::Sort(s) => {
                self.sort = s;
                self.dirty = true;
                self.row = 0;
            }
            Hit::Buy(id) => {
                let Some(l) = self.listings.iter().find(|l| l.id == id) else { return Vec::new() };
                let (item, price) = (l.item_type as i32, self.buy_now(l));
                if price > 0 && self.confirmed(Confirm::Buy(id)) {
                    self.message = Some((tf!("Buying {item}...", item = name_of(data, item)), false));
                    return vec![Act::Buy(id, price)];
                }
            }
            Hit::Offer(id) => {
                let Some(l) = self.listings.iter().find(|l| l.id == id) else { return Vec::new() };
                self.offer = if self.auctions.contains_key(&id) { self.next_bid(l).to_string() } else { String::new() };
                self.offering = Some(id);
                self.focus = Focus::Offer;
                self.confirm = None;
            }
            Hit::SendOffer => {
                let Some(id) = self.offering else { return Vec::new() };
                let amount: i32 = self.offer.parse().unwrap_or(0);
                if amount <= 0 {
                    self.message = Some((tr("Type how much you offer.").into(), true));
                    return Vec::new();
                }
                return vec![Act::Offer(id, amount)];
            }
            Hit::CloseOffer => {
                self.offering = None;
                self.focus = self.default_focus();
            }
            Hit::Bids(id) => {
                // its row again closes it
                if self.bids_for == Some(id) {
                    self.bids_for = None;
                } else {
                    self.bids_for = Some(id);
                    // ask now, even if this auction was looked at before
                    self.bids_asked = None;
                }
                self.confirm = None;
            }
            Hit::CloseBids => self.bids_for = None,
            Hit::Withdraw(id) => return vec![Act::Withdraw(id)],
            Hit::Accept(id) => {
                let Some(o) = self.offers_in.iter().find(|o| o.id == id) else { return Vec::new() };
                let amount = o.amount;
                if self.confirmed(Confirm::Accept(id)) {
                    return vec![Act::Accept(id, amount)];
                }
            }
            Hit::Decline(id) => return vec![Act::Decline(id)],
            Hit::Cancel(id) => return vec![Act::Cancel(id)],
            Hit::Collect(id) => return vec![Act::Collect(id)],
            Hit::CollectAll => return vec![Act::Collect(0)],
            Hit::Source(vault) => {
                self.from_vault = vault;
                self.pick = None;
                if vault {
                    self.vault_asked = true;
                    return vec![Act::Vault];
                }
            }
            Hit::Pick(p) => {
                let item = match p {
                    Pick::Vault(c, s) => self.vault.iter().find(|v| v.0 == c && v.1 == s).map_or(-1, |v| v.2),
                    Pick::Inv(_) => self.pick.map_or(-1, |(_, i)| i),
                };
                self.pick = if self.pick.is_some_and(|(q, _)| q == p) { None } else { Some((p, item)) };
                self.focus = Focus::Price;
            }
            Hit::Days(d) => self.days = d,
            Hit::Currency(gold) => self.sell_gold = gold && self.gold_tax > 0,
            Hit::Auction(on) => {
                self.sell_auction = on && self.deals;
                if !self.sell_auction && self.focus == Focus::Buyout {
                    self.focus = Focus::Price;
                }
            }
            Hit::TakeOffers => self.sell_no_offers = !self.sell_no_offers,
            Hit::List => {
                let price: i32 = self.price.parse().unwrap_or(0);
                let Some((p, _)) = self.pick else {
                    self.message = Some((tr("Pick an item to sell first.").into(), true));
                    return Vec::new();
                };
                let gold = self.sell_gold;
                let auction = self.sell_auction && self.deals;
                if price <= 0 {
                    self.message = Some((
                        if auction {
                            tr("Set a starting bid.")
                        } else if gold {
                            tr("Set a price in gold.")
                        } else {
                            tr("Set a price in fame.")
                        }
                        .into(),
                        true,
                    ));
                    return Vec::new();
                }
                let buyout: i32 = if auction { self.buyout.parse().unwrap_or(0) } else { 0 };
                if buyout > 0 && buyout <= price {
                    self.message = Some((tr("A buy-now price must be more than the starting bid.").into(), true));
                    return Vec::new();
                }
                let hours = self.days as i32 * 24;
                let (offers, deals) = (!auction && !self.sell_no_offers, self.deals);
                return vec![match p {
                    Pick::Inv(slot) => Act::Sell { from_vault: false, chest: 0, slot, price, hours, gold, auction, buyout, offers, deals },
                    Pick::Vault(chest, slot) => Act::Sell { from_vault: true, chest, slot, price, hours, gold, auction, buyout, offers, deals },
                }];
            }
            Hit::BuySlot => {
                if self.slot_price <= 0 {
                    return Vec::new();
                }
                if self.confirmed(Confirm::Slot) {
                    self.message = Some((tr("Buying a listing slot...").to_owned(), false));
                    return vec![Act::BuySlot(self.slot_price)];
                }
            }
            Hit::OrderPick(item) => {
                self.order_item = if self.order_item == Some(item) { None } else { Some(item) };
                self.focus = Focus::OrderPrice;
            }
            Hit::OrderQty(q) => self.order_qty = q,
            Hit::OrderDays(d) => self.order_days = d,
            Hit::OrderCurrency(gold) => self.order_gold = gold && self.gold_tax > 0,
            Hit::PostOrder => {
                let Some(item) = self.order_item else {
                    self.message = Some((tr("Find the item you want first.").into(), true));
                    return Vec::new();
                };
                let price: i32 = self.order_price.parse().unwrap_or(0);
                if price <= 0 {
                    self.message = Some((tr("Set the price you'll pay for each.").into(), true));
                    return Vec::new();
                }
                return vec![Act::Order { item, price, qty: self.order_qty.max(1) as i16, hours: self.order_days as i32 * 24, gold: self.order_gold }];
            }
            Hit::Fill(id, from) => {
                let Some(o) = self.orders.iter().find(|o| o.id == id) else { return Vec::new() };
                let price = o.price;
                if self.confirmed(Confirm::Fill(id)) {
                    return vec![Act::Fill(id, from, price)];
                }
            }
            Hit::CancelOrder(id) => return vec![Act::CancelOrder(id)],
            Hit::Fillable => {
                self.fillable_only = !self.fillable_only;
                self.row = 0;
            }
            Hit::SetPrice(p, gold) => {
                self.price = p.to_string();
                self.sell_gold = gold && self.gold_tax > 0;
                self.focus = Focus::Price;
            }
            Hit::SetOrderPrice(p, gold) => {
                self.order_price = p.to_string();
                self.order_gold = gold && self.gold_tax > 0;
                self.focus = Focus::OrderPrice;
            }
            Hit::Up => self.row = self.row.saturating_sub(self.rows.max(1)),
            Hit::Down => self.row += self.rows.max(1),
        }
        Vec::new()
    }

    pub fn scroll(&mut self, rows: i32) {
        self.row = (self.row as i32 + rows).max(0) as usize;
    }

    /// The field typing goes into.
    fn typed(&mut self) -> &mut String {
        match self.focus {
            Focus::Search => &mut self.query,
            Focus::Price => &mut self.price,
            Focus::Buyout => &mut self.buyout,
            Focus::Offer => &mut self.offer,
            Focus::OrderSearch => &mut self.order_query,
            Focus::OrderPrice => &mut self.order_price,
        }
    }

    /// A key while the window is open: typing into the focused field, Tab to the next, Enter to
    /// send an offer, Escape to close.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>, _data: &GameData) {
        let words = matches!(self.focus, Focus::Search | Focus::OrderSearch);
        match code {
            KeyCode::Escape if self.offering.is_some() => {
                self.offering = None;
                self.focus = self.default_focus();
            }
            KeyCode::Escape if self.bids_for.is_some() => self.bids_for = None,
            KeyCode::Escape => self.open = false,
            KeyCode::Backspace => {
                self.typed().pop();
                if self.focus == Focus::Search {
                    self.dirty = true;
                }
            }
            KeyCode::Tab => {
                self.focus = match (self.tab, self.focus) {
                    (Tab::Sell, Focus::Price) if self.sell_auction => Focus::Buyout,
                    (Tab::Sell, _) => Focus::Price,
                    (Tab::Wanted, Focus::OrderSearch) => Focus::OrderPrice,
                    (Tab::Wanted, _) => Focus::OrderSearch,
                    (_, f) => f,
                }
            }
            _ => {
                for c in text.unwrap_or("").chars() {
                    if words {
                        let field = self.typed();
                        if !c.is_control() && field.chars().count() < 32 {
                            field.push(c);
                        }
                        if self.focus == Focus::Search {
                            self.dirty = true;
                            self.row = 0;
                        }
                    } else {
                        type_amount(self.typed(), c);
                    }
                }
            }
        }
    }

    #[allow(clippy::too_many_arguments)]
    fn chip(&mut self, ui: &mut Ui, r: [f32; 4], label: &str, on: bool, mouse: (f64, f64), hit: Hit, size: f32) {
        let fill = if on { color::ACCENT } else if inside(r, mouse) { color::SECONDARY } else { color::CHIP };
        theme::fill(ui.renderer, r, r[3] / 2.0, fill, 1.0);
        let lw = ui.measure(label, size, true);
        ui.label(label, r[0] + (r[2] - lw) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
        self.hits.push((hit, r));
    }

    /// A row of chips from `x`; returns the x after them.
    #[allow(clippy::too_many_arguments)]
    fn chips(&mut self, ui: &mut Ui, x: f32, y: f32, items: &[(Hit, &str, bool)], s: f32, mouse: (f64, f64)) -> f32 {
        let (h, gap, size) = (24.0 * s, 5.0 * s, (11.5 * s).round().max(9.0));
        let mut cx = x;
        for &(hit, label, on) in items {
            let w = ui.measure(label, size, true) + 16.0 * s;
            self.chip(ui, [cx, y, w, h], label, on, mouse, hit, size);
            cx += w + gap;
        }
        cx
    }

    /// The chips' total width, to place them from the right.
    fn chips_width(ui: &mut Ui, labels: &[&str], s: f32) -> f32 {
        let size = (11.5 * s).round().max(9.0);
        labels.iter().map(|l| ui.measure(l, size, true) + 16.0 * s + 5.0 * s).sum::<f32>() - 5.0 * s
    }

    fn field(ui: &mut Ui, r: [f32; 4], text: &str, placeholder: &str, focused: bool, s: f32, now: i32) {
        ui.field_box(r, focused, s);
        crate::textedit::boxes::shown(r, text, false, false);
        let fs = (14.0 * s).round();
        let ty = r[1] + (r[3] - fs * 1.22) / 2.0;
        if text.is_empty() && !focused {
            ui.label(placeholder, r[0] + 10.0 * s, ty, fs, false, color::TEXT_MUTED);
        } else {
            ui.label(text, r[0] + 10.0 * s, ty, fs, false, color::TEXT);
            if focused && (now / 500) % 2 == 0 {
                let cx = r[0] + 10.0 * s + ui.measure(text, fs, false) + s;
                ui.rect(cx, r[1] + 7.0 * s, (1.5 * s).max(1.0), r[3] - 14.0 * s, color::ACCENT, 1.0);
            }
        }
    }

    /// An amount field: the digits shown with separators.
    #[allow(clippy::too_many_arguments)]
    fn amount_field(&mut self, ui: &mut Ui, r: [f32; 4], value: &str, placeholder: &str, focus: Focus, s: f32, now: i32) {
        let shown = value.parse::<i32>().map_or(String::new(), fame);
        Self::field(ui, r, &shown, placeholder, self.focus == focus, s, now);
        self.hits.push((Hit::Focus(focus), r));
    }

    /// A listing's Shiny data, or nothing.
    fn data_of(&self, listing: i32) -> String {
        self.shiny.get(&listing).cloned().unwrap_or_default()
    }

    /// The data of a Shiny item we could list, or nothing.
    fn pick_data(&self, me: Option<&GameObj>, pick: Pick) -> String {
        let data = match pick {
            Pick::Inv(slot) => me.and_then(|m| m.stat_str(crate::hud::slot_data_stat(slot))).filter(|d| bsk_data::shiny::is(d)),
            Pick::Vault(chest, slot) => self.shiny_vault.get(&(chest, slot)).map(String::as_str),
        };
        data.unwrap_or_default().to_owned()
    }

    /// An item's slot: its icon, stack count and the hover tooltip; `item_data`: a Shiny one's.
    #[allow(clippy::too_many_arguments)]
    fn item(&mut self, ui: &mut Ui, r: [f32; 4], item: i32, stack: i16, imprints: [u32; 4], item_data: &str, edge: Option<u32>, mouse: (f64, f64), s: f32, note: &str) {
        let over = inside(r, mouse);
        ui.slot_box(r, edge.or_else(|| crate::screens::tier_edge(ui.data, item)), over, s);
        ui.item_icon(item, 80, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, s * r[2] / (56.0 * s));
        crate::shiny::mark_data(ui, item_data, r, s);
        if stack > 1 {
            let t = format!("{stack}");
            let fs = (11.0 * s).round().max(9.0);
            let w = ui.measure(&t, fs, true);
            ui.label(&t, r[0] + r[2] - w - 4.0 * s, r[1] + r[3] - fs * 1.3, fs, true, color::TEXT);
        }
        if over {
            self.hover = Some((item, imprints, item_data.to_owned(), note.to_owned()));
        }
    }

    /// A row's backdrop in a list: lit under the mouse, else every other one faintly.
    fn row_back(ui: &mut Ui, rr: [f32; 4], i: usize, mouse: (f64, f64), s: f32) {
        if inside(rr, mouse) {
            theme::fill(ui.renderer, rr, 6.0 * s, 0xFFFFFF, 0.06);
        } else if i % 2 == 0 {
            theme::fill(ui.renderer, rr, 6.0 * s, 0xFFFFFF, 0.025);
        }
    }

    fn inset(ui: &mut Ui, r: [f32; 4], s: f32) {
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    }

    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        self.hits.clear();
        self.hover = None;
        self.now = now;
        if !self.open {
            self.rect = None;
            return;
        }
        if let Some(name) = me.and_then(|m| m.name()) {
            if self.me != name {
                self.me = name.to_owned();
                self.dirty = true;
            }
        }
        // the equipable filter follows the character we play
        if let Some(m) = me {
            self.hard = crate::stars::hard_parts(m.stat_int(bsk_proto::stat::HARD_MODE).unwrap_or(0)).0;
            let slots: Vec<i32> = crate::hud::class_slot_types(ui.data.objects.get(&m.object_type)).into_iter().take(4).collect();
            if slots != self.equip_slots {
                self.equip_slots = slots;
                self.dirty = self.dirty || self.equipable;
            }
        }
        if self.dirty {
            let data = ui.data;
            self.refilter(data);
        }
        self.want_sales = None;
        let (dw, dh) = (960.0, 640.0);
        let (s, r) = lay.window(dw, dh, 0.96);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);

        // The title, our fame and gold, and the close button.
        ui.label(tr("Marketplace"), r[0] + 22.0 * s, r[1] + 14.0 * s, font(22.0), true, color::TEXT);
        let fame_now = me.map_or(0, |m| m.stat_int(FAME_STAT).unwrap_or(0));
        let ft = tn!(fame_now, "{n} fame|{n} fame", n = fame(fame_now));
        let fw = ui.measure(&ft, font(15.0), true);
        ui.label(&ft, r[0] + r[2] - fw - 62.0 * s, r[1] + 19.0 * s, font(15.0), true, color::ACCENT);
        if self.gold_tax > 0 {
            let gold_now = me.map_or(0, |m| m.stat_int(CREDITS_STAT).unwrap_or(0));
            let gt = amount(gold_now, true);
            let gw = ui.measure(&gt, font(15.0), true);
            ui.label(&gt, r[0] + r[2] - fw - gw - 80.0 * s, r[1] + 19.0 * s, font(15.0), true, color::GOLD);
        }
        let cb = [r[0] + r[2] - 42.0 * s, r[1] + 14.0 * s, 28.0 * s, 28.0 * s];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xs = font(16.0);
        let xw = ui.measure("×", xs, true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - xs * 1.22) / 2.0, xs, true, color::TEXT_DIM);
        self.hits.push((Hit::Close, cb));

        // The tabs, with counts, on a row of their own.
        let mine = self.listings.iter().filter(|l| self.mine(l)).count();
        let mut tabs = vec![(Tab::Browse, tf!("Browse ({n})", n = self.listings.len()))];
        if self.deals {
            tabs.push((Tab::Wanted, tf!("Wanted ({n})", n = self.orders.len())));
        }
        tabs.push((Tab::Sell, tr("Sell").to_owned()));
        tabs.push((Tab::Mine, tf!("My listings ({mine}/{limit})", mine, limit = self.limit.max(1))));
        if self.deals {
            let n = self.offers_in.len();
            tabs.push((Tab::Offers, if n == 0 { tr("Offers").to_owned() } else { tf!("Offers ({n})", n) }));
        }
        tabs.push((Tab::Box, if self.boxed.is_empty() { tr("Box").to_owned() } else { tf!("Box ({n})", n = self.boxed.len()) }));
        tabs.push((Tab::History, tr("History").to_owned()));
        let mut x = r[0] + 22.0 * s;
        for (t, label) in tabs {
            let ts = font(13.0);
            let tw = ui.measure(&label, ts, true) + 26.0 * s;
            let tr = [x, r[1] + 52.0 * s, tw, 28.0 * s];
            let on = t == self.tab;
            let attention = !on && ((t == Tab::Box && !self.boxed.is_empty()) || (t == Tab::Offers && !self.offers_in.is_empty()));
            theme::fill(ui.renderer, tr, tr[3] / 2.0, if on { color::ACCENT } else if inside(tr, mouse) { color::SECONDARY } else { color::CHIP }, 1.0);
            ui.label(&label, tr[0] + 13.0 * s, tr[1] + (tr[3] - ts * 1.22) / 2.0, ts, true, if on { color::ACCENT_TEXT } else if attention { color::GOOD } else { color::TEXT_DIM });
            self.hits.push((Hit::Tab(t), tr));
            x += tw + 6.0 * s;
        }

        let body = [r[0] + 22.0 * s, r[1] + 94.0 * s, r[2] - 44.0 * s, r[3] - 140.0 * s];
        if !self.loaded {
            let t = if self.unsupported { "" } else { tr("Asking the Market Broker...") };
            ui.label(t, body[0], body[1] + 10.0 * s, font(14.0), false, color::TEXT_MUTED);
        } else {
            match self.tab {
                Tab::Browse => self.draw_browse(ui, body, s, mouse),
                Tab::Wanted => self.draw_wanted(ui, body, s, me, mouse, now),
                Tab::Sell => self.draw_sell(ui, body, s, me, mouse, now),
                Tab::Mine => self.draw_mine(ui, body, s, mouse),
                Tab::Offers => self.draw_offers(ui, body, s, mouse),
                Tab::Box => self.draw_box(ui, body, s, mouse),
                Tab::History => self.draw_history(ui, body, s, mouse),
            }
        }

        // The foot: the server's last word, or what the tab is about.
        let foot_y = r[1] + r[3] - 36.0 * s;
        theme::fill(ui.renderer, [r[0] + 16.0 * s, foot_y - 8.0 * s, r[2] - 32.0 * s, (1.0 * s).max(1.0)], 0.0, color::BORDER, 1.0);
        let (text, col) = match &self.message {
            Some((m, err)) => (m.clone(), if *err { color::DANGER } else { color::GOOD }),
            None => (
                match self.tab {
                    Tab::Browse if self.deals => tr("Buy, make an offer or bid at auction: what you win waits in your box.").to_owned(),
                    Tab::Browse => tr("Click Buy, then again to confirm. Items go to your inventory, or your box when it's full.").to_owned(),
                    Tab::Wanted => tr("A buy order's fame or gold is held until someone sells to it; what you buy waits in your box.").to_owned(),
                    Tab::Sell if self.gold_tax > 0 => tf!(
                        "The Market Broker keeps {tax}% of each sale for fame and {gold}% for gold. Unsold items come back to your box.",
                        tax = self.tax,
                        gold = self.gold_tax
                    ),
                    Tab::Sell => tf!("The Market Broker keeps {tax}% of each sale. Unsold items come back to your box.", tax = self.tax),
                    Tab::Mine => tr("Taking a listing back returns it to your inventory, or your box when it's full.").to_owned(),
                    Tab::Offers => tr("Offers are held until answered: turned down or outbid, they come back.").to_owned(),
                    Tab::Box => tr("Items wait here, imprints and all, until you collect them.").to_owned(),
                    Tab::History => tr("Your last 50 Marketplace events.").to_owned(),
                },
                color::TEXT_MUTED,
            ),
        };
        ui.label_fit(&text, r[0] + 22.0 * s, foot_y, r[2] - 44.0 * s, font(13.0), true, col);

        if let Some((item, imprints, item_data, note)) = self.hover.clone() {
            let state = crate::hud::ItemState { imprints, ..crate::hud::ItemState::of(&item_data, me) };
            let mut lines = crate::hud::item_tooltip_with(ui.data, item, me, SlotKind::Shop, &state);
            if !note.is_empty() {
                lines.push(crate::hud::Line::gap());
                for part in note.split('\n') {
                    lines.push(crate::hud::Line::new(part, 12.0, true, color::GOOD));
                }
            }
            crate::hud::draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
        }
    }

    /// Paging buttons and "a-b of n" under a list; the rows that fit are counted by the caller.
    fn pager(&mut self, ui: &mut Ui, x: f32, y: f32, total: usize, s: f32, mouse: (f64, f64)) {
        if total <= self.rows {
            return;
        }
        let (up, down) = ([x, y, 56.0 * s, 24.0 * s], [x + 62.0 * s, y, 56.0 * s, 24.0 * s]);
        ui.button(up, tr("Up"), Kind::Secondary, inside(up, mouse), s * 0.75);
        ui.button(down, tr("Down"), Kind::Secondary, inside(down, mouse), s * 0.75);
        self.hits.push((Hit::Up, up));
        self.hits.push((Hit::Down, down));
        let end = (self.row + self.rows).min(total);
        let t = tf!("{from}-{to} of {all}", from = self.row + 1, to = end, all = total);
        ui.label(&t, x + 128.0 * s, y + 4.0 * s, (12.0 * s).round().max(9.0), false, color::TEXT_MUTED);
    }

    fn draw_browse(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        // The search and the filters.
        let fr = [b[0], b[1], 260.0 * s, 32.0 * s];
        let q = self.query.clone();
        Self::field(ui, fr, &q, tr("Search items or sellers"), self.focus == Focus::Search, s, self.now);
        self.hits.push((Hit::Focus(Focus::Search), fr));
        let cats: Vec<(Hit, &str, bool)> = CATEGORIES.iter().map(|&(c, l)| (Hit::Category(c), tr(l), c == self.category)).collect();
        self.chips(ui, fr[0] + fr[2] + 12.0 * s, b[1] + 4.0 * s, &cats, s, mouse);
        // fixed prices or auctions, at the row's right (a server without auctions has only fixed prices)
        if self.deals {
            let sales: Vec<(Hit, &str, bool)> = SALES.iter().map(|&(k, l)| (Hit::Sale(k), tr(l), k == self.sale)).collect();
            let labels: Vec<&str> = sales.iter().map(|x| x.1).collect();
            let w = Self::chips_width(ui, &labels, s);
            self.chips(ui, b[0] + b[2] - w, b[1] + 4.0 * s, &sales, s, mouse);
        }
        let tiers: Vec<(Hit, &str, bool)> = TIERS.iter().map(|&(t, l)| (Hit::Tier(t), tr(l), t == self.tier)).collect();
        let x = self.chips(ui, b[0], b[1] + 42.0 * s, &tiers, s, mouse);
        let x = self.chips(ui, x + 10.0 * s, b[1] + 42.0 * s, &[(Hit::Equipable, tr("Equipable"), self.equipable)], s, mouse);
        let x = if self.shiny.is_empty() { x } else { self.chips(ui, x, b[1] + 42.0 * s, &[(Hit::Shiny, tr("Shiny"), self.only_shiny)], s, mouse) };
        // the sort chips start after the label, however long it is in this language
        let sort_w = ui.measure(tr("Sort"), font(12.0), true);
        ui.label(tr("Sort"), x + 10.0 * s, b[1] + 46.0 * s, font(12.0), true, color::TEXT_MUTED);
        let sorts: Vec<(Hit, &str, bool)> = SORTS.iter().map(|&(t, l)| (Hit::Sort(t), tr(l), t == self.sort)).collect();
        self.chips(ui, x + 10.0 * s + sort_w + 8.0 * s, b[1] + 42.0 * s, &sorts, s, mouse);

        // The listings and the cumulative tax summary.
        let tax_totals = self.fame_tax_removed.zip(self.gold_tax_removed).map(|(fame, gold)| tf!("Tax removed since tracking began: {fame} fame · {gold} gold", fame = fame64(fame), gold = fame64(gold)));
        let top = b[1] + (if tax_totals.is_some() { 106.0 } else { 78.0 }) * s;
        if let Some(totals) = tax_totals {
            let summary = [b[0], b[1] + 72.0 * s, b[2], 24.0 * s];
            theme::fill(ui.renderer, summary, 6.0 * s, color::CHIP, 1.0);
            ui.label_fit(&totals, summary[0] + 10.0 * s, summary[1] + 4.0 * s, summary[2] - 20.0 * s, font(12.0), false, color::TEXT_DIM);
        }
        let list = [b[0], top, b[2], b[1] + b[3] - top - 30.0 * s];
        Self::inset(ui, list, s);
        let row_h = 52.0 * s;
        // the offer bar takes the list's foot, and the bids panel the rows above it
        let offer_h = if self.offering.is_some() { 56.0 * s } else { 0.0 };
        let bids_h = self.bids_for.map_or(0.0, |id| Self::bids_panel_height(self.bids_lines(id), s));
        let bar_h = offer_h + bids_h;
        self.rows = (((list[3] - 12.0 * s - bar_h) / row_h).floor() as usize).max(1);
        self.row = self.row.min(self.shown.len().saturating_sub(self.rows));
        if self.shown.is_empty() {
            let t = if self.listings.is_empty() { tr("Nothing is for sale yet. Be the first: list an item on the Sell tab.") } else { tr("Nothing matches: try another search or filter.") };
            ui.label(t, list[0] + 16.0 * s, list[1] + 16.0 * s, font(14.0), false, color::TEXT_MUTED);
        }
        let now = self.server_now();
        let shown: Vec<MarketListing> = self.shown.iter().skip(self.row).take(self.rows).map(|&i| self.listings[i].clone()).collect();
        for (i, l) in shown.iter().enumerate() {
            let rr = [list[0] + 6.0 * s, list[1] + 6.0 * s + i as f32 * row_h, list[2] - 12.0 * s, row_h - 4.0 * s];
            Self::row_back(ui, rr, i, mouse, s);
            let gold = self.gold.contains(&l.id);
            let auction = self.auctions.get(&l.id).cloned();
            // the auction whose bids are shown stays lit
            if self.bids_for == Some(l.id) {
                theme::fill(ui.renderer, rr, 6.0 * s, color::ACCENT, 0.10);
            }
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let imprints = [l.offensive as u32, l.defensive as u32, l.misc as u32, 0];
            let mut note = tf!("Sold by {seller}", seller = l.seller);
            if let Some(p) = self.prices.get(&(l.item_type, gold)) {
                note.push('\n');
                note.push_str(&tn!(p.count, "Average of the last sale: {amount}|Average of the last {n} sales: {amount}", amount = amount(p.average, gold)));
            }
            if auction.is_some() && self.deals {
                note.push('\n');
                note.push_str(tr("Click the row to see who's bidding."));
            }
            let item_data = self.data_of(l.id);
            self.item(ui, ir, l.item_type as i32, l.stack, imprints, &item_data, None, mouse, s, &note);
            let name = crate::shiny::name(name_of(ui.data, l.item_type as i32), &item_data);
            let name = if l.stack > 1 { format!("{name} ×{}", l.stack) } else { name };
            let tx = ir[0] + ir[2] + 12.0 * s;
            let buttons_w = if self.deals && !self.mine(l) { 200.0 } else { 118.0 } * s;
            let name_w = rr[2] - (tx - rr[0]) - buttons_w - 150.0 * s;
            ui.label_fit(&name, tx, rr[1] + 6.0 * s, name_w, font(14.0), true, if item_data.is_empty() { color::TEXT } else { crate::shiny::COLOR });
            if auction.is_some() {
                // a gold tag after the name, so auctions stand out from fixed prices
                let tag = tr("Auction");
                let tw = ui.measure(tag, font(10.5), true) + 12.0 * s;
                let nx = tx + ui.measure(&name, font(14.0), true).min(name_w) + 8.0 * s;
                let pill = [nx, rr[1] + 7.0 * s, tw, 16.0 * s];
                theme::fill(ui.renderer, pill, pill[3] / 2.0, color::GOLD, 0.18);
                ui.label(tag, pill[0] + 6.0 * s, pill[1] + (pill[3] - font(10.5) * 1.22) / 2.0, font(10.5), true, color::GOLD);
            }
            let tier = tier_label(ui.data, l.item_type as i32);
            let mut sub = if tier.is_empty() {
                tf!("{seller} · {time} left", seller = l.seller, time = left(l.end as i64 - now))
            } else {
                tf!("{tier} · {seller} · {time} left", tier, seller = l.seller, time = left(l.end as i64 - now))
            };
            if let Some(avg) = self.average_note(l.item_type, gold) {
                sub = format!("{sub} · {avg}");
            }
            let my_offer = self.my_offers.iter().find(|o| o.listing == l.id).map(|o| o.amount);
            let mut sub_col = color::TEXT_MUTED;
            if let Some(a) = my_offer {
                sub = format!("{sub} · {}", if auction.is_some() { tf!("you lead with {amount}", amount = amount(a, gold)) } else { tf!("you offered {amount}", amount = amount(a, gold)) });
                sub_col = color::GOOD;
            }
            ui.label_fit(&sub, tx, rr[1] + 26.0 * s, rr[2] - (tx - rr[0]) - buttons_w - 150.0 * s, font(12.0), false, sub_col);

            // The price: fixed, or an auction's top (or starting) bid with its bids and buy-now price.
            let price_right = rr[0] + rr[2] - buttons_w - 14.0 * s;
            let price_col = if gold { color::GOLD } else { color::ACCENT };
            match &auction {
                None => {
                    let price = amount(l.price, gold);
                    let pw = ui.measure(&price, font(15.0), true);
                    ui.label(&price, price_right - pw, rr[1] + (rr[3] - font(15.0) * 1.22) / 2.0, font(15.0), true, price_col);
                }
                Some(a) => {
                    let price = amount(a.top_bid.max(l.price), gold);
                    let pw = ui.measure(&price, font(15.0), true);
                    ui.label(&price, price_right - pw, rr[1] + 5.0 * s, font(15.0), true, price_col);
                    let mut small = if a.bids > 0 { tn!(a.bids, "{n} bid|{n} bids") } else { tr("Starting bid").to_owned() };
                    if a.buyout > 0 {
                        small = format!("{small} · {}", tf!("buy now {amount}", amount = amount(a.buyout, gold)));
                    }
                    let sw = ui.measure(&small, font(11.5), false);
                    // lit under the mouse: the row opens who's bidding
                    let small_col = if self.deals && (inside(rr, mouse) || self.bids_for == Some(l.id)) { color::ACCENT } else { color::TEXT_MUTED };
                    ui.label(&small, price_right - sw, rr[1] + 27.0 * s, font(11.5), false, small_col);
                }
            }

            // The buttons.
            let bh = rr[3] - 16.0 * s;
            if self.mine(l) {
                ui.label(tr("Yours"), rr[0] + rr[2] - 82.0 * s, rr[1] + 14.0 * s, font(13.0), true, color::TEXT_MUTED);
            } else if !self.deals {
                let bb = [rr[0] + rr[2] - 118.0 * s, rr[1] + 8.0 * s, 112.0 * s, bh];
                let confirming = self.confirm.is_some_and(|(c, _)| c == Confirm::Buy(l.id));
                ui.button(bb, if confirming { tr("Confirm") } else { tr("Buy") }, if confirming { Kind::Danger } else { Kind::Primary }, inside(bb, mouse), s * 0.85);
                self.hits.push((Hit::Buy(l.id), bb));
            } else {
                let (b1, b2) = ([rr[0] + rr[2] - 196.0 * s, rr[1] + 8.0 * s, 92.0 * s, bh], [rr[0] + rr[2] - 98.0 * s, rr[1] + 8.0 * s, 92.0 * s, bh]);
                let confirming = self.confirm.is_some_and(|(c, _)| c == Confirm::Buy(l.id));
                match &auction {
                    None => {
                        if self.no_offers.contains(&l.id) {
                            let t = tr("No offers");
                            let w = ui.measure(t, font(11.5), false);
                            ui.label(t, b1[0] + (b1[2] - w) / 2.0, b1[1] + (b1[3] - font(11.5) * 1.22) / 2.0, font(11.5), false, color::TEXT_MUTED);
                        } else {
                            ui.button(b1, tr("Offer"), Kind::Secondary, inside(b1, mouse), s * 0.8);
                            self.hits.push((Hit::Offer(l.id), b1));
                        }
                        ui.button(b2, if confirming { tr("Confirm") } else { tr("Buy") }, if confirming { Kind::Danger } else { Kind::Primary }, inside(b2, mouse), s * 0.8);
                        self.hits.push((Hit::Buy(l.id), b2));
                    }
                    Some(a) => {
                        ui.button(b1, tr("Bid"), Kind::Primary, inside(b1, mouse), s * 0.8);
                        self.hits.push((Hit::Offer(l.id), b1));
                        if a.buyout > 0 {
                            ui.button(b2, if confirming { tr("Confirm") } else { tr("Buy now") }, if confirming { Kind::Danger } else { Kind::Secondary }, inside(b2, mouse), s * 0.8);
                            self.hits.push((Hit::Buy(l.id), b2));
                        }
                    }
                }
            }
            // the rest of an auction's row shows who's bidding (after its buttons, which win)
            if auction.is_some() && self.deals {
                self.hits.push((Hit::Bids(l.id), rr));
            }
        }
        if let Some(id) = self.bids_for {
            self.draw_bids_panel(ui, [list[0] + 6.0 * s, list[1] + list[3] - bar_h - 2.0 * s, list[2] - 12.0 * s, bids_h - 4.0 * s], id, s, mouse);
        }
        if let Some(id) = self.offering {
            self.draw_offer_bar(ui, [list[0] + 6.0 * s, list[1] + list[3] - offer_h - 2.0 * s, list[2] - 12.0 * s, offer_h - 4.0 * s], id, s, mouse);
        }
        self.pager(ui, b[0], list[1] + list[3] + 4.0 * s, self.shown.len(), s, mouse);
    }

    /// The bids the panel has for this auction, once the server sent them.
    fn bids_of(&self, id: i32) -> Option<&[MarketBid]> {
        self.bids.as_ref().filter(|(l, _)| *l == id).map(|(_, b)| b.as_slice())
    }

    /// How many lines the bids panel takes: its bids (up to `BIDS_SHOWN`, and one counting the
    /// rest), or one saying there are none or they're on their way.
    fn bids_lines(&self, id: i32) -> usize {
        match self.bids_of(id) {
            Some(b) if !b.is_empty() => b.len().min(BIDS_SHOWN) + usize::from(b.len() > BIDS_SHOWN),
            _ => 1,
        }
    }

    fn bids_panel_height(lines: usize, s: f32) -> f32 {
        (40.0 + lines as f32 * 22.0 + 10.0) * s
    }

    /// Who's bidding on an auction: each bid, newest (the top one) first, with how much and
    /// when; closed by its × or by clicking its row again.
    fn draw_bids_panel(&mut self, ui: &mut Ui, r: [f32; 4], id: i32, s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let Some(l) = self.listings.iter().find(|l| l.id == id).cloned() else { return };
        let auction = self.auctions.get(&id).cloned();
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::WARM_TOP, 1.0), (color::WARM_BOTTOM, 1.0)));
        let gold = self.gold.contains(&id);
        let (x, w) = (r[0] + 14.0 * s, r[2] - 28.0 * s);
        let cw = 30.0 * s;
        let title = tf!("Bids on {item}", item = name_of(ui.data, l.item_type as i32));
        ui.label_fit(&title, x, r[1] + 10.0 * s, w - cw, font(14.0), true, color::TEXT);
        let cb = [r[0] + r[2] - cw - 8.0 * s, r[1] + 6.0 * s, cw, cw];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xw = ui.measure("×", font(16.0), true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - font(16.0) * 1.22) / 2.0, font(16.0), true, color::TEXT_DIM);
        self.hits.push((Hit::CloseBids, cb));

        let mut y = r[1] + 40.0 * s;
        let now = self.server_now();
        let bids = self.bids_of(id).map(<[MarketBid]>::to_vec);
        match bids {
            None => ui.label(tr("Loading…"), x, y, font(12.5), false, color::TEXT_MUTED),
            Some(b) if b.is_empty() => {
                // no bids, or only ones from before the server kept them: the top bid it knows
                let t = match auction.filter(|a| a.top_bid > 0) {
                    Some(a) => tf!("{bidder} leads with {amount} (earlier bids weren't kept)", bidder = a.top_bidder, amount = amount(a.top_bid, gold)),
                    None => tr("No bids yet: be the first.").to_owned(),
                };
                ui.label_fit(&t, x, y, w, font(12.5), false, color::TEXT_MUTED);
            }
            Some(b) => {
                let price_col = if gold { color::GOLD } else { color::ACCENT };
                for (i, bid) in b.iter().take(BIDS_SHOWN).enumerate() {
                    let rr = [r[0] + 6.0 * s, y - 2.0 * s, r[2] - 12.0 * s, 22.0 * s];
                    if i == 0 {
                        // the top bid, which wins if it stands
                        theme::fill(ui.renderer, rr, 5.0 * s, color::GOOD, 0.10);
                    }
                    let mine = self.is_me(&bid.bidder);
                    let who = if i == 0 { tf!("{bidder} (top bid)", bidder = bid.bidder) } else { bid.bidder.clone() };
                    let who_col = if mine { color::GOOD } else { color::TEXT };
                    let t = ago(now - bid.time as i64);
                    let tw = ui.measure(&t, font(12.0), false);
                    ui.label(&t, x + w - tw, y + 1.0 * s, font(12.0), false, color::TEXT_MUTED);
                    let a = amount(bid.amount, gold);
                    let aw = ui.measure(&a, font(13.0), true);
                    let ax = x + w - 120.0 * s - aw;
                    ui.label(&a, ax, y, font(13.0), true, price_col);
                    ui.label_fit(&who, x, y, ax - x - 12.0 * s, font(13.0), i == 0, who_col);
                    y += 22.0 * s;
                }
                if b.len() > BIDS_SHOWN {
                    let rest = b.len() - BIDS_SHOWN;
                    ui.label(&tn!(rest as i32, "and {n} earlier bid|and {n} earlier bids"), x, y, font(12.0), false, color::TEXT_MUTED);
                }
            }
        }
    }

    /// The bar for an offer (or a bid) on a listing: what it's for, the amount, send and close.
    fn draw_offer_bar(&mut self, ui: &mut Ui, r: [f32; 4], id: i32, s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let Some(l) = self.listings.iter().find(|l| l.id == id).cloned() else { return };
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::ACCENT, 0.8), ((color::WARM_TOP, 1.0), (color::WARM_BOTTOM, 1.0)));
        let gold = self.gold.contains(&id);
        let name = name_of(ui.data, l.item_type as i32);
        let auction = self.auctions.contains_key(&id);
        let text = if auction {
            tf!("Your bid on {item} (at least {amount})", item = name, amount = amount(self.next_bid(&l), gold))
        } else {
            tf!("Your offer for {item} (asking {amount})", item = name, amount = amount(l.price, gold))
        };
        let (cw, fw, sw) = (30.0 * s, 160.0 * s, 120.0 * s);
        let label_w = r[2] - cw - fw - sw - 48.0 * s;
        ui.label_fit(&text, r[0] + 14.0 * s, r[1] + (r[3] - font(13.0) * 1.22) / 2.0, label_w, font(13.0), true, color::TEXT);
        let fr = [r[0] + r[2] - cw - sw - fw - 22.0 * s, r[1] + 8.0 * s, fw, r[3] - 16.0 * s];
        let offer = self.offer.clone();
        self.amount_field(ui, fr, &offer, if gold { tr("How much gold?") } else { tr("How much fame?") }, Focus::Offer, s, self.now);
        let sb = [fr[0] + fw + 8.0 * s, r[1] + 8.0 * s, sw, r[3] - 16.0 * s];
        ui.button(sb, if auction { tr("Place bid") } else { tr("Send offer") }, Kind::Primary, inside(sb, mouse), s * 0.8);
        self.hits.push((Hit::SendOffer, sb));
        let cb = [r[0] + r[2] - cw - 8.0 * s, r[1] + (r[3] - cw) / 2.0, cw, cw];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xw = ui.measure("×", font(16.0), true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - font(16.0) * 1.22) / 2.0, font(16.0), true, color::TEXT_DIM);
        self.hits.push((Hit::CloseOffer, cb));
    }

    /// What an item sold for: its average in fame and gold, the cheapest listed now and its last
    /// few sales (asked of the server for the item shown).
    fn draw_price_check(&mut self, ui: &mut Ui, r: [f32; 4], item: Option<u16>, s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        Self::inset(ui, r, s);
        let (x, w) = (r[0] + 14.0 * s, r[2] - 28.0 * s);
        let mut y = r[1] + 10.0 * s;
        ui.label(tr("Price check"), x, y, font(13.0), true, color::TEXT_DIM);
        y += 22.0 * s;
        let Some(item) = item else {
            ui.label_fit(tr("Pick an item to see what it has sold for."), x, y, w, font(12.5), false, color::TEXT_MUTED);
            return;
        };
        self.want_sales = Some(item);
        let mut any = false;
        for gold in [false, true] {
            if let Some(p) = self.prices.get(&(item, gold)) {
                let t = tn!(p.count, "Average of the last sale: {amount}|Average of the last {n} sales: {amount}", amount = amount(p.average, gold));
                ui.label_fit(&t, x, y, w, font(13.0), true, if gold { color::GOLD } else { color::ACCENT });
                y += 20.0 * s;
                any = true;
            }
        }
        if !any {
            ui.label_fit(tr("No sales of this item yet."), x, y, w, font(12.5), false, color::TEXT_MUTED);
            y += 20.0 * s;
        }
        let cheapest: Vec<String> = [false, true].iter().filter_map(|&g| self.cheapest(item, g).map(|p| amount(p, g))).collect();
        let t = if cheapest.is_empty() { tr("None listed now.").to_owned() } else { tf!("Cheapest listed now: {amount}", amount = cheapest.join(" · ")) };
        ui.label_fit(&t, x, y, w, font(12.5), false, color::TEXT_DIM);
        y += 22.0 * s;
        // one click to price it: at the average, or just under the cheapest listed
        let gold = self.sell_gold;
        let avg = self.prices.get(&(item, gold)).or_else(|| self.prices.get(&(item, !gold))).map(|p| (p.average, p.currency == 0));
        let under = self.cheapest(item, gold).map(|p| ((p - 1).max(1), gold)).or_else(|| self.cheapest(item, !gold).map(|p| ((p - 1).max(1), !gold)));
        let labels: Vec<(Hit, String)> = avg
            .map(|(p, g)| (Hit::SetPrice(p, g), tf!("Use average ({amount})", amount = amount(p, g))))
            .into_iter()
            .chain(under.map(|(p, g)| (Hit::SetPrice(p, g), tf!("Undercut ({amount})", amount = amount(p, g)))))
            .collect();
        if !labels.is_empty() {
            let chips: Vec<(Hit, &str, bool)> = labels.iter().map(|(h, l)| (*h, l.as_str(), false)).collect();
            self.chips(ui, x, y - 2.0 * s, &chips, s, mouse);
            y += 30.0 * s;
        }
        // the last ones listed: what each sold for, or asked and didn't get
        let now = self.server_now();
        if let Some((_, sales)) = self.sales.as_ref().filter(|(t, _)| *t == item) {
            if !sales.is_empty() {
                let unsold = sales.iter().filter(|s| s.expired == 1).count();
                let t = tf!("Last sales: {sold} sold, {unsold} didn't sell", sold = sales.len() - unsold, unsold);
                ui.label_fit(&t, x, y, w, font(12.0), true, color::TEXT_MUTED);
                y += 18.0 * s;
            }
            for sale in sales.iter().take(((r[1] + r[3] - y - 6.0 * s) / (17.0 * s)).max(0.0) as usize) {
                let gold = sale.currency == 0;
                let (what, col) = if sale.expired == 1 {
                    (tf!("{amount} · didn't sell", amount = amount(sale.price, gold)), color::DANGER)
                } else {
                    (tf!("{amount} · sold", amount = amount(sale.price, gold)), if gold { color::GOLD } else { color::GOOD })
                };
                let line = format!("{what} · {}", ago(now - sale.time as i64));
                ui.label_fit(&line, x + 8.0 * s, y, w - 8.0 * s, font(12.0), false, col);
                y += 17.0 * s;
            }
        }
    }

    /// Where we'd sell a buy order's item from: the first inventory slot holding one, else the
    /// first vault slot.
    fn fill_from(&self, inv: &[(u8, i32)], item: i32) -> Option<Pick> {
        inv.iter()
            .find(|&&(_, i)| i == item)
            .map(|&(slot, _)| Pick::Inv(slot))
            .or_else(|| self.vault.iter().find(|v| v.2 == item && !self.shiny_vault.contains_key(&(v.0, v.1))).map(|v| Pick::Vault(v.0, v.1)))
    }

    /// The inventory slots holding each item type (4-19), for selling to buy orders.
    fn inventory(me: Option<&GameObj>) -> Vec<(u8, i32)> {
        let Some(me) = me else { return Vec::new() };
        let backpack = me.stat_int(crate::hud::stat::HAS_BACKPACK).unwrap_or(0) != 0;
        (4..if backpack { 20 } else { 12 }).filter_map(|slot| Some((slot, me.stat_int(crate::hud::slot_stat(slot)).unwrap_or(-1))).filter(|&(_, i)| i > 0)).collect()
    }

    #[allow(clippy::too_many_arguments)]
    fn draw_wanted(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        let font = |size: f32| (size * s).round().max(9.0);
        // (a buy order takes no Shiny one: it's worth more than any price asked for the plain one)
        let inv: Vec<(u8, i32)> = Self::inventory(me).into_iter().filter(|&(slot, _)| self.pick_data(me, Pick::Inv(slot)).is_empty()).collect();
        let left_w = b[2] * 0.58;
        // The buy orders.
        let fillable = |o: &MarketOrder| self.fill_from(&inv, o.item_type as i32);
        let orders: Vec<(MarketOrder, Option<Pick>)> = self
            .orders
            .iter()
            .filter(|o| !self.fillable_only || (fillable(o).is_some() && !self.is_me(&o.buyer)))
            .map(|o| (o.clone(), fillable(o)))
            .collect();
        let mine = self.orders.iter().filter(|o| self.is_me(&o.buyer)).count();
        ui.label(&tf!("{n} of {limit} buy orders in use", n = mine, limit = self.max_orders), b[0], b[1] + 5.0 * s, font(12.0), false, color::TEXT_MUTED);
        let fl = tr("Ones I can sell to");
        let fw = Self::chips_width(ui, &[fl], s);
        self.chips(ui, b[0] + left_w - fw, b[1], &[(Hit::Fillable, fl, self.fillable_only)], s, mouse);
        let list = [b[0], b[1] + 32.0 * s, left_w, b[3] - 62.0 * s];
        Self::inset(ui, list, s);
        let row_h = 52.0 * s;
        self.rows = (((list[3] - 12.0 * s) / row_h).floor() as usize).max(1);
        self.row = self.row.min(orders.len().saturating_sub(self.rows));
        if orders.is_empty() {
            let t = if self.orders.is_empty() { tr("No one is asking for anything yet: post the first buy order.") } else { tr("You have nothing these buy orders want.") };
            ui.label_fit(t, list[0] + 16.0 * s, list[1] + 16.0 * s, list[2] - 32.0 * s, font(13.0), false, color::TEXT_MUTED);
        }
        let snow = self.server_now();
        for (i, (o, slot)) in orders.iter().skip(self.row).take(self.rows).enumerate() {
            let rr = [list[0] + 6.0 * s, list[1] + 6.0 * s + i as f32 * row_h, list[2] - 12.0 * s, row_h - 4.0 * s];
            Self::row_back(ui, rr, i, mouse, s);
            let gold = o.currency == 0;
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let note = self.average_note(o.item_type, gold).unwrap_or_default();
            self.item(ui, ir, o.item_type as i32, 0, [0; 4], "", None, mouse, s, &note);
            let tx = ir[0] + ir[2] + 10.0 * s;
            let text_w = rr[2] - (tx - rr[0]) - 230.0 * s;
            let wanted = (o.qty - o.filled).max(0);
            ui.label_fit(&name_of(ui.data, o.item_type as i32), tx, rr[1] + 6.0 * s, text_w, font(14.0), true, color::TEXT);
            let mut sub = tn!(wanted, "{buyer} wants {n} more · {time} left|{buyer} wants {n} more · {time} left", buyer = o.buyer, time = left(o.end as i64 - snow));
            if matches!(slot, Some(Pick::Vault(..))) && !self.is_me(&o.buyer) {
                sub = format!("{sub} · {}", tr("yours is in your vault"));
            }
            ui.label_fit(&sub, tx, rr[1] + 26.0 * s, text_w, font(12.0), false, color::TEXT_MUTED);
            let price = amount(o.price, gold);
            let pw = ui.measure(&price, font(15.0), true);
            let px = rr[0] + rr[2] - 120.0 * s - pw;
            ui.label(&price, px, rr[1] + 5.0 * s, font(15.0), true, if gold { color::GOLD } else { color::ACCENT });
            let each = tr("each");
            let ew = ui.measure(each, font(11.5), false);
            ui.label(each, rr[0] + rr[2] - 120.0 * s - ew, rr[1] + 27.0 * s, font(11.5), false, color::TEXT_MUTED);
            let bb = [rr[0] + rr[2] - 108.0 * s, rr[1] + 8.0 * s, 102.0 * s, rr[3] - 16.0 * s];
            if self.is_me(&o.buyer) {
                ui.button(bb, tr("Cancel"), Kind::Danger, inside(bb, mouse), s * 0.8);
                self.hits.push((Hit::CancelOrder(o.id), bb));
            } else if let Some(slot) = *slot {
                let confirming = self.confirm.is_some_and(|(c, _)| c == Confirm::Fill(o.id));
                ui.button(bb, if confirming { tr("Confirm") } else { tr("Sell one") }, if confirming { Kind::Danger } else { Kind::Primary }, inside(bb, mouse), s * 0.8);
                self.hits.push((Hit::Fill(o.id, slot), bb));
            } else {
                let t = tr("None to sell");
                let tw = ui.measure(t, font(12.0), false);
                ui.label(t, bb[0] + (bb[2] - tw) / 2.0, bb[1] + 8.0 * s, font(12.0), false, color::TEXT_MUTED);
            }
        }
        self.pager(ui, b[0], list[1] + list[3] + 4.0 * s, orders.len(), s, mouse);

        // The form for a new buy order.
        let px = b[0] + left_w + 20.0 * s;
        let pr = [px, b[1], b[0] + b[2] - px, b[3]];
        Self::inset(ui, pr, s);
        let (ix, iw) = (pr[0] + 16.0 * s, pr[2] - 32.0 * s);
        let mut y = pr[1] + 12.0 * s;
        ui.label(tr("Post a buy order"), ix, y, font(15.0), true, color::TEXT);
        y += 26.0 * s;
        let qr = [ix, y, iw, 32.0 * s];
        let q = self.order_query.clone();
        Self::field(ui, qr, &q, tr("Find an item to buy"), self.focus == Focus::OrderSearch, s, now);
        self.hits.push((Hit::Focus(Focus::OrderSearch), qr));
        y += 40.0 * s;
        let data = ui.data;
        let found = self.found(data);
        let cell = ((iw - 7.0 * 5.0 * s) / FOUND as f32).min(44.0 * s);
        if found.is_empty() {
            let t = if self.order_query.trim().chars().count() < 2 { tr("Type part of its name.") } else { tr("No item by that name.") };
            ui.label(t, ix, y + 12.0 * s, font(12.5), false, color::TEXT_MUTED);
        }
        for (i, item) in found.iter().enumerate() {
            let cr = [ix + i as f32 * (cell + 5.0 * s), y, cell, cell];
            let picked = self.order_item == Some(*item);
            self.item(ui, cr, *item as i32, 0, [0; 4], "", if picked { Some(color::GOOD) } else { None }, mouse, s, "");
            if picked {
                theme::fill(ui.renderer, [cr[0] + s, cr[1] + s, cr[2] - 2.0 * s, cr[3] - 2.0 * s], 4.0 * s, color::GOOD, 0.2);
            }
            self.hits.push((Hit::OrderPick(*item), cr));
        }
        y += cell + 10.0 * s;
        let gold = self.order_gold;
        match self.order_item {
            Some(item) => {
                self.want_sales = Some(item);
                let ir = [ix, y, 36.0 * s, 36.0 * s];
                self.item(ui, ir, item as i32, 0, [0; 4], "", Some(color::ACCENT), mouse, s, "");
                ui.label_fit(&name_of(ui.data, item as i32), ix + 46.0 * s, y + 1.0 * s, iw - 46.0 * s, font(14.0), true, color::TEXT);
                let p = self.prices.get(&(item, gold)).or_else(|| self.prices.get(&(item, !gold))).cloned();
                match p {
                    Some(p) => {
                        let g = p.currency == 0;
                        let t = tn!(p.count, "Average of the last sale: {amount}|Average of the last {n} sales: {amount}", amount = amount(p.average, g));
                        let use_label = tr("Use it");
                        let cw = Self::chips_width(ui, &[use_label], s);
                        ui.label_fit(&t, ix + 46.0 * s, y + 20.0 * s, iw - 52.0 * s - cw, font(12.0), false, color::TEXT_MUTED);
                        self.chips(ui, ix + iw - cw, y + 14.0 * s, &[(Hit::SetOrderPrice(p.average, g), use_label, false)], s, mouse);
                    }
                    None => ui.label_fit(tr("No sales of this item yet."), ix + 46.0 * s, y + 20.0 * s, iw - 46.0 * s, font(12.0), false, color::TEXT_MUTED),
                }
            }
            None => ui.label_fit(tr("Pick the item you want from those found."), ix, y + 10.0 * s, iw, font(12.5), false, color::TEXT_MUTED),
        }
        y += 46.0 * s;
        ui.label(if gold { tr("Price each in gold") } else { tr("Price each in fame") }, ix, y, font(12.0), true, color::TEXT_DIM);
        if self.gold_tax > 0 {
            let (fl, gl) = (tr("Fame"), tr("Gold"));
            let cw = Self::chips_width(ui, &[fl, gl], s);
            self.chips(ui, ix + iw - cw, y - 5.0 * s, &[(Hit::OrderCurrency(false), fl, !gold), (Hit::OrderCurrency(true), gl, gold)], s, mouse);
        }
        let price_r = [ix, y + 20.0 * s, iw, 32.0 * s];
        let op = self.order_price.clone();
        self.amount_field(ui, price_r, &op, if gold { tr("How much gold?") } else { tr("How much fame?") }, Focus::OrderPrice, s, now);
        y += 62.0 * s;
        ui.label(tr("How many"), ix, y, font(12.0), true, color::TEXT_DIM);
        let max = self.max_order_qty.max(1);
        let qtys: Vec<(Hit, String, bool)> = QTYS.iter().filter(|&&q| q <= max).map(|&q| (Hit::OrderQty(q), q.to_string(), q == self.order_qty)).collect();
        let qref: Vec<(Hit, &str, bool)> = qtys.iter().map(|(h, l, on)| (*h, l.as_str(), *on)).collect();
        self.chips(ui, ix + 90.0 * s, y - 4.0 * s, &qref, s, mouse);
        y += 30.0 * s;
        ui.label(tr("Lasts"), ix, y, font(12.0), true, color::TEXT_DIM);
        let days: Vec<(Hit, String, bool)> = DAYS.iter().map(|&d| (Hit::OrderDays(d), tn!(d, "{n} day|{n} days"), d == self.order_days)).collect();
        let dref: Vec<(Hit, &str, bool)> = days.iter().map(|(h, l, on)| (*h, l.as_str(), *on)).collect();
        self.chips(ui, ix + 90.0 * s, y - 4.0 * s, &dref, s, mouse);
        y += 34.0 * s;
        let price: i64 = self.order_price.parse().unwrap_or(0);
        if price > 0 {
            let total = (price * i64::from(self.order_qty.max(1))).min(i64::from(i32::MAX)) as i32;
            let t = tf!("You pay {amount} now: what isn't bought comes back.", amount = amount(total, gold));
            ui.label_fit(&t, ix, y, iw, font(12.5), true, if gold { color::GOLD } else { color::ACCENT });
        }
        let pb = [ix, pr[1] + pr[3] - 54.0 * s, iw, 42.0 * s];
        ui.button(pb, tr("Post buy order"), Kind::Primary, inside(pb, mouse), s);
        self.hits.push((Hit::PostOrder, pb));
    }

    #[allow(clippy::too_many_arguments)]
    fn draw_sell(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        let font = |size: f32| (size * s).round().max(9.0);
        let left_w = 420.0 * s;
        // Where from: the inventory or the vault.
        self.chips(ui, b[0], b[1], &[(Hit::Source(false), tr("Inventory"), !self.from_vault), (Hit::Source(true), tr("Vault"), self.from_vault)], s, mouse);
        let cell = 48.0 * s;
        let gap = 6.0 * s;
        let gy = b[1] + 36.0 * s;
        // the price check takes the column's foot
        let check_h = if self.deals { 196.0 * s } else { 0.0 };
        let mut items: Vec<(Pick, i32, [u32; 4], String)> = Vec::new();
        if self.from_vault {
            for &(chest, slot, item, imprints) in &self.vault {
                items.push((Pick::Vault(chest, slot), item, imprints, tf!("In vault chest {n}", n = chest + 1)));
            }
        } else {
            for (slot, item) in Self::inventory(me) {
                items.push((Pick::Inv(slot), item, [0; 4], if slot < 12 { tf!("Inventory slot {n}", n = slot - 3) } else { tf!("Backpack slot {n}", n = slot - 11) }));
            }
        }
        let cols = ((left_w + gap) / (cell + gap)).floor().max(1.0) as usize;
        let max_rows = ((b[3] - 36.0 * s - 30.0 * s - check_h) / (cell + gap)).floor().max(1.0) as usize;
        if items.is_empty() {
            let t = if self.from_vault && self.vault_asked {
                tr("Looking in your vault...")
            } else if self.from_vault {
                tr("Your vault is empty, or open: list from it once you've left it.")
            } else {
                tr("Your inventory is empty.")
            };
            ui.label(t, b[0], gy + 6.0 * s, font(13.0), false, color::TEXT_MUTED);
        }
        let start = if self.from_vault { self.row * cols } else { 0 };
        self.rows = max_rows;
        for (i, (pick, item, imprints, note)) in items.iter().skip(start).take(cols * max_rows).enumerate() {
            let sr = [b[0] + (i % cols) as f32 * (cell + gap), gy + (i / cols) as f32 * (cell + gap), cell, cell];
            let picked = self.pick.is_some_and(|(p, _)| p == *pick);
            let untradeable = ui.data.objects.get(&(*item as u16)).is_some_and(|d| d.untradeable());
            let item_data = self.pick_data(me, *pick);
            self.item(ui, sr, *item, 0, *imprints, &item_data, if picked { Some(color::GOOD) } else { None }, mouse, s, note);
            if picked {
                theme::fill(ui.renderer, [sr[0] + s, sr[1] + s, sr[2] - 2.0 * s, sr[3] - 2.0 * s], 4.0 * s, color::GOOD, 0.2);
            }
            if untradeable {
                theme::fill(ui.renderer, sr, 5.0 * s, 0x000000, 0.6);
            } else {
                self.hits.push((Hit::Pick(*pick), sr));
            }
        }
        if self.from_vault && items.len() > cols * max_rows {
            let total_rows = items.len().div_ceil(cols);
            self.row = self.row.min(total_rows.saturating_sub(max_rows));
            self.pager(ui, b[0], b[1] + b[3] - check_h - 26.0 * s, total_rows, s, mouse);
        }
        // Remember the item behind an inventory pick, for the summary.
        if let Some((Pick::Inv(slot), _)) = self.pick {
            if let Some(&(_, item, _, _)) = items.iter().find(|(p, ..)| *p == Pick::Inv(slot)) {
                self.pick = Some((Pick::Inv(slot), item));
            } else {
                self.pick = None;
            }
        }
        if self.deals {
            let picked = self.pick.map(|(_, i)| i).filter(|&i| i > 0).map(|i| i as u16);
            self.draw_price_check(ui, [b[0], b[1] + b[3] - check_h, left_w, check_h], picked, s, mouse);
        }

        // The listing: the item, fixed price or auction, the price, the days, what we'd get.
        let px = b[0] + left_w + 24.0 * s;
        let pr = [px, b[1], b[0] + b[2] - px, b[3]];
        Self::inset(ui, pr, s);
        let ix = pr[0] + 18.0 * s;
        let iw = pr[2] - 36.0 * s;
        let mut y = pr[1] + 16.0 * s;
        match self.pick {
            Some((pick, item)) if item > 0 => {
                let item_data = self.pick_data(me, pick);
                let ir = [ix, y, 56.0 * s, 56.0 * s];
                self.item(ui, ir, item, 0, [0; 4], &item_data, Some(color::ACCENT), mouse, s, "");
                ui.label_fit(&crate::shiny::name(name_of(ui.data, item), &item_data), ix + 68.0 * s, y + 8.0 * s, iw - 68.0 * s, font(16.0), true, color::TEXT);
                let tier = tier_label(ui.data, item);
                let sub = if self.from_vault { tf!("{tier} · from your vault", tier) } else { tf!("{tier} · from your inventory", tier) };
                ui.label(sub.trim_start_matches(" · "), ix + 68.0 * s, y + 32.0 * s, font(12.0), false, color::TEXT_MUTED);
            }
            _ => ui.label(tr("Pick an item on the left to sell it."), ix, y + 18.0 * s, font(14.0), false, color::TEXT_MUTED),
        }
        y += 72.0 * s;
        let auction = self.sell_auction && self.deals;
        if self.deals {
            self.chips(ui, ix, y, &[(Hit::Auction(false), tr("Fixed price"), !auction), (Hit::Auction(true), tr("Auction"), auction)], s, mouse);
            y += 34.0 * s;
        }
        let gold = self.sell_gold;
        let price_label = match (auction, gold) {
            (true, true) => tr("Starting bid in gold"),
            (true, false) => tr("Starting bid in fame"),
            (false, true) => tr("Price in gold"),
            (false, false) => tr("Price in fame"),
        };
        ui.label(price_label, ix, y, font(12.0), true, color::TEXT_DIM);
        if self.gold_tax > 0 {
            // for fame or for gold, beside the label
            let (fl, gl) = (tr("Fame"), tr("Gold"));
            let cw = Self::chips_width(ui, &[fl, gl], s);
            self.chips(ui, ix + iw - cw, y - 6.0 * s, &[(Hit::Currency(false), fl, !gold), (Hit::Currency(true), gl, gold)], s, mouse);
        }
        let fr = [ix, y + 20.0 * s, iw, 34.0 * s];
        let price = self.price.clone();
        self.amount_field(ui, fr, &price, if gold { tr("How much gold?") } else { tr("How much fame?") }, Focus::Price, s, now);
        y += 64.0 * s;
        if auction {
            ui.label(tr("Buy-now price (optional)"), ix, y, font(12.0), true, color::TEXT_DIM);
            let br = [ix, y + 20.0 * s, iw, 34.0 * s];
            let buyout = self.buyout.clone();
            self.amount_field(ui, br, &buyout, tr("None: bids only"), Focus::Buyout, s, now);
            y += 64.0 * s;
        }
        ui.label(tr("Lasts"), ix, y, font(12.0), true, color::TEXT_DIM);
        let days: Vec<(Hit, String, bool)> = DAYS.iter().map(|&d| (Hit::Days(d), tn!(d, "{n} day|{n} days"), d == self.days)).collect();
        let days_ref: Vec<(Hit, &str, bool)> = days.iter().map(|(h, l, on)| (*h, l.as_str(), *on)).collect();
        self.chips(ui, ix + 60.0 * s, y - 4.0 * s, &days_ref, s, mouse);
        y += 32.0 * s;
        if self.deals && !auction {
            // Accept offers: a box ticked by default
            let on = !self.sell_no_offers;
            let label = tr("Accept offers");
            let bs = 18.0 * s;
            let hit = [ix, y - 2.0 * s, bs + 10.0 * s + ui.measure(label, font(12.5), true), bs + 4.0 * s];
            let over = inside(hit, mouse);
            let bx = [ix, y, bs, bs];
            theme::fill(ui.renderer, bx, 4.0 * s, if on { color::ACCENT } else { color::FIELD }, 1.0);
            theme::frame(ui.renderer, bx, 4.0 * s, s.max(1.0), (if on || over { color::ACCENT } else { color::BORDER_HI }, 1.0), ((color::FIELD, 0.0), (color::FIELD, 0.0)));
            if on {
                theme::fill(ui.renderer, [bx[0] + 5.0 * s, bx[1] + 5.0 * s, bs - 10.0 * s, bs - 10.0 * s], 2.0 * s, color::ACCENT_TEXT, 1.0);
            }
            ui.label(label, ix + bs + 10.0 * s, y + (bs - font(12.5) * 1.22) / 2.0, font(12.5), true, if on { color::TEXT } else { color::TEXT_DIM });
            self.hits.push((Hit::TakeOffers, hit));
            y += 30.0 * s;
        }
        let p: i32 = self.price.parse().unwrap_or(0);
        let tax = self.tax_of(gold);
        if auction {
            if p > 0 {
                let t = tf!("Bids start at {amount}; the highest wins when it ends ({tax}% tax).", amount = amount(p, gold), tax);
                ui.label_fit(&t, ix, y, iw, font(12.5), false, color::TEXT_DIM);
            }
        } else if p > 0 {
            let net = p - (p as i64 * tax as i64 / 100) as i32;
            let (pays, gets) = if gold {
                (tf!("Buyers pay {price} gold", price = fame(p)), tf!("You get {net} gold ({tax}% tax)", net = fame(net), tax))
            } else {
                (tf!("Buyers pay {price} fame", price = fame(p)), tf!("You get {net} fame ({tax}% tax)", net = fame(net), tax))
            };
            ui.label(&pays, ix, y, font(13.0), false, color::TEXT_DIM);
            ui.label(&gets, ix, y + 20.0 * s, font(14.0), true, if gold { color::GOLD } else { color::ACCENT });
        }
        let mine = self.listings.iter().filter(|l| self.mine(l)).count();
        let sy = pr[1] + pr[3] - 92.0 * s;
        ui.label(&tf!("{mine} of {limit} listings in use", mine, limit = self.limit), ix, sy, font(12.0), false, color::TEXT_MUTED);
        if self.slot_price > 0 {
            let confirming = self.confirm.is_some_and(|(c, _)| c == Confirm::Slot);
            let label = if confirming { tf!("Confirm: {price} fame", price = fame(self.slot_price)) } else { tf!("+1 slot: {price} fame", price = fame(self.slot_price)) };
            let bw = ui.measure(&label, font(12.0), true) + 24.0 * s;
            let sb = [pr[0] + pr[2] - 18.0 * s - bw, sy - 6.0 * s, bw, 26.0 * s];
            ui.button(sb, &label, if confirming { Kind::Danger } else { Kind::Secondary }, inside(sb, mouse), s * 0.75);
            self.hits.push((Hit::BuySlot, sb));
        }
        let lb = [ix, pr[1] + pr[3] - 66.0 * s, iw, 44.0 * s];
        ui.button(lb, if auction { tr("Start the auction") } else { tr("List on the Marketplace") }, Kind::Primary, inside(lb, mouse), s);
        self.hits.push((Hit::List, lb));
    }

    fn draw_mine(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let now = self.server_now();
        let mine: Vec<MarketListing> = self.listings.iter().filter(|l| self.mine(l)).cloned().collect();
        Self::inset(ui, b, s);
        if mine.is_empty() {
            ui.label(tr("You're not selling anything. List an item on the Sell tab."), b[0] + 16.0 * s, b[1] + 16.0 * s, font(14.0), false, color::TEXT_MUTED);
        }
        let row_h = 52.0 * s;
        // as many rows as fit, less a line for the pager when they don't all
        let mut fit = ((b[3] - 6.0 * s) / row_h).floor().max(1.0) as usize;
        if mine.len() > fit {
            fit = ((b[3] - 40.0 * s) / row_h).floor().max(1.0) as usize;
        }
        self.rows = fit;
        self.row = self.row.min(mine.len().saturating_sub(1) / fit * fit);
        for (i, l) in mine.iter().enumerate().skip(self.row).take(fit) {
            let i = i - self.row;
            let rr = [b[0] + 6.0 * s, b[1] + 6.0 * s + i as f32 * row_h, b[2] - 12.0 * s, row_h - 4.0 * s];
            if i % 2 == 0 {
                theme::fill(ui.renderer, rr, 6.0 * s, 0xFFFFFF, 0.025);
            }
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let item_data = self.data_of(l.id);
            self.item(ui, ir, l.item_type as i32, l.stack, [l.offensive as u32, l.defensive as u32, l.misc as u32, 0], &item_data, None, mouse, s, "");
            let tx = ir[0] + ir[2] + 12.0 * s;
            let tw = rr[2] - (tx - rr[0]) - 130.0 * s;
            ui.label_fit(&crate::shiny::name(name_of(ui.data, l.item_type as i32), &item_data), tx, rr[1] + 6.0 * s, tw, font(14.0), true, color::TEXT);
            let gold = self.gold.contains(&l.id);
            let time = left(l.end as i64 - now);
            let auction = self.auctions.get(&l.id);
            let (line, col) = match auction {
                Some(a) if a.top_bid > 0 => (tf!("Top bid {amount} by {bidder} · {time} left", amount = amount(a.top_bid, gold), bidder = a.top_bidder, time), color::GOOD),
                Some(_) => (tf!("Auction from {amount} · no bids yet · {time} left", amount = amount(l.price, gold), time), color::TEXT_MUTED),
                None => {
                    let net = l.price - (l.price as i64 * self.tax_on(l.id) as i64 / 100) as i32;
                    let (price, net) = (fame(l.price), fame(net));
                    let mut line = if gold { tf!("{price} gold · you get {net} · {time} left", price, net, time) } else { tf!("{price} fame · you get {net} · {time} left", price, net, time) };
                    let offers = self.offers_in.iter().filter(|o| o.listing == l.id).count();
                    if offers > 0 {
                        line = format!("{line} · {}", tn!(offers, "{n} offer|{n} offers"));
                    }
                    (line, if offers > 0 { color::GOOD } else { color::TEXT_MUTED })
                }
            };
            ui.label_fit(&line, tx, rr[1] + 26.0 * s, tw, font(12.0), false, col);
            let bb = [rr[0] + rr[2] - 118.0 * s, rr[1] + 8.0 * s, 112.0 * s, rr[3] - 16.0 * s];
            if auction.is_some_and(|a| a.top_bid > 0) {
                let t = tr("Has bids");
                let w = ui.measure(t, font(12.0), true);
                ui.label(t, bb[0] + (bb[2] - w) / 2.0, bb[1] + 8.0 * s, font(12.0), true, color::TEXT_MUTED);
            } else {
                ui.button(bb, tr("Take back"), Kind::Danger, inside(bb, mouse), s * 0.85);
                self.hits.push((Hit::Cancel(l.id), bb));
            }
        }
        self.pager(ui, b[0] + 10.0 * s, b[1] + b[3] - 30.0 * s, mine.len(), s, mouse);
    }

    /// Offers on our listings (to accept or turn down), and ours (to take back).
    fn draw_offers(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let now = self.server_now();
        let half = (b[3] - 12.0 * s) / 2.0;
        let row_h = 48.0 * s;
        // Offers on our listings.
        ui.label(tr("Offers on your listings"), b[0], b[1], font(13.0), true, color::TEXT_DIM);
        let top = [b[0], b[1] + 22.0 * s, b[2], half - 22.0 * s];
        Self::inset(ui, top, s);
        let ins: Vec<MarketOfferIn> = self.offers_in.clone();
        if ins.is_empty() {
            ui.label(tr("No one has made an offer on your listings."), top[0] + 16.0 * s, top[1] + 14.0 * s, font(13.0), false, color::TEXT_MUTED);
        }
        let fit = (((top[3] - 8.0 * s) / row_h).floor() as usize).max(1);
        for (i, o) in ins.iter().take(fit).enumerate() {
            let Some(l) = self.listings.iter().find(|l| l.id == o.listing).cloned() else { continue };
            let rr = [top[0] + 6.0 * s, top[1] + 4.0 * s + i as f32 * row_h, top[2] - 12.0 * s, row_h - 4.0 * s];
            Self::row_back(ui, rr, i, mouse, s);
            let gold = self.gold.contains(&l.id);
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let item_data = self.data_of(l.id);
            self.item(ui, ir, l.item_type as i32, l.stack, [l.offensive as u32, l.defensive as u32, l.misc as u32, 0], &item_data, None, mouse, s, "");
            let tx = ir[0] + ir[2] + 10.0 * s;
            let tw = rr[2] - (tx - rr[0]) - 220.0 * s;
            ui.label_fit(&crate::shiny::name(name_of(ui.data, l.item_type as i32), &item_data), tx, rr[1] + 4.0 * s, tw, font(13.5), true, color::TEXT);
            let auction = self.auctions.contains_key(&l.id);
            let line = if auction {
                tf!("{bidder} leads with {amount} · ends in {time}", bidder = o.bidder, amount = amount(o.amount, gold), time = left(l.end as i64 - now))
            } else {
                tf!("{bidder} offers {amount} · you asked {price}", bidder = o.bidder, amount = amount(o.amount, gold), price = amount(l.price, gold))
            };
            ui.label_fit(&line, tx, rr[1] + 23.0 * s, tw, font(12.0), false, if gold { color::GOLD } else { color::ACCENT });
            if auction {
                let t = tr("Wins when it ends");
                let w = ui.measure(t, font(12.0), false);
                ui.label(t, rr[0] + rr[2] - w - 12.0 * s, rr[1] + 14.0 * s, font(12.0), false, color::TEXT_MUTED);
            } else {
                let (b1, b2) = ([rr[0] + rr[2] - 204.0 * s, rr[1] + 6.0 * s, 98.0 * s, rr[3] - 12.0 * s], [rr[0] + rr[2] - 100.0 * s, rr[1] + 6.0 * s, 94.0 * s, rr[3] - 12.0 * s]);
                let confirming = self.confirm.is_some_and(|(c, _)| c == Confirm::Accept(o.id));
                ui.button(b1, if confirming { tr("Confirm") } else { tr("Accept") }, if confirming { Kind::Danger } else { Kind::Primary }, inside(b1, mouse), s * 0.8);
                self.hits.push((Hit::Accept(o.id), b1));
                ui.button(b2, tr("Decline"), Kind::Secondary, inside(b2, mouse), s * 0.8);
                self.hits.push((Hit::Decline(o.id), b2));
            }
        }
        if ins.len() > fit {
            let t = tf!("And {n} more", n = ins.len() - fit);
            ui.label(&t, top[0] + 16.0 * s, top[1] + top[3] - 18.0 * s, font(11.5), false, color::TEXT_MUTED);
        }

        // Ours.
        let y = b[1] + half + 12.0 * s;
        ui.label(&tf!("Your offers and bids ({n}/{limit})", n = self.my_offers.len(), limit = self.max_offers), b[0], y, font(13.0), true, color::TEXT_DIM);
        let bottom = [b[0], y + 22.0 * s, b[2], b[1] + b[3] - y - 22.0 * s];
        Self::inset(ui, bottom, s);
        let mine: Vec<MarketMyOffer> = self.my_offers.clone();
        if mine.is_empty() {
            ui.label(tr("You haven't made any offers. Make one from Browse."), bottom[0] + 16.0 * s, bottom[1] + 14.0 * s, font(13.0), false, color::TEXT_MUTED);
        }
        let fit = (((bottom[3] - 8.0 * s) / row_h).floor() as usize).max(1);
        for (i, o) in mine.iter().take(fit).enumerate() {
            let Some(l) = self.listings.iter().find(|l| l.id == o.listing).cloned() else { continue };
            let rr = [bottom[0] + 6.0 * s, bottom[1] + 4.0 * s + i as f32 * row_h, bottom[2] - 12.0 * s, row_h - 4.0 * s];
            Self::row_back(ui, rr, i, mouse, s);
            let gold = self.gold.contains(&l.id);
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let item_data = self.data_of(l.id);
            self.item(ui, ir, l.item_type as i32, l.stack, [l.offensive as u32, l.defensive as u32, l.misc as u32, 0], &item_data, None, mouse, s, "");
            let tx = ir[0] + ir[2] + 10.0 * s;
            let tw = rr[2] - (tx - rr[0]) - 130.0 * s;
            ui.label_fit(&crate::shiny::name(name_of(ui.data, l.item_type as i32), &item_data), tx, rr[1] + 4.0 * s, tw, font(13.5), true, color::TEXT);
            let auction = self.auctions.contains_key(&l.id);
            let time = left(l.end as i64 - now);
            let line = if auction {
                tf!("Your bid of {amount} leads · ends in {time}", amount = amount(o.amount, gold), time)
            } else {
                tf!("You offered {amount} to {seller} · asking {price} · {time} left", amount = amount(o.amount, gold), seller = l.seller, price = amount(l.price, gold), time)
            };
            ui.label_fit(&line, tx, rr[1] + 23.0 * s, tw, font(12.0), false, if gold { color::GOLD } else { color::ACCENT });
            let bb = [rr[0] + rr[2] - 118.0 * s, rr[1] + 6.0 * s, 112.0 * s, rr[3] - 12.0 * s];
            if auction {
                let t = tr("Leading");
                let w = ui.measure(t, font(12.0), true);
                ui.label(t, bb[0] + (bb[2] - w) / 2.0, bb[1] + 8.0 * s, font(12.0), true, color::GOOD);
            } else {
                ui.button(bb, tr("Take back"), Kind::Danger, inside(bb, mouse), s * 0.8);
                self.hits.push((Hit::Withdraw(o.id), bb));
            }
        }
    }

    fn draw_box(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let now = self.server_now();
        let list = [b[0], b[1], b[2], b[3] - 50.0 * s];
        Self::inset(ui, list, s);
        if self.boxed.is_empty() {
            ui.label(tr("Your box is empty."), list[0] + 16.0 * s, list[1] + 16.0 * s, font(14.0), false, color::TEXT_MUTED);
        }
        let row_h = 52.0 * s;
        let boxed = self.boxed.clone();
        for (i, it) in boxed.iter().enumerate() {
            let rr = [list[0] + 6.0 * s, list[1] + 6.0 * s + i as f32 * row_h, list[2] - 12.0 * s, row_h - 4.0 * s];
            if rr[1] + rr[3] > list[1] + list[3] {
                break;
            }
            if i % 2 == 0 {
                theme::fill(ui.renderer, rr, 6.0 * s, 0xFFFFFF, 0.025);
            }
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            let item_data = self.shiny_box.get(&it.box_id).cloned().unwrap_or_default();
            self.item(ui, ir, it.item_type as i32, it.stack, [it.offensive as u32, it.defensive as u32, it.misc as u32, 0], &item_data, None, mouse, s, "");
            let tx = ir[0] + ir[2] + 12.0 * s;
            ui.label(&crate::shiny::name(name_of(ui.data, it.item_type as i32), &item_data), tx, rr[1] + 6.0 * s, font(14.0), true, color::TEXT);
            let why = match it.why {
                1 => tr("Bought"),
                2 => tr("Taken back"),
                3 => tr("Didn't sell in time"),
                4 => tr("Kept safe from a character that died"),
                _ => tr("Waiting"),
            };
            ui.label(&format!("{why} · {}", ago(now - it.time as i64)), tx, rr[1] + 26.0 * s, font(12.0), false, color::TEXT_MUTED);
            let bb = [rr[0] + rr[2] - 118.0 * s, rr[1] + 8.0 * s, 112.0 * s, rr[3] - 16.0 * s];
            ui.button(bb, tr("Collect"), Kind::Primary, inside(bb, mouse), s * 0.85);
            self.hits.push((Hit::Collect(it.box_id), bb));
        }
        if !self.boxed.is_empty() {
            let ab = [b[0] + b[2] - 200.0 * s, b[1] + b[3] - 40.0 * s, 200.0 * s, 36.0 * s];
            ui.button(ab, tr("Collect all that fit"), Kind::Primary, inside(ab, mouse), s * 0.9);
            self.hits.push((Hit::CollectAll, ab));
        }
    }

    fn draw_history(&mut self, ui: &mut Ui, b: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        let now = self.server_now();
        Self::inset(ui, b, s);
        if self.history.is_empty() {
            ui.label(tr("Nothing yet."), b[0] + 16.0 * s, b[1] + 16.0 * s, font(14.0), false, color::TEXT_MUTED);
        }
        let row_h = 40.0 * s;
        self.rows = (((b[3] - 40.0 * s) / row_h).floor() as usize).max(1);
        self.row = self.row.min(self.history.len().saturating_sub(self.rows));
        let history: Vec<(MarketHistory, bool)> = self.history.iter().enumerate().skip(self.row).take(self.rows).map(|(i, h)| (h.clone(), self.history_gold.get(i).copied().unwrap_or(false))).collect();
        for (i, (h, gold)) in history.iter().enumerate() {
            let rr = [b[0] + 6.0 * s, b[1] + 6.0 * s + i as f32 * row_h, b[2] - 12.0 * s, row_h - 4.0 * s];
            if i % 2 == 0 {
                theme::fill(ui.renderer, rr, 6.0 * s, 0xFFFFFF, 0.025);
            }
            let ir = [rr[0] + 4.0 * s, rr[1] + 2.0 * s, rr[3] - 4.0 * s, rr[3] - 4.0 * s];
            self.item(ui, ir, h.item_type as i32, 0, [0; 4], "", None, mouse, s, "");
            let name = name_of(ui.data, h.item_type as i32);
            let a = amount(h.price, *gold);
            let (text, col) = match h.kind {
                1 if *gold => (tf!("Listed {name} for {price} gold", name, price = fame(h.price)), color::TEXT_DIM),
                2 if *gold => (tf!("Sold {name} to {buyer} for {price} gold: you got {net}", name, buyer = h.other, price = fame(h.price), net = fame(h.net)), color::GOOD),
                3 if *gold => (tf!("Bought {name} from {seller} for {price} gold", name, seller = h.other, price = fame(h.price)), color::ACCENT),
                1 => (tf!("Listed {name} for {price} fame", name, price = fame(h.price)), color::TEXT_DIM),
                2 => (tf!("Sold {name} to {buyer} for {price} fame: you got {net}", name, buyer = h.other, price = fame(h.price), net = fame(h.net)), color::GOOD),
                3 => (tf!("Bought {name} from {seller} for {price} fame", name, seller = h.other, price = fame(h.price)), color::ACCENT),
                4 => (tf!("Took back {name}", name), color::TEXT_DIM),
                5 => (tf!("{name} didn't sell in time", name), color::TEXT_MUTED),
                6 => (tf!("Offered {amount} for {name}", amount = a, name), color::TEXT_DIM),
                7 => (tf!("Bid {amount} on {name}", amount = a, name), color::TEXT_DIM),
                8 => (tf!("Outbid on {name}: your {amount} came back", name, amount = a), color::TEXT_MUTED),
                9 => (tf!("{seller} turned down your {amount} for {name}", seller = h.other, amount = a, name), color::TEXT_MUTED),
                10 => (tf!("{name} went: your offer of {amount} came back", name, amount = a), color::TEXT_MUTED),
                11 => (tf!("Took back your offer of {amount} for {name}", amount = a, name), color::TEXT_DIM),
                12 => (tf!("Asked to buy {n} × {name} at {amount} each", n = h.net, name, amount = a), color::TEXT_DIM),
                13 => (tf!("Buy order for {name} ended: {n} not bought", name, n = h.net), color::TEXT_MUTED),
                _ => (name, color::TEXT_DIM),
            };
            let tx = ir[0] + ir[2] + 10.0 * s;
            let t = ago(now - h.time as i64);
            let tw = ui.measure(&t, font(12.0), false);
            ui.label_fit(&text, tx, rr[1] + (rr[3] - font(13.0) * 1.22) / 2.0, rr[2] - (tx - rr[0]) - tw - 24.0 * s, font(13.0), true, col);
            ui.label(&t, rr[0] + rr[2] - tw - 10.0 * s, rr[1] + (rr[3] - font(12.0) * 1.22) / 2.0, font(12.0), false, color::TEXT_MUTED);
        }
        self.pager(ui, b[0], b[1] + b[3] - 28.0 * s, self.history.len(), s, mouse);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use bsk_proto::List16;

    fn listing(id: i32, price: i32, start: i32, end: i32, seller: &str) -> MarketListing {
        MarketListing { id, item_type: 1, price, seller: seller.into(), start, end, stack: 0, offensive: 0, defensive: 0, misc: 0 }
    }

    fn answer(listings: Vec<MarketListing>, version: i32, unchanged: bool) -> Event {
        Event::Listings(MarketListings {
            version,
            now: 1000,
            unchanged,
            tax: 5,
            limit: 10,
            slot_price: Some(500),
            listings: List16(listings),
            boxed: List16(Vec::new()),
            history: List16(Vec::new()),
            gold_tax: None,
            listing_currencies: None,
            history_currencies: None,
            fame_tax_removed: None,
            gold_tax_removed: None,
            max_offers: None,
            max_orders: None,
            max_order_qty: None,
            bid_step: None,
            auctions: None,
            orders: None,
            prices: None,
            my_offers: None,
            offers_to_me: None,
            shiny: None,
            shiny_box: None,
            my_taxes: None,
        })
    }

    /// An answer from a 2.6.12 server: the deals' limits, each listing's auction (or none).
    fn with_deals(e: Event, auctions: Vec<MarketAuction>) -> Event {
        let Event::Listings(mut m) = e else { unreachable!() };
        m.gold_tax = Some(10);
        m.listing_currencies = Some(List16(vec![1; m.listings.len()]));
        m.history_currencies = Some(List16(Vec::new()));
        m.fame_tax_removed = Some(0);
        m.gold_tax_removed = Some(0);
        (m.max_offers, m.max_orders, m.max_order_qty, m.bid_step) = (Some(10), Some(10), Some(20), Some(5));
        m.auctions = Some(List16(auctions));
        m.orders = Some(List16(Vec::new()));
        m.prices = Some(List16(Vec::new()));
        m.my_offers = Some(List16(Vec::new()));
        m.offers_to_me = Some(List16(Vec::new()));
        Event::Listings(m)
    }

    fn fixed() -> MarketAuction {
        MarketAuction { auction: false, buyout: 0, top_bid: 0, top_bidder: String::new(), bids: 0, offers: true }
    }

    fn hit(m: &mut Market, h: Hit) -> Vec<Act> {
        m.hits = vec![(h, [0.0, 0.0, 10.0, 10.0])];
        m.click((5.0, 5.0), &GameData::default())
    }

    #[test]
    fn listings_in_gold_are_told_apart_and_sold_for_gold_only_where_the_server_has_it() {
        let mut m = Market { open: true, ..Default::default() };
        let Event::Listings(mut a) = answer(vec![listing(1, 50, 1, 9, "A"), listing(2, 10, 3, 5, "B")], 2, false) else { unreachable!() };
        a.gold_tax = Some(10);
        a.listing_currencies = Some(List16(vec![1, 0]));
        m.event(Event::Listings(a));
        assert!(!m.gold.contains(&1) && m.gold.contains(&2));
        assert_eq!((m.tax_of(false), m.tax_of(true)), (5, 10));
        // selling for gold
        let data = GameData::default();
        m.hits = vec![(Hit::Currency(true), [0.0, 0.0, 10.0, 10.0]), (Hit::List, [20.0, 0.0, 10.0, 10.0])];
        m.click((5.0, 5.0), &data);
        m.pick = Some((Pick::Inv(4), 9));
        m.price = "300".into();
        assert_eq!(m.click((25.0, 5.0), &data), vec![Act::Sell { from_vault: false, chest: 0, slot: 4, price: 300, hours: 0, gold: true, auction: false, buyout: 0, offers: true, deals: false }]);
        // an older server: fame only
        m.event(answer(Vec::new(), 3, false));
        assert!(!m.sell_gold && m.gold.is_empty());
        m.click((5.0, 5.0), &data);
        assert!(!m.sell_gold);
    }

    #[test]
    fn a_hard_mode_characters_listing_keeps_its_own_tax() {
        let mut m = Market { open: true, ..Default::default() };
        let Event::Listings(mut a) = answer(vec![listing(1, 50, 1, 9, "Me"), listing(2, 10, 3, 5, "Me")], 2, false) else { unreachable!() };
        a.my_taxes = Some(List16(vec![bsk_proto::MarketTax { id: 1, tax: 50 }]));
        m.event(Event::Listings(a));
        assert_eq!((m.tax_on(1), m.tax_on(2)), (50, 5));
    }

    #[test]
    fn a_hard_mode_character_sells_only_what_it_sealed_out_of_the_vault() {
        let gear = |slot| bsk_proto::VaultGear { chest: 0, slot, item: 9, offensive: 0, defensive: 0, misc: 0 };
        let seal = |slot| bsk_proto::VaultSeal { chest: 0, slot, class: 0, level: 20, fame: 0, alive: true };
        let contents = || VaultContents {
            chests: List16(vec![bsk_proto::VaultChest { id: -1, x: -1.0, y: -1.0, gift: false }]),
            // a plain item, its own, and another living character's
            items: List16(vec![gear(0), gear(1), gear(2)]),
            hard: None,
            seals: Some(List16(vec![seal(1), seal(2)])),
            own: Some(List16(vec![true, false])),
            shiny: None,
        };
        let slots = |m: &Market| m.vault.iter().map(|v| v.1).collect::<Vec<_>>();
        let mut m = Market { hard: true, ..Default::default() };
        m.vault_contents(contents());
        assert_eq!(slots(&m), [1]);
        let mut m = Market::default();
        let mut c = contents();
        c.own = Some(List16(vec![false, false]));
        m.vault_contents(c);
        assert_eq!(slots(&m), [0]);
    }

    #[test]
    fn fame_and_time_read_as_players_read_them() {
        assert_eq!(fame(1234567), "1,234,567");
        assert_eq!(fame(950), "950");
        assert_eq!(fame(-12000), "-12,000");
        assert_eq!(fame64(3_000_000_000), "3,000,000,000");
        assert_eq!(left(2 * 86400 + 4 * 3600 + 5), "2d 4h");
        assert_eq!(left(3 * 3600 + 20 * 60), "3h 20m");
        assert_eq!(left(30), "1m");
        assert_eq!(left(-5), "ended");
    }

    #[test]
    fn listings_are_kept_until_the_version_moves_and_buying_asks_twice() {
        let mut m = Market { open: true, ..Default::default() };
        assert_eq!(m.ask(0, false), vec![Act::Browse(-1)]);
        m.event(answer(vec![listing(1, 50, 1, 9, "A"), listing(2, 10, 3, 5, "B")], 4, false));
        assert_eq!((m.listings.len(), m.version), (2, 4));
        // unchanged: the listings stay as they were
        m.event(answer(Vec::new(), 4, true));
        assert_eq!(m.listings.len(), 2);
        assert_eq!(m.ask(10, true), vec![Act::Browse(4)]);
        // sorted by price
        m.sort = Sort::Cheapest;
        m.shown = vec![0, 1];
        let ls = &m.listings;
        let mut shown = m.shown.clone();
        shown.sort_by_key(|&i| ls[i].price);
        assert_eq!(shown, vec![1, 0]);
        // Buy: a first click only asks to confirm
        assert!(hit(&mut m, Hit::Buy(2)).is_empty());
        assert_eq!(hit(&mut m, Hit::Buy(2)), vec![Act::Buy(2, 10)]);
    }

    #[test]
    fn a_listing_slot_is_bought_on_the_second_click_at_the_price_shown() {
        let mut m = Market { open: true, ..Default::default() };
        m.event(answer(Vec::new(), 1, false));
        assert_eq!(m.slot_price, 500);
        assert!(hit(&mut m, Hit::BuySlot).is_empty());
        assert_eq!(hit(&mut m, Hit::BuySlot), vec![Act::BuySlot(500)]);
        // the confirmation lapses
        m.now = 0;
        assert!(hit(&mut m, Hit::BuySlot).is_empty());
        m.tick(CONFIRM_MS + 1);
        assert!(hit(&mut m, Hit::BuySlot).is_empty());
        // an older server sends no price: nothing to buy
        let Event::Listings(mut old) = answer(Vec::new(), 1, false) else { unreachable!() };
        old.slot_price = None;
        m.event(Event::Listings(old));
        m.confirm = None;
        assert!(hit(&mut m, Hit::BuySlot).is_empty());
        assert!(hit(&mut m, Hit::BuySlot).is_empty());
    }

    #[test]
    fn a_server_that_never_answers_is_given_up_on() {
        let mut m = Market { open: true, ..Default::default() };
        m.ask(0, false);
        assert!(m.tick(NO_ANSWER + 1).is_empty());
        assert!(m.unsupported);
        assert!(m.message.as_ref().is_some_and(|(_, err)| *err));
    }

    #[test]
    fn an_auctions_row_shows_whos_bidding_and_asks_again_after_each_new_bid() {
        let mut m = Market { open: true, ..Default::default() };
        let auction = |bids: i16| MarketAuction { auction: true, buyout: 0, top_bid: 300, top_bidder: "B".into(), bids, offers: false };
        m.event(with_deals(answer(vec![listing(1, 500, 1, 9, "A"), listing(2, 100, 3, 5, "S")], 2, false), vec![fixed(), auction(2)]));
        m.loaded = true;
        m.asked = 0;
        // clicking the row opens the panel, and the next tick asks for its bids, once
        hit(&mut m, Hit::Bids(2));
        assert_eq!(m.bids_for, Some(2));
        assert_eq!(m.tick(1), vec![Act::Bids(2)]);
        assert!(!m.tick(2).contains(&Act::Bids(2)));
        assert_eq!(m.bids_lines(2), 1);
        let bid = |b: &str, a: i32| MarketBid { bidder: b.into(), amount: a, time: 900 };
        m.event(Event::Bids(MarketBids { listing: 2, bids: List16((0..7).map(|i| bid("B", 300 - i * 10)).collect()) }));
        assert_eq!((m.bids_of(2).map(<[MarketBid]>::len), m.bids_lines(2)), (Some(7), BIDS_SHOWN + 1));
        // a new bid asks again
        m.event(with_deals(answer(vec![listing(1, 500, 1, 9, "A"), listing(2, 100, 3, 5, "S")], 3, false), vec![fixed(), auction(3)]));
        assert_eq!(m.tick(3), vec![Act::Bids(2)]);
        // Escape closes the panel before the window; its row again closes it too
        m.key(KeyCode::Escape, None, &GameData::default());
        assert!(m.open && m.bids_for.is_none());
        hit(&mut m, Hit::Bids(2));
        hit(&mut m, Hit::Bids(2));
        assert!(m.bids_for.is_none());
        // the auction sold: the panel goes
        hit(&mut m, Hit::Bids(2));
        m.event(with_deals(answer(vec![listing(1, 500, 1, 9, "A")], 4, false), vec![fixed()]));
        assert!(m.bids_for.is_none());
    }

    #[test]
    fn shiny_shows_only_shiny_items_while_one_is_for_sale() {
        let mut m = Market { open: true, ..Default::default() };
        let answer = |listings, version, shiny: Vec<bsk_proto::MarketShiny>| {
            let Event::Listings(mut l) = answer(listings, version, false) else { unreachable!() };
            l.shiny = Some(List16(shiny));
            Event::Listings(l)
        };
        let shiny = bsk_proto::MarketShiny { id: 2, data: r#"{"Shiny":[1,40,20,20,0,0,500]}"#.into() };
        m.event(answer(vec![listing(1, 5, 0, 9, "A"), listing(2, 5, 0, 9, "B")], 1, vec![shiny]));
        hit(&mut m, Hit::Shiny);
        assert!(m.only_shiny && m.dirty);
        assert_eq!(m.data_of(1), "");
        assert!(bsk_data::shiny::is(&m.data_of(2)));
        // it sold: the filter goes with the last of them
        m.event(answer(vec![listing(1, 5, 0, 9, "A")], 2, Vec::new()));
        assert!(!m.only_shiny && m.shiny.is_empty());
    }

    #[test]
    fn equipable_shows_only_what_our_class_wears_and_a_second_click_shows_everything() {
        let mut m = Market { open: true, equip_slots: vec![1, 11, 6, 9], ..Default::default() };
        assert!(m.equip_shown(3) && m.equip_shown(0));
        hit(&mut m, Hit::Equipable);
        assert!(m.equipable && m.dirty);
        // a sword and the class's ring show; a dagger and untyped items (potions) don't
        assert!(m.equip_shown(1) && m.equip_shown(9));
        assert!(!m.equip_shown(2) && !m.equip_shown(0));
        hit(&mut m, Hit::Equipable);
        assert!(!m.equipable && m.equip_shown(2));
    }

    #[test]
    fn browse_shows_only_auctions_or_only_fixed_prices_and_a_second_click_shows_both() {
        let mut m = Market { open: true, ..Default::default() };
        let auction = MarketAuction { auction: true, buyout: 0, top_bid: 0, top_bidder: String::new(), bids: 0, offers: false };
        m.event(with_deals(answer(vec![listing(1, 500, 1, 9, "A"), listing(2, 100, 3, 5, "B")], 2, false), vec![fixed(), auction]));
        let shown = |m: &Market| [1, 2].into_iter().filter(|&id| m.sale_shown(id)).collect::<Vec<_>>();
        assert_eq!(shown(&m), vec![1, 2]);
        hit(&mut m, Hit::Sale(Sale::Auction));
        assert_eq!((shown(&m), m.dirty), (vec![2], true));
        hit(&mut m, Hit::Sale(Sale::Fixed));
        assert_eq!(shown(&m), vec![1]);
        hit(&mut m, Hit::Sale(Sale::Fixed));
        assert_eq!((m.sale, shown(&m)), (Sale::Any, vec![1, 2]));
        // an older server has no auctions and no chips: everything shows whatever was picked
        hit(&mut m, Hit::Sale(Sale::Auction));
        m.event(answer(vec![listing(1, 500, 1, 9, "A")], 3, false));
        assert!(!m.deals && m.sale_shown(1));
    }

    #[test]
    fn an_offer_or_a_bid_goes_from_its_bar_and_an_auction_is_bought_at_its_buy_now_price() {
        let mut m = Market { open: true, ..Default::default() };
        let auction = MarketAuction { auction: true, buyout: 900, top_bid: 200, top_bidder: "X".into(), bids: 2, offers: false };
        m.event(with_deals(answer(vec![listing(1, 500, 1, 9, "A"), listing(2, 100, 3, 5, "B")], 2, false), vec![fixed(), auction]));
        assert!(m.deals && m.auctions.contains_key(&2) && !m.auctions.contains_key(&1) && m.no_offers.is_empty());
        // an offer on a fixed price starts empty, typed in, sent
        hit(&mut m, Hit::Offer(1));
        assert_eq!((m.offering, m.focus, m.offer.as_str()), (Some(1), Focus::Offer, ""));
        m.key(KeyCode::KeyA, Some("3x5"), &GameData::default());
        assert_eq!(hit(&mut m, Hit::SendOffer), vec![Act::Offer(1, 35)]);
        // a bid starts at the least it may be: the top bid and 5%
        hit(&mut m, Hit::Offer(2));
        assert_eq!(m.offer, "210");
        assert_eq!(hit(&mut m, Hit::SendOffer), vec![Act::Offer(2, 210)]);
        // Escape closes the bar before the window
        m.key(KeyCode::Escape, None, &GameData::default());
        assert!(m.open && m.offering.is_none());
        // Buy now: at the buy-now price, after a second click
        assert!(hit(&mut m, Hit::Buy(2)).is_empty());
        assert_eq!(hit(&mut m, Hit::Buy(2)), vec![Act::Buy(2, 900)]);
        // an auction without one can't be bought
        let none = MarketAuction { buyout: 0, ..m.auctions[&2].clone() };
        m.auctions.insert(2, none);
        assert!(hit(&mut m, Hit::Buy(2)).is_empty() && hit(&mut m, Hit::Buy(2)).is_empty());
        assert_eq!((min_bid(100, 0, 5), min_bid(100, 10, 5), min_bid(100, 1000, 5)), (100, 11, 1050));
    }

    #[test]
    fn an_auction_is_listed_with_its_buy_now_price_only_where_the_server_has_deals() {
        let mut m = Market { open: true, ..Default::default() };
        m.event(with_deals(answer(Vec::new(), 1, false), Vec::new()));
        m.pick = Some((Pick::Inv(5), 9));
        hit(&mut m, Hit::Auction(true));
        m.price = "100".into();
        m.buyout = "50".into();
        assert!(hit(&mut m, Hit::List).is_empty());
        assert!(m.message.as_ref().is_some_and(|(_, err)| *err));
        m.buyout = "800".into();
        m.days = 1;
        assert_eq!(hit(&mut m, Hit::List), vec![Act::Sell { from_vault: false, chest: 0, slot: 5, price: 100, hours: 24, gold: false, auction: true, buyout: 800, offers: false, deals: true }]);
        // a fixed price, the box unticked: no offers
        hit(&mut m, Hit::Auction(false));
        hit(&mut m, Hit::TakeOffers);
        assert_eq!(hit(&mut m, Hit::List), vec![Act::Sell { from_vault: false, chest: 0, slot: 5, price: 100, hours: 24, gold: false, auction: false, buyout: 0, offers: false, deals: true }]);
        hit(&mut m, Hit::TakeOffers);
        hit(&mut m, Hit::Auction(true));
        // an older server: fixed prices only, and no Wanted or Offers tab
        m.tab = Tab::Offers;
        m.event(answer(Vec::new(), 2, false));
        assert!(!m.deals && !m.sell_auction && m.tab == Tab::Browse);
        assert_eq!(hit(&mut m, Hit::List), vec![Act::Sell { from_vault: false, chest: 0, slot: 5, price: 100, hours: 24, gold: false, auction: false, buyout: 0, offers: true, deals: false }]);
    }

    #[test]
    fn a_buy_order_is_posted_filled_and_accepted_offers_ask_twice() {
        let mut m = Market { open: true, order_qty: 1, order_days: 3, ..Default::default() };
        let Event::Listings(mut a) = with_deals(answer(vec![listing(1, 500, 1, 9, "A")], 2, false), vec![fixed()]) else { unreachable!() };
        a.orders = Some(List16(vec![MarketOrder { id: 7, item_type: 0x0a01, price: 300, currency: 0, qty: 5, filled: 1, buyer: "W".into(), end: 99 }]));
        a.offers_to_me = Some(List16(vec![MarketOfferIn { id: 9, listing: 1, bidder: "O".into(), amount: 450, time: 3 }]));
        m.event(Event::Listings(a));
        assert!(hit(&mut m, Hit::PostOrder).is_empty());
        hit(&mut m, Hit::OrderPick(0x0a02));
        assert_eq!(m.focus, Focus::OrderPrice);
        m.key(KeyCode::KeyA, Some("250"), &GameData::default());
        hit(&mut m, Hit::OrderQty(5));
        hit(&mut m, Hit::OrderCurrency(true));
        assert_eq!(hit(&mut m, Hit::PostOrder), vec![Act::Order { item: 0x0a02, price: 250, qty: 5, hours: 72, gold: true }]);
        // selling to an order: at its price, the second click
        assert!(hit(&mut m, Hit::Fill(7, Pick::Inv(6))).is_empty());
        assert_eq!(hit(&mut m, Hit::Fill(7, Pick::Inv(6))), vec![Act::Fill(7, Pick::Inv(6), 300)]);
        // or from the vault, when the inventory has none
        assert!(m.fill_from(&[(5, 0x0a02)], 0x0a01).is_none());
        m.vault = vec![(2, 3, 0x0a01, [0; 4])];
        assert_eq!(m.fill_from(&[(5, 0x0a02)], 0x0a01), Some(Pick::Vault(2, 3)));
        assert_eq!(m.fill_from(&[(5, 0x0a01)], 0x0a01), Some(Pick::Inv(5)));
        hit(&mut m, Hit::Fill(7, Pick::Vault(2, 3)));
        assert_eq!(hit(&mut m, Hit::Fill(7, Pick::Vault(2, 3))), vec![Act::Fill(7, Pick::Vault(2, 3), 300)]);
        assert!(hit(&mut m, Hit::Accept(9)).is_empty());
        assert_eq!(hit(&mut m, Hit::Accept(9)), vec![Act::Accept(9, 450)]);
        assert_eq!(hit(&mut m, Hit::Decline(9)), vec![Act::Decline(9)]);
        // a price check is asked for once per item
        m.want_sales = Some(0x0a02);
        assert_eq!(m.tick(1), vec![Act::Prices(0x0a02)]);
        assert!(!m.tick(2).contains(&Act::Prices(0x0a02)));
    }
}
