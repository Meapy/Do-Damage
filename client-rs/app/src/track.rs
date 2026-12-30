//! Tracking in the realm: a dungeon, a monster or a land the player wants to find (the world
//! server's `RealmManager.Track.cs` says where it is).
//!
//! The **Track window** (the target button on the minimap, or its key) lists all there is to track:
//! one search over dungeons, monsters and lands on the left, and on the right what's picked there: a
//! dungeon's monsters with their chances, the best first, a monster's lands and dungeons, a land's
//! event, monsters and dungeons, each leading to its own page. Track starts it.
//!
//! What's tracked then has a **box** at the top left (who to go to, the chance, the land, how far, a
//! waystone when one is nearer), an arrow at the view's edge, a mark over a monster in sight and one
//! on the minimap, all green, apart from the quest's. It goes with us from world to world (the server
//! forgets it, so `Game` asks again in each) until we're in the dungeon or stop it.
//!
//! The lands' names show on the minimap, and as we walk into one.

use crate::content::object_name;
use crate::hud::{self, inside, Layout, MiniView, Ui};
use crate::i18n::{mark, tf, tn, tr};
use crate::theme::{self, color, Kind};
use bsk_data::GameData;
use bsk_proto::{TrackLand, TrackList, TrackSource, TrackState};
use bsk_world::World;
use winit::keyboard::KeyCode;

/// Tracking's colour, and the dark one round it.
pub const COLOR: u32 = 0x9BF05A;
const RIM: u32 = 0x1F3A0C;

/// What can be tracked (the server's `TrackKind`), with its id: a dungeon's portal, a monster's
/// type, a land's place in the list.
const DUNGEON: u8 = 1;
const MONSTER: u8 = 2;
const LAND: u8 = 3;
pub type What = (u8, u16);

/// `TrackState`'s status.
const OFF: u8 = 0;
const HERE: u8 = 1;
const SOMEWHERE: u8 = 2;
const COMING: u8 = 3;
const NONE: u8 = 4;
const AWAY: u8 = 5;
const THE_LAND: u8 = 6;
const OPEN: u8 = 7;

/// How often the open window asks again, and how long before an answer won't come (ms).
const ASK_EVERY: i32 = 3000;
const NO_ANSWER: i32 = 5000;

/// How long a land's name shows as we walk in, and how long before the same one shows again (ms).
const LAND_MS: i32 = 4500;
const LAND_AGAIN: i32 = 90_000;

/// The first lands of the list, which every realm has: too wide to be a point on the map.
const WIDE_LANDS: usize = 3;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Act {
    /// Ask for the list.
    Ask,
    Track(What),
    Stop,
    /// Teleport to this waystone.
    Teleport(i32),
}

/// What the server has said about tracking, kept by `Game`.
#[derive(Default)]
pub struct Tracker {
    /// What we want tracked: asked for again in each world.
    pub want: Option<What>,
    pub list: Option<TrackList>,
    pub state: Option<TrackState>,
    /// The land we're in, by its place in the list.
    pub land: Option<u8>,
    /// The land whose name shows now, since when; and when each last did.
    entered: Option<(u8, i32)>,
    shown: std::collections::HashMap<u8, i32>,
}

impl Tracker {
    /// In a new world: nothing in it is known yet.
    pub fn new_world(&mut self) {
        self.state = None;
        self.land = None;
        self.entered = None;
    }

    pub fn state(&mut self, s: TrackState) {
        self.want = (s.status != OFF).then_some((s.kind, s.id));
        self.state = (s.status != OFF).then_some(s);
    }

    pub fn walked_into(&mut self, land: u8, now: i32) {
        self.land = Some(land);
        if self.shown.get(&land).is_none_or(|at| now - at > LAND_AGAIN) {
            self.entered = Some((land, now));
        }
        self.shown.insert(land, now);
    }

    fn land(&self, i: u8) -> Option<&TrackLand> {
        self.list.as_ref()?.lands.get(i as usize)
    }

    /// The land we're in, for the minimap's foot.
    pub fn land_here(&self) -> Option<String> {
        self.land(self.land?).map(land_name)
    }
}

/// "The Tidepools": a land's name by itself, in the language in use.
fn land_name(l: &TrackLand) -> String {
    let mut c = l.name.chars();
    object_name(&c.next().map_or(String::new(), |f| f.to_uppercase().collect::<String>() + c.as_str()))
}

fn monster_name(data: &GameData, object_type: u16) -> String {
    data.objects.get(&object_type).map_or(String::new(), |d| d.display_id.clone())
}

fn name_of(what: What, list: Option<&TrackList>, data: &GameData) -> String {
    match what.0 {
        DUNGEON => match list.and_then(|l| l.dungeons.iter().find(|d| d.portal == what.1)) {
            Some(d) => object_name(&d.name),
            None => monster_name(data, what.1),
        },
        LAND => list.and_then(|l| l.lands.get(what.1 as usize)).map_or(String::new(), land_name),
        _ => monster_name(data, what.1),
    }
}

/// Whether a search (in small letters) finds it, by its name here or in English.
fn called(what: What, list: &TrackList, data: &GameData, query: &str) -> bool {
    let english = match what.0 {
        DUNGEON => list.dungeons.iter().find(|d| d.portal == what.1).map(|d| d.name.as_str()),
        LAND => list.lands.get(what.1 as usize).map(|l| l.name.as_str()),
        _ => return data.objects.get(&what.1).is_some_and(|d| d.called(query)),
    };
    english.is_some_and(|n| n.to_lowercase().contains(query)) || name_of(what, Some(list), data).to_lowercase().contains(query)
}

