//! The Key & Pet Storage's window (the world server's `KeyPetStorage.cs`), at the cabinet beside the
//! Potion Storage in the vault and the larger guild halls: the account's dungeon keys and pet
//! stones, kept apart from its vault. It holds 1 of each key and 1 of each pet; an upgrade of
//! either half, for fame or gold, holds 1 more of everything in that half.
//!
//! Two tabs, Keys and Pets, each with what's kept above and what's with us below; a click sends an
//! item across, and "Store all" everything of the tab's that fits. A pet that has grown keeps its
//! food in here, so it shows apart from others of its kind. An upgrade asks first: its second click
//! pays.
//!
//! The window asks as it opens and after each act (`KeyPetsAct`); the server answers with the whole
//! storage as it is (`KeyPets`). One act at a time: clicks before its answer do nothing.

use crate::hud::{group_digits, Layout, SlotKind, Ui};
use crate::i18n::{tf, tr};
use crate::petlevels;
use crate::theme::{self, color, Kind};
use bsk_world::GameObj;
use winit::keyboard::KeyCode;

/// `KeyPetsAct`'s acts.
const ASK: u8 = 0;
const STORE: u8 = 1;
const TAKE: u8 = 2;
const STORE_ALL: u8 = 3;
const UPGRADE_FAME: u8 = 4;
const UPGRADE_GOLD: u8 = 5;

/// How long to wait for an answer before taking it that none will come (an older server's; ms).
const NO_ANSWER: i32 = 5000;

/// What a click sends (`KeyPetsAct`): the act, the item it's about, the inventory slot, the copy
/// or the half (`Half`), and the price seen.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Act {
    pub action: u8,
    pub item: u16,
    pub at: u16,
    pub price: i32,
}

impl Act {
    fn new(action: u8, at: u16) -> Self {
        Act { action, item: 0, at, price: 0 }
    }
}

/// The two halves of the storage (the server's `KeyPetKind`).
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Half {
    #[default]
    Keys,
    Pets,
}

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Close,
    Tab(Half),
    Search,
    /// A copy kept (the item, the copy's place among its kind).
    Take(u16, u16),
    /// An inventory slot and the item in it.
    Store(u8, u16),
    StoreAll,
    /// An upgrade (its act), at the price shown.
    Upgrade(u8, i32),
    Up,
    Down,
}

/// Copies of an item that are just alike, drawn as one.
#[derive(Clone, Debug, PartialEq)]
struct Pile {
    item: u16,
    data: String,
    /// The last one's place among the item's copies: the one a click takes.
    copy: u16,
    count: usize,
}

#[derive(Default)]
pub struct KeyPets {
    pub open: bool,
    state: Option<bsk_proto::KeyPets>,
    half: Half,
    query: String,
    /// What the last act came to: the server's words, and whether it worked.
    message: Option<(String, bool)>,
    /// When we last asked or acted, while no answer has come (`i32::MIN`: timed from the next draw).
    waiting: Option<i32>,
    unsupported: bool,
    /// The upgrade clicked once (its act and price), waiting for the click that pays.
    armed: Option<(u8, i32)>,
    /// The first row of the storage drawn, how many fit, and how many there are.
    row: usize,
    rows: usize,
    total: usize,
    rect: Option<[f32; 4]>,
    hits: Vec<(Hit, [f32; 4])>,
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// Which half an item goes in, or none (the server's `KeyPetStore.KindOf`). What unlocks the way to
/// a dungeon (`ChangeObject`: the Vial of Pure Darkness, Oryx's incantations and runes) is a key.
pub fn half_of(data: &bsk_data::GameData, item: i32) -> Option<Half> {
    let xml = &data.objects.get(&u16::try_from(item).ok()?)?.xml;
    if !xml.has("Consumable") || xml.has("SuccessorId") || xml.int("Quantity", 0) > 0 {
        return None;
    }
    xml.children_named("Activate").find_map(|a| match a.text.trim() {
        "PermaPet" => Some(Half::Pets),
        "CreatePortal" | "MysteryPortal" | "ChangeObject" => Some(Half::Keys),
        _ => None,
    })
}

/// The copies kept, those just alike together, in the order they came.
fn piles(items: &[bsk_proto::KeptItem]) -> Vec<Pile> {
    let mut piles: Vec<Pile> = Vec::new();
    let mut before = (0u16, 0u16);
    for i in items {
        let copy = if before.0 == i.item { before.1 } else { 0 };
        before = (i.item, copy + 1);
        match piles.iter_mut().find(|p| p.item == i.item && p.data == i.data) {
            Some(p) => {
                p.count += 1;
                p.copy = copy;
            }
            None => piles.push(Pile { item: i.item, data: i.data.clone(), copy, count: 1 }),
        }
    }
    piles
}

fn name(data: &bsk_data::GameData, item: u16) -> String {
    data.objects.get(&item).map_or(String::new(), |d| d.display_id.clone())
}

impl KeyPets {
    /// Opens the window: ask the server for the storage.
    pub fn show(&mut self) -> Act {
        self.open = true;
        self.message = None;
        self.armed = None;
        self.query.clear();
        self.row = 0;
        self.unsupported = false;
        self.send(Act::new(ASK, 0))
    }

