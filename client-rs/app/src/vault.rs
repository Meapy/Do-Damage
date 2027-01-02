//! The vault window: every item in the account's vault chests at once, chest by chest, so the
//! player can find and move items without walking from chest to chest. It opens in the player's own vault (the HUD's chest button, or K) and asks the server for
//! the chests each time it opens (`VaultContentsRequest`, answered by `VaultContents`;
//! `VaultContentsHandler.cs`), and again after each move.
//!
//! Items drag between any two chest slots, and to and from the HUD's inventory beside the window
//! (its slots count as the window's while it's open); a click sends an item across, from a chest
//! to the first free inventory slot or from the inventory to the first free chest slot.
//! Moves are ordinary `InvSwap`s to the chests' object ids, which the server allows from anywhere
//! in the vault for its owner's own chests (`InvSwapHandler.OwnVaultSwap`). A search box dims what
//! doesn't match and hides chests with no match. The gift chests follow the vault chests: items
//! only come out of them, into an empty inventory slot. Gifts past the gift chests' room come last,
//! shown but not taken until a gift chest is emptied (the server then fills it with them). The items can also be laid out as one grid sorted
//! by type, tier or name, each marked with its chest's number. A right-click marks an item's chest
//! in the world (`draw_marker`).
//!
//! The Hard Mode chests (`HardVault.cs`) are a section of their own after the others, in red (first
//! for a Hard Mode character, whose items go only there, and which takes out only those). Before
//! them comes that character's reward chest, a gift chest of its own (both flags: `HardGiftChest`). An empty chest's button moves it to the
//! other section; the chest then stands in the other court, and the marker shows where.

use crate::forge::Category;
use crate::hud::{Layout, SlotKind, Ui};
use crate::i18n::{mark, tf, tn, tr};
use crate::theme::{self, color, Kind};
use bsk_proto::VaultContents;
use bsk_world::{GameObj, World};
use std::collections::{HashMap, HashSet};
use winit::keyboard::KeyCode;

/// What the window asks of the server.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Act {
    /// Everything in the vault.
    Request,
    /// Swap two slots, each (object id, slot, item).
    Swap((i32, u8, i32), (i32, u8, i32)),
    /// Move an empty chest (its number) to the Hard Mode section (true) or back.
    Move(u16, bool),
}

/// A slot the window shows: a chest's (chest, slot) or an inventory slot.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Place {
    Chest(usize, usize),
    Inv(u8),
}

/// How the window lays the items out: chest by chest, or as one grid sorted by what they are
/// (weapons, abilities, armour, rings, the rest; then as `by_tier`), by tier (Enthroned gear,
/// untiered gear, then the highest tier down, the rest last), or by name.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Sort {
    #[default]
    Chest,
    Type,
    Tier,
    Name,
}

const SORTS: [(Sort, &str); 4] = [(Sort::Chest, mark("Chest")), (Sort::Type, mark("Type")), (Sort::Tier, mark("Tier")), (Sort::Name, mark("Name"))];

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Close,
    Search,
    Up,
    Down,
    Sort(Sort),
    Slot(Place),
    /// An empty chest's button: to the other section.
    Move(usize),
    /// The sorted grid's space around its items: a drop there goes into the first free chest slot.
    Grid,
}

/// Rewards past the reward chest's room.
const REWARDS_WAIT: &str = mark("These rewards wait for room: empty the reward chest to bring them out.");

/// The slots of a vault chest.
const SLOTS: usize = 8;
/// How long to wait for an answer before taking it that the server can't (an older one).
const NO_ANSWER: i32 = 5000;
/// How long a chest stays marked, and how close counts as reaching it (tiles).
const MARK_MS: i32 = 12000;
const REACHED: f64 = 1.2;
/// How far the mouse moves before a press on an item becomes a drag (pixels).
const DRAG_PX: f64 = 4.0;
/// The vault chest (`Vault Chest`), the HUD button's picture.
pub const VAULT_CHEST: u16 = 0x0504;

/// Whether this map is a vault, where the window and its button are offered.
pub fn is_vault(map: &str) -> bool {
    map == "Vault"
}

/// A chest marked in the world: its number, where it stands, since when, and in which map.
struct Marker {
    chest: usize,
    x: f64,
    y: f64,
    since: i32,
    map: String,
}

/// A vault chest as the server described it: its object id and position, in our own vault.
#[derive(Clone, Copy, Debug)]
struct Chest {
    id: i32,
    pos: Option<(f64, f64)>,
    gift: bool,
    /// In the Hard Mode section.
    hard: bool,
}

/// Who sealed an item (`VaultSeal`): class, level, base fame, and whether they live.
type Seal = (u16, i32, i32, bool);

/// The vault window.
#[derive(Default)]
pub struct Vault {
    pub open: bool,
    chests: Vec<Chest>,
    /// Each chest's slots: the item and its imprints.
    items: Vec<[Option<(i32, [u32; 4])>; SLOTS]>,
    /// The items Hard Mode characters sealed, by chest and slot.
    seals: HashMap<(usize, usize), Seal>,
    /// The Shiny items' data, by chest and slot.
    shinies: HashMap<(usize, usize), String>,
    /// The sealed items the character we play put there itself: it may take them back.
    own: HashSet<(usize, usize)>,
    /// Whether the server has a Hard Mode section (an older one doesn't say), and whether we play
    /// a Hard Mode character.
    sections: bool,
    hard: bool,
    /// The chest being moved to the other section, until the answer.
    moving: Option<usize>,
    loaded: bool,
    /// When we last asked, while no answer has come.
    asked: Option<i32>,
    /// The server never answered: it doesn't know the request.
    unsupported: bool,
    query: String,
    sort: Sort,
    /// The chests shown (by number), and the sorted grid's items (chest, slot), matching the
    /// search; `sorted` is redone at the next draw when `dirty`.
    shown: Vec<usize>,
    sorted: Vec<(usize, usize)>,
    dirty: bool,
    /// Which category each slot type belongs to (`forge::slot_categories`).
    kinds: HashMap<i32, Category>,
    /// The first row drawn, how many rows and columns fit, and how many rows there are.
    row: usize,
    rows: usize,
    cols: usize,
    total_rows: usize,
    rect: Option<[f32; 4]>,
    hits: Vec<(Hit, [f32; 4])>,
    hover: Option<(Place, i32, [u32; 4])>,
    /// Our id and inventory when last drawn: (slot, item, imprints) for slots 4-11, and the
    /// backpack's 12-19 when we have one.
    me: i32,
    inventory: Vec<(u8, i32, [u32; 4])>,
    backpack: bool,
    /// A press on an item: where, and from which slot; a drag once the mouse moves.
    press: Option<(Place, (f64, f64))>,
    mouse: (f64, f64),
    /// What went wrong with the last move.
    message: Option<String>,
    marker: Option<Marker>,
    map: String,
    now: i32,
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

impl Vault {
    /// Opens the window and asks for the vault as it is now.
    pub fn show(&mut self, now: i32) -> Option<Act> {
        self.open = true;
        self.row = 0;
        self.press = None;
        self.message = None;
        if self.unsupported {
            return None;
        }
        self.asked = Some(now);
        Some(Act::Request)
    }

