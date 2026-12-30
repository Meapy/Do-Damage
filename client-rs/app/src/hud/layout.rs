//! Where the HUD's boxes go on the window, and a phone's scrolled page (`page`).

use super::*;

/// Where things go for one window size.
#[derive(Clone, Copy, Debug)]
pub struct Layout {
    pub w: f32,
    pub h: f32,
    /// HUD units (the AIR client's pixels) to screen pixels.
    pub s: f32,
    /// A phone played by touch (`fitted` with a `touch_px`): the bar holds the bars and its foot (equipment,
    /// potions, inventory, interact area) big enough for fingers; the minimap sits beside it,
    /// smaller, and the character card opens over the world when the bars are tapped.
    pub compact: bool,
    /// The compact bar's card is open (`HudState::card_open`).
    pub card_open: bool,
    /// The screen's edges kept clear (left, top, right, bottom, renderer pixels): a phone's
    /// notch, rounded corners and home bar. The world is drawn under them; the HUD's parts and
    /// the touch controls keep inside.
    pub safe: [f32; 4],
}

/// Windows on a phone: drawn big enough to read rather than shrunk to fit, and scrolled like a
/// page when that's taller than the screen (a finger dragged up or down scrolls the window, then
/// the list under it). Off (`read_s` 0) unless touch play is on, so desktop windows fit as ever.
pub mod page {
    use std::cell::Cell;

    #[derive(Clone, Copy, Default)]
    struct Page {
        /// The smallest scale a window's text can be read at, renderer pixels a design unit.
        read_s: f32,
        /// How far the windows are scrolled up, pixels.
        pan: f32,
        /// How far they can be: this frame's (so far), and the last's.
        room: f32,
        room_last: f32,
        /// The tallest window this frame, for the scroll bar.
        rect: Option<[f32; 4]>,
    }

    thread_local! {
        static PAGE: Cell<Page> = Cell::new(Page::default());
    }

    fn with<T>(f: impl FnOnce(&mut Page) -> T) -> T {
        PAGE.with(|c| {
            let mut p = c.get();
            let out = f(&mut p);
            c.set(p);
            out
        })
    }

    /// A frame begins: `read_s` the scale text must keep (0: windows fit the screen). A window
    /// gone, the scroll goes back to the top.
    pub fn begin(read_s: f32) {
        with(|p| {
            p.read_s = read_s;
            p.room_last = p.room;
            p.room = 0.0;
            p.rect = None;
            p.pan = p.pan.clamp(0.0, p.room_last);
        });
    }

    pub fn read_s() -> f32 {
        with(|p| p.read_s)
    }

    /// Back to the top (another screen shown).
    pub fn reset() {
        with(|p| p.pan = 0.0);
    }

    /// How far the windows are scrolled, and could be (the last frame's).
    pub fn pan() -> f32 {
        with(|p| p.pan)
    }
    pub fn room() -> f32 {
        with(|p| p.room_last)
    }

    /// A finger moved `dy` pixels down over a window: the part of it the page scrolled by.
    pub fn scroll(dy: f32) -> f32 {
        with(|p| {
            let before = p.pan;
            p.pan = (p.pan - dy).clamp(0.0, p.room_last);
            before - p.pan
        })
    }

    /// Scroll so the rows `top`..`bottom` (pixels, as drawn) show on a screen `h` tall.
    pub fn reveal(top: f32, bottom: f32, h: f32) {
        with(|p| {
            if p.room_last <= 0.0 {
                return;
            }
            let margin = h * 0.04;
            if bottom > h - margin {
                p.pan = (p.pan + bottom - (h - margin)).min(p.room_last);
            } else if top < margin {
                p.pan = (p.pan - (margin - top)).max(0.0);
            }
        });
    }

