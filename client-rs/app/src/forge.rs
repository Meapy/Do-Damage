//! The Divine Workbench: one window for the Divine Forge in the Nexus's forge hall and the
//! Enchanter beside it, each opening it at its own tab (the forge at Forge, the Enchanter at
//! Imprints, `imprints.rs`), every tab a click away from the other.
//!
//! Forge: the recipes (`ForgeData`), filtered by what they make (weapons, abilities, armor,
//! rings and the rest, then by slot type, each kind shown by its outline as the Collection shows
//! them), to untiered gear or each kind's highest tier, or by name, or to what can be made now; a result
//! several recipes make is listed once. Picking one shows its ingredients as sockets; the player
//! puts in items from the inventory (forge shards come from the forge storage, and anything the
//! inventory lacks from the account's vault chests, `ForgeVault`), forges, and watches the items go into the fire and the forged item come out. Shards: the forge storage (`ForgeShards`), the shards the account has
//! used, which a click takes back out into the inventory. Sell: the inventory with what the
//! forge pays for each item under it; pick items and sell them for fame.
//!
//! The server checks everything (`ForgeHandlers.cs`): the window only says what it asks for, the
//! inventory slots it uses (the server takes the rest from the forge storage, then the vault). The
//! forged item takes the first ingredient's inventory slot; with none, a free one, or the vault.
//!
//! A Hard Mode character forges and imprints only with what it carries: for it the window counts
//! nothing of the forge storage's shards, the potion storage or the vault (`hard`).
//!
//! Imprints: puts imprints on gear (`ImprintHandlers.cs`), or with no gear picked lists them all.
//!
//! Corrupt: the window as the Cosmic Anvil, its one tab (`corrupt.rs`, `CorruptHandler.cs`).
//!
//! Realmforge: the realm's signature lines, their UTs and Realmforged items (`realmforge.rs`,
//! `RealmforgeHandler.cs`).

mod corrupt;
mod imprints;
mod realmforge;

use crate::hud::{Layout, SlotKind, Ui};
use crate::i18n::{mark, tf, tr};
use crate::theme::{self, color, Kind};
use bsk_data::GameData;
use bsk_proto::{ForgePrice, ForgeRecipe, ForgeShard, ForgeStorageCost};
use bsk_world::GameObj;
use std::collections::HashMap;
use winit::keyboard::KeyCode;

/// What the player asked of the forge.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Act {
    /// The recipes and prices.
    Data,
    /// Forge the recipe making this item from the items in these inventory slots.
    Forge(u16, Vec<u8>),
    /// Sell the items in these inventory slots.
    Sell(Vec<u8>),
    /// Take one of this shard out of the forge storage.
    Withdraw(u16),
    /// The Enchanter: the forge storage's shards.
    ImprintShards,
    /// Imprint the item in this inventory slot with this imprint, and for the Apotheosis of
    /// Balance the stats picked (raised, lowered, lowered; by stat index).
    Imprint(u8, u8, Option<[u8; 3]>),
    /// Imprint the item in this vault chest and slot with this imprint.
    ImprintVault(u16, u8, u8),
    /// The Cosmic Anvil: corrupt the Enthroned item in this inventory slot.
    Corrupt(u8),
    /// The Realmforge: action (`realmforge::CRAFT_UT` and on), the item to make or change, the
    /// inventory slot it works on and the form chosen.
    Realmforge(u8, u16, u8, u8),
}

/// What the server said.
#[derive(Clone, Debug)]
pub enum Event {
    Data(Vec<ForgeRecipe>, Vec<ForgePrice>, Vec<ForgeStorageCost>),
    Result { sold: bool, success: bool, item: u16, fame: i32, message: String },
    /// The forge storage's shards and counts, and the potion storage's stat potions.
    Shards(Vec<ForgeShard>, Vec<ForgeShard>),
    /// What the vault holds that the forge can take, by item type (`ForgeVault`).
    Vault(Vec<ForgeShard>),
    /// The answer to an imprint.
    Imprint { success: bool, message: String },
    /// The Enthroned gear in the vault.
    ImprintVault(Vec<bsk_proto::VaultGear>),
    /// The answer to a corruption: how far each value moved, and whether its shots are reversed.
    Corrupt { success: bool, message: String, changes: [i32; 4], reversed: bool },
    /// The answer to a Realmforge action: the item it made or changed.
    Realmforge { success: bool, action: u8, item: u16, message: String },
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Tab {
    #[default]
    Forge,
    Shards,
    Sell,
    /// The Enchanter's tab.
    Imprints,
    /// The Cosmic Anvil's tab, the only one it shows.
    Corrupt,
    /// The realm's lines (`realmforge.rs`).
    Realmforge,
}

/// What a recipe makes, by the slots a class wears it in (`SlotTypes`: weapon, ability, armor,
/// ring).
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default, Hash)]
pub enum Category {
    #[default]
    All,
    Weapons,
    Abilities,
    Armor,
    Rings,
    Other,
}

/// The second filter: untiered gear only, or only the highest tier the forge makes of each kind.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
enum Rarity {
    #[default]
    Any,
    Untiered,
    Top,
}

const CATEGORIES: [(Category, &str); 6] = [
    (Category::All, mark("All")),
    (Category::Weapons, mark("Weapons")),
    (Category::Abilities, mark("Abilities")),
    (Category::Armor, mark("Armor")),
    (Category::Rings, mark("Rings")),
    (Category::Other, mark("Other")),
];

/// An item's outline in one colour, centred on (cx, cy), sized for a chip `chip` high: how the
/// Collection and the Forge show a kind of gear.
pub(crate) fn kind_outline(ui: &mut Ui, item: u16, cx: f32, cy: f32, chip: f32, rgb: u32) {
    let tint = bsk_render::Tint { mul: [0.0, 0.0, 0.0, 1.0], add: bsk_render::rgb_f32(rgb) };
    ui.item_icon_tinted(item as i32, 80, cx, cy, chip * 0.7 / 34.0, tint);
}

/// A kind's name in a small box over the point (cx, top), while the mouse is on its outline.
pub(crate) fn kind_tip(ui: &mut Ui, name: &str, cx: f32, top: f32, s: f32) {
    let size = (12.0 * s).round().max(9.0);
    let nw = ui.measure(name, size, true);
    let tip = [cx - nw / 2.0 - 6.0 * s, top - 22.0 * s, nw + 12.0 * s, 20.0 * s];
    theme::fill(ui.renderer, tip, 5.0 * s, color::CHIP, 0.96);
    ui.label(name, tip[0] + 6.0 * s, tip[1] + 2.0 * s, size, true, color::TEXT);
}

/// A piece to draw a slot type's outline from: the Enthroned piece of it (the gear imprints go
/// on), else the lowest tiered one; found once and kept in `cache`.
pub(crate) fn kind_item(data: &GameData, cache: &mut HashMap<i32, Option<u16>>, slot: i32) -> Option<u16> {
    *cache.entry(slot).or_insert_with(|| {
        data.objects
            .values()
            .filter(|d| d.xml.has("Item") && d.xml.int("SlotType", -1) == slot)
            .min_by_key(|d| (!d.xml.has("Ascended"), d.xml.int("Tier", 99), d.object_type))
            .map(|d| d.object_type)
    })
}

/// A slot type's name on its filter.
pub(crate) fn slot_name(t: i32) -> &'static str {
    match t {
        6 => tr("Leather"),
        7 => tr("Heavy"),
        9 => tr("Ring"),
        _ => crate::hud::slot_type_name(t),
    }
}

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Tab(Tab),
    Close,
    Search,
    Category(Category),
    Rarity(Rarity),
    Slot(Option<i32>),
    Ready,
    Recipe(usize),
    Up,
    Down,
    Socket(usize),
    InsertAll,
    Forge,
    Again,
    SellSlot(u8),
    SellAll,
    Sell,
    Withdraw(u16),
    /// The Enchanter: pick the item in this slot, a colour (3: Apotheosis), imprint, and for the
    /// Apotheosis of Balance the next stat for one of its three picks (0 raised, 1 and 2 lowered).
    ImpItem(imprints::Pick),
    ImpKind(usize),
    ImpApply(u8),
    ImpChoice(usize),
    /// Put the picked gear back: every imprint shows again.
    ImpClear,
    /// The Cosmic Anvil: pick the item in this slot; corrupt it.
    CorItem(u8),
    CorApply,
    /// The Realmforge: pick a line; a form to forge in; an action on this slot's item.
    RfLine(usize),
    RfForm(usize),
    RfAct(u8, u8),
}

/// Where a forging is.
#[derive(Clone, Debug, PartialEq)]
enum Forging {
    /// The items fly into the fire (from this time); the server's answer may come meanwhile.
    Going { since: i32, answer: Option<Result<u16, String>> },
    /// Forged: the item came out (at this time).
    Done { since: i32, item: u16 },
}

/// The animation's steps, in ms: items into the fire, the fire flaring, the item coming out.
const INTO_FIRE: i32 = 900;
const FLARE: i32 = 800;
const OUT: i32 = 700;
/// How long to wait for the server before giving up.
const NO_ANSWER: i32 = 8000;