fn icon_of(what: What, list: &TrackList) -> u16 {
    match what.0 {
        // (a wide land has no event: one of those who live there)
        LAND => list.lands.get(what.1 as usize).map(|l| l.event_type).filter(|&t| t != 0).unwrap_or_else(|| {
            list.sources.iter().find(|s| s.lands.0 == [what.1 as u8]).map_or(0, |s| s.object_type)
        }),
        _ => what.1,
    }
}

/// A chance in tenths of a percent: "30%", "2.5%".
fn percent(chance: u16) -> String {
    if chance % 10 == 0 { format!("{}%", chance / 10) } else { format!("{}.{}%", chance / 10, chance % 10) }
}

fn tiles(n: f64) -> String {
    tn!(n.round() as i64, "{n} tile|{n} tiles")
}

/// How a monster stands in this realm, in a few words, and their colour.
fn stands(s: &TrackSource) -> (String, u32) {
    match s.state {
        HERE => (tiles(s.distance as f64), COLOR),
        SOMEWHERE => (tr("Not found yet").to_owned(), color::GOLD),
        COMING => (tr("Still to come").to_owned(), color::TEXT_DIM),
        NONE => (tr("None here now").to_owned(), color::TEXT_MUTED),
        _ => (String::new(), color::TEXT_MUTED),
    }
}

/// How a land's event stands (`TrackLand::event`).
fn event_stands(l: &TrackLand) -> (&'static str, u32) {
    match l.event {
        1 => (tr("Its event is still to come"), color::TEXT_DIM),
        2 => (tr("Its event is here now"), COLOR),
        3 => (tr("Its event is over"), color::TEXT_MUTED),
        _ => ("", color::TEXT_MUTED),
    }
}

/// The monsters that open a dungeon, the best chance first.
fn openers(list: &TrackList, portal: u16) -> Vec<(&TrackSource, u16)> {
    let mut from: Vec<_> = list.sources.iter().filter_map(|s| s.portals.iter().find(|p| p.portal == portal).map(|p| (s, p.chance))).collect();
    from.sort_by_key(|(_, chance)| std::cmp::Reverse(*chance));
    from
}

/// How a dungeon stands: the nearest monster that opens it, else the best that can be said.
fn dungeon_stands(list: &TrackList, portal: u16) -> (String, u32) {
    openers(list, portal).into_iter().min_by_key(|(s, _)| (s.state, if s.state == HERE { s.distance } else { 0 })).map_or((String::new(), color::TEXT_MUTED), |(s, _)| stands(s))
}

/// The dungeons that open in a land, each with its best chance there.
fn dungeons_in(list: &TrackList, land: u8) -> Vec<(u16, u16)> {
    let mut out: Vec<(u16, u16)> = Vec::new();
    for p in list.sources.iter().filter(|s| s.lands.contains(&land) && s.lands.len() <= WIDE_LANDS).flat_map(|s| s.portals.iter()) {
        match out.iter_mut().find(|o| o.0 == p.portal) {
            Some(o) => o.1 = o.1.max(p.chance),
            None => out.push((p.portal, p.chance)),
        }
    }
    out.sort_by_key(|(_, chance)| std::cmp::Reverse(*chance));
    out
}

/// The lands a monster lives in, in words.
fn lands_of(list: &TrackList, s: &TrackSource) -> String {
    if s.lands.len() > WIDE_LANDS {
        return tr("Any land").to_owned();
    }
    s.lands.iter().filter_map(|&l| list.lands.get(l as usize)).map(land_name).collect::<Vec<_>>().join(", ")
}

// ---- the window

const TABS: [(u8, &str); 3] = [(DUNGEON, mark("Dungeons")), (MONSTER, mark("Monsters")), (LAND, mark("Lands"))];

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Close,
    Tab(u8),
    Search,
    Row(What),
    Track(What),
    Stop,
    Teleport(i32),
    /// The box at the top left: opens the window at what's tracked.
    Show,
}

/// A line of the right side: a heading, or something that can be tracked too.
enum Line {
    Caption(&'static str),
    Row { what: What, sub: String, sub_color: u32, right: String },
}

#[derive(Default)]
pub struct Track {
    pub open: bool,
    tab: Option<u8>,
    query: String,
    pick: Option<What>,
    /// The first row shown on the left and the first line on the right, with how many there are
    /// and how many fit.
    rows: Scroll,
    lines: Scroll,
    asked: Option<i32>,
    /// Opened (or last answered) at: with no list a while after, none will come.
    since: Option<i32>,
    rect: Option<[f32; 4]>,
    left: [f32; 4],
    hits: Vec<(Hit, [f32; 4])>,
    /// The box at the top left, when it's drawn.
    box_hits: Vec<(Hit, [f32; 4])>,
}

#[derive(Default)]
struct Scroll {
    at: usize,
    all: usize,
    fit: usize,
}

impl Scroll {
    fn by(&mut self, rows: i32) {
        self.at = (self.at as i32 + rows).clamp(0, self.all.saturating_sub(self.fit.max(1)) as i32) as usize;
    }

    fn set(&mut self, all: usize, fit: usize) {
        (self.all, self.fit) = (all, fit);
        self.by(0);
    }

    fn bar(&self, ui: &mut Ui, r: [f32; 4], s: f32) {
        if self.all <= self.fit {
            return;
        }
        theme::fill(ui.renderer, r, 1.5 * s, 0x000000, 0.5);
        let h = r[3] * self.fit as f32 / self.all as f32;
        let at = (r[3] - h) * self.at as f32 / (self.all - self.fit) as f32;
        theme::fill(ui.renderer, [r[0], r[1] + at, r[2], h], 1.5 * s, color::ACCENT, 0.9);
    }
}

impl Track {
    pub fn reset(&mut self) {
        *self = Track::default();
    }