    /// A new connection: forget the vault and whether the server knows the request (the sort
    /// stays as the player chose it).
    /// A new world: the search starts empty (the sort stays).
    pub fn clear_search(&mut self) {
        if !self.query.is_empty() {
            self.query.clear();
            self.dirty = true;
        }
    }

    pub fn reset(&mut self) {
        *self = Vault { sort: self.sort, kinds: std::mem::take(&mut self.kinds), ..Vault::default() };
    }

    /// The server's answer.
    pub fn contents(&mut self, v: VaultContents, data: &bsk_data::GameData) {
        self.asked = None;
        self.loaded = true;
        self.chests = v.chests.iter().map(|c| Chest { id: c.id, pos: (c.id >= 0).then_some((c.x as f64, c.y as f64)), gift: c.gift, hard: false }).collect();
        self.sections = v.hard.is_some();
        for (c, &hard) in self.chests.iter_mut().zip(v.hard.iter().flat_map(|h| h.iter())) {
            c.hard = hard;
        }
        self.seals = v.seals.iter().flat_map(|s| s.iter()).map(|s| ((s.chest as usize, s.slot as usize), (s.class, s.level, s.fame, s.alive))).collect();
        self.own = v.seals.iter().flat_map(|s| s.iter()).zip(v.own.iter().flat_map(|o| o.iter())).filter(|(_, &own)| own).map(|(s, _)| (s.chest as usize, s.slot as usize)).collect();
        self.shinies = v.shiny.iter().flat_map(|s| s.iter()).map(|s| ((s.chest as usize, s.slot as usize), s.data.clone())).collect();
        self.items = vec![[None; SLOTS]; self.chests.len()];
        for g in v.items.iter() {
            if let Some(slot) = self.items.get_mut(g.chest as usize).and_then(|c| c.get_mut(g.slot as usize)) {
                *slot = Some((g.item as i32, [g.offensive as u32, g.defensive as u32, g.misc as u32, 0]));
            }
        }
        log::info!("vault: {} chests, {} items", self.chests.len(), v.items.len());
        // a chest just moved: where it stands now
        if let Some((chest, (x, y))) = self.moving.take().and_then(|c| Some((c, self.chests.get(c)?.pos?))) {
            self.marker = Some(Marker { chest, x, y, since: self.now, map: self.map.clone() });
        }
        let row = self.row;
        self.filter(data);
        // a refresh after a move keeps the place
        self.row = row;
        self.scroll(0);
    }

    /// Whether the vault came.
    pub fn loaded(&self) -> bool {
        self.loaded
    }

    /// Whether items can move: we're in our own vault (the server gave the chests' ids).
    fn movable(&self) -> bool {
        self.chests.iter().any(|c| c.pos.is_some())
    }

    fn matches(&self, data: &bsk_data::GameData, item: i32) -> bool {
        let q = self.query.trim().to_lowercase();
        q.is_empty() || data.objects.get(&(item as u16)).is_some_and(|d| d.called(&q))
    }

    /// The chests with an item matching the search (all of them with none).
    fn filter(&mut self, data: &bsk_data::GameData) {
        let searching = !self.query.trim().is_empty();
        self.shown = (0..self.items.len())
            .filter(|&c| !searching || self.items[c].iter().flatten().any(|&(item, _)| self.matches(data, item)))
            .collect();
        self.dirty = true;
        self.row = 0;
    }

    /// Which section a chest shows in: 0 the Hard Mode character's rewards, 1 ours to fill, 2 the
    /// other, 3 the gifts. A Hard Mode character's own are the Hard Mode chests.
    fn section(&self, c: usize) -> usize {
        match self.chests[c] {
            Chest { gift: true, hard, .. } => if hard { 0 } else { 3 },
            Chest { hard, .. } => 1 + usize::from(hard != self.hard),
        }
    }

    /// The chests shown laid out `cols` across, each section from a new row (`None`: a space).
    fn grid(&self, cols: usize) -> Vec<Option<usize>> {
        let mut grid: Vec<Option<usize>> = Vec::new();
        for section in 0..4 {
            if self.sections && self.chests.iter().any(|c| c.hard) {
                grid.resize(grid.len().next_multiple_of(cols), None);
            }
            grid.extend(self.shown.iter().filter(|&&c| self.section(c) == section).map(|&c| Some(c)));
        }
        while grid.last() == Some(&None) {
            grid.pop();
        }
        grid
    }

    fn in_hard(&self, p: Place) -> bool {
        matches!(p, Place::Chest(c, _) if self.chests.get(c).is_some_and(|c| c.hard))
    }

    /// Why the server won't move the item in `from` to `to` (HardModeRules.CheckSwap), or None.
    fn held(&self, from: Place, to: Place) -> Option<&'static str> {
        if !self.sections || self.at(from).is_none_or(|(_, item)| item < 0) {
            return None;
        }
        let (a, b) = (self.in_hard(from), self.in_hard(to));
        let vault = |p: Place| matches!(p, Place::Chest(..)) && !self.gift(p);
        let own = matches!(from, Place::Chest(c, s) if self.own.contains(&(c, s)));
        let locked = !own && matches!(from, Place::Chest(c, s) if self.seals.get(&(c, s)).is_some_and(|s| s.3));
        let gift = self.gift(from) && !a;
        if self.hard && (gift || vault(from) && !(vault(to) && a == b) && !(own && !vault(to))) {
            Some(tr("Hard Mode: this character takes out of the vault only what it put in and the rewards it earned itself."))
        } else if self.hard && vault(to) && !b {
            Some(tr("Hard Mode: this character's items go in the Hard Mode chests."))
        } else if locked && a != b {
            Some(tr("Sealed: only the Hard Mode character that put it there can take it out, until it dies."))
        } else if b && !a && !self.hard {
            Some(tr("Only a Hard Mode character's items go in the Hard Mode chests."))
        } else {
            None
        }
    }

    /// Whether this chest can move to the other section: an empty one of ours, and not the Hard
    /// Mode section's last.
    fn can_move(&self, c: usize) -> bool {
        self.sections
            && self.chests[c].pos.is_some()
            && !self.chests[c].gift
            && self.items[c].iter().all(Option::is_none)
            && (!self.chests[c].hard || self.chests.iter().filter(|c| c.hard && !c.gift).count() > 1)
    }