/// `FAME_STAT`: the account's fame.
const FAME_STAT: u8 = 39;
/// The forge's sprite sheet (`tools/draw_forge_sprite.py`): six frames of fire, then a flash,
/// then the Enchanter's six frames.
const SHEET: &str = "customAssets32x32";
const FORGE_FRAMES: i32 = 6;
const FLASH: u32 = 6;
const ENCHANTER: u32 = 7;
const FRAME_MS: i32 = 180;
/// A socket filled from the forge storage rather than an inventory slot.
const STORAGE: u8 = 255;
/// A socket filled from the account's vault.
const VAULT: u8 = 254;
/// The vault chest (`Vault Chest`), drawn on a socket filled from the vault.
const VAULT_CHEST: u16 = 0x0504;

/// The forge window.
#[derive(Default)]
pub struct Forge {
    pub open: bool,
    tab: Tab,
    recipes: Vec<ForgeRecipe>,
    prices: HashMap<u16, i32>,
    loaded: bool,
    /// Which category each slot type belongs to, from the classes' `SlotTypes`.
    kinds: HashMap<i32, Category>,
    query: String,
    category: Category,
    slot: Option<i32>,
    ready_only: bool,
    rarity: Rarity,
    /// The recipes shown (indexes into `recipes`), and the first row drawn.
    shown: Vec<usize>,
    row: usize,
    rows: usize,
    picked: Option<usize>,
    /// The inventory slot put into each of the picked recipe's sockets (`STORAGE`: a shard from
    /// the forge storage; `VAULT`: an item from the vault).
    sockets: Vec<Option<u8>>,
    /// The forge storage's shards, in the server's order, and how many of each.
    shards: Vec<(u16, i32)>,
    /// Recipes that also take stat potions from the potion storage (the Infernal potions), by
    /// result: the potion and how many.
    storage_costs: HashMap<u16, (u16, i32)>,
    /// The potion storage's stat potions, and how many of each.
    potions: HashMap<u16, i32>,
    /// What the vault holds that the forge can take, and how many of each (an older server sends
    /// nothing).
    vault: HashMap<u16, i32>,
    forging: Option<Forging>,
    /// The Sell tab's picked slots.
    selling: Vec<u8>,
    /// The server's last word: (text, is it an error).
    message: Option<(String, bool)>,
    rect: Option<[f32; 4]>,
    hits: Vec<(Hit, [f32; 4])>,
    hover_item: Option<i32>,
    /// A piece to draw each slot type's outline from (`kind_item`), found once.
    kind_items: HashMap<i32, Option<u16>>,
    /// The hovered socket is filled from the vault: the tooltip says so.
    hover_vault: bool,
    /// What the inventory held when last drawn, by slot (the clicks and sockets work on it).
    inventory: Vec<(u8, i32)>,
    fame: i32,
    backpack: bool,
    /// The character is a Hard Mode one: only what it carries counts.
    hard: bool,
    now: i32,
    /// The Imprints tab's data (the shards, the vault's Enthroned gear) was asked for since the
    /// window opened.
    imp_asked: bool,
    /// The imprints list's first row shown (the wheel scrolls it), and how many it has.
    imp_scroll: usize,
    imp_count: usize,
    /// The Enchanter: the gear in each slot (equipment and inventory) with its imprints, the slot
    /// picked, the colour shown (3: Apotheosis), whether an imprint is on its way, the stats
    /// picked for the Apotheosis of Balance (raised, lowered, lowered), and the imprints of the
    /// item under the mouse.
    gear: Vec<(u8, i32, [u32; 4])>,
    vault_gear: Vec<(u16, u8, i32, [u32; 4])>,
    imp_pick: Option<imprints::Pick>,
    imp_kind: usize,
    imp_pending: bool,
    imp_choice: [u8; 3],
    hover_imprints: [u32; 4],
    /// Opened as the Cosmic Anvil (its Corrupt tab alone); the piece picked, whether a corruption
    /// is on its way, how far the last one moved each value, and each slot's corruption (slot,
    /// values, reversed).
    anvil: bool,
    cor_pick: Option<u8>,
    cor_pending: bool,
    cor_last: Option<[i32; 4]>,
    gear_corruption: Vec<(u8, [i32; 4], bool)>,
    /// Each gear slot's item data (a Realmforged item's form and temper).
    gear_data: Vec<(u8, String)>,
    /// The Realmforge: its lines, the one picked, the form picked, when an action went out (its
    /// answer not back yet), and the flare of the last that worked (time, item, action).
    rf_lines: Vec<realmforge::Line>,
    rf_pick: usize,
    rf_form: usize,
    rf_pending: Option<i32>,
    rf_flash: Option<(i32, u16, u8)>,
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

const COLS: usize = 5;

impl Forge {
    /// A new world: the search starts empty.
    pub fn clear_search(&mut self, data: &GameData) {
        if !self.query.is_empty() {
            self.query.clear();
            self.filter(data);
        }
    }

    /// Opens the window; the first time, it asks for the recipes.
    pub fn show(&mut self, data: &GameData) -> Option<Act> {
        self.open = true;
        self.anvil = false;
        self.imp_asked = false;
        self.tab = Tab::Forge;
        self.message = None;
        self.forging = None;
        self.selling.clear();
        if self.kinds.is_empty() {
            self.kinds = slot_categories(data);
        }
        (!self.loaded).then_some(Act::Data)
    }

    /// `--npc Forge:<tab>` (tests): open at that tab (`shards`, `sell`, `realmforge`).
    pub fn open_tab(&mut self, tab: &str) {
        if let Some(t) = match tab {
            "shards" => Some(Tab::Shards),
            "sell" => Some(Tab::Sell),
            "realmforge" => Some(Tab::Realmforge),
            _ => None,
        } {
            self.tab = t;
        }
    }

    /// Whether the recipes came.
    pub fn loaded(&self) -> bool {
        self.loaded
    }

    fn category_of(&self, data: &GameData, item: u16) -> (Category, i32) {
        let slot = data.objects.get(&item).map_or(0, |d| d.xml.int("SlotType", 0));
        (self.kinds.get(&slot).copied().unwrap_or(Category::Other), slot)
    }

    /// How many of this shard or realm material the forge storage holds (0 for anything else).
    fn stored(&self, item: u16) -> i32 {
        self.shards.iter().find(|&&(t, _)| t == item).map_or(0, |&(_, n)| n)
    }

    /// How many of this shard a recipe or an imprint can take from the forge storage.
    fn usable(&self, item: u16) -> i32 {
        if self.hard { 0 } else { self.stored(item) }
    }

    /// How many of this item the forge can take from the vault.
    fn vaulted(&self, item: u16) -> i32 {
        if self.hard { 0 } else { self.vault.get(&item).copied().unwrap_or(0) }
    }

    /// What to say when an ingredient isn't there.
    fn lacks(&self, text: &'static str) -> String {
        if self.hard { tr("Hard Mode: only what this character carries can be used.") } else { text }.into()
    }

    /// The stat potions a recipe takes from the potion storage, how many, and whether it holds them.
    fn storage_cost(&self, result: u16) -> Option<(u16, i32, bool)> {
        self.storage_costs.get(&result).map(|&(potion, n)| (potion, n, !self.hard && self.potions.get(&potion).copied().unwrap_or(0) >= n))
    }

    /// Whether the inventory, the forge storage and the vault hold all of a recipe's ingredients
    /// (and the potion storage its potions).
    fn can_make(&self, r: &ForgeRecipe) -> bool {
        if self.storage_cost(r.result).is_some_and(|(_, _, have)| !have) {
            return false;
        }
        let mut have: Vec<i32> = self.inventory.iter().map(|&(_, t)| t).collect();
        let (mut stored, mut vault) = if self.hard { Default::default() } else { (self.shards.clone(), self.vault.clone()) };
        r.items.iter().all(|&i| match have.iter().position(|&t| t == i as i32) {
            Some(k) => {
                have.swap_remove(k);
                true
            }
            None => match stored.iter_mut().find(|(t, n)| *t == i && *n > 0) {
                Some((_, n)) => {
                    *n -= 1;
                    true
                }
                None => match vault.get_mut(&i).filter(|n| **n > 0) {
                    Some(n) => {
                        *n -= 1;
                        true
                    }
                    None => false,
                },
            },
        })
    }

    fn price(&self, r: &ForgeRecipe) -> i32 {
        r.fame
    }