    /// Opens the window, at what's tracked if anything is.
    pub fn show(&mut self, want: Option<What>) {
        self.open = true;
        self.query.clear();
        self.asked = None;
        self.since = None;
        if let Some(w) = want {
            self.pick = Some(w);
            self.tab = Some(w.0);
        }
        self.rows.at = 0;
        self.lines.at = 0;
    }

    /// While the window's open: ask again now and then, as things move and fall.
    pub fn due(&mut self, now: i32) -> Option<Act> {
        if !self.open || self.asked.is_some_and(|at| now - at < ASK_EVERY) {
            return None;
        }
        self.asked = Some(now);
        self.since.get_or_insert(now);
        Some(Act::Ask)
    }

    fn turn_to(&mut self, what: What) {
        self.pick = Some(what);
        self.lines.at = 0;
    }

    fn hit(&mut self, hit: Hit) -> Option<Act> {
        match hit {
            Hit::Close => self.open = false,
            Hit::Search => {}
            Hit::Tab(t) => {
                self.tab = Some(t);
                self.query.clear();
                self.pick = None;
                self.rows.at = 0;
                self.lines.at = 0;
            }
            Hit::Row(what) => self.turn_to(what),
            Hit::Track(what) => return Some(Act::Track(what)),
            Hit::Stop => return Some(Act::Stop),
            Hit::Teleport(id) => return Some(Act::Teleport(id)),
            Hit::Show => {}
        }
        None
    }

    /// A press of the left button while the window's open: what to ask, if anything.
    pub fn click(&mut self, pos: (f64, f64)) -> Option<Act> {
        if let Some((hit, _)) = self.hits.iter().find(|(_, r)| inside(*r, pos)).copied() {
            return self.hit(hit);
        }
        if self.rect.is_some_and(|r| !inside(r, pos)) {
            self.open = false;
        }
        None
    }

    /// A click on the box at the top left: whether it took it, and what it asks.
    pub fn click_box(&mut self, pos: (f64, f64), want: Option<What>) -> (bool, Option<Act>) {
        match self.box_hits.iter().find(|(_, r)| inside(*r, pos)).copied() {
            Some((Hit::Show, _)) => {
                self.show(want);
                (true, None)
            }
            Some((hit, _)) => (true, self.hit(hit)),
            None => (false, None),
        }
    }

    /// A key while the window's open: typing into the search, Enter to track what's picked.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>) -> Option<Act> {
        match code {
            KeyCode::Escape => self.open = false,
            KeyCode::PageUp => self.rows.by(-8),
            KeyCode::PageDown => self.rows.by(8),
            KeyCode::ArrowUp => self.rows.by(-1),
            KeyCode::ArrowDown => self.rows.by(1),
            KeyCode::Enter | KeyCode::NumpadEnter => return self.pick.map(Act::Track),
            KeyCode::Backspace => {
                self.query.pop();
                self.found_anew();
            }
            _ => {
                for c in text.unwrap_or("").chars() {
                    if !c.is_control() && self.query.chars().count() < 32 {
                        self.query.push(c);
                        self.found_anew();
                    }
                }
            }
        }
        None
    }

    /// The search changed: from its top, with the first it finds picked.
    fn found_anew(&mut self) {
        self.rows.at = 0;
        self.lines.at = 0;
        self.pick = None;
    }

    /// The wheel (or a finger): the side under the mouse.
    pub fn scroll(&mut self, rows: i32, mouse: (f64, f64)) {
        if inside(self.left, mouse) { self.rows.by(rows) } else { self.lines.by(rows) }
    }

    /// What the left side lists: the tab's, or all the search finds: those that start with it
    /// first, dungeons and lands before monsters.
    fn found(&self, list: &TrackList, data: &GameData) -> Vec<(What, String)> {
        let query = self.query.trim().to_lowercase();
        let tab = self.tab.unwrap_or(DUNGEON);
        let all = list.dungeons.iter().map(|d| (DUNGEON, d.portal)).chain((0..list.lands.len() as u16).map(|i| (LAND, i))).chain(list.sources.iter().map(|s| (MONSTER, s.object_type)));
        let mut out: Vec<(What, String)> = all
            .filter(|w| if query.is_empty() { w.0 == tab } else { called(*w, list, data, &query) })
            .map(|w| (w, name_of(w, Some(list), data)))
            .collect();
        if !query.is_empty() {
            out.sort_by_cached_key(|(w, n)| {
                let n = n.trim_start_matches("The ").to_lowercase();
                (!n.starts_with(&query), w.0 == MONSTER, n)
            });
        } else if tab != LAND {
            out.sort_by_cached_key(|(_, n)| n.trim_start_matches("The ").to_lowercase());
        }
        out
    }