    pub fn reset(&mut self) {
        *self = KeyPets { half: self.half, ..KeyPets::default() };
    }

    pub fn answer(&mut self, k: bsk_proto::KeyPets) {
        self.waiting = None;
        self.armed = None;
        if !k.message.is_empty() {
            self.message = Some((k.message.clone(), k.ok));
        }
        // a storage that couldn't be read says so and holds nothing: keep showing what was there
        if k.keys.holds > 0 {
            self.state = Some(k);
        }
    }

    fn send(&mut self, act: Act) -> Act {
        self.waiting = Some(i32::MIN);
        act
    }

    /// A press of the left button: what to send, if anything.
    pub fn click(&mut self, pos: (f64, f64)) -> Option<Act> {
        let hit = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h);
        let armed = self.armed.take();
        match hit {
            Some(Hit::Close) => self.open = false,
            Some(Hit::Tab(h)) => {
                self.half = h;
                self.row = 0;
                self.message = None;
            }
            Some(Hit::Up) => self.scroll(-1),
            Some(Hit::Down) => self.scroll(1),
            Some(Hit::Search) => {}
            // one act at a time
            Some(_) if self.waiting.is_some() => {}
            Some(Hit::Take(item, copy)) => return Some(self.send(Act { action: TAKE, item, at: copy, price: 0 })),
            Some(Hit::Store(slot, item)) => return Some(self.send(Act { action: STORE, item, at: slot as u16, price: 0 })),
            Some(Hit::StoreAll) => return Some(self.send(Act::new(STORE_ALL, self.half as u16))),
            Some(Hit::Upgrade(action, price)) => {
                if armed == Some((action, price)) {
                    return Some(self.send(Act { action, item: 0, at: self.half as u16, price }));
                }
                self.armed = Some((action, price));
            }
            None => {
                if self.rect.is_some_and(|r| !inside(r, pos)) {
                    self.open = false;
                }
            }
        }
        None
    }