    /// The recipes the filters let through: untiered gear first, then tiered gear from the
    /// highest tier down, then everything else (`order`), each by category and name.
    fn filter(&mut self, data: &GameData) {
        let q = self.query.trim().to_lowercase();
        let name = |t: u16| data.objects.get(&t).map_or(String::new(), |d| d.display_id.to_lowercase());
        let tier = |t: u16| -> Option<i32> { data.objects.get(&t).and_then(|d| d.xml.text_of("Tier")).and_then(|t| t.trim().parse().ok()) };
        // the highest tier the forge makes of each slot type, for the Highest tier filter
        let mut top: HashMap<i32, i32> = HashMap::new();
        for r in &self.recipes {
            if let Some(t) = tier(r.result) {
                let e = top.entry(self.category_of(data, r.result).1).or_insert(t);
                *e = (*e).max(t);
            }
        }
        let mut shown: Vec<((u8, i32), Category, String, usize)> = self
            .recipes
            .iter()
            .enumerate()
            .filter(|(_, r)| {
                let (cat, slot) = self.category_of(data, r.result);
                (self.category == Category::All || cat == self.category)
                    && self.slot.is_none_or(|s| s == slot)
                    && (!self.ready_only || self.can_make(r))
                    && match self.rarity {
                        Rarity::Any => true,
                        Rarity::Untiered => tier(r.result).is_none() && cat != Category::Other,
                        Rarity::Top => tier(r.result).is_some_and(|t| top.get(&slot) == Some(&t)),
                    }
                    && (q.is_empty() || name(r.result).contains(&q) || r.items.iter().any(|&i| name(i).contains(&q)))
            })
            .map(|(i, r)| {
                let cat = self.category_of(data, r.result).0;
                let ascended = data.objects.get(&r.result).is_some_and(|d| d.xml.has("Ascended"));
                (order(cat, tier(r.result), ascended), cat, name(r.result), i)
            })
            .collect();
        shown.sort_by(|a, b| (a.0, a.1 as u8, &a.2).cmp(&(b.0, b.1 as u8, &b.2)));
        // A result several recipes make (an Ascended item from any T15 weapon) is listed once:
        // the first that can be made now, else the first.
        let mut seen: HashMap<u16, usize> = HashMap::new();
        let mut list: Vec<usize> = Vec::new();
        for (_, _, _, i) in shown {
            let result = self.recipes[i].result;
            match seen.get(&result) {
                Some(&at) => {
                    if !self.can_make(&self.recipes[list[at]]) && self.can_make(&self.recipes[i]) {
                        list[at] = i;
                    }
                }
                None => {
                    seen.insert(result, list.len());
                    list.push(i);
                }
            }
        }
        self.shown = list;
        self.row = 0;
    }

    /// The slot types among the recipes of the chosen category, for its second row of filters,
    /// each with the first recipe's result of it (its outline is the filter).
    fn slot_filters(&self, data: &GameData) -> Vec<(i32, u16)> {
        if matches!(self.category, Category::All | Category::Other) {
            return Vec::new();
        }
        let mut slots: Vec<(i32, u16)> = Vec::new();
        for r in &self.recipes {
            let (c, slot) = self.category_of(data, r.result);
            if c == self.category && !slots.iter().any(|&(t, _)| t == slot) {
                slots.push((slot, r.result));
            }
        }
        slots.sort_by_key(|&(t, _)| slot_name(t));
        slots
    }

    fn pick(&mut self, i: usize) {
        if self.forging.as_ref().is_some_and(|f| matches!(f, Forging::Going { .. })) {
            return;
        }
        // of the recipes making the same item, one that can be made now
        let result = self.recipes[i].result;
        let i = if self.can_make(&self.recipes[i]) {
            i
        } else {
            (0..self.recipes.len()).find(|&k| self.recipes[k].result == result && self.can_make(&self.recipes[k])).unwrap_or(i)
        };
        self.picked = Some(i);
        self.sockets = vec![None; self.recipes[i].items.len()];
        self.forging = None;
        self.message = None;
    }

    /// Puts an item of the right type into socket `k`, if there's one not in use: a shard from the
    /// forge storage, else from the inventory, else from the vault.
    fn insert(&mut self, k: usize) -> bool {
        let Some(r) = self.picked.map(|i| &self.recipes[i]) else { return false };
        let want = r.items[k] as i32;
        let used: Vec<u8> = self.sockets.iter().flatten().copied().collect();
        let using = |from: u8| self.sockets.iter().enumerate().filter(|&(j, s)| *s == Some(from) && r.items[j] == r.items[k]).count() as i32;
        // a shard comes from the forge storage while it has one not in use
        let found = if self.usable(r.items[k]) > using(STORAGE) {
            Some(STORAGE)
        } else if let Some(&(s, _)) = self.inventory.iter().find(|&&(s, t)| t == want && !used.contains(&s)) {
            Some(s)
        } else {
            (self.vaulted(r.items[k]) > using(VAULT)).then_some(VAULT)
        };
        if let Some(s) = found {
            self.sockets[k] = Some(s);
        }
        found.is_some()
    }

    /// The server's answers.
    pub fn event(&mut self, e: Event, data: &GameData) {
        match e {
            Event::Data(recipes, prices, costs) => {
                self.storage_costs = costs.into_iter().map(|c| (c.result, (c.potion, c.count as i32))).collect();
                log::info!("forge: {} recipes, {} prices", recipes.len(), prices.len());
                // an older server's advanced recipes, which needed the Forge Amulet, are left out
                self.recipes = recipes.into_iter().filter(|r| !r.advanced).collect();
                self.prices = prices.into_iter().map(|p| (p.item, p.fame)).collect();
                self.loaded = true;
                self.picked = None;
                self.filter(data);
            }
            Event::Shards(shards, potions) => {
                self.shards = shards.into_iter().map(|s| (s.item, s.count)).collect();
                self.potions = potions.into_iter().map(|s| (s.item, s.count)).collect();
                if self.loaded {
                    self.filter(data);
                }
            }
            Event::Vault(items) => {
                self.vault = items.into_iter().map(|s| (s.item, s.count)).collect();
                if self.loaded {
                    self.filter(data);
                }
            }
            Event::Result { sold: true, success, fame, message, .. } => {
                if success {
                    self.selling.clear();
                    self.message = Some((tf!("Sold for {price} fame.", price = crate::hud::group_digits(fame)), false));
                } else {
                    self.message = Some((message, true));
                }
            }
            Event::ImprintVault(items) => {
                self.vault_gear = items.into_iter().map(|g| (g.chest, g.slot, g.item as i32, [g.offensive as u32, g.defensive as u32, g.misc as u32, 0])).collect();
            }
            Event::Corrupt { success, message, changes, reversed } => {
                self.cor_pending = false;
                if success {
                    self.cor_last = Some(changes);
                    self.message = Some((
                        if reversed { tr("Corrupted. Its shots now fly back to you.") } else { tr("Corrupted.") }.into(),
                        false,
                    ));
                } else {
                    self.message = Some((message, true));
                }
            }
            Event::Realmforge { success, action, item, message } => self.realmforge_done(success, action, item, message, data),
            Event::Imprint { success, message } => {
                self.imp_pending = false;
                self.message = Some(if success { (tr("Imprinted.").into(), false) } else { (message, true) });
            }
            Event::Result { sold: false, success, item, message, .. } => {
                if let Some(Forging::Going { answer, .. }) = &mut self.forging {
                    *answer = Some(if success { Ok(item) } else { Err(message) });
                }
            }
        }
    }

    pub fn click(&mut self, pos: (f64, f64), data: &GameData) -> Option<Act> {
        if self.rect.is_some_and(|r| !inside(r, pos)) {
            self.close();
            return None;
        }
        let hit = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h)?;
        match hit {
            Hit::ImpItem(slot) => {
                // the picked piece again puts it back, to see every imprint
                self.imp_pick = if self.imp_pick == Some(slot) { None } else { Some(slot) };
                self.imp_scroll = 0;
                self.message = None;
            }
            Hit::ImpClear => {
                self.imp_pick = None;
                self.imp_scroll = 0;
                self.message = None;
            }
            Hit::ImpKind(k) => {
                self.imp_kind = k;
                self.imp_scroll = 0;
                self.message = None;
            }
            Hit::ImpApply(id) => return self.imprint(id, data),
            Hit::CorItem(slot) => {
                self.cor_pick = if self.cor_pick == Some(slot) { None } else { Some(slot) };
                self.cor_last = None;
                self.message = None;
            }
            Hit::CorApply => return self.corrupt(data),
            Hit::RfLine(i) => {
                self.rf_pick = i;
                self.message = None;
            }
            Hit::RfForm(k) => {
                self.rf_form = k;
                self.message = None;
            }
            Hit::RfAct(action, slot) => return self.realmforge(action, slot, data),
            Hit::ImpChoice(k) => self.next_choice(k),
            Hit::Tab(t) => {
                if !matches!(self.forging, Some(Forging::Going { .. })) {
                    self.tab = t;
                    self.message = None;
                    // each side's data, the first time its tabs show
                    if t == Tab::Imprints && !self.imp_asked {
                        self.imp_asked = true;
                        self.imp_pending = false;
                        return Some(Act::ImprintShards);
                    }
                    if t != Tab::Imprints && t != Tab::Corrupt && !self.loaded {
                        return Some(Act::Data);
                    }
                }
            }
            Hit::Close => self.close(),
            Hit::Search => {}
            Hit::Category(c) => {
                self.category = c;
                self.slot = None;
                self.filter(data);
            }
            Hit::Rarity(k) => {
                self.rarity = if self.rarity == k { Rarity::Any } else { k };
                self.filter(data);
            }
            Hit::Slot(s) => {
                self.slot = s;
                self.filter(data);
            }
            Hit::Ready => {
                self.ready_only = !self.ready_only;
                self.filter(data);
            }
            Hit::Recipe(i) => self.pick(i),
            Hit::Up => self.row = self.row.saturating_sub(self.rows.max(1)),
            Hit::Down => self.scroll(self.rows.max(1) as i32),
            Hit::Socket(k) => {
                if self.forging.is_none() {
                    if self.sockets[k].is_some() {
                        self.sockets[k] = None;
                    } else if !self.insert(k) {
                        self.message = Some((self.lacks(tr("You have none of those in your inventory, forge storage or vault.")), true));
                    }
                }
            }
            Hit::InsertAll => {
                if self.forging.is_none() {
                    let mut missing = false;
                    for k in 0..self.sockets.len() {
                        if self.sockets[k].is_none() {
                            missing |= !self.insert(k);
                        }
                    }
                    self.message = missing.then(|| (self.lacks(tr("Some ingredients aren't in your inventory, forge storage or vault.")), true));
                }
            }
            Hit::Forge => {
                let r = &self.recipes[self.picked?];
                if self.sockets.iter().any(Option::is_none) {
                    self.message = Some((tr("Put every ingredient in first.").into(), true));
                } else if self.fame < self.price(r) {
                    self.message = Some((tr("Not enough fame.").into(), true));
                } else {
                    let slots: Vec<u8> = self.sockets.iter().flatten().copied().filter(|&s| s != STORAGE && s != VAULT).collect();
                    self.message = None;
                    self.forging = Some(Forging::Going { since: self.now, answer: None });
                    return Some(Act::Forge(r.result, slots));
                }
            }
            Hit::Again => {
                if let Some(i) = self.picked {
                    self.pick(i);
                }
            }
            Hit::SellSlot(s) => {
                if let Some(i) = self.selling.iter().position(|&p| p == s) {
                    self.selling.remove(i);
                } else {
                    self.selling.push(s);
                }
                self.message = None;
            }
            Hit::SellAll => {
                self.selling = self.inventory.iter().filter(|(_, t)| self.prices.contains_key(&(*t as u16))).map(|&(s, _)| s).collect();
                self.message = None;
            }
            Hit::Sell => {
                if self.selling.is_empty() {
                    self.message = Some((tr("Pick items to sell first.").into(), true));
                } else {
                    return Some(Act::Sell(self.selling.clone()));
                }
            }
            Hit::Withdraw(item) => {
                if self.hard {
                    self.message = Some((self.lacks(""), true));
                } else if self.stored(item) <= 0 {
                    self.message = Some((tr("None of those in your forge storage.").into(), true));
                } else {
                    self.message = None;
                    return Some(Act::Withdraw(item));
                }
            }
        }
        None
    }