    /// The right side's lines for what's picked.
    fn about(what: What, list: &TrackList) -> Vec<Line> {
        // (on a land's own page the land goes without saying)
        let monster = |s: &TrackSource, chance: Option<u16>| {
            let (words, tint) = stands(s);
            let lands = if what.0 == LAND { String::new() } else { lands_of(list, s) };
            Line::Row {
                what: (MONSTER, s.object_type),
                sub: if words.is_empty() { lands } else if lands.is_empty() { words } else { format!("{lands}  ·  {words}") },
                sub_color: if s.state == HERE { tint } else { color::TEXT_MUTED },
                right: chance.map_or(String::new(), percent),
            }
        };
        let dungeon = |portal: u16, chance: u16| {
            let (words, tint) = dungeon_stands(list, portal);
            Line::Row { what: (DUNGEON, portal), sub: words, sub_color: tint, right: percent(chance) }
        };
        let mut out = Vec::new();
        match what.0 {
            DUNGEON => {
                out.push(Line::Caption(tr("Who opens it, the best chance first")));
                out.extend(openers(list, what.1).into_iter().map(|(s, chance)| monster(s, Some(chance))));
            }
            LAND => {
                let land = what.1 as u8;
                let dungeons = dungeons_in(list, land);
                if !dungeons.is_empty() {
                    out.push(Line::Caption(tr("Dungeons that open here")));
                    out.extend(dungeons.into_iter().map(|(p, chance)| dungeon(p, chance)));
                }
                out.push(Line::Caption(tr("Who lives here")));
                let mut living: Vec<_> = list.sources.iter().filter(|s| s.lands.contains(&land) && s.lands.len() <= WIDE_LANDS).collect();
                // the event, the quests, the camps and the rares before the common ones
                living.sort_by_key(|s| match s.kind { 2 => 0, 1 => 1, 3 => 2, 4 => 3, _ => 4 });
                out.extend(living.into_iter().map(|s| monster(s, None)));
            }
            _ => {
                let Some(s) = list.sources.iter().find(|s| s.object_type == what.1) else { return out };
                if s.portals.is_empty() {
                    out.push(Line::Caption(tr("It opens no dungeon")));
                } else {
                    out.push(Line::Caption(tr("Dungeons it opens")));
                    out.extend(s.portals.iter().map(|p| dungeon(p.portal, p.chance)));
                }
                if s.lands.len() <= WIDE_LANDS {
                    out.push(Line::Caption(tr("Where it lives")));
                    out.extend(s.lands.iter().filter_map(|&l| list.lands.get(l as usize).map(|n| (l, n))).map(|(l, n)| {
                        let (words, tint) = event_stands(n);
                        Line::Row { what: (LAND, l as u16), sub: words.to_owned(), sub_color: tint, right: String::new() }
                    }));
                }
            }
        }
        out
    }

    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, tracker: &Tracker, mouse: (f64, f64), now: i32) {
        self.hits.clear();
        if !self.open {
            self.rect = None;
            return;
        }
        let (s, r) = lay.window(760.0, 600.0, 0.96);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);

        // the title, the tabs, the close button
        let mid = r[1] + 32.0 * s;
        let ts = font(22.0);
        let title = tr("Track");
        ui.label(title, r[0] + 22.0 * s, (mid - ui.digit_middle(ts, true)).round(), ts, true, color::GOLD);
        let mut x = r[0] + 22.0 * s + ui.measure(title, ts, true) + 22.0 * s;
        let tab = self.tab.unwrap_or(DUNGEON);
        for (kind, label) in TABS {
            let label = tr(label);
            let w = ui.measure(label, font(13.0), true) + 28.0 * s;
            let pill = [x, (mid - 14.0 * s).round(), w, 28.0 * s];
            ui.pill(pill, label, self.query.is_empty() && kind == tab, inside(pill, mouse), font(13.0));
            self.hits.push((Hit::Tab(kind), pill));
            x += w + 8.0 * s;
        }
        let cb = [r[0] + r[2] - 42.0 * s, (mid - 14.0 * s).round(), 28.0 * s, 28.0 * s];
        ui.close_x(cb, inside(cb, mouse), font(16.0), s);
        self.hits.push((Hit::Close, cb));

        let x0 = r[0] + 22.0 * s;
        let y = r[1] + 62.0 * s;
        let Some(list) = tracker.list.as_ref() else {
            let late = self.since.is_some_and(|at| now - at > NO_ANSWER);
            let line = if late { tr("This server has nothing to track yet.") } else { tr("Looking over the realm...") };
            ui.label(line, x0, y + 8.0 * s, font(13.0), false, color::TEXT_MUTED);
            return;
        };

        // the search, over all three
        let left_w = 300.0 * s;
        let fr = [x0, y, left_w, 32.0 * s];
        ui.field_box(fr, true, s);
        crate::textedit::boxes::shown(fr, &self.query, false, false);
        let fs = font(14.0);
        let ty = fr[1] + (fr[3] - fs * 1.22) / 2.0;
        if self.query.is_empty() {
            ui.label_fit(tr("Search dungeons, monsters, lands..."), fr[0] + 10.0 * s, ty, fr[2] - 20.0 * s, fs, false, color::TEXT_MUTED);
        } else {
            ui.label(&self.query, fr[0] + 10.0 * s, ty, fs, false, color::TEXT);
        }
        if (now / 500) % 2 == 0 {
            let cx = fr[0] + 10.0 * s + ui.measure(&self.query, fs, false) + s;
            ui.rect(cx, fr[1] + 7.0 * s, (1.5 * s).max(1.0), fr[3] - 14.0 * s, color::ACCENT, 1.0);
        }
        self.hits.push((Hit::Search, fr));

        // the left side: what it finds, with how each stands
        let found = self.found(list, ui.data);
        if self.pick.is_none() {
            self.pick = found.first().map(|(w, _)| *w);
        }
        let row = 34.0 * s;
        let top = fr[1] + fr[3] + 10.0 * s;
        let bottom = r[1] + r[3] - 18.0 * s;
        self.left = [x0, top, left_w, bottom - top];
        self.rows.set(found.len(), ((bottom - top) / row).floor().max(1.0) as usize);
        if found.is_empty() {
            ui.label_fit(tr("Nothing in the realm is called that."), x0, top + 10.0 * s, left_w, font(13.0), false, color::TEXT_MUTED);
        }
        for (k, (what, name)) in found.iter().skip(self.rows.at).take(self.rows.fit).enumerate() {
            let rr = [x0, top + k as f32 * row, left_w - 8.0 * s, row - 3.0 * s];
            let (on, over) = (self.pick == Some(*what), inside(rr, mouse));
            if on || over {
                theme::fill(ui.renderer, rr, 6.0 * s, if on { color::CHIP_HI } else { color::CHIP }, 1.0);
            }
            if tracker.want == Some(*what) {
                theme::fill(ui.renderer, [rr[0], rr[1] + 5.0 * s, 3.0 * s, rr[3] - 10.0 * s], s, COLOR, 1.0);
            }
            hud::object_icon(ui, icon_of(*what, list), rr[0] + 20.0 * s, rr[1] + rr[3] / 2.0, 24.0 * s);
            let (words, tint) = match what.0 {
                DUNGEON => dungeon_stands(list, what.1),
                MONSTER => list.sources.iter().find(|m| m.object_type == what.1).map_or((String::new(), 0), stands),
                _ if tracker.land == Some(what.1 as u8) => (tr("You are here").to_owned(), COLOR),
                _ => (String::new(), 0),
            };
            let ws = font(11.0);
            let ww = ui.measure(&words, ws, false);
            let mid = rr[1] + rr[3] / 2.0;
            ui.label(&words, rr[0] + rr[2] - ww - 8.0 * s, mid - ws * 0.61, ws, false, tint);
            let ns = font(13.0);
            ui.label_fit(name, rr[0] + 38.0 * s, mid - ns * 0.61, rr[2] - ww - 54.0 * s, ns, on, if on { color::TEXT } else { color::TEXT_DIM });
            self.hits.push((Hit::Row(*what), rr));
        }
        self.rows.bar(ui, [x0 + left_w - 4.0 * s, top, 3.0 * s, self.rows.fit as f32 * row], s);

        // the right side: what's picked
        let Some(what) = self.pick else { return };
        let rx = x0 + left_w + 18.0 * s;
        let rw = r[0] + r[2] - 22.0 * s - rx;
        let head = [rx, y, rw, 58.0 * s];
        theme::frame(ui.renderer, head, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::INSET_TOP, 1.0), (color::INSET_BOTTOM, 1.0)));
        hud::object_icon(ui, icon_of(what, list), rx + 32.0 * s, y + 29.0 * s, 42.0 * s);
        let tracked = tracker.want == Some(what);
        let bw = 118.0 * s;
        let tw = rw - 62.0 * s - bw - 18.0 * s;
        let (sub, tint) = match what.0 {
            DUNGEON => (tr("Dungeon"), color::TEXT_DIM),
            LAND => match list.lands.get(what.1 as usize).map(event_stands) {
                Some((words, tint)) if !words.is_empty() => (words, tint),
                _ => (tr("Land"), color::TEXT_DIM),
            },
            _ => (
                match list.sources.iter().find(|m| m.object_type == what.1).map_or(0, |m| m.kind) {
                    1 => tr("A land's quest"),
                    2 => tr("An event"),
                    3 => tr("Leads a hidden camp"),
                    4 => tr("Rare"),
                    _ => tr("Monster"),
                },
                color::TEXT_DIM,
            ),
        };
        ui.label_fit(&name_of(what, Some(list), ui.data), rx + 62.0 * s, y + 10.0 * s, tw, font(18.0), true, color::TEXT);
        ui.label_fit(sub, rx + 62.0 * s, y + 34.0 * s, tw, font(12.0), false, tint);
        let b = [rx + rw - bw - 10.0 * s, y + 13.0 * s, bw, 32.0 * s];
        if tracked {
            ui.button(b, tr("Stop tracking"), Kind::Secondary, inside(b, mouse), s * 0.85);
            self.hits.push((Hit::Stop, b));
        } else {
            ui.button(b, tr("Track"), Kind::Primary, inside(b, mouse), s * 0.9);
            self.hits.push((Hit::Track(what), b));
        }
        let mut ly = head[1] + head[3] + 8.0 * s;
        if !list.in_realm {
            ui.label_fit(tr("Go to a realm to be shown the way: tracking goes with you."), rx, ly, rw, font(12.0), false, color::GOLD);
            ly += 20.0 * s;
        }

        let about = Self::about(what, list);
        let line = 38.0 * s;
        self.lines.set(about.len(), ((bottom - ly) / line).floor().max(1.0) as usize);
        let from = ly;
        for l in about.iter().skip(self.lines.at).take(self.lines.fit) {
            match l {
                Line::Caption(text) => ui.label_fit(text, rx, ly + 16.0 * s, rw - 12.0 * s, font(12.0), true, color::ACCENT_HI),
                Line::Row { what, sub, sub_color, right } => {
                    let rr = [rx, ly, rw - 10.0 * s, line - 4.0 * s];
                    let over = inside(rr, mouse);
                    theme::fill(ui.renderer, rr, 6.0 * s, if over { color::CHIP_HI } else { color::CHIP }, if over { 1.0 } else { 0.55 });
                    if tracker.want == Some(*what) {
                        theme::fill(ui.renderer, [rr[0], rr[1] + 5.0 * s, 3.0 * s, rr[3] - 10.0 * s], s, COLOR, 1.0);
                    }
                    hud::object_icon(ui, icon_of(*what, list), rr[0] + 22.0 * s, rr[1] + rr[3] / 2.0, 26.0 * s);
                    let rs = font(14.0);
                    let right_w = ui.measure(right, rs, true);
                    ui.label(right, rr[0] + rr[2] - right_w - 10.0 * s, rr[1] + rr[3] / 2.0 - rs * 0.61, rs, true, color::GOLD);
                    let nw = rr[2] - right_w - 66.0 * s;
                    let name = name_of(*what, Some(list), ui.data);
                    if sub.is_empty() {
                        ui.label_fit(&name, rr[0] + 42.0 * s, rr[1] + rr[3] / 2.0 - font(13.0) * 0.61, nw, font(13.0), true, color::TEXT);
                    } else {
                        ui.label_fit(&name, rr[0] + 42.0 * s, rr[1] + 2.0 * s, nw, font(13.0), true, color::TEXT);
                        ui.label_fit(sub, rr[0] + 42.0 * s, rr[1] + 18.0 * s, nw, font(11.0), false, *sub_color);
                    }
                    self.hits.push((Hit::Row(*what), rr));
                }
            }
            ly += line;
        }
        self.lines.bar(ui, [rx + rw - 4.0 * s, from, 3.0 * s, self.lines.fit as f32 * line], s);
    }

    /// Not drawn this frame: no clicks.
    pub fn hide_box(&mut self) {
        self.box_hits.clear();
    }

    /// The box of what's tracked, from `y0` down the top left; returns how far down it reaches.
    #[allow(clippy::too_many_arguments)]
    pub fn draw_box(&mut self, ui: &mut Ui, lay: &Layout, y0: f32, world: &World, tracker: &Tracker, mouse: (f64, f64)) -> f32 {
        self.box_hits.clear();
        let Some(t) = &tracker.state else { return y0 };
        let s = lay.s;
        let what = (t.kind, t.id);
        let far = place(world, t).zip(world.player()).map(|(at, me)| (at.0 - me.x).hypot(at.1 - me.y));
        let (who, sub, tint) = words(t, tracker, ui.data, far);
        let lines = 1 + !who.is_empty() as usize + !sub.is_empty() as usize;
        let r = [lay.left(), y0, 250.0 * s, (12.0 + 15.0 * lines as f32) * s];
        hud::hud_box(ui, r, s);
        theme::fill(ui.renderer, [r[0] + 5.0 * s, r[1] + 6.0 * s, 3.0 * s, r[3] - 12.0 * s], s, COLOR, 1.0);
        let icon = tracker.list.as_ref().map_or(what.1, |l| icon_of(what, l));
        hud::object_icon(ui, icon, r[0] + 24.0 * s, r[1] + r[3] / 2.0, 26.0 * s);
        // stop, in the corner; under it the way there by waystone
        let x = [r[0] + r[2] - 24.0 * s, r[1] + 2.0 * s, 22.0 * s, 20.0 * s];
        theme::cross(ui.renderer, x[0] + x[2] / 2.0, x[1] + x[3] / 2.0, 4.5 * s, (1.6 * s).max(1.0), if inside(x, mouse) { color::TEXT } else { color::TEXT_MUTED });
        self.box_hits.push((Hit::Stop, x));
        let mut room = r[2] - 44.0 * s - 8.0 * s;
        let at = r[0] + 42.0 * s;
        ui.label_fit(&name_of(what, tracker.list.as_ref(), ui.data), at, r[1] + 5.0 * s, room - 20.0 * s, lay.font(13.0), true, COLOR);
        if t.waystone != 0 {
            let size = lay.font(11.0);
            let label = tr("Teleport");
            let w = ui.measure(label, size, true) + 14.0 * s;
            let b = [r[0] + r[2] - w - 6.0 * s, r[1] + r[3] - 24.0 * s, w, 19.0 * s];
            theme::fill(ui.renderer, b, b[3] / 2.0, if inside(b, mouse) { color::CHIP_HI } else { color::CHIP }, 1.0);
            ui.label_mid(b, label, size, true, crate::events::BEACON_COLOR);
            self.box_hits.push((Hit::Teleport(t.waystone), b));
            room -= w;
        }
        let mut y = r[1] + 21.0 * s;
        for (text, rgb) in [(&who, color::TEXT), (&sub, tint)] {
            if !text.is_empty() {
                ui.label_fit(text, at, y, room, lay.font(11.0), false, rgb);
                y += 15.0 * s;
            }
        }
        self.box_hits.push((Hit::Show, r));
        r[1] + r[3]
    }
}