    /// Where a window of the design size (`dw`, `dh`) goes on a screen `w` by `h`, and its scale:
    /// at `fit` (what fits), unless that's too small to read, then as big as reads (no wider
    /// than the screen), scrolled.
    pub fn fit(w: f32, h: f32, dw: f32, dh: f32, fit: f32) -> (f32, [f32; 4]) {
        let read = read_s();
        if read <= fit {
            return (fit, [((w - dw * fit) / 2.0).round(), ((h - dh * fit) / 2.0).round(), dw * fit, dh * fit]);
        }
        let s = read.min(w * 0.98 / dw).max(fit);
        let (ww, wh) = (dw * s, dh * s);
        let top = (h * 0.02).round();
        let room = (wh + 2.0 * top - h).max(0.0);
        let y = if room > 0.0 { top - pan().min(room) } else { (h - wh) / 2.0 };
        let r = [((w - ww) / 2.0).round(), y.round(), ww, wh];
        if room > 0.0 {
            with(|p| {
                if room > p.room {
                    p.room = room;
                    p.rect = Some(r);
                }
            });
        }
        (s, r)
    }

    /// How tall the menus' sheet is on a touched screen `h` pixels tall (`px` to a CSS pixel),
    /// `full_h` with no keyboard open: tall enough that text reads at about 10 CSS pixels, and
    /// the same size with Android's keyboard open, which leaves less of the screen.
    pub fn sheet_height(h: f32, full_h: f32, px: f32) -> f32 {
        let want = if full_h / px < super::COMPACT_BELOW { (720.0 * 0.75 * px).min(full_h * 1.6) } else { full_h };
        want.max(h)
    }

    /// A whole screen laid out `sheet_h` tall on a screen `h` tall (the menus on a phone): it
    /// scrolls as a window taller than the screen does. Gives how far it's scrolled.
    pub fn sheet(sheet_h: f32, h: f32) -> f32 {
        let room = (sheet_h - h).max(0.0);
        with(|p| {
            if room > p.room {
                p.room = room;
                p.rect = Some([0.0, 0.0, 0.0, sheet_h]);
            }
            p.pan.min(room)
        })
    }

    /// The scroll bar down the screen's right edge, while a window is taller than the screen.
    pub fn draw_bar(ui: &mut super::Ui, w: f32, h: f32, px: f32) {
        let (room, pan) = with(|p| (p.room, p.pan));
        if room <= 0.0 {
            return;
        }
        let (bw, pad) = (4.0 * px, 3.0 * px);
        let track = [w - bw - pad, pad, bw, h - 2.0 * pad];
        let thumb_h = (track[3] * h / (h + room)).max(24.0 * px);
        let y = track[1] + (track[3] - thumb_h) * (pan / room).clamp(0.0, 1.0);
        crate::theme::fill(ui.renderer, track, bw / 2.0, 0x000000, 0.35);
        crate::theme::fill(ui.renderer, [track[0], y, bw, thumb_h], bw / 2.0, crate::theme::color::ACCENT, 0.85);
    }
}

/// Tiles from top to bottom on a phone at World zoom 100%: near a 1080p monitor's 21.6, as seeing
/// what's coming matters more than big sprites (16 was too little to dodge by; 1440p's 50-pixel
/// tiles showed under 10). The World zoom slider still draws them bigger.
const PHONE_TILES_TALL: f64 = 20.0;

/// The compact bar's design height: the bars, then its foot.
const COMPACT_H: f32 = BARS_H + GAP + NEXUS_UP + GAP;
/// A screen shorter than this (CSS pixels), played by touch, gets the compact bar.
pub const COMPACT_BELOW: f32 = 560.0;