    fn close(&mut self) {
        // A forging in flight finishes on the server whatever the window does.
        self.open = false;
        self.forging = None;
    }

    pub fn scroll(&mut self, rows: i32) {
        if self.tab == Tab::Imprints {
            self.imp_scroll = (self.imp_scroll as i32 + rows).clamp(0, self.imp_count.saturating_sub(1) as i32) as usize;
            return;
        }
        let total = self.shown.len().div_ceil(COLS);
        let max = total.saturating_sub(self.rows.max(1));
        self.row = (self.row as i32 + rows).clamp(0, max as i32) as usize;
    }

    /// A key while the window is open: typing into the search, Escape to close.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>, data: &GameData) {
        match code {
            KeyCode::Escape => self.close(),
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

    /// Reads the inventory and fame, and drops sockets whose item has gone.
    fn look(&mut self, me: Option<&GameObj>) {
        self.inventory.clear();
        let Some(me) = me else { return };
        self.backpack = me.stat_int(crate::hud::stat::HAS_BACKPACK).unwrap_or(0) != 0;
        self.hard = me.stat_int(bsk_proto::stat::HARD_MODE).unwrap_or(0) & 1 != 0;
        for slot in 4..if self.backpack { 20 } else { 12 } {
            let item = me.stat_int(crate::hud::slot_stat(slot)).unwrap_or(-1);
            if item > 0 {
                self.inventory.push((slot, item));
            }
        }
        self.fame = me.stat_int(FAME_STAT).unwrap_or(0);
        self.gear.clear();
        self.gear_data.clear();
        for slot in 0..if self.backpack { 20 } else { 12 } {
            let item = me.stat_int(crate::hud::slot_stat(slot)).unwrap_or(-1);
            if item > 0 {
                self.gear.push((slot, item, crate::hud::slot_imprints(me, slot)));
                if self.tab == Tab::Realmforge {
                    self.gear_data.push((slot, me.stat_str(crate::hud::slot_data_stat(slot)).unwrap_or("").to_owned()));
                }
            }
        }
        self.gear_corruption =
            self.gear.iter().map(|g| (g.0, crate::hud::slot_corruption(me, g.0), crate::hud::slot_reversed(me, g.0))).collect();
        if self.forging.is_none() {
            if let Some(r) = self.picked.map(|i| self.recipes[i].clone()) {
                let mut from_storage: HashMap<u16, i32> = HashMap::new();
                let mut from_vault: HashMap<u16, i32> = HashMap::new();
                for (k, s) in self.sockets.iter_mut().enumerate() {
                    let gone = match *s {
                        Some(STORAGE) => {
                            let n = from_storage.entry(r.items[k]).or_insert(0);
                            *n += 1;
                            self.hard || *n > self.shards.iter().find(|&&(t, _)| t == r.items[k]).map_or(0, |&(_, c)| c)
                        }
                        Some(VAULT) => {
                            let n = from_vault.entry(r.items[k]).or_insert(0);
                            *n += 1;
                            self.hard || *n > self.vault.get(&r.items[k]).copied().unwrap_or(0)
                        }
                        Some(slot) => !self.inventory.contains(&(slot, r.items[k] as i32)),
                        None => false,
                    };
                    if gone {
                        *s = None;
                    }
                }
            }
        }
        let inv = &self.inventory;
        self.selling.retain(|s| inv.iter().any(|(i, _)| i == s));
    }

    /// Moves the forging along: on to Done once the fire has flared and the server said yes,
    /// back to the sockets if it said no or never answered.
    fn advance(&mut self) {
        let now = self.now;
        if let Some(Forging::Going { since, answer }) = &self.forging {
            let t = now - since;
            match answer {
                Some(Ok(item)) if t >= INTO_FIRE + FLARE => self.forging = Some(Forging::Done { since: now, item: *item }),
                Some(Err(why)) => {
                    self.message = Some((why.clone(), true));
                    self.forging = None;
                }
                None if t > NO_ANSWER => {
                    self.message = Some((tr("The forge didn't answer. Check your inventory.").into(), true));
                    self.forging = None;
                }
                _ => {}
            }
            if matches!(self.forging, Some(Forging::Done { .. })) {
                self.sockets.iter_mut().for_each(|s| *s = None);
            }
        }
    }

    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        self.hits.clear();
        self.hover_item = None;
        self.hover_vault = false;
        self.hover_imprints = [0; 4];
        if !self.open {
            self.rect = None;
            return;
        }
        self.now = now;
        self.look(me);
        self.advance();
        let (dw, dh) = (860.0, 580.0);
        let (s, r) = lay.window(dw, dh, 0.96);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);
        // The header row: the title, the tabs in the middle of the window, the fame and the close
        // button, all centred on one line.
        let mid = r[1] + 32.0 * s;
        let ts = font(22.0);
        let title = if self.anvil { tr("Cosmic Anvil") } else { tr("Divine Workbench") };
        ui.label(title, r[0] + 22.0 * s, (mid - ui.digit_middle(ts, true)).round(), ts, true, color::GOLD);
        let all: &[(Tab, &str)] = &[(Tab::Forge, tr("Forge")), (Tab::Shards, tr("Shards")), (Tab::Sell, tr("Sell for fame")), (Tab::Imprints, tr("Imprints")), (Tab::Realmforge, tr("Realmforge"))];
        let anvil: &[(Tab, &str)] = &[(Tab::Corrupt, tr("Corrupt"))];
        let tabs = if self.anvil { anvil } else { all };
        let cs = font(13.0);
        let widths: Vec<f32> = tabs.iter().map(|(_, l)| ui.measure(l, cs, true) + 36.0 * s).collect();
        let gap = 8.0 * s;
        let mut x = (r[0] + (r[2] - widths.iter().sum::<f32>() - gap) / 2.0).round();
        for (&(t, label), w) in tabs.iter().zip(widths) {
            let tr = [x, (mid - 14.0 * s).round(), w, 28.0 * s];
            self.chip(ui, tr, label, t == self.tab, mouse, cs);
            self.hits.push((Hit::Tab(t), tr));
            x += w + gap;
        }
        let ft = crate::hud::group_digits(self.fame);
        let fs = font(15.0);
        let fw = fame_width(ui, &ft, fs, s);
        let fx = r[0] + r[2] - fw - 60.0 * s;
        let fy = (mid - ui.digit_middle(fs, true)).round();
        fame_text(ui, &ft, fx, fy, fs, color::TEXT, s);
        // underlined in the ember accent
        ui.rect(fx, (mid + fs * 0.62).round(), fw, (2.0 * s).max(1.0).round(), color::ACCENT, 1.0);
        let cb = [r[0] + r[2] - 42.0 * s, (mid - 14.0 * s).round(), 28.0 * s, 28.0 * s];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xs = font(16.0);
        let xw = ui.measure("×", xs, true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - xs * 1.22) / 2.0, xs, true, color::TEXT_DIM);
        self.hits.push((Hit::Close, cb));

        let body = [r[0] + 22.0 * s, r[1] + 62.0 * s, r[2] - 44.0 * s, r[3] - 110.0 * s];
        match self.tab {
            Tab::Forge => self.draw_forge(ui, body, s, mouse, now),
            Tab::Sell => self.draw_sell(ui, body, s, mouse),
            Tab::Shards => self.draw_shards(ui, body, s, mouse),
            Tab::Imprints => self.draw_imprints(ui, me, body, s, mouse, now),
            Tab::Corrupt => self.draw_corrupt(ui, body, s, mouse),
            Tab::Realmforge => self.draw_realmforge(ui, body, s, mouse, now),
        }
        let foot_y = r[1] + r[3] - 36.0 * s;
        if let Some((m, err)) = &self.message {
            ui.label(m, r[0] + 22.0 * s, foot_y, font(13.0), true, if *err { color::DANGER } else { color::GOOD });
        } else if !self.loaded && self.tab != Tab::Imprints && self.tab != Tab::Corrupt {
            ui.label(tr("Asking the forge for its recipes..."), r[0] + 22.0 * s, foot_y, font(13.0), false, color::TEXT_MUTED);
        }
        if let Some(item) = self.hover_item {
            let mut lines = crate::hud::item_tooltip_imprinted(ui.data, item, me, SlotKind::Shop, self.hover_imprints);
            if self.hover_vault {
                let n = self.vaulted(item as u16);
                lines.push(crate::hud::Line::gap());
                lines.push(crate::hud::Line::new(&tf!("From your vault ({n} there)", n), 12.0, true, color::GOOD));
            }
            crate::hud::draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
        }
    }

    fn chip(&self, ui: &mut Ui, r: [f32; 4], label: &str, on: bool, mouse: (f64, f64), size: f32) {
        let fill = if on { color::ACCENT } else if inside(r, mouse) { color::SECONDARY } else { color::CHIP };
        theme::fill(ui.renderer, r, r[3] / 2.0, fill, 1.0);
        let lw = ui.measure(label, size, true);
        ui.label(label, r[0] + (r[2] - lw) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
    }

    /// A row of chips from `x`, wrapping within `right`; returns the y below them.
    #[allow(clippy::too_many_arguments)]
    fn chips(&mut self, ui: &mut Ui, x: f32, y: f32, right: f32, items: &[(Hit, String, bool)], s: f32, mouse: (f64, f64)) -> f32 {
        let (h, gap, size) = (24.0 * s, 5.0 * s, (11.5 * s).round().max(9.0));
        let (mut cx, mut cy) = (x, y);
        for (hit, label, on) in items {
            let w = ui.measure(label, size, true) + 15.0 * s;
            if cx + w > right && cx > x {
                cx = x;
                cy += h + gap;
            }
            let r = [cx, cy, w, h];
            self.chip(ui, r, label, *on, mouse, size);
            self.hits.push((*hit, r));
            cx += w + gap;
        }
        cy + h + gap
    }

    /// A kind of gear (a slot type) as the Collection shows it: `item`'s outline in a chip, its
    /// name over it while the mouse is on it.
    #[allow(clippy::too_many_arguments)]
    fn kind_chip(&mut self, ui: &mut Ui, r: [f32; 4], slot: i32, item: u16, on: bool, mouse: (f64, f64), s: f32, hit: Hit) {
        let over = inside(r, mouse);
        theme::fill(ui.renderer, r, 7.0 * s, if on { color::ACCENT } else if over { color::SECONDARY } else { color::CHIP }, 1.0);
        kind_outline(ui, item, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, r[3], if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
        if over {
            kind_tip(ui, slot_name(slot), r[0] + r[2] / 2.0, r[1], s);
        }
        self.hits.push((hit, r));
    }

    fn draw_forge(&mut self, ui: &mut Ui, body: [f32; 4], s: f32, mouse: (f64, f64), now: i32) {
        let font = |size: f32| (size * s).round().max(9.0);
        let left = [body[0], body[1], 324.0 * s, body[3]];
        let right = [left[0] + left[2] + 18.0 * s, body[1], body[2] - left[2] - 18.0 * s, body[3]];
        // The search and the filters.
        let fr = [left[0], left[1], left[2], 32.0 * s];
        ui.field_box(fr, true, s);
        crate::textedit::boxes::shown(fr, &self.query, false, false);
        let fs = font(14.0);
        let ty = fr[1] + (fr[3] - fs * 1.22) / 2.0;
        if self.query.is_empty() {
            ui.label(tr("Search the Forge..."), fr[0] + 10.0 * s, ty, fs, false, color::TEXT_MUTED);
        } else {
            let q = self.query.clone();
            ui.label(&q, fr[0] + 10.0 * s, ty, fs, false, color::TEXT);
        }
        if (now / 500) % 2 == 0 {
            let cx = fr[0] + 10.0 * s + ui.measure(&self.query.clone(), fs, false) + s;
            ui.rect(cx, fr[1] + 7.0 * s, (1.5 * s).max(1.0), fr[3] - 14.0 * s, color::ACCENT, 1.0);
        }
        self.hits.push((Hit::Search, fr));
        let mut cats: Vec<(Hit, String, bool)> = CATEGORIES.iter().map(|&(c, l)| (Hit::Category(c), tr(l).to_owned(), c == self.category)).collect();
        for (k, label) in [(Rarity::Untiered, "UT"), (Rarity::Top, tr("Highest tier"))] {
            cats.push((Hit::Rarity(k), label.to_owned(), self.rarity == k));
        }
        let mut y = self.chips(ui, left[0], fr[1] + fr[3] + 10.0 * s, left[0] + left[2], &cats, s, mouse);
        let slots = self.slot_filters(ui.data);
        if !slots.is_empty() {
            // "Any", then each kind's outline (its name on hover), as the Collection shows them
            let (h, gap, size) = (30.0 * s, 5.0 * s, (11.5 * s).round().max(9.0));
            let aw = ui.measure(tr("Any"), size, true) + 15.0 * s;
            let ar = [left[0], y, aw, h];
            self.chip(ui, ar, tr("Any"), self.slot.is_none(), mouse, size);
            self.hits.push((Hit::Slot(None), ar));
            let mut x = left[0] + aw + gap;
            for (t, item) in slots {
                if x + h > left[0] + left[2] {
                    x = left[0];
                    y += h + gap;
                }
                self.kind_chip(ui, [x, y, h, h], t, item, self.slot == Some(t), mouse, s, Hit::Slot(Some(t)));
                x += h + gap;
            }
            y += h + gap;
        }
        // The recipes, as many rows as fit above the paging.
        let cell = 54.0 * s;
        let gap = 7.5 * s;
        let by = left[1] + left[3] - 28.0 * s;
        let gy = y + 4.0 * s;
        self.rows = (((by - 8.0 * s - gy) / (cell + gap)).floor() as usize).max(1);
        let picked = self.picked;
        for (n, &i) in self.shown.clone().iter().skip(self.row * COLS).take(COLS * self.rows).enumerate() {
            let r = self.recipes[i].clone();
            let sr = [left[0] + (n % COLS) as f32 * (cell + gap), gy + (n / COLS) as f32 * (cell + gap), cell, cell];
            let over = inside(sr, mouse);
            let edge = if picked == Some(i) { Some(color::GOLD) } else { crate::screens::tier_edge(ui.data, r.result as i32) };
            ui.slot_box(sr, edge, over, s);
            ui.item_icon(r.result as i32, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
            if self.can_make(&r) {
                theme::fill(ui.renderer, [sr[0] + sr[2] - 11.0 * s, sr[1] + 4.0 * s, 7.0 * s, 7.0 * s], 3.5 * s, color::GOOD, 1.0);
            }
            if over {
                self.hover_item = Some(r.result as i32);
            }
            self.hits.push((Hit::Recipe(i), sr));
        }
        if self.loaded && self.shown.is_empty() {
            ui.label(tr("No recipes match."), left[0], gy + 6.0 * s, font(13.0), false, color::TEXT_MUTED);
        }
        let (up, down) = ([left[0], by, 56.0 * s, 26.0 * s], [left[0] + 62.0 * s, by, 56.0 * s, 26.0 * s]);
        ui.button(up, tr("Up"), Kind::Secondary, inside(up, mouse), s * 0.8);
        ui.button(down, tr("Down"), Kind::Secondary, inside(down, mouse), s * 0.8);
        self.hits.push((Hit::Up, up));
        self.hits.push((Hit::Down, down));
        let rb = [left[0] + 126.0 * s, by, left[2] - 126.0 * s, 26.0 * s];
        self.chip(ui, rb, tr("Forge Ready Items"), self.ready_only, mouse, font(11.5));
        self.hits.push((Hit::Ready, rb));

        self.draw_stage(ui, right, s, mouse, now);
    }

    /// The picked recipe on the forge: the result at the top, the forge in the middle, the
    /// ingredient sockets below, and the animation over them.
    fn draw_stage(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64), now: i32) {
        let font = |size: f32| (size * s).round().max(9.0);
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::WARM_TOP, 0.95), (color::WARM_BOTTOM, 0.95)));
        // A warm glow behind the forge.
        let (fx, fy) = (r[0] + r[2] / 2.0, r[1] + r[3] * 0.47);
        for k in 0..5 {
            let rad = (150.0 - k as f32 * 26.0) * s;
            theme::fill(ui.renderer, [fx - rad, fy - rad * 0.8, rad * 2.0, rad * 1.6], rad * 0.8, color::GOLD, 0.025 + k as f32 * 0.012);
        }
        let frame = ((now / FRAME_MS).rem_euclid(FORGE_FRAMES)) as u32;
        let Some(i) = self.picked else {
            ui.tile_icon(SHEET, frame, 80, fx, fy, s);
            let t = tr("Pick a recipe to forge.");
            let w = ui.measure(t, font(14.0), false);
            ui.label(t, fx - w / 2.0, r[1] + 20.0 * s, font(14.0), false, color::TEXT_MUTED);
            return;
        };
        let rec = self.recipes[i].clone();
        // The result: its name, kind and price.
        let name = ui.data.objects.get(&rec.result).map_or(String::new(), |d| d.display_id.clone());
        let (cat, slot) = self.category_of(ui.data, rec.result);
        let tier = ui.data.objects.get(&rec.result).and_then(|d| d.xml.text_of("Tier").map(|t| format!("T{} ", t.trim()))).unwrap_or_default();
        let kind = if cat == Category::Other { String::new() } else { format!("{tier}{}", crate::hud::slot_type_name(slot)) };
        let rs = 64.0 * s;
        let result_box = [r[0] + 18.0 * s, r[1] + 16.0 * s, rs, rs];
        ui.label(&name, result_box[0] + rs + 14.0 * s, result_box[1] + 4.0 * s, font(17.0), true, color::TEXT);
        if !kind.is_empty() {
            ui.label(&kind, result_box[0] + rs + 14.0 * s, result_box[1] + 28.0 * s, font(12.0), false, color::TEXT_DIM);
        }
        let price = self.price(&rec);
        let afford = self.fame >= price;
        let (px, py) = (result_box[0] + rs + 14.0 * s, result_box[1] + 46.0 * s);
        let pt = crate::hud::group_digits(price);
        fame_text(ui, &pt, px, py, font(13.0), if afford { color::GOLD } else { color::DANGER }, s);

        // The result's slot: empty until forged, then the item with a burst behind it.
        let done = match &self.forging {
            Some(Forging::Done { since, item }) => Some((now - since, *item)),
            _ => None,
        };
        if let Some((t, _)) = done {
            let pulse = 0.5 + 0.5 * ((t as f32) / 300.0).sin();
            let g = 10.0 * s + pulse * 6.0 * s;
            theme::fill(ui.renderer, [result_box[0] - g, result_box[1] - g, rs + 2.0 * g, rs + 2.0 * g], 12.0 * s, color::GOLD, 0.18);
        }
        ui.slot_box(result_box, Some(color::GOLD), inside(result_box, mouse), s);
        let show_result = match (&self.forging, done) {
            (_, Some((t, _))) => t >= OUT,
            (None, _) => true,
            _ => false,
        };
        if show_result {
            ui.item_icon(rec.result as i32, 160, result_box[0] + rs / 2.0, result_box[1] + rs / 2.0, s * 0.8);
            if done.is_none() {
                theme::fill(ui.renderer, result_box, 5.0 * s, 0x000000, 0.45);
            }
        }
        if inside(result_box, mouse) {
            self.hover_item = Some(rec.result as i32);
        }

        // The forge, flaring while it works.
        let going = match &self.forging {
            Some(Forging::Going { since, .. }) => Some(now - since),
            _ => None,
        };
        let flare = going.map_or(0.0, |t| ((t - INTO_FIRE) as f32 / FLARE as f32).clamp(0.0, 1.0));
        let forge_size = 80 + (flare * 12.0) as i32;
        ui.tile_icon(SHEET, frame, forge_size, fx, fy, s);
        let mouth = (fx, fy - 6.0 * s);
        if flare > 0.0 {
            // The flash grows over the forge's mouth, and sparks fly.
            let k = flare * (1.0 + 0.15 * ((now as f32) / 60.0).sin());
            ui.tile_icon(SHEET, FLASH, (30.0 + 70.0 * k) as i32, mouth.0, mouth.1, s);
            sparks(ui, mouth, flare, now, s);
        }

        // The sockets: in a row under the forge.
        let n = rec.items.len();
        let cell = 50.0 * s;
        let gap = 10.0 * s;
        let row_w = n as f32 * cell + (n.saturating_sub(1)) as f32 * gap;
        // a line for the potion storage's potions under them takes room above the buttons
        let potion_line = if self.storage_cost(rec.result).is_some() && done.is_none() { 32.0 } else { 0.0 };
        let sy = r[1] + r[3] - (120.0 + potion_line) * s;
        let sx = fx - row_w / 2.0;
        // a result several recipes make: say so (the list shows it once)
        let others = self.recipes.iter().filter(|o| o.result == rec.result).count();
        let label = if others > 1 { tf!("Ingredients  ·  one of {others} recipes", others) } else { tr("Ingredients").to_owned() };
        let lw = ui.measure(&label, font(12.0), true);
        ui.label(&label, fx - lw / 2.0, sy - 22.0 * s, font(12.0), true, color::TEXT_DIM);
        for (k, &item) in rec.items.iter().enumerate() {
            let cr = [sx + k as f32 * (cell + gap), sy, cell, cell];
            let inserted = self.sockets.get(k).copied().flatten();
            let have = inserted.is_some() || self.inventory.iter().any(|&(_, t)| t == item as i32) || self.usable(item) > 0 || self.vaulted(item) > 0;
            let edge = if inserted.is_some() { Some(color::GOLD) } else if have { crate::screens::tier_edge(ui.data, item as i32) } else { Some(color::DANGER) };
            // Once forged, the sockets stand empty: their items went into the fire.
            if done.is_some() {
                ui.slot_box(cr, None, false, s);
                continue;
            }
            ui.slot_box(cr, edge, inside(cr, mouse) && self.forging.is_none(), s);
            let (cx, cy) = (cr[0] + cell / 2.0, cr[1] + cell / 2.0);
            match going {
                // Each item flies into the fire in turn, shrinking.
                Some(t) => {
                    let start = k as i32 * 120;
                    let p = ((t - start) as f32 / (INTO_FIRE - 300) as f32).clamp(0.0, 1.0);
                    if p < 1.0 {
                        let e = p * p;
                        let (x, y) = (cx + (mouth.0 - cx) * e, cy + (mouth.1 - cy) * e - (1.0 - (2.0 * p - 1.0).powi(2)) * 40.0 * s);
                        ui.item_icon(item as i32, 80, x, y, s * (1.0 - 0.7 * e));
                    }
                }
                None => {
                    ui.item_icon(item as i32, 80, cx, cy, s);
                    if inserted.is_none() {
                        theme::fill(ui.renderer, cr, 5.0 * s, 0x000000, if have { 0.35 } else { 0.6 });
                    }
                    // a shard: how many the forge storage holds
                    if !self.hard && self.shards.iter().any(|&(t, _)| t == item) {
                        let t = self.stored(item).to_string();
                        let fs = font(11.0);
                        let w = ui.measure(&t, fs, true);
                        let col = if inserted == Some(STORAGE) { color::GOLD } else { color::TEXT_DIM };
                        ui.label(&t, cr[0] + cr[2] - w - 4.0 * s, cr[1] + cr[3] - fs * 1.25, fs, true, col);
                    } else if inserted == Some(VAULT) {
                        // from the vault: the vault chest in the corner, and how many it holds
                        crate::hud::object_icon(ui, VAULT_CHEST, cr[0] + 10.0 * s, cr[1] + 10.0 * s, 14.0 * s);
                        let t = self.vaulted(item).to_string();
                        let fs = font(11.0);
                        let w = ui.measure(&t, fs, true);
                        ui.label(&t, cr[0] + cr[2] - w - 4.0 * s, cr[1] + cr[3] - fs * 1.25, fs, true, color::GOOD);
                    }
                }
            }
            if inside(cr, mouse) {
                self.hover_item = Some(item as i32);
                self.hover_vault = inserted == Some(VAULT);
            }
            self.hits.push((Hit::Socket(k), cr));
        }

        // Stat potions from the potion storage (the Infernal potions): beside the sockets, how many
        // it takes and how many the storage holds.
        if let (Some((potion, n, have)), None) = (self.storage_cost(rec.result), done) {
            let held = self.potions.get(&potion).copied().unwrap_or(0);
            let name = ui.data.objects.get(&potion).map_or(String::new(), |d| d.display_id.clone());
            let text = tf!("+ {n} {name} from your potion storage ({held})", n, name, held);
            let fs = font(12.0);
            let tw = ui.measure(&text, fs, true);
            let icon = 22.0 * s;
            let x = fx - (icon + 4.0 * s + tw) / 2.0;
            let y = sy + cell + 10.0 * s;
            ui.item_icon(potion as i32, 40, x + icon / 2.0, y + icon / 2.0, s);
            ui.label(&text, x + icon + 4.0 * s, y + (icon - fs * 1.22) / 2.0, fs, true, if have { color::GOOD } else { color::DANGER });
        }

        // The item coming out of the fire into its slot.
        if let Some((t, item)) = done {
            if t < OUT {
                let p = t as f32 / OUT as f32;
                let e = 1.0 - (1.0 - p).powi(2);
                let (tx, ty) = (result_box[0] + rs / 2.0, result_box[1] + rs / 2.0);
                let (x, y) = (mouth.0 + (tx - mouth.0) * e, mouth.1 + (ty - mouth.1) * e - (1.0 - (2.0 * p - 1.0).powi(2)) * 50.0 * s);
                ui.tile_icon(SHEET, FLASH, (60.0 * (1.0 - p) + 20.0) as i32, x, y, s);
                ui.item_icon(item as i32, 160, x, y, s * (0.3 + 0.5 * e));
            }
        }

        // The buttons, or what was made.
        let by = r[1] + r[3] - 52.0 * s;
        let bw = 170.0 * s;
        if let Some((t, item)) = done {
            if t >= OUT {
                let name = ui.data.objects.get(&item).map_or(String::new(), |d| d.display_id.clone());
                let msg = tf!("Forged {name}!", name);
                let w = ui.measure(&msg, font(14.0), true);
                ui.label(&msg, fx - w / 2.0, sy - 46.0 * s, font(14.0), true, color::GOLD);
            }
            let ab = [fx - bw / 2.0, by, bw, 36.0 * s];
            ui.button(ab, tr("Forge another"), Kind::Secondary, inside(ab, mouse), s);
            self.hits.push((Hit::Again, ab));
        } else if going.is_some() {
            let t = tr("Forging...");
            let w = ui.measure(t, font(15.0), true);
            ui.label(t, fx - w / 2.0, by + 8.0 * s, font(15.0), true, color::GOLD);
        } else {
            let ib = [fx - bw - 6.0 * s, by, bw, 36.0 * s];
            let fb = [fx + 6.0 * s, by, bw, 36.0 * s];
            ui.button(ib, tr("Insert all"), Kind::Secondary, inside(ib, mouse), s);
            let ready = self.sockets.iter().all(Option::is_some) && afford && self.storage_cost(rec.result).is_none_or(|(_, _, have)| have);
            let label = tf!("Forge  ·  {price}", price = crate::hud::group_digits(price));
            fame_button(ui, fb, &label, if ready { Kind::Primary } else { Kind::Secondary }, inside(fb, mouse), s);
            self.hits.push((Hit::InsertAll, ib));
            self.hits.push((Hit::Forge, fb));
        }
    }

    /// The Shards tab: the forge storage, the Infernal shards on one row and the Ascended on
    /// the next (the server's order, four a row), each with its count; a click takes one out.
    fn draw_shards(&mut self, ui: &mut Ui, body: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        ui.label(tr("Forge storage"), body[0], body[1], font(14.0), true, color::TEXT_DIM);
        let help = if self.hard {
            tr("Hard Mode: only what this character carries can be used.")
        } else {
            tr("Shards you use go here, and the forge takes a recipe's shards from here. Click a shard to take one out.")
        };
        ui.label(help, body[0], body[1] + 22.0 * s, font(12.0), false, color::TEXT_MUTED);
        if self.shards.is_empty() {
            ui.label(tr("This server has no forge storage yet."), body[0], body[1] + 60.0 * s, font(13.0), false, color::TEXT_MUTED);
            return;
        }
        // the forge shards, and after them the realm's materials (a row of eight each)
        let many = self.shards.len() > 8;
        let cell = if many { 50.0 * s } else { 64.0 * s };
        let cols = if many { 8 } else { 4 };
        let gx = if many { (body[2] - cols as f32 * cell) / (cols - 1) as f32 } else { 120.0 * s };
        let gy = if many { 30.0 * s } else { 52.0 * s };
        let grid_w = cols as f32 * cell + (cols - 1) as f32 * gx;
        let x0 = body[0] + (body[2] - grid_w) / 2.0;
        let y0 = body[1] + 70.0 * s;
        for (n, &(item, count)) in self.shards.clone().iter().enumerate() {
            let sr = [x0 + (n % cols) as f32 * (cell + gx), y0 + (n / cols) as f32 * (cell + gy), cell, cell];
            let over = inside(sr, mouse);
            let edge = if count > 0 { crate::screens::tier_edge(ui.data, item as i32) } else { None };
            ui.slot_box(sr, edge, over && count > 0, s);
            ui.item_icon(item as i32, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s * if many { 0.9 } else { 1.1 });
            if count <= 0 {
                theme::fill(ui.renderer, sr, 5.0 * s, 0x000000, 0.55);
            }
            let t = crate::hud::group_digits(count);
            let fs = font(12.0);
            let w = ui.measure(&t, fs, true);
            ui.label(&t, sr[0] + sr[2] - w - 5.0 * s, sr[1] + sr[3] - fs * 1.3, fs, true, if count > 0 { color::TEXT } else { color::TEXT_MUTED });
            let name = ui.data.objects.get(&item).map_or(String::new(), |d| d.display_id.clone());
            let ns = font(if many { 10.5 } else { 11.5 });
            let room = cell + gx - 6.0 * s;
            let ns = ui.fit_size(&name, room, ns, false);
            let nw = ui.measure(&name, ns, false);
            ui.label(&name, sr[0] + (sr[2] - nw) / 2.0, sr[1] + sr[3] + 5.0 * s, ns, false, color::TEXT_DIM);
            if over {
                self.hover_item = Some(item as i32);
            }
            self.hits.push((Hit::Withdraw(item), sr));
        }
    }

    /// The Sell tab: the inventory, each item with the fame the forge pays under it.
    fn draw_sell(&mut self, ui: &mut Ui, body: [f32; 4], s: f32, mouse: (f64, f64)) {
        let font = |size: f32| (size * s).round().max(9.0);
        ui.label(tr("Pick items to sell to the forge for fame"), body[0], body[1], font(14.0), true, color::TEXT_DIM);
        let cell = 64.0 * s;
        let (gx, gy) = (22.0 * s, 34.0 * s);
        let cols = 8;
        let grid_w = cols as f32 * cell + (cols - 1) as f32 * gx;
        let x0 = body[0] + (body[2] - grid_w) / 2.0;
        let y0 = body[1] + 40.0 * s;
        let slots: Vec<u8> = (4..if self.backpack { 20 } else { 12 }).collect();
        let mut total = 0;
        for (n, &slot) in slots.iter().enumerate() {
            let sr = [x0 + (n % cols) as f32 * (cell + gx), y0 + (n / cols) as f32 * (cell + gy), cell, cell];
            let item = self.inventory.iter().find(|&&(s, _)| s == slot).map_or(-1, |&(_, t)| t);
            let price = (item > 0).then(|| self.prices.get(&(item as u16)).copied()).flatten();
            let picked = self.selling.contains(&slot);
            if picked {
                total += price.unwrap_or(0);
            }
            let edge = if picked { Some(color::GOOD) } else if item > 0 { crate::screens::tier_edge(ui.data, item) } else { None };
            ui.slot_box(sr, edge, inside(sr, mouse) && price.is_some(), s);
            if item > 0 {
                ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s * 1.1);
                if price.is_none() {
                    theme::fill(ui.renderer, sr, 5.0 * s, 0x000000, 0.55);
                }
                if inside(sr, mouse) {
                    self.hover_item = Some(item);
                }
            }
            if picked {
                theme::fill(ui.renderer, [sr[0] + s, sr[1] + s, sr[2] - 2.0 * s, sr[3] - 2.0 * s], 4.0 * s, color::GOOD, 0.18);
            }
            // The price under the slot.
            let fs = font(12.0);
            let ty = sr[1] + sr[3] + 5.0 * s;
            match (item > 0, price) {
                (true, Some(p)) => {
                    let t = crate::hud::group_digits(p);
                    let w = fame_width(ui, &t, fs, s);
                    fame_text(ui, &t, sr[0] + (sr[2] - w) / 2.0, ty, fs, if picked { color::GOOD } else { color::GOLD }, s);
                }
                (true, None) => {
                    let w = ui.measure(tr("Not bought"), fs, true);
                    ui.label(tr("Not bought"), sr[0] + (sr[2] - w) / 2.0, ty, fs, true, color::TEXT_MUTED);
                }
                _ => {}
            }
            if price.is_some() {
                self.hits.push((Hit::SellSlot(slot), sr));
            }
        }
        let by = body[1] + body[3] - 40.0 * s;
        let bw = 220.0 * s;
        let ab = [body[0] + body[2] / 2.0 - bw - 6.0 * s, by, bw, 38.0 * s];
        let sb = [body[0] + body[2] / 2.0 + 6.0 * s, by, bw, 38.0 * s];
        ui.button(ab, tr("Pick everything it buys"), Kind::Secondary, inside(ab, mouse), s);
        if self.selling.is_empty() {
            ui.button(sb, tr("Sell"), Kind::Secondary, inside(sb, mouse), s);
        } else {
            let label = tf!("Sell {n}  ·  {price}", n = self.selling.len(), price = crate::hud::group_digits(total));
            fame_button(ui, sb, &label, Kind::Primary, inside(sb, mouse), s);
        }
        self.hits.push((Hit::SellAll, ab));
        self.hits.push((Hit::Sell, sb));
    }
}