/// Where what's tracked is: the monster as we see it move, else where the server last had it.
fn place(world: &World, t: &TrackState) -> Option<(f64, f64, f64)> {
    match world.objects.get(&t.object_id).filter(|_| t.object_id != 0) {
        Some(o) => Some((o.x, o.y, o.z)),
        None if t.x >= 0.0 => Some((t.x as f64, t.y as f64, world.player().map_or(0.0, |p| p.z))),
        None => None,
    }
}

/// The box's two lines under the name, and the second's colour: who to go to with the chance, and
/// where they are or why there's nobody.
fn words(t: &TrackState, tracker: &Tracker, data: &GameData, far: Option<f64>) -> (String, String, u32) {
    let land = tracker.land(t.land).map(land_name).unwrap_or_default();
    let who = match (t.kind, t.source) {
        (DUNGEON, m) if m != 0 && t.chance > 0 => format!("{}  ·  {}", monster_name(data, m), percent(t.chance)),
        _ => String::new(),
    };
    let way = || match far {
        Some(n) if land.is_empty() => tiles(n),
        Some(n) => format!("{land}  ·  {}", tiles(n)),
        None => land.clone(),
    };
    match t.status {
        HERE => (who, way(), color::TEXT_DIM),
        OPEN => (tr("Its portal is open!").to_owned(), way(), COLOR),
        THE_LAND if tracker.land == Some(t.land) => (String::new(), tr("You are here").to_owned(), COLOR),
        THE_LAND => (String::new(), far.map(tiles).unwrap_or_default(), color::TEXT_DIM),
        SOMEWHERE => (who, tf!("{land}: nobody has found it yet", land), color::GOLD),
        COMING if t.wait == 0 => (who, tf!("{land}: the next event", land), color::TEXT_DIM),
        COMING => (who, tn!(t.wait, "{land}: after {n} more event|{land}: after {n} more events", land), color::TEXT_DIM),
        AWAY => (String::new(), tr("Go to a realm to be shown the way").to_owned(), color::TEXT_DIM),
        _ => (who, tr("None in this realm now").to_owned(), color::TEXT_MUTED),
    }
}