/// The HUD's design height: the bar's parts, top and bottom, fit in it.
pub(super) const HUD_H: f32 = 780.0;
/// The bar down the right: its width, and where its slot grids sit in it.
const COL_W: f32 = 200.0;
const GRID_X: f32 = 8.0;
/// Space between the bar's sections, and below the last.
pub(super) const GAP: f32 = 4.0;
/// The top of the bar: the minimap, the bars, the menu button's row, the card.
pub(super) const MAP_BOX: f32 = 200.0;
const BARS_H: f32 = 74.0;
pub(super) const BURGER: f32 = 26.0;
/// The card: its header (portrait, name, class and level), its tabs, and the least it takes.
const CARD_HEADER: f32 = 46.0;
const CARD_TAB_H: f32 = 20.0;
/// The card's tabs: the stats, the fame records and the pet out.
pub const CARD_TABS: usize = 3;
/// The card's pet tab (`HudState::card_tab`), whose page asks the server for the pet out.
pub const CARD_PET: usize = 2;
/// The card's Records tab, whose foot shows what a death would pay now (`draw_death_fame`).
pub const CARD_RECORDS: usize = 1;
const CARD_MIN_H: f32 = CARD_HEADER + CARD_TAB_H + 6.0 + 60.0 + 8.0;
/// A slot, the space between slots, and a slot grid's padding (across, down).
const SLOT: f32 = 40.0;
const SLOT_GAP: f32 = 4.0;
const GRID_PAD: (f32, f32) = (6.0, 5.0);
const NEXUS_W: f32 = 56.0;
/// The vault button, at the right of the Quests button.
const VAULT_W: f32 = 40.0;
/// The Realm Pass's button, between them while a season runs.
const PASS_W: f32 = 64.0;
/// The inventory and backpack tabs: two square buttons in a small box.
const TAB: f32 = 28.0;
const TAB_PAD: f32 = 5.0;
const TABS_BOX: (f32, f32) = (2.0 * TAB_PAD + 2.0 * TAB + SLOT_GAP, 2.0 * TAB_PAD + TAB);
/// Objects whose pictures the tabs show: a loot bag, and the backpack.
pub(super) const TAB_ICONS: [i32; 2] = [0x0500, 0x0c6c];

/// The nearby players list in the interact area: rows this far apart and this tall (the
/// characters are 16 tall, 18 with their outline), as many as fit under its title, the list
/// centred in the space from MEMBER_TOP down.
pub(super) const MEMBER_PITCH: f32 = 20.0;
pub(super) const MEMBER_ROW_H: f32 = 18.0;
pub(super) const MEMBER_ROWS: usize = 4;
pub(super) const MEMBER_TOP: f32 = 16.0;

/// The size of a grid of slots, in HUD units.
pub const fn grid_size(cols: u32, rows: u32) -> (f32, f32) {
    (
        2.0 * GRID_PAD.0 + cols as f32 * SLOT + (cols as f32 - 1.0) * SLOT_GAP,
        2.0 * GRID_PAD.1 + rows as f32 * SLOT + (rows as f32 - 1.0) * SLOT_GAP,
    )
}

const BAR4: (f32, f32) = grid_size(4, 1);
pub(super) const GRID8: (f32, f32) = grid_size(4, 2);
const POTION_BOX: (f32, f32) = grid_size(2, 1);

/// From the screen's bottom up to the top of each of the bar's bottom sections.
const INTERACT_UP: f32 = GAP + GRID8.1;
const INVENTORY_UP: f32 = INTERACT_UP + GAP + GRID8.1;
const ROW_UP: f32 = INVENTORY_UP + GAP + POTION_BOX.1;
const EQUIP_UP: f32 = ROW_UP + GAP + BAR4.1;
const NEXUS_UP: f32 = EQUIP_UP + GAP + BURGER;

/// Slot `i` of a grid of `cols` across whose box is `r`.
pub fn grid_slot(r: [f32; 4], s: f32, cols: u32, i: u32) -> [f32; 4] {
    let (c, row) = ((i % cols) as f32, (i / cols) as f32);
    [r[0] + (GRID_PAD.0 + c * (SLOT + SLOT_GAP)) * s, r[1] + (GRID_PAD.1 + row * (SLOT + SLOT_GAP)) * s, SLOT * s, SLOT * s]
}

impl Layout {
    pub fn new(w: u32, h: u32) -> Self {
        Layout::fitted(w, h, [0.0; 4], None)
    }

    /// The HUD for a screen with edges kept clear (`safe`). For touch play, `Some(px)` renderer
    /// pixels a CSS pixel: a phone's short screen gets the compact bar, its slots near a
    /// fingertip's size.
    pub fn fitted(w: u32, h: u32, safe: [f32; 4], touch_px: Option<f32>) -> Self {
        let (w, h) = (w.max(1) as f32, h.max(1) as f32);
        let room = (h - safe[1] - safe[3]).max(1.0);
        // The bar's parts fit the height, and the bar takes at most 30% of the width.
        let s = (room / HUD_H).min(w * 0.3 / COL_W).clamp(0.45, 4.0);
        let mut l = Layout { w, h, s, compact: false, card_open: false, safe };
        if touch_px.is_some_and(|px| h / px.max(0.1) < COMPACT_BELOW) {
            l.compact = true;
            l.s = (room / COMPACT_H).min(w * 0.3 / COL_W).clamp(0.45, 4.0);
        }
        l
    }