/// Where a recipe's result goes in the list: Oryx 5's Ascended gear first, then the other
/// untiered gear (UTs), then tiered gear from the highest tier down, then the rest (potions,
/// keys, materials).
pub(crate) fn order(cat: Category, tier: Option<i32>, ascended: bool) -> (u8, i32) {
    match (cat, tier) {
        (Category::Other | Category::All, _) => (3, 0),
        _ if ascended => (0, 0),
        (_, None) => (1, 0),
        (_, Some(t)) => (2, -t),
    }
}

/// The HUD's fame icon (`draw_credits`: lofiObj3's 224).
fn fame_icon(ui: &mut Ui, cx: f32, cy: f32, size: f32, s: f32) {
    ui.tile_icon("lofiObj3", 224, (size / s * 2.4).round() as i32, cx, cy, s);
}

/// How wide `fame_text` draws.
pub(crate) fn fame_width(ui: &mut Ui, text: &str, size: f32, s: f32) -> f32 {
    ui.measure(text, size, true) + 4.0 * s + size
}

/// An amount of fame: the number, then the fame icon. Returns how wide it is.
pub(crate) fn fame_text(ui: &mut Ui, text: &str, x: f32, y: f32, size: f32, rgb: u32, s: f32) -> f32 {
    let tw = ui.measure(text, size, true);
    ui.label(text, x, y, size, true, rgb);
    fame_icon(ui, x + tw + 4.0 * s + size / 2.0, y + ui.digit_middle(size, true), size, s);
    tw + 4.0 * s + size
}