/// In the world: an arrow at the view's edge to what's tracked, and a mark over it in sight.
pub fn draw_way(ui: &mut Ui, lay: &Layout, world: &World, camera: &crate::view::Camera, tracker: &Tracker, now: i32) {
    let Some(t) = &tracker.state else { return };
    let Some(at) = place(world, t) else { return };
    if t.status == THE_LAND && tracker.land == Some(t.land) {
        return;
    }
    let icon = match t.status {
        THE_LAND | COMING | NONE => tracker.list.as_ref().map_or(t.source, |l| icon_of((LAND, t.land as u16), l)),
        _ => t.source,
    };
    hud::edge_arrow(ui, lay, camera, at, icon, [RIM, COLOR]);
    if matches!(t.status, HERE | OPEN) && world.objects.contains_key(&t.object_id) {
        // a small arrow over its head, pointing down
        let [px, py] = camera.to_screen(at.0, at.1, at.2);
        let k = camera.scale as f32 / 50.0;
        let y = py - 62.0 * k + (now as f32 / 260.0).sin() * 3.0 * k;
        let white = ui.renderer.white();
        for (half, rgb) in [(10.0 * k, RIM), (7.0 * k, COLOR)] {
            ui.renderer.triangle(white, [[px - half, y - half * 0.7], [px + half, y - half * 0.7], [px, y + half * 0.8]], [[0.5, 0.5]; 3], bsk_render::Tint::color(rgb, 1.0));
        }
    }
}