    /// The left edge the HUD's parts keep to (the quest, the lists, the chat).
    pub fn left(&self) -> f32 {
        self.safe[0]
    }

    /// The bottom edge the HUD's parts keep to.
    pub fn bottom(&self) -> f32 {
        self.h - self.safe[3]
    }

    /// The minimap's scale: the bar's, or smaller beside the compact bar.
    pub fn mini_s(&self) -> f32 {
        if self.compact {
            self.s * 0.6
        } else {
            self.s
        }
    }

    /// A window of the design size (`dw`, `dh`): its scale and place, fitted to `fill` of the
    /// view and centred, never bigger than the HUD's scale; on a phone, big enough to read and
    /// scrolled when that's taller than the screen (`page`).
    pub fn window(&self, dw: f32, dh: f32, fill: f32) -> (f32, [f32; 4]) {
        let fit = self.s * (self.view_w() * fill / (dw * self.s)).min(self.h * fill / (dh * self.s)).min(1.0);
        page::fit(self.view_w(), self.h, dw, dh, fit)
    }

    /// Width of the world's part of the window: all of it, under the HUD.
    pub fn view_w(&self) -> f32 {
        self.w
    }

    /// The bar's left edge (its glass runs on to the screen's edge, past what's kept clear).
    fn col_x(&self) -> f32 {
        (self.w - self.safe[2] - COL_W * self.s).round()
    }

    /// The whole bar down the right of the window.
    pub fn column(&self) -> [f32; 4] {
        let x = self.col_x();
        [x, 0.0, self.w - x, self.h]
    }

    /// A box in the bar, `y` HUD units below its top.
    fn col(&self, x: f32, y: f32, w: f32, h: f32) -> [f32; 4] {
        let s = self.s;
        [self.col_x() + x * s, (self.safe[1] + y * s).round(), w * s, h * s]
    }

    /// A box in the bar whose top is `up` HUD units above the screen's bottom.
    fn col_up(&self, x: f32, up: f32, w: f32, h: f32) -> [f32; 4] {
        let s = self.s;
        [self.col_x() + x * s, (self.bottom() - up * s).round(), w * s, h * s]
    }

    /// The minimap's box, square in the top right corner (beside the compact bar).
    pub fn minimap_box(&self) -> [f32; 4] {
        if self.compact {
            let side = (MAP_BOX * self.mini_s()).round();
            return [self.col_x() - side - (GAP * self.s).round(), (self.safe[1] + GAP * self.s).round(), side, side];
        }
        self.col(0.0, 0.0, COL_W, MAP_BOX)
    }

    /// The minimap's zoom buttons (out, in) under it, beside the compact bar.
    pub fn zoom_under(&self) -> [[f32; 4]; 2] {
        let (s, mb) = (self.s, self.minimap_box());
        let (side, gap) = ((28.0 * s).round(), (6.0 * s).round());
        let y = mb[1] + mb[3] + gap;
        [[mb[0] + mb[2] - 2.0 * side - gap, y, side, side], [mb[0] + mb[2] - side, y, side, side]]
    }

    /// The Track window's button, left of them.
    pub fn track_under(&self) -> [f32; 4] {
        let [out, into] = self.zoom_under();
        [2.0 * out[0] - into[0], out[1], out[2], out[3]]
    }

    /// The experience, HP and MP bars' box, under the minimap (the compact bar's top).
    pub fn bars_box(&self) -> [f32; 4] {
        if self.compact {
            return self.col(0.0, 0.0, COL_W, BARS_H);
        }
        self.col(0.0, MAP_BOX, COL_W, BARS_H)
    }

    /// The character card: all of the bar between the bars and the Nexus button (at least its
    /// header, tabs and a few rows).
    pub fn card_box(&self) -> [f32; 4] {
        if self.compact {
            // over the world beside the bar, from the top
            let (s, gap) = (self.s, (GAP * self.s).round());
            let h = (self.bottom() - self.safe[1] - 2.0 * gap).min(430.0 * s);
            return [self.col_x() - (COL_W * s).round() - gap, self.safe[1] + gap, COL_W * s, h];
        }
        let top = self.col(0.0, MAP_BOX + BARS_H + GAP, COL_W, 0.0);
        let bottom = self.nexus_button()[1] - GAP * self.s;
        [top[0], top[1], top[2], (bottom - top[1]).max(CARD_MIN_H * self.s)]
    }