/// A button whose label ends in an amount of fame, with the icon after it.
fn fame_button(ui: &mut Ui, r: [f32; 4], label: &str, kind: Kind, hover: bool, s: f32) {
    ui.button(r, "", kind, hover, s);
    let size = (15.0 * s).round().max(10.0);
    let text = if kind == Kind::Primary { color::ACCENT_TEXT } else { color::TEXT };
    let w = fame_width(ui, label, size, s);
    fame_text(ui, label, r[0] + (r[2] - w) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, text, s);
}

/// Gold sparks thrown out of the forge's mouth as it flares.
fn sparks(ui: &mut Ui, (cx, cy): (f32, f32), flare: f32, now: i32, s: f32) {
    for k in 0..18u32 {
        // Each spark's own angle, speed and start, fixed by its number.
        let h = k.wrapping_mul(2654435761);
        let a = (h % 360) as f32 * std::f32::consts::PI / 180.0;
        let speed = 50.0 + (h >> 9) as f32 % 70.0;
        let life = 500 + (h >> 17) as i32 % 300;
        let t = (now + (h >> 5) as i32 % life).rem_euclid(life) as f32 / life as f32;
        let d = speed * t * s * flare;
        let (x, y) = (cx + a.cos() * d, cy + a.sin() * d * 0.8 - 20.0 * t * t * s);
        let size = (3.0 * (1.0 - t) * s).max(1.0);
        let col = if k % 3 == 0 { 0xFFF6C4 } else { color::GOLD };
        if k % 4 == 0 {
            theme::star(ui.renderer, x, y, size * 1.6, col);
        } else {
            ui.rect(x - size / 2.0, y - size / 2.0, size, size, col, 1.0 - t);
        }
    }
}