/// On the minimap: the lands' names once there's room for them (a dot, named under the mouse, till
/// then), and what's tracked, at the edge when it's out of it.
pub fn draw_minimap(ui: &mut Ui, s: f32, mini: &MiniView, world: &World, tracker: &Tracker, mouse: (f64, f64)) {
    let [x0, y0, side, _] = mini.rect;
    let lands = tracker.list.as_ref().filter(|l| l.in_realm && tracker.land.is_some());
    if let Some(list) = lands {
        let roomy = mini.zoom / s >= 0.9;
        let size = (10.0 * s).round().max(8.0);
        let mut named: Option<(f32, f32, f32, String)> = None;
        // (the one we're in is named at the minimap's foot)
        let others = list.lands.iter().enumerate().skip(WIDE_LANDS).filter(|(i, l)| l.x >= 0.0 && tracker.land != Some(*i as u8));
        for (_, l) in others {
            let (px, py) = mini.to_map(l.x as f64, l.y as f64);
            if px < x0 || py < y0 || px > x0 + side || py > y0 + side {
                continue;
            }
            if roomy {
                let name = land_name(l);
                let w = ui.measure(&name, size, true);
                let x = (px - w / 2.0).clamp(x0 + 2.0 * s, (x0 + side - w - 2.0 * s).max(x0 + 2.0 * s));
                ui.label_alpha(&name, x, py - size * 0.6, size, true, 0xFFFFFF, 0.8);
            } else {
                let d = 1.5 * s;
                theme::fill(ui.renderer, [px - d - s, py - d - s, 2.0 * (d + s), 2.0 * (d + s)], d + s, 0x000000, 0.6);
                theme::fill(ui.renderer, [px - d, py - d, 2.0 * d, 2.0 * d], d, 0xFFFFFF, 0.8);
                let off = (px - mouse.0 as f32).hypot(py - mouse.1 as f32);
                if off < 9.0 * s && named.as_ref().is_none_or(|&(o, ..)| off < o) {
                    named = Some((off, px, py, land_name(l)));
                }
            }
        }
        if let Some((_, px, py, name)) = named {
            let size = 11.0 * s;
            let w = ui.measure(&name, size, true) + 12.0 * s;
            let r = [(px - w / 2.0).clamp(x0 + side - w.max(side), x0 + side - w), py + 6.0 * s, w, 18.0 * s];
            theme::fill(ui.renderer, r, 4.0 * s, 0x000000, 0.85);
            ui.label(&name, r[0] + 6.0 * s, r[1] + 3.0 * s, size, true, color::TEXT);
        }
    }
    let Some(at) = tracker.state.as_ref().and_then(|t| place(world, t)) else { return };
    let (px, py) = mini.to_map(at.0, at.1);
    let d = 5.0 * s;
    let (px, py) = (px.clamp(x0 + d + s, x0 + side - d - s), py.clamp(y0 + d + s, y0 + side - d - s));
    target(ui, px, py, d, s, COLOR);
}