    /// The card opened over the world beside the compact bar, covering the minimap and the
    /// counts there.
    pub fn card_over(&self) -> Option<[f32; 4]> {
        (self.compact && self.card_open).then(|| self.card_box())
    }

    /// The card's tab `i` (0 the stats, 1 the records, 2 the pet), three across its page.
    pub fn card_tab(&self, i: usize) -> [f32; 4] {
        let w = (184.0 - 2.0 * 4.0) / CARD_TABS as f32;
        within(self.card_box(), self.s, 8.0 + i as f32 * (w + 4.0), CARD_HEADER, w, CARD_TAB_H)
    }

    /// The card's page under its tabs: the stats or the records.
    pub fn card_body(&self) -> [f32; 4] {
        let (s, r) = (self.s, self.card_box());
        let y = CARD_HEADER + CARD_TAB_H + 6.0;
        [r[0] + 8.0 * s, r[1] + y * s, 184.0 * s, r[3] - (y + 8.0) * s]
    }

    /// The Records page's foot: what a death would pay now, a click opening its breakdown.
    pub fn death_fame_button(&self) -> [f32; 4] {
        let b = self.card_body();
        let h = 18.0 * self.s;
        [b[0], b[1] + b[3] - h, b[2], h]
    }

    /// The Death fame breakdown: left of the bar, from the card's top, as tall as the screen lets it.
    pub fn death_fame_panel(&self) -> [f32; 4] {
        let s = self.s;
        let card = self.card_box();
        let (w, h) = (330.0 * s, (560.0 * s).min(self.h - 16.0 * s));
        let y = card[1].min(self.h - h - 8.0 * s).max(8.0 * s);
        [(card[0] - w - 10.0 * s).round(), y.round(), w, h]
    }

    /// Where the gold and fame end on the right: beside the bar.
    pub fn credits_right(&self) -> f32 {
        if self.compact {
            return self.minimap_box()[0] - (GAP * self.s).round();
        }
        self.col_x()
    }

    /// The Nexus button, at the left over the equipment.
    pub fn nexus_button(&self) -> [f32; 4] {
        self.col_up(GRID_X, NEXUS_UP, NEXUS_W, BURGER)
    }

    /// The Quests button, beside the Nexus button; narrower in the vault, where the vault
    /// window's button takes the row's end.
    pub fn quests_button(&self, vault: bool, pass: bool) -> [f32; 4] {
        let w = GRID8.0 - NEXUS_W - SLOT_GAP - if vault { VAULT_W + SLOT_GAP } else { 0.0 } - if pass { Self::pass_w(vault) + SLOT_GAP } else { 0.0 };
        self.col_up(GRID_X + NEXUS_W + SLOT_GAP, NEXUS_UP, w, BURGER)
    }

    /// The Realm Pass button's width: in the vault, where the row holds four, half of what the
    /// Nexus and vault buttons leave, so the Quests button stays big enough to press.
    fn pass_w(vault: bool) -> f32 {
        if vault {
            (GRID8.0 - NEXUS_W - VAULT_W - 3.0 * SLOT_GAP) / 2.0
        } else {
            PASS_W
        }
    }

    /// The Realm Pass's button, at the right of the Quests button (while a season runs).
    pub fn pass_button(&self, vault: bool) -> [f32; 4] {
        let right = GRID8.0 - if vault { VAULT_W + SLOT_GAP } else { 0.0 };
        self.col_up(GRID_X + right - Self::pass_w(vault), NEXUS_UP, Self::pass_w(vault), BURGER)
    }

    /// The vault window's button, at the right end of the Nexus button's row (in the vault).
    pub fn vault_button(&self) -> [f32; 4] {
        self.col_up(GRID_X + GRID8.0 - VAULT_W, NEXUS_UP, VAULT_W, BURGER)
    }