/// Which category each slot type belongs to: the classes' `SlotTypes` list the weapon, ability,
/// armor and ring slots first.
pub(crate) fn slot_categories(data: &GameData) -> HashMap<i32, Category> {
    let mut kinds = HashMap::new();
    for d in data.objects.values().filter(|d| d.player) {
        let Some(list) = d.xml.text_of("SlotTypes") else { continue };
        for (i, t) in list.split(',').take(4).enumerate() {
            if let Ok(t) = t.trim().parse::<i32>() {
                let cat = [Category::Weapons, Category::Abilities, Category::Armor, Category::Rings][i];
                kinds.entry(t).or_insert(cat);
            }
        }
    }
    kinds.remove(&0);
    kinds
}

#[cfg(test)]
mod tests {
    use super::*;

    fn recipe(result: u16, items: &[u16]) -> ForgeRecipe {
        ForgeRecipe { result, fame: 100, advanced: false, items: items.to_vec().into() }
    }

    #[test]
    fn ascended_then_untiered_gear_first_then_tiers_down() {
        let mut keys = [
            order(Category::Other, None, false),
            order(Category::Weapons, Some(3), false),
            order(Category::Armor, None, false),
            order(Category::Rings, Some(8), false),
            order(Category::Weapons, None, true),
        ];
        keys.sort();
        assert_eq!(keys, [(0, 0), (1, 0), (2, -8), (2, -3), (3, 0)]);
    }