/// The tracking sign: a ring round a dot.
pub fn target(ui: &mut Ui, cx: f32, cy: f32, d: f32, s: f32, tint: u32) {
    for (half, rgb) in [(d + s, 0x000000), (d, tint), (d * 0.62, 0x14101E), (d * 0.3, tint)] {
        theme::fill(ui.renderer, [cx - half, cy - half, 2.0 * half, 2.0 * half], half, rgb, 1.0);
    }
}

/// A land's name as we walk into it, with the dungeons that open there, fading by itself.
pub fn draw_land(ui: &mut Ui, lay: &Layout, tracker: &Tracker, now: i32) {
    let (Some((i, at)), Some(list)) = (tracker.entered, tracker.list.as_ref()) else { return };
    let (age, Some(land)) = (now - at, list.lands.get(i as usize)) else { return };
    if !(0..LAND_MS).contains(&age) {
        return;
    }
    let alpha = (age as f32 / 300.0).min((LAND_MS - age) as f32 / 900.0).min(1.0);
    let s = lay.s;
    let (cx, w) = ((lay.view_w() / 2.0).round(), (lay.view_w() * 0.9).min(620.0 * s));
    let mut y = (lay.h * 0.16).round();
    let name = land_name(land);
    let size = ui.fit_size(&name, w, lay.font(26.0), true);
    let nw = ui.measure(&name, size, true);
    // dimmed behind, to read over whatever goes on there
    let band = [cx - w / 2.0, y - 8.0 * s, w, size * 1.3 + 36.0 * s];
    theme::shadow(ui.renderer, [band[0] + w * 0.2, band[1] + band[3] * 0.4, w * 0.6, band[3] * 0.2], 0.0, band[3] * 0.6, 0.45 * alpha);
    ui.label_alpha(&name, (cx - nw / 2.0).round(), y, size, true, color::TEXT, alpha);
    y += size * 1.3 + 2.0 * s;
    let dungeons = dungeons_in(list, i);
    if dungeons.is_empty() {
        return;
    }
    let mut names = dungeons.iter().take(3).map(|&(p, _)| name_of((DUNGEON, p), Some(list), ui.data)).collect::<Vec<_>>().join("  ·  ");
    if dungeons.len() > 3 {
        names = tf!("{names}  and {n} more", names, n = dungeons.len() - 3);
    }
    let size = ui.fit_size(&names, w, lay.font(13.0), true);
    let nw = ui.measure(&names, size, true);
    ui.label_alpha(&names, (cx - nw / 2.0).round(), y, size, true, color::GOLD, alpha);
}

#[cfg(test)]
mod tests {
    use super::*;
    use bsk_proto::{List16, List8, TrackDrop, TrackDungeon};

    fn list() -> TrackList {
        let land = |name: &str| TrackLand { name: name.into(), event_type: 0, x: 10.0, y: 10.0, event: 1, wait: 2 };
        let source = |object_type: u16, state: u8, distance: u16, land: u8, chance: u16| TrackSource {
            object_type,
            kind: 0,
            state,
            count: 1,
            distance,
            lands: List8(vec![land]),
            portals: List8(vec![TrackDrop { portal: 50, chance }]),
        };
        TrackList {
            in_realm: true,
            lands: List8(vec![land("the shore"), land("the Tidepools")]),
            dungeons: List8(vec![TrackDungeon { portal: 50, name: "Beachzone".into() }]),
            sources: List16(vec![source(1, NONE, 0, 0, 100), source(2, HERE, 90, 1, 300), source(3, HERE, 30, 1, 5)]),
        }
    }

    #[test]
    fn a_dungeon_has_its_openers_and_the_nearest() {
        let l = list();
        assert_eq!(openers(&l, 50).iter().map(|(s, c)| (s.object_type, *c)).collect::<Vec<_>>(), [(2, 300), (1, 100), (3, 5)]);
        assert_eq!(dungeon_stands(&l, 50).0, "30 tiles");
        assert_eq!(dungeons_in(&l, 1), [(50, 300)]);
        assert_eq!((percent(300), percent(5)), ("30%".into(), "0.5%".into()));
    }

    #[test]
    fn the_search_finds_dungeons_and_lands_by_part_of_their_name() {
        let data = GameData::default();
        let mut t = Track::default();
        for (typed, found) in [("beach", vec![(DUNGEON, 50)]), ("TIDE", vec![(LAND, 1)]), ("shore", vec![(LAND, 0)]), ("xyz", vec![])] {
            t.query = typed.into();
            assert_eq!(t.found(&list(), &data).into_iter().map(|(w, _)| w).collect::<Vec<_>>(), found, "{typed}");
        }
        t.query.clear();
        t.tab = Some(LAND);
        assert_eq!(t.found(&list(), &data).len(), 2);
    }

    #[test]
    fn what_we_want_goes_by_the_server() {
        let mut t = Tracker::default();
        let state = |status: u8| TrackState { status, kind: DUNGEON, id: 50, source: 2, object_id: 7, x: 1.0, y: 1.0, land: 1, chance: 300, wait: 0, waystone: 0 };
        t.state(state(HERE));
        assert_eq!(t.want, Some((DUNGEON, 50)));
        t.new_world();
        assert_eq!((t.want, t.state.is_none()), (Some((DUNGEON, 50)), true));
        t.state(state(OFF));
        assert_eq!((t.want, t.state.is_none()), (None, true));
    }

    #[test]
    fn a_lands_name_shows_once_in_a_while() {
        let mut t = Tracker::default();
        t.walked_into(1, 1000);
        assert_eq!(t.entered, Some((1, 1000)));
        t.walked_into(0, 9000);
        t.walked_into(1, 10_000);
        assert_eq!((t.entered, t.land), (Some((0, 9000)), Some(1)));
    }
}