    /// The sorted grid's items: those matching the search, in the chosen order, the chest and
    /// slot breaking ties so the order holds still.
    fn sort_items(&mut self, data: &bsk_data::GameData) {
        self.dirty = false;
        if self.kinds.is_empty() {
            self.kinds = crate::forge::slot_categories(data);
        }
        let mut list: Vec<((i32, i32, i32, i32, String), (usize, usize))> = Vec::new();
        for (c, chest) in self.items.iter().enumerate() {
            for (s, slot) in chest.iter().enumerate() {
                let Some((item, _)) = *slot else { continue };
                if !self.matches(data, item) {
                    continue;
                }
                let d = data.objects.get(&(item as u16));
                let slot_type = d.map_or(0, |d| d.xml.int("SlotType", 0));
                let cat = self.kinds.get(&slot_type).copied().unwrap_or(Category::Other);
                let tier = d.and_then(|d| d.xml.text_of("Tier")).and_then(|t| t.trim().parse().ok());
                let rank = crate::forge::order(cat, tier, d.is_some_and(|d| d.xml.has("Ascended")));
                let name = d.map_or(String::new(), |d| d.display_id.to_lowercase());
                let (cat, group) = (cat as i32, rank.0 as i32);
                let key = match self.sort {
                    Sort::Chest => (0, 0, 0, 0, String::new()),
                    Sort::Type => (cat, group, rank.1, slot_type, name),
                    Sort::Tier => (group, rank.1, cat, slot_type, name),
                    Sort::Name => (0, 0, 0, 0, name),
                };
                list.push((key, (c, s)));
            }
        }
        list.sort();
        self.sorted = list.into_iter().map(|(_, p)| p).collect();
    }

    /// The item in a slot (-1 for none) and its owner's object id.
    fn at(&self, p: Place) -> Option<(i32, i32)> {
        match p {
            Place::Chest(c, s) => Some((self.chests.get(c)?.id, self.items.get(c)?[s].map_or(-1, |(i, _)| i))),
            Place::Inv(s) => Some((self.me, self.inventory.iter().find(|i| i.0 == s).map_or(-1, |i| i.1))),
        }
    }

    fn slot_of(p: Place) -> u8 {
        match p {
            Place::Chest(_, s) => s as u8,
            Place::Inv(s) => s,
        }
    }

    fn gift(&self, p: Place) -> bool {
        matches!(p, Place::Chest(c, _) if self.chests.get(c).is_some_and(|c| c.gift))
    }

    /// Whether a chest holds gifts waiting for room in our own vault's gift chests: one the server
    /// gave no object for, while the others have theirs.
    fn waiting(&self, c: usize) -> bool {
        self.movable() && self.chests.get(c).is_some_and(|c| c.gift && c.pos.is_none())
    }

    /// A chest's name: "Chest 3", "Gift chest 1", "Waiting gifts 1", or a Hard Mode character's
    /// "Reward chest" and "Waiting rewards 1".
    fn name(&self, c: usize) -> String {
        let n = self.number(c);
        match (self.chests[c].gift, self.chests[c].hard, self.waiting(c)) {
            (true, true, true) => tf!("Waiting rewards {n}", n),
            (true, true, false) => tr("Reward chest").to_owned(),
            (true, false, true) => tf!("Waiting gifts {n}", n),
            (true, false, false) => tf!("Gift chest {n}", n),
            (false, true, _) => tf!("Hard Mode chest {n}", n),
            (false, false, _) => tf!("Chest {n}", n),
        }
    }

    /// A chest's mark on the sorted grid's items: its number, after H for a Hard Mode chest, G for
    /// a gift chest, R for the reward chest and W for what waits for room in either.
    fn badge(&self, c: usize) -> String {
        let kind = match (self.chests[c].gift, self.chests[c].hard, self.waiting(c)) {
            (true, _, true) => "W",
            (true, hard, false) => if hard { "R" } else { "G" },
            (false, hard, _) => if hard { "H" } else { "" },
        };
        format!("{kind}{}", self.number(c))
    }

    /// A chest's number among those of its kind, from 1.
    fn number(&self, c: usize) -> usize {
        let kind = |k: usize| (self.chests[k].gift, self.chests[k].hard, self.waiting(k));
        (0..=c).filter(|&k| kind(k) == kind(c)).count()
    }

    fn waiting_place(&self, p: Place) -> bool {
        matches!(p, Place::Chest(c, _) if self.waiting(c))
    }

    /// Swaps two slots: on the server, and here until its answer comes. A gift chest only gives,
    /// into an empty inventory slot.
    fn swap(&mut self, a: Place, b: Place) -> Vec<Act> {
        let (Some((ida, ia)), Some((idb, ib))) = (self.at(a), self.at(b)) else { return Vec::new() };
        if a != b && (self.waiting_place(a) || self.waiting_place(b)) {
            let rewards = self.in_hard(a) || self.in_hard(b);
            self.message = Some(if rewards { tr(REWARDS_WAIT) } else { tr("These gifts wait for room: empty a gift chest to bring them out.") }.into());
            return Vec::new();
        }
        if a == b || (ia < 0 && ib < 0) || ida < 0 || idb < 0 {
            return Vec::new();
        }
        let gives = |from: Place, to: Place, to_item: i32| !self.gift(from) || (matches!(to, Place::Inv(_)) && to_item < 0);
        let takes = |p: Place, item: i32| !self.gift(p) || item < 0;
        if (self.gift(a) || self.gift(b)) && !(gives(a, b, ib) && gives(b, a, ia) && takes(a, ib) && takes(b, ia)) {
            let rewards = self.gift(a) && self.in_hard(a) || self.gift(b) && self.in_hard(b);
            self.message = Some(if rewards { tr("The reward chest only gives: take its items into an empty inventory slot.") } else { tr("Gift chests only give: take their items into an empty inventory slot.") }.into());
            return Vec::new();
        }
        if let Some(why) = self.held(a, b).or_else(|| self.held(b, a)) {
            self.message = Some(why.into());
            return Vec::new();
        }
        self.message = None;
        for p in [a, b] {
            if let Place::Chest(c, s) = p {
                self.seals.remove(&(c, s)); // until the answer
                self.own.remove(&(c, s));
                self.shinies.remove(&(c, s));
            }
        }
        // the window's own copy of the chests (the inventory comes from the player's stats)
        let take = |v: &mut Self, p: Place| match p {
            Place::Chest(c, s) => v.items[c][s].take(),
            Place::Inv(_) => None,
        };
        let (da, db) = (take(self, a), take(self, b));
        let put = |v: &mut Self, p: Place, item: i32, other: Option<(i32, [u32; 4])>| {
            if let Place::Chest(c, s) = p {
                v.items[c][s] = (item >= 0).then(|| other.unwrap_or((item, [0; 4])));
            }
        };
        let inv_imprints = |v: &Self, p: Place| match p {
            Place::Inv(s) => v.inventory.iter().find(|i| i.0 == s).map(|i| (i.1, i.2)),
            _ => None,
        };
        let (fa, fb) = (da.or(inv_imprints(self, a)), db.or(inv_imprints(self, b)));
        put(self, a, ib, fb);
        put(self, b, ia, fa);
        vec![Act::Swap((ida, Self::slot_of(a), ia), (idb, Self::slot_of(b), ib)), Act::Request]
    }