    /// A key while the window is open: typing into the search, Escape to close.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>) {
        match code {
            KeyCode::Escape => self.open = false,
            KeyCode::PageUp | KeyCode::ArrowUp => self.scroll(-1),
            KeyCode::PageDown | KeyCode::ArrowDown => self.scroll(1),
            KeyCode::Backspace => {
                self.query.pop();
                self.row = 0;
            }
            _ => {
                for c in text.unwrap_or("").chars() {
                    if !c.is_control() && self.query.chars().count() < 32 {
                        self.query.push(c);
                        self.row = 0;
                    }
                }
            }
        }
    }

    pub fn scroll(&mut self, rows: i32) {
        let max = self.total.saturating_sub(self.rows.max(1));
        self.row = (self.row as i32 + rows).clamp(0, max as i32) as usize;
    }

    fn tick(&mut self, now: i32) {
        match self.waiting {
            Some(i32::MIN) => self.waiting = Some(now),
            Some(t) if now - t > NO_ANSWER => {
                self.waiting = None;
                self.unsupported = self.state.is_none();
            }
            _ => {}
        }
    }

    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        self.hits.clear();
        if !self.open {
            self.rect = None;
            return;
        }
        self.tick(now);
        let (s, r) = lay.window(720.0, 600.0, 0.96);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);

        // the title, the tabs, the close button
        let mid = r[1] + 32.0 * s;
        let ts = font(22.0);
        let title = tr("Key & Pet Storage");
        ui.label(title, r[0] + 22.0 * s, (mid - ui.digit_middle(ts, true)).round(), ts, true, color::GOLD);
        let mut x = r[0] + 22.0 * s + ui.measure(title, ts, true) + 22.0 * s;
        let cs = font(13.0);
        for (half, label) in [(Half::Keys, tr("Keys")), (Half::Pets, tr("Pets"))] {
            let w = ui.measure(label, cs, true) + 32.0 * s;
            let tab = [x, (mid - 14.0 * s).round(), w, 28.0 * s];
            let on = half == self.half;
            theme::fill(ui.renderer, tab, tab[3] / 2.0, if on { color::ACCENT } else if inside(tab, mouse) { color::SECONDARY } else { color::CHIP }, 1.0);
            ui.label(label, tab[0] + 16.0 * s, tab[1] + (tab[3] - cs * 1.22) / 2.0, cs, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
            self.hits.push((Hit::Tab(half), tab));
            x += w + 8.0 * s;
        }
        let cb = [r[0] + r[2] - 42.0 * s, (mid - 14.0 * s).round(), 28.0 * s, 28.0 * s];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xs = font(16.0);
        let xw = ui.measure("×", xs, true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - xs * 1.22) / 2.0, xs, true, color::TEXT_DIM);
        self.hits.push((Hit::Close, cb));

        let (x0, w) = (r[0] + 22.0 * s, r[2] - 44.0 * s);
        let y = r[1] + 62.0 * s;
        let Some(state) = self.state.clone() else {
            let line = if self.unsupported { tr("This server has no Key & Pet Storage yet.") } else { tr("Opening your storage...") };
            ui.label(line, x0, y + 8.0 * s, font(13.0), false, color::TEXT_MUTED);
            return;
        };
        let part = if self.half == Half::Keys { state.keys } else { state.pets };
        let holds = part.holds.max(1) as usize;

        // the search, and how many of each it holds
        let fr = [x0, y, 280.0 * s, 32.0 * s];
        ui.field_box(fr, true, s);
        crate::textedit::boxes::shown(fr, &self.query, false, false);
        let fs = font(14.0);
        let ty = fr[1] + (fr[3] - fs * 1.22) / 2.0;
        let query = self.query.clone();
        if query.is_empty() {
            ui.label(tr("Search your storage..."), fr[0] + 10.0 * s, ty, fs, false, color::TEXT_MUTED);
        } else {
            ui.label(&query, fr[0] + 10.0 * s, ty, fs, false, color::TEXT);
        }
        if (now / 500) % 2 == 0 {
            let cx = fr[0] + 10.0 * s + ui.measure(&query, fs, false) + s;
            ui.rect(cx, fr[1] + 7.0 * s, (1.5 * s).max(1.0), fr[3] - 14.0 * s, color::ACCENT, 1.0);
        }
        self.hits.push((Hit::Search, fr));
        let line = if self.half == Half::Keys { tf!("Holds {n} of each key", n = holds) } else { tf!("Holds {n} of each pet", n = holds) };
        let lw = ui.measure(&line, font(14.0), true).min(w - fr[2] - 16.0 * s);
        ui.label_fit(&line, x0 + w - lw, ty, w - fr[2] - 16.0 * s, font(14.0), true, color::ACCENT);

        // what's kept: this half's, those the search finds, by name
        let kept = piles(&state.items);
        let copies = |item: u16| state.items.iter().filter(|i| i.item == item).count();
        let wanted = query.trim().to_lowercase();
        let any = kept.iter().any(|p| half_of(ui.data, p.item as i32) == Some(self.half));
        let mut shown: Vec<(String, Pile)> = kept
            .into_iter()
            .filter(|p| half_of(ui.data, p.item as i32) == Some(self.half))
            .map(|p| (name(ui.data, p.item).to_lowercase(), p))
            .filter(|(n, _)| n.contains(&wanted))
            .collect();
        shown.sort_by(|a, b| (&a.0, a.1.item, a.1.copy).cmp(&(&b.0, b.1.item, b.1.copy)));
        let (cell, gap) = (46.0 * s, 6.0 * s);
        let cols = ((w + gap) / (cell + gap)).floor().max(1.0) as usize;
        let gy = fr[1] + fr[3] + 14.0 * s;
        self.rows = 5;
        self.total = shown.len().div_ceil(cols);
        self.scroll(0);
        let mut hover: Option<(u16, String)> = None;
        if shown.is_empty() {
            let line = match (any, self.half) {
                (true, _) => tr("Nothing in your storage matches."),
                (false, Half::Keys) => tr("No keys in here yet. Click one you have with you to put it in."),
                (false, Half::Pets) => tr("No pets in here yet. Click one you have with you to put it in."),
            };
            ui.label_fit(line, x0, gy + 14.0 * s, w, font(13.0), false, color::TEXT_MUTED);
        }
        for (n, (_, p)) in shown.iter().skip(self.row * cols).take(self.rows * cols).enumerate() {
            let sr = [x0 + (n % cols) as f32 * (cell + gap), gy + (n / cols) as f32 * (cell + gap), cell, cell];
            let over = inside(sr, mouse);
            self.slot(ui, sr, p.item, &p.data, over, s);
            // how many of its kind there are, of how many it holds
            let have = copies(p.item);
            let tag = if p.count == have { format!("{have}/{holds}") } else { format!("{}", p.count) };
            let tw = ui.measure(&tag, font(10.5), true);
            ui.label(&tag, sr[0] + sr[2] - 4.0 * s - tw, sr[1] + sr[3] - 15.0 * s, font(10.5), true, if have >= holds { color::GOOD } else { color::TEXT });
            if over {
                hover = Some((p.item, p.data.clone()));
            }
            self.hits.push((Hit::Take(p.item, p.copy), sr));
        }
        let mut y = gy + self.rows as f32 * (cell + gap) + 4.0 * s;
        if self.total > self.rows {
            let (up, down) = ([x0, y, 56.0 * s, 24.0 * s], [x0 + 62.0 * s, y, 56.0 * s, 24.0 * s]);
            ui.button(up, tr("Up"), Kind::Secondary, inside(up, mouse), s * 0.75);
            ui.button(down, tr("Down"), Kind::Secondary, inside(down, mouse), s * 0.75);
            self.hits.push((Hit::Up, up));
            self.hits.push((Hit::Down, down));
            let page = tf!("Rows {from}-{to} of {all}", from = self.row + 1, to = (self.row + self.rows).min(self.total), all = self.total);
            ui.label(&page, x0 + 130.0 * s, y + 4.0 * s, font(12.0), false, color::TEXT_MUTED);
        }
        y += 30.0 * s;

        // what's with us that goes in here
        let mut mine: Vec<(u8, u16, String)> = Vec::new();
        if let Some(me) = me {
            let backpack = me.stat_int(crate::hud::stat::HAS_BACKPACK).unwrap_or(0) != 0;
            for slot in 4..if backpack { 20 } else { 12 } {
                let item = me.stat_int(crate::hud::slot_stat(slot)).unwrap_or(-1);
                if half_of(ui.data, item) == Some(self.half) {
                    mine.push((slot, item as u16, me.stat_str(crate::hud::slot_data_stat(slot)).unwrap_or("").to_owned()));
                }
            }
        }
        let busy = self.waiting.is_some();
        let label = if self.half == Half::Keys { tr("Keys you have with you:") } else { tr("Pets you have with you:") };
        let all = [x0 + w - 130.0 * s, y - 4.0 * s, 130.0 * s, 28.0 * s];
        ui.label_fit(label, x0, y, w - 146.0 * s, font(13.0), true, color::TEXT_DIM);
        let can = !busy && mine.iter().any(|&(_, item, _)| copies(item) < holds);
        ui.button(all, tr("Store all"), if can { Kind::Primary } else { Kind::Secondary }, can && inside(all, mouse), s * 0.75);
        if can {
            self.hits.push((Hit::StoreAll, all));
        }
        y += 30.0 * s;
        if mine.is_empty() {
            let line = if self.half == Half::Keys { tr("No keys with you.") } else { tr("No pets with you: the one you have out goes back into its stone at the Pen Keeper.") };
            ui.label_fit(line, x0, y + 14.0 * s, w, font(13.0), false, color::TEXT_MUTED);
        }
        // the 16 slots of a full backpack, a little closer together than the storage's
        let small = ((w + gap) / 16.0 - gap).min(cell);
        for (k, (slot, item, data)) in mine.iter().enumerate() {
            let sr = [x0 + k as f32 * (small + gap), y, small, small];
            let over = inside(sr, mouse);
            self.slot(ui, sr, *item, data, over, s);
            if copies(*item) >= holds {
                // there's no room for it
                theme::fill(ui.renderer, sr, 6.0 * s, 0x000000, 0.55);
            }
            if over {
                hover = Some((*item, data.clone()));
            }
            self.hits.push((Hit::Store(*slot, *item), sr));
        }

        // one more of each, for fame or gold: the first click asks, the second pays
        let bar = [x0, r[1] + r[3] - 88.0 * s, w, 46.0 * s];
        theme::frame(ui.renderer, bar, 8.0 * s, s.max(1.0), (if self.armed.is_some() { color::DANGER } else { color::BORDER }, 1.0), ((color::INSET_TOP, 1.0), (color::INSET_BOTTOM, 1.0)));
        let (fame, gold) = (me.and_then(|m| m.stat_int(39)).unwrap_or(0), me.and_then(|m| m.stat_int(35)).unwrap_or(0));
        let bw = 128.0 * s;
        let mut bx = bar[0] + bar[2] - 8.0 * s;
        for (action, price, have, text) in [
            (UPGRADE_GOLD, part.gold, gold, tf!("{gold} gold", gold = group_digits(part.gold))),
            (UPGRADE_FAME, part.fame, fame, tf!("{fame} fame", fame = group_digits(part.fame))),
        ] {
            bx -= bw;
            let br = [bx, bar[1] + 7.0 * s, bw, 32.0 * s];
            let on = !busy && have >= price;
            let armed = self.armed == Some((action, price));
            if armed && on {
                ui.button(br, tr("Confirm"), Kind::Danger, inside(br, mouse), s * 0.8);
            } else {
                ui.button(br, &text, if on { Kind::Primary } else { Kind::Secondary }, on && inside(br, mouse), s * 0.8);
            }
            if on {
                self.hits.push((Hit::Upgrade(action, price), br));
            }
            bx -= 8.0 * s;
        }
        let next = holds + 1;
        let (line, tint) = match (self.armed, self.half) {
            (Some((UPGRADE_GOLD, p)), _) => (tf!("Pay {gold} gold? Click Confirm.", gold = group_digits(p)), color::DANGER),
            (Some((_, p)), _) => (tf!("Pay {fame} fame? Click Confirm.", fame = group_digits(p)), color::DANGER),
            (None, Half::Keys) => (tf!("Hold {n} of each key:", n = next), color::TEXT),
            (None, Half::Pets) => (tf!("Hold {n} of each pet:", n = next), color::TEXT),
        };
        let size = font(14.0);
        ui.label_fit(&line, bar[0] + 14.0 * s, bar[1] + (bar[3] - size * 1.22) / 2.0, bx - bar[0] - 20.0 * s, size, true, tint);

        let my = r[1] + r[3] - 32.0 * s;
        match &self.message {
            Some((m, ok)) => ui.label_fit(m, x0, my, w, font(13.0), true, if *ok { color::GOOD } else { color::DANGER }),
            None => ui.label_fit(tr("Click an item to move it. What's in here is used from your inventory."), x0, my, w, font(12.5), false, color::TEXT_MUTED),
        };
        if let Some((item, data)) = hover {
            let grown = (petlevels::stone_xp(ui.data, item as i32, &data), petlevels::stone_grown(&data), petlevels::stone_tune(&data));
            let lines = crate::hud::item_tooltip_pet(ui.data, item as i32, me, SlotKind::Shop, grown);
            crate::hud::draw_tooltip(ui, lay, &lines, Some(item as i32), crate::screens::tier_edge(ui.data, item as i32), mouse);
        }
    }

    /// An item in its slot, a grown pet's level in the corner.
    fn slot(&self, ui: &mut Ui, sr: [f32; 4], item: u16, data: &str, over: bool, s: f32) {
        let item = item as i32;
        ui.slot_box(sr, crate::screens::tier_edge(ui.data, item), over, s);
        ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s * sr[2] / (46.0 * s));
        if petlevels::stone(ui.data, item).is_some() {
            let max = petlevels::stone_max_level(ui.data, item, petlevels::stone_grown(data));
            let level = petlevels::level_for(petlevels::stone_xp(ui.data, item, data), max);
            if level > 1 {
                let size = (10.5 * s).round().max(9.0);
                let tag = level.to_string();
                let tw = ui.measure(&tag, size, true);
                ui.label(&tag, sr[0] + sr[2] - 4.0 * s - tw, sr[1] + 2.0 * s, size, true, color::GOLD);
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use bsk_proto::{KeptItem, StorageHalf};

    fn kept(item: u16, data: &str) -> KeptItem {
        KeptItem { item, data: data.to_owned() }
    }

    fn window(hits: &[Hit]) -> KeyPets {
        let mut k = KeyPets { open: true, ..Default::default() };
        k.hits = hits.iter().enumerate().map(|(n, &h)| (h, [n as f32 * 10.0, 0.0, 10.0, 10.0])).collect();
        k
    }

    fn answer(ok: bool, message: &str) -> bsk_proto::KeyPets {
        let half = StorageHalf { holds: 1, fame: 500, gold: 100 };
        bsk_proto::KeyPets { ok, message: message.to_owned(), keys: half, pets: half, items: Default::default() }
    }

    #[test]
    fn copies_alike_share_a_slot_and_grown_pets_keep_their_own() {
        let fed = "{\"PetXp\":300}";
        let p = piles(&[kept(7, ""), kept(7, ""), kept(9, ""), kept(9, fed), kept(9, "")]);
        let seen: Vec<_> = p.iter().map(|p| (p.item, p.data.as_str(), p.copy, p.count)).collect();
        // a click on each takes that very copy: the fed pet is copy 1 of its kind
        assert_eq!(seen, [(7, "", 1, 2), (9, "", 2, 2), (9, fed, 1, 1)]);
    }

    #[test]
    fn an_upgrade_asks_before_it_pays() {
        let mut k = window(&[Hit::Upgrade(UPGRADE_FAME, 500), Hit::Upgrade(UPGRADE_GOLD, 100), Hit::Tab(Half::Pets)]);
        assert_eq!(k.click((5.0, 5.0)), None);
        // the other button is another question
        assert_eq!(k.click((15.0, 5.0)), None);
        assert_eq!(k.click((5.0, 5.0)), None);
        assert_eq!(k.click((5.0, 5.0)), Some(Act { action: UPGRADE_FAME, item: 0, at: 0, price: 500 }));
        k.answer(answer(true, "ok"));
        // and a change of tab takes it back
        k.click((5.0, 5.0));
        k.click((25.0, 5.0));
        assert_eq!(k.click((5.0, 5.0)), None);
        assert_eq!(k.click((5.0, 5.0)), Some(Act { action: UPGRADE_FAME, item: 0, at: 1, price: 500 }));
    }

    #[test]
    fn one_act_at_a_time() {
        let mut k = window(&[Hit::Take(9, 1), Hit::Store(4, 7)]);
        assert_eq!(k.click((5.0, 5.0)), Some(Act { action: TAKE, item: 9, at: 1, price: 0 }));
        assert_eq!(k.click((15.0, 5.0)), None);
        k.answer(answer(true, ""));
        assert_eq!(k.click((15.0, 5.0)), Some(Act { action: STORE, item: 7, at: 4, price: 0 }));
    }
}