    #[test]
    fn sockets_take_distinct_inventory_slots() {
        let mut f = Forge { recipes: vec![recipe(9, &[5, 5, 6])], ..Default::default() };
        f.inventory = vec![(4, 5), (6, 6), (9, 5)];
        f.pick(0);
        assert!(f.can_make(&f.recipes[0].clone()));
        assert!(f.insert(0) && f.insert(1) && f.insert(2));
        assert_eq!(f.sockets, vec![Some(4), Some(9), Some(6)]);
        // A third item of a kind there are only two of isn't found.
        f.recipes = vec![recipe(9, &[5, 5, 5])];
        f.pick(0);
        assert!(f.insert(0) && f.insert(1) && !f.insert(2));
        assert!(!f.can_make(&f.recipes[0].clone()));
    }

    #[test]
    fn shards_come_from_the_forge_storage() {
        let mut f = Forge { recipes: vec![recipe(9, &[5, 7]), recipe(9, &[6, 7])], ..Default::default() };
        f.inventory = vec![(4, 6)];
        assert!(!f.can_make(&f.recipes[1].clone()));
        f.shards = vec![(7, 1)];
        assert!(f.can_make(&f.recipes[1].clone()));
        // picking the first recipe for item 9 picks the one that can be made
        f.pick(0);
        assert_eq!(f.picked, Some(1));
        assert!(f.insert(0) && f.insert(1));
        assert_eq!(f.sockets, vec![Some(4), Some(STORAGE)]);
        // one in storage fills one socket only
        f.recipes = vec![recipe(9, &[7, 7])];
        f.pick(0);
        assert!(f.insert(0) && !f.insert(1));
        // the list shows a result once
        f.recipes = vec![recipe(9, &[5, 7]), recipe(9, &[6, 7]), recipe(8, &[6])];
        f.filter(&GameData::default());
        assert_eq!(f.shown.len(), 2);
        assert!(f.shown.contains(&1));
    }

    #[test]
    fn the_vault_fills_what_the_inventory_lacks() {
        let mut f = Forge { recipes: vec![recipe(9, &[5, 5, 7])], ..Default::default() };
        f.inventory = vec![(4, 5)];
        assert!(!f.can_make(&f.recipes[0].clone()));
        f.vault = [(5, 1), (7, 2)].into_iter().collect();
        assert!(f.can_make(&f.recipes[0].clone()));
        // the inventory first, then the vault; a shard in storage before either
        f.shards = vec![(7, 1)];
        f.pick(0);
        assert!(f.insert(0) && f.insert(1) && f.insert(2));
        assert_eq!(f.sockets, vec![Some(4), Some(VAULT), Some(STORAGE)]);
        // one in the vault fills one socket only
        f.inventory.clear();
        f.pick(0);
        assert!(f.insert(0) && !f.insert(1));
    }

    #[test]
    fn a_hard_mode_character_forges_with_what_it_carries() {
        let mut f = Forge { recipes: vec![recipe(9, &[5, 7])], hard: true, ..Default::default() };
        f.inventory = vec![(4, 5)];
        f.shards = vec![(7, 1)];
        f.vault = [(5, 1), (7, 2)].into_iter().collect();
        f.potions = [(20, 200)].into_iter().collect();
        assert!(!f.can_make(&f.recipes[0].clone()));
        f.pick(0);
        assert!(f.insert(0) && !f.insert(1));
        f.inventory.push((5, 7));
        assert!(f.can_make(&f.recipes[0].clone()) && f.insert(1));
        assert_eq!(f.sockets, vec![Some(4), Some(5)]);
        // an Infernal potion's stat potions are in the potion storage alone
        f.storage_costs = [(9, (20, 100))].into_iter().collect();
        assert!(!f.can_make(&f.recipes[0].clone()));
        f.hard = false;
        assert!(f.can_make(&f.recipes[0].clone()));
    }

    #[test]
    fn a_forging_waits_for_the_fire_and_the_answer() {
        let mut f = Forge { recipes: vec![recipe(9, &[5, 6])], ..Default::default() };
        f.pick(0);
        f.sockets = vec![Some(4), Some(5)];
        f.forging = Some(Forging::Going { since: 0, answer: None });
        f.event(Event::Result { sold: false, success: true, item: 9, fame: 100, message: String::new() }, &GameData::default());
        f.now = 100;
        f.advance();
        assert!(matches!(f.forging, Some(Forging::Going { .. })));
        f.now = INTO_FIRE + FLARE;
        f.advance();
        assert_eq!(f.forging, Some(Forging::Done { since: INTO_FIRE + FLARE, item: 9 }));
        assert_eq!(f.sockets, vec![None, None]);
        // A refusal puts the sockets back and says why.
        f.pick(0);
        f.forging = Some(Forging::Going { since: 0, answer: None });
        f.event(Event::Result { sold: false, success: false, item: 9, fame: 0, message: "No".into() }, &GameData::default());
        f.advance();
        assert_eq!((f.forging.clone(), f.message.clone()), (None, Some(("No".into(), true))));
    }
}