    /// A click on an item sends it across: a chest's to the first free inventory slot, the
    /// inventory's to the first free chest slot.
    fn send_across(&mut self, p: Place) -> Vec<Act> {
        let to = match p {
            Place::Chest(..) => {
                let end = if self.backpack { 20 } else { 12 };
                let free = (4..end).find(|s| !self.inventory.iter().any(|i| i.0 == *s));
                if free.is_none() {
                    self.message = Some(tr("Your inventory is full.").into());
                }
                free.map(Place::Inv)
            }
            Place::Inv(_) => {
                let free = (0..self.items.len())
                    .filter(|&c| !self.chests[c].gift && (!self.sections || self.chests[c].hard == self.hard))
                    .find_map(|c| self.items[c].iter().position(Option::is_none).map(|s| Place::Chest(c, s)));
                if free.is_none() {
                    self.message = Some(if self.sections && self.hard { tr("Your Hard Mode chests are full.") } else { tr("Your vault is full.") }.into());
                }
                free
            }
        };
        to.map_or_else(Vec::new, |to| self.swap(p, to))
    }

    /// A press (`down`) or release of the left button; `on_panel`: on the HUD, which doesn't close
    /// the window.
    pub fn click(&mut self, down: bool, pos: (f64, f64), on_panel: bool) -> Vec<Act> {
        self.mouse = pos;
        let hit = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h);
        if !down {
            let Some((from, start)) = self.press.take() else { return Vec::new() };
            let dragged = (pos.0 - start.0).hypot(pos.1 - start.1) > DRAG_PX;
            return match (dragged, hit) {
                (true, Some(Hit::Slot(to))) => self.swap(from, to),
                (true, Some(Hit::Grid)) if matches!(from, Place::Inv(_)) => self.send_across(from),
                (false, Some(Hit::Slot(to))) if to == from => self.send_across(from),
                _ => Vec::new(),
            };
        }
        if hit.is_none() && self.rect.is_some_and(|r| !inside(r, pos)) {
            if !on_panel {
                self.open = false;
            }
            return Vec::new();
        }
        match hit {
            Some(Hit::Close) => self.open = false,
            Some(Hit::Up) => self.scroll(-(self.rows.max(1) as i32)),
            Some(Hit::Down) => self.scroll(self.rows.max(1) as i32),
            Some(Hit::Slot(p)) => {
                if self.movable() && self.at(p).is_some_and(|(_, item)| item >= 0) {
                    self.press = Some((p, pos));
                }
            }
            Some(Hit::Move(c)) => {
                self.message = None;
                self.moving = Some(c);
                return vec![Act::Move(c as u16, !self.chests[c].hard)];
            }
            Some(Hit::Sort(k)) => {
                self.sort = k;
                self.row = 0;
                self.dirty = true;
            }
            Some(Hit::Search) | Some(Hit::Grid) | None => {}
        }
        Vec::new()
    }

    /// A right-click: on a chest's item, marks the chest in the world.
    pub fn right_click(&mut self, pos: (f64, f64)) {
        let hit = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h);
        if let Some(Hit::Slot(Place::Chest(chest, _))) = hit {
            if let Some((x, y)) = self.chests.get(chest).and_then(|c| c.pos) {
                self.marker = Some(Marker { chest, x, y, since: self.now, map: self.map.clone() });
                self.open = false;
            }
        }
    }

    pub fn scroll(&mut self, rows: i32) {
        let max = self.total_rows.saturating_sub(self.rows.max(1));
        self.row = (self.row as i32 + rows).clamp(0, max as i32) as usize;
    }

    /// A key while the window is open: typing into the search, Escape to close.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>, data: &bsk_data::GameData) {
        match code {
            KeyCode::Escape => self.open = false,
            KeyCode::Backspace => {
                self.query.pop();
                self.filter(data);
            }
            _ => {
                let before = self.query.len();
                for c in text.unwrap_or("").chars() {
                    if !c.is_control() && self.query.chars().count() < 32 {
                        self.query.push(c);
                    }
                }
                if self.query.len() != before {
                    self.filter(data);
                }
            }
        }
    }

    /// Notes the time and the map, closing the window outside the vault; gives up on an answer
    /// that never came.
    pub fn tick(&mut self, now: i32, map: &str) {
        self.now = now;
        if self.map != map {
            self.map = map.to_owned();
            self.open = false;
            self.press = None;
        }
        if self.asked.is_some_and(|t| now - t > NO_ANSWER) {
            self.asked = None;
            self.unsupported = true;
        }
    }

    /// Reads our inventory.
    fn look(&mut self, me: Option<&GameObj>) {
        self.inventory.clear();
        let Some(me) = me else { return };
        self.me = me.id;
        self.hard = crate::stars::hard_parts(me.stat_int(bsk_proto::stat::HARD_MODE).unwrap_or(0)).0;
        self.backpack = me.stat_int(crate::hud::stat::HAS_BACKPACK).unwrap_or(0) != 0;
        for slot in 4..if self.backpack { 20 } else { 12 } {
            let item = me.stat_int(crate::hud::slot_stat(slot)).unwrap_or(-1);
            if item > 0 {
                self.inventory.push((slot, item, crate::hud::slot_imprints(me, slot)));
            }
        }
    }

    /// A chest's card: its name and count over a row of its eight slots, an empty one with the
    /// button that moves it to the other section.
    fn card(&mut self, ui: &mut Ui, cr: [f32; 4], c: usize, title_color: u32, s: f32) {
        let (title, slots, place) = (self.name(c), self.items[c], |k| Place::Chest(c, k));
        let font = |size: f32| (size * s).round().max(9.0);
        let (cell, gap, pad, label_h) = (40.0 * s, 4.0 * s, 8.0 * s, 20.0 * s);
        theme::frame(ui.renderer, cr, 8.0 * s, s.max(1.0), (if self.chests[c].hard { crate::screens::HARD_RED } else { color::BORDER }, 1.0), ((color::INSET_TOP, 1.0), (color::INSET_BOTTOM, 1.0)));
        ui.label(&title, cr[0] + pad, cr[1] + pad - 2.0 * s, font(12.5), true, title_color);
        let count = format!("{}/{SLOTS}", slots.iter().flatten().count());
        let cw = ui.measure(&count, font(11.5), false);
        ui.label(&count, cr[0] + cr[2] - pad - cw, cr[1] + pad - 1.0 * s, font(11.5), false, color::TEXT_MUTED);
        if self.can_move(c) {
            let label = if self.chests[c].hard { tr("Move to the garden") } else { tr("Make it Hard Mode") };
            let bs = font(10.5);
            let w = ui.measure(label, bs, true) + 14.0 * s;
            let br = [cr[0] + cr[2] - pad - cw - 8.0 * s - w, cr[1] + pad - 4.0 * s, w, 19.0 * s];
            let over = inside(br, self.mouse);
            theme::fill(ui.renderer, br, br[3] / 2.0, if over { color::SECONDARY } else { color::CHIP }, 1.0);
            ui.label(label, br[0] + 7.0 * s, br[1] + (br[3] - bs * 1.22) / 2.0, bs, true, if over { color::TEXT } else { color::TEXT_DIM });
            self.hits.push((Hit::Move(c), br));
        }
        let dragging = self.press.filter(|(_, start)| (self.mouse.0 - start.0).hypot(self.mouse.1 - start.1) > DRAG_PX).map(|(p, _)| p);
        for (k, slot) in slots.iter().enumerate() {
            let p = place(k);
            let sr = [cr[0] + pad + k as f32 * (cell + gap), cr[1] + pad + label_h, cell, cell];
            let over = inside(sr, self.mouse);
            let hit = slot.is_some_and(|(item, _)| !self.query.trim().is_empty() && self.matches(ui.data, item));
            let edge = if dragging.is_some() && over {
                Some(color::ACCENT)
            } else if hit {
                Some(color::GOLD)
            } else {
                slot.and_then(|(item, _)| crate::screens::tier_edge(ui.data, item))
            };
            ui.slot_box(sr, edge, over, s);
            if let Some((item, imprints)) = *slot {
                if dragging != Some(p) {
                    ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
                    if !self.matches(ui.data, item) {
                        theme::fill(ui.renderer, sr, 6.0 * s, color::BACKGROUND, 0.7);
                    }
                    if self.seals.get(&(c, k)).is_some_and(|s| s.3) {
                        crate::hud::draw_seal(ui, sr, s);
                    }
                    if self.shinies.contains_key(&(c, k)) {
                        crate::shiny::mark(ui, sr, s);
                    }
                }
                if over && dragging.is_none() {
                    self.hover = Some((p, item, imprints));
                }
            }
            self.hits.push((Hit::Slot(p), sr));
        }
    }

    /// The sorted grid in `r`: the items in order, each with its chest's number in the corner,
    /// from the first row shown.
    fn draw_sorted(&mut self, ui: &mut Ui, r: [f32; 4], s: f32) {
        let (cell, gap) = (40.0 * s, 6.0 * s);
        let cols = (((r[2] + gap) / (cell + gap)).floor() as usize).max(1);
        self.rows = (((r[3] + gap) / (cell + gap)).floor() as usize).max(1);
        self.total_rows = self.sorted.len().div_ceil(cols);
        self.row = self.row.min(self.total_rows.saturating_sub(self.rows));
        let x0 = r[0] + (r[2] - (cols as f32 * (cell + gap) - gap)) / 2.0;
        let dragging = self.press.filter(|(_, start)| (self.mouse.0 - start.0).hypot(self.mouse.1 - start.1) > DRAG_PX).map(|(p, _)| p);
        let bs = (10.0 * s).round().max(8.0);
        for (n, &(c, k)) in self.sorted.clone().iter().skip(self.row * cols).take(cols * self.rows).enumerate() {
            let Some((item, imprints)) = self.items[c][k] else { continue };
            let p = Place::Chest(c, k);
            let sr = [x0 + (n % cols) as f32 * (cell + gap), r[1] + (n / cols) as f32 * (cell + gap), cell, cell];
            let over = inside(sr, self.mouse);
            let edge = if dragging.is_some() && over { Some(color::ACCENT) } else { crate::screens::tier_edge(ui.data, item) };
            ui.slot_box(sr, edge, over, s);
            if dragging != Some(p) {
                ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
                if self.seals.get(&(c, k)).is_some_and(|s| s.3) {
                    crate::hud::draw_seal(ui, sr, s);
                }
                if self.shinies.contains_key(&(c, k)) {
                    crate::shiny::mark(ui, sr, s);
                }
            }
            // the chest's number, on a dark tab in the corner
            let t = self.badge(c);
            let tw = ui.measure(&t, bs, true) + 6.0 * s;
            let th = bs * 1.22 + 2.0 * s;
            let br = [sr[0] + sr[2] - tw - 1.0 * s, sr[1] + sr[3] - th - 1.0 * s, tw, th];
            theme::fill(ui.renderer, br, 4.0 * s, color::BACKGROUND, 0.85);
            ui.label(&t, br[0] + 3.0 * s, br[1] + 1.0 * s, bs, true, color::TEXT_DIM);
            if over && dragging.is_none() {
                self.hover = Some((p, item, imprints));
            }
            self.hits.push((Hit::Slot(p), sr));
        }
        self.hits.push((Hit::Grid, r));
    }

    /// Draws the window; `hud`: the HUD's inventory slots showing (slot, where), which take drags
    /// and clicks as the window's own.
    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, me: Option<&GameObj>, hud: &[(u8, [f32; 4])], mouse: (f64, f64), now: i32) {
        self.hits.clear();
        self.hover = None;
        if !self.open {
            self.rect = None;
            self.press = None;
            return;
        }
        self.mouse = mouse;
        self.look(me);
        if self.dirty {
            self.sort_items(ui.data);
        }
        // as tall as the chests need (two across), up to 600
        let need = self.grid(2).len().div_ceil(2).max(1) as f32;
        let (dw, dh) = (820.0, (154.0 + need * 96.0).clamp(300.0, 600.0));
        let (s, r) = lay.window(dw, dh, 0.96);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);
        // The header: the title, how much the vault holds, the close button.
        let mid = r[1] + 32.0 * s;
        let ts = font(22.0);
        ui.label(tr("Vault"), r[0] + 22.0 * s, (mid - ui.digit_middle(ts, true)).round(), ts, true, color::GOLD);
        if self.loaded {
            let vault: Vec<usize> = (0..self.items.len()).filter(|&c| !self.chests[c].gift).collect();
            let n = vault.iter().map(|&c| self.items[c].iter().flatten().count()).sum::<usize>();
            let total = vault.len() * SLOTS;
            let chests = vault.len();
            let gifts: usize = (0..self.items.len()).filter(|&c| self.chests[c].gift).map(|c| self.items[c].iter().flatten().count()).sum();
            let mut t = tf!("{n} of {total} slots filled", n, total) + " · " + &tn!(chests, "{n} chest|{n} chests");
            if gifts > 0 {
                t += &(" · ".to_owned() + &tn!(gifts, "{n} gift|{n} gifts"));
            }
            let fs = font(13.0);
            let x = r[0] + 22.0 * s + ui.measure(tr("Vault"), ts, true) + 16.0 * s;
            ui.label(&t, x, (mid - ui.digit_middle(fs, false)).round(), fs, false, color::TEXT_DIM);
        }
        let cb = [r[0] + r[2] - 42.0 * s, (mid - 14.0 * s).round(), 28.0 * s, 28.0 * s];
        ui.close_x(cb, inside(cb, mouse), font(16.0), s);
        self.hits.push((Hit::Close, cb));

        // The search, with the sorting beside it.
        let body = [r[0] + 22.0 * s, r[1] + 62.0 * s, r[2] - 44.0 * s, r[3] - 84.0 * s];
        let fr = [body[0], body[1], 300.0 * s, 32.0 * s];
        ui.field_box(fr, true, s);
        crate::textedit::boxes::shown(fr, &self.query, false, false);
        let fs = font(14.0);
        let ty = fr[1] + (fr[3] - fs * 1.22) / 2.0;
        if self.query.is_empty() {
            ui.label(tr("Search your vault..."), fr[0] + 10.0 * s, ty, fs, false, color::TEXT_MUTED);
        } else {
            let q = self.query.clone();
            ui.label(&q, fr[0] + 10.0 * s, ty, fs, false, color::TEXT);
        }
        if (now / 500) % 2 == 0 {
            let cx = fr[0] + 10.0 * s + ui.measure(&self.query.clone(), fs, false) + s;
            ui.rect(cx, fr[1] + 7.0 * s, (1.5 * s).max(1.0), fr[3] - 14.0 * s, color::ACCENT, 1.0);
        }
        self.hits.push((Hit::Search, fr));
        let hs = font(12.5);
        let mut x = fr[0] + fr[2] + 18.0 * s;
        ui.label(tr("Sort by"), x, ty + (fs - hs) * 0.6, hs, false, color::TEXT_MUTED);
        x += ui.measure(tr("Sort by"), hs, false) + 10.0 * s;
        let cs = font(12.0);
        for (k, label) in SORTS {
            let label = tr(label);
            let w = ui.measure(label, cs, true) + 22.0 * s;
            let cr = [x, fr[1] + 4.0 * s, w, fr[3] - 8.0 * s];
            let on = k == self.sort;
            ui.pill(cr, label, on, inside(cr, mouse), cs);
            self.hits.push((Hit::Sort(k), cr));
            x += w + 6.0 * s;
        }

        // The chests, as many across and down as fit.
        let (cell, gap, pad, label_h) = (40.0 * s, 4.0 * s, 8.0 * s, 20.0 * s);
        let card_w = SLOTS as f32 * cell + (SLOTS - 1) as f32 * gap + 2.0 * pad;
        let card_h = label_h + cell + 2.0 * pad;
        let (cgap, rgap) = (16.0 * s, 10.0 * s);
        self.cols = (((body[2] + cgap) / (card_w + cgap)).floor() as usize).max(1);
        let gx = body[0] + (body[2] - (self.cols as f32 * (card_w + cgap) - cgap)).max(0.0) / 2.0;
        let by = body[1] + body[3] - 28.0 * s;
        let gy = fr[1] + fr[3] + 14.0 * s;
        self.rows = (((by - 8.0 * s - gy + rgap) / (card_h + rgap)).floor() as usize).max(1);
        let marked = self.marker.as_ref().map(|m| m.chest);
        let right = gx + self.cols as f32 * (card_w + cgap) - cgap;
        if self.sort == Sort::Chest {
            let grid = self.grid(self.cols);
            self.total_rows = grid.len().div_ceil(self.cols);
            for (n, &c) in grid.iter().skip(self.row * self.cols).take(self.cols * self.rows).enumerate() {
                let Some(c) = c else { continue };
                let cr = [gx + (n % self.cols) as f32 * (card_w + cgap), gy + (n / self.cols) as f32 * (card_h + rgap), card_w, card_h];
                let title_color = if marked == Some(c) || self.chests[c].gift && !self.chests[c].hard { color::GOLD } else if self.chests[c].hard { crate::screens::HARD_RED } else { color::TEXT };
                self.card(ui, cr, c, title_color, s);
            }
        } else {
            self.draw_sorted(ui, [gx, gy, right - gx, by - 8.0 * s - gy], s);
        }
        let msg_size = font(13.0);
        if self.unsupported {
            ui.label(tr("This server can't show the vault yet."), gx, gy + 6.0 * s, msg_size, false, color::TEXT_MUTED);
        } else if !self.loaded {
            ui.label(tr("Opening your vault..."), gx, gy + 6.0 * s, msg_size, false, color::TEXT_MUTED);
        } else if self.items.is_empty() {
            ui.label(tr("You have no vault chests yet."), gx, gy + 6.0 * s, msg_size, false, color::TEXT_MUTED);
        } else if self.shown.is_empty() {
            ui.label(tr("Nothing in your vault matches."), gx, gy + 6.0 * s, msg_size, false, color::TEXT_MUTED);
        } else if self.sort != Sort::Chest && self.sorted.is_empty() {
            ui.label(tr("Your vault is empty."), gx, gy + 6.0 * s, msg_size, false, color::TEXT_MUTED);
        }
        // The HUD's inventory: a drag shows where it would land, and the item dragged out of it
        // leaves its slot looking empty.
        let dragging = self.press.filter(|(_, start)| (mouse.0 - start.0).hypot(mouse.1 - start.1) > DRAG_PX).map(|(p, _)| p);
        for &(slot, sr) in hud {
            if dragging == Some(Place::Inv(slot)) {
                theme::fill(ui.renderer, sr, 6.0 * s, color::SLOT_BOTTOM, 0.9);
            }
            if dragging.is_some() && inside(sr, mouse) {
                theme::frame(ui.renderer, sr, 6.0 * s, (2.0 * s).max(1.0), (color::ACCENT, 1.0), ((color::ACCENT, 0.12), (color::ACCENT, 0.12)));
            }
            self.hits.push((Hit::Slot(Place::Inv(slot)), sr));
        }

        // The paging (or how to move items), then what went wrong or where the search found things.
        let total = self.total_rows;
        if total > self.rows {
            let (up, down) = ([gx, by, 56.0 * s, 26.0 * s], [gx + 62.0 * s, by, 56.0 * s, 26.0 * s]);
            ui.button(up, tr("Up"), Kind::Secondary, inside(up, mouse), s * 0.8);
            ui.button(down, tr("Down"), Kind::Secondary, inside(down, mouse), s * 0.8);
            self.hits.push((Hit::Up, up));
            self.hits.push((Hit::Down, down));
            let page = tf!("Rows {from}-{to} of {all}", from = self.row + 1, to = (self.row + self.rows).min(total), all = total);
            ui.label(&page, gx + 130.0 * s, by + 5.0 * s, font(12.0), false, color::TEXT_MUTED);
        } else if self.loaded {
            let hint = if self.movable() { tr("Drag items to and from your inventory, or click one to send it across.") } else { tr("Only in your own vault can items move.") };
            let hint = clip(ui, hint, font(12.5), (right - gx) * 0.6);
            ui.label(&hint, gx, by + 5.0 * s, font(12.5), false, color::TEXT_MUTED);
        }
        let note = if let Some(m) = &self.message {
            Some((m.clone(), color::DANGER))
        } else if !self.query.trim().is_empty() && !self.shown.is_empty() {
            let found = self.shown.iter().map(|&c| self.name(c)).collect::<Vec<_>>().join(", ");
            Some((tf!("In {found}", found), color::GOOD))
        } else {
            None
        };
        if let Some((t, c)) = note {
            let fs = font(13.0);
            let t = clip(ui, &t, fs, (right - gx) * 0.55);
            let w = ui.measure(&t, fs, true);
            ui.label(&t, right - w, by + 4.0 * s, fs, true, c);
        }

        // The item being dragged, under the mouse.
        if let Some((p, start)) = self.press {
            if (mouse.0 - start.0).hypot(mouse.1 - start.1) > DRAG_PX {
                if let Some((_, item)) = self.at(p).filter(|(_, i)| *i >= 0) {
                    ui.item_icon(item, 80, mouse.0 as f32, mouse.1 as f32, s);
                }
            }
        }
        if let Some((place, item, imprints)) = self.hover {
            let seal = match place {
                Place::Chest(c, k) => self.seals.get(&(c, k)).copied(),
                Place::Inv(_) => None,
            };
            let seal = seal.map_or(String::new(), |(class, level, fame, alive)| format!(r#"{{"Sealed":0,"SealedBy":[{class},{level},{fame},{}]}}"#, i32::from(alive)));
            // a Shiny's data after the seal: whoever reads a key takes the first
            let shiny = match place {
                Place::Chest(c, k) => self.shinies.get(&(c, k)).map(String::as_str),
                Place::Inv(slot) => me.and_then(|m| m.stat_str(crate::hud::slot_data_stat(slot))).filter(|d| bsk_data::shiny::is(d)),
            };
            let item_data = seal + shiny.unwrap_or("");
            let state = crate::hud::ItemState { imprints, ..crate::hud::ItemState::of(&item_data, me) };
            let mut lines = crate::hud::item_tooltip_with(ui.data, item, me, SlotKind::Shop, &state);
            if let Place::Chest(chest, _) = place {
                lines.push(crate::hud::Line::gap());
                lines.push(crate::hud::Line::new(&tf!("In {found}", found = self.name(chest)), 12.0, true, color::GOOD));
                if self.waiting_place(place) {
                    let why = if self.in_hard(place) { tr(REWARDS_WAIT) } else { tr("These gifts wait for room: empty a gift chest to bring them out.") };
                    lines.push(crate::hud::Line::new(why, 12.0, false, color::TEXT_DIM));
                } else if self.movable() && self.gift(place) && self.held(place, Place::Inv(4)).is_none() {
                    lines.push(crate::hud::Line::new(tr("Click: to your inventory"), 12.0, false, color::TEXT_DIM));
                } else if self.movable() && self.held(place, Place::Inv(4)).is_some() {
                    lines.push(crate::hud::Line::new(tr("Right-click: mark the chest"), 12.0, false, color::TEXT_DIM));
                } else if self.movable() {
                    lines.push(crate::hud::Line::new(tr("Click: to your inventory · Right-click: mark the chest"), 12.0, false, color::TEXT_DIM));
                }
            } else if self.movable() {
                lines.push(crate::hud::Line::gap());
                lines.push(crate::hud::Line::new(tr("Click: into your vault"), 12.0, false, color::TEXT_DIM));
            }
            crate::hud::draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
        }
    }

    /// The marked chest in the world: a gold ring at its foot and its number over it, until the
    /// player reaches it, leaves the map or the time runs out. Off the screen, its number waits at
    /// the edge of the view (`view`: its width, short of
    /// the HUD's bar, and its height) with dots pointing the way.
    pub fn draw_marker(&mut self, ui: &mut Ui, world: &World, cam: &crate::view::Camera, view: (f32, f32)) {
        if let Some(m) = self.marker.as_mut().filter(|_| self.open) {
            m.since = self.now; // its time starts once the window is out of the way
        }
        let Some(m) = &self.marker else { return };
        let reached = world.player().is_some_and(|me| (me.x - m.x).hypot(me.y - m.y) < REACHED);
        if m.map != self.map || self.now - m.since > MARK_MS || reached {
            self.marker = None;
            return;
        }
        let k = (cam.scale / crate::view::TILE_PX) as f32;
        let [px, py] = cam.to_screen(m.x, m.y, 0.0);
        let t = (self.now - m.since) as f32 / 1000.0;
        let pulse = 0.5 + 0.5 * (t * 5.0).sin();
        let label = self.name(m.chest);
        let size = (13.0 * k).round().max(10.0);
        let w = ui.measure(&label, size, true) + 14.0 * k;
        let h = size * 1.22 + 6.0 * k;
        let margin = 24.0 * k;
        let on_screen = px > margin && py > margin && px < view.0 - margin && py < view.1 - margin;
        let lr = if on_screen {
            let rad = (14.0 + 4.0 * pulse) * k;
            let ring = [px - rad, py - rad * 0.6, rad * 2.0, rad * 1.2];
            theme::frame(ui.renderer, ring, rad * 0.6, (2.5 * k).max(1.5), (color::GOLD, 0.6 + 0.4 * pulse), ((color::GOLD, 0.12), (color::GOLD, 0.12)));
            let bob = (t * 4.0).sin() * 3.0 * k;
            [(px - w / 2.0).round(), (py - 44.0 * k - h + bob).round(), w.round(), h.round()]
        } else {
            // where the line from us to the chest leaves the view
            let [cx, cy] = world.player().map_or([view.0 / 2.0, view.1 / 2.0], |me| cam.to_screen(me.x, me.y, 0.0));
            let (dx, dy) = (px - cx, py - cy);
            let room = |d: f32, at: f32, size: f32, edge: f32| (if d > 0.0 { size - at } else { at } - edge).max(0.0) / d.abs().max(1e-3);
            let reach = room(dx, cx, view.0, margin + w / 2.0).min(room(dy, cy, view.1, margin + h));
            let (ex, ey) = (cx + dx * reach, cy + dy * reach);
            let len = dx.hypot(dy).max(1e-3);
            for n in 0..3 {
                let d = (w / 2.0).max(h) + (8.0 + 9.0 * n as f32 + 4.0 * pulse) * k;
                let r = 3.0 * k;
                theme::fill(ui.renderer, [ex + dx / len * d - r, ey + dy / len * d - r, 2.0 * r, 2.0 * r], r, color::GOLD, 0.9 - 0.25 * n as f32);
            }
            [(ex - w / 2.0).round(), (ey - h / 2.0).round(), w.round(), h.round()]
        };
        theme::fill(ui.renderer, lr, h / 2.0, color::GOLD, 0.95);
        ui.label(&label, lr[0] + 7.0 * k, lr[1] + 3.0 * k, size, true, color::ACCENT_TEXT);
    }
}