    /// The equipment, over the tabs and potions.
    pub fn equip_box(&self) -> [f32; 4] {
        self.col_up(GRID_X, EQUIP_UP, BAR4.0, BAR4.1)
    }

    /// The row over the inventory: the tabs at the left, the potions at the right.
    pub fn bottom_row(&self) -> [f32; 4] {
        self.col_up(GRID_X, ROW_UP, GRID8.0, POTION_BOX.1)
    }

    /// The potion stacks, at the right of the row over the inventory.
    pub fn potion_box(&self) -> [f32; 4] {
        self.col_up(GRID_X + GRID8.0 - POTION_BOX.0, ROW_UP, POTION_BOX.0, POTION_BOX.1)
    }

    /// The inventory and backpack tabs' box, at the left of the row over the inventory.
    pub fn tabs_box(&self) -> [f32; 4] {
        let (s, row) = (self.s, self.bottom_row());
        [row[0], row[1] + (row[3] - TABS_BOX.1 * s) / 2.0, TABS_BOX.0 * s, TABS_BOX.1 * s]
    }

    /// Tab `i` (0 the inventory, 1 the backpack) in the tabs' box.
    pub fn tab(&self, i: usize) -> [f32; 4] {
        within(self.tabs_box(), self.s, TAB_PAD + i as f32 * (TAB + SLOT_GAP), TAB_PAD, TAB, TAB)
    }

    /// The inventory, over the interact area.
    pub fn inventory_box(&self) -> [f32; 4] {
        self.col_up(GRID_X, INVENTORY_UP, GRID8.0, GRID8.1)
    }

    /// The interact area, at the bottom: a bag's loot, a portal, a shop, an invitation (trade,
    /// party, guild), or the players nearby.
    pub fn interact_box(&self) -> [f32; 4] {
        self.col_up(GRID_X, INTERACT_UP, GRID8.0, GRID8.1)
    }

    /// The space the chat has at the bottom left, clear of the bar.
    pub fn chat_right(&self) -> f32 {
        self.col_x()
    }

    /// The HUD's boxes: the bar (and beside the compact one the minimap, and the card open).
    pub fn hud_boxes(&self) -> impl Iterator<Item = [f32; 4]> {
        let beside = self.compact.then(|| self.minimap_box());
        std::iter::once(self.column()).chain(beside).chain(self.card_over())
    }

    /// Pixels per tile: the AIR client's 50, so a bigger window shows more of the world (as
    /// the AIR client does), times the player's zoom; only very tall windows (over 1440
    /// pixels, like 4K) draw it bigger, so it doesn't turn tiny.
    pub fn map_scale(&self, zoom: f32) -> f64 {
        // a phone (the compact bar): a set share of the screen's height, whatever its pixel
        // density, so as much of the world shows on every phone
        if self.compact {
            return self.h as f64 / PHONE_TILES_TALL * zoom as f64;
        }
        50.0 * zoom as f64 * (self.h as f64 / 1440.0).max(1.0)
    }

    /// Where the player stands (`Camera`'s screen rects): centred across the world between the
    /// edge kept clear and the bar (the world runs on under both, but under the bar it's hidden), a little below the middle
    /// (`centered`) or three quarters of the way down, on a whole pixel so we're drawn on the
    /// same pixels every frame (`view::draw_object`).
    pub fn camera_point(&self, centered: bool) -> (f64, f64) {
        let down = if centered { 13.0 / 24.0 } else { 3.0 / 4.0 };
        (((self.left() + self.col_x()) as f64 / 2.0).round(), (self.h as f64 * down).round())
    }

    /// A font size in HUD units, on the screen (never unreadably small).
    pub fn font(&self, size: f32) -> f32 {
        (size * self.s).round().max(9.0)
    }

    /// Whether a screen point is on one of the HUD's boxes (not the world).
    pub fn on_panel(&self, x: f64, y: f64) -> bool {
        self.hud_boxes().any(|r| inside(r, (x, y)))
    }
}

/// A rectangle `(x, y, w, h)` HUD units into `r`.
pub(super) fn within(r: [f32; 4], s: f32, x: f32, y: f32, w: f32, h: f32) -> [f32; 4] {
    [r[0] + x * s, r[1] + y * s, w * s, h * s]
}