/// `text` cut to `width`, with "..." when cut.
fn clip(ui: &mut Ui, text: &str, size: f32, width: f32) -> String {
    if ui.measure(text, size, true) <= width {
        return text.to_owned();
    }
    let mut t = text.to_owned();
    while !t.is_empty() && ui.measure(&format!("{t}..."), size, true) > width {
        t.pop();
    }
    format!("{t}...")
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Chest 0 holds an ordinary item, 1 (Hard Mode) a locked and a freed one, 2 is empty.
    fn vault(hard: bool) -> Vault {
        let chest = |id, hard| Chest { id, pos: Some((id as f64, 0.0)), gift: false, hard };
        let mut v = Vault { chests: vec![chest(1, false), chest(2, true), chest(3, false)], items: vec![[None; SLOTS]; 3], sections: true, hard, me: 9, ..Vault::default() };
        v.items[0][0] = Some((100, [0; 4]));
        v.items[1][0] = Some((101, [0; 4]));
        v.items[1][1] = Some((102, [0; 4]));
        v.seals = HashMap::from([((1, 0), (782, 20, 50, true)), ((1, 1), (782, 20, 50, false))]);
        v.inventory = vec![(4, 103, [0; 4])];
        v.shown = vec![0, 1, 2];
        v
    }

    #[test]
    fn each_section_takes_its_own() {
        let moved = |hard, a, b| !vault(hard).swap(a, b).is_empty();
        let (inv, free) = (Place::Inv(4), Place::Inv(5));
        // an ordinary character: not into the Hard Mode chests, and nothing locked out of them
        assert!(!moved(false, inv, Place::Chest(1, 5)) && moved(false, inv, Place::Chest(2, 0)));
        assert!(!moved(false, Place::Chest(1, 0), free) && moved(false, Place::Chest(1, 1), free));
        assert!(moved(false, Place::Chest(1, 1), Place::Chest(2, 0)) && !moved(false, Place::Chest(1, 0), Place::Chest(2, 0)));
        assert!(moved(false, Place::Chest(1, 0), Place::Chest(1, 7)));
        // a Hard Mode one: only into them, and nothing out but what it put in itself
        assert!(moved(true, inv, Place::Chest(1, 5)) && !moved(true, inv, Place::Chest(2, 0)));
        assert!(!moved(true, Place::Chest(0, 0), free) && !moved(true, Place::Chest(1, 1), free));
        let own = |a, b| {
            let mut v = vault(true);
            v.own.insert((1, 0));
            !v.swap(a, b).is_empty()
        };
        assert!(!moved(true, Place::Chest(1, 0), free) && own(Place::Chest(1, 0), free) && own(inv, Place::Chest(1, 0)));
        assert!(!own(Place::Chest(1, 1), free) && !own(Place::Chest(1, 0), Place::Chest(2, 0)) && own(Place::Chest(1, 0), Place::Chest(1, 7)));
        // a click sends an item to the right one
        assert_eq!(vault(true).send_across(inv)[0], Act::Swap((9, 4, 103), (2, 2, -1)));
        assert_eq!(vault(false).send_across(inv)[0], Act::Swap((9, 4, 103), (1, 1, -1)));
    }

    /// The reward chest comes first, gives to its character alone and takes nothing; the account's
    /// gifts stay out of a Hard Mode character's reach.
    #[test]
    fn a_hard_mode_characters_rewards() {
        let with = || {
            let mut v = vault(true);
            for (id, hard) in [(4, true), (5, false), (-1, true), (-1, false)] {
                v.chests.push(Chest { id, pos: (id >= 0).then_some((0.0, 0.0)), gift: true, hard });
                v.items.push([Some((200, [0; 4])); SLOTS]);
                v.shown.push(v.shown.len());
            }
            v
        };
        let v = with();
        assert_eq!(v.grid(2), [Some(3), Some(5), Some(1), None, Some(0), Some(2), Some(4), Some(6)]);
        assert_eq!([3, 4, 5, 6].map(|c| v.name(c)), ["Reward chest", "Gift chest 1", "Waiting rewards 1", "Waiting gifts 1"]);
        assert_eq!([1, 3, 4, 5].map(|c| v.badge(c)), ["H1", "R1", "G1", "W1"]);
        assert!(!v.can_move(1));
        let (inv, free) = (Place::Inv(4), Place::Inv(5));
        let moved = |a, b| !with().swap(a, b).is_empty();
        assert!(moved(Place::Chest(3, 0), free) && !moved(Place::Chest(3, 0), inv) && !moved(inv, Place::Chest(3, 0)));
        assert!(!moved(Place::Chest(4, 0), free) && !moved(Place::Chest(5, 0), free) && !moved(Place::Chest(3, 0), Place::Chest(1, 5)));
    }

    #[test]
    fn the_sections_and_their_empty_chests() {
        let mut v = vault(false);
        assert_eq!(v.grid(2), [Some(0), Some(2), Some(1)]);
        assert_eq!(vault(true).grid(2), [Some(1), None, Some(0), Some(2)]);
        assert_eq!((v.badge(0), v.badge(1), v.badge(2)), ("1".into(), "H1".into(), "2".into()));
        assert_eq!([v.can_move(0), v.can_move(1), v.can_move(2)], [false, false, true]);
        v.chests[2].hard = true;
        assert!(v.can_move(2));
        // an older server has no sections
        v.sections = false;
        assert!(!v.can_move(2) && v.held(Place::Inv(4), Place::Chest(1, 5)).is_none());
    }
}
