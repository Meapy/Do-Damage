//! The HUD (`HUDView`) and chat (`TextBox`), laid out for whatever size the window is.
//!
//! The AIR client's HUD is a 200×600 panel beside a 600×600 view. Here the world fills the
//! whole window and the HUD is one bar down its right, scaled by one factor (`Layout::s`)
//! chosen from the window's width and height: the minimap square in the top corner, the
//! experience, HP and MP bars, a menu button that opens the character card (portrait, name, and
//! the stats or the fame records); and from the bottom, the interact area (bags, portals,
//! invitations, the players nearby), the inventory, the tabs and potions, the equipment and the
//! Nexus button. Gold and fame sit beside it, the boss (or the boss history) at the top left.
//!
//! Everything is worked out each frame from the current size, so resizing or going fullscreen
//! just works.
//!
//! Items move the AIR client's way (`ItemGridMediator`): drag between slots to swap, onto the
//! world to drop, double-click to equip or use (or take from a bag), shift-click to use.

use crate::i18n::{tf, tn, tr};
use crate::redraw::{Dye, Redrawer};
use crate::sprites::{SrcRect, Sprites};
use crate::theme::{self, color, Kind};
use crate::text::{Fonts, Style, Text};
use bsk_data::{GameData, ObjectClass, ObjectDesc, TextureData, TextureRef};
use bsk_render::{Quad, Renderer, Tint};
use bsk_world::{GameObj, World};
use std::collections::HashMap;

/// Where things go for one window size.
#[derive(Clone, Copy, Debug)]
pub struct Layout {
    pub w: f32,
    pub h: f32,
    /// HUD units (the AIR client's pixels) to screen pixels.
    pub s: f32,
}

/// The HUD's design height: the bar's parts, top and bottom, fit in it.
const HUD_H: f32 = 780.0;
/// The bar down the right: its width, and where its slot grids sit in it.
const COL_W: f32 = 200.0;
const GRID_X: f32 = 8.0;
/// Space between the bar's sections, and below the last.
const GAP: f32 = 4.0;
/// The top of the bar: the minimap, the bars, the menu button's row, the card.
const MAP_BOX: f32 = 200.0;
const BARS_H: f32 = 74.0;
const BURGER: f32 = 26.0;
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
const TAB_ICONS: [i32; 2] = [0x0500, 0x0c6c];

/// The nearby players list in the interact area: rows this far apart and this tall (the
/// characters are 16 tall, 18 with their outline), as many as fit under its title, the list
/// centred in the space from MEMBER_TOP down.
const MEMBER_PITCH: f32 = 20.0;
const MEMBER_ROW_H: f32 = 18.0;
const MEMBER_ROWS: usize = 4;
const MEMBER_TOP: f32 = 16.0;

/// The size of a grid of slots, in HUD units.
pub const fn grid_size(cols: u32, rows: u32) -> (f32, f32) {
    (
        2.0 * GRID_PAD.0 + cols as f32 * SLOT + (cols as f32 - 1.0) * SLOT_GAP,
        2.0 * GRID_PAD.1 + rows as f32 * SLOT + (rows as f32 - 1.0) * SLOT_GAP,
    )
}

const BAR4: (f32, f32) = grid_size(4, 1);
const GRID8: (f32, f32) = grid_size(4, 2);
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
        let (w, h) = (w.max(1) as f32, h.max(1) as f32);
        // The bar's parts fit the height, and the bar takes at most 30% of the width.
        let s = (h / HUD_H).min(w * 0.3 / COL_W).clamp(0.45, 4.0);
        Layout { w, h, s }
    }

    /// Width of the world's part of the window: all of it, under the HUD.
    pub fn view_w(&self) -> f32 {
        self.w
    }

    /// The bar's left edge.
    fn col_x(&self) -> f32 {
        (self.w - COL_W * self.s).round()
    }

    /// The whole bar down the right of the window.
    pub fn column(&self) -> [f32; 4] {
        let x = self.col_x();
        [x, 0.0, self.w - x, self.h]
    }

    /// A box in the bar, `y` HUD units below its top.
    fn col(&self, x: f32, y: f32, w: f32, h: f32) -> [f32; 4] {
        let s = self.s;
        [self.col_x() + x * s, (y * s).round(), w * s, h * s]
    }

    /// A box in the bar whose top is `up` HUD units above the screen's bottom.
    fn col_up(&self, x: f32, up: f32, w: f32, h: f32) -> [f32; 4] {
        let s = self.s;
        [self.col_x() + x * s, (self.h - up * s).round(), w * s, h * s]
    }

    /// The minimap's box, square in the top right corner.
    pub fn minimap_box(&self) -> [f32; 4] {
        self.col(0.0, 0.0, COL_W, MAP_BOX)
    }

    /// The experience, HP and MP bars' box, under the minimap.
    pub fn bars_box(&self) -> [f32; 4] {
        self.col(0.0, MAP_BOX, COL_W, BARS_H)
    }

    /// The character card: all of the bar between the bars and the Nexus button (at least its
    /// header, tabs and a few rows).
    pub fn card_box(&self) -> [f32; 4] {
        let top = self.col(0.0, MAP_BOX + BARS_H + GAP, COL_W, 0.0);
        let bottom = self.nexus_button()[1] - GAP * self.s;
        [top[0], top[1], top[2], (bottom - top[1]).max(CARD_MIN_H * self.s)]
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
        self.col_x()
    }

    /// The Nexus button, at the left over the equipment.
    pub fn nexus_button(&self) -> [f32; 4] {
        self.col_up(GRID_X, NEXUS_UP, NEXUS_W, BURGER)
    }

    /// The quest log's button, beside the Nexus button.
    /// The Quests button, beside the Nexus button; narrower in the vault, where the vault
    /// window's button takes the row's end.
    pub fn quests_button(&self, vault: bool, pass: bool) -> [f32; 4] {
        let w = GRID8.0 - NEXUS_W - SLOT_GAP - if vault { VAULT_W + SLOT_GAP } else { 0.0 } - if pass { PASS_W + SLOT_GAP } else { 0.0 };
        self.col_up(GRID_X + NEXUS_W + SLOT_GAP, NEXUS_UP, w, BURGER)
    }

    /// The Realm Pass's button, at the right of the Quests button (while a season runs).
    pub fn pass_button(&self, vault: bool) -> [f32; 4] {
        let right = GRID8.0 - if vault { VAULT_W + SLOT_GAP } else { 0.0 };
        self.col_up(GRID_X + right - PASS_W, NEXUS_UP, PASS_W, BURGER)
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

    /// The HUD's boxes: the bar.
    fn hud_boxes(&self) -> impl Iterator<Item = [f32; 4]> {
        std::iter::once(self.column())
    }

    /// Pixels per tile: the AIR client's 50, so a bigger window shows more of the world (as
    /// the AIR client does), times the player's zoom; only very tall windows (over 1440
    /// pixels, like 4K) draw it bigger, so it doesn't turn tiny.
    pub fn map_scale(&self, zoom: f32) -> f64 {
        50.0 * zoom as f64 * (self.h as f64 / 1440.0).max(1.0)
    }

    /// Where the player stands (`Camera`'s screen rects): centred across the world left of the
    /// bar (the world runs on under it, but that part is hidden), a little below the middle
    /// (`centered`) or three quarters of the way down, on a whole pixel so we're drawn on the
    /// same pixels every frame (`view::draw_object`).
    pub fn camera_point(&self, centered: bool) -> (f64, f64) {
        let down = if centered { 13.0 / 24.0 } else { 3.0 / 4.0 };
        ((self.col_x() as f64 / 2.0).round(), (self.h as f64 * down).round())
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
fn within(r: [f32; 4], s: f32, x: f32, y: f32, w: f32, h: f32) -> [f32; 4] {
    [r[0] + x * s, r[1] + y * s, w * s, h * s]
}

/// A glass box over the world, as the HUD's parts sit in.
pub fn hud_box(ui: &mut Ui, r: [f32; 4], s: f32) {
    styled_box(ui, r, s, (color::PANEL_TOP, color::PANEL_BOTTOM), 0.94);
}

/// The body of the HUD's groups.
const GROUP_FILL: u32 = 0x1A132C;

/// Parts of the HUD that touch, drawn as one piece: one body and one outline round the
/// outside, and the ember accent at the first part's top left. Parts that join should overlap
/// by a corner's radius, so no notch shows at the seam.
pub fn group(ui: &mut Ui, parts: &[[f32; 4]], s: f32) {
    let shaped: Vec<([f32; 4], bool)> = parts.iter().map(|r| (*r, false)).collect();
    group_shaped(ui, &shaped, s);
}

/// `group`, with some parts square (`true`) rather than rounded: the menu buttons' tabs.
pub fn group_shaped(ui: &mut Ui, parts: &[([f32; 4], bool)], s: f32) {
    let line = s.max(1.0);
    let radius = 6.0 * s;
    let round = |square: bool, extra: f32| if square { 0.0 } else { radius + extra };
    let grow = |r: [f32; 4], d: f32| [r[0] - d, r[1] - d, r[2] + 2.0 * d, r[3] + 2.0 * d];
    for (r, square) in parts {
        theme::shadow(ui.renderer, *r, round(*square, 0.0), 8.0 * s, 0.22);
    }
    for (r, square) in parts {
        theme::fill(ui.renderer, grow(*r, 2.0 * line), round(*square, 2.0 * line), 0x05030A, 0.8);
    }
    for (r, square) in parts {
        theme::fill(ui.renderer, grow(*r, line), round(*square, line), color::BORDER_HI, 1.0);
    }
    for (r, square) in parts {
        theme::fill(ui.renderer, *r, round(*square, 0.0), GROUP_FILL, 1.0);
    }
    if let Some((r, _)) = parts.first() {
        theme::fill(ui.renderer, [r[0] + radius, r[1] + line, r[2] - 2.0 * radius, line], 0.0, 0xFFFFFF, 0.06);
        let accent = (18.0 * s).min(r[2] / 3.0);
        theme::fill(ui.renderer, [r[0] + radius, r[1], accent, (2.0 * s).max(1.0)], s, color::ACCENT, 0.85);
    }
}

/// Fills in the rounding of a box's corner at the screen's top left, so it sits square there.
fn square_corner(ui: &mut Ui, rgb: u32, s: f32) {
    let radius = 6.0 * s;
    theme::fill(ui.renderer, [0.0, 0.0, radius, radius], 0.0, rgb, 1.0);
}

/// A thin line between two sections of a group: across (`w` long) or down (`h` long).
pub fn divider(ui: &mut Ui, x: f32, y: f32, w: f32, h: f32, s: f32) {
    let line = s.max(1.0);
    if w > 0.0 {
        theme::fill(ui.renderer, [x, (y - line / 2.0).round(), w, line], 0.0, 0x0A0714, 0.9);
        theme::fill(ui.renderer, [x, (y + line / 2.0).round(), w, line], 0.0, 0xFFFFFF, 0.05);
    } else {
        theme::fill(ui.renderer, [(x - line / 2.0).round(), y, line, h], 0.0, 0x0A0714, 0.9);
        theme::fill(ui.renderer, [(x + line / 2.0).round(), y, line, h], 0.0, 0xFFFFFF, 0.05);
    }
}

/// The HUD's box: a shadow, a dark outline round a light edge, the body shaded top to bottom,
/// a faint highlight along the top and a short ember accent at the top left.
pub fn styled_box(ui: &mut Ui, r: [f32; 4], s: f32, (top, bottom): (u32, u32), alpha: f32) {
    let line = s.max(1.0);
    let radius = 6.0 * s;
    theme::shadow(ui.renderer, r, radius, 8.0 * s, 0.35);
    theme::fill(ui.renderer, [r[0] - line, r[1] - line, r[2] + 2.0 * line, r[3] + 2.0 * line], radius + line, 0x05030A, 0.75);
    theme::frame(ui.renderer, r, radius, line, (color::BORDER_HI, 0.95), ((top, alpha), (bottom, alpha + 0.02)));
    theme::fill(ui.renderer, [r[0] + radius, r[1] + line, r[2] - 2.0 * radius, line], 0.0, 0xFFFFFF, 0.07);
    let accent = (18.0 * s).min(r[2] / 3.0);
    theme::fill(ui.renderer, [r[0] + radius, r[1], accent, (2.0 * s).max(1.0)], s, color::ACCENT, 0.85);
}

/// The menu button: three lines, brighter when hovered, in the accent when `open`.
pub fn burger_button(ui: &mut Ui, r: [f32; 4], open: bool, hover: bool, s: f32) {
    if hover || open {
        theme::fill(ui.renderer, r, 0.0, if hover { color::CHIP_HI } else { color::SECONDARY }, 0.8);
    }
    let line = if open { color::ACCENT_HI } else if hover { color::TEXT } else { color::TEXT_DIM };
    let (w, t) = (r[2] * 0.5, (2.0 * s).round().max(1.0));
    for i in -1..=1 {
        let y = (r[1] + r[3] / 2.0 + i as f32 * 5.5 * s - t / 2.0).round();
        theme::fill(ui.renderer, [r[0] + (r[2] - w) / 2.0, y, w, t], t / 2.0, line, 1.0);
    }
}

pub(crate) fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// What drawing the HUD needs.
pub struct Ui<'a> {
    pub renderer: &'a mut Renderer,
    pub sprites: &'a Sprites,
    pub data: &'a GameData,
    pub redrawer: &'a mut Redrawer,
    pub fonts: &'a Fonts,
    pub text: &'a mut Text,
}

impl Ui<'_> {
    pub(crate) fn rect(&mut self, x: f32, y: f32, w: f32, h: f32, rgb: u32, alpha: f32) {
        let white = self.renderer.white();
        self.renderer.sprite(white, Quad::rect(x, y, w, h), Tint::color(rgb, alpha));
    }



    /// Interface text: crisp, with a soft shadow rather than the world's heavy glow.
    pub(crate) fn label(&mut self, s: &str, x: f32, y: f32, size: f32, bold: bool, color: u32) {
        self.text.draw_ui(self.fonts, self.renderer, s, x, y, Style { size, bold, color });
    }

    /// `label`, faded to `alpha`.
    #[allow(clippy::too_many_arguments)]
    pub(crate) fn label_alpha(&mut self, s: &str, x: f32, y: f32, size: f32, bold: bool, color: u32, alpha: f32) {
        self.text.draw_ui_alpha(self.fonts, self.renderer, s, x, y, Style { size, bold, color }, alpha);
    }

    /// The size a line is drawn at to fit `width`: `size`, or smaller (to 70%) for a longer line,
    /// as a language's words may be.
    pub(crate) fn fit_size(&mut self, s: &str, width: f32, size: f32, bold: bool) -> f32 {
        let w = self.measure(s, size, bold);
        if w <= width || w <= 0.0 {
            return size;
        }
        (size * width / w).floor().max((size * 0.7).round())
    }

    /// `label`, smaller if it's wider than `width`; centred on the line's height still.
    #[allow(clippy::too_many_arguments)]
    pub(crate) fn label_fit(&mut self, s: &str, x: f32, y: f32, width: f32, size: f32, bold: bool, color: u32) {
        let fit = self.fit_size(s, width, size, bold);
        self.label(s, x, y + (size - fit) * 0.61, fit, bold, color);
    }

    /// See `Text::digit_middle`.
    pub(crate) fn digit_middle(&self, size: f32, bold: bool) -> f32 {
        self.text.digit_middle(self.fonts, size, bold)
    }

    pub(crate) fn measure(&mut self, s: &str, size: f32, bold: bool) -> f32 {
        self.text.measure(self.fonts, self.renderer, s, Style { size, bold, color: 0 })
    }

    /// `measure` for `label_smooth`, at any size.
    pub(crate) fn measure_smooth(&mut self, s: &str, size: f32, bold: bool) -> f32 {
        self.text.measure_smooth(self.fonts, self.renderer, s, size, bold)
    }

    /// `label_alpha` at any size and anywhere, drawn smoothly so it can move and shrink a
    /// fraction of a pixel at a time (`Text::draw_smooth`): text on the move.
    #[allow(clippy::too_many_arguments)]
    pub(crate) fn label_smooth(&mut self, s: &str, x: f32, y: f32, size: f32, bold: bool, color: u32, alpha: f32) {
        self.text.draw_smooth(self.fonts, self.renderer, s, x, y, Style { size, bold, color }, alpha);
    }

    /// Like `measure`, with emotes as pictures.
    pub(crate) fn measure_rich(&mut self, s: &str, size: f32) -> f32 {
        crate::emotes::measure(self.sprites, self.fonts, self.text, self.renderer, s, Style { size, bold: false, color: 0 })
    }

    /// Like `label`, with emotes as pictures.
    pub(crate) fn label_rich(&mut self, s: &str, x: f32, y: f32, size: f32, color: u32, now: i32) {
        crate::emotes::draw(self.sprites, self.fonts, self.text, self.renderer, s, x, y, Style { size, bold: false, color }, now);
    }

    pub(crate) fn src(&self, tex: &TextureData) -> Option<SrcRect> {
        match &tex.pick(0).main {
            TextureRef::Image { set, index } => self.sprites.tile_src(set, *index),
            TextureRef::Animated { set, index } => self.sprites.char_src(set, *index, 0, 0),
            _ => None,
        }
    }

    /// `getRedrawnTextureFromType(type, size, true)`, centred on (cx, cy) at `scale`.
    ///
    /// Redrawn at the size it shows (so pixel art stays sharp at any scale), and centred on
    /// the sprite itself: the canvas has room for the outline above and beside the sprite but
    /// hardly any below.
    pub(crate) fn item_icon(&mut self, item: i32, size: i32, cx: f32, cy: f32, scale: f32) {
        self.item_icon_faded(item, size, cx, cy, scale, 1.0);
    }

    /// `item_icon`, see-through (alpha 0-1).
    pub(crate) fn item_icon_faded(&mut self, item: i32, size: i32, cx: f32, cy: f32, scale: f32, alpha: f32) {
        // the atlas is premultiplied, so every channel fades
        let tint = if alpha >= 1.0 { Tint::NONE } else { Tint { mul: [alpha; 4], add: [0.0; 3] } };
        self.item_icon_tinted(item, size, cx, cy, scale, tint);
    }

    /// `item_icon` in a tint (the Collection's dark pieces, its kinds' outlines).
    pub(crate) fn item_icon_tinted(&mut self, item: i32, size: i32, cx: f32, cy: f32, scale: f32, tint: Tint) {
        let Some(desc) = self.data.objects.get(&(item as u16)) else { return };
        let Some(src) = self.src(&desc.texture) else { return };
        let size = if src.h == 16 { size / 2 } else { size };
        let size = ((size as f32 * scale).round() as i32).max(1);
        let dye = crate::redraw::item_dye(self.sprites, desc);
        let Some(icon) = self.redrawer.get(self.sprites, self.renderer, src, false, size, dye) else { return };
        let (w, h) = (icon.w as f32, icon.h as f32);
        let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
        self.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), tint);
    }

    /// A sheet's tile redrawn with its outline at `size` (100 = normal), centred on (cx, cy):
    /// padded below as much as above, so the tile itself is in the middle.
    pub(crate) fn tile_icon(&mut self, set: &str, index: u32, size: i32, cx: f32, cy: f32, scale: f32) {
        let Some(src) = self.sprites.tile_src(set, index) else { return };
        let size = if src.h == 16 { size / 2 } else { size };
        let size = ((size as f32 * scale).round() as i32).max(1);
        let Some(icon) = self.redrawer.get_padded(self.sprites, self.renderer, src, false, size, None, true) else { return };
        let (w, h) = (icon.w as f32, icon.h as f32);
        self.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0).round(), w, h), Tint::NONE);
    }

    /// A tile drawn as one flat colour (`greyColorFilter`), keeping its shape.
    fn silhouette(&mut self, set: &str, index: u32, x: f32, y: f32, side: f32, rgb: u32) {
        if let Some(rect) = self.sprites.tile(set, index) {
            let [r, g, b] = bsk_render::rgb_f32(rgb);
            // Colour multiplied to zero, then the flat colour added: the shape in one colour.
            self.renderer.sprite(rect, Quad::rect(x, y, side, side), Tint { mul: [0.0, 0.0, 0.0, 1.0], add: [r, g, b] });
        }
    }
}

/// `GraphicsUtil.drawCutEdgeRect`: a rectangle with the chosen corners (top left, top right,
/// bottom right, bottom left) cut off at 45°.
pub fn cut_rect(renderer: &mut Renderer, r: [f32; 4], cut: f32, cuts: [bool; 4], rgb: u32, alpha: f32) {
    let [x, y, w, h] = r;
    let mut pts: Vec<[f32; 2]> = Vec::with_capacity(8);
    let corners = [
        ([x, y + cut], [x + cut, y], [x, y]),
        ([x + w - cut, y], [x + w, y + cut], [x + w, y]),
        ([x + w, y + h - cut], [x + w - cut, y + h], [x + w, y + h]),
        ([x + cut, y + h], [x, y + h - cut], [x, y + h]),
    ];
    for (i, (a, b, c)) in corners.into_iter().enumerate() {
        if cuts[i] {
            pts.push(a);
            pts.push(b);
        } else {
            pts.push(c);
        }
    }
    let white = renderer.white();
    let tint = Tint::color(rgb, alpha);
    for k in 1..pts.len() - 1 {
        renderer.triangle(white, [pts[0], pts[k], pts[k + 1]], [[0.5, 0.5]; 3], tint);
    }
}

/// Minimap colours, worked out once per type (`GroundLibrary.getColor`,
/// `GameObject.getColor`: the `<Color>`, else the texture's most common colour).
#[derive(Default)]
pub struct MapColors {
    tiles: HashMap<u16, u32>,
    /// `tiles` by tile type (u32::MAX: not worked out yet).
    tile_fast: Vec<u32>,
    objects: HashMap<u16, u32>,
}

fn most_common_color(img: &image::RgbaImage) -> u32 {
    let mut counts: HashMap<u32, u32> = HashMap::new();
    for p in img.pixels() {
        if p[3] != 0 {
            *counts.entry(u32::from_be_bytes([p[3], p[0], p[1], p[2]])).or_default() += 1;
        }
    }
    // Ties go to the larger ARGB value, as BitmapUtil.mostCommonColor does.
    counts.into_iter().max_by_key(|&(c, n)| (n, c)).map_or(0, |(c, _)| c & 0xFF_FFFF)
}

impl MapColors {
    fn tile(&mut self, ui: &Ui, tile: u16) -> u32 {
        // Looked up for every minimap cell, every frame: by index once known.
        if self.tile_fast.is_empty() {
            self.tile_fast = vec![u32::MAX; 1 << 16];
        }
        let fast = self.tile_fast[tile as usize];
        if fast != u32::MAX {
            return fast;
        }
        let c = *self.tiles.entry(tile).or_insert_with(|| {
            let Some(g) = ui.data.grounds.get(&tile) else { return 0 };
            g.color.unwrap_or_else(|| ui.src(&g.texture).map_or(0, |r| most_common_color(&ui.sprites.pixels(r))))
        });
        self.tile_fast[tile as usize] = c & 0xFF_FFFF;
        c
    }

    fn object(&mut self, ui: &Ui, object_type: u16) -> u32 {
        *self.objects.entry(object_type).or_insert_with(|| {
            let Some(d) = ui.data.objects.get(&object_type) else { return 0 };
            // Walls show their top (Wall.getColor).
            let tex = if d.class.is_wall() { d.top.as_ref().unwrap_or(&d.texture) } else { &d.texture };
            d.color.unwrap_or_else(|| ui.src(tex).map_or(0, |r| most_common_color(&ui.sprites.pixels(r))))
        })
    }
}

/// Stat ids (`StatData`).
pub mod stat {
    pub const MAX_HP: u8 = 0;
    pub const HP: u8 = 1;
    /// What items add to the maximum HP and MP.
    pub const MAX_HP_BOOST: u8 = 46;
    pub const MAX_MP_BOOST: u8 = 47;
    pub const MAX_MP: u8 = 3;
    pub const MP: u8 = 4;
    pub const NEXT_LEVEL_EXP: u8 = 5;
    pub const EXP: u8 = 6;
    pub const LEVEL: u8 = 7;
    pub const INVENTORY_0: u8 = 8;
    pub const ATTACK: u8 = 20;
    pub const DEFENSE: u8 = 21;
    pub const SPEED: u8 = 22;
    pub const VITALITY: u8 = 26;
    pub const WISDOM: u8 = 27;
    pub const DEXTERITY: u8 = 28;
    pub const TEX1: u8 = 32;
    pub const TEX2: u8 = 33;
    pub const ATTACK_BOOST: u8 = 48;
    pub const DEFENSE_BOOST: u8 = 49;
    pub const SPEED_BOOST: u8 = 50;
    pub const VITALITY_BOOST: u8 = 51;
    pub const WISDOM_BOOST: u8 = 52;
    pub const DEXTERITY_BOOST: u8 = 53;
    pub const CURR_FAME: u8 = 57;
    pub const NEXT_CLASS_QUEST_FAME: u8 = 58;
    pub const HEALTH_POTION_STACK: u8 = 65;
    pub const MAGIC_POTION_STACK: u8 = 66;
    pub const BACKPACK_0: u8 = 67;
    pub const HAS_BACKPACK: u8 = 75;
    pub const TEXTURE: u8 = 76;
    /// The swap-out slots (slots 20-23).
    pub const SWAP_0: u8 = 144;
    /// How far each of a player's eight base stats is maxed, two bits a stat (HP first): 0 below
    /// the class's maximum, 1 at it, 2 past it, 3 all the Infernal potions' way past it. Anyone's,
    /// so the player card shows it; an older server doesn't send it.
    pub const STAT_TONES: u8 = 149;
    /// No stat (`StatDataType.None`).
    pub const NONE: u8 = 255;
}

/// The first swap-out slot: slots 20-23 hold an item ready for equipment slots 0-3.
pub const SWAP_FIRST: u8 = 20;

/// The stat holding inventory slot `slot` (0-11 the inventory, 12-19 the backpack, 20-23
/// the swap-out row).
pub fn slot_stat(slot: u8) -> u8 {
    match slot {
        0..=11 => stat::INVENTORY_0 + slot,
        12..=19 => stat::BACKPACK_0 + slot - 12,
        20..=23 => stat::SWAP_0 + slot - SWAP_FIRST,
        _ => stat::NONE,
    }
}

/// The stat holding inventory slot `slot`'s item data (its imprints): `INVDATA0`-`11`, then
/// `BACKPACKDATA0`-`7`. A bag's slots are 0-7.
pub fn slot_data_stat(slot: u8) -> u8 {
    match slot {
        0..=11 => 122 + slot,
        12..=19 => 134 + slot - 12,
        _ => stat::NONE,
    }
}

/// The imprints on the item in an object's slot.
/// The food in the pet stone in an object's slot (`petlevels::stone_xp`, from its slot's data).
/// With the sizes its pet was grown (`petlevels::stone_grown`) and how it's tuned
/// (`petlevels::stone_tune`).
pub fn pet_xp(data: &GameData, o: &GameObj, slot: u8, item: i32) -> PetStone {
    let json = o.stat_str(slot_data_stat(slot)).unwrap_or("");
    (crate::petlevels::stone_xp(data, item, json), crate::petlevels::stone_grown(json), crate::petlevels::stone_tune(json))
}

/// A pet stone's pet: the food it has eaten, the sizes it was grown and how it's tuned.
pub type PetStone = (i32, i32, [i32; 3]);

/// A pet size's name, as players read it.
pub fn pet_size_name(size: &str) -> &str {
    match size {
        "Tiny" => tr("Tiny"),
        "Small" => tr("Small"),
        "Medium" => tr("Medium"),
        "Large" => tr("Large"),
        "Huge" => tr("Huge"),
        _ => size,
    }
}

pub fn slot_imprints(o: &GameObj, slot: u8) -> [u32; 4] {
    bsk_data::imprint::parse(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// The corruption of the item in a slot (`bsk_data::imprint::corruption`).
pub fn slot_corruption(o: &GameObj, slot: u8) -> [i32; 4] {
    bsk_data::imprint::corruption(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// Whether the staff in a slot shoots reversed (`bsk_data::imprint::reversed`).
pub fn slot_reversed(o: &GameObj, slot: u8) -> bool {
    bsk_data::imprint::reversed(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// The doses left on the item in a slot, from its data (`ItemData.Doses`): only an item of many
/// doses with no next one (the super elixirs) counts them there, and only once it's been used.
pub fn slot_doses(o: &GameObj, slot: u8) -> Option<i32> {
    crate::petlevels::data_int(o.stat_str(slot_data_stat(slot)).unwrap_or(""), "Doses")
}

/// The health and magic potions kept in stacks (`PotionInventoryModel`): item, slot id.
pub const POTIONS: [(i32, u8); 2] = [(2594, 254), (2595, 255)];

/// The most potions a stack holds.
pub const MAX_STACKED: i32 = 10;

/// The minimap's ground where nothing is known.
const MINIMAP_FILL: u32 = 0x1B1B1B;

/// What a slot holds.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SlotKind {
    /// One of the four equipment slots, with the class's slot type.
    Equip(i32),
    /// Inventory or backpack, with its number key (1-8).
    Inventory(u8),
    /// A bag's.
    Container,
    /// A potion stack (F, V), holding `count`.
    Potion(i32),
    /// For sale (tooltips only): no hints about using it.
    Shop,
}

/// One slot on the panel.
#[derive(Clone, Copy, Debug)]
pub struct Slot {
    pub owner: i32,
    pub index: u8,
    pub item: i32,
    pub kind: SlotKind,
    /// The item's imprints (`bsk_data::imprint`), by kind: 0 for none.
    pub imprints: [u32; 4],
    /// Its corruption (damage, range, rate of fire, stats; `bsk_data::imprint::corruption`), and
    /// whether a staff's shots are reversed.
    pub corruption: [i32; 4],
    pub reversed: bool,
    /// The doses an item of many doses with no next one (the super elixirs) has left, from its
    /// data (`ItemData.Doses`); none while it's full or for any other item.
    pub doses: Option<i32>,
    rect: [f32; 4],
}

impl Slot {
    /// Where the slot is drawn.
    pub fn rect(&self) -> [f32; 4] {
        self.rect
    }

    pub fn is(&self, other: &Slot) -> bool {
        self.owner == other.owner && self.index == other.index
    }
}

/// `Slot` types (`SlotType` in item XML).
pub fn slot_type_name(t: i32) -> &'static str {
    match t {
        0 => tr("Any"),
        1 => tr("Sword"),
        2 => tr("Dagger"),
        3 => tr("Bow"),
        4 => tr("Tome"),
        5 => tr("Shield"),
        6 => tr("Leather Armor"),
        7 => tr("Armor"),
        8 => tr("Wand"),
        9 => tr("Accessory"),
        10 => tr("Potion"),
        11 => tr("Spell"),
        12 => tr("Holy Seal"),
        13 => tr("Cloak"),
        14 => tr("Robe"),
        15 => tr("Quiver"),
        16 => tr("Helm"),
        17 => tr("Staff"),
        18 => tr("Poison"),
        19 => tr("Skull"),
        20 => tr("Trap"),
        21 => tr("Orb"),
        22 => tr("Prism"),
        23 => tr("Scepter"),
        24 => tr("Shuriken"),
        _ => tr("Item"),
    }
}

/// `Slot.drawBackground`: the silhouette an empty equipment slot shows.
fn slot_type_icon(t: i32) -> Option<(&'static str, u32)> {
    Some(match t {
        1 => ("lofiObj5", 48),
        2 => ("lofiObj5", 96),
        3 => ("lofiObj5", 80),
        4 => ("lofiObj6", 80),
        5 => ("lofiObj6", 112),
        6 => ("lofiObj5", 0),
        7 => ("lofiObj5", 32),
        8 => ("lofiObj5", 64),
        9 => ("lofiObj", 44),
        11 => ("lofiObj6", 64),
        12 => ("lofiObj6", 160),
        13 => ("lofiObj6", 32),
        14 => ("lofiObj5", 16),
        15 => ("lofiObj6", 48),
        16 => ("lofiObj6", 96),
        17 => ("lofiObj5", 112),
        18 => ("lofiObj6", 128),
        19 => ("lofiObj6", 0),
        20 => ("lofiObj6", 16),
        21 => ("lofiObj6", 144),
        22 => ("lofiObj6", 176),
        23 => ("lofiObj6", 192),
        _ => return None,
    })
}

/// The class's `<SlotTypes>` (the first four are the equipment slots).
pub fn class_slot_types(class: Option<&ObjectDesc>) -> Vec<i32> {
    class
        .and_then(|c| c.xml.text_of("SlotTypes"))
        .map(|s| s.split(',').map(|t| t.trim().parse().unwrap_or(0)).collect())
        .unwrap_or_default()
}

/// An item's `<SlotType>`.
pub fn item_slot_type(data: &GameData, item: i32) -> i32 {
    data.objects.get(&(item as u16)).map_or(0, |d| d.xml.int("SlotType", 0))
}

/// Whether a slot of kind `kind` can take `item` (`canHoldItem`): equipment only its type.
pub fn can_hold(data: &GameData, kind: SlotKind, item: i32) -> bool {
    match kind {
        _ if item <= 0 => true,
        SlotKind::Equip(t) => t == 0 || item_slot_type(data, item) == t,
        SlotKind::Potion(_) | SlotKind::Shop => false,
        _ => true,
    }
}

/// The inventory page showing.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Page {
    #[default]
    Inventory,
    Backpack,
}

/// What can be clicked that isn't a slot.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Button {
    Nexus,
    /// The Records page's Death fame: open or close its breakdown.
    DeathFame,
    /// Open the quest log.
    Quests,
    /// Open the Realm Pass.
    Pass,
    /// Open the vault window.
    Vault,
    Page(Page),
    /// Enter the portal.
    Enter(i32),
    /// Buy from the shop.
    Buy(i32),
    /// Buy it with gold instead (a closed vault chest, sold for fame or gold).
    BuyGold(i32),
    /// The NPC's button (open its window, or go to the character list).
    Npc(crate::npc::NpcKind),
    /// A nearby player in the party list: opens the player menu.
    Member(i32),
    /// An option of the player menu, for that player.
    Menu(MenuOpt, i32),
    /// The minimap's zoom: in (-1) or out (+1).
    Zoom(i32),
    /// The card's tab: 0 the stats, 1 the fame records.
    CardTab(usize),
    /// Open or close the boss history; show (or hide) who hit one of its bosses.
    History,
    HistoryBoss(usize),
    /// Answer the invitation.
    InviteYes,
    InviteNo,
    /// One of our items in the trade window; Accept; Cancel.
    TradeSlot(usize),
    TradeAccept,
    TradeCancel,
    /// The Arena's votes: start the next wave; combine this many waves into the next fight.
    ArenaNext,
    ArenaPick(u8),
    /// Answer the visit request in the corner.
    VisitYes,
    VisitNo,
    /// The Crucible's warning: go through its portal after all, or not.
    CrucibleClimb(i32),
    CrucibleNotNow,
}

/// `PlayerMenu`'s options.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum MenuOpt {
    Teleport,
    GuildInvite,
    Lock,
    Unlock,
    Whisper,
    Trade,
    Party,
    Ignore,
    /// Ignore, clicked once: a second click ignores them.
    ConfirmIgnore,
    Unignore,
}

impl MenuOpt {
    fn label(self) -> &'static str {
        match self {
            MenuOpt::Teleport => tr("Teleport"),
            MenuOpt::GuildInvite => tr("Invite to guild"),
            MenuOpt::Lock => tr("Lock"),
            MenuOpt::Unlock => tr("Unlock"),
            MenuOpt::Whisper => tr("Whisper"),
            MenuOpt::Trade => tr("Trade"),
            MenuOpt::Party => tr("Invite to party"),
            MenuOpt::Ignore => tr("Ignore"),
            MenuOpt::ConfirmIgnore => tr("Confirm ignore"),
            MenuOpt::Unignore => tr("Unignore"),
        }
    }
}

/// What the social parts of the HUD need from the game.
pub struct Social<'a> {
    pub trade: Option<&'a crate::game::Trade>,
    pub invite: Option<&'a crate::game::Invite>,
    pub locked: &'a std::collections::HashSet<String>,
    pub ignored: &'a std::collections::HashSet<String>,
    pub now: i32,
    /// The bosses we hit lately (the history at the top left).
    pub history: &'a [crate::game::BossFight],
    /// The character's fame records (`Game::fame_stats`).
    pub fame: &'a HashMap<u8, i32>,
    /// The pet out, as the Pen Keeper last told it (`Game::pet_out`), for the card's pet page.
    pub pet: Option<&'a bsk_proto::PetPen>,
    /// The Arena's votes, in the Arena (`Game::arena_votes`).
    pub arena_votes: Option<&'a bsk_proto::ArenaVotes>,
    /// What the Arena's next fight will be, shown in its vote box (`Game::arena_next`).
    pub arena_next: Option<&'a bsk_proto::ArenaRound>,
    /// Someone's /visit waiting for our answer (`Game::visit`).
    pub visit: Option<&'a crate::game::VisitAsk>,
    /// The Crucible Portal whose warning is up (`Game::crucible_ask`).
    pub crucible_ask: Option<i32>,
    /// What our death would pay now (`Game::death_fame`), for the Records page.
    pub death_fame: Option<&'a bsk_proto::DeathFame>,
}

/// A player's account id (`ACCOUNT_ID_STAT`), as the account lists hold it.
fn account_id(o: &GameObj) -> Option<String> {
    o.stat_str(38).map(str::to_owned).or_else(|| o.stat_int(38).map(|v| v.to_string()))
}

/// An ignored player's name in the nearby list.
pub const IGNORED_COLOR: u32 = color::DANGER;
/// A locked player's name in the nearby list.
pub const LOCKED_COLOR: u32 = 0xFFD24A;

/// A nearby player's name colour in the list: red when ignored, gold when locked, else as over
/// their head (`view.rs`: party, then guild), then the name colour they show in chat, then the
/// chosen name's yellow.
fn member_color(o: &GameObj, me: Option<&GameObj>, account: Option<String>, social: &Social) -> u32 {
    if account.as_ref().is_some_and(|a| social.ignored.contains(a)) {
        return IGNORED_COLOR;
    }
    if account.as_ref().is_some_and(|a| social.locked.contains(a)) {
        return LOCKED_COLOR;
    }
    let my_party = me.and_then(|m| m.stat_int(121)).filter(|&p| p > 0);
    let my_guild = me.and_then(|m| m.stat_str(62)).filter(|g| !g.is_empty());
    if my_party.is_some() && o.stat_int(121) == my_party {
        0xFFC0CB
    } else if my_guild.is_some() && o.stat_str(62) == my_guild {
        0xA6FF5D
    } else if let Some(c) = o.stat_int(114).map(|c| c as u32 & 0xFF_FFFF).filter(|&c| c != 0 && c != 0x12_3456) {
        c
    } else if o.stat_int(56).unwrap_or(0) != 0 {
        0xFCDF00
    } else {
        color::TEXT
    }
}

/// `Party.update`: up to six other players within 50 tiles, locked ones first, then nearest.
fn party_members<'a>(world: &'a World, data: &GameData, locked: &std::collections::HashSet<String>) -> Vec<&'a GameObj> {
    let Some(me) = world.player() else { return Vec::new() };
    let mut players: Vec<(bool, f64, &GameObj)> = world
        .objects
        .values()
        .filter(|o| o.id != me.id && data.objects.get(&o.object_type).is_some_and(|d| d.player))
        .map(|o| {
            let starred = account_id(o).is_some_and(|a| locked.contains(&a));
            (starred, (o.x - me.x).hypot(o.y - me.y), o)
        })
        .filter(|(starred, dist, _)| *starred || *dist <= 50.0)
        .collect();
    players.sort_by(|a, b| b.0.cmp(&a.0).then(a.1.total_cmp(&b.1)));
    players.into_iter().take(6).map(|(_, _, o)| o).collect()
}

/// The thing beside us the interact area shows (`InteractPanel`): a bag or a portal.
#[derive(Clone, Debug)]
pub struct Interact {
    pub id: i32,
    pub name: String,
    pub kind: InteractKind,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum InteractKind {
    Container,
    Portal,
    /// `SellableObject` (merchants, guild merchants, closed vault chests): what it sells (-1
    /// when it sells itself), the price and currency (0 gold, 1 fame, 2 guild fame), the rank
    /// it needs, and its price in gold besides (a closed vault chest; 0 for none).
    Shop { item: i32, price: i32, currency: i32, rank_req: i32, gold_price: i32 },
    /// An NPC with a panel (the Armoire, the guild register...), the rank it asks for, and the
    /// price it sends (the Guild Register's, 0 during a free guilds event).
    Npc { kind: crate::npc::NpcKind, rank_req: i32, price: Option<i32> },
}

/// Merchandise stats (`StatData`).
pub mod merch {
    pub const TYPE: u8 = 34;
    pub const PRICE: u8 = 36;
    pub const CURRENCY: u8 = 40;
    pub const COUNT: u8 = 42;
    pub const MINS_LEFT: u8 = 43;
    pub const DISCOUNT: u8 = 44;
    pub const RANK_REQ: u8 = 45;
    /// A closed vault chest's price in gold, beside its fame price.
    pub const GOLD_PRICE: u8 = 221;
}

/// How near the Divine Forge (or the Enchanter) its window can be opened, in tiles (the server
/// allows 5).
pub const FORGE_REACH: f64 = 3.0;

/// Whether objects of this description are sold where they stand.
pub fn is_shop(d: &ObjectDesc) -> bool {
    d.class == ObjectClass::Merchant || matches!(&d.class, ObjectClass::Other(c) if c == "GuildMerchant" || c == "ClosedVaultChest")
}

/// `GameSprite.updateNearestInteractive`: the closest bag, portal or shop within a tile (the
/// Divine Forge, four tiles wide, within `FORGE_REACH`).
pub fn interact_target(world: &World, data: &GameData) -> Option<Interact> {
    let me = world.player()?;
    world
        .objects
        .values()
        .filter_map(|o| {
            let d = data.objects.get(&o.object_type)?;
            let kind = if matches!(d.class, ObjectClass::Container | ObjectClass::OneWayContainer) {
                InteractKind::Container
            } else if matches!(d.class, ObjectClass::Portal | ObjectClass::GuildHallPortal) {
                InteractKind::Portal
            } else if is_shop(d) {
                let stat = |id: u8| o.stat_int(id).unwrap_or(0);
                let item = if d.class == ObjectClass::Merchant { o.stat_int(merch::TYPE).unwrap_or(-1) } else { -1 };
                InteractKind::Shop {
                    item,
                    price: stat(merch::PRICE),
                    currency: stat(merch::CURRENCY),
                    rank_req: stat(merch::RANK_REQ),
                    gold_price: stat(merch::GOLD_PRICE),
                }
            } else if let Some(kind) = match &d.class {
                ObjectClass::Other(c) => crate::npc::NpcKind::of_class(c),
                _ => None,
            } {
                InteractKind::Npc { kind, rank_req: o.stat_int(merch::RANK_REQ).unwrap_or(0), price: o.stat_int(merch::PRICE) }
            } else {
                return None;
            };
            // only on our floor (stacked floors)
            if !world.on_my_floor(o) {
                return None;
            }
            let dist = (o.x - me.x).hypot(o.y - me.y);
            let big = matches!(kind, InteractKind::Npc { kind: crate::npc::NpcKind::Forge | crate::npc::NpcKind::Enchanter | crate::npc::NpcKind::ChampionsBoard, .. });
            // the statues fill their squares: reach them from beside
            let statue = matches!(kind, InteractKind::Npc { kind: crate::npc::NpcKind::ChampionStatue, .. });
            // a portal sunk into the floor is entered from anywhere on it
            let reach = if big { FORGE_REACH } else if statue { 1.6 } else { (d.ground_size / 2.0 * 0.9).max(1.0) };
            (dist < reach).then_some((dist, o, d, kind))
        })
        .min_by(|a, b| a.0.total_cmp(&b.0))
        .map(|(_, o, d, kind)| Interact {
            id: o.id,
            // Bags and shops by their type's name (or the item's), portals by their name.
            name: match kind {
                // Bags by kind: "Loot Bag", not "Loot Bag 0" (the tier the id carries).
                InteractKind::Container => d.display_id.trim_end_matches(|c: char| c.is_ascii_digit()).trim_end().to_owned(),
                InteractKind::Npc { .. } => d.display_id.clone(),
                InteractKind::Shop { item, .. } if item > 0 => {
                    data.objects.get(&(item as u16)).map_or_else(|| d.display_id.clone(), |i| i.display_id.clone())
                }
                InteractKind::Shop { .. } => d.display_id.clone(),
                InteractKind::Portal => o.name().map(str::to_owned).unwrap_or_else(|| d.display_id.clone()),
            },
            kind,
        })
}

/// A price as text: "120 gold".
pub fn price_text(price: i32, currency: i32) -> String {
    match currency {
        1 => tn!(price, "{n} fame|{n} fame"),
        2 => tn!(price, "{n} guild fame|{n} guild fame"),
        _ => tn!(price, "{n} gold|{n} gold"),
    }
}

/// HUD state kept between frames.
#[derive(Default)]
pub struct HudState {
    pub page: Page,
    /// A slot pressed but not yet dragged, and where the press was.
    press: Option<(Slot, (f64, f64))>,
    /// The slot whose item is being dragged.
    pub drag: Option<Slot>,
    /// The last click on a slot, for double clicks.
    last_click: Option<(i32, u8, i32)>,
    /// The player menu: for whom, and where it opened.
    menu: Option<(i32, (f32, f32))>,
    /// Ignore was clicked in the player menu for this player: the option now asks to confirm.
    ignore_asked: Option<i32>,
    /// A player's card kept open by a right-click, so their gear can be looked over: whose, and
    /// where it was opened.
    pinned: Option<(i32, (f64, f64))>,
    /// Which of the minimap's zoom levels (`MiniMap.zoomIndex`): 0 is the closest.
    pub minimap_zoom: usize,
    /// The key bound to the Nexus, for its button.
    pub nexus_key: String,
    /// The key bound to the quest log, and how many of its rewards wait, for its button.
    pub quests_key: String,
    pub quests_ready: usize,
    /// The Realm Pass while a season runs (its tier, what waits), and its key.
    pub pass: Option<crate::pass::HudPass>,
    pub pass_key: String,
    /// We're in a vault: the vault window's button shows.
    pub in_vault: bool,
    /// The key bound to Interact, for the portal's Enter button.
    pub interact_key: String,
    /// The key that switches between the inventory and the backpack, shown on their tabs.
    pub tabs_key: String,
    /// The keys bound to the health and magic potions, for their stacks.
    pub potion_keys: [String; 2],
    /// The boss history is open, and which boss in it shows everyone who hit it; how far down the
    /// top left its button sat when last drawn (under the boss and the realm's events).
    pub history_open: bool,
    pub history_y: f32,
    pub history_pick: Option<usize>,
    /// The character card's tab: 0 the stats, 1 the fame records, 2 the pet (`CARD_PET`).
    pub card_tab: usize,
    /// The Records' Death fame breakdown is open (`draw_death_fame`).
    pub death_fame_open: bool,
    /// What the interact area shows (its object's id) and since when (`see_interact`).
    interact_seen: Option<(i32, i32)>,
}

impl HudState {
    /// Note what the interact area shows this frame, so its buttons wait until it has shown
    /// for a moment (`INTERACT_SETTLE_MS`).
    pub fn see_interact(&mut self, id: Option<i32>, now: i32) {
        if id != self.interact_seen.map(|(seen, _)| seen) {
            self.interact_seen = id.map(|id| (id, now));
        }
    }

    /// The interact area has shown this object long enough for its buttons to be clicked.
    fn interact_settled(&self, id: i32, now: i32) -> bool {
        self.interact_seen.is_some_and(|(seen, since)| seen == id && now - since >= INTERACT_SETTLE_MS)
    }
}

/// The minimap's design size (HUD units).
const MINIMAP_SIDE: f32 = MAP_BOX;

/// `MiniMap.zoomLevels`: pixels a tile, halving from 4 until the whole map nearly fits.
pub fn minimap_levels(world: &World) -> Vec<f32> {
    let min = (MINIMAP_SIDE / world.width.max(1) as f32).max(MINIMAP_SIDE / world.height.max(1) as f32);
    let mut levels = Vec::new();
    let mut z = 4.0;
    while z > min && levels.len() < 8 {
        levels.push(z);
        z /= 2.0;
    }
    levels.push(min.min(4.0));
    levels
}

/// Where the minimap shows the world this frame.
#[derive(Clone, Copy, Debug)]
pub struct MiniView {
    pub rect: [f32; 4],
    /// Screen pixels a tile.
    pub zoom: f32,
    /// The world point at the centre.
    pub cx: f64,
    pub cy: f64,
}

impl MiniView {
    pub fn new(lay: &Layout, world: &World, me: &GameObj, zoom_index: usize) -> Self {
        let r = lay.minimap_box();
        let inset = (MAP_BOX - MINIMAP_SIDE) / 2.0 * lay.s;
        let (x0, y0) = (r[0] + inset, r[1] + inset);
        let side = MINIMAP_SIDE * lay.s;
        let levels = minimap_levels(world);
        let level = levels[zoom_index.min(levels.len() - 1)];
        // Keep the map's edge from leaving a gap: the view stops at the map's sides.
        let span = (MINIMAP_SIDE / level) as f64;
        let clamp = |c: f64, size: i32| if size as f64 <= span { size as f64 / 2.0 } else { c.clamp(span / 2.0, size as f64 - span / 2.0) };
        MiniView { rect: [x0, y0, side, side], zoom: level * lay.s, cx: clamp(me.x, world.width), cy: clamp(me.y, world.height) }
    }

    pub fn to_map(self, x: f64, y: f64) -> (f32, f32) {
        let [x0, y0, side, _] = self.rect;
        (x0 + side / 2.0 + ((x - self.cx) as f32) * self.zoom, y0 + side / 2.0 + ((y - self.cy) as f32) * self.zoom)
    }

    /// The world point a point on the minimap shows (`to_map` backwards).
    pub fn from_map(self, px: f32, py: f32) -> (f64, f64) {
        let [x0, y0, side, _] = self.rect;
        (self.cx + ((px - x0 - side / 2.0) / self.zoom) as f64, self.cy + ((py - y0 - side / 2.0) / self.zoom) as f64)
    }
}

/// What the player did on the HUD.
#[derive(Clone, Copy, Debug)]
pub enum Action {
    Swap(Slot, Slot),
    /// Double click: equip it, or use it (`equipOrUseInventory`); from a bag, take it.
    EquipOrUse(Slot),
    /// Shift-click: use it.
    Use(Slot),
    /// Dragged onto the world.
    Drop(Slot),
    /// Dragged from a bag onto the panel: into the first free slot.
    Take(Slot),
    /// A health or magic potion into its stack (`addToPotionStack`).
    Stack(Slot),
    Button(Button),
}

/// Everything clickable on the panel this frame.
pub struct Panel {
    pub slots: Vec<Slot>,
    buttons: Vec<(Button, [f32; 4])>,
    pub interact: Option<Interact>,
    has_backpack: bool,
    /// A shop's merchandise icon (for its tooltip), and the item.
    shop_icon: Option<([f32; 4], i32)>,
    /// The trade window and the player menu, when up (clicks inside them stay there).
    trade_rect: Option<[f32; 4]>,
    menu_rect: Option<[f32; 4]>,
    /// The player card kept open (`HudState::pinned`): whose, and where it is.
    pinned: Option<(i32, [f32; 4])>,
    /// The nearby players listed (id, name, level, the name's colour), and the invitation shown.
    members: Vec<(i32, String, i32, u32)>,
    /// Other players on the minimap: id, name, where.
    minimap_players: Vec<(i32, String, (f32, f32))>,
    minimap: Option<MiniView>,
    /// The boss history's button and list, when they show.
    history: Vec<[f32; 4]>,
}

const DOUBLE_CLICK_MS: i32 = 350;

/// How long the interact area shows a portal, shop or NPC before its button can be clicked.
/// The area changes under the mouse (a bag emptied by drinking from it goes, and the portal
/// under it shows instead), and a click meant for the bag mustn't press the button that
/// takes its place: longer than a double click.
const INTERACT_SETTLE_MS: i32 = 500;

impl Panel {
    /// Where the minimap shows the world this frame (the realm's events are marked on it).
    pub fn minimap(&self) -> Option<MiniView> {
        self.minimap
    }

    pub fn new(lay: &Layout, world: &World, data: &GameData, state: &HudState, social: &Social) -> Self {
        let page = state.page;
        let mut panel = Panel {
            slots: Vec::new(),
            buttons: Vec::new(),
            interact: None,
            has_backpack: false,
            shop_icon: None,
            trade_rect: None,
            menu_rect: None,
            pinned: None,
            members: Vec::new(),
            minimap_players: Vec::new(),
            minimap: None,
            history: Vec::new(),
        };
        let Some(me) = world.player() else { return panel };
        let item = |o: &GameObj, slot: u8| o.stat_int(slot_stat(slot)).unwrap_or(-1);
        let s = lay.s;
        let types = class_slot_types(data.objects.get(&me.object_type));
        let equip = lay.equip_box();
        for i in 0..4u8 {
            let t = types.get(i as usize).copied().unwrap_or(0);
            panel.slots.push(Slot {
                owner: me.id,
                index: i,
                item: item(me, i),
                kind: SlotKind::Equip(t),
                imprints: slot_imprints(me, i),
                corruption: slot_corruption(me, i),
                reversed: slot_reversed(me, i),
                doses: slot_doses(me, i),
                rect: grid_slot(equip, s, 4, i as u32),
            });
        }
        panel.has_backpack = me.stat_int(stat::HAS_BACKPACK).unwrap_or(0) != 0;
        let page = if panel.has_backpack { page } else { Page::Inventory };
        let first = if page == Page::Backpack { 12 } else { 4 };
        for i in 0..8u8 {
            panel.slots.push(Slot {
                owner: me.id,
                index: first + i,
                item: item(me, first + i),
                kind: SlotKind::Inventory(i + 1),
                imprints: slot_imprints(me, first + i),
                corruption: slot_corruption(me, first + i),
                reversed: slot_reversed(me, first + i),
                doses: slot_doses(me, first + i),
                rect: grid_slot(lay.inventory_box(), s, 4, i as u32),
            });
        }
        // The tabs always show; the backpack's does nothing until there is one.
        panel.buttons.push((Button::Page(Page::Inventory), lay.tab(0)));
        panel.buttons.push((Button::Page(Page::Backpack), lay.tab(1)));
        for (k, (potion, slot_id)) in POTIONS.iter().enumerate() {
            let count = me.stat_int(if k == 0 { stat::HEALTH_POTION_STACK } else { stat::MAGIC_POTION_STACK }).unwrap_or(0);
            panel.slots.push(Slot {
                owner: me.id,
                index: *slot_id,
                item: *potion,
                kind: SlotKind::Potion(count),
                imprints: [0; 4],
                corruption: [0; 4],
                reversed: false,
                doses: None,
                rect: grid_slot(lay.potion_box(), s, 2, k as u32),
            });
        }
        panel.buttons.push((Button::Nexus, lay.nexus_button()));
        panel.buttons.push((Button::Quests, lay.quests_button(state.in_vault, state.pass.is_some())));
        if state.pass.is_some() {
            panel.buttons.push((Button::Pass, lay.pass_button(state.in_vault)));
        }
        if state.in_vault {
            panel.buttons.push((Button::Vault, lay.vault_button()));
        }
        // The boss history's button, under whatever else is at the top left (where it was drawn).
        {
            let hl = history_layout(lay, social.history, state, state.history_y);
            panel.history = hl.areas();
            panel.buttons.extend(hl.buttons);
        }
        // The Arena's votes under its wave box, while they're open (the box counts as the HUD's,
        // as the boss history does, so clicks on it don't shoot).
        if let Some(v) = social.arena_votes.filter(|v| v.open) {
            let al = arena_vote_layout(lay, v, social.arena_next.is_some());
            panel.history.push(al.frame);
            if !v.starting {
                panel.buttons.push((Button::ArenaNext, al.next));
            }
            for (k, r) in al.picks {
                if k <= v.max_combine {
                    panel.buttons.push((Button::ArenaPick(k), r));
                }
            }
        }
        // The Crucible's warning in the middle, its box the HUD's too.
        if let Some(id) = social.crucible_ask {
            let (frame, climb, not_now) = crate::crucible::ask_layout(lay);
            panel.history.push(frame);
            panel.buttons.push((Button::CrucibleClimb(id), climb));
            panel.buttons.push((Button::CrucibleNotNow, not_now));
        }
        // The visit request in the corner: its box counts as the HUD's, so clicks on it never shoot.
        if social.visit.is_some() {
            let vl = visit_layout(lay);
            panel.history.push(vl.frame);
            panel.buttons.push((Button::VisitYes, vl.yes));
            panel.buttons.push((Button::VisitNo, vl.no));
        }
        for i in 0..CARD_TABS {
            panel.buttons.push((Button::CardTab(i), lay.card_tab(i)));
        }
        if state.card_tab == CARD_RECORDS {
            panel.buttons.push((Button::DeathFame, lay.death_fame_button()));
            // the breakdown counts as the HUD's, so clicks on it never shoot
            if state.death_fame_open {
                panel.history.push(lay.death_fame_panel());
            }
        }
        // The minimap: zoom buttons in its corner, and the players on it.
        let mini = MiniView::new(lay, world, me, state.minimap_zoom);
        panel.minimap = Some(mini);
        let mb = lay.minimap_box();
        panel.buttons.push((Button::Zoom(-1), within(mb, s, 171.0, 11.0, 18.0, 18.0)));
        panel.buttons.push((Button::Zoom(1), within(mb, s, 171.0, 31.0, 18.0, 18.0)));
        for o in world.objects.values() {
            if o.id == me.id || !data.objects.get(&o.object_type).is_some_and(|d| d.player) {
                continue;
            }
            let (px, py) = mini.to_map(o.x, o.y);
            if inside(mini.rect, (px as f64, py as f64)) {
                panel.minimap_players.push((o.id, o.name().unwrap_or("?").to_owned(), (px, py)));
            }
        }
        // InteractPanel: a bag's eight slots, or a portal's Enter button, in its box.
        let ib = lay.interact_box();
        let ia = |x: f32, y: f32, w: f32, h: f32| within(ib, s, x, y, w, h);
        panel.interact = interact_target(world, data);
        if let Some(target) = &panel.interact {
            if target.kind == InteractKind::Container {
                if let Some(bag) = world.objects.get(&target.id) {
                    for i in 0..8u8 {
                        panel.slots.push(Slot {
                            owner: bag.id,
                            index: i,
                            item: item(bag, i),
                            kind: SlotKind::Container,
                            imprints: slot_imprints(bag, i),
                            corruption: slot_corruption(bag, i),
                            reversed: slot_reversed(bag, i),
                            doses: slot_doses(bag, i),
                            rect: grid_slot(ib, s, 4, i as u32),
                        });
                    }
                }
            } else if target.kind == InteractKind::Portal {
                panel.buttons.push((Button::Enter(target.id), ia(32.0, 42.0, 120.0, 34.0)));
            } else if let InteractKind::Npc { kind, rank_req, price } = target.kind {
                if crate::npc::interact_text(kind, me, rank_req, price).1.is_some() {
                    panel.buttons.push((Button::Npc(kind), ia(8.0, 52.0, 168.0, 34.0)));
                }
            } else {
                if let InteractKind::Shop { gold_price: 1.., .. } = target.kind {
                    // for fame or for gold, one above the other
                    panel.buttons.push((Button::Buy(target.id), ia(60.0, 32.0, 116.0, 27.0)));
                    panel.buttons.push((Button::BuyGold(target.id), ia(60.0, 63.0, 116.0, 27.0)));
                } else {
                    panel.buttons.push((Button::Buy(target.id), ia(60.0, 48.0, 116.0, 32.0)));
                }
                if let InteractKind::Shop { item, .. } = target.kind {
                    panel.shop_icon = Some((ia(8.0, 30.0, 46.0, 46.0), item));
                }
            }
        } else if social.invite.is_some() {
            // An invitation waits in the interact area (TradeRequestPanel, PartyInvitePanel...).
            panel.buttons.push((Button::InviteYes, ia(8.0, 56.0, 82.0, 30.0)));
            panel.buttons.push((Button::InviteNo, ia(94.0, 56.0, 82.0, 30.0)));
        } else {
            // PartyPanel: the players around us, as many as fit with room for their characters.
            let members: Vec<_> = party_members(world, data, social.locked).into_iter().take(MEMBER_ROWS).collect();
            let block = MEMBER_PITCH * members.len() as f32 - (MEMBER_PITCH - MEMBER_ROW_H);
            let top = MEMBER_TOP + ((GRID8.1 - MEMBER_TOP) - block).max(0.0) / 2.0;
            for (i, o) in members.into_iter().enumerate() {
                let name = o.name().unwrap_or("?").to_owned();
                let tint = member_color(o, world.player(), account_id(o), social);
                panel.members.push((o.id, name, o.stat_int(stat::LEVEL).unwrap_or(0), tint));
                panel.buttons.push((Button::Member(o.id), ia(4.0, top + MEMBER_PITCH * i as f32, 176.0, MEMBER_ROW_H)));
            }
        }

        // The trade window, in the middle of the view.
        if let Some(trade) = social.trade {
            let s = lay.s;
            let (w, h) = (440.0 * s, (trade_slots_bottom(trade) + 82.0) * s);
            let r = [(lay.view_w() - w) / 2.0, (lay.h - h) / 2.0, w, h];
            panel.trade_rect = Some(r);
            for i in 0..trade.mine.len().min(TRADE_SLOTS) {
                panel.buttons.push((Button::TradeSlot(i), trade_slot_rect(r, r[0] + 20.0 * s, i, s)));
            }
            panel.buttons.push((Button::TradeCancel, [r[0] + r[2] - 252.0 * s, r[1] + r[3] - 52.0 * s, 110.0 * s, 36.0 * s]));
            panel.buttons.push((Button::TradeAccept, [r[0] + r[2] - 130.0 * s, r[1] + r[3] - 52.0 * s, 110.0 * s, 36.0 * s]));
        }

        // The player menu, where it was opened.
        if let Some((id, at)) = state.menu {
            if let (Some(p), Some(me)) = (world.objects.get(&id), world.player()) {
                let mut opts = vec![MenuOpt::Teleport];
                let my_rank = me.stat_int(63).unwrap_or(0);
                if my_rank >= 20 && p.stat_str(62).unwrap_or("").is_empty() {
                    opts.push(MenuOpt::GuildInvite);
                }
                let acc = account_id(p);
                opts.push(if acc.as_ref().is_some_and(|a| social.locked.contains(a)) { MenuOpt::Unlock } else { MenuOpt::Lock });
                opts.extend([MenuOpt::Whisper, MenuOpt::Trade, MenuOpt::Party]);
                opts.push(if acc.as_ref().is_some_and(|a| social.ignored.contains(a)) {
                    MenuOpt::Unignore
                } else if state.ignore_asked == Some(id) {
                    MenuOpt::ConfirmIgnore
                } else {
                    MenuOpt::Ignore
                });
                let s = lay.s;
                let (w, row) = (160.0 * s, 28.0 * s);
                let h = row * opts.len() as f32 + 34.0 * s;
                let x = at.0.min(lay.w - w - 4.0).max(4.0);
                let y = at.1.min(lay.h - h - 4.0).max(4.0);
                panel.menu_rect = Some([x, y, w, h]);
                for (i, o) in opts.into_iter().enumerate() {
                    panel.buttons.push((Button::Menu(o, id), [x + 6.0 * s, y + 30.0 * s + i as f32 * row, w - 12.0 * s, row - 2.0 * s]));
                }
            }
        }
        if let Some((id, at)) = state.pinned {
            if let Some(p) = world.objects.get(&id) {
                panel.pinned = Some((id, player_card_rect(lay, p, at)));
            }
        }
        panel
    }

    /// The players on the minimap within a few pixels of `pos` (`MiniMap`'s tooltip).
    fn minimap_players_at(&self, pos: (f64, f64), s: f32) -> Vec<&(i32, String, (f32, f32))> {
        let reach = 6.0 * s;
        self.minimap_players
            .iter()
            .filter(|(_, _, (x, y))| (*x - pos.0 as f32).abs() <= reach && (*y - pos.1 as f32).abs() <= reach)
            .collect()
    }

    /// Whether a screen point is on the HUD (not the world).
    pub fn on_hud(&self, lay: &Layout, pos: (f64, f64)) -> bool {
        lay.on_panel(pos.0, pos.1) || self.history.iter().any(|r| inside(*r, pos))
    }

    pub fn slot_at(&self, pos: (f64, f64)) -> Option<Slot> {
        self.slots.iter().find(|s| inside(s.rect, pos)).copied()
    }

    fn button_at(&self, pos: (f64, f64)) -> Option<Button> {
        self.buttons.iter().find(|(_, r)| inside(*r, pos)).map(|(b, _)| *b)
    }

    /// The right button went down at `pos`: on a nearby player (in the list, or alone under the
    /// mouse on the minimap) it keeps their card open, so their gear can be hovered; on them again,
    /// or off the card, it closes it. True if the HUD took it.
    pub fn right_click(&self, state: &mut HudState, lay: &Layout, pos: (f64, f64)) -> bool {
        let id = match (self.button_at(pos), self.minimap_players_at(pos, lay.s).as_slice()) {
            (Some(Button::Member(id)), _) => Some(id),
            (_, [(id, _, _)]) => Some(*id),
            _ => None,
        };
        if let Some(id) = id {
            state.pinned = if state.pinned.is_some_and(|(p, _)| p == id) { None } else { Some((id, pos)) };
            return true;
        }
        if self.pinned.is_some_and(|(_, r)| inside(r, pos)) {
            return true;
        }
        state.pinned = None;
        false
    }

    /// The left button went down at `pos`. True if the HUD took it (so the game doesn't fire).
    pub fn press(&self, state: &mut HudState, lay: &Layout, pos: (f64, f64), shift: bool, now: i32, actions: &mut Vec<Action>) -> bool {
        // The card kept open keeps its clicks; a click anywhere else closes it.
        if let Some((_, r)) = self.pinned {
            if inside(r, pos) {
                return true;
            }
            state.pinned = None;
        }
        // The player menu: an option, or a click anywhere else closes it.
        if let Some(r) = self.menu_rect {
            // Only the menu's own options: it lies over the panel's buttons.
            let option = self.buttons.iter().find(|(b, r)| matches!(b, Button::Menu(..)) && inside(*r, pos));
            // Ignore asks first: the menu stays open, the option asking to confirm.
            if let Some((Button::Menu(MenuOpt::Ignore, id), _)) = option {
                state.ignore_asked = Some(*id);
                return true;
            }
            state.menu = None;
            state.ignore_asked = None;
            if let Some((b, _)) = option {
                let b = match *b {
                    Button::Menu(MenuOpt::ConfirmIgnore, id) => Button::Menu(MenuOpt::Ignore, id),
                    b => b,
                };
                actions.push(Action::Button(b));
            }
            return inside(r, pos) || self.on_hud(lay, pos);
        }
        // The trade window keeps its clicks.
        if let Some(r) = self.trade_rect {
            if inside(r, pos) {
                let hit = self.buttons.iter().find(|(b, br)| {
                    matches!(b, Button::TradeSlot(_) | Button::TradeAccept | Button::TradeCancel) && inside(*br, pos)
                });
                if let Some((b, _)) = hit {
                    actions.push(Action::Button(*b));
                }
                return true;
            }
        }
        if let Some(Button::Member(id)) = self.button_at(pos) {
            state.menu = Some((id, (pos.0 as f32, pos.1 as f32)));
            return true;
        }
        if let Some(Button::Zoom(d)) = self.button_at(pos) {
            state.minimap_zoom = (state.minimap_zoom as i32 + d).max(0) as usize;
            return true;
        }
        match self.button_at(pos) {
            Some(Button::History) => {
                state.history_open = !state.history_open;
                return true;
            }
            Some(Button::CardTab(i)) => {
                state.card_tab = i;
                state.death_fame_open &= i == CARD_RECORDS;
                return true;
            }
            Some(Button::DeathFame) => {
                state.death_fame_open = !state.death_fame_open;
                return true;
            }
            Some(Button::HistoryBoss(i)) => {
                state.history_pick = if state.history_pick == Some(i) { None } else { Some(i) };
                return true;
            }
            _ => {}
        }
        // A player on the minimap: their menu.
        if let Some((id, _, _)) = self.minimap_players_at(pos, lay.s).first() {
            state.menu = Some((*id, (pos.0 as f32, pos.1 as f32)));
            return true;
        }
        if let Some(slot) = self.slot_at(pos) {
            if slot.item > 0 {
                if shift {
                    actions.push(Action::Use(slot));
                } else if state.last_click.is_some_and(|(o, i, t)| o == slot.owner && i == slot.index && now - t < DOUBLE_CLICK_MS) {
                    let stackable = POTIONS.iter().any(|p| p.0 == slot.item) && !matches!(slot.kind, SlotKind::Potion(_) | SlotKind::Shop);
                    actions.push(if stackable { Action::Stack(slot) } else { Action::EquipOrUse(slot) });
                    state.last_click = None;
                } else {
                    state.last_click = Some((slot.owner, slot.index, now));
                    state.press = Some((slot, pos));
                }
            }
            return true;
        }
        if let Some(button) = self.button_at(pos) {
            if let Button::Page(p) = button {
                state.page = p;
            }
            // The interact area's buttons only once it has settled on what it shows.
            if matches!(button, Button::Enter(_) | Button::Buy(_) | Button::BuyGold(_) | Button::Npc(_))
                && !self.interact.as_ref().is_some_and(|t| state.interact_settled(t.id, now))
            {
                return true;
            }
            actions.push(Action::Button(button));
            return true;
        }
        self.on_hud(lay, pos)
    }

    /// The mouse moved: a press becomes a drag once it has gone a few pixels.
    pub fn moved(&self, state: &mut HudState, pos: (f64, f64)) {
        // The player whose card was kept open has gone.
        if self.pinned.is_none() {
            state.pinned = None;
        }
        if let Some((slot, from)) = state.press {
            if (pos.0 - from.0).hypot(pos.1 - from.1) > 4.0 {
                state.drag = Some(slot);
                state.press = None;
            }
        }
    }

    /// The left button came up at `pos`.
    pub fn release(&self, state: &mut HudState, lay: &Layout, data: &GameData, pos: (f64, f64), actions: &mut Vec<Action>) {
        state.press = None;
        let Some(from) = state.drag.take() else { return };
        if let Some(to) = self.slot_at(pos) {
            if to.is(&from) {
                return;
            }
            if let SlotKind::Potion(_) = to.kind {
                if from.item == to.item && !matches!(from.kind, SlotKind::Potion(_) | SlotKind::Shop) {
                    actions.push(Action::Stack(from));
                }
                return;
            }
            if let SlotKind::Potion(count) = from.kind {
                if count > 0 && to.item <= 0 && matches!(to.kind, SlotKind::Inventory(_)) {
                    actions.push(Action::Swap(from, to));
                }
                return;
            }
            let fits = can_hold(data, to.kind, from.item) && can_hold(data, from.kind, to.item);
            if fits {
                actions.push(Action::Swap(from, to));
            }
        } else if !self.on_hud(lay, pos) {
            if from.kind != SlotKind::Container {
                actions.push(Action::Drop(from));
            }
        } else if from.kind == SlotKind::Container {
            actions.push(Action::Take(from));
        }
    }
}

/// The bar down the right: the minimap, bars and character card at the top; the Nexus
/// button, equipment, tabs and potions, inventory and interact area at the foot.
#[allow(clippy::too_many_arguments)]
pub fn draw_panel(ui: &mut Ui, lay: &Layout, world: &World, colors: &mut MapColors, panel: &Panel, state: &HudState, social: &Social, mouse: (f64, f64), ability_cooldown_ms: i32) {
    let s = lay.s;
    let Some(me) = world.player() else { return };

    // The bar down the right, one piece, its sections divided.
    let mb = lay.minimap_box();
    group(ui, &[lay.column()], s);
    let (div_x, div_w) = (mb[0] + 8.0 * s, mb[2] - 16.0 * s);
    divider(ui, div_x, lay.card_box()[1] - GAP * s / 2.0, div_w, 0.0, s);
    let mini = panel.minimap.unwrap_or_else(|| MiniView::new(lay, world, me, state.minimap_zoom));
    draw_minimap(ui, lay, world, colors, &mini);
    // A square map in the corner, edged where it meets the screen's middle.
    let line = s.max(1.0);
    ui.rect(mini.rect[0], mini.rect[1], line, mini.rect[3], color::BORDER_HI, 1.0);
    ui.rect(mini.rect[0], mini.rect[1] + mini.rect[3] - line, mini.rect[2], line, color::BORDER_HI, 1.0);
    // Where we are, at the minimap's foot: the realm's (or map's) name.
    if !world.name.is_empty() {
        let size = lay.font(11.0);
        let [mx, my, _, mh] = mini.rect;
        ui.label(&world.name, mx + 5.0 * s, my + mh - size * 1.3 - 2.0 * s, size, true, color::TEXT);
    }
    // Zoom in and out, in the corner.
    let levels = minimap_levels(world).len();
    for (button, r) in &panel.buttons {
        let Button::Zoom(d) = button else { continue };
        let usable = if *d < 0 { state.minimap_zoom > 0 } else { state.minimap_zoom + 1 < levels };
        let over = usable && inside(*r, mouse);
        theme::fill(ui.renderer, *r, 4.0 * s, if over { color::CHIP_HI } else { color::CHIP }, if usable { 0.9 } else { 0.45 });
        let label = if *d < 0 { "+" } else { "-" };
        let size = lay.font(13.0);
        let w = ui.measure(label, size, true);
        ui.label(label, r[0] + (r[2] - w) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, true, if usable { color::TEXT } else { color::TEXT_MUTED });
    }

    // The bars under it, and the character card under them.
    draw_bars(ui, lay, me, lay.bars_box());
    draw_card(ui, lay, me, state.card_tab, social, mouse);
    if state.card_tab == CARD_RECORDS && state.death_fame_open {
        draw_death_fame(ui, lay, social.death_fame, mouse);
    }

    // The bar's foot, from the top: the Nexus button, the equipment, the tabs and potions, the
    // inventory, the interact area.
    let (row, inv, ib, equip) = (lay.bottom_row(), lay.inventory_box(), lay.interact_box(), lay.equip_box());
    for y in [equip[1], row[1], inv[1], ib[1]] {
        divider(ui, div_x, y - GAP * s / 2.0, div_w, 0.0, s);
    }

    // The inventory and backpack tabs: a bag and the backpack, the page showing edged in the
    // accent; the backpack's dim until there is one. Their tooltip shows the key that switches.
    let page = if panel.has_backpack { state.page } else { Page::Inventory };
    for (i, p) in [Page::Inventory, Page::Backpack].into_iter().enumerate() {
        let r = lay.tab(i);
        let usable = p == Page::Inventory || panel.has_backpack;
        let edge = (p == page).then_some(color::ACCENT);
        let hover = usable && inside(r, mouse);
        ui.slot_box(r, edge, hover, s);
        ui.item_icon(TAB_ICONS[i], 50, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, s);
        if !usable {
            theme::fill(ui.renderer, r, 4.0 * s, 0x000000, 0.6);
        }
    }

    // The interact area: a bag's slots in it, the rest placed in it; something there warms it.
    let iy = |y: f32| ib[1] + y * s;
    let centred = |w: f32| ib[0] + (ib[2] - w) / 2.0;
    let warm_box = |ui: &mut Ui, edge: f32| {
        let line = s.max(1.0);
        let r = [ib[0] + line, ib[1] + line, ib[2] - 2.0 * line, ib[3] - 2.0 * line];
        theme::rounded(ui.renderer, r, 0.0, (color::WARM_TOP, 0.75), (color::WARM_BOTTOM, 0.75));
        theme::fill(ui.renderer, [r[0] + 8.0 * s, r[1], r[2] - 16.0 * s, (2.0 * s).max(1.0)], s, color::ACCENT, edge);
    };
    if panel.interact.is_some() {
        warm_box(ui, 0.55);
    }
    let hover_target = if state.drag.is_some() { panel.slot_at(mouse) } else { None };
    for slot in &panel.slots {
        let dragged = state.drag.is_some_and(|d| d.is(slot));
        let target = hover_target.is_some_and(|h| h.is(slot));
        let cooldown = if !dragged && slot.item > 0 {
            equipment_cooldown(me, ui.data, slot, social.now, ability_cooldown_ms)
        } else {
            None
        };
        draw_slot(ui, lay, slot, dragged, target, inside(slot.rect, mouse), &state.potion_keys, cooldown);
    }

    // Nothing to interact with: the invitation, or the players around us.
    if panel.interact.is_none() {
        if let Some(invite) = social.invite {
            warm_box(ui, 0.7);
            let (title, detail) = match invite {
                crate::game::Invite::Trade { name } => (name.clone(), tr("wants to trade with you").to_owned()),
                crate::game::Invite::Party { name, .. } => (name.clone(), tr("invites you to a party").to_owned()),
                crate::game::Invite::Guild { name, guild } => (name.clone(), tf!("invites you to {guild}", guild)),
            };
            let size = lay.font(14.0);
            let tw = ui.measure(&title, size, true);
            ui.label(&title, centred(tw), iy(12.0), size, true, color::ACCENT_HI);
            let small = lay.font(11.0);
            let dw = ui.measure(&detail, small, false);
            ui.label(&detail, centred(dw), iy(34.0), small, false, color::TEXT_DIM);
        } else if !panel.members.is_empty() {
            ui.label(tr("Nearby players"), ib[0] + 6.0 * s, iy(3.0), lay.font(11.0), true, color::TEXT_MUTED);
            let classes = crate::stars::class_count(ui.data);
            for (id, name, level, tint) in &panel.members {
                let br = panel.buttons.iter().find(|(b, _)| *b == Button::Member(*id)).map(|(_, r)| *r).unwrap_or([0.0; 4]);
                if inside(br, mouse) {
                    theme::fill(ui.renderer, br, 3.0 * s, 0xFFFFFF, 0.07);
                }
                let p = world.objects.get(id);
                let size = lay.font(11.5);
                // Everything centred on the row's middle: the name's capitals, the star and the
                // character.
                let cy = br[1] + br[3] / 2.0;
                let y = cy - size * 0.42;
                // Their rank star, as in chat and their card, then their character.
                let mut x = br[0] + 3.0 * s;
                if let Some(stars) = p.and_then(|p| p.stat_int(30)).filter(|&n| n >= 0) {
                    let k = size / 15.0;
                    crate::stars::icon(ui.renderer, x + 8.0 * k, cy, k, crate::stars::color(stars, classes));
                    x += 17.0 * k;
                }
                let class = p.and_then(|p| ui.data.objects.get(&p.object_type)).map(|d| d.display_id.clone());
                if let Some(p) = p {
                    draw_mini_portrait(ui, p, x + 8.0 * s, cy, s);
                    x += 20.0 * s;
                }
                ui.label(name, x, y, size, true, *tint);
                let lv = format!("{level}");
                let lw = ui.measure(&lv, size, false);
                let lx = br[0] + br[2] - lw - 4.0 * s;
                ui.label(&lv, lx, y, size, false, color::TEXT_MUTED);
                // The class beside the level, where it fits.
                if let Some(class) = class {
                    let small = lay.font(10.0);
                    let cw = ui.measure(&class, small, false);
                    if x + ui.measure(name, size, true) + 6.0 * s < lx - cw - 5.0 * s {
                        ui.label(&class, lx - cw - 5.0 * s, cy - small * 0.42, small, false, color::TEXT_DIM);
                    }
                }
            }
        }
    }

    // The interact area's title: what we stand by (a bag's slots fill the box, so not a bag's).
    if let Some(target) = panel.interact.as_ref().filter(|t| t.kind != InteractKind::Container) {
        let size = lay.font(13.0);
        let w = ui.measure(&target.name, size, true);
        ui.label(&target.name, centred(w), iy(6.0), size, true, color::ACCENT_HI);
        // An NPC: what it does (or who we are to it).
        if let InteractKind::Npc { kind, rank_req, price } = target.kind {
            let (line, _) = crate::npc::interact_text(kind, me, rank_req, price);
            let small = lay.font(11.5);
            let lw = ui.measure(&line, small, false);
            ui.label(&line, centred(lw), iy(26.0), small, false, color::TEXT_DIM);
        }
        // A shop: what it sells, and the rank it asks for.
        if let InteractKind::Shop { rank_req, .. } = target.kind {
            if let Some((r, item)) = panel.shop_icon {
                ui.slot_box(r, if item > 0 { crate::screens::tier_edge(ui.data, item) } else { None }, inside(r, mouse), s);
                let shop_type = world.objects.get(&target.id).map(|o| o.object_type as i32).unwrap_or(-1);
                ui.item_icon(if item > 0 { item } else { shop_type }, 80, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, s);
            }
            if rank_req > 0 {
                let t = tf!("Rank {rank_req} needed", rank_req);
                let small = lay.font(10.0);
                let tw = ui.measure(&t, small, true);
                ui.label(&t, centred(tw), iy(32.0), small, true, 0xFFB070);
            }
        }
    }

    // Buttons: Nexus, and Enter for a portal.
    for (button, r) in &panel.buttons {
        let (label, kind) = match button {
            Button::Nexus => {
                // The Nexus's picture (its keep), then the key.
                let hover = inside(*r, mouse);
                ui.button(*r, "", Kind::Secondary, hover, s);
                // Sized as the gold and fame are: a 16-unit picture, the key at 16, each centred
                // on the button's middle (the key by the middle of its letters).
                let size = lay.font(16.0);
                let kw = ui.measure(&state.nexus_key, size, true);
                let (icon_w, gap) = (16.0 * s, 6.0 * s);
                let x0 = (r[0] + (r[2] - icon_w - gap - kw) / 2.0).round();
                let cy = r[1] + r[3] / 2.0;
                ui_icon(ui, ui_icon::NEXUS, x0 + icon_w / 2.0, cy, icon_w + 4.0 * s);
                let mid = ui.digit_middle(size, true);
                ui.label(&state.nexus_key, x0 + icon_w + gap, (cy - mid).round(), size, true, color::TEXT);
                continue;
            }
            Button::Quests => {
                // Ember while rewards wait, with their count on a gold badge at the corner.
                let hover = inside(*r, mouse);
                let ready = state.quests_ready;
                ui.button(*r, "", if ready > 0 { Kind::Primary } else { Kind::Secondary }, hover, s);
                // the quest log's scroll (its key is in the tooltip)
                ui_icon(ui, ui_icon::QUEST, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, 22.0 * s);
                if ready > 0 {
                    let d = 17.0 * s;
                    let br = [r[0] + r[2] - d * 0.7, r[1] - d * 0.35, d, d];
                    theme::fill(ui.renderer, [br[0] - s, br[1] - s, d + 2.0 * s, d + 2.0 * s], d / 2.0 + s, 0x000000, 0.5);
                    theme::fill(ui.renderer, br, d / 2.0, color::GOLD, 1.0);
                    let t = if ready > 9 { "9+".to_owned() } else { ready.to_string() };
                    let ts = lay.font(11.0);
                    let tw = ui.measure(&t, ts, true);
                    ui.label(&t, br[0] + (d - tw) / 2.0, (br[1] + d / 2.0 - ui.digit_middle(ts, true)).round(), ts, true, color::ACCENT_TEXT);
                }
                continue;
            }
            Button::Pass => {
                // The tier in a ring filling towards the next, gold once Gilded; a badge counts
                // what waits.
                let Some(p) = state.pass else { continue };
                let hover = inside(*r, mouse);
                ui.button(*r, "", if p.ready > 0 { Kind::Primary } else { Kind::Secondary }, hover, s);
                crate::pass::hud_crest(ui, *r, &p, s);
                if p.ready > 0 {
                    let d = 17.0 * s;
                    let br = [r[0] + r[2] - d * 0.7, r[1] - d * 0.35, d, d];
                    theme::fill(ui.renderer, [br[0] - s, br[1] - s, d + 2.0 * s, d + 2.0 * s], d / 2.0 + s, 0x000000, 0.5);
                    theme::fill(ui.renderer, br, d / 2.0, color::GOLD, 1.0);
                    let t = if p.ready > 9 { "9+".to_owned() } else { p.ready.to_string() };
                    let ts = lay.font(11.0);
                    let tw = ui.measure(&t, ts, true);
                    ui.label(&t, br[0] + (d - tw) / 2.0, (br[1] + d / 2.0 - ui.digit_middle(ts, true)).round(), ts, true, color::ACCENT_TEXT);
                }
                continue;
            }
            Button::Vault => {
                // The vault chest's picture.
                ui.button(*r, "", Kind::Secondary, inside(*r, mouse), s);
                object_icon(ui, crate::vault::VAULT_CHEST, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, 20.0 * s);
                continue;
            }
            Button::Enter(_) => {
                ui.button_key(*r, tr("Enter"), &state.interact_key, Kind::Primary, inside(*r, mouse), s);
                continue;
            }
            Button::Buy(_) => match panel.interact.as_ref().map(|i| i.kind) {
                Some(InteractKind::Shop { price, currency, .. }) => (tf!("Buy  ·  {price}", price = price_text(price, currency)), Kind::Primary),
                _ => continue,
            },
            Button::BuyGold(_) => match panel.interact.as_ref().map(|i| i.kind) {
                Some(InteractKind::Shop { gold_price, .. }) => (tf!("Buy  ·  {price}", price = price_text(gold_price, 0)), Kind::Primary),
                _ => continue,
            },
            Button::Npc(_) => match panel.interact.as_ref().map(|i| i.kind) {
                // with the interact key after it, as Enter has
                Some(InteractKind::Npc { kind, rank_req, price }) => match crate::npc::interact_text(kind, me, rank_req, price).1 {
                    Some((text, k)) => {
                        ui.button_key(*r, &text, &state.interact_key, k, inside(*r, mouse), s);
                        continue;
                    }
                    None => continue,
                },
                _ => continue,
            },
            Button::InviteYes => (if matches!(social.invite, Some(crate::game::Invite::Trade { .. })) { tr("Trade") } else { tr("Join") }.to_owned(), Kind::Primary),
            Button::InviteNo => (tr("Decline").to_owned(), Kind::Secondary),
            _ => continue,
        };
        ui.button(*r, &label, kind, inside(*r, mouse), s);
    }
}

/// Experience (fame at level 20), HP and MP as bars in `r`: HP and MP with what items add,
/// gold when the base is at the class's maximum, orange past it and deep red as far past it as the
/// Infernal potions go (as the stats show it).
pub fn draw_bars(ui: &mut Ui, lay: &Layout, me: &GameObj, r: [f32; 4]) {
    let stat = |id: u8| me.stat_int(id).unwrap_or(0);
    let class_max = |tag: &str| {
        ui.data.objects.get(&me.object_type).and_then(|c| c.xml.child(tag)).and_then(|e| e.attr("max")).and_then(|m| m.parse::<i32>().ok())
    };
    let (hp_boost, mp_boost) = (stat(stat::MAX_HP_BOOST), stat(stat::MAX_MP_BOOST));
    let hp_maxed = stat_tone(me, 0).unwrap_or_else(|| max_tone(class_max("MaxHitPoints"), stat(stat::MAX_HP) - hp_boost));
    let mp_maxed = stat_tone(me, 1).unwrap_or_else(|| max_tone(class_max("MaxMagicPoints"), stat(stat::MAX_MP) - mp_boost));
    let bars = [
        if stat(stat::LEVEL) < 20 {
            (tr("XP"), stat(stat::EXP), stat(stat::NEXT_LEVEL_EXP), 0x6FAF2E, 0, None)
        } else {
            (tr("Fame"), stat(stat::CURR_FAME), stat(stat::NEXT_CLASS_QUEST_FAME), 0xF07A1E, 0, None)
        },
        (tr("HP"), stat(stat::HP), stat(stat::MAX_HP), 0xE0403E, hp_boost, hp_maxed),
        (tr("MP"), stat(stat::MP), stat(stat::MAX_MP), 0x4C7BE8, mp_boost, mp_maxed),
    ];
    for (i, (label, value, max, c, boost, maxed)) in bars.into_iter().enumerate() {
        let b = within(r, lay.s, 12.0, 6.0 + 22.0 * i as f32, 0.0, 0.0);
        // the Father's ward on the HP bar
        let ward = if i == 1 { stat(crate::ward::WARD) } else { 0 };
        status_bar(ui, lay, b[0], b[1], label, value, max, c, boost, maxed, ward);
    }
}

/// The character card (on the bar): the portrait, name, class and level, then three tabs (`tab`)
/// for the stats, the fame records or the pet out, the page filling the rest of its space.
pub fn draw_card(ui: &mut Ui, lay: &Layout, me: &GameObj, tab: usize, social: &Social, mouse: (f64, f64)) {
    let s = lay.s;
    let r = lay.card_box();
    draw_portrait(ui, lay, me, r[0] + 22.0 * s, r[1] + 24.0 * s);
    let name = me.name().unwrap_or("").to_owned();
    ui.label(&name, r[0] + 44.0 * s, r[1] + 6.0 * s, lay.font(17.0), true, color::TEXT);
    let level = me.stat_int(stat::LEVEL).unwrap_or(0);
    let class = ui.data.objects.get(&me.object_type).map_or("", |d| d.display_id.as_str()).to_owned();
    ui.label_fit(&tf!("{class}  ·  Level {level}", class, level), r[0] + 44.0 * s, r[1] + 26.0 * s, r[2] - 50.0 * s, lay.font(11.0), false, color::TEXT_DIM);
    for (i, label) in [tr("Stats"), tr("Records"), tr("Pet")].into_iter().enumerate() {
        let tr = lay.card_tab(i);
        let on = i == tab;
        let bg = if on { color::ACCENT } else if inside(tr, mouse) { color::SECONDARY } else { color::CHIP };
        theme::fill(ui.renderer, tr, tr[3] / 2.0, bg, 1.0);
        // a longer word (Statistiche) shrinks to fit its tab
        let mut size = lay.font(11.0);
        let mut w = ui.measure(label, size, true);
        let room = tr[2] - 8.0 * s;
        if w > room {
            size = (size * room / w).floor().max(8.0);
            w = ui.measure(label, size, true);
        }
        ui.label(label, tr[0] + (tr[2] - w) / 2.0, tr[1] + (tr[3] - size * 1.22) / 2.0, size, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
    }
    let body = lay.card_body();
    match tab {
        0 => draw_stats(ui, lay, me, body),
        1 => {
            // the records, and under them what a death would pay now
            let foot = lay.death_fame_button();
            draw_records(ui, lay, social.fame, [body[0], body[1], body[2], body[3] - foot[3] - 4.0 * s], mouse);
            let over = inside(foot, mouse);
            theme::fill(ui.renderer, foot, foot[3] / 2.0, if over { color::SECONDARY } else { color::CHIP }, 1.0);
            let label = match social.death_fame {
                Some(f) => tf!("Death fame: {n}", n = group_digits(f.total)),
                None => tr("Death fame").to_owned(),
            };
            let size = lay.font(10.5);
            let room = foot[2] - 12.0 * s;
            let w = ui.measure(&label, size, true).min(room);
            ui.label_fit(&label, foot[0] + (foot[2] - w) / 2.0, foot[1] + (foot[3] - size * 1.22) / 2.0, room, size, true, color::GOLD);
        }
        _ => draw_pet(ui, lay, social.pet, body),
    }
}

/// The pet out in a box `r`, as the Pen Keeper tells it (`Game::pet_out`, asked for while this
/// page shows, anywhere): its look, name, size and level, the food to its next level as a thin
/// bar, then what it does now (damage, healing) and the food in numbers. Values shorten as the
/// records' do, and a short page puts the rows in two columns.
pub fn draw_pet(ui: &mut Ui, lay: &Layout, pet: Option<&bsk_proto::PetPen>, r: [f32; 4]) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    let note = |ui: &mut Ui, t: &str| {
        let size = lay.font(11.0);
        let w = ui.measure(t, size, false).min(r[2] - 12.0 * s);
        ui.label_fit(t, r[0] + (r[2] - w) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, r[2] - 12.0 * s, size, false, color::TEXT_DIM);
    };
    let Some(p) = pet else {
        note(ui, tr("Asking the Pen Keeper..."));
        return;
    };
    if p.pet == 0 {
        note(ui, tr("No pet out"));
        return;
    }
    let level = p.level;
    let growing = level.is_some_and(|l| l.max_level > 1 && l.level < l.max_level);
    // Its look on a faint gold disc, its name, then its size and level.
    let (icx, icy) = (r[0] + 19.0 * s, r[1] + 18.0 * s);
    theme::fill(ui.renderer, [icx - 13.0 * s, icy - 13.0 * s, 26.0 * s, 26.0 * s], 13.0 * s, color::GOLD, 0.1);
    object_icon(ui, p.pet, icx, icy, 24.0 * s);
    let tx = r[0] + 37.0 * s;
    let tw = r[0] + r[2] - 7.0 * s - tx;
    let name = ui.data.objects.get(&p.pet).map_or(String::new(), |d| d.display_id.clone());
    ui.label_fit(&name, tx, r[1] + 5.0 * s, tw, lay.font(12.0), true, color::TEXT);
    let size = p.grow.map(|g| g.pet_size as usize).filter(|&i| i < crate::petlevels::SIZES.len()).map_or("", |i| pet_size_name(crate::petlevels::SIZES[i]));
    let line = match level {
        Some(l) if l.max_level > 1 => tf!("{size} · Level {level} of {max}", size, level = l.level, max = l.max_level),
        _ => size.to_owned(),
    };
    ui.label_fit(&line, tx, r[1] + 20.0 * s, tw, lay.font(10.0), true, if growing { color::ACCENT } else { color::GOOD });
    let mut top = r[1] + 36.0 * s;
    let Some(l) = level else { return };
    // the food to its next level: gold while it grows, full and green at its last
    if l.max_level > 1 {
        let bar = [r[0] + 7.0 * s, top, r[2] - 14.0 * s, 3.0 * s];
        theme::fill(ui.renderer, bar, 1.5 * s, color::TRACK, 1.0);
        let span = (l.xp_next - l.xp_level).max(1);
        let part = if growing { ((l.xp - l.xp_level) as f32 / span as f32).clamp(0.0, 1.0) } else { 1.0 };
        if part > 0.0 {
            theme::fill(ui.renderer, [bar[0], bar[1], (bar[2] * part).max(bar[3]), bar[3]], 1.5 * s, if growing { color::GOLD } else { color::GOOD }, 0.9);
        }
        top += 5.0 * s;
    }
    // what it does now: each row's label (long, then short for two columns), its value and
    // shorter forms of it
    let heal = |amount: i16, ms: i16| {
        let secs = ms as f64 / 1000.0;
        // always with how often: "67/2.5s" when "67 every 2.5s" doesn't fit
        vec![tf!("{amount} every {secs}s", amount, secs), tf!("{amount}/{secs}s", amount, secs)]
    };
    let mut rows: Vec<(&str, &str, Vec<String>)> = vec![(tr("Damage"), tr("Damage"), vec![tf!("{dps} a second", dps = group_digits(l.dps)), group_digits(l.dps), compact_count(l.dps)])];
    if l.hp > 0 {
        rows.push((tr("Heals HP"), tr("HP"), heal(l.hp, l.hp_ms)));
    }
    if l.mp > 0 {
        rows.push((tr("Restores MP"), tr("MP"), heal(l.mp, l.mp_ms)));
    }
    if growing {
        let (have, need) = (l.xp - l.xp_level, l.xp_next - l.xp_level);
        rows.push((tr("Food"), tr("Food"), vec![format!("{} / {}", group_digits(have), group_digits(need)), format!("{} / {}", compact_count(have), compact_count(need))]));
    }
    // One column when there's room for rows 15 units apart, else two; centred in what's left.
    let room_h = r[1] + r[3] - 4.0 * s - top;
    let n = rows.len();
    let one_column = room_h >= n as f32 * 15.0 * s;
    let (cols, per_col) = if one_column { (1, n) } else { (2, n.div_ceil(2)) };
    let row_h = (room_h / per_col as f32).min(22.0 * s);
    let (label_size, value_size) = (lay.font(11.0), lay.font(12.0));
    let col_w = (r[2] - 12.0 * s) / cols as f32;
    let y0 = top + (room_h - per_col as f32 * row_h) / 2.0;
    for (i, (long, short, forms)) in rows.iter().enumerate() {
        let (col, row) = if one_column { (0, i) } else { (i % 2, i / 2) };
        let cx = r[0] + 6.0 * s + col as f32 * col_w;
        let ty = y0 + row as f32 * row_h + (row_h - value_size * 1.22) / 2.0;
        let label = if one_column { *long } else { *short };
        ui.label(label, cx + 2.0 * s, ty + (value_size - label_size) * 0.6, label_size, true, color::TEXT_MUTED);
        let room = col_w - 6.0 * s - (2.0 * s + ui.measure(label, label_size, true)) - 6.0 * s;
        let value = forms.iter().find(|v| ui.measure(v, value_size, true) <= room).unwrap_or(&forms[forms.len() - 1]);
        let vw = ui.measure(value, value_size, true);
        ui.label(value, cx + col_w - 6.0 * s - vw, ty, value_size, true, color::TEXT);
    }
}

/// The Records' Death fame (`Social::death_fame`): what a death now would pay, summed as the
/// death screen will sum it. The total at the top, the character's fame, each bonus met with what
/// it adds, then those not yet met with what they ask; the mouse over a met bonus shows what it
/// asked. The rows shrink to fit the screen.
pub fn draw_death_fame(ui: &mut Ui, lay: &Layout, fame: Option<&bsk_proto::DeathFame>, mouse: (f64, f64)) {
    let s = lay.s;
    let r = lay.death_fame_panel();
    theme::panel(ui.renderer, r, s);
    let (x0, w) = (r[0] + 14.0 * s, r[2] - 28.0 * s);
    ui.label(tr("Death fame"), x0, r[1] + 10.0 * s, lay.font(16.0), true, color::TEXT);
    ui.label_fit(tr("What this character's death would give now"), x0, r[1] + 32.0 * s, w, lay.font(10.5), false, color::TEXT_MUTED);
    let Some(fame) = fame else {
        ui.label(tr("Loading…"), x0, r[1] + 58.0 * s, lay.font(12.0), false, color::TEXT_DIM);
        return;
    };
    let total = group_digits(fame.total);
    let ts = lay.font(18.0);
    let tw = ui.measure(&total, ts, true);
    ui.label(&total, r[0] + r[2] - 14.0 * s - tw, r[1] + 9.0 * s, ts, true, color::GOLD);
    let met: Vec<&bsk_proto::FameBonusLine> = fame.lines.iter().filter(|l| l.met).collect();
    let unmet: Vec<&bsk_proto::FameBonusLine> = fame.lines.iter().filter(|l| !l.met).collect();
    // the fame, the bonuses met, a heading, the rest
    let top = r[1] + 54.0 * s;
    let rows = 1 + met.len() + usize::from(!unmet.is_empty()) + unmet.len();
    let row_h = ((r[1] + r[3] - 10.0 * s - top) / rows.max(1) as f32).min(18.0 * s);
    let size = (row_h * 0.66).min(lay.font(12.0)).max(8.0);
    let mut y = top;
    let mut hover = None;
    let row = |ui: &mut Ui, name: &str, name_c: u32, right: &str, right_c: u32, y: f32| {
        let ty = y + (row_h - size * 1.22) / 2.0;
        let rw = ui.measure(right, size, true);
        ui.label_fit(name, x0, ty, w - rw - 10.0 * s, size, true, name_c);
        ui.label(right, x0 + w - rw, ty, size, true, right_c);
    };
    row(ui, tr("Your fame"), color::TEXT, &group_digits(fame.base_fame), color::TEXT, y);
    y += row_h;
    for l in &met {
        row(ui, &l.name, color::GOOD, &format!("+{}", group_digits(l.amount)), color::GOOD, y);
        if inside([x0, y, w, row_h], mouse) {
            hover = Some(*l);
        }
        y += row_h;
    }
    if !unmet.is_empty() {
        theme::fill(ui.renderer, [x0, y + row_h / 2.0, w, s.max(1.0)], 0.0, color::BORDER, 0.8);
        let head = tr("Not earned yet");
        let hw = ui.measure(head, size, true);
        theme::fill(ui.renderer, [x0 + (w - hw) / 2.0 - 6.0 * s, y, hw + 12.0 * s, row_h], 0.0, color::PANEL_BOTTOM, 1.0);
        ui.label(head, x0 + (w - hw) / 2.0, y + (row_h - size * 1.22) / 2.0, size, true, color::TEXT_MUTED);
        y += row_h;
    }
    for l in &unmet {
        // its name, and what it asks beside it (its first line: a second, the dungeons still to
        // clear, shows when hovered)
        let ty = y + (row_h - size * 1.22) / 2.0;
        let nw = ui.measure(&l.name, size, true).min(w * 0.45);
        ui.label_fit(&l.name, x0, ty, nw, size, true, color::TEXT_DIM);
        let asks = l.description.lines().next().unwrap_or("");
        ui.label_fit(asks, x0 + nw + 8.0 * s, ty, w - nw - 8.0 * s, size * 0.92, false, color::TEXT_MUTED);
        if inside([x0, y, w, row_h], mouse) {
            hover = Some(*l);
        }
        y += row_h;
    }
    if let Some(l) = hover {
        let mut lines = vec![Line::new(&l.name, 12.0, true, if l.met { color::GOOD } else { color::TEXT_DIM })];
        // what it asks, then (for a set of dungeons) the ones still to clear
        for (i, part) in l.description.lines().enumerate() {
            lines.push(Line::new(part, 11.0, false, if i == 0 { color::TEXT } else { color::TEXT_MUTED }));
        }
        draw_tooltip(ui, lay, &lines, None, None, mouse);
    }
}

/// The fame records (`FameStats`, as the death screen counts them) in a box `r`: kills, god
/// and Oryx kills, quests, dungeons, accuracy, potions drunk and time played. A value too wide
/// for its row is shortened (10.6k, 31h), and the mouse over it shows it in full.
pub fn draw_records(ui: &mut Ui, lay: &Layout, fame: &HashMap<u8, i32>, r: [f32; 4], mouse: (f64, f64)) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    if fame.is_empty() {
        let size = lay.font(11.0);
        let t = tr("No records yet");
        let w = ui.measure(t, size, false);
        ui.label(t, r[0] + (r[2] - w) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, false, color::TEXT_DIM);
        return;
    }
    let get = |id: u8| fame.get(&id).copied().unwrap_or(0);
    // Every dungeon cleared (25); an older server only counts the pirate cave to the manor.
    let dungeons: i32 = fame.get(&25).copied().unwrap_or_else(|| [13u8, 14, 15, 16, 17, 18, 21, 22, 23, 24].iter().map(|&id| get(id)).sum());
    let accuracy = if get(0) > 0 { format!("{}%", (get(1) as f64 / get(0) as f64 * 100.0).round() as i32) } else { "-".to_owned() };
    let played = get(20);
    let count = |n: i32| vec![group_digits(n), compact_count(n)];
    // each row's value, then shorter forms for when it doesn't fit
    let rows: [(&str, Vec<String>); 8] = [
        (tr("Kills"), count(get(6))),
        (tr("God kills"), count(get(8))),
        (tr("Oryx kills"), count(get(11))),
        (tr("Quests"), count(get(12))),
        (tr("Dungeons"), count(dungeons)),
        (tr("Accuracy"), vec![accuracy]),
        (tr("Potions"), count(get(5))),
        (tr("Played"), vec![tf!("{h}h {m}m", h = played / 60, m = played % 60), tf!("{h}h", h = played / 60), tf!("{d}d", d = played / 1440)]),
    ];
    // One column of eight when the page is tall enough for rows 16 units apart, else two
    // columns of four; the rows spread down the page (at most 24 units apart), centred in it.
    let one_column = r[3] >= (8.0 * 16.0 + 8.0) * s;
    let (cols, per_col) = if one_column { (1, 8) } else { (2, 4) };
    let row_h = ((r[3] - 8.0 * s) / per_col as f32).min(24.0 * s);
    let (label_size, value_size) = (lay.font(11.0), lay.font(12.0));
    let col_w = (r[2] - 12.0 * s) / cols as f32;
    let top = r[1] + (r[3] - per_col as f32 * row_h) / 2.0;
    let mut full = None;
    for (i, (label, forms)) in rows.iter().enumerate() {
        let (col, row) = if one_column { (0, i) } else { (i % 2, i / 2) };
        let cx = r[0] + 6.0 * s + col as f32 * col_w;
        let ty = top + row as f32 * row_h + (row_h - value_size * 1.22) / 2.0;
        ui.label(label, cx + 2.0 * s, ty + (value_size - label_size) * 0.6, label_size, true, color::TEXT_MUTED);
        // the room right of the label, a small gap between them
        let room = col_w - 6.0 * s - (2.0 * s + ui.measure(label, label_size, true)) - 6.0 * s;
        let value = forms.iter().find(|v| ui.measure(v, value_size, true) <= room).unwrap_or(&forms[forms.len() - 1]);
        let vw = ui.measure(value, value_size, true);
        ui.label(value, cx + col_w - 6.0 * s - vw, ty, value_size, true, color::TEXT);
        if *value != forms[0] && inside([cx, top + row as f32 * row_h, col_w, row_h], mouse) {
            full = Some((*label, forms[0].clone()));
        }
    }
    if let Some((label, value)) = full {
        let lines = [Line::new(label, 12.0, true, color::TEXT_DIM), Line::new(&value, 14.0, true, color::TEXT)];
        draw_tooltip(ui, lay, &lines, None, None, mouse);
    }
}

/// A count in a few characters: 950, 10.6k, 1.2M.
fn compact_count(n: i32) -> String {
    let (v, unit) = match n.unsigned_abs() {
        a if a >= 1_000_000 => (n as f64 / 1_000_000.0, "M"),
        a if a >= 1_000 => (n as f64 / 1_000.0, "k"),
        _ => return n.to_string(),
    };
    if v.abs() >= 100.0 { format!("{v:.0}{unit}") } else { format!("{:.1}{unit}", (v * 10.0).floor() / 10.0) }
}

/// A base stat's colour against its class's maximum: gold at it, Do Damage's orange past it (the
/// Infernal potions), none below.
pub fn max_tone(max: Option<i32>, base: i32) -> Option<u32> {
    match max {
        Some(m) if base > m => Some(MAX_PAST),
        Some(m) if base >= m => Some(MAX_GOLD),
        _ => None,
    }
}

/// The colour of a player's stat `index` (HP, MP, Att, Def, Spd, Dex, Vit, Wis) by the server's
/// `STAT_TONES`: gold maxed, orange past it, a deep red once the Infernal potions take it as far as
/// they go; none below. `None` when the server doesn't send it.
pub fn stat_tone(o: &GameObj, index: usize) -> Option<Option<u32>> {
    let tones = o.stat_int(stat::STAT_TONES)?;
    Some(match (tones >> (2 * index)) & 3 {
        1 => Some(MAX_GOLD),
        2 => Some(MAX_PAST),
        3 => Some(MAX_INFERNAL),
        _ => None,
    })
}

/// A maxed stat's gold, a stat past its maximum's orange, and one the Infernal potions have taken
/// as far as they go: a red darker than the HP bar's, so it reads on it and beside it.
const MAX_GOLD: u32 = 0xFFD24A;
const MAX_PAST: u32 = 0xF07A1E;
const MAX_INFERNAL: u32 = 0xA8121C;

/// The six stats in a box `r`, two columns of three: gold at the class maximum, orange past it,
/// deep red all the Infernal potions' way past it, the boost beside in green.
pub fn draw_stats(ui: &mut Ui, lay: &Layout, me: &GameObj, r: [f32; 4]) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    let stat = |id: u8| me.stat_int(id).unwrap_or(0);
    let class_desc = ui.data.objects.get(&me.object_type);
    let max_of = |tag: &str| class_desc.and_then(|c| c.xml.child(tag)).and_then(|e| e.attr("max")).and_then(|m| m.parse::<i32>().ok());
    let stats = [
        (tr("ATT"), stat::ATTACK, stat::ATTACK_BOOST, "Attack", 2),
        (tr("DEF"), stat::DEFENSE, stat::DEFENSE_BOOST, "Defense", 3),
        (tr("SPD"), stat::SPEED, stat::SPEED_BOOST, "Speed", 4),
        (tr("DEX"), stat::DEXTERITY, stat::DEXTERITY_BOOST, "Dexterity", 5),
        (tr("VIT"), stat::VITALITY, stat::VITALITY_BOOST, "HpRegen", 6),
        (tr("WIS"), stat::WISDOM, stat::WISDOM_BOOST, "MpRegen", 7),
    ];
    for (i, (label, id, boost_id, tag, index)) in stats.into_iter().enumerate() {
        let (value, boost) = (stat(id), stat(boost_id));
        // Three rows spread down the page (at most 28 units apart), centred in it.
        let row_h = ((r[3] - 10.0 * s) / 3.0).min(28.0 * s);
        let top = r[1] + (r[3] - 3.0 * row_h) / 2.0 + (row_h - 17.0 * s) / 2.0;
        let (tx, ty) = (r[0] + (8.0 + 90.0 * (i % 2) as f32) * s, top + row_h * (i / 2) as f32);
        let size = lay.font(12.0);
        ui.label(label, tx, ty, size, true, color::TEXT_MUTED);
        let c = stat_tone(me, index).unwrap_or_else(|| max_tone(max_of(tag), value - boost)).unwrap_or(color::TEXT);
        let room = 50.0 * s;
        let value_s = value.to_string();
        let boost_s = if boost != 0 { format!(" {boost:+}") } else { String::new() };
        let mut vs = lay.font(13.0);
        let mut bs = lay.font(10.0);
        let full = ui.measure(&value_s, vs, true) + ui.measure(&boost_s, bs, true);
        if full > room {
            let k = room / full;
            vs = (vs * k).floor().max(8.0);
            bs = (bs * k).floor().max(7.0);
        }
        let vx = tx + 30.0 * s;
        ui.label(&value_s, vx, ty + (size - vs) * 0.6, vs, true, c);
        if boost != 0 {
            let bx = vx + ui.measure(&value_s, vs, true);
            ui.label(&boost_s, bx, ty + (size - bs) * 0.9, bs, true, if boost > 0 { color::GOOD } else { color::DANGER });
        }
    }
}

fn draw_slot(ui: &mut Ui, lay: &Layout, slot: &Slot, dragged: bool, target: bool, hover: bool, potion_keys: &[String; 2], cooldown: Option<(i32, i32)>) {
    let s = lay.s;
    let [x, y, w, h] = slot.rect;
    let empty = slot.item <= 0 || dragged || matches!(slot.kind, SlotKind::Potion(0));
    let edge = if target {
        Some(color::ACCENT)
    } else if !empty && !matches!(slot.kind, SlotKind::Potion(_)) {
        crate::screens::tier_edge(ui.data, slot.item)
    } else {
        None
    };
    ui.slot_box(slot.rect, edge, hover, s);
    if empty {
        if let SlotKind::Equip(t) = slot.kind {
            if let Some((set, index)) = slot_type_icon(t) {
                ui.silhouette(set, index, x + 6.0 * s, y + 6.0 * s, 28.0 * s, color::SILHOUETTE);
            }
        }
    }
    if !empty {
        ui.item_icon(slot.item, 80, x + w / 2.0, y + h / 2.0, s);
    } else if let SlotKind::Potion(_) = slot.kind {
        // An empty stack shows its potion as a shadow.
        if let Some(src) = ui.data.objects.get(&(slot.item as u16)).and_then(|d| ui.src(&d.texture)) {
            if let Some(rect) = ui.sprites.atlas(src) {
                let add = bsk_render::rgb_f32(color::SILHOUETTE);
                ui.renderer.sprite(rect, Quad::rect(x + 6.0 * s, y + 6.0 * s, 28.0 * s, 28.0 * s), Tint { mul: [0.0, 0.0, 0.0, 1.0], add });
            }
        }
    }
    let small = lay.font(10.0);
    match slot.kind {
        // The number key, small in the corner (inside the imprints' border)
        SlotKind::Inventory(key) => {
            let inset = if (slot.imprints != [0; 4] || slot.corruption != [0; 4]) && !empty { imprint_border(s) } else { 0.0 };
            ui.label(&key.to_string(), x + 4.0 * s + inset * 0.5, y + 2.0 * s + inset * 0.5, small, true, color::TEXT_MUTED)
        }
        SlotKind::Potion(count) => {
            let key = &potion_keys[if slot.index == POTIONS[0].1 { 0 } else { 1 }];
            ui.label(key, x + 4.0 * s, y + 2.0 * s, small, true, color::TEXT_MUTED);
            let c = count.to_string();
            let bw = ui.measure(&c, small, true) + 8.0 * s;
            let bg = if count > 0 { color::ACCENT } else { color::SECONDARY };
            let fg = if count > 0 { color::ACCENT_TEXT } else { color::TEXT_DIM };
            theme::fill(ui.renderer, [x + w - bw - 2.0 * s, y + h - small * 1.3 - 2.0 * s, bw, small * 1.3], small * 0.65, bg, 0.95);
            ui.label(&c, x + w - bw + 2.0 * s, y + h - small * 1.3 - 2.0 * s, small, true, fg);
        }
        _ => {}
    }
    if !empty {
        draw_item_marks(ui, slot.imprints, slot.corruption != [0; 4], slot.rect, s);
    }
    if !empty && !matches!(slot.kind, SlotKind::Potion(_)) {
        let doses = slot.doses.map(|n| n.to_string()).or_else(|| ui.data.objects.get(&(slot.item as u16)).and_then(|d| d.xml.text_of("Doses").or(d.xml.text_of("Quantity")).map(str::to_owned)));
        if let Some(n) = doses {
            let nw = ui.measure(&n, small, true);
            ui.label(&n, x + w - nw - 4.0 * s, y + h - small * 1.3, small, true, color::TEXT);
        }
    }
    if let Some((remaining, total)) = cooldown {
        draw_slot_cooldown(ui, slot.rect, remaining, total, s);
    }
}

fn equipment_cooldown(me: &GameObj, data: &GameData, slot: &Slot, now: i32, ability_ms: i32) -> Option<(i32, i32)> {
    let SlotKind::Equip(_) = slot.kind else { return None };
    let id = bsk_proto::stat::equipment_cooldown(slot.index);
    let mut remaining = me.stat_int_remaining(id, now).unwrap_or(0);
    let mut total = me.stat_int(id).unwrap_or(0).max(0);
    if slot.index == 1 && ability_ms > remaining {
        remaining = ability_ms;
        total = data.objects.get(&(slot.item as u16)).map_or(ability_ms, |item| (item.xml.number("Cooldown", 0.5) * 1000.0) as i32).max(ability_ms);
    }
    (remaining > 0).then_some((remaining, total.max(remaining)))
}

fn draw_slot_cooldown(ui: &mut Ui, r: [f32; 4], remaining: i32, total: i32, s: f32) {
    let [x, y, w, h] = r;
    let side = w.min(h);
    let cx = x + w / 2.0;
    let cy = y + h / 2.0;
    let ratio = (remaining as f32 / total.max(1) as f32).clamp(0.0, 1.0);
    theme::fill(ui.renderer, [x + s, y + s, w - 2.0 * s, h - 2.0 * s], 5.0 * s, color::BACKGROUND, 0.72);
    draw_cooldown_ring(ui.renderer, cx, cy, side * 0.39, 2.2 * s, 1.0, color::BORDER_HI, 0.72);
    let ring_color = if remaining <= 1_000 { color::GOLD } else { color::ACCENT_HI };
    draw_cooldown_ring(ui.renderer, cx, cy, side * 0.39, 2.2 * s, ratio, ring_color, 1.0);

    let label = cooldown_label(remaining);
    let label_size = ui.fit_size(&label, side * 0.62, (14.0 * s).max(8.0), true);
    let label_w = ui.measure(&label, label_size, true);
    let badge = [cx - side * 0.34, cy - 8.5 * s, side * 0.68, 17.0 * s];
    theme::fill(ui.renderer, badge, 7.0 * s, color::BACKGROUND, 0.93);
    ui.label(&label, cx - label_w / 2.0, cy - label_size * 0.58, label_size, true, color::TEXT);
}

fn cooldown_label(remaining: i32) -> String {
    if remaining < 1_000 {
        let tenths = (remaining.max(1).saturating_add(99) / 100).min(9);
        format!("0.{tenths}")
    } else {
        (remaining.saturating_add(999) / 1_000).to_string()
    }
}

fn draw_cooldown_ring(renderer: &mut Renderer, cx: f32, cy: f32, radius: f32, width: f32, fraction: f32, rgb: u32, alpha: f32) {
    let fraction = fraction.clamp(0.0, 1.0);
    if fraction <= 0.0 || radius <= width / 2.0 {
        return;
    }
    const SEGMENTS: usize = 48;
    let count = (SEGMENTS as f32 * fraction).ceil() as usize;
    let sweep = std::f32::consts::TAU * fraction;
    let step = sweep / count as f32;
    let inner = radius - width;
    let c = bsk_render::rgb_f32(rgb);
    let color = [c[0], c[1], c[2], alpha];
    let white = renderer.white();
    for i in 0..count {
        let a0 = -std::f32::consts::FRAC_PI_2 + i as f32 * step;
        let a1 = a0 + step;
        let (sin0, cos0, sin1, cos1) = (a0.sin(), a0.cos(), a1.sin(), a1.cos());
        let points = [
            [cx + cos0 * radius, cy + sin0 * radius],
            [cx + cos1 * radius, cy + sin1 * radius],
            [cx + cos1 * inner, cy + sin1 * inner],
            [cx + cos0 * inner, cy + sin0 * inner],
        ];
        renderer.triangle_colors(white, [points[0], points[1], points[2]], [[0.5, 0.5]; 3], [color; 3]);
        renderer.triangle_colors(white, [points[0], points[2], points[3]], [[0.5, 0.5]; 3], [color; 3]);
    }
}

/// The marks of an item from its slot's data (`ItemData` JSON): its imprints and its corruption.
pub(crate) fn draw_data_marks(ui: &mut Ui, item_data: &str, r: [f32; 4], s: f32) {
    let corrupted = bsk_data::imprint::corruption(item_data) != [0; 4];
    draw_item_marks(ui, bsk_data::imprint::parse(item_data), corrupted, r, s);
}

/// The purple of corruption (the Cosmic Anvil): its part of the slot's ring, its tooltip section
/// and the anvil's.
pub const CORRUPTED: u32 = 0xA040FF;

/// An item's imprints and corruption as a border round its slot `r`: a band at the slot's edge in
/// a colour for each it carries, a thin gold line inside it, in the order Offensive (red),
/// Defensive (green), Misc (orange), Apotheosis (light blue) and corruption (purple, good or bad),
/// so up to five. One goes all the way round; two share it half and half, left and right; three
/// take the top's two halves and the bottom; four a quarter each, red at the top left and the last
/// at the bottom right (`theme::part_of`); five a fifth each, clockwise from red at the upper left
/// to purple on the left side (`theme::FIVE_CUTS`). Gold lines part them. Nothing when it has none.
pub(crate) fn draw_item_marks(ui: &mut Ui, imprints: [u32; 4], corrupted: bool, r: [f32; 4], s: f32) {
    use bsk_data::imprint::Kind;
    let mut colours: Vec<(u32, f32)> = Kind::ALL.into_iter().filter(|&k| imprints[k as usize] != 0).map(|k| (k.color(), 1.0)).collect();
    if corrupted {
        colours.push((CORRUPTED, 1.0));
    }
    if colours.is_empty() {
        return;
    }
    let gold = s.round().max(1.0);
    let band = (2.0 * s).round().max(2.0);
    let all = band + gold;
    let r = [r[0].round(), r[1].round(), r[2].round(), r[3].round()];
    let radius = (5.0 * s).max(all);
    // the colours at the edge, a gold line inside them, gold between them
    theme::split_ring(ui.renderer, r, radius, band, &colours);
    theme::split_ring(ui.renderer, [r[0] + band, r[1] + band, r[2] - 2.0 * band, r[3] - 2.0 * band], radius - band, gold, &[(color::GOLD, 1.0)]);
    // a gold line across the band where two parts meet: upright on the top and bottom, flat on the sides
    let across = |(p, flat): ([f32; 2], bool)| {
        if flat {
            let y = if p[1] < r[1] + r[3] / 2.0 { r[1] } else { r[1] + r[3] - band };
            [(p[0] - gold / 2.0).round(), y, gold, band]
        } else {
            let x = if p[0] < r[0] + r[2] / 2.0 { r[0] } else { r[0] + r[2] - band };
            [x, (p[1] - gold / 2.0).round(), band, gold]
        }
    };
    let (top, bottom, left, right) = (
        across(([r[0] + r[2] / 2.0, r[1]], true)),
        across(([r[0] + r[2] / 2.0, r[1] + r[3]], true)),
        across(([r[0], r[1] + r[3] / 2.0], false)),
        across(([r[0] + r[2], r[1] + r[3] / 2.0], false)),
    );
    let lines: Vec<[f32; 4]> = match colours.len() {
        1 => vec![],
        2 => vec![top, bottom],
        3 => vec![top, left, right],
        4 => vec![top, bottom, left, right],
        _ => theme::five_cuts(r).into_iter().map(across).collect(),
    };
    for l in lines {
        theme::fill(ui.renderer, l, 0.0, color::GOLD, 1.0);
    }
}

/// The Corruption section of an item's tooltip (the Cosmic Anvil): each value it moved, better in
/// green and worse in red, and a staff's reversed shots. Nothing when it's not corrupted.
pub fn corruption_lines(data: &GameData, item: i32, corruption: [i32; 4], reversed: bool) -> Vec<Line> {
    let mut lines = Vec::new();
    // any gear the anvil took (Enthroned, or untiered in December), never a Realmforged item
    if corruption == [0; 4] && !reversed || !data.objects.get(&(item as u16)).is_some_and(|d| !d.xml.has("Realmforged")) {
        return lines;
    }
    lines.push(Line::gap());
    lines.push(Line { band: Some(CORRUPTED), ..Line::new(tr("Corruption"), 13.0, true, CORRUPTED) });
    let rows = [
        (tr("Damage"), corruption[0], "%"),
        (tr("Range"), corruption[1], "%"),
        (tr("Rate of Fire"), corruption[2] * 2, "%"),
        (tr("Stats"), corruption[3], ""),
    ];
    for (label, value, unit) in rows {
        if value != 0 {
            let colour = if value > 0 { color::GOOD } else { color::DANGER };
            lines.push(Line::stat(label, &format!("{value:+}{unit}"), colour));
        }
    }
    if reversed {
        lines.push(Line::new(tr("Reversed: its shots fly from the end of their range back to you."), 11.0, true, CORRUPTED));
    }
    lines
}

/// A Realmforged item's colour in its tooltip: the realm's violet-gold.
pub const REALMFORGED: u32 = 0xE8B8FF;

/// The Realmforged section of an item's tooltip (`bsk_data::realm`): the form it was forged in
/// and what it does, its temper and whether it has awakened, the other form it can be re-formed
/// into, who forged it, its Chronicle and the Realm Bond. A line's UT gets a line on what the
/// Realmforge makes of it. `item_data` is its slot's data; `bond` whether we're in a realm.
pub fn realm_lines(data: &GameData, item: i32, item_data: &str, bond: bool) -> Vec<Line> {
    use bsk_data::realm;
    let mut lines = Vec::new();
    let Some(desc) = data.objects.get(&(item as u16)) else { return lines };
    let xml = &desc.xml;
    let Some((_, _, _, forged)) = realm::line(xml) else { return lines };
    if !xml.has("Realmforged") {
        lines.push(Line::gap());
        lines.push(Line::new(&tf!("The Realmforge makes it into the {item}.", item = forged), 12.0, false, REALMFORGED));
        return lines;
    }
    lines.push(Line::gap());
    lines.push(Line { band: Some(REALMFORGED), ..Line::new(tr("Realmforged"), 13.0, true, REALMFORGED) });
    let forms = realm::forms(xml);
    let chosen = realm::form(item_data);
    let temper = realm::temper(item_data);
    if let Some(&(name, what, awakened)) = forms.get(chosen) {
        lines.push(Line::new(name, 13.0, true, color::GOLD));
        lines.push(Line::new(what, 12.0, false, DESCRIPTION));
        if realm::awakened(temper) {
            lines.push(Line::new(&tf!("Awakened: {what}", what = awakened), 12.0, false, color::GOOD));
        } else {
            lines.push(Line::new(&tf!("Awakens at rank III: {what}", what = awakened), 12.0, false, ATTR));
        }
    }
    let ranks = ["", "I", "II", "III", "IV", "V"];
    let rank = if temper > 0 { tf!("Tempered to rank {rank} of V", rank = ranks[temper as usize]) } else { tr("Not tempered yet").to_owned() };
    lines.push(Line::new(&rank, 12.0, false, if temper > 0 { VALUE } else { ATTR }));
    if let Some(&(other, _, _)) = forms.get(1 - chosen) {
        lines.push(Line::new(&tf!("Can be re-formed into {form} at the Realmforge.", form = other), 11.0, false, ATTR));
    }
    let [events, gods, realms] = realm::chronicle(item_data);
    let m = realm::milestone(events);
    if m > 0 {
        lines.push(Line::new(&tf!("{title}: {events} event bosses defeated", title = realm::MILESTONES[m - 1].1, events), 12.0, true, color::GOLD));
    }
    if events + gods + realms > 0 {
        lines.push(Line::new(&tf!("Chronicle: {events} event bosses, {gods} gods, {realms} realms closed", events, gods, realms), 11.0, false, ATTR));
    }
    if let Some(name) = realm::forger(item_data) {
        lines.push(Line::new(&tf!("Forged by {name}", name), 11.0, false, ATTR));
    }
    let weapon = desc.xml.has("Projectile") && !desc.xml.has("Activate");
    let bond_text = if weapon {
        tf!("Realm Bond: +{damage}% damage and +{power}% to its power in a realm", damage = realm::BOND_DAMAGE, power = realm::BOND_POWER)
    } else {
        tf!("Realm Bond: +{power}% to its power in a realm", power = realm::BOND_POWER)
    };
    lines.push(Line::new(&bond_text, 11.0, false, if bond { color::GOOD } else { ATTR }));
    lines
}

/// How far in from a slot's edge its contents start when it carries imprints (their border).
pub(crate) fn imprint_border(s: f32) -> f32 {
    (2.0 * s).round().max(2.0) + s.round().max(1.0)
}

/// The Imprints section at the foot of an item's tooltip: a bar with its title, each imprint's
/// name in its colour and what it does, then a bar with what they change on the item (its numbers
/// before and after). Imprints only work on Enthroned gear.
pub fn imprint_lines(data: &GameData, item: i32, imprints: [u32; 4], me: Option<&GameObj>) -> Vec<Line> {
    use bsk_data::imprint::{self, Kind};
    let mut lines = Vec::new();
    let Some(desc) = data.objects.get(&(item as u16)) else { return lines };
    let slot_type = desc.xml.int("SlotType", 0);
    let mut fitting = [0u32; 4];
    for kind in Kind::ALL {
        let value = imprints[kind as usize];
        let Some(imp) = imprint::get(value as i64) else { continue };
        if lines.is_empty() {
            lines.push(Line::gap());
            lines.push(Line { band: Some(color::GOLD), ..Line::new(tr("Imprints"), 13.0, true, color::GOLD) });
        }
        let works = imp.fits(slot_type) && desc.xml.has("Ascended");
        if works {
            fitting[kind as usize] = value;
        }
        let kind_name = tr(kind.name());
        let name = if works { format!("{} ({kind_name})", imp.name) } else { tf!("{imprint} ({kind}, does nothing here)", imprint = imp.name, kind = kind_name) };
        lines.push(Line::new(&name, 12.0, true, if works { kind.color() } else { color::TEXT_MUTED }));
        lines.push(Line::new(imp.description, 11.0, false, color::TEXT_DIM));
        // the Apotheosis of Balance's stats
        if let Some((up, [a, b])) = imp.picks().then(|| imprint::choice(value)).flatten() {
            let name = |i: u8| stat_name(STAT_IDS[i as usize]);
            lines.push(Line::new(&tf!("Raises {stat}; lowers {a} and {b}", stat = name(up), a = name(a), b = name(b)), 11.0, true, kind.color()));
        }
    }
    if lines.is_empty() {
        return lines;
    }
    // what they change: the weapon's shots, and the stats
    let mut diff: Vec<Line> = Vec::new();
    let arrow = |label: &str, before: String, after: String| Line {
        pieces: vec![(format!("{label}: "), ATTR), (before, color::TEXT_DIM), ("  ->  ".to_owned(), ATTR), (after, color::GOOD)],
        size: 12.0,
        bold: false,
        centred: false,
        band: None,
    };
    let shot = imprint::Shot::of(fitting, slot_type, desc.num_projectiles());
    if let Some(p) = desc.projectiles.get(&0) {
        if !shot.damage_percents.is_empty() {
            diff.push(arrow(
                tr("Damage"),
                format!("{} - {}", p.min_damage, p.max_damage),
                format!("{} - {}", shot.damage(p.min_damage), shot.damage(p.max_damage)),
            ));
        }
        let life = shot.lifetime(p.speed, p.lifetime);
        if life != p.lifetime {
            let range = |l: i32| format!("{}", (p.speed as f64 * l as f64 / 10000.0 * 100.0).round() / 100.0);
            diff.push(arrow(tr("Range"), range(p.lifetime), range(life)));
        }
        if shot.num_projectiles(desc.num_projectiles()) != desc.num_projectiles() {
            diff.push(arrow(tr("Shots"), desc.num_projectiles().to_string(), "1".to_owned()));
        }
        if shot.rate_mult != 1.0 {
            let rof = desc.rate_of_fire();
            diff.push(arrow(tr("Rate of Fire"), format!("{:.0}%", rof * 100.0), format!("{:.0}%", rof * shot.rate_mult * 100.0)));
        }
        if shot.no_pierce {
            diff.push(Line::new(tr("Shots no longer pierce"), 12.0, false, color::DANGER));
        }
    }
    // the stats they add, by stat id, in the order they're first added
    let mut added: Vec<(i32, i32)> = Vec::new();
    let mut add = |stat: i32, n: i32| match added.iter_mut().find(|(s, _)| *s == stat) {
        Some((_, v)) => *v += n,
        None => added.push((stat, n)),
    };
    let own = |stat: i32| desc.xml.children_named("ActivateOnEquip").filter(|e| e.attr_int("stat", -1) == stat).map(|e| e.attr_int("amount", 0)).sum::<i32>();
    let guarded = fitting.iter().any(|&v| imprint::id_of(v) == imprint::GUARDIAN_ANGEL);
    for &value in &fitting {
        match imprint::id_of(value) {
            imprint::VIGOR => add(0, 25),
            imprint::BULWARK => {
                add(21, 5);
                add(0, 15);
            }
            imprint::BATTLE_MAGE => add(21, imprint::BATTLE_MAGE_DEFENSE),
            // half again of the ring's own
            imprint::ASCENDANT_MIGHT if !guarded => [20, 22, 28].into_iter().for_each(|st| add(st, own(st).max(0) / 2)),
            imprint::ASCENDANT_WARD if !guarded => [21, 26, 27].into_iter().for_each(|st| add(st, own(st).max(0) / 2)),
            _ => {}
        }
    }
    for (stat, n) in added.into_iter().filter(|&(_, n)| n != 0) {
        diff.push(Line::new(&tf!("+{n} {stat}", n, stat = stat_name(stat)), 12.0, false, color::GOOD));
    }
    // the Apotheosis imprint's share of the player's stats, with their gear as it is now
    if let Some(change) = me.and_then(|me| apotheosis_change(data, me, item, fitting[Kind::Apotheosis as usize])) {
        diff.extend(stat_change_lines(change));
    }
    if guarded {
        diff.push(Line::new(tr("Its own stats become +20 Maximum HP and +1 to every other stat"), 12.0, false, color::DANGER));
    }
    if !diff.is_empty() {
        lines.push(Line { band: Some(color::ACCENT), ..Line::new(tr("With imprints"), 12.0, true, color::TEXT) });
        lines.extend(diff);
    }
    lines
}

/// The boost stat ids by stat index (as [`STAT_IDS`]).
const BOOST_IDS: [u8; 8] = [
    stat::MAX_HP_BOOST,
    stat::MAX_MP_BOOST,
    stat::ATTACK_BOOST,
    stat::DEFENSE_BOOST,
    stat::SPEED_BOOST,
    stat::DEXTERITY_BOOST,
    stat::VITALITY_BOOST,
    stat::WISDOM_BOOST,
];

/// What an item adds to a stat (its `ActivateOnEquip` IncrementStat, by stat id).
fn own_stat(data: &GameData, item: i32, stat: i32) -> i32 {
    data.objects.get(&(item as u16)).map_or(0, |d| {
        d.xml
            .children_named("ActivateOnEquip")
            .filter(|a| a.text.trim() == "IncrementStat" && a.attr_int("stat", -1) == stat)
            .map(|a| a.attr_int("amount", 0))
            .sum()
    })
}

/// What an Apotheosis imprint (a stored value) on an item does to the player's stats, by stat
/// index: worn, with the rest of their gear and boosts as they are now (an item not worn taking the
/// place of the one worn in its slot). None when it's no Apotheosis imprint or doesn't work there.
/// The server scales the boosts last (`BoostStatManager.ApplyImprintScaling`), so what gear adds
/// before that is worked back from the stats shown.
pub fn apotheosis_change(data: &GameData, me: &GameObj, item: i32, value: u32) -> Option<[i32; 8]> {
    use bsk_data::imprint::{self, Kind, Scaling};
    let imp = imprint::get(value as i64).filter(|i| i.kind == Kind::Apotheosis)?;
    let slot = match imp.id {
        imprint::APOTHEOSIS_OF_MIGHT => 0,
        imprint::APOTHEOSIS_OF_WARD => 2,
        _ => 3,
    };
    let works = |item: i32, value: u32| {
        data.objects.get(&(item as u16)).is_some_and(|d| d.xml.has("Ascended") && imprint::get(value as i64).is_some_and(|i| i.fits(d.xml.int("SlotType", 0))))
    };
    if !works(item, value) {
        return None;
    }
    let worn = |s: u8| me.stat_int(slot_stat(s)).filter(|&t| t > 0);
    // the scaling the stats show now, and without the slot's
    let (mut now, mut others) = (Scaling::default(), Scaling::default());
    for s in 0..4u8 {
        let Some(t) = worn(s) else { continue };
        for v in slot_imprints(me, s) {
            if imprint::get(v as i64).is_some_and(|i| i.kind == Kind::Apotheosis) && works(t, v) {
                now.add(v);
                if s != slot {
                    others.add(v);
                }
            }
        }
    }
    let mut with = others;
    with.add(value);
    let swapped = worn(slot) != Some(item);
    let mut out = [0; 8];
    for (i, o) in out.iter_mut().enumerate() {
        let shown = me.stat_int(BOOST_IDS[i]).unwrap_or(0);
        let base = me.stat_int(STAT_IDS[i] as u8).unwrap_or(0) - shown;
        let mut added = now.unboost(i, base, shown);
        if swapped {
            added += own_stat(data, item, STAT_IDS[i]) - worn(slot).map_or(0, |t| own_stat(data, t, STAT_IDS[i]));
        }
        *o = with.boost(i, base, added) - others.boost(i, base, added);
    }
    Some(out)
}

/// A line for each stat a change raises (green) or lowers (red).
fn stat_change_lines(change: [i32; 8]) -> Vec<Line> {
    let mut lines = Vec::new();
    for (i, n) in change.into_iter().enumerate().filter(|&(_, n)| n != 0) {
        let stat = stat_name(STAT_IDS[i]);
        lines.push(if n > 0 {
            Line::new(&tf!("+{n} {stat}", n, stat), 12.0, false, color::GOOD)
        } else {
            Line::new(&tf!("-{n} {stat}", n = -n, stat), 12.0, false, color::DANGER)
        });
    }
    lines
}

/// The player's portrait (`Player.getPortrait`): the class (or skin) standing, dyed.
fn draw_portrait(ui: &mut Ui, lay: &Layout, me: &GameObj, cx: f32, cy: f32) {
    draw_character(ui, me, cx, cy, ((60.0 * lay.s * 0.8).round() as i32).max(1));
}

/// A player's character small enough for a list row (the 8-pixel sprite at about twice size).
pub fn draw_mini_portrait(ui: &mut Ui, p: &GameObj, cx: f32, cy: f32, s: f32) {
    draw_character(ui, p, cx, cy, (((40.0 * s) / 5.0).round() as i32 * 5).max(5));
}

/// `p`'s class (or skin) standing, dyed, centred on (cx, cy), redrawn at `size` (100 = ×5).
fn draw_character(ui: &mut Ui, me: &GameObj, cx: f32, cy: f32, size: i32) {
    let skin = me.stat_int(stat::TEXTURE).filter(|&t| t != 0).and_then(|t| ui.data.objects.get(&(t as u16)));
    let Some(desc) = skin.or_else(|| ui.data.objects.get(&me.object_type)) else { return };
    let TextureRef::Animated { set, index } = &desc.texture.pick(0).main else { return };
    let Some(src) = ui.sprites.char_src(set, *index, 0, 0) else { return };
    let dye = ui.sprites.char_mask_src(set, *index, 0, 0).map(|mask| Dye {
        mask,
        tex1: me.stat_int(stat::TEX1).unwrap_or(0),
        tex2: me.stat_int(stat::TEX2).unwrap_or(0),
    });
    // Redrawn at the size it shows, centred on the sprite (see `item_icon`).
    let size = crate::redraw::fit_char(size, src);
    let Some(icon) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, dye) else { return };
    let (w, h) = (icon.w as f32, icon.h as f32);
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), Tint::NONE);
}

/// A status bar: a rounded dark track, a shaded fill, the label at the left and the numbers at
/// the right.
/// `boost` is what items add to the maximum, shown after it in dark green (red if negative);
/// `maxed` colours the numbers (`max_tone`).
#[allow(clippy::too_many_arguments)]
fn status_bar(ui: &mut Ui, lay: &Layout, x: f32, y: f32, label: &str, value: i32, max: i32, c: u32, boost: i32, maxed: Option<u32>, ward: i32) {
    let s = lay.s;
    let (w, h) = (176.0 * s, 18.0 * s);
    let r = [x, y, w, h];
    theme::frame(ui.renderer, r, 5.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::TRACK, 1.0), (theme::shade(color::TRACK, 0.08), 1.0)));
    // no goal left (fame once the class's stars are all earned, the server's next goal 0): full,
    // and only the count
    let goal = max > 0;
    let frac = if goal { (value as f32 / max as f32).clamp(0.0, 1.0) } else { 1.0 };
    let inner = [x + s, y + s, (w - 2.0 * s) * frac, h - 2.0 * s];
    if inner[2] > 1.0 {
        theme::rounded(ui.renderer, inner, 4.0 * s, (theme::shade(c, 0.25), 1.0), (theme::shade(c, -0.2), 1.0));
        theme::fill(ui.renderer, [inner[0] + 2.0 * s, inner[1] + s, (inner[2] - 4.0 * s).max(0.0), inner[3] * 0.35], 2.0 * s, 0xFFFFFF, 0.14);
    }
    // the Father's ward: a grey layer over the top of the health (`ward.rs`)
    if let Some(cover) = crate::ward::cover(max, ward) {
        let wr = [x + s, y + s, (w - 2.0 * s) * cover, (h - 2.0 * s) * crate::ward::LAYER];
        if wr[2] > 1.0 {
            theme::rounded(ui.renderer, wr, 4.0 * s, (crate::ward::BAR_LIGHT, 1.0), (theme::shade(crate::ward::BAR, -0.25), 1.0));
            theme::fill(ui.renderer, [wr[0] + s, wr[1] + s, (wr[2] - 2.0 * s).max(0.0), wr[3] * 0.35], 2.0 * s, 0xFFFFFF, 0.3);
        }
    }
    let size = lay.font(11.0);
    let ty = y + (h - size * 1.22) / 2.0;
    ui.label(label, x + 6.0 * s, ty, size, true, color::TEXT);
    if ward > 0 {
        let lw = ui.measure(label, size, true);
        ui.label(&format!("+{ward}"), x + 10.0 * s + lw, ty, size, true, crate::ward::BAR_LIGHT);
    }
    let (v, m) = if goal { (format!("{value} / "), max.to_string()) } else { (value.to_string(), String::new()) };
    let b = if boost != 0 { format!(" {boost:+}") } else { String::new() };
    let small = lay.font(9.5);
    let (vw, mw, bw) = (ui.measure(&v, size, true), ui.measure(&m, size, true), ui.measure(&b, small, true));
    let mut tx = x + w - vw - mw - bw - 6.0 * s;
    ui.label(&v, tx, ty, size, true, maxed.unwrap_or(color::TEXT));
    tx += vw;
    ui.label(&m, tx, ty, size, true, maxed.unwrap_or(color::TEXT));
    tx += mw;
    if boost != 0 {
        // Dark, so it reads over the bar's colour.
        ui.label(&b, tx, y + (h - small * 1.22) / 2.0, small, true, if boost > 0 { 0x0F5A22 } else { 0x6A0F0F });
    }
}

/// `MiniMap.draw` at its first zoom (4 units a tile), north up, the player's arrow turned with
/// the camera. Static objects that fill their square show their colour over the ground.
/// `c` taken `k` of the way toward `to` (both 0xRRGGBB).
fn fade_toward(c: u32, to: u32, k: f32) -> u32 {
    let ch = |v: u32, s: u32| -> u32 {
        let (a, b) = (((v >> s) & 0xFF) as f32, ((to >> s) & 0xFF) as f32);
        ((a + (b - a) * k).round() as u32) << s
    };
    ch(c, 16) | ch(c, 8) | ch(c, 0)
}

fn draw_minimap(ui: &mut Ui, lay: &Layout, world: &World, colors: &mut MapColors, mini: &MiniView) {
    let [x0, y0, side, _] = mini.rect;
    ui.rect(x0, y0, side, side, MINIMAP_FILL, 1.0);
    // Zoomed far out, a cell covers several tiles (each at least two pixels wide).
    let step = ((2.0 / mini.zoom).ceil() as i32).max(1);
    let zoom = mini.zoom * step as f32;
    let half = (side / 2.0 / mini.zoom).ceil() as i32 + step;
    let (cx, cy) = (mini.cx, mini.cy);
    let to_map = |x: f64, y: f64| mini.to_map(x, y);
    let (tx, ty) = ((cx.floor() as i32).div_euclid(step) * step, (cy.floor() as i32).div_euclid(step) * step);
    // Static objects that fill their square, by cell of the box (u32::MAX: none).
    let cells = (2 * half / step + 1) as usize;
    let mut marks = vec![u32::MAX; cells * cells];
    let cell_of = |x: i32, y: i32| -> Option<usize> {
        let (dx, dy) = (x - (tx - half), y - (ty - half));
        (dx >= 0 && dy >= 0 && dx % step == 0 && dy % step == 0 && (dx / step) < cells as i32 && (dy / step) < cells as i32)
            .then(|| (dy / step) as usize * cells + (dx / step) as usize)
    };
    // On stacked floors (the Nexus islands), our floor's ground, and where it has none the
    // ground of the floors above and below it, faded, so the other islands show as outlines.
    let layered = world.levels.is_some();
    let my_level = world.player().map_or(0, |p| p.level);
    let floors = world.level_count() as u8;
    let ground_at = |x: i32, y: i32| -> Option<(u16, bool)> {
        if !layered {
            return world.tile(x, y).map(|t| (t, false));
        }
        world
            .level_tile(my_level, x, y)
            .map(|t| (t, false))
            .or_else(|| (0..floors).rev().filter(|&l| l != my_level).find_map(|l| world.level_tile(l, x, y)).map(|t| (t, true)))
    };
    for o in world.objects.values() {
        if layered && o.level != my_level {
            continue;
        }
        if let Some(d) = ui.data.objects.get(&o.object_type) {
            if d.is_static && d.occupy_square && !d.no_mini_map {
                if let Some(i) = cell_of(o.x.floor() as i32, o.y.floor() as i32) {
                    marks[i] = colors.object(ui, o.object_type);
                }
            }
        }
    }
    // Each row as runs of one colour, one rectangle a run.
    for (row, y) in (ty - half..=ty + half).step_by(step as usize).enumerate() {
        let mut run: Option<([f32; 4], u32)> = None;
        for (col, x) in (tx - half..=tx + half).step_by(step as usize).enumerate() {
            let cell = ground_at(x, y).and_then(|(tile, other)| {
                let (px, py) = to_map(x as f64, y as f64);
                // Whole tiles only, clipped to the box.
                let (l, t) = (px.max(x0), py.max(y0));
                let (r, b) = ((px + zoom).min(x0 + side), (py + zoom).min(y0 + side));
                if r <= l || b <= t {
                    return None;
                }
                let mark = marks.get(row * cells + col).copied().unwrap_or(u32::MAX);
                let color = if other {
                    fade_toward(colors.tile(ui, tile), MINIMAP_FILL, 0.6)
                } else if mark != u32::MAX {
                    mark
                } else {
                    colors.tile(ui, tile)
                };
                Some(([l, t, r, b], color))
            });
            match (&mut run, cell) {
                (Some((rr, rc)), Some((c, color))) if *rc == color && rr[1] == c[1] && rr[3] == c[3] && rr[2] == c[0] => rr[2] = c[2],
                (_, next) => {
                    if let Some(([l, t, r, b], color)) = run {
                        ui.rect(l, t, r - l, b - t, color, 1.0);
                    }
                    run = next;
                }
            }
        }
        if let Some(([l, t, r, b], color)) = run {
            ui.rect(l, t, r - l, b - t, color, 1.0);
        }
    }
    // Enemies red, other characters their colour, portals blue; at the box's edge when out of
    // it. Players come last, over the realm's marks (draw_minimap_top).
    for o in world.objects.values() {
        if Some(o.id) == world.me {
            continue;
        }
        let Some(d) = ui.data.objects.get(&o.object_type) else { continue };
        if d.no_mini_map || d.player {
            continue;
        }
        let color = if d.class == ObjectClass::Character {
            if d.enemy { 0xFF0000 } else { colors.object(ui, o.object_type) }
        } else if matches!(d.class, ObjectClass::Portal | ObjectClass::GuildHallPortal) {
            0x0000FF
        } else {
            continue;
        };
        let (px, py) = to_map(o.x, o.y);
        let d2 = 2.0 * lay.s;
        let (px, py) = (px.clamp(x0 + d2, x0 + side - d2), py.clamp(y0 + d2, y0 + side - d2));
        ui.rect(px - d2, py - d2, 2.0 * d2, 2.0 * d2, color, 1.0);
    }
}

/// While the bag preview key is held: over each loot bag in view, a row of the items in it.
pub fn draw_bag_previews(ui: &mut Ui, world: &World, camera: &crate::view::Camera, s: f32) {
    let icon = 26.0 * s;
    let pad = 3.0 * s;
    for o in world.objects.values() {
        if !ui.data.objects.get(&o.object_type).is_some_and(|d| d.class == ObjectClass::Container && d.xml.has("Loot")) {
            continue;
        }
        let items: Vec<i32> = (0..8u8).map(|i| o.stat_int(slot_stat(i)).unwrap_or(-1)).filter(|&t| t > 0).collect();
        if items.is_empty() {
            continue;
        }
        // above the bag, which stands about a tile tall
        let [bx, by] = camera.to_screen(o.x, o.y, o.z + 1.0);
        let w = items.len() as f32 * icon + 2.0 * pad;
        let r = [(bx - w / 2.0).round(), (by - icon - 2.0 * pad - 4.0 * s).round(), w, icon + 2.0 * pad];
        theme::frame(ui.renderer, r, 4.0 * s, s.max(1.0), (color::BORDER, 0.95), ((0x000000, 0.75), (0x000000, 0.75)));
        for (i, &item) in items.iter().enumerate() {
            let cx = r[0] + pad + icon * (i as f32 + 0.5);
            ui.item_icon(item, 40, cx, r[1] + r[3] / 2.0, s);
        }
    }
}

/// The minimap's top layer, over the realm's marks (events::draw_minimap_marks): the player's
/// quest in a red box, the other players in yellow, outlined so they stand out, and the player.
pub fn draw_minimap_top(ui: &mut Ui, lay: &Layout, world: &World, camera_angle: f64, mini: &MiniView, quest: Option<i32>) {
    let Some(me) = world.player() else { return };
    let [x0, y0, side, _] = mini.rect;
    let s = lay.s;
    let edge = |(px, py): (f32, f32), d: f32| (px.clamp(x0 + d, x0 + side - d), py.clamp(y0 + d, y0 + side - d));
    if let Some(q) = quest.and_then(|id| world.objects.get(&id)) {
        let d = 4.5 * s;
        let (px, py) = edge(mini.to_map(q.x, q.y), d);
        ui.rect(px - d - s, py - d - s, 2.0 * (d + s), 2.0 * (d + s), 0x000000, 0.85);
        ui.rect(px - d, py - d, 2.0 * d, 2.0 * d, 0xE02020, 1.0);
    }
    for o in world.objects.values() {
        if Some(o.id) == world.me || !ui.data.objects.get(&o.object_type).is_some_and(|d| d.player && !d.no_mini_map) {
            continue;
        }
        let d = 2.5 * s;
        let (px, py) = edge(mini.to_map(o.x, o.y), d + s);
        ui.rect(px - d - s, py - d - s, 2.0 * (d + s), 2.0 * (d + s), 0x000000, 0.9);
        ui.rect(px - d, py - d, 2.0 * d, 2.0 * d, 0xFFFF00, 1.0);
    }
    // The player: lofiInterface 54 tinted blue, pointing the way the camera faces.
    let (px, py) = mini.to_map(me.x, me.y);
    if let Some(arrow) = ui.sprites.tile("lofiInterface", 54) {
        let (w, h) = (8.0 * lay.s, 32.0 * lay.s);
        let quad = Quad::rotated(px, py, w, h, camera_angle as f32);
        ui.renderer.sprite(arrow, quad, Tint { mul: [0.0, 0.0, 1.0, 1.0], add: [0.0; 3] });
    } else {
        ui.rect(px - 2.0 * lay.s, py - 2.0 * lay.s, 4.0 * lay.s, 4.0 * lay.s, 0x0000FF, 1.0);
    }
}

/// Drawn over everything: the item being dragged, and the tooltip for what's under the mouse.
pub fn draw_overlay(ui: &mut Ui, lay: &Layout, world: &World, panel: &Panel, state: &HudState, mouse: (f64, f64)) {
    let (mx, my) = (mouse.0 as f32, mouse.1 as f32);
    if let Some(drag) = state.drag {
        ui.item_icon(drag.item, 80, mx, my, lay.s);
        return;
    }
    // The card kept open by a right-click, and the tooltip of the item under the mouse on it.
    if let Some((id, r)) = panel.pinned {
        if let Some(p) = world.objects.get(&id) {
            let pet = pet_of(world, id);
            let stone = draw_player_card(ui, lay, p, pet, r, Some(mouse));
            if inside(r, mouse) {
                let slots = player_card_slots(lay, p, r);
                let slot = (0..4u8).find(|&i| inside(slots[i as usize], mouse));
                let item = slot.map_or(-1, |i| p.stat_int(slot_stat(i)).unwrap_or(-1));
                if let (Some(i), true) = (slot, item > 0) {
                    let imprints = slot_imprints(p, i);
                    let mut lines = item_tooltip_imprinted(ui.data, item, world.player(), SlotKind::Shop, imprints);
                    lines.extend(imprint_lines(ui.data, item, imprints, None));
                    draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
                } else if inside(player_card_pet_slot(lay, p, r), mouse) {
                    match stone {
                        Some(stone) => {
                            let lines = item_tooltip(ui.data, stone, world.player(), SlotKind::Shop);
                            draw_tooltip(ui, lay, &lines, Some(stone), crate::screens::tier_edge(ui.data, stone), mouse);
                        }
                        None if pet.is_none() => draw_key_hint(ui, lay, tr("No pet out"), "", mouse),
                        None => {}
                    }
                } else if let Some(k) = player_card_chips(lay, p, r).iter().position(|c| inside(*c, mouse)) {
                    // the stat's whole value, gear and all (from a server that sends it)
                    if let (label, Some(value)) = card_stats(p)[k] {
                        let line = tf!("{value} {stat}", value, stat = label);
                        let c = stat_tone(p, k + 2).flatten().unwrap_or(color::TEXT);
                        draw_tooltip(ui, lay, &[Line::new(&line, 14.0, true, c)], None, None, mouse);
                    }
                }
                return;
            }
        }
    }
    // A nearby player in the list: who they are, their health, magic and gear (PlayerToolTip).
    let member = panel.buttons.iter().find_map(|(b, r)| match b {
        Button::Member(id) if inside(*r, mouse) => Some(*id),
        _ => None,
    });
    let hovered = |id: i32| panel.pinned.is_none_or(|(p, _)| p != id);
    if let Some(p) = member.filter(|&id| hovered(id)).and_then(|id| world.objects.get(&id)) {
        draw_player_card(ui, lay, p, pet_of(world, p.id), player_card_rect(lay, p, mouse), None);
        return;
    }
    // Players under the mouse on the minimap (`PlayerGroupToolTip`): one is shown in full.
    let near = panel.minimap_players_at(mouse, lay.s);
    if let [(id, _, _)] = near.as_slice() {
        if let Some(p) = world.objects.get(id).filter(|_| hovered(*id)) {
            draw_player_card(ui, lay, p, pet_of(world, p.id), player_card_rect(lay, p, mouse), None);
            return;
        }
    }
    if !near.is_empty() {
        let mut lines = vec![Line::new(tr("Players"), 12.0, true, color::TEXT_DIM)];
        lines.extend(near.iter().map(|(_, name, _)| Line::new(name, 14.0, true, 0xFFFF00)));
        lines.push(Line::new(tr("Click for options"), 11.0, false, color::TEXT_MUTED));
        draw_tooltip(ui, lay, &lines, None, None, mouse);
        return;
    }
    if let Some((r, item)) = panel.shop_icon {
        if item > 0 && inside(r, mouse) {
            let lines = item_tooltip(ui.data, item, world.player(), SlotKind::Shop);
            draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
            return;
        }
    }
    // The inventory and backpack tabs: which is which, and the key that switches, centred.
    // The Quests button, a picture now: what it is and its key.
    if let Some(Button::Quests) = panel.button_at(mouse) {
        draw_key_hint(ui, lay, tr("Quest log"), &state.quests_key, mouse);
        return;
    }
    if let (Some(Button::Pass), Some(p)) = (panel.button_at(mouse), state.pass) {
        let label = tf!("Realm Pass: tier {tier} of {tiers}", tier = p.tier, tiers = p.tiers);
        draw_key_hint(ui, lay, &label, &state.pass_key, mouse);
        return;
    }
    if let Some(Button::Page(p)) = panel.button_at(mouse) {
        if p == Page::Backpack && !panel.has_backpack {
            draw_key_hint(ui, lay, tr("No backpack yet"), "", mouse);
        } else {
            draw_key_hint(ui, lay, if p == Page::Inventory { tr("Inventory") } else { tr("Backpack") }, &state.tabs_key, mouse);
        }
        return;
    }
    let Some(slot) = panel.slot_at(mouse) else { return };
    let me = world.player();
    let lines = if slot.item > 0 {
        let xp = me.filter(|m| m.id == slot.owner).map_or((0, 0, [0; 3]), |m| pet_xp(ui.data, m, slot.index, slot.item));
        let mut lines = item_tooltip_pet(ui.data, slot.item, me, slot.kind, slot.imprints, xp);
        let corrupted = corruption_lines(ui.data, slot.item, slot.corruption, slot.reversed);
        if let Some(n) = slot.doses {
            set_doses(&mut lines, n);
        }
        lines.extend(imprint_lines(ui.data, slot.item, slot.imprints, me.filter(|m| m.id == slot.owner)));
        lines.extend(corrupted);
        let item_data = world.objects.get(&slot.owner).and_then(|o| o.stat_str(slot_data_stat(slot.index))).unwrap_or("");
        lines.extend(realm_lines(ui.data, slot.item, item_data, world.realm_bond));
        lines
    } else {
        let text = match slot.kind {
            SlotKind::Equip(t) => tf!("Empty {slot} Slot", slot = slot_type_name(t)),
            _ => tr("Empty item Slot").to_owned(),
        };
        vec![Line::new(&text, 14.0, false, 0x9B9B9B)]
    };
    let accent = if slot.item > 0 { crate::screens::tier_edge(ui.data, slot.item) } else { None };
    draw_tooltip(ui, lay, &lines, if slot.item > 0 { Some(slot.item) } else { None }, accent, mouse);
}

/// Whether a player's card has a line for their guild.
fn has_guild(p: &GameObj) -> bool {
    p.stat_str(62).is_some_and(|g| !g.is_empty())
}

/// Where a player's card sits, beside the mouse at `mouse`.
fn player_card_rect(lay: &Layout, p: &GameObj, mouse: (f64, f64)) -> [f32; 4] {
    let s = lay.s;
    let (w, h) = (242.0 * s, if has_guild(p) { 189.0 } else { 174.0 } * s);
    let (mut x0, mut y0) = (mouse.0 as f32 + 16.0 * s, mouse.1 as f32 + 8.0 * s);
    if x0 + w > lay.w {
        x0 = mouse.0 as f32 - w - 8.0 * s;
    }
    if y0 + h > lay.h {
        y0 = (lay.h - h).max(0.0);
    }
    [x0.max(0.0), y0, w, h]
}

/// The four equipment slots on a player's card at `r`.
fn player_card_slots(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [[f32; 4]; 4] {
    let s = lay.s;
    let sy = r[1] + if has_guild(p) { 121.0 } else { 106.0 } * s;
    std::array::from_fn(|i| [r[0] + 10.0 * s + i as f32 * 44.0 * s, sy, 40.0 * s, 40.0 * s])
}

/// Their pet's slot on the card, a little apart after the equipment.
fn player_card_pet_slot(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [f32; 4] {
    let s = lay.s;
    let last = player_card_slots(lay, p, r)[3];
    [last[0] + last[2] + 10.0 * s, last[1], 40.0 * s, 40.0 * s]
}

/// The six stats' chips on the card (ATT, DEF, SPD, DEX, VIT, WIS).
fn player_card_chips(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [[f32; 4]; 6] {
    let s = lay.s;
    let pad = 10.0 * s;
    let cw = (r[2] - 2.0 * pad - 5.0 * 4.0 * s) / 6.0;
    let cy = r[1] + pad + if has_guild(p) { 89.0 } else { 74.0 } * s;
    std::array::from_fn(|k| [r[0] + pad + k as f32 * (cw + 4.0 * s), cy, cw, 15.0 * s])
}

/// The six stats' labels and whole values (gear and all), in the chips' order; a value is
/// `None` from a server that doesn't send other players' stats.
fn card_stats(p: &GameObj) -> [(&'static str, Option<i32>); 6] {
    [
        (tr("ATT"), p.stat_int(stat::ATTACK)),
        (tr("DEF"), p.stat_int(stat::DEFENSE)),
        (tr("SPD"), p.stat_int(stat::SPEED)),
        (tr("DEX"), p.stat_int(stat::DEXTERITY)),
        (tr("VIT"), p.stat_int(stat::VITALITY)),
        (tr("WIS"), p.stat_int(stat::WISDOM)),
    ]
}

/// The pet following the player `owner` in `world`, if they have one out.
pub fn pet_of(world: &World, owner: i32) -> Option<&GameObj> {
    world.objects.values().find(|o| o.pet_owner() == Some(owner) && !o.dead)
}

thread_local! {
    /// Each pet's stone (the item whose PermaPet gives it), once looked for; 0 for none.
    static PET_STONES: std::cell::RefCell<HashMap<u16, i32>> = std::cell::RefCell::new(HashMap::new());
}

/// The stone of the pet `pet` (an object type): the item whose PermaPet gives it.
pub fn pet_stone(data: &GameData, pet: u16) -> Option<i32> {
    let stone = PET_STONES.with(|c| {
        *c.borrow_mut().entry(pet).or_insert_with(|| {
            let Some(id) = data.objects.get(&pet).map(|d| d.id.as_str()) else { return 0 };
            data.objects
                .iter()
                .filter(|(_, d)| d.xml.children_named("Activate").any(|a| a.text.trim() == "PermaPet" && a.attr("objectId") == Some(id)))
                .map(|(&t, _)| t as i32)
                .min()
                .unwrap_or(0)
        })
    });
    (stone > 0).then_some(stone)
}

/// A pet's slot at `sr`: the pet itself in it (or empty), lit under the mouse. Its stone, for
/// the tooltip, when the mouse is `over` it.
pub fn draw_pet_slot(ui: &mut Ui, pet: Option<&GameObj>, sr: [f32; 4], over: bool, s: f32) -> Option<i32> {
    let stone = pet.and_then(|p| pet_stone(ui.data, p.object_type));
    ui.slot_box(sr, stone.and_then(|t| crate::screens::tier_edge(ui.data, t)), over && pet.is_some(), s);
    match pet {
        Some(p) => object_icon(ui, p.object_type, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, sr[3] * 0.62),
        None => {}
    }
    stone.filter(|_| over)
}

/// `PlayerToolTip`: a player's character (their skin) beside their name, guild, level and
/// class, health and magic, how far their stats are maxed (gold, orange past it, deep red at the
/// Infernal potions' end), the four items they wear and their pet, in a box at `r`. `mouse` when
/// a right-click keeps it open (the stat under it lit). Their pet's stone, for its tooltip.
fn draw_player_card(ui: &mut Ui, lay: &Layout, p: &GameObj, pet: Option<&GameObj>, r: [f32; 4], mouse: Option<(f64, f64)>) -> Option<i32> {
    let s = lay.s;
    let pinned = mouse.is_some();
    let (w, pad) = (r[2], 10.0 * s);
    theme::shadow(ui.renderer, r, 8.0 * s, 12.0 * s, 0.5);
    theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER_HI, 0.9), ((color::PANEL_TOP, 0.97), (color::PANEL_BOTTOM, 0.98)));
    let (x0, y) = (r[0] + pad, r[1] + pad);
    // their character as they look (skin and dyes), the same size whatever the skin's sprite,
    // left of the name and level
    let portrait = 30.0 * s;
    theme::fill(ui.renderer, [x0, y, portrait, portrait + 2.0 * s], 6.0 * s, color::CHIP, 1.0);
    draw_character(ui, p, x0 + portrait / 2.0, y + portrait / 2.0 + 3.0 * s, (((50.0 * s) / 5.0).round() as i32 * 5).max(5));
    let x = x0 + portrait + 6.0 * s;
    let stat = |id: u8| p.stat_int(id).unwrap_or(0);
    let name = p.name().unwrap_or("?");
    let chosen = stat(56) != 0;
    // (room left for their rank at the top right)
    ui.label_fit(name, x, y, r[0] + w - pad - 44.0 * s - x, lay.font(15.0), true, if chosen { 0xFCDF00 } else { 0xFFFFFF });
    // Their rank (`RankText`), at the top right.
    let stars = stat(30);
    if stars >= 0 {
        let t = stars.to_string();
        let size = lay.font(13.0);
        let tw = ui.measure(&t, size, true);
        let sx = r[0] + w - pad - 8.0 * s;
        crate::stars::icon(ui.renderer, sx, y + 9.0 * s, s, crate::stars::color(stars, crate::stars::class_count(ui.data)));
        ui.label(&t, sx - 12.0 * s - tw, y + 1.0 * s, size, true, crate::stars::GREY);
    }
    let class = ui.data.objects.get(&p.object_type).map_or("", |d| d.display_id.as_str()).to_owned();
    let info = tf!("Level {level} {class}", level = stat(stat::LEVEL), class);
    ui.label_fit(&info, x, y + 20.0 * s, r[0] + w - pad - x, lay.font(11.5), false, color::TEXT_DIM);
    let mut by = y + 36.0 * s;
    let x = x0;
    if let Some(guild) = p.stat_str(62).filter(|_| has_guild(p)) {
        let guild_rank = stat(crate::npc::stat::GUILD_RANK);
        ui.tile_icon("lofiInterfaceBig", crate::npc::rank_icon(guild_rank), 26, x + 7.0 * s, by + 6.5 * s, s);
        ui.label(guild, x + 17.0 * s, by, lay.font(11.0), true, 0xA6FF5D);
        by += 15.0 * s;
    }
    let bar = |ui: &mut Ui, y: f32, label: &str, value: i32, max: i32, c: u32, tone: Option<u32>, ward: i32| {
        let br = [x, y, w - 2.0 * pad, 14.0 * s];
        theme::fill(ui.renderer, br, 4.0 * s, color::TRACK, 1.0);
        let frac = if max > 0 { (value as f32 / max as f32).clamp(0.0, 1.0) } else { 0.0 };
        if frac > 0.0 {
            theme::fill(ui.renderer, [br[0], br[1], br[2] * frac, br[3]], 4.0 * s, c, 1.0);
        }
        // the Father's ward (`ward.rs`)
        if let Some(cover) = crate::ward::cover(max, ward) {
            theme::fill(ui.renderer, [br[0], br[1], br[2] * cover, br[3] * crate::ward::LAYER], 4.0 * s, crate::ward::BAR, 1.0);
        }
        let size = lay.font(10.0);
        let ty = y + (br[3] - size * 1.22) / 2.0;
        ui.label(label, br[0] + 5.0 * s, ty, size, true, color::TEXT);
        let t = format!("{value} / {max}");
        let tw = ui.measure(&t, size, true);
        ui.label(&t, br[0] + br[2] - tw - 5.0 * s, ty, size, true, tone.unwrap_or(color::TEXT));
    };
    let tone = |i: usize| stat_tone(p, i).flatten();
    bar(ui, by, tr("HP"), stat(stat::HP), stat(stat::MAX_HP), 0xE03434, tone(0), stat(crate::ward::WARD));
    bar(ui, by + 18.0 * s, tr("MP"), stat(stat::MP), stat(stat::MAX_MP), 0x3A6FE0, tone(1), 0);
    // the six other stats, each lit in its tone (dim below its maximum); on a card kept open,
    // the one under the mouse shows its value (`draw_overlay`)
    let chips = player_card_chips(lay, p, r);
    let cw = chips[0][2];
    for (k, (label, value)) in card_stats(p).into_iter().enumerate() {
        let cr = chips[k];
        let t = tone(k + 2);
        let lit = value.is_some() && mouse.is_some_and(|m| inside(cr, m));
        theme::fill(ui.renderer, cr, 4.0 * s, t.unwrap_or(color::CHIP), if lit { 0.5 } else if t.is_some() { 0.22 } else { 1.0 });
        let size = lay.font(9.5);
        let lw = ui.measure(label, size, true);
        ui.label(label, cr[0] + (cw - lw) / 2.0, cr[1] + (cr[3] - size * 1.22) / 2.0, size, true, t.unwrap_or(color::TEXT_MUTED));
    }
    // The equipment, in slots.
    let slots = player_card_slots(lay, p, r);
    for i in 0..4u8 {
        let sr = slots[i as usize];
        let item = p.stat_int(slot_stat(i)).unwrap_or(-1);
        ui.slot_box(sr, if item > 0 { crate::screens::tier_edge(ui.data, item) } else { None }, false, s);
        if item > 0 {
            ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
            draw_item_marks(ui, slot_imprints(p, i), slot_corruption(p, i) != [0; 4], sr, s);
        }
    }
    let pet_slot = player_card_pet_slot(lay, p, r);
    draw_pet_slot(ui, pet, pet_slot, mouse.is_some_and(|m| inside(pet_slot, m)), s);
    let stone = pet.and_then(|p| pet_stone(ui.data, p.object_type));
    let hint = if pinned { tr("Hover an item to see it, right-click to close") } else { tr("Right-click to keep open") };
    ui.label(hint, x, slots[0][1] + 44.0 * s, lay.font(10.0), false, color::TEXT_MUTED);
    stone
}

/// One line of a tooltip: one or more pieces, each in its colour.
pub struct Line {
    pieces: Vec<(String, u32)>,
    size: f32,
    bold: bool,
    /// Centred across the box rather than from its left.
    centred: bool,
    /// A bar of this colour across the box behind it (the Imprints section's title and sum).
    band: Option<u32>,
}

impl Line {
    pub(crate) fn new(text: &str, size: f32, bold: bool, color: u32) -> Self {
        Line { pieces: vec![(text.to_owned(), color)], size, bold, centred: false, band: None }
    }

    /// "Label: value", the label in the attribute grey and the value in its own colour.
    fn stat(label: &str, value: &str, color: u32) -> Self {
        Line { pieces: vec![(format!("{label}: "), ATTR), (value.to_owned(), color)], size: 13.0, bold: false, centred: false, band: None }
    }

    /// A little space between the tooltip's parts.
    pub(crate) fn gap() -> Self {
        Line::new("", 5.0, false, ATTR)
    }
}

/// The tooltip's Doses line showing the `left` an item has rather than the full count.
fn set_doses(lines: &mut [Line], left: i32) {
    let label = format!("{}: ", tr("Doses"));
    if let Some(l) = lines.iter_mut().find(|l| l.pieces.len() == 2 && l.pieces[0].0 == label) {
        l.pieces[1].0 = left.to_string();
    }
}

const TOOLTIP_W: f32 = 230.0;
/// A stat's name; its value (unless compared); the description; an ability's name.
const ATTR: u32 = 0xB3B3B3;
const VALUE: u32 = 0xFFFF8F;
const DESCRIPTION: u32 = 0xA9A3C2;
const ABILITY: u32 = 0xFFFFFF;

fn tier_tag(xml: &bsk_data::xml::Element) -> Option<(String, u32)> {
    let hidden = ["Consumable", "NoTierTag", "Treasure", "PetFood"];
    if hidden.iter().any(|t| xml.has(t)) {
        return None;
    }
    let color = [("Admin", 0xFC65D0), ("Ethereal", 0xF61D1D), ("Ascended", 0xFF5A5F), ("Legendary", 0xFFC800)]
        .iter()
        .find(|(t, _)| xml.has(t))
        .map(|(_, c)| *c);
    if let Some(tier) = xml.text_of("Tier") {
        Some((format!("T{}", tier.trim()), color.unwrap_or(0xFFFFFF)))
    } else if xml.attr("setType").is_some() {
        Some(("ST".into(), color.unwrap_or(0xF2FF00)))
    } else if xml.has("Ascended") {
        Some(("UT · Ascended".into(), 0xFF5A5F))
    } else {
        Some(("UT".into(), color.unwrap_or(0xE22BC9)))
    }
}

/// The stat ids (`ActivateOnEquip`'s) of the stats by index, as the server counts them: HP, MP,
/// Attack, Defense, Speed, Dexterity, Vitality, Wisdom.
pub const STAT_IDS: [i32; 8] = [0, 3, 20, 21, 22, 28, 26, 27];

pub(crate) fn stat_name(id: i32) -> &'static str {
    match id {
        0 => tr("Maximum HP"),
        3 => tr("Maximum MP"),
        20 => tr("Attack"),
        21 => tr("Defense"),
        22 => tr("Speed"),
        26 => tr("Vitality"),
        27 => tr("Wisdom"),
        28 => tr("Dexterity"),
        _ => tr("Stat"),
    }
}

/// `EquipmentToolTip`, the parts that matter: title and tier, description, weapon numbers,
/// ability costs, stat bonuses, and how to use it.
/// What an item's tooltip compares with another's (`EquipmentToolTip`'s comparisons).
#[derive(Default)]
struct ItemNumbers {
    /// An item was there to compare with.
    present: bool,
    shots: Option<f64>,
    damage: Option<f64>,
    range: Option<f64>,
    rate_of_fire: Option<f64>,
    mp_cost: Option<f64>,
    cooldown: Option<f64>,
    fame_bonus: Option<f64>,
    boosts: Vec<(i32, i32)>,
}

fn item_numbers(desc: &ObjectDesc) -> ItemNumbers {
    let xml = &desc.xml;
    let mut n = ItemNumbers { present: true, ..Default::default() };
    if let Some(p) = desc.projectiles.get(&0) {
        n.shots = Some(desc.num_projectiles() as f64);
        n.damage = Some((p.min_damage + p.max_damage) as f64 / 2.0);
        n.range = Some(p.speed as f64 * p.lifetime as f64 / 10000.0);
        n.rate_of_fire = Some(desc.rate_of_fire());
    }
    if xml.has("Usable") {
        n.mp_cost = xml.text_of("MpCost").and_then(|c| c.trim().parse().ok());
        n.cooldown = Some(xml.number("Cooldown", 0.5));
    }
    n.fame_bonus = xml.text_of("FameBonus").and_then(|f| f.trim().parse().ok());
    n.boosts = xml
        .children_named("ActivateOnEquip")
        .filter(|a| a.text.trim() == "IncrementStat")
        .map(|b| (b.attr_int("stat", -1), b.attr_int("amount", 0)))
        .collect();
    n
}

/// Better than what's worn: green; worse: red; the same, or nothing to compare: plain.
const BETTER: u32 = 0x00FF00;
const WORSE: u32 = 0xFF0000;

fn compare(mine: Option<f64>, worn: Option<f64>, higher_is_better: bool) -> u32 {
    match (mine, worn) {
        (Some(a), Some(b)) if (a - b).abs() > 1e-9 => {
            if (a > b) == higher_is_better {
                BETTER
            } else {
                WORSE
            }
        }
        _ => VALUE,
    }
}

/// What this item is compared with: `None` when there's nothing to compare (it's the one worn,
/// the same item is worn, or we can't wear it); otherwise the item worn in the slot it would go
/// in, `Some(None)` for an empty slot.
fn worn_for(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind) -> Option<Option<i32>> {
    if matches!(kind, SlotKind::Equip(_)) {
        return None;
    }
    let me = me?;
    let slot_type = data.objects.get(&(item as u16))?.xml.int("SlotType", 0);
    let types = class_slot_types(data.objects.get(&me.object_type));
    let i = types.iter().take(4).position(|&t| t == slot_type && t != 0)?;
    match me.stat_int(slot_stat(i as u8)).filter(|&w| w > 0) {
        Some(w) if w == item => None,
        worn => Some(worn),
    }
}

/// An `<Activate>` for the tooltip: its name, then its numbers as (label, value), damage first.
/// A row with no label is a sentence. `share`: how far a tome's own buffs reach (`tome_share_range`).
fn activate_rows(a: &bsk_data::xml::Element, share: f64) -> (String, Vec<(String, String)>) {
    let effect = a.text.trim();
    let num = |k: &str| a.attr_number(k, 0.0);
    let has = |k: &str| a.attr(k).is_some();
    let text = |k: &str| a.attr(k).unwrap_or("").to_owned();
    let area = || if has("radius") { num("radius") } else { num("range") };
    // Rounded to two places: a product such as `radius * 1.6` would show as 4.800000000000001.
    let round = |v: f64| (v * 100.0).round() / 100.0;
    let secs = |v: f64| tf!("{v} secs", v = round(v));
    let sqrs = |v: f64| tf!("{v} sqrs", v = round(v));
    let row = |l: &str, v: String| (l.to_owned(), v);
    let (name, mut rows): (&str, Vec<(String, String)>) = match effect {
        // Poison ignores defense (the server's `PoisonEnemy`).
        "PoisonGrenade" => {
            let mut r = Vec::new();
            if num("impactDamage") > 0.0 {
                r.push(row(tr("Impact damage"), num("impactDamage").to_string()));
            }
            if num("totalDamage") > 0.0 {
                r.push(row(tr("Poison damage"), tf!("{damage} over {time}", damage = num("totalDamage"), time = secs(num("duration")))));
            }
            r.push(row(tr("Radius"), sqrs(num("radius"))));
            r.push(row("", tr("Ignores defense").into()));
            (tr("Poison"), r)
        }
        "VampireBlast" => (
            tr("Vampire Blast"),
            vec![row(tr("Damage"), num("totalDamage").to_string()), row(tr("Radius"), sqrs(num("radius"))), row("", tr("Heals you and allies nearby").into())],
        ),
        "Trap" => (
            tr("Trap"),
            vec![
                row(tr("Damage"), num("totalDamage").to_string()),
                row(tr("Radius"), sqrs(num("radius"))),
                row(tr("Inflicts"), tf!("{effect} for {time}", effect = a.attr("condEffect").unwrap_or("Slowed"), time = secs(if has("condDuration") { num("condDuration") } else { 5.0 }))),
            ],
        ),
        "Lightning" => {
            let mut r = vec![row(tr("Damage"), num("totalDamage").to_string()), row(tr("Targets"), tf!("up to {n}", n = num("maxTargets")))];
            if num("decrDamage") > 0.0 {
                r.push(row(tr("Each next target"), tf!("{n} less", n = num("decrDamage"))));
            }
            (tr("Lightning"), r)
        }
        "SamuraiAbility" | "DazeBlast" | "TomeDamage" => (tr("Blast"), vec![row(tr("Damage"), num("totalDamage").to_string()), row(tr("Radius"), sqrs(area()))]),
        // a Mechanic's turret (the server's `Turret.cs`: it has allyMs) or an ally of its own
        "BuildTower" => {
            let mut r = ally_shot_rows(a).unwrap_or_default();
            if num("allyMs") > 0.0 {
                let every = (num("allyMs") * 100.0 / TURRET_OVERCLOCK_PERCENT / 10.0).round() / 100.0;
                r.push(row(tr("Overclocked"), tf!("every {n} secs within {range} of you", n = every, range = sqrs(TURRET_LINK_RANGE))));
                if num("totalDamage") > 0.0 {
                    r.push(row(tr("Self-destructs"), tf!("{n} damage within {range}", n = num("totalDamage"), range = sqrs(num("radius")))));
                }
                r.push(row(tr("Falloff"), tf!("full damage within {near}, half at its farthest", near = sqrs(bsk_world::combat::TURRET_FALLOFF_NEAR))));
                r.push(row(tr("Built"), tf!("where you aim, up to {range} away", range = sqrs(if has("range") { num("range") } else { 8.0 }))));
                // its health wears down over its duration (the server's `Turret.cs`)
                r.push(row(tr("HP"), tf!("{n}, wearing down over {time}", n = turret_hp(a), time = secs(num("duration")))));
                r.push(row("", tr("Allies' heals and buffs reach it").to_owned()));
                r.push(row("", tf!("Up to {n} out at once", n = if has("amount") { num("amount") } else { 3.0 })));
            } else {
                r.push(row(tr("Builds"), text("objectId")));
                r.push(row(tr("Lasts"), secs(num("duration"))));
            }
            (tr("Turret"), r)
        }
        // a Druid's pearl (the server's `TidePearl.cs`, `Player.TidePearls.cs`)
        "TidePearl" => {
            let mut r = vec![
                row(tr("Thrown"), tf!("where you aim, up to {range} away", range = sqrs(if has("range") { num("range") } else { 8.0 }))),
                row(tr("Splash"), tf!("{n} damage within {range}", n = num("impactDamage"), range = sqrs(PEARL_SPLASH))),
                row(tr("Pool"), tf!("{range} for {time}", range = sqrs(num("radius")), time = secs(num("duration")))),
                row(tr("Each pulse"), tf!("{n} damage, slowing, every {time}", n = num("pulseDamage"), time = secs(PEARL_PULSE_SECS))),
                row("", tr("Ignores defense").to_owned()),
            ];
            if num("pulseHeal") > 0.0 {
                r.push(row(tr("Mends allies"), tf!("{n} HP each pulse", n = num("pulseHeal"))));
            }
            r.push(row(tr("Recalled"), tf!("{n} damage to each enemy on its way home", n = num("totalDamage"))));
            r.push(row(tr("Heals"), tf!("{n} HP when it's back, +{p}% for each enemy it struck (up to double)", n = num("amount"), p = PEARL_STRUCK_PERCENT)));
            r.push(row("", tf!("Up to {n} out at once", n = if has("pearls") { num("pearls") } else { 1.0 })));
            r.push(row("", tr("One more thrown calls the oldest home").to_owned()));
            (tr("Pearl"), r)
        }
        // a Monk's fountain (the server's `Player.Flow.cs`)
        "FlowStrike" => {
            let r = vec![
                row(tr("Flows"), tf!("where you aim, up to {range} away", range = sqrs(num("maxDistance")))),
                row(tr("On the way"), tf!("{n} damage to each enemy you pass", n = num("totalDamage"))),
                row(tr("Burst"), tf!("{n} damage within {range}", n = num("impactDamage"), range = sqrs(num("radius")))),
                row(tr("Heals"), tf!("{n} HP to you and allies within {range}", n = num("amount"), range = sqrs(num("range")))),
                row(tr("Chi"), tf!("+{p}% burst and heal for each Chi spent", p = CHI_PERCENT)),
                row("", tr("Every third punch that lands builds a Chi, up to five").to_owned()),
                row("", tr("All five spent: enemies Armor Broken, you Berserk").to_owned()),
                // (the server's `FlowGuardMs` and `ChiEcho`)
                row("", tr("Untouchable while you flow").to_owned()),
                row("", tr("Each enemy you pass gives back a Chi, up to two").to_owned()),
            ];
            (tr("Flowing Strike"), r)
        }
        // a King's scepter (the server's `Player.Decree.cs`: `TributeMax`, `TributeHoldMs`,
        // `TributeMpKills`)
        "RoyalDecree" => {
            let r = vec![
                row(tr("Seal"), tf!("where you aim, up to {range} away", range = sqrs(num("maxDistance")))),
                row(tr("Burst"), tf!("{n} damage within {range}", n = num("impactDamage"), range = sqrs(num("radius")))),
                row(tr("Condemned"), tf!("{time}, taking 5% more damage from everyone", time = secs(num("duration")))),
                row(tr("Tribute"), tf!("+{n} damage a shot, ignoring defense, to all who bring one down", n = bsk_proto::stat::TRIBUTE_DAMAGE)),
                row("", tf!("Stacks up to {n}, fading {time} after the last", n = 10, time = secs(10.0))),
                row(tr("Mana"), tf!("{n} MP from each of the first {k} to fall", n = num("tributeMp"), k = 3)),
            ];
            (tr("Royal Decree"), r)
        }
        // a Sharklord's oceanic spell (the server's `Player.Maw.cs`: `FeedMax`, `FrenzyMax`,
        // `FrenzySpeed`, `FrenzyBloodHits`, `MegalodonPercent`)
        // a Vaelith's wings (the server's `Player.Judgement.cs`: the blows caught thrown back)
        "Judgement" => {
            let r = vec![
                row(tr("Guard"), tf!("{time} folded in your wings: nothing hurts you for {first}, then every hit takes {p}% less", time = secs(num("duration")), first = secs(num("invuln")), p = a.attr_int("guardPercent", 0))),
                row(tr("Lances"), tf!("{n} lances, {damage} damage each, up to {range}", n = a.attr_int("blades", 3), damage = num("lanceDamage"), range = sqrs(num("maxDistance")))),
                row(tr("Thrown back"), tf!("Every shot your wings catch flies back at whoever fired it, {p}% of its damage", p = a.attr_int("reflectPercent", 0))),
                row(tr("Burst"), tf!("{n} damage within {range}", n = num("impactDamage"), range = sqrs(num("radius")))),
            ];
            (tr("Wings of Judgement"), r)
        }
        // a Bard's lute (the server's `Player.Ballad.cs`: `BeatMs`, `NoteMp`, `CrescendoMax`)
        "Ballad" => {
            let beats = (num("duration") * 1000.0 / crate::particles::ballad::BEAT_MS as f64).floor().max(1.0) as i32;
            let r = vec![
                row(tr("Song"), tf!("{n} beats: allies within {party} Inspired, their shots flying {p}% further; a pulse of {damage} damage within {range} on each", n = beats, party = sqrs(num("range")), p = 25, damage = num("pulseDamage"), range = sqrs(num("radius")))),
                row(tr("Notes"), tf!("Use it again on the beat ({mp} MP): {damage} damage where you aim, up to {range}", mp = crate::particles::ballad::NOTE_MP, damage = num("noteDamage"), range = sqrs(num("maxDistance")))),
                row(tr("Crescendo"), tf!("Each note in time a step, up to {max}: allies' shots fly {p}% further a step, and +{n} Attack and Dexterity; a miss loses one", max = crate::particles::ballad::CRESCENDO_MAX, p = 5, n = a.attr_int("harmony", 1))),
                row(tr("Finale"), tf!("In time at the top: {n} damage within {range}; allies healed {heal}, Berserk and at full reach for {time}", n = num("impactDamage"), range = sqrs(num("radius") * 1.6), heal = num("amount"), time = secs(num("condDuration")))),
            ];
            (tr("Ballad"), r)
        }
        "DeepMaw" => {
            let r = vec![
                row(tr("Fin"), tf!("where you aim, up to {range} away", range = sqrs(num("maxDistance")))),
                row(tr("On the way"), tf!("{n} damage to each enemy in its way", n = num("totalDamage"))),
                row(tr("Bite"), tf!("{n} damage within {range}", n = num("impactDamage"), range = sqrs(num("radius")))),
                row("", tr("Twice as much to the Bloodied (under half health)").to_owned()),
                row(tr("Feeds"), tf!("{n} HP for each enemy bitten, up to {k}", n = num("amount"), k = 3)),
                row(tr("Frenzy"), tf!("+{n} Speed and Dexterity a stack, up to {k}", n = 4, k = crate::particles::maw::FRENZY_MAX)),
                row("", tr("Bites, kills and every fourth shot on the Bloodied add stacks").to_owned()),
                row("", tr("At full Frenzy it's a Megalodon: half again as big, and its bite bleeds").to_owned()),
                row("", tf!("Your shots do {p}% more to the Bloodied", p = bsk_proto::stat::BLOODIED_PERCENT)),
            ];
            (tr("Maw of the Deep"), r)
        }
        "Summon" => {
            let mut r = vec![row(tr("Summons"), tf!("{effect} for {time}", effect = text("objectId"), time = secs(num("duration"))))];
            r.extend(ally_shot_rows(a).unwrap_or_default());
            r.push(row("", tf!("Up to {n} out at once", n = MAX_SUMMONS)));
            (tr("Summon"), r)
        }
        "Heal" => (tr("Heal"), vec![row(tr("Heals"), tf!("{n} HP", n = num("amount")))]),
        "Magic" => (tr("Magic"), vec![row(tr("Restores"), tf!("{n} MP", n = num("amount")))]),
        "HealNova" => (tr("Heal"), vec![row(tr("Heals"), tf!("{n} HP", n = num("amount"))), row(tr("Range"), tf!("you and allies within {range}", range = sqrs(num("range"))))]),
        "MagicNova" => (tr("Magic"), vec![row(tr("Restores"), tf!("{n} MP", n = num("amount"))), row(tr("Range"), tf!("you and allies within {range}", range = sqrs(num("range"))))]),
        "Ward" => {
            let mut rows = vec![
                row(tr("Ward"), tf!("{n} HP", n = num("amount"))),
                row(tr("Range"), tf!("you and allies within {range}", range = sqrs(num("range")))),
                row(tr("Lasts"), secs(num("duration"))),
            ];
            if has("totalDamage") {
                rows.push(row(tr("When broken"), tf!("{n} damage within {range}", n = num("totalDamage"), range = sqrs(num("radius")))));
            }
            (tr("Ward"), rows)
        }
        "Forcefield" => (tr("Forcefield"), vec![row(tr("Damage taken"), tf!("-{n}%", n = num("amount"))), row(tr("Range"), sqrs(num("range"))), row(tr("Lasts"), secs(num("duration")))]),
        "StasisBlast" => (tr("Stasis"), vec![row(tr("Radius"), sqrs(if has("radius") { num("radius") } else { 3.0 })), row(tr("Lasts"), secs(num("duration")))]),
        "ArmorShred" => (
            tr("Shred"),
            vec![
                row(tr("Armor"), tf!("-{n}% to enemies", n = num("amount"))),
                row(tr("Radius"), sqrs(if has("radius") { num("radius") } else { 3.0 })),
                row(tr("Lasts"), secs(num("duration"))),
            ],
        ),
        "StatBoostSelf" => {
            let mut r = vec![row(tr("Gives"), format!("{:+} {}", num("amount"), stat_name(a.attr_int("stat", -1))))];
            if share > 0.0 && num("amount") > 0.0 {
                r.push(row(tr("Range"), tf!("you and allies within {range}", range = sqrs(share))));
            }
            r.push(row(tr("Lasts"), secs(num("duration"))));
            (tr("Boost"), r)
        }
        "StatBoostAura" => (
            tr("Boost"),
            vec![
                row(tr("Gives"), format!("+{} {}", num("amount"), stat_name(a.attr_int("stat", -1)))),
                row(tr("Range"), tf!("you and allies within {range}", range = sqrs(num("range")))),
                row(tr("Lasts"), secs(num("duration"))),
            ],
        ),
        "ConditionEffectSelf" => {
            // A tome's Speedy is Swift (the server's `SelfCondition`): half Speedy's speed boost.
            let swift = share > 0.0 && a.attr("effect") == Some("Speedy");
            let mut r = vec![row(tr("Gives"), if swift { "Swift".to_owned() } else { text("effect") })];
            if share > 0.0 && !NEGATIVE_EFFECTS.contains(&a.attr("effect").unwrap_or("")) {
                r.push(row(tr("Range"), tf!("you and allies within {range}", range = sqrs(share))));
            }
            r.push(row(tr("Lasts"), secs(num("duration"))));
            if swift {
                r.push(row("", tr("Swift: half the speed boost of Speedy").into()));
            }
            (tr("Effect"), r)
        }
        "ConditionEffectAura" => (
            tr("Effect"),
            vec![row(tr("Gives"), text("effect")), row(tr("Range"), tf!("you and allies within {range}", range = sqrs(num("range")))), row(tr("Lasts"), secs(num("duration")))],
        ),
        "GenericActivate" => {
            let gives = if a.attr("target") == Some("enemy") { tf!("{effect} to enemies", effect = text("effect")) } else { tf!("{effect} to allies", effect = text("effect")) };
            (tr("Effect"), vec![row(tr("Gives"), gives), row(tr("Range"), sqrs(num("range"))), row(tr("Lasts"), secs(num("duration")))])
        }
        "Teleport" => (tr("Teleport"), vec![row(tr("Distance"), tf!("up to {n}", n = sqrs(num("maxDistance"))))]),
        "Decoy" | "MultiDecoy" => (tr("Decoy"), vec![row(tr("Lasts"), secs(num("duration")))]),
        _ => ("", vec![row("", activate_detail(a))]),
    };
    if !rows.is_empty() && !name.is_empty() {
        if let (Some(cond), false) = (a.attr("condEffect"), effect == "Trap") {
            rows.push(row(tr("Inflicts"), tf!("{effect} for {time}", effect = cond, time = secs(num("condDuration")))));
        }
        if a.attr("useWisMod") == Some("true") {
            rows.push(row("", tr("Raised by Wisdom").into()));
        }
    }
    (name.to_owned(), rows)
}

/// The bad conditions (the server's `Player.NegativeEffs`): a tome keeps these on its user.
const NEGATIVE_EFFECTS: [&str; 16] = [
    "Slowed", "Paralyzed", "Weak", "Stunned", "Confused", "Blind", "Quiet", "ArmorBroken", "Bleeding", "Dazed", "Sick", "Drunk",
    "Hallucinating", "Hexed", "Curse", "Unstable",
];

/// How far a tome's own buffs (ConditionEffectSelf, StatBoostSelf) reach the players around its
/// user: its widest heal or aura, as the server's `TomeShareRange`. 0 for anything but a tome.
fn tome_share_range(xml: &bsk_data::xml::Element) -> f64 {
    if xml.int("SlotType", 0) != 4 {
        return 0.0;
    }
    xml.children_named("Activate")
        .filter(|a| matches!(a.text.trim(), "HealNova" | "ConditionEffectAura" | "ClearConditionEffectAura" | "RemoveNegativeConditions"))
        .map(|a| a.attr_number("range", 0.0))
        .fold(0.0, f64::max)
}

/// How many summons a Summoner keeps out at once (the server's `Player.MaxSummons`).
const MAX_SUMMONS: u32 = 6;

/// How near a Mechanic overclocks their turret, and how much more often it fires then (the
/// server's `Turret.LINK_RANGE` and `OVERCLOCK_PERCENT`).
const TURRET_LINK_RANGE: f64 = 7.0;
const TURRET_OVERCLOCK_PERCENT: f64 = 150.0;

/// A Druid's pearl: its splash's reach, how often its pool pulses, and how much more it heals
/// for each enemy it struck coming home (the server's `PearlSplashRadius`, `TidePearl.PULSE_MS`
/// and `PearlStruckPercent`).
const PEARL_SPLASH: f64 = 2.0;
const PEARL_PULSE_SECS: f64 = 0.5;
const PEARL_STRUCK_PERCENT: i32 = 20;

/// How much more a Monk's burst does and heals for each Chi spent (the server's `ChiPercent`).
const CHI_PERCENT: i32 = 20;

/// A Mechanic's turret's health, its blueprint's `hp` (the server's `Turret.DEFAULT_HP` without).
fn turret_hp(a: &bsk_data::xml::Element) -> f64 {
    a.attr_number("hp", 600.0)
}

/// A summon's or turret's shots, which the port writes on the item's activate (allyDamage a shot,
/// "min-max" if it varies; allyShots a volley; allyMs between volleys): the damage of a shot and
/// how often, then on one enemy a second, before its defense.
fn ally_shot_rows(a: &bsk_data::xml::Element) -> Option<Vec<(String, String)>> {
    let damage = a.attr("allyDamage")?;
    let shots = a.attr_number("allyShots", 1.0);
    let ms = a.attr_number("allyMs", 0.0);
    if ms <= 0.0 {
        return None;
    }
    let mean = match damage.split_once('-') {
        Some((lo, hi)) => (lo.trim().parse::<f64>().ok()? + hi.trim().parse::<f64>().ok()?) / 2.0,
        None => damage.trim().parse::<f64>().ok()?,
    };
    let volley = if shots > 1.0 { format!("{damage} x{shots}") } else { damage.to_owned() };
    Some(vec![
        (tr("Damage").to_owned(), tf!("{volley} every {n} secs", volley, n = ms / 1000.0)),
        (tr("Per second").to_owned(), format!("{:.0}", mean * shots * 1000.0 / ms)),
    ])
}

pub fn item_tooltip(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind) -> Vec<Line> {
    item_tooltip_imprinted(data, item, me, kind, [0; 4])
}

/// `item_tooltip` for an item carrying these imprints: its shots' numbers (damage, shots, range,
/// rate of fire) are the imprinted ones, in the imprints' green.
pub fn item_tooltip_imprinted(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind, imprints: [u32; 4]) -> Vec<Line> {
    item_tooltip_pet(data, item, me, kind, imprints, (0, 0, [0; 3]))
}

/// `item_tooltip_imprinted` for a pet stone holding `xp` of food, its pet grown `grown` sizes and
/// tuned `tune` (`pet_xp`): its pet's size and level, and its damage and healing at that level and
/// at its last (`petlevels`), in green once it's grown.
pub fn item_tooltip_pet(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind, imprints: [u32; 4], (xp, grown, tune): PetStone) -> Vec<Line> {
    let Some(desc) = data.objects.get(&(item as u16)) else { return vec![Line::new(tr("Unknown item"), 14.0, true, 0xFFFFFF)] };
    let xml = &desc.xml;
    let mut out = Vec::new();
    // Compared with what's worn in its slot.
    let mine = item_numbers(desc);
    let worn = match worn_for(data, item, me, kind) {
        // Nothing to compare: no colours for better or worse.
        None => ItemNumbers::default(),
        // An empty slot: the bonuses compare with none.
        Some(None) => ItemNumbers { present: true, ..Default::default() },
        Some(Some(w)) => data.objects.get(&(w as u16)).map(item_numbers).unwrap_or_default(),
    };
    let title_color = [("Admin", 0xFF8BDE), ("Ethereal", 0xFF5A5A), ("Ascended", 0xFF8A8E), ("Legendary", 0xFFE066)]
        .iter()
        .find(|(t, _)| xml.has(t))
        .map_or(0xFFFFFF, |(_, c)| *c);
    out.push(Line::new(&desc.display_id, 16.0, true, title_color));
    if let Some((tag, color)) = tier_tag(xml) {
        out.push(Line::new(&tag, 14.0, true, color));
    }
    if let Some(d) = xml.lines_of("Description") {
        // One line each, an empty one between paragraphs.
        for l in d.lines() {
            out.push(Line::new(l.trim(), if l.trim().is_empty() { 6.0 } else { 13.0 }, false, DESCRIPTION));
        }
    }
    // The item's own notes on what it does (ExtraTooltipData): "name: description", a name alone as
    // a heading, or a description alone. Many items tell their effects only here.
    if let Some(extra) = xml.child("ExtraTooltipData") {
        let infos: Vec<_> = extra.children_named("EffectInfo").collect();
        if !infos.is_empty() {
            out.push(Line::gap());
        }
        for info in infos {
            let name = info.attr("name").unwrap_or("").trim();
            let text = info.attr("description").unwrap_or("").trim();
            match (name.is_empty(), text.is_empty()) {
                (false, false) => out.push(Line::stat(name, text, VALUE)),
                (false, true) => out.push(Line::new(name, 13.0, true, ABILITY)),
                (true, false) => out.push(Line::new(text, 13.0, false, VALUE)),
                (true, true) => {}
            }
        }
    }
    // What using it does, under the description: each ability's name, then its numbers, damage
    // first.
    for a in xml.children_named("Activate") {
        let effect = a.text.trim();
        if effect == "PermaPet" {
            // The port writes the pet's damage on one enemy and its healing here.
            out.push(Line::gap());
            out.push(Line::new(tr("Permanent pet"), 13.0, true, ABILITY));
            // its level (sized pets only): what it does now, and at its last level
            let size = crate::petlevels::grown_size(a.attr("petSize"), grown);
            let max = crate::petlevels::max_level(size);
            // its stone's own last level: a grown pet stays at 100% until it's Oryx-sized
            let base_max = crate::petlevels::max_level(a.attr("petSize"));
            let level = crate::petlevels::level_for(xp, max);
            // its tuning counts only once it's Huge and at its last level (and would at its last)
            let tuned = |level: i32, stat: usize| if crate::petlevels::can_tune(size, level) { crate::petlevels::tune_scale(tune, stat) } else { 1.0 };
            let up_to = |now: String, last: String| if level < max { tf!("{now}, up to {last}", now, last) } else { now };
            if let Some(size) = size {
                out.push(Line::stat(&format!("    {}", tr("Size")), pet_size_name(size), if grown > 0 { color::GOOD } else { VALUE }));
            }
            let grown = if level > 1 { color::GOOD } else { VALUE };
            if max > 1 {
                let text = if level < max { tf!("{level} of {max}", level, max) } else { tf!("{level}, its last", level) };
                out.push(Line::stat(&format!("    {}", tr("Level")), &text, grown));
            }
            if let Some(dps) = a.attr("petDps") {
                let text = match dps.parse::<i32>() {
                    Ok(d) => {
                        // what it really does (every pet 90% of its level's; an Oryx's or a boss's
                        // kit at least `HUGE_FLOOR`), as tuned
                        let kit = d as f32 * crate::petlevels::floor(a.attr("petSize"), d);
                        let at = |level: i32| crate::petlevels::effective_dps(kit * tuned(level, 0), level, max, base_max);
                        let (now, last) = (at(level), at(max));
                        up_to(tf!("{dps} per second", dps = group_digits(now)), group_digits(last))
                    }
                    Err(_) => tf!("{dps} per second", dps),
                };
                out.push(Line::stat(&format!("    {}", tr("Damage")), &text, grown));
            }
            for (stat, key, verb, what) in [(1, "petHp", tr("Heals"), tr("HP")), (2, "petMp", tr("Restores"), tr("MP"))] {
                let Some(amount) = a.attr(key).and_then(|v| v.parse::<i32>().ok()).filter(|&v| v > 0) else { continue };
                let secs = a.attr_number(&format!("{key}Ms"), 0.0) / 1000.0;
                let heal = |level| crate::petlevels::effective(crate::petlevels::heal(amount, level, max, base_max, tuned(level, stat)));
                let text = tf!("{amount} {what} every {secs}s", amount = heal(level), what, secs);
                out.push(Line::stat(&format!("    {verb}"), &up_to(text, heal(max).to_string()), grown));
            }
            // What else it does (its abilities, and what its hits do), "; " between.
            if let Some(effects) = a.attr("petEffects") {
                for effect in effects.split("; ").filter(|e| !e.is_empty()) {
                    // a bleed ("Bleeds 83 over 3s") as the pet really does it
                    let effect = match effect.strip_prefix("Bleeds ").and_then(|rest| rest.split_once(' ')) {
                        Some((n, rest)) => match n.parse::<i32>() {
                            Ok(n) => format!("Bleeds {} {rest}", crate::petlevels::effective(n)),
                            Err(_) => effect.to_string(),
                        },
                        None => effect.to_string(),
                    };
                    out.push(Line::stat(&format!("    {}", tr("Also")), &effect, VALUE));
                }
            }
            continue;
        }
        // Bullet and shot activations some items mark as not for the tooltip.
        if a.attr("ignoreOnTooltip") == Some("true") {
            continue;
        }
        // A helper it throws or summons ("Throws a Genesis Spell Portal 1") says nothing when the
        // item's own notes (ExtraTooltipData, above) tell what it does.
        if matches!(effect, "ObjectToss" | "Pet" | "Create") && xml.child("ExtraTooltipData").is_some() {
            continue;
        }
        let (name, rows) = activate_rows(a, tome_share_range(xml));
        out.push(Line::gap());
        if !name.is_empty() {
            out.push(Line::new(&name, 13.0, true, ABILITY));
        }
        for (label, value) in rows {
            if label.is_empty() {
                out.push(Line::new(&if name.is_empty() { value } else { format!("    {value}") }, 13.0, false, VALUE));
            } else {
                out.push(Line::stat(&format!("    {label}"), &value, VALUE));
            }
        }
    }
    out.push(Line::gap());
    let mut attr = |label: &str, value: String, color: u32| out.push(Line::stat(label, &value, color));
    if let Some(p) = desc.projectiles.get(&0) {
        // the imprints (Enthroned gear only): what they change shows in green
        let shot = if xml.has("Ascended") {
            bsk_data::imprint::Shot::of(imprints, xml.int("SlotType", 0), desc.num_projectiles())
        } else {
            bsk_data::imprint::Shot::default()
        };
        let pick = |changed: bool, c: u32| if changed { color::GOOD } else { c };
        let (lo, hi) = (shot.damage(p.min_damage), shot.damage(p.max_damage));
        let dmg = if lo == hi { lo.to_string() } else { format!("{lo} - {hi}") };
        attr(tr("Damage"), dmg, pick(lo != p.min_damage || hi != p.max_damage, compare(mine.damage, worn.damage, true)));
        let shots = shot.num_projectiles(desc.num_projectiles());
        attr(tr("Shots"), shots.to_string(), pick(shots != desc.num_projectiles(), compare(mine.shots, worn.shots, true)));
        let life = shot.lifetime(p.speed, p.lifetime);
        let range = p.speed as f64 * life as f64 / 10000.0;
        attr(tr("Range"), format!("{}", (range * 100.0).round() / 100.0), pick(life != p.lifetime, compare(mine.range, worn.range, true)));
        if [1, 2, 3, 8, 17, 24, 36, 200].contains(&xml.int("SlotType", 0)) {
            let rof = desc.rate_of_fire() * shot.rate_mult;
            attr(tr("Rate of Fire"), format!("{:.0}%", rof * 100.0), pick(shot.rate_mult != 1.0, compare(mine.rate_of_fire, worn.rate_of_fire, true)));
        }
        for e in &p.effects {
            attr(tr("Shot effect"), e.clone(), VALUE);
        }
        if p.armor_piercing {
            attr(tr("Shot effect"), tr("Ignores defense").to_owned(), crate::view::PIERCED_COLOR);
        }
    }
    if xml.has("Usable") {
        if let Some(cost) = xml.text_of("MpCost") {
            attr(tr("MP Cost"), cost.trim().to_owned(), compare(mine.mp_cost, worn.mp_cost, false));
        }
        attr(tr("Cooldown"), tf!("{v} secs", v = xml.number("Cooldown", 0.5)), compare(mine.cooldown, worn.cooldown, false));
        // what our Wisdom adds to its damage (bsk_data::wisdom), on an ability our class uses
        if let Some(me) = me {
            let class = data.objects.get(&me.object_type);
            let ability_slot = class.and_then(|c| c.xml.text_of("SlotTypes")).and_then(|s| s.split(',').nth(1)).and_then(|s| s.trim().parse::<i32>().ok());
            let half = xml.children_named("Activate").filter_map(bsk_data::wisdom::scaling).min_by_key(|&h| h);
            if let (Some(half), true) = (half, ability_slot.is_some_and(|s| s == xml.int("SlotType", 0))) {
                let mult = bsk_data::wisdom::ability_mult(me.stat_int(stat::WISDOM).unwrap_or(0), bsk_data::wisdom::class_max(class), half);
                let pct = ((mult - 1.0) * 100.0).round() as i32;
                attr(tr("Wisdom bonus"), tf!("+{pct}% damage", pct), if pct > 0 { color::GOOD } else { VALUE });
            }
        }
    }
    if let Some(doses) = xml.text_of("Doses") {
        attr(tr("Doses"), doses.trim().to_owned(), VALUE);
    }
    if let Some(fame) = xml.text_of("FameBonus") {
        attr(tr("Fame Bonus"), format!("{}%", fame.trim()), compare(mine.fame_bonus, worn.present.then(|| worn.fame_bonus.unwrap_or(0.0)), true));
    }
    // The stat bonuses: compared with what the worn item gives (green better, red worse); with
    // nothing to compare (it's the one worn), all plain. Bonuses the worn item has and this one
    // lacks are listed as lost.
    let comparing = worn.present;
    let total = |boosts: &[(i32, i32)], stat: i32| boosts.iter().filter(|b| b.0 == stat).map(|b| b.1).sum::<i32>();
    let mut stats: Vec<i32> = Vec::new();
    for &(stat, _) in mine.boosts.iter().chain(if comparing { worn.boosts.iter() } else { [].iter() }) {
        if !stats.contains(&stat) {
            stats.push(stat);
        }
    }
    if !stats.is_empty() {
        out.push(Line::new(tr("On Equip:"), 13.0, false, ATTR));
        for stat in stats {
            let (amount, other) = (total(&mine.boosts, stat), total(&worn.boosts, stat));
            let color = if !comparing {
                VALUE
            } else {
                match amount.cmp(&other) {
                    std::cmp::Ordering::Greater => BETTER,
                    std::cmp::Ordering::Less => WORSE,
                    std::cmp::Ordering::Equal => VALUE,
                }
            };
            let pieces = if amount == 0 {
                // Only the worn item gives it: what equipping this would lose.
                vec![(format!("    {:+} ", -other), color), (stat_name(stat).to_owned(), ATTR), (tr(" (lost)").to_owned(), color)]
            } else if comparing && amount != other {
                vec![(format!("    {amount:+} "), color), (stat_name(stat).to_owned(), ATTR), (format!(" ({:+})", amount - other), color)]
            } else {
                vec![(format!("    {amount:+} "), color), (stat_name(stat).to_owned(), ATTR)]
            };
            out.push(Line { pieces, size: 13.0, bold: false, centred: false, band: None });
        }
    }
    // Restrictions.
    let mut note = |t: &str, c: u32| out.push(Line::new(t, 13.0, false, c));
    if xml.has("Consumable") {
        note(tr("Consumed with use"), ATTR);
    }
    if kind == SlotKind::Shop {
        // Nothing to do with it until it's bought.
    } else if xml.has("Usable") && matches!(kind, SlotKind::Equip(_)) {
        note(tr("Press [Space] in the world to use"), 0xFFFFFF);
    } else if xml.has("Consumable") || xml.has("InvUse") {
        note(tr("Double-click or shift-click to use"), 0xFFFFFF);
    } else if kind == SlotKind::Container {
        note(tr("Double-click to take"), ATTR);
    } else if !matches!(kind, SlotKind::Equip(_)) && xml.has("SlotType") && xml.int("SlotType", 0) != 10 {
        note(tr("Double-click to equip"), ATTR);
    }
    if desc.untradeable() {
        note(tr("Untradeable"), ATTR);
    }
    // taken out of the game's drops (<Unobtainable/> in the item XML)
    if xml.has("Unobtainable") {
        note(tr("Unobtainable: nothing drops it any more"), ATTR);
    }
    // Who can equip it: the classes with its slot type among their four equipment slots (10 is
    // potions and other inventory items).
    let slot_type = xml.int("SlotType", 0);
    let users: Vec<&ObjectDesc> = if slot_type > 0 && slot_type != 10 {
        data.classes.iter().filter_map(|t| data.objects.get(t)).filter(|c| class_slot_types(Some(c)).iter().take(4).any(|&s| s == slot_type)).collect()
    } else {
        Vec::new()
    };
    if !users.is_empty() {
        if users.len() == data.classes.len() {
            note(tr("Usable by every class"), ATTR);
        } else {
            let names: Vec<&str> = users.iter().map(|c| c.display_id.as_str()).collect();
            note(&tf!("Usable by {classes}", classes = names.join(", ")), ATTR);
        }
        if let Some(me) = me {
            // (an admin-only class, which holds anything, isn't listed)
            if data.classes.contains(&me.object_type) && !users.iter().any(|c| c.object_type == me.object_type) {
                let class = data.objects.get(&me.object_type).map_or(tr("you"), |c| c.display_id.as_str());
                note(&tf!("Not usable by {class}", class), 0xFC8642);
            }
        }
    }
    // A sprite a player drew in the Sprite Editor: who to thank (tools/community_sprites.py)
    if let Some(by) = xml.text_of("SpriteBy").map(str::trim).filter(|b| !b.is_empty()) {
        out.push(Line::gap());
        out.push(Line::new(&tf!("Sprite by {name}", name = by), 12.0, false, theme::color::GOLD));
    }
    out
}

/// What an `<Activate>` does, in words, with its numbers (`EquipmentToolTip`'s effect lines). Every
/// ability the items use is covered; anything else shows its name with spaces.
fn activate_detail(a: &bsk_data::xml::Element) -> String {
    let effect = a.text.trim();
    let num = |k: &str| a.attr_number(k, 0.0);
    let has = |k: &str| a.attr(k).is_some();
    let text = |k: &str| a.attr(k).unwrap_or("").to_owned();
    // Most abilities have a radius in "radius", some in "range".
    let area = || if has("radius") { num("radius") } else { num("range") };
    let mut s = match effect {
        "Heal" => tf!("Heals {n} HP", n = num("amount")),
        "Magic" => tf!("Restores {n} MP", n = num("amount")),
        "HealNova" => tf!("Heals {n} HP to you and allies within {range} sqrs", n = num("amount"), range = num("range")),
        "MagicNova" => tf!("Restores {n} MP to you and allies within {range} sqrs", n = num("amount"), range = num("range")),
        "IncrementStat" => {
            let mut s = tf!("Permanently +{n} {stat}", n = a.attr_int("amount", 0), stat = stat_name(a.attr_int("stat", -1)));
            // what it stores when the stat is already maxed, when that isn't the whole amount
            // Life and Mana count storeAmount in HP/MP: the server stores a fifth of it as potions
            let store = a.attr_int("storeAmount", 0);
            let store = if matches!(a.attr_int("stat", -1), 0 | 3) { store / 5 } else { store };
            if store > 0 {
                s += &tf!(" (+{store} to potion storage when maxed)", store);
            }
            s
        }
        "OvercapStat" => tf!("+{n} {stat} past its maximum, once maxed (up to 5 of these)", n = a.attr_int("amount", 0), stat = stat_name(a.attr_int("stat", -1))),
        // Poison ignores defense (the server's `PoisonEnemy`).
        "PoisonGrenade" => {
            let mut s = tf!("Poison: {damage} damage over {time} secs, within {range} sqrs", damage = num("totalDamage"), time = num("duration"), range = num("radius"));
            if num("impactDamage") > 0.0 {
                s += &tf!(", plus {n} on impact", n = num("impactDamage"));
            }
            s
        }
        "VampireBlast" => tf!("Steals {n} HP from each enemy within {range} sqrs, healing you and allies nearby", n = num("totalDamage"), range = num("radius")),
        "Trap" => tf!(
            "Trap: {damage} damage within {range} sqrs, and {effect} for {time} secs",
            damage = num("totalDamage"),
            range = num("radius"),
            effect = a.attr("condEffect").unwrap_or("Slowed"),
            time = if has("condDuration") { num("condDuration") } else { 5.0 }
        ),
        "Lightning" => {
            let mut s = tf!("Lightning: {damage} damage, to up to {n} enemies", damage = num("totalDamage"), n = num("maxTargets"));
            if num("decrDamage") > 0.0 {
                s += &tf!(", {n} less for each after the first", n = num("decrDamage"));
            }
            s
        }
        "StasisBlast" => tf!("Puts enemies within {range} sqrs in stasis for {time} secs", range = if has("radius") { num("radius") } else { 3.0 }, time = num("duration")),
        "ArmorShred" => tf!(
            "Takes {n}% off the armor of enemies within {range} sqrs for {time} secs",
            n = num("amount"),
            range = if has("radius") { num("radius") } else { 3.0 },
            time = num("duration")
        ),
        "Decoy" | "MultiDecoy" => tf!("A decoy that draws enemies for {time} secs", time = num("duration")),
        "Teleport" => tf!("Teleports you up to {range} sqrs", range = num("maxDistance")),
        "StatBoostSelf" => tf!("+{n} {stat} for {time} secs", n = num("amount"), stat = stat_name(a.attr_int("stat", -1)), time = num("duration")),
        "StatBoostAura" => tf!(
            "+{n} {stat} to you and allies within {range} sqrs for {time} secs",
            n = num("amount"),
            stat = stat_name(a.attr_int("stat", -1)),
            range = num("range"),
            time = num("duration")
        ),
        "ConditionEffectSelf" => tf!("{effect} for {time} secs", effect = text("effect"), time = num("duration")),
        "ConditionEffectAura" => tf!("{effect} to you and allies within {range} sqrs for {time} secs", effect = text("effect"), range = num("range"), time = num("duration")),
        "GenericActivate" => {
            let (effect, range, time) = (text("effect"), num("range"), num("duration"));
            if a.attr("target") == Some("enemy") {
                tf!("{effect} to enemies within {range} sqrs for {time} secs", effect, range, time)
            } else {
                tf!("{effect} to allies within {range} sqrs for {time} secs", effect, range, time)
            }
        }
        "Ward" => tf!("A ward of {n} HP over you and allies within {range} sqrs, for {time} secs", n = num("amount"), range = num("range"), time = num("duration")),
        "Forcefield" => tf!("You and allies within {range} sqrs take {n}% less damage, for {time} secs", n = num("amount"), range = num("range"), time = num("duration")),
        "BulletNova" => tf!("Fires a ring of {n} shots", n = if has("numShots") { num("numShots") } else { 20.0 }),
        "BulletCreate" => tf!("Fires {n} shots", n = num("numShots")),
        "Shoot" => tr("Fires its shots").to_owned(),
        "SamuraiAbility" | "DazeBlast" | "TomeDamage" => tf!("{damage} damage within {range} sqrs", damage = num("totalDamage"), range = area()),
        "ObjectToss" => tf!("Throws a {object}", object = text("objectId")),
        "MonsterToss" => tf!("Throws a {object} to fight for you", object = text("objectId")),
        "Summon" => tf!("Summons a {object} for {time} secs", object = text("objectId"), time = num("duration")),
        "BuildTower" if has("allyMs") => tf!("Builds a turret where you aim, with {hp} HP", hp = turret_hp(a)),
        "BuildTower" => tf!("Builds a {object} for {time} secs", object = text("objectId"), time = num("duration")),
        "TidePearl" => tr("Throws a pearl that lies in a tide pool, then rushes back to you").to_owned(),
        "FlowStrike" => tr("Flows through your enemies and bursts like a fountain where you land").to_owned(),
        "DeepMaw" => tr("Sends a shark to bite where you aim, feeding you and working you into a Frenzy").to_owned(),
        "RoyalDecree" => tr("Condemns the enemies where you aim: those who bring them down hit harder").to_owned(),
        "Ballad" => tr("Strikes up a song that sends your allies' shots further: play it again on the beat to build a Crescendo and end in a Finale").to_owned(),
        "Judgement" => tr("Folds your wings round you and catches every shot that strikes them, throwing them back when they open").to_owned(),
        "Pet" => tf!("Summons the pet {object}", object = text("objectId")),
        "RemoveNegativeConditions" => tf!("Removes negative conditions from allies within {range} sqrs", range = num("range")),
        "RemoveNegativeConditionsSelf" => tr("Removes your negative conditions").to_owned(),
        "ClearConditionEffectAura" => tf!("Removes {effect} from allies within {range} sqrs", effect = text("effect"), range = num("range")),
        "ClearConditionEffectSelf" => tf!("Removes {effect}", effect = text("effect")),
        "Fame" => tf!("+{n} fame", n = num("amount")),
        "Gold" => tf!("+{n} gold", n = num("amount")),
        "CreatePortal" | "Create" => tf!("Opens {object}", object = text("id")),
        "Exchange" => tf!("Gives you a {object}", object = text("id")),
        "MysteryDyes" => tr("Gives you one of the items listed").to_owned(),
        "Backpack" => tr("Gives you a backpack").to_owned(),
        "UnlockSkin" => tr("Unlocks a skin").to_owned(),
        "UnlockPetSkin" => tr("Unlocks a pet skin").to_owned(),
        _ => {
            // "VampireBlast" -> "Vampire Blast"
            let mut words = String::new();
            for (i, c) in effect.chars().enumerate() {
                if i > 0 && c.is_uppercase() {
                    words.push(' ');
                }
                words.push(c);
            }
            words
        }
    };
    if let (Some(cond), false) = (a.attr("condEffect"), effect == "Trap") {
        s += &tf!(", and {effect} for {time} secs", effect = cond, time = num("condDuration"));
    }
    if a.attr("useWisMod") == Some("true") {
        s += tr(" (raised by Wisdom)");
    }
    s
}

/// A tooltip box beside the mouse, kept inside the window: the item's icon and title on top,
/// then the lines wrapped to the box.
/// A button's hint by the mouse: its name and its key in a key cap, on one line, as the interact
/// button shows them ("Quest log [J]"); the key cap left out when nothing is bound.
fn draw_key_hint(ui: &mut Ui, lay: &Layout, label: &str, key: &str, mouse: (f64, f64)) {
    let s = lay.s;
    let size = lay.font(13.0);
    let ks = lay.font(11.0);
    let (pad, gap, kpad) = (8.0 * s, 7.0 * s, 4.0 * s);
    let tw = ui.measure(label, size, true);
    let cap_w = if key.is_empty() { 0.0 } else { ui.measure(key, ks, true) + 2.0 * kpad };
    let cap_h = ks * 1.22 + 3.0 * s;
    let h = (size * 1.22).max(cap_h) + 2.0 * 5.0 * s;
    let w = tw + if key.is_empty() { 0.0 } else { gap + cap_w } + 2.0 * pad;
    let (mut x0, mut y0) = (mouse.0 as f32 + 14.0 * s, mouse.1 as f32 + 6.0 * s);
    if x0 + w > lay.w {
        x0 = mouse.0 as f32 - w - 6.0 * s;
    }
    if y0 + h > lay.h {
        y0 = (lay.h - h).max(0.0);
    }
    let r = [x0.max(0.0).round(), y0.round(), w.round(), h.round()];
    theme::shadow(ui.renderer, r, 6.0 * s, 8.0 * s, 0.45);
    theme::frame(ui.renderer, r, 6.0 * s, s.max(1.0), (color::BORDER_HI, 0.9), ((color::PANEL_TOP, 0.97), (color::PANEL_BOTTOM, 0.98)));
    ui.label(label, r[0] + pad, (r[1] + (r[3] - size * 1.22) / 2.0).round(), size, true, color::TEXT);
    if !key.is_empty() {
        let cap = [r[0] + pad + tw + gap, (r[1] + (r[3] - cap_h) / 2.0).round(), cap_w, cap_h];
        theme::fill(ui.renderer, cap, 4.0 * s, 0x000000, 0.28);
        theme::frame(ui.renderer, cap, 4.0 * s, s.max(1.0), (0xFFFFFF, 0.35), ((0x000000, 0.0), (0x000000, 0.0)));
        ui.label(key, cap[0] + kpad, cap[1] + 1.5 * s, ks, true, color::GOLD);
    }
}

pub(crate) fn draw_tooltip(ui: &mut Ui, lay: &Layout, lines: &[Line], icon: Option<i32>, accent: Option<u32>, mouse: (f64, f64)) {
    let s = lay.s;
    let w = TOOLTIP_W * s;
    let pad = 10.0 * s;
    let inner = w - 2.0 * pad;
    let icon_w = if icon.is_some() { 44.0 * s } else { 0.0 };
    // Wrap every line; the first ones (title, tier) sit beside the icon.
    // Each wrapped row: its coloured pieces, size, bold, and where it sits.
    type Row = (Vec<(String, u32)>, f32, bool, f32, bool, Option<u32>);
    let mut rows: Vec<Row> = Vec::new();
    let mut y: f32 = 0.0;
    for (i, line) in lines.iter().enumerate() {
        let size = lay.font(line.size);
        let indent = if i < 2 { icon_w } else { 0.0 };
        if i == 2 {
            y = y.max(icon_w) + 4.0 * s;
        }
        // `wrap` measures regular text: bold is wider, so leave it some room.
        let room = (inner - indent) * if line.bold { 0.9 } else { 1.0 };
        let pieces: Vec<_> = line
            .pieces
            .iter()
            .map(|(piece, color)| (piece.clone(), *color, false))
            .collect();
        for part in wrap(ui, &pieces, size, room, 0.0) {
            let part = part.into_iter().map(|(piece, color, _)| (piece, color)).collect();
            rows.push((part, size, line.bold, y, line.centred, line.band));
            y += size * 1.25;
        }
    }
    let h = y.max(icon_w) + 2.0 * pad;
    let (mut x0, mut y0) = (mouse.0 as f32 + 16.0 * s, mouse.1 as f32 + 8.0 * s);
    if x0 + w > lay.w {
        x0 = mouse.0 as f32 - w - 8.0 * s;
    }
    if y0 + h > lay.h {
        y0 = (lay.h - h).max(0.0);
    }
    x0 = x0.max(0.0);
    let r = [x0, y0, w, h];
    theme::shadow(ui.renderer, r, 8.0 * s, 12.0 * s, 0.5);
    let edge = accent.unwrap_or(color::BORDER_HI);
    theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (edge, 0.9), ((color::PANEL_TOP, 0.97), (color::PANEL_BOTTOM, 0.98)));
    if let Some(c) = accent {
        theme::rounded(ui.renderer, [x0 + s, y0 + s, w - 2.0 * s, 40.0 * s], 7.0 * s, (c, 0.22), (c, 0.0));
    }
    if let Some(item) = icon {
        ui.item_icon(item, 60, x0 + pad + icon_w / 2.0 - 2.0 * s, y0 + pad + icon_w / 2.0 - 2.0 * s, s * 0.9);
    }
    for (i, (pieces, size, bold, ry, centred, band)) in rows.iter().enumerate() {
        if let Some(c) = band {
            let br = [x0 + 3.0 * s, y0 + pad + ry - 2.0 * s, w - 6.0 * s, size * 1.25 + 2.0 * s];
            theme::fill(ui.renderer, br, 3.0 * s, *c, 0.22);
            theme::fill(ui.renderer, [br[0], br[1], br[2], s.max(1.0)], 0.0, *c, 0.7);
        }
        let indent = if i < 2 && icon.is_some() && *ry < icon_w { icon_w } else { 0.0 };
        let mut x = x0 + pad + indent;
        if *centred {
            let rw: f32 = pieces.iter().map(|(text, _)| ui.measure(text, *size, *bold)).sum();
            x += ((inner - indent - rw) / 2.0).max(0.0);
        }
        for (text, color) in pieces {
            ui.label(text, x, y0 + pad + ry, *size, *bold, *color);
            x += ui.measure(text, *size, *bold);
        }
    }
}

/// The most slots a side of the trade shows: equipment, inventory and backpack.
const TRADE_SLOTS: usize = 20;

/// Where slot `i` of a side of the trade window sits, that side's left edge at `x0`: four
/// across (equipment, then the inventory), the backpack's rows set a little apart below.
fn trade_slot_rect(r: [f32; 4], x0: f32, i: usize, s: f32) -> [f32; 4] {
    let row = i / 4;
    let gap = if row >= 3 { 8.0 } else { 0.0 };
    [x0 + (i % 4) as f32 * 46.0 * s, r[1] + (70.0 + row as f32 * 46.0 + gap) * s, 42.0 * s, 42.0 * s]
}

/// Where the trade window's slots end (unscaled, from its top): three rows, five with a backpack
/// on either side.
fn trade_slots_bottom(trade: &crate::game::Trade) -> f32 {
    let slots = trade.mine.len().max(trade.theirs.len()).clamp(12, TRADE_SLOTS);
    let rows = slots.div_ceil(4);
    70.0 + rows as f32 * 46.0 + if rows > 3 { 8.0 } else { 0.0 }
}

/// The trade window (`TradePanel`) and the player menu (`PlayerMenu`), over the view.
pub fn draw_windows(ui: &mut Ui, lay: &Layout, world: &World, panel: &Panel, social: &Social, mouse: (f64, f64)) {
    let s = lay.s;
    if let (Some(r), Some(trade)) = (panel.trade_rect, social.trade) {
        theme::panel(ui.renderer, r, s);
        let title = tf!("Trading with {name}", name = trade.partner);
        ui.label(&title, r[0] + 20.0 * s, r[1] + 16.0 * s, lay.font(18.0), true, color::TEXT);
        let (my_room, their_room) = trade.space_ok();
        let mut hovered = None;
        for (items, offer, x0, mine) in [(&trade.mine, &trade.my_offer, r[0] + 20.0 * s, true), (&trade.theirs, &trade.their_offer, r[0] + 230.0 * s, false)] {
            let (label, note, note_c) = if mine {
                let (n, c) = if !my_room {
                    (tr("Not enough space!"), color::DANGER)
                } else if trade.i_accepted {
                    (tr("Trade accepted!"), color::GOOD)
                } else {
                    (tr("Click the items to offer"), color::TEXT_DIM)
                };
                (tr("Your offer"), n, c)
            } else {
                let (n, c) = if !their_room {
                    (tr("Not enough space!"), color::DANGER)
                } else if trade.they_accepted {
                    (tr("Trade accepted!"), color::GOOD)
                } else {
                    (tr("Choosing items…"), color::TEXT_DIM)
                };
                (tr("Their offer"), n, c)
            };
            ui.label(label, x0, r[1] + 48.0 * s, lay.font(13.0), true, color::TEXT_DIM);
            for (i, item) in items.iter().take(TRADE_SLOTS).enumerate() {
                let sr = trade_slot_rect(r, x0, i, s);
                let on = offer.get(i).copied().unwrap_or(false);
                let over = inside(sr, mouse);
                let clickable = mine && item.tradeable && item.item > 0;
                let edge = if on { Some(color::GOOD) } else if item.item > 0 { crate::screens::tier_edge(ui.data, item.item) } else { None };
                ui.slot_box(sr, edge, over && clickable, s);
                if on {
                    theme::fill(ui.renderer, [sr[0] + s, sr[1] + s, sr[2] - 2.0 * s, sr[3] - 2.0 * s], 4.0 * s, color::GOOD, 0.18);
                }
                if item.item > 0 {
                    let dim = !item.tradeable;
                    let imprints = bsk_data::imprint::parse(&item.item_data);
                    ui.item_icon(item.item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
                    draw_data_marks(ui, &item.item_data, sr, s);
                    if dim {
                        theme::fill(ui.renderer, sr, 5.0 * s, 0x000000, 0.5);
                    }
                    if over {
                        hovered = Some((item.item, imprints));
                    }
                }
            }
            ui.label(note, x0, r[1] + (trade_slots_bottom(trade) + 4.0) * s, lay.font(12.0), true, note_c);
        }
        // Accept waits a moment after any change, then needs room on both sides.
        let wait = (crate::game::TRADE_ACCEPT_DELAY - (social.now - trade.changed_at)).max(0);
        for (b, br) in &panel.buttons {
            match b {
                Button::TradeCancel => ui.button(*br, tr("Cancel"), Kind::Secondary, inside(*br, mouse), s),
                Button::TradeAccept => {
                    let ready = wait == 0 && my_room && their_room && !trade.i_accepted;
                    let label = if trade.i_accepted { tr("Accepted").to_owned() } else if wait > 0 { tf!("Accept ({n})", n = (wait + 999) / 1000) } else { tr("Accept").to_owned() };
                    ui.button(*br, &label, if ready { Kind::Primary } else { Kind::Secondary }, ready && inside(*br, mouse), s);
                }
                _ => {}
            }
        }
        if let Some((item, imprints)) = hovered {
            let mut lines = item_tooltip_imprinted(ui.data, item, world.player(), SlotKind::Shop, imprints);
            lines.extend(imprint_lines(ui.data, item, imprints, world.player()));
            draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
        }
    }
    if let Some(r) = panel.menu_rect {
        theme::shadow(ui.renderer, r, 8.0 * s, 10.0 * s, 0.5);
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER_HI, 1.0), ((color::PANEL_TOP, 0.98), (color::PANEL_BOTTOM, 0.98)));
        let name = panel
            .buttons
            .iter()
            .find_map(|(b, _)| if let Button::Menu(_, id) = b { Some(*id) } else { None })
            .and_then(|id| world.objects.get(&id))
            .and_then(|o| o.name())
            .unwrap_or("")
            .to_owned();
        ui.label(&name, r[0] + 10.0 * s, r[1] + 7.0 * s, lay.font(14.0), true, color::ACCENT_HI);
        for (b, br) in &panel.buttons {
            let Button::Menu(opt, _) = b else { continue };
            let over = inside(*br, mouse);
            if over {
                theme::fill(ui.renderer, *br, 4.0 * s, color::ACCENT, 0.22);
            }
            let size = lay.font(13.0);
            let (c, bold) = match opt {
                MenuOpt::Ignore => (0xFF8A80, false),
                MenuOpt::ConfirmIgnore => (color::DANGER, true),
                _ => (color::TEXT, false),
            };
            if matches!(opt, MenuOpt::ConfirmIgnore) && !over {
                theme::fill(ui.renderer, *br, 4.0 * s, color::DANGER, 0.14);
            }
            ui.label_fit(opt.label(), br[0] + 8.0 * s, br[1] + (br[3] - size * 1.22) / 2.0, br[2] - 12.0 * s, size, bold, c);
        }
    }
}

/// How near the quest has to be (tiles) for the top left to show who hit it rather than the
/// realm's events.
pub const QUEST_NEAR: f64 = 100.0;

/// Whether we're within `QUEST_NEAR` of the quest.
pub fn quest_near(world: &World, quest: Option<i32>) -> bool {
    let (Some(q), Some(me)) = (quest.and_then(|id| world.objects.get(&id)), world.player()) else { return false };
    (q.x - me.x).hypot(q.y - me.y) <= QUEST_NEAR
}

/// `QuestArrow` and `BossHealthBar`: the quest at the top left (its picture, name and health),
/// and when we're near it the top five who hit it under that (with our share, `DamageCounter`).
/// And an arrow at the view's edge pointing to the quest when it's off screen. Returns how far
/// down it reaches: the realm's events, then the boss history and the keys go under it
/// (`draw_history_and_keys`).
#[allow(clippy::too_many_arguments)]
pub fn draw_quest(
    ui: &mut Ui,
    lay: &Layout,
    world: &World,
    camera: &crate::view::Camera,
    quest: Option<i32>,
    dealt: &HashMap<i32, i32>,
    top: Option<&crate::game::QuestDamage>,
) -> f32 {
    // only ever an enemy: an id from another world can name anything here
    let q = quest.and_then(|id| world.objects.get(&id));
    let desc = q.and_then(|q| ui.data.objects.get(&q.object_type)).filter(|d| d.enemy);
    let q = q.filter(|_| desc.is_some());
    let near = quest_near(world, quest);
    let below = match (q, desc) {
        (Some(q), Some(desc)) if boss_showing(world, quest) => {
            let (hp, max) = (q.stat_int(stat::HP).unwrap_or(0), q.stat_int(stat::MAX_HP).unwrap_or(0));
            let me = world.player().map(|p| (p, tr("You")));
            draw_boss(ui, lay, [0.0, 0.0], me, q, desc, hp, max, dealt, top.filter(|_| near), near) + GAP * lay.s
        }
        _ => 0.0,
    };
    draw_quest_arrow(ui, lay, camera, q, desc);
    below
}

/// The boss history's button (and list) from `y` down the top left, then the dungeon keys
/// (`KeysView`) under it. Returns where its button went, for the clicks (`HudState::history_y`).
pub fn draw_history_and_keys(ui: &mut Ui, lay: &Layout, y: f32, keys: &[u32], history: &[crate::game::BossFight], state: &HudState, mouse: (f64, f64)) -> f32 {
    let hl = history_layout(lay, history, state, y);
    draw_history(ui, lay, &hl, history, state, mouse);
    let r = hl.list.unwrap_or(hl.burger);
    draw_keys(ui, lay.s, keys, r[1] + r[3]);
    y
}

/// The dungeon keys we hold (`KeysView`), in a row from `y` down.
fn draw_keys(ui: &mut Ui, s: f32, keys: &[u32], y: f32) {
    for (i, &c) in keys.iter().enumerate() {
        // A key: a ring and a shaft, in the key's colour.
        let (x, y) = (12.0 * s + i as f32 * 26.0 * s, y + 12.0 * s);
        theme::fill(ui.renderer, [x - 3.0 * s, y - 3.0 * s, 24.0 * s, 24.0 * s], 6.0 * s, 0x000000, 0.45);
        theme::fill(ui.renderer, [x, y + 4.0 * s, 10.0 * s, 10.0 * s], 5.0 * s, c, 1.0);
        theme::fill(ui.renderer, [x + 8.0 * s, y + 7.0 * s, 10.0 * s, 4.0 * s], 1.0, c, 1.0);
        theme::fill(ui.renderer, [x + 14.0 * s, y + 11.0 * s, 3.0 * s, 4.0 * s], 1.0, c, 1.0);
    }
}

/// Whether the quest shows at the top left (it's in sight and has health).
pub fn boss_showing(world: &World, quest: Option<i32>) -> bool {
    quest.and_then(|id| world.objects.get(&id)).is_some_and(|q| q.stat_int(stat::MAX_HP).unwrap_or(0) > 0)
}

/// `QuestArrow`: an arrow at the view's edge pointing to the quest, when it's off screen.
fn draw_quest_arrow(ui: &mut Ui, lay: &Layout, camera: &crate::view::Camera, q: Option<&GameObj>, desc: Option<&ObjectDesc>) {
    let s = lay.s;
    let (Some(q), Some(desc)) = (q, desc) else { return };
    let vw = lay.view_w();
    // The arrow, when it's off screen.
    let [px, py] = camera.to_screen(q.x, q.y, q.z);
    let margin = 26.0 * s;
    let (l, t, r, b) = (margin, margin + 60.0 * s, vw - margin, lay.h - margin);
    if px >= l && px <= r && py >= t && py <= b {
        return;
    }
    let (cx, cy) = (camera.cx as f32, camera.cy as f32);
    let (dx, dy) = (px - cx, py - cy);
    // Where the line from us to it leaves the inset view.
    let mut k = 1.0f32;
    if dx > 0.0 { k = k.min((r - cx) / dx); }
    if dx < 0.0 { k = k.min((l - cx) / dx); }
    if dy > 0.0 { k = k.min((b - cy) / dy); }
    if dy < 0.0 { k = k.min((t - cy) / dy); }
    let (ax, ay) = (cx + dx * k, cy + dy * k);
    let a = dy.atan2(dx);
    let (ca, sa) = (a.cos(), a.sin());
    let tri = |len: f32, wide: f32| -> [[f32; 2]; 3] {
        [[ax + ca * len, ay + sa * len], [ax - sa * wide, ay + ca * wide], [ax + sa * wide, ay - ca * wide]]
    };
    let white = ui.renderer.white();
    ui.renderer.triangle(white, tri(16.0 * s, 11.0 * s), [[0.5, 0.5]; 3], Tint::color(0x5A1010, 1.0));
    ui.renderer.triangle(white, tri(13.0 * s, 8.5 * s), [[0.5, 0.5]; 3], Tint::color(0xF98441, 1.0));
    // its picture behind the arrow, as the boss box draws it, fitted to 34 pixels (a big sprite
    // drawn at its own size covered the corner)
    let _ = desc;
    object_icon(ui, q.object_type, ax - ca * 30.0 * s, ay - sa * 30.0 * s, 34.0 * s);
}

/// The Scrying Glass's picture: the watched player's quest (`world`'s object `quest`), as their
/// own top left shows it, from `at`: its health and the five who did the most damage, and the
/// watched player's share under their name when they're not among them. Returns how far down it
/// reaches, or nothing when the quest isn't in sight.
pub fn draw_watched_boss(ui: &mut Ui, lay: &Layout, at: [f32; 2], world: &World, quest: Option<i32>, top: Option<&crate::game::QuestDamage>, watched: Option<&GameObj>) -> Option<f32> {
    let q = quest.and_then(|id| world.objects.get(&id)).filter(|_| boss_showing(world, quest))?;
    let desc = ui.data.objects.get(&q.object_type).filter(|d| d.enemy)?;
    let (hp, max) = (q.stat_int(stat::HP).unwrap_or(0), q.stat_int(stat::MAX_HP).unwrap_or(0));
    let me = watched.map(|p| (p, p.name().unwrap_or("")));
    Some(draw_boss(ui, lay, at, me, q, desc, hp, max, &HashMap::new(), top, true))
}

/// The boss's box at the top left (or from `at`): its picture, its name and a health bar; under
/// it, a see-through box with the five who did the most damage (their class, damage and share)
/// and `me`'s (us, or the one the Scrying Glass shows: their object and how their row is
/// labelled). Returns how far down they reach.
#[allow(clippy::too_many_arguments)]
fn draw_boss(
    ui: &mut Ui,
    lay: &Layout,
    at: [f32; 2],
    me: Option<(&GameObj, &str)>,
    q: &GameObj,
    desc: &ObjectDesc,
    hp: i32,
    max: i32,
    dealt: &HashMap<i32, i32>,
    top: Option<&crate::game::QuestDamage>,
    near: bool,
) -> f32 {
    let s = lay.s;
    let r = [at[0], at[1], HISTORY_W * s, 52.0 * s];
    hud_box(ui, r, s);
    if at == [0.0, 0.0] {
        square_corner(ui, color::PANEL_TOP, s);
    }
    // The picture, in a slot at the left.
    let slot = within(r, s, 6.0, 6.0, 40.0, 40.0);
    ui.slot_box(slot, Some(color::DANGER), false, s);
    object_icon(ui, q.object_type, slot[0] + slot[2] / 2.0, slot[1] + slot[3] / 2.0, slot[2] - 2.0 * s);
    let _ = desc;
    // The name, and the health bar under it.
    let name = q.name().unwrap_or(&desc.display_id).to_owned();
    let ns = lay.font(13.0);
    let mut nx = r[0] + 52.0 * s;
    // A rare, epic or legendary enemy's rank before its name, in its glow colour (stat 115).
    let rank = match q.stat_int(115) {
        Some(0xD865A5) => Some((tr("Legendary "), 0xD865A5)),
        Some(0xC183AF) => Some((tr("Epic "), 0xC183AF)),
        Some(0x82D9BC) => Some((tr("Rare "), 0x82D9BC)),
        _ => None,
    };
    if let Some((rank, c)) = rank {
        ui.label(rank, nx, r[1] + 6.0 * s, ns, true, c);
        nx += ui.measure(rank, ns, true);
    }
    ui.label(&name, nx, r[1] + 6.0 * s, ns, true, color::ACCENT_HI);
    let bar = within(r, s, 52.0, 26.0, 190.0, 18.0);
    theme::frame(ui.renderer, bar, 5.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::TRACK, 1.0), (theme::shade(color::TRACK, 0.08), 1.0)));
    let frac = (hp as f32 / max as f32).clamp(0.0, 1.0);
    if frac > 0.0 {
        let c = if frac > 0.5 { 0x3FC04A } else if frac > 0.25 { 0xE0B030 } else { 0xE0403E };
        let inner = [bar[0] + s, bar[1] + s, (bar[2] - 2.0 * s) * frac, bar[3] - 2.0 * s];
        theme::rounded(ui.renderer, inner, 4.0 * s, (theme::shade(c, 0.25), 1.0), (theme::shade(c, -0.2), 1.0));
    }
    let size = lay.font(11.0);
    let t = format!("{} / {}", group_digits(hp), group_digits(max));
    let tw = ui.measure(&t, size, true);
    ui.label(&t, bar[0] + (bar[2] - tw) / 2.0, bar[1] + (bar[3] - size * 1.22) / 2.0, size, true, color::TEXT);
    let mut bottom = r[1] + r[3];

    // Who did the most of it (the server's count, when it sends one), then how much we did
    // (BossHealthBar.setDamageInflicted), unless we're among them.
    let top = top.filter(|t| t.object_id == q.id);
    let (me, me_label) = (me.map(|m| m.0), me.map_or("", |m| m.1));
    let my_name = me.and_then(|p| p.name()).unwrap_or("");
    let shown: Vec<&crate::game::Hitter> = top.map(|t| t.hitters.iter().take(BOSS_TOP).collect()).unwrap_or_default();
    // our damage and assist credit
    let mine = top
        .map(|t| (t.mine, t.mine_assist))
        .filter(|&(d, a)| d > 0 || a > 0)
        .or_else(|| dealt.get(&q.id).copied().filter(|&d| d > 0 && near).map(|d| (d, 0)));
    let me_listed = shown.iter().any(|h| h.name == my_name);
    let rows = shown.len() + usize::from(mine.is_some() && !me_listed);
    if rows > 0 {
        let row_h = HITTER_ROW * s;
        let box_r = [r[0], bottom + GAP * s, r[2], row_h * rows as f32 + 8.0 * s];
        theme::fill(ui.renderer, box_r, 6.0 * s, 0x000000, 0.42);
        let mut y = box_r[1] + 4.0 * s;
        for (i, h) in shown.iter().enumerate() {
            let c = if h.name == my_name { color::ACCENT_HI } else { color::TEXT };
            hitter_row(ui, lay, [box_r[0] + 4.0 * s, y, box_r[2] - 8.0 * s, row_h], Some(i + 1), &h.name, h.class, (h.damage, h.assist), max, c);
            y += row_h;
        }
        if let (Some(d), false) = (mine, me_listed) {
            let class = me.map_or(0, |p| p.object_type);
            hitter_row(ui, lay, [box_r[0] + 4.0 * s, y, box_r[2] - 8.0 * s, row_h], None, me_label, class, d, max, color::ACCENT_HI);
        }
        bottom = box_r[1] + box_r[3];
    }
    bottom
}

/// How many of the quest's damage dealers show under it.
const BOSS_TOP: usize = 5;
/// The boss panel's and the history's width.
const HISTORY_W: f32 = 250.0;
/// A row of who hit a boss.
const HITTER_ROW: f32 = 17.0;
/// The most of who hit a boss the history lists.
const HISTORY_HITTERS: usize = 12;

/// A number with its thousands apart: 61,520.
pub fn group_digits(n: i32) -> String {
    let digits = n.unsigned_abs().to_string();
    let mut out = String::new();
    let sep = crate::i18n::current().thousands;
    for (i, c) in digits.chars().enumerate() {
        if i > 0 && (digits.len() - i) % 3 == 0 {
            out.push_str(sep);
        }
        out.push(c);
    }
    if n < 0 { format!("-{out}") } else { out }
}

/// An object's picture (a class, a boss), about `px` pixels, centred on (cx, cy).
/// The UI's own icons (`uiIcons16x16`, tools/draw_ui_icons.py), by cell.
pub mod ui_icon {
    pub const QUEST: u32 = 0;
    pub const NEXUS: u32 = 1;
    pub const DUNGEON: u32 = 2;
    pub const CROWN: u32 = 3;
    pub const CROWN_BROKEN: u32 = 4;
    pub const GRAVE: u32 = 5;
    pub const SWORDS: u32 = 6;
    pub const BANNER: u32 = 7;
    pub const TOWER: u32 = 8;
    pub const POTION: u32 = 9;
    pub const ANVIL: u32 = 10;
    pub const SKULL: u32 = 11;
    pub const HOURGLASS: u32 = 12;
}

/// One of the UI's icons (`ui_icon`), as big as fits in `px`, centred on (cx, cy).
pub fn ui_icon(ui: &mut Ui, cell: u32, cx: f32, cy: f32, px: f32) {
    let Some(src) = ui.sprites.tile_src("uiIcons16x16", cell) else { return };
    let side = src.w.max(src.h).max(1) as f32;
    let size = ((px * 20.0 / side).floor() as i32).max(1);
    let Some(icon) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, None) else { return };
    let (w, h) = (icon.w as f32, icon.h as f32);
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), Tint::NONE);
}

pub fn object_icon(ui: &mut Ui, object_type: u16, cx: f32, cy: f32, px: f32) {
    let Some(desc) = ui.data.objects.get(&object_type) else { return };
    let src = match &desc.texture.pick(0).main {
        TextureRef::Animated { set, index } => ui.sprites.char_src(set, *index, 0, 0),
        _ => ui.src(&desc.texture),
    };
    let Some(src) = src else { return };
    // Redrawn at the size it shows, the sprite itself (not its padded canvas) as big as fits in
    // `px`: `size` 100 draws each sprite pixel 5 pixels wide.
    let side = src.w.max(src.h).max(1) as f32;
    let size = ((px * 20.0 / side).floor() as i32).max(1);
    let Some(icon) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, None) else { return };
    let (w, h) = (icon.w as f32, icon.h as f32);
    // The canvas has more room above the sprite than below (see `item_icon`).
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), Tint::NONE);
}

/// One row of who hit a boss, in `r`: their class's picture, their place and name, then their
/// damage, their assist credit (healing and buffing, in green, when they have some) and the share
/// of the boss's health the two make.
#[allow(clippy::too_many_arguments)]
fn hitter_row(ui: &mut Ui, lay: &Layout, r: [f32; 4], place: Option<usize>, name: &str, class: u16, (damage, assist): (i32, i32), max: i32, c: u32) {
    let s = lay.s;
    let ds = lay.font(11.0);
    let ty = r[1] + (r[3] - ds * 1.22) / 2.0;
    if class != 0 {
        object_icon(ui, class, r[0] + 8.0 * s, r[1] + r[3] / 2.0, r[3]);
    }
    let label = place.map_or_else(|| name.to_owned(), |k| format!("{k}. {name}"));
    ui.label(&label, r[0] + 20.0 * s, ty, ds, true, c);
    let pct = if max > 0 { ((damage + assist).clamp(0, max) as f32 / max as f32 * 100.0).floor() as i32 } else { 0 };
    let share = format!("{pct}%");
    let sw = ui.measure(&share, ds, true);
    let right = r[0] + r[2] - 4.0 * s;
    ui.label(&share, right - sw, ty, ds, true, c);
    // a helper who never hit it shows only their assist
    let mut x = right - 40.0 * s;
    if damage > 0 || assist <= 0 {
        let dmg = group_digits(damage);
        x -= ui.measure(&dmg, ds, false);
        ui.label(&dmg, x, ty, ds, false, color::TEXT_DIM);
        x -= 6.0 * s;
    }
    if assist > 0 {
        let a = format!("+{}", group_digits(assist));
        x -= ui.measure(&a, ds, false);
        ui.label(&a, x, ty, ds, false, color::GOOD);
    }
}

/// Where the boss history goes at the top left: its button, and when open the list.
pub struct HistoryLayout {
    pub burger: [f32; 4],
    pub list: Option<[f32; 4]>,
    pub buttons: Vec<(Button, [f32; 4])>,
    rows: Vec<HistoryRow>,
}

enum HistoryRow {
    Title([f32; 4]),
    Empty([f32; 4]),
    Boss(usize, [f32; 4]),
    Hitter(usize, usize, [f32; 4]),
    More(usize, [f32; 4]),
    /// Behind a boss's list of who hit it.
    Backing([f32; 4]),
}

impl HistoryLayout {
    /// What the mouse can't fire through.
    pub fn areas(&self) -> Vec<[f32; 4]> {
        std::iter::once(self.burger).chain(self.list).collect()
    }
}

/// The boss history's layout: the button in the corner; open, the last bosses under it, and
/// under the one picked everyone who hit it.
pub fn history_layout(lay: &Layout, history: &[crate::game::BossFight], state: &HudState, y0: f32) -> HistoryLayout {
    let s = lay.s;
    let burger = [0.0, y0, BURGER * s, BURGER * s];
    let mut hl = HistoryLayout { burger, list: None, buttons: vec![(Button::History, burger)], rows: Vec::new() };
    if !state.history_open {
        return hl;
    }
    let top = burger[1] + burger[3];
    let (x, w) = (4.0 * s, (HISTORY_W - 8.0) * s);
    let mut y = top + 6.0 * s;
    hl.rows.push(HistoryRow::Title([x, y, w, 16.0 * s]));
    y += 18.0 * s;
    if history.is_empty() {
        hl.rows.push(HistoryRow::Empty([x, y, w, 18.0 * s]));
        y += 18.0 * s;
    }
    for (i, fight) in history.iter().enumerate() {
        let r = [x, y, w, 26.0 * s];
        hl.buttons.push((Button::HistoryBoss(i), r));
        hl.rows.push(HistoryRow::Boss(i, r));
        y += r[3];
        if state.history_pick == Some(i) {
            // A little space under the boss, then who hit it on a lighter backing.
            y += 4.0 * s;
            let backing = hl.rows.len();
            let start = y;
            y += 3.0 * s;
            for k in 0..fight.hitters.len().min(HISTORY_HITTERS) {
                hl.rows.push(HistoryRow::Hitter(i, k, [x, y, w, HITTER_ROW * s]));
                y += HITTER_ROW * s;
            }
            if fight.hitters.len() > HISTORY_HITTERS {
                hl.rows.push(HistoryRow::More(i, [x, y, w, 16.0 * s]));
                y += 16.0 * s;
            }
            y += 3.0 * s;
            hl.rows.insert(backing, HistoryRow::Backing([x, start, w, y - start]));
            y += 4.0 * s;
        }
    }
    hl.list = Some([0.0, top, HISTORY_W * s, y + 6.0 * s - top]);
    hl
}

/// The boss history: its button (on a tab of the list when open), the last bosses we hit,
/// with our share, and everyone who hit the one picked.
pub fn draw_history(ui: &mut Ui, lay: &Layout, hl: &HistoryLayout, history: &[crate::game::BossFight], state: &HudState, mouse: (f64, f64)) {
    let s = lay.s;
    let radius = 6.0 * s;
    match hl.list {
        Some(list) => group_shaped(ui, &[([hl.burger[0], hl.burger[1], hl.burger[2], hl.burger[3] + radius], true), (list, false)], s),
        None => group_shaped(ui, &[(hl.burger, true)], s),
    }
    if hl.burger[1] <= 0.0 {
        square_corner(ui, GROUP_FILL, s);
    }
    burger_button(ui, hl.burger, state.history_open, inside(hl.burger, mouse), s);
    let ds = lay.font(11.0);
    for row in &hl.rows {
        match *row {
            HistoryRow::Backing(r) => theme::fill(ui.renderer, r, 4.0 * s, 0xFFFFFF, 0.04),
            HistoryRow::Title(r) => ui.label(tr("Recent bosses"), r[0] + 6.0 * s, r[1], ds, true, color::TEXT_MUTED),
            HistoryRow::Empty(r) => ui.label(tr("Empty"), r[0] + 6.0 * s, r[1], ds, false, color::TEXT_DIM),
            HistoryRow::Boss(i, r) => {
                let fight = &history[i];
                let open = state.history_pick == Some(i);
                if open || inside(r, mouse) {
                    theme::fill(ui.renderer, r, 4.0 * s, if open { color::SECONDARY } else { 0xFFFFFF }, if open { 0.9 } else { 0.06 });
                }
                object_icon(ui, fight.object_type, r[0] + 13.0 * s, r[1] + r[3] / 2.0, r[3] - 2.0 * s);
                let ns = lay.font(12.0);
                ui.label(&fight.name, r[0] + 28.0 * s, r[1] + (r[3] - ns * 1.22) / 2.0, ns, true, color::ACCENT_HI);
                let pct = if fight.max_hp > 0 { ((fight.mine + fight.mine_assist).clamp(0, fight.max_hp) as f32 / fight.max_hp as f32 * 100.0).floor() as i32 } else { 0 };
                // Our share, then a small arrow: down when open, right when closed.
                let t = tf!("You {pct}%", pct);
                let tw = ui.measure(&t, ds, true);
                let (ax, ay, k) = (r[0] + r[2] - 10.0 * s, r[1] + r[3] / 2.0, 3.5 * s);
                ui.label(&t, ax - k - 6.0 * s - tw, r[1] + (r[3] - ds * 1.22) / 2.0, ds, true, color::TEXT_DIM);
                let tri = if open { [[ax - k, ay - k * 0.6], [ax + k, ay - k * 0.6], [ax, ay + k * 0.8]] } else { [[ax - k * 0.6, ay - k], [ax - k * 0.6, ay + k], [ax + k * 0.8, ay]] };
                let white = ui.renderer.white();
                ui.renderer.triangle(white, tri, [[0.5, 0.5]; 3], Tint::color(color::TEXT_DIM, 1.0));
            }
            HistoryRow::Hitter(i, k, r) => {
                let fight = &history[i];
                let h = &fight.hitters[k];
                let me = h.name == fight.me;
                hitter_row(ui, lay, r, Some(k + 1), &h.name, h.class, (h.damage, h.assist), fight.max_hp, if me { color::ACCENT_HI } else { color::TEXT });
            }
            HistoryRow::More(i, r) => {
                let more = history[i].hitters.len() - HISTORY_HITTERS;
                ui.label(&tf!("and {n} more", n = more), r[0] + 20.0 * s, r[1], ds, false, color::TEXT_MUTED);
            }
        }
    }
}

/// One chat line (`TextBoxLine`)./// One chat line (`TextBoxLine`).
#[derive(Debug, Clone)]
pub struct ChatLine {
    pub name: String,
    pub recipient: String,
    pub text: String,
    pub name_color: i32,
    pub text_color: i32,
    /// The speaker's rank (`TextBoxLine.rankIcon_`), or -1 for none.
    pub stars: i32,
    /// The speaker's title (`Text.title`): `TITLE_GILDED`, or 0 for none.
    pub title: u8,
    /// When it arrived, ms.
    pub at: i32,
    /// The game's answer to a command we'd just sent (`Game::add_chat`): shown even while the
    /// chat hides `ChatKind::System`, so a command never seems to do nothing.
    pub reply: bool,
}

/// `Text.title`: the speaker holds this season's Gilded Realm Pass.
pub const TITLE_GILDED: u8 = 1;
/// The "[Gilded]" tag's gold. Only the tag is drawn in it, so `draw_chat` knows it by its colour
/// and gives it its glint.
pub const GILDED_TAG: u32 = 0xF2D06B;

/// The Gilded tag: gold letters a soft light runs across every few seconds, left to right, with
/// a small four-point glint where it leaves. Quiet the rest of the time.
fn draw_gilded_tag(ui: &mut Ui, tag: &str, x: f32, y: f32, size: f32, line_h: f32, now: i32) {
    const PERIOD: i32 = 4200;
    const SWEEP: f32 = 900.0;
    let total = ui.measure_rich(tag.trim_end(), size).max(1.0);
    // where the light is along the tag, 0 to 1 (past 1: resting until the next pass)
    let t = (now.rem_euclid(PERIOD)) as f32 / SWEEP;
    let mut cx = x;
    for ch in tag.chars() {
        let s = ch.to_string();
        let w = ui.measure_rich(&s, size);
        let at = (cx + w / 2.0 - x) / total;
        let near = (1.0 - ((at - t * 1.3 + 0.15).abs() / 0.18)).clamp(0.0, 1.0);
        ui.label_rich(&s, cx, y, size, crate::pass::mix(GILDED_TAG, 0xFFF4C8, near * 0.85), now);
        cx += w;
    }
    // the glint as the light leaves the tag's end
    let fade = 1.0 - ((t - 1.0) / 0.25).abs();
    if fade > 0.0 {
        crate::pass::sparkle(ui.renderer, x + total + 1.0, y + line_h * 0.3, size * 0.35 * fade, 0xFFF4C8, 0.9 * fade);
    }
}

impl ChatLine {
    /// `getTextBlock`: the pieces and their colours. `me` is our name (for "To:" lines).
    pub fn pieces(&self, me: &str) -> Vec<(String, u32, bool)> {
        let mut name = self.name.clone();
        let mut name_color = if self.name_color == 0x12_3456 {
            0x00FE00
        } else if self.name_color != 0 {
            self.name_color as u32
        } else {
            0x00FF00
        };
        let mut text_color = if self.text_color != 0 { self.text_color as u32 } else { 0xFFFFFF };
        match self.name.as_str() {
            "" => text_color = 0xFFFF00,
            "&" => text_color = 0xCCBB00,
            "*Client*" => text_color = 0x0000FF,
            "*Help*" => text_color = 0xFF5B05,
            "*Error*" => text_color = 0xFF0000,
            _ => {}
        }
        if matches!(self.name.as_str(), "" | "&" | "*Client*" | "*Help*" | "*Error*") {
            name.clear();
        }
        if let Some(rest) = self.name.strip_prefix('#') {
            name = rest.to_owned();
            name_color = 0xFFA800;
        }
        if let Some(rest) = self.name.strip_prefix('@') {
            name = rest.to_owned();
            (name_color, text_color) = (0xFFFF00, 0xFFFF00);
        }
        let mut out = Vec::new();
        match self.recipient.as_str() {
            "" => {}
            "*Guild*" => (name_color, text_color) = (0xA6FF5D, 0xA6FF5D),
            "*Party*" => (name_color, text_color) = (0x78A0FF, 0x78A0FF),
            "*All*" => (name_color, text_color) = (0xF5C77E, 0xF5C77E),
            // a watcher's line in the Scrying Glass's chat while it shows us
            "*Glass*" => {
                text_color = GLASS_COLOUR;
                out.push((format!("[{}] ", tr("Scrying Glass")), GLASS_COLOUR, false));
            }
            to => {
                (name_color, text_color) = (0x00F0FF, 0x00F0FF);
                if self.name == me {
                    out.push(("To: ".to_owned(), 0x00F0FF, false));
                    name = to.to_owned();
                }
            }
        }
        if !name.is_empty() && self.title == TITLE_GILDED {
            out.push((format!("[{}] ", tr("Gilded")), GILDED_TAG, false));
        }
        if !name.is_empty() {
            out.push((format!("<{name}> "), name_color, false));
        }
        if self.is_help_call() {
            out.push((HELP_CALL_PREFIX.to_owned(), text_color, false));
            if let Some(place) = self.help_call_place() {
                out.push((format!("{place}. Accept the call or /visit them, or "), text_color, false));
            }
            out.push((HELP_CALL_LINK.to_owned(), color::ACCENT_HI, true));
            out.push((".".to_owned(), text_color, false));
        } else {
            out.push((self.text.clone(), text_color, false));
        }
        out
    }

    fn is_help_call(&self) -> bool {
        !self.name.is_empty() && self.help_call_place().is_some()
    }

    fn help_call_place(&self) -> Option<&str> {
        self.text
            .strip_prefix(HELP_CALL_PREFIX)?
            .strip_suffix(HELP_CALL_SUFFIX)?
            .strip_suffix(HELP_CALL_MIDDLE)
            .filter(|place| !place.is_empty())
    }
}

/// A line being typed: its text, scrolled to keep the cursor in sight, the selection behind it
/// and a blinking cursor, in `r` (x, y, width, height).
pub fn draw_line_edit(ui: &mut Ui, e: &crate::textedit::LineEdit, r: [f32; 4], size: f32, placeholder: &str, now: i32) {
    let ty = r[1] + (r[3] - size * 1.22) / 2.0;
    if e.text.is_empty() {
        ui.label(placeholder, r[0], ty, size, false, color::TEXT_MUTED);
    }
    let chars: Vec<(usize, char)> = e.text.char_indices().collect();
    let byte = |i: usize| chars.get(i).map_or(e.text.len(), |c| c.0);
    // The first character shown: as far left as keeps the cursor inside the box.
    let mut start = 0;
    while start < e.cursor && ui.measure(&e.text[byte(start)..byte(e.cursor)], size, false) > r[2] - 4.0 {
        start += 1;
    }
    let mut end = chars.len();
    while end > e.cursor && ui.measure(&e.text[byte(start)..byte(end)], size, false) > r[2] {
        end -= 1;
    }
    let x_of = |ui: &mut Ui, i: usize| r[0] + ui.measure(&e.text[byte(start)..byte(i.clamp(start, end))], size, false);
    if let Some((a, b)) = e.selection() {
        let (xa, xb) = (x_of(ui, a), x_of(ui, b));
        if xb > xa {
            ui.rect(xa, ty - 1.0, xb - xa, size * 1.3, color::ACCENT, 0.45);
        }
    }
    ui.label(&e.text[byte(start)..byte(end)], r[0], ty, size, false, color::TEXT);
    if (now / 530) % 2 == 0 {
        let x = x_of(ui, e.cursor);
        ui.rect(x.round(), ty, (size / 14.0).max(1.0).round(), size * 1.2, color::TEXT, 1.0);
    }
}

const HELP_CALL_PREFIX: &str = "is requesting help in ";
const HELP_CALL_MIDDLE: &str = ". Accept the call or /visit them, or ";
const HELP_CALL_LINK: &str = "click here to join and help";
const HELP_CALL_SUFFIX: &str = "click here to join and help.";

/// A wrapped chat row: the rank star leading it (a line's first row only), its pieces and the
/// player a help link visits.
type ChatRow = (Option<i32>, Vec<(String, u32, bool)>, Option<String>);

/// Where a line you type goes: this world (`Local`, as plain text always has), every player
/// (`All`), your guild or your party. Picked with the buttons above the chat box, or by typing
/// `/all`, `/local`, `/guild` or `/party` in front of a line.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub enum ChatChannel {
    All,
    #[default]
    Local,
    Guild,
    Party,
}

impl ChatChannel {
    /// The buttons, in order.
    pub const ALL: [ChatChannel; 4] = [ChatChannel::All, ChatChannel::Local, ChatChannel::Guild, ChatChannel::Party];

    /// The command that sends a line to this channel, or `None` for Local (plain text).
    pub fn command(self) -> Option<&'static str> {
        match self {
            ChatChannel::All => Some("/all"),
            ChatChannel::Local => None,
            ChatChannel::Guild => Some("/guild"),
            ChatChannel::Party => Some("/party"),
        }
    }

    /// The line as it is sent: a line that is already a command (`/tell`, `/all`...) goes as it is.
    pub fn send_line(self, line: &str) -> String {
        match self.command() {
            Some(command) if !line.trim_start().starts_with('/') => format!("{command} {line}"),
            _ => line.to_owned(),
        }
    }

    pub(crate) fn label(self) -> &'static str {
        match self {
            ChatChannel::All => tr("All"),
            ChatChannel::Local => tr("Local"),
            ChatChannel::Guild => tr("Guild"),
            ChatChannel::Party => tr("Party"),
        }
    }

    /// The channel's colour: its tab, the chat box while it's picked, and (All, Guild, Party)
    /// its lines in the chat.
    pub fn colour(self) -> u32 {
        match self {
            ChatChannel::All => 0xF5C77E,
            ChatChannel::Local => 0xD9D2EE,
            ChatChannel::Guild => 0xA6FF5D,
            ChatChannel::Party => 0x78A0FF,
        }
    }

    /// A channel by its command's name (`all`, `local`, `guild`, `party`), as `--chat` takes it.
    pub fn of(name: &str) -> Option<ChatChannel> {
        ChatChannel::ALL.into_iter().find(|c| match c.command() {
            Some(command) => command[1..].eq_ignore_ascii_case(name),
            None => name.eq_ignore_ascii_case("local"),
        })
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ChatClickTarget {
    Player(String),
    Visit(String),
    /// A channel button above the chat box: that channel for the lines typed from now on.
    Channel(ChatChannel),
    /// The menu button at the box's right end: open or close the list of kinds to show.
    ShowMenu,
    /// A row of that list: show or hide that kind of line.
    Show(ChatKind),
    /// The rest of the list (taken, so a click there leaves the chat open).
    ShowList,
}

#[derive(Debug, Clone, PartialEq)]
pub struct ChatClick {
    pub target: ChatClickTarget,
    pub rect: [f32; 4],
}

/// The chat box `r` and its channel tabs, which sit on its top edge like a browser's: the quiet
/// ones behind it, the picked one joined to it, both drawn in the channel's colour. Returns the
/// top of the tabs.
fn draw_chat_tabs(ui: &mut Ui, r: [f32; 4], channel: ChatChannel, mouse: (f32, f32), clicks: &mut Vec<ChatClick>, size: f32, s: f32) -> f32 {
    let accent = channel.colour();
    let radius = 6.0 * s;
    let b = s.max(1.0);
    let tab_size = (size * 0.95).round().max(12.0);
    let pad = 11.0 * s;
    let dot = (tab_size * 0.42).round().max(4.0);
    let tab_h = (tab_size * 1.85).round();
    let lowered = 3.0 * s;
    let top = r[1] - tab_h;
    // each tab's place, the widest label setting none apart from the others
    let mut tabs = Vec::new();
    let mut x = r[0] + 8.0 * s;
    for c in ChatChannel::ALL {
        let w = pad + dot + 7.0 * s + ui.measure(c.label(), tab_size, true) + pad;
        tabs.push((c, [x, top, w, tab_h]));
        x += w + 3.0 * s;
    }
    let under_mouse = |t: [f32; 4]| mouse.0 >= t[0] && mouse.1 >= t[1] && mouse.0 < t[0] + t[2] && mouse.1 < r[1];
    let text_at = |t: [f32; 4], drop: f32| t[1] + drop + (t[3] - drop - tab_size * 1.22) / 2.0;
    let draw_label = |ui: &mut Ui, c: ChatChannel, t: [f32; 4], drop: f32, (dot_alpha, rgb, bold): (f32, u32, bool)| {
        let cy = t[1] + drop + (t[3] - drop) / 2.0;
        theme::fill(ui.renderer, [t[0] + pad, cy - dot / 2.0, dot, dot], dot / 2.0, c.colour(), dot_alpha);
        ui.label(c.label(), t[0] + pad + dot + 7.0 * s, text_at(t, drop), tab_size, bold, rgb);
    };
    // the quiet tabs, a little lower, their feet hidden behind the box
    for &(c, t) in tabs.iter().filter(|(c, _)| *c != channel) {
        let hover = under_mouse(t);
        let body = [t[0], t[1] + lowered, t[2], t[3] - lowered + radius];
        let (top_rgb, bottom_rgb) = if hover { (theme::shade(color::PANEL_TOP, 0.08), color::PANEL_TOP) } else { (color::PANEL_TOP, color::PANEL_BOTTOM) };
        theme::frame(ui.renderer, body, radius, b, (if hover { color::BORDER_HI } else { color::BORDER }, 0.95), ((top_rgb, 0.9), (bottom_rgb, 0.92)));
        // bright and bold even while quiet, so every channel reads at a glance
        let text = if hover { 0xFFFFFF } else { color::TEXT };
        draw_label(ui, c, t, lowered, (1.0, text, true));
        clicks.push(ChatClick { target: ChatClickTarget::Channel(c), rect: [t[0], t[1], t[2], r[1] - t[1]] });
    }
    // the box, its edge and a soft glow in the channel's colour
    theme::fill(ui.renderer, [r[0] - 3.0 * s, r[1] - 3.0 * s, r[2] + 6.0 * s, r[3] + 6.0 * s], radius + 3.0 * s, accent, 0.16);
    // (one flat, opaque colour with the picked tab, so where they overlap they read as one piece)
    let inside = theme::shade(color::FIELD, 0.03);
    theme::frame(ui.renderer, r, radius, b, (accent, 0.9), ((inside, 1.0), (inside, 1.0)));
    // the picked tab, joined to the box: its frame open at the foot, over the box's edge
    if let Some(&(c, t)) = tabs.iter().find(|(c, _)| *c == channel) {
        theme::fill(ui.renderer, [t[0] - 3.0 * s, t[1] - 3.0 * s, t[2] + 6.0 * s, t[3] + 3.0 * s], radius + 3.0 * s, accent, 0.16);
        theme::frame(ui.renderer, [t[0], t[1], t[2], t[3] + radius], radius, b, (accent, 0.9), ((inside, 1.0), (inside, 1.0)));
        theme::fill(ui.renderer, [t[0] + b, r[1] - b, t[2] - 2.0 * b, radius + 2.0 * b], 0.0, inside, 1.0);
        // a bright line along the top, as the box's own highlight
        theme::fill(ui.renderer, [t[0] + radius, t[1] + b, t[2] - 2.0 * radius, b], 0.0, accent, 0.45);
        draw_label(ui, c, t, 0.0, (1.0, accent, true));
        clicks.push(ChatClick { target: ChatClickTarget::Channel(c), rect: [t[0], t[1], t[2], r[1] - t[1]] });
    }
    top
}

/// The colour of what the Scrying Glass's watchers say to the player it shows.
pub const GLASS_COLOUR: u32 = 0xB8A4FF;

/// Which channel a line of the chat came by: `*All*`, `*Guild*` and `*Party*` theirs, the rest
/// (plain lines, whispers, the server's own, the Scrying Glass's) Local.
pub fn channel_of(line: &ChatLine) -> ChatChannel {
    match line.recipient.as_str() {
        "*All*" => ChatChannel::All,
        "*Guild*" => ChatChannel::Guild,
        "*Party*" => ChatChannel::Party,
        _ => ChatChannel::Local,
    }
}

/// What a chat line is, for the list the box's menu button opens: a channel's (as `channel_of`
/// has it), a whisper, or the game's own (`System`: the server's notices, NPCs and bosses, the
/// Support Bot, help and errors). Each is a bit of `Settings::chat_hidden`, so all show to begin
/// with, and a kind added later shows until it's unticked.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ChatKind {
    All,
    Local,
    Guild,
    Party,
    Whispers,
    System,
}

impl ChatKind {
    /// The list's rows, in order.
    pub const ALL: [ChatKind; 6] = [ChatKind::All, ChatKind::Local, ChatKind::Guild, ChatKind::Party, ChatKind::Whispers, ChatKind::System];
    /// Every kind's bit.
    pub const EVERY: u8 = 0b11_1111;

    pub fn bit(self) -> u8 {
        1 << self as u8
    }

    fn label(self) -> &'static str {
        match self {
            ChatKind::All => tr("All"),
            ChatKind::Local => tr("Local"),
            ChatKind::Guild => tr("Guild"),
            ChatKind::Party => tr("Party"),
            ChatKind::Whispers => tr("Whispers"),
            ChatKind::System => tr("System"),
        }
    }

    /// The colour its lines are drawn in, which fills its box in the list while it's shown.
    fn colour(self) -> u32 {
        match self {
            ChatKind::All => ChatChannel::All.colour(),
            ChatKind::Local => ChatChannel::Local.colour(),
            ChatKind::Guild => ChatChannel::Guild.colour(),
            ChatKind::Party => ChatChannel::Party.colour(),
            ChatKind::Whispers => 0x00F0FF,
            // the server's own yellow
            ChatKind::System => 0xFFFF00,
        }
    }
}

/// Whether a line by `name` is the game's own rather than a player's: the server's notices (""
/// and "&"), the client's, help and errors, and what NPCs and bosses say ("#Name", "@Name").
pub fn is_system(name: &str) -> bool {
    matches!(name, "" | "&" | "*Client*" | "*Help*" | "*Error*") || name.starts_with('#') || name.starts_with('@')
}

/// What kind of line it is: its channel's; a whisper (to us or from us, its recipient a
/// player's name); or `System` for the game's own lines in Local.
pub fn kind_of(line: &ChatLine) -> ChatKind {
    match channel_of(line) {
        ChatChannel::All => ChatKind::All,
        ChatChannel::Guild => ChatKind::Guild,
        ChatChannel::Party => ChatKind::Party,
        ChatChannel::Local if !line.recipient.is_empty() && !line.recipient.starts_with('*') => ChatKind::Whispers,
        ChatChannel::Local if is_system(&line.name) => ChatKind::System,
        ChatChannel::Local => ChatKind::Local,
    }
}

/// Whether the chat shows `line` while the kinds in `hidden` are unticked.
pub fn chat_shows(line: &ChatLine, hidden: u8) -> bool {
    line.reply || hidden & kind_of(line).bit() == 0
}

/// A straight stroke from `a` to `b`, `w` thick.
fn stroke(ui: &mut Ui, a: [f32; 2], b: [f32; 2], w: f32, rgb: u32) {
    let (dx, dy) = (b[0] - a[0], b[1] - a[1]);
    let len = dx.hypot(dy).max(0.001);
    let (nx, ny) = (-dy / len * w / 2.0, dx / len * w / 2.0);
    let white = ui.renderer.white();
    let c = bsk_render::rgb_f32(rgb);
    let col = [[c[0], c[1], c[2], 1.0]; 3];
    let p = [[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]];
    ui.renderer.triangle_colors(white, [p[0], p[1], p[2]], [[0.5, 0.5]; 3], col);
    ui.renderer.triangle_colors(white, [p[0], p[2], p[3]], [[0.5, 0.5]; 3], col);
}

/// A tick box `b` (square): while `on`, filled with `rgb` and ticked in dark ink; else dark, with
/// a light edge so it reads as a box to tick.
fn tick_box(ui: &mut Ui, b: [f32; 4], on: bool, rgb: u32, hover: bool, s: f32) {
    let radius = (b[2] * 0.2).round().max(2.0);
    let edge = (1.5 * s).max(1.0).round();
    if on {
        theme::frame(ui.renderer, b, radius, edge, (theme::shade(rgb, -0.35), 1.0), ((theme::shade(rgb, 0.1), 1.0), (rgb, 1.0)));
        let k = b[2];
        let (x, y) = (b[0], b[1]);
        let w = (k * 0.15).max(2.0);
        let mid = [x + k * 0.42, y + k * 0.72];
        stroke(ui, [x + k * 0.2, y + k * 0.5], mid, w, 0x141020);
        stroke(ui, [mid[0] - w * 0.3, mid[1] + w * 0.3], [x + k * 0.8, y + k * 0.26], w, 0x141020);
    } else {
        let line = if hover { color::TEXT } else { color::TEXT_DIM };
        theme::frame(ui.renderer, b, radius, edge, (line, 1.0), ((color::FIELD, 1.0), (color::FIELD, 1.0)));
    }
}

/// The menu button (three bars) at the right end of the chat box `r`, opening the list of kinds
/// to show; its bars orange while some are hidden. Returns where it is.
fn draw_show_button(ui: &mut Ui, r: [f32; 4], (hidden, open): (u8, bool), mouse: (f32, f32), clicks: &mut Vec<ChatClick>, s: f32) -> [f32; 4] {
    let side = r[3] - 8.0 * s;
    let b = [r[0] + r[2] - side - 4.0 * s, r[1] + 4.0 * s, side, side];
    let hover = inside(b, (mouse.0 as f64, mouse.1 as f64));
    let filtered = hidden & ChatKind::EVERY != 0;
    let edge = if open || hover { color::BORDER_HI } else { color::BORDER };
    let (top, bottom) = if hover || open { (theme::shade(color::PANEL_TOP, 0.08), color::PANEL_TOP) } else { (color::PANEL_TOP, color::PANEL_BOTTOM) };
    theme::frame(ui.renderer, b, 5.0 * s, s.max(1.0), (edge, 0.95), ((top, 1.0), (bottom, 1.0)));
    let rgb = if filtered { color::ACCENT_HI } else if hover || open { color::TEXT } else { color::TEXT_DIM };
    let bar_w = (side * 0.52).round();
    let bar_h = (side * 0.1).round().max(2.0);
    let gap = (side * 0.18).round().max(3.0);
    let x = (b[0] + (side - bar_w) / 2.0).round();
    let y0 = (b[1] + side / 2.0 - bar_h / 2.0 - gap).round();
    for i in 0..3 {
        theme::fill(ui.renderer, [x, y0 + i as f32 * gap, bar_w, bar_h], bar_h / 2.0, rgb, 1.0);
    }
    clicks.push(ChatClick { target: ChatClickTarget::ShowMenu, rect: b });
    b
}

/// The list the menu button opens, above it: "Show in chat", then a row for each kind, its box
/// filled with the kind's colour while it's shown. Its clicks go first, before the chat's names
/// it covers.
fn draw_show_menu(ui: &mut Ui, button: [f32; 4], hidden: u8, mouse: (f32, f32), clicks: &mut Vec<ChatClick>, size: f32, s: f32) {
    let text_size = size.round().max(13.0);
    let title_size = (text_size * 0.85).round().max(11.0);
    let rh = (text_size * 2.0).round();
    let tick = (text_size * 1.15).round();
    let pad = 10.0 * s;
    let title = tr("Show in chat");
    let title_w = ui.measure(title, title_size, true) - tick - 10.0 * s;
    let widest = ChatKind::ALL.iter().map(|k| ui.measure(k.label(), text_size, true)).fold(title_w, f32::max);
    let w = pad + tick + 10.0 * s + widest + pad + 6.0 * s;
    let head = (title_size * 2.0).round();
    let h = head + rh * ChatKind::ALL.len() as f32 + 6.0 * s;
    let list = [button[0] + button[2] - w, button[1] - 6.0 * s - h, w, h];
    theme::frame(ui.renderer, list, 7.0 * s, s.max(1.0), (color::BORDER_HI, 1.0), ((color::PANEL_TOP, 1.0), (color::PANEL_BOTTOM, 1.0)));
    ui.label(title, list[0] + pad, list[1] + (head - title_size * 1.22) / 2.0 + 1.0 * s, title_size, true, color::TEXT_DIM);
    ui.rect(list[0] + pad, list[1] + head - 1.0, list[2] - 2.0 * pad, s.max(1.0), color::BORDER_HI, 1.0);
    let mut rows = Vec::new();
    for (i, kind) in ChatKind::ALL.into_iter().enumerate() {
        let row = [list[0] + 4.0 * s, list[1] + head + 2.0 * s + i as f32 * rh, list[2] - 8.0 * s, rh];
        let hover = inside(row, (mouse.0 as f64, mouse.1 as f64));
        if hover {
            theme::fill(ui.renderer, row, 5.0 * s, 0xFFFFFF, 0.07);
        }
        let on = hidden & kind.bit() == 0;
        let t = [(row[0] + pad - 4.0 * s).round(), (row[1] + (rh - tick) / 2.0).round(), tick, tick];
        tick_box(ui, t, on, kind.colour(), hover, s);
        let rgb = if on || hover { color::TEXT } else { color::TEXT_DIM };
        ui.label(kind.label(), t[0] + tick + 10.0 * s, row[1] + (rh - text_size * 1.22) / 2.0, text_size, true, rgb);
        rows.push(ChatClick { target: ChatClickTarget::Show(kind), rect: row });
    }
    rows.push(ChatClick { target: ChatClickTarget::ShowList, rect: list });
    clicks.splice(0..0, rows);
}

/// How long a chat line stays up while the input is closed, ms.
const CHAT_SHOW_MS: i32 = 30_000;

impl HudState {
    /// Open the player menu for `id` at `pos` (a name clicked in the chat).
    pub fn open_menu(&mut self, id: i32, pos: (f64, f64)) {
        self.menu = Some((id, (pos.0 as f32, pos.1 as f32)));
        self.ignore_asked = None;
    }
}

/// The chat box at the bottom left of the view: the newest lines (all of them, `scroll` rows
/// back, after Page Up), wrapped to fit, and the line being typed, `chat_size` times its usual
/// text, width and height (Options, Visuals), on a glass `chat_alpha` times its usual darkness.
/// The kinds of line in `hidden` (`ChatKind` bits) are left out; while typing, the menu button
/// at the box's right end picks them, its list open while `menu`. Returns clickable player
/// names, help links, the channel tabs and the menu button and list.
#[allow(clippy::too_many_arguments)]
pub fn draw_chat(
    ui: &mut Ui,
    lay: &Layout,
    lines: &[ChatLine],
    me: &str,
    input: Option<&crate::textedit::LineEdit>,
    channel: ChatChannel,
    (hidden, menu): (u8, bool),
    mouse: (f32, f32),
    scroll: Option<usize>,
    chat_size: f32,
    chat_alpha: f32,
    now: i32,
) -> Vec<ChatClick> {
    let mut clicks = Vec::new();
    let s = lay.s;
    let size = lay.font(14.0 * chat_size);
    let line_h = (size * 1.3).round();
    let margin = 10.0 * s;
    let max_w = (lay.chat_right() - 2.0 * margin - 16.0 * s).min(620.0 * s * chat_size).max(120.0);
    let max_rows = ((lay.h * (0.4 * chat_size).min(0.6)) / line_h).floor().max(3.0) as usize;
    let mut bottom = lay.h - margin;
    let mut button = None;
    if let Some(input) = input {
        let r = [margin, bottom - line_h - 12.0 * s, max_w + 16.0 * s, line_h + 12.0 * s];
        bottom = draw_chat_tabs(ui, r, channel, mouse, &mut clicks, size, s) - 6.0 * s;
        let b = draw_show_button(ui, r, (hidden, menu), mouse, &mut clicks, s);
        draw_line_edit(ui, input, [r[0] + 10.0 * s, r[1], b[0] - r[0] - 18.0 * s, r[3]], size, tr("Say something, or /help"), now);
        button = Some(b);
    }
    let lines: Vec<&ChatLine> = lines.iter().filter(|l| chat_shows(l, hidden)).collect();
    // Wrap the newest lines into rows, newest at the bottom. A speaker's rank star leads the
    // line's first row.
    let classes = crate::stars::class_count(ui.data);
    let star_k = size / 15.0;
    let star_w = 19.0 * star_k;
    let mut rows: Vec<ChatRow> = Vec::new();
    // the rows above those wrapped, a row a line at least: for the scroll bar
    let mut unwrapped = 0;
    for (n, line) in lines.iter().rev().enumerate() {
        if input.is_none() && scroll.is_none() && now - line.at > CHAT_SHOW_MS {
            break;
        }
        let star = (line.stars >= 0).then_some(line.stars);
        let wrapped = wrap(ui, &line.pieces(me), size, max_w, if star.is_some() { star_w } else { 0.0 });
        let help_target = line.is_help_call().then(|| line.name.clone());
        for (i, row) in wrapped.into_iter().enumerate().rev() {
            rows.push((
                if i == 0 { star } else { None },
                row,
                help_target.clone(),
            ));
        }
        if rows.len() >= max_rows + scroll.unwrap_or(0) {
            unwrapped = lines.len() - n - 1;
            break;
        }
    }
    let total = rows.len() + unwrapped;
    let skip = scroll.unwrap_or(0).min(rows.len().saturating_sub(max_rows.min(rows.len())));
    rows.drain(..skip);
    rows.truncate(max_rows);
    if rows.is_empty() {
        if let Some(b) = button.filter(|_| menu) {
            draw_show_menu(ui, b, hidden, mouse, &mut clicks, size, s);
        }
        return clicks;
    }
    // A dark glass behind the lines, so they read over any ground.
    let widest = rows
        .iter()
        .map(|(star, row, _)| {
            row.iter()
                .map(|(p, _, _)| ui.measure_rich(p, size))
                .sum::<f32>()
                + if star.is_some() { star_w } else { 0.0 }
        })
        .fold(0.0, f32::max);
    let back_h = rows.len() as f32 * line_h + 10.0 * s;
    let strong = input.is_some() || scroll.is_some();
    // while typing or scrolled back, the scroll bar on the left (when there's more than fits) and
    // the box at its full width, so it keeps its place and size from page to page
    let bar = strong && total > rows.len();
    let bar_w = if bar { 10.0 * s } else { 0.0 };
    let back_w = if strong { max_w + 16.0 * s + bar_w } else { widest + 16.0 * s };
    // as dark as Options, Visuals, Chat background says (none at 0%)
    let back_alpha = if strong { 0.55 } else { 0.32 } * chat_alpha.clamp(0.0, 1.0);
    if back_alpha > 0.0 {
        theme::fill(ui.renderer, [margin, bottom - back_h, back_w, back_h], 6.0 * s, 0x000000, back_alpha);
    }
    if skip > 0 {
        let t = tn!(skip, "{n} newer line below (Page Down)|{n} newer lines below (Page Down)");
        let small = lay.font(11.0);
        ui.label(&t, margin + 8.0 * s, bottom - back_h - small * 1.4, small, true, color::TEXT_DIM);
    }
    // the scroll bar: where the rows shown are in all of it (Page Up and Down, or the wheel, move it)
    if bar {
        let track = [margin + 5.0 * s, bottom - back_h + 5.0 * s, 4.0 * s, back_h - 10.0 * s];
        theme::fill(ui.renderer, track, 2.0 * s, 0x000000, 0.55);
        let h = (track[3] * rows.len() as f32 / total as f32).max(10.0 * s);
        let from_bottom = (track[3] - h) * (skip as f32 / (total - rows.len()).max(1) as f32).min(1.0);
        theme::fill(ui.renderer, [track[0], track[1] + track[3] - h - from_bottom, track[2], h], 2.0 * s, color::ACCENT, 0.9);
    }
    for (i, (star, row, help_target)) in rows.iter().enumerate() {
        let y = bottom - 5.0 * s - line_h * (i as f32 + 1.0);
        let mut x = margin + 8.0 * s + bar_w;
        if let Some(stars) = *star {
            crate::stars::icon(ui.renderer, x + 8.0 * star_k, y + line_h / 2.0, star_k, crate::stars::color(stars, classes));
            x += star_w;
        }
        for (piece, c, help_link) in row {
            let w = ui.measure_rich(piece, size);
            // A player's name ("<Name> "; not NPCs' or announcements'): clickable.
            if let Some(name) = piece.strip_prefix('<').and_then(|p| p.strip_suffix("> ")) {
                if !matches!(*c, 0xFFA800 | 0xFFFF00) && !name.is_empty() && name != me {
                    clicks.push(ChatClick {
                        target: ChatClickTarget::Player(name.to_owned()),
                        rect: [x, y, w, line_h],
                    });
                }
            }
            let shown_color = if *help_link { color::ACCENT_HI } else { *c };
            if *c == GILDED_TAG && !*help_link {
                draw_gilded_tag(ui, piece, x, y, size, line_h, now);
            } else {
                ui.label_rich(piece, x, y, size, shown_color, now);
            }
            if *help_link {
                ui.rect(x, y + line_h - 1.0, w, 1.0, color::ACCENT_HI, 1.0);
                if let Some(target) = help_target {
                    clicks.push(ChatClick {
                        target: ChatClickTarget::Visit(target.clone()),
                        rect: [x, y, w, line_h],
                    });
                }
            }
            x += w;
        }
    }
    // the list last, over the lines it covers
    if let Some(b) = button.filter(|_| menu) {
        draw_show_menu(ui, b, hidden, mouse, &mut clicks, size, s);
    }
    clicks
}

/// `CreditDisplay`: your gold and fame, each before its icon, beside the minimap (no box),
/// under your rank and its star (`GameSprite.rankText_`) in maps that show it, and the frame
/// rate (`fps`) at the foot when it's on. Each count is centred on its icon by the middle of
/// its digits. A small gold "+" before the gold opens the Gold Store on the website; returns
/// where it is, for clicks.
pub fn draw_credits(ui: &mut Ui, lay: &Layout, me: &GameObj, show_rank: bool, fps: Option<&str>, mouse: (f64, f64)) -> [f32; 4] {
    let s = lay.s;
    let size = lay.font(16.0);
    let fps_size = lay.font(12.0);
    let row_h = 24.0 * s;
    let pad = 8.0 * s;
    let rank = me.stat_int(30).filter(|&n| n >= 0 && show_rank);
    // CREDITS_STAT and FAME_STAT (the account's fame).
    let (gold, fame) = (me.stat_int(35).unwrap_or(0), me.stat_int(39).unwrap_or(0));
    // As wide as the widest line, at least wide enough for a few digits.
    let mut inner = 72.0 * s;
    for v in [rank.unwrap_or(0), gold, fame] {
        inner = inner.max(ui.measure(&v.to_string(), size, true) + 24.0 * s);
    }
    // the gold's row also holds the "+"
    let plus = (17.0 * s).round();
    inner = inner.max(ui.measure(&gold.to_string(), size, true) + 24.0 * s + plus + 6.0 * s);
    if let Some(t) = fps {
        inner = inner.max(ui.measure(t, fps_size, true));
    }
    let right_edge = lay.credits_right();
    let w = inner + 2.0 * pad;
    let r = [right_edge - w, lay.minimap_box()[1], w, 0.0];
    let right = right_edge - pad;
    let icon_x = right - 12.0 * s;
    let text_mid = ui.digit_middle(size, true);
    let count = |ui: &mut Ui, value: i32, cy: f32, color: u32| {
        let t = value.to_string();
        let tw = ui.measure(&t, size, true);
        ui.label(&t, right - 24.0 * s - tw, (cy - text_mid).round(), size, true, color);
    };
    let mut cy = r[1] + 4.0 * s + row_h / 2.0;
    // NUM_STARS_STAT, with the star in its rank's colour.
    if let Some(stars) = rank {
        let classes = crate::stars::class_count(ui.data);
        // A star reaches `outer` above its centre but only 0.81 of that below, so it's drawn a
        // little low to look centred.
        let outer = 8.5 * s;
        theme::star(ui.renderer, icon_x, cy + outer * 0.095, outer, crate::stars::color(stars, classes));
        count(ui, stars, cy, crate::stars::GREY);
        cy += row_h;
    }
    // lofiObj3's coin and fame icons.
    let mut buy = [0.0; 4];
    for (value, icon) in [(gold, 225), (fame, 224)] {
        ui.tile_icon("lofiObj3", icon, 40, icon_x, cy, s);
        count(ui, value, cy, 0xFFFFFF);
        if icon == 225 {
            let tw = ui.measure(&value.to_string(), size, true);
            buy = [(right - 24.0 * s - tw - 6.0 * s - plus).round(), (cy - plus / 2.0).round(), plus, plus];
        }
        cy += row_h;
    }
    if let Some(t) = fps {
        let tw = ui.measure(t, fps_size, true);
        ui.label(t, right - tw, cy - row_h / 2.0, fps_size, true, 0xB0FFB0);
    }
    draw_buy_gold(ui, buy, s, inside(buy, mouse));
    buy
}

/// The HUD's Buy gold button: a gold chip with a dark "+", brighter under the mouse, which then
/// says what it does to its left. Also the character list's, beside the gold there.
pub(crate) fn draw_buy_gold(ui: &mut Ui, r: [f32; 4], s: f32, hover: bool) {
    let radius = 4.0 * s;
    let base = if hover { theme::shade(color::GOLD, 0.18) } else { color::GOLD };
    if hover {
        theme::fill(ui.renderer, [r[0] - 2.0 * s, r[1] - 2.0 * s, r[2] + 4.0 * s, r[3] + 4.0 * s], radius + 2.0 * s, color::GOLD, 0.25);
    }
    theme::shadow(ui.renderer, r, radius, 2.0 * s, 0.4);
    theme::rounded(ui.renderer, r, radius, (theme::shade(base, 0.2), 1.0), (theme::shade(base, -0.22), 1.0));
    theme::fill(ui.renderer, [r[0] + radius * 0.6, r[1] + s.max(1.0), r[2] - radius * 1.2, s.max(1.0)], 0.0, 0xFFFFFF, 0.35);
    // the "+", drawn so it sits exactly in the middle
    let (cx, cy) = (r[0] + r[2] / 2.0, r[1] + r[3] / 2.0);
    let (arm, thick) = ((r[2] * 0.3).round(), (2.0 * s).round().max(2.0));
    ui.rect((cx - arm).round(), (cy - thick / 2.0).round(), 2.0 * arm, thick, color::ACCENT_TEXT, 1.0);
    ui.rect((cx - thick / 2.0).round(), (cy - arm).round(), thick, 2.0 * arm, color::ACCENT_TEXT, 1.0);
    if hover {
        let label = tr("Buy gold");
        let ts = (13.0 * s).round().max(9.0);
        let (tw, pad) = (ui.measure(label, ts, true), 6.0 * s);
        let tip = [(r[0] - 6.0 * s - tw - 2.0 * pad).round(), (cy - (ts * 1.22 + 6.0 * s) / 2.0).round(), (tw + 2.0 * pad).round(), (ts * 1.22 + 6.0 * s).round()];
        theme::frame(ui.renderer, tip, 4.0 * s, s.max(1.0), (color::GOLD, 0.8), ((color::PANEL_TOP, 0.96), (color::PANEL_BOTTOM, 0.96)));
        ui.label(label, tip[0] + pad, tip[1] + 3.0 * s, ts, true, color::GOLD);
    }
}

/// `ArenaMenu`: the wave and the time, at the top middle of the view.
pub fn draw_arena(ui: &mut Ui, lay: &Layout, arena: (i32, i32, i32, bool), now: i32) {
    let s = lay.s;
    let (wave, secs, since, running) = arena;
    let secs = secs + if running { (now - since).max(0) / 1000 } else { 0 };
    let r = [((lay.w - 170.0 * s) / 2.0).round(), 0.0, 170.0 * s, 58.0 * s];
    hud_box(ui, r, s);
    let small = lay.font(10.5);
    let big = lay.font(19.0);
    let cols = [(tr("WAVE"), wave.to_string()), (tr("TIME"), format!("{:02}:{:02}", secs / 60, secs % 60))];
    for (i, (label, value)) in cols.iter().enumerate() {
        let cx = r[0] + r[2] * (i as f32 + 0.5) / 2.0;
        let lw = ui.measure(label, small, true);
        ui.label(label, cx - lw / 2.0, r[1] + 8.0 * s, small, true, color::TEXT_MUTED);
        let vw = ui.measure(value, big, true);
        ui.label(value, cx - vw / 2.0, r[1] + 24.0 * s, big, true, if i == 0 { color::ACCENT_HI } else { color::TEXT });
    }
}

/// The Arena's combine picks: the next fight is worth this many waves.
pub const ARENA_PICKS: [u8; 3] = [1, 2, 5];

/// At most this many voters are listed in the Arena's vote box.
const ARENA_VOTERS_SHOWN: usize = 6;

/// Where the Arena's vote box and its buttons go: under the wave box, centred.
pub struct ArenaVoteLayout {
    pub frame: [f32; 4],
    pub next: [f32; 4],
    pub picks: [(u8, [f32; 4]); 3],
    /// The summary's top, the next fight's preview's (when there is one), and the voters' list's.
    pub summary_y: f32,
    pub preview_y: f32,
    pub voters_y: f32,
}

/// The preview of the next fight in the vote box: two lines (Season 2 servers send it).
const ARENA_PREVIEW_H: f32 = 40.0;

pub fn arena_vote_layout(lay: &Layout, v: &bsk_proto::ArenaVotes, preview: bool) -> ArenaVoteLayout {
    let s = lay.s;
    let (w, pad) = (252.0, 8.0);
    let rows = v.voters.len().min(ARENA_VOTERS_SHOWN) as f32;
    let preview_h = if preview { ARENA_PREVIEW_H } else { 0.0 };
    // the Next button, the combine row, two lines of summary, the next fight, the voters
    let h = pad + 30.0 + 8.0 + 26.0 + 6.0 + 30.0 + preview_h + if rows > 0.0 { 4.0 + rows * 15.0 } else { 0.0 } + pad;
    let frame = [((lay.w - w * s) / 2.0).round(), (62.0 * s).round(), w * s, h * s];
    let at = |x: f32, y: f32, bw: f32, bh: f32| within(frame, s, x, y, bw, bh);
    let next = at(pad, pad, w - 2.0 * pad, 30.0);
    let pick_y = pad + 38.0;
    let picks = std::array::from_fn(|i| (ARENA_PICKS[i], at(w - pad - (3 - i) as f32 * 44.0 + 4.0, pick_y, 40.0, 26.0)));
    ArenaVoteLayout {
        frame,
        next,
        picks,
        summary_y: frame[1] + (pick_y + 32.0) * s,
        preview_y: frame[1] + (pick_y + 66.0) * s,
        voters_y: frame[1] + (pick_y + 66.0 + preview_h) * s,
    }
}

/// A round's shape (`ArenaRoundInfo::format`) as players read it; empty for a standard round.
pub fn arena_format_name(format: u8) -> &'static str {
    match format {
        1 => tr("Horde"),
        2 => tr("Clash"),
        3 => tr("Boss Rush"),
        4 => tr("Showdown"),
        5 => tr("Throwback"),
        _ => "",
    }
}

/// What a round's shape means, for the banner.
pub fn arena_format_help(format: u8) -> &'static str {
    match format {
        1 => tr("No boss, but three times the monsters"),
        2 => tr("Two dungeons at once, each with its boss"),
        3 => tr("Three bosses, one after another"),
        4 => tr("A fight of its own, every tenth wave"),
        5 => tr("An old foe returns, Legendary"),
        _ => "",
    }
}

/// A round's twist (`ArenaRoundInfo::twist`); empty for none.
pub fn arena_twist_name(twist: u8) -> &'static str {
    match twist {
        1 => tr("Elite"),
        2 => tr("Swarm"),
        3 => tr("Ironclad"),
        4 => tr("Frenzy"),
        5 => tr("Bounty"),
        6 => tr("Blessing"),
        7 => tr("Golden"),
        _ => "",
    }
}

/// What a twist does, for the banner.
pub fn arena_twist_help(twist: u8) -> &'static str {
    match twist {
        1 => tr("The bosses are Epic, some monsters Rare"),
        2 => tr("Twice the monsters"),
        3 => tr("The monsters have more defense"),
        4 => tr("The monsters move faster"),
        5 => tr("This wave pays twice the fame"),
        6 => tr("You hit harder and faster for 20 seconds"),
        7 => tr("This wave's loot isn't halved"),
        _ => "",
    }
}

/// A twist's colour: ember for the monsters' own, green for the players' gifts.
fn arena_twist_color(twist: u8) -> u32 {
    if matches!(twist, 5..=7) { color::GOOD } else { color::ACCENT_HI }
}

/// A round's title with its shape and twist after it: "The Snake Pit  ·  Boss Rush  ·  Elite".
fn arena_round_pieces(r: &bsk_proto::ArenaRoundInfo) -> Vec<(String, u32)> {
    let mut out = vec![(r.title.clone(), if r.format == 4 { color::GOLD } else { color::TEXT })];
    let f = arena_format_name(r.format);
    if !f.is_empty() && r.format != 4 {
        out.push((format!("  ·  {f}"), color::TEXT_DIM));
    }
    let t = arena_twist_name(r.twist);
    if !t.is_empty() {
        out.push((format!("  ·  {t}"), arena_twist_color(r.twist)));
    }
    out
}

/// Coloured pieces on one line, centred on `cx`, the title cut to fit `max_w`.
fn arena_pieces_centred(ui: &mut Ui, pieces: &[(String, u32)], cx: f32, y: f32, size: f32, bold: bool, max_w: f32) {
    let rest: f32 = pieces.iter().skip(1).map(|(t, _)| ui.measure(t, size, bold)).sum();
    let mut pieces = pieces.to_vec();
    if let Some(first) = pieces.first_mut() {
        first.0 = crate::npc::fit(ui, &first.0, size, (max_w - rest).max(40.0));
    }
    let total: f32 = pieces.iter().map(|(t, _)| ui.measure(t, size, bold)).sum();
    let mut x = (cx - total / 2.0).round();
    for (t, c) in &pieces {
        ui.label(t, x, y, size, bold, *c);
        x += ui.measure(t, size, bold);
    }
}

/// The round being fought, in a strip under the wave box while no vote box is there: its title,
/// shape and twist (the first round's, and how many more a combined fight brings).
pub fn draw_arena_round(ui: &mut Ui, lay: &Layout, fight: &bsk_proto::ArenaRound) {
    let Some(first) = fight.rounds.first() else { return };
    let s = lay.s;
    let w = 300.0 * s;
    let r = [((lay.w - w) / 2.0).round(), (62.0 * s).round(), w, 26.0 * s];
    hud_box(ui, r, s);
    let size = lay.font(12.0);
    let mut pieces = arena_round_pieces(first);
    if fight.rounds.len() > 1 {
        pieces.push((tf!("  ·  +{n} more", n = fight.rounds.len() - 1), color::TEXT_MUTED));
    }
    arena_pieces_centred(ui, &pieces, r[0] + r[2] / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, true, r[2] - 20.0 * s);
}

/// How long the Arena's banners stay (ms), the last part fading.
pub const ARENA_BANNER_MS: i32 = 4200;

/// The banner over the world as a fight begins (its waves, its title large, its shape and twist
/// and what they mean, its bosses' portraits), an Empowered boss rises, a boss rush's next
/// boss comes, or a realm event comes Empowered (what it's worth, and a monster of it).
pub fn draw_arena_banner(ui: &mut Ui, lay: &Layout, banner: &(bsk_proto::ArenaRound, i32), now: i32) {
    const EMPOWERED: u32 = 0xFF4FD8;
    let (b, at) = banner;
    let age = now - at;
    if !(0..ARENA_BANNER_MS).contains(&age) {
        return;
    }
    let Some(first) = b.rounds.first() else { return };
    // in quickly, out slowly
    let alpha = if age < 250 { age as f32 / 250.0 } else if age > ARENA_BANNER_MS - 900 { (ARENA_BANNER_MS - age) as f32 / 900.0 } else { 1.0 };
    let s = lay.s;
    let cx = (lay.view_w() / 2.0).round();
    let top = (lay.h * 0.17).round();
    let w = (lay.view_w() * 0.9).min(620.0 * s);
    let (kicker, kicker_color, title, title_color) = match b.kind {
        2 => (tr("EMPOWERED").to_owned(), EMPOWERED, tf!("{name} has risen!", name = first.title), EMPOWERED),
        3 => (tr("NEXT CHALLENGER").to_owned(), color::ACCENT_HI, first.title.clone(), color::TEXT),
        4 => (tr("EMPOWERED EVENT").to_owned(), EMPOWERED, first.title.clone(), color::TEXT),
        _ => {
            let waves = if b.last_wave > b.wave { tf!("WAVES {from}–{to}", from = b.wave, to = b.last_wave) } else { tf!("WAVE {wave}", wave = b.wave) };
            let showdown = first.format == 4;
            (waves, if showdown { color::GOLD } else { color::ACCENT_HI }, first.title.clone(), if showdown { color::GOLD } else { color::TEXT })
        }
    };
    let ks = lay.font(13.0);
    let ts = lay.font(26.0);
    let hs = lay.font(12.0);
    // what the shape and twist mean (a fight beginning only)
    let mut notes: Vec<(String, u32)> = Vec::new();
    if b.kind == 1 {
        for r in b.rounds.iter().take(3) {
            let f = arena_format_name(r.format);
            if !f.is_empty() && !notes.iter().any(|(t, _)| t.starts_with(f)) {
                notes.push((format!("{f}: {}", arena_format_help(r.format)), color::TEXT_DIM));
            }
            let t = arena_twist_name(r.twist);
            if !t.is_empty() && !notes.iter().any(|(n, _)| n.starts_with(t)) {
                notes.push((format!("{t}: {}", arena_twist_help(r.twist)), arena_twist_color(r.twist)));
            }
        }
        if b.rounds.len() > 1 {
            let more = b.rounds.iter().skip(1).map(|r| r.title.as_str()).collect::<Vec<_>>().join(", ");
            notes.insert(0, (tf!("Then: {rounds}", rounds = more), color::TEXT_MUTED));
        }
    }
    if b.kind == 4 {
        notes.push((tr("The realm's restless dead pour into it").to_owned(), color::TEXT_DIM));
        notes.push((tr("Double cores  ·  three times the Realmforged chance").to_owned(), color::GOLD));
    }
    let bosses: Vec<u16> = b.rounds.iter().flat_map(|r| r.bosses.iter().copied()).take(6).collect();
    let portrait = 40.0 * s;
    let h = 14.0 * s + ks * 1.4 + ts * 1.3 + notes.len() as f32 * hs * 1.45 + if bosses.is_empty() { 0.0 } else { portrait + 8.0 * s } + 12.0 * s;
    let r = [(cx - w / 2.0).round(), top, w, h];
    theme::fill(ui.renderer, r, 10.0 * s, 0x0B0814, 0.72 * alpha);
    theme::fill(ui.renderer, [r[0] + 24.0 * s, r[1], r[2] - 48.0 * s, 2.0 * s], 1.0 * s, kicker_color, 0.9 * alpha);
    let mut y = r[1] + 10.0 * s;
    let label = |ui: &mut Ui, text: &str, y: f32, size: f32, bold: bool, c: u32| {
        let text = crate::npc::fit(ui, text, size, w - 30.0 * s);
        let tw = ui.measure(&text, size, bold);
        ui.label_alpha(&text, (cx - tw / 2.0).round(), y, size, bold, c, alpha);
    };
    label(ui, &kicker, y, ks, true, kicker_color);
    y += ks * 1.4;
    label(ui, &title, y, ts, true, title_color);
    y += ts * 1.3;
    for (t, c) in &notes {
        label(ui, t, y, hs, false, *c);
        y += hs * 1.45;
    }
    if !bosses.is_empty() {
        let n = bosses.len() as f32;
        let gap = 10.0 * s;
        let mut x = cx - (n * portrait + (n - 1.0) * gap) / 2.0 + portrait / 2.0;
        for t in bosses {
            object_icon(ui, t, x, y + portrait / 2.0 + 2.0 * s, portrait);
            x += portrait + gap;
        }
    }
}

/// The Arena's votes between waves, under its wave box (`ArenaVotes`): Next with its count (the
/// wave starts once enough want it), the combine picks with ours lit (those above what the next
/// fight may combine dimmed), what the next fight will be, and who voted what.
pub fn draw_arena_votes(ui: &mut Ui, lay: &Layout, v: &bsk_proto::ArenaVotes, next: Option<&bsk_proto::ArenaRound>, me: Option<i32>, mouse: (f64, f64)) {
    if !v.open {
        return;
    }
    let s = lay.s;
    let al = arena_vote_layout(lay, v, next.is_some());
    hud_box(ui, al.frame, s);
    let mine = v.voters.iter().find(|p| Some(p.object_id) == me);
    let voted = mine.is_some_and(|p| p.next);
    let count = v.voters.iter().filter(|p| p.next).count();
    let label = if v.starting { tr("Starting…").to_owned() } else { tf!("Next wave  {count}/{needed}", count, needed = v.next_needed) };
    // ember until we've voted, then quiet (a click takes it back)
    ui.button(al.next, &label, if voted || v.starting { Kind::Secondary } else { Kind::Primary }, !v.starting && inside(al.next, mouse), s);

    let x0 = al.frame[0] + 10.0 * s;
    let small = lay.font(11.0);
    let (_, r0) = al.picks[0];
    ui.label(tr("Combine"), x0, (r0[1] + r0[3] / 2.0 - ui.digit_middle(small, true)).round(), small, true, color::TEXT_DIM);
    let pick = mine.map_or(0, |p| p.pick);
    for (k, r) in al.picks {
        let usable = k <= v.max_combine;
        ui.button(r, &format!("+{k}"), if pick == k { Kind::Primary } else { Kind::Secondary }, usable && inside(r, mouse), s);
        if !usable {
            theme::fill(ui.renderer, r, 6.0 * s, 0x000000, 0.55);
        }
    }

    // What the next fight is, and what a combine needs.
    let w = v.next_wave;
    let fight = if v.combine > 1 { tf!("Next fight: waves {w}–{last}", w, last = w + v.combine as i32 - 1) } else { tf!("Next fight: wave {w}", w) };
    let size = lay.font(12.0);
    let fw = ui.measure(&fight, size, true);
    let cx = al.frame[0] + al.frame[2] / 2.0;
    ui.label(&fight, (cx - fw / 2.0).round(), al.summary_y, size, true, if v.combine > 1 { color::ACCENT_HI } else { color::TEXT });
    let note = if v.voters.len() > 1 {
        tf!("A combine needs {needed} of {all} players", needed = v.combine_needed, all = v.voters.len())
    } else if v.max_combine == 2 && v.next_wave >= 28 {
        tr("From wave 30, at most two waves at a time").to_owned()
    } else {
        String::new()
    };
    let tiny = lay.font(10.0);
    let nw = ui.measure(&note, tiny, false);
    ui.label(&note, (cx - nw / 2.0).round(), al.summary_y + 16.0 * s, tiny, false, color::TEXT_MUTED);

    // What the next fight will be: its first round, and the rest counted.
    if let Some(first) = next.and_then(|n| n.rounds.first()) {
        let n = next.map_or(0, |n| n.rounds.len());
        let y = al.preview_y + 2.0 * s;
        theme::fill(ui.renderer, [al.frame[0] + 10.0 * s, y - 3.0 * s, al.frame[2] - 20.0 * s, s.max(1.0)], 0.0, 0xFFFFFF, 0.08);
        let head = if n > 1 { tf!("Up next, and {n} more:", n = n - 1) } else { tr("Up next:").to_owned() };
        let hw = ui.measure(&head, tiny, true);
        ui.label(&head, (cx - hw / 2.0).round(), y + 1.0 * s, tiny, true, color::TEXT_MUTED);
        let size = lay.font(12.0);
        arena_pieces_centred(ui, &arena_round_pieces(first), cx, y + 15.0 * s, size, true, al.frame[2] - 20.0 * s);
    }

    // Who voted what: Next in green, the pick in ember.
    let mut y = al.voters_y;
    let right = al.frame[0] + al.frame[2] - 10.0 * s;
    for p in v.voters.iter().take(ARENA_VOTERS_SHOWN) {
        let name_color = if Some(p.object_id) == me { color::GOLD } else { color::TEXT };
        ui.label(&p.name, x0, y, small, true, name_color);
        let mut x = right;
        if p.pick > 0 {
            let t = format!("+{}", p.pick);
            x -= ui.measure(&t, small, true);
            ui.label(&t, x, y, small, true, color::ACCENT_HI);
            x -= 8.0 * s;
        }
        let (t, c) = if p.next { (tr("Next"), color::GOOD) } else { (tr("waiting"), color::TEXT_MUTED) };
        x -= ui.measure(t, small, !p.next);
        ui.label(t, x, y, small, p.next, c);
        y += 15.0 * s;
    }
    if v.voters.len() > ARENA_VOTERS_SHOWN {
        // the rest only counted, under the box's last row
        let t = tf!("and {n} more", n = v.voters.len() - ARENA_VOTERS_SHOWN);
        ui.label(&t, x0, y - 15.0 * s + small, tiny, false, color::TEXT_MUTED);
    }
}

/// Where the visit request goes: the world's top right corner, under the gold and fame.
pub struct VisitLayout {
    pub frame: [f32; 4],
    pub yes: [f32; 4],
    pub no: [f32; 4],
}

pub fn visit_layout(lay: &Layout) -> VisitLayout {
    let s = lay.s;
    let (w, h, pad) = (220.0, 84.0, 8.0);
    let right = lay.credits_right() - 8.0 * s;
    let frame = [(right - w * s).round(), (lay.minimap_box()[1] + 118.0 * s).round(), w * s, h * s];
    let bw = (w - 3.0 * pad) / 2.0;
    let yes = within(frame, s, pad, h - pad - 28.0, bw, 28.0);
    let no = within(frame, s, 2.0 * pad + bw, h - pad - 28.0, bw, 28.0);
    VisitLayout { frame, yes, no }
}

/// Someone's /visit or /summon (`VisitRequest`): who wants to join us (or us to join them), where,
/// a bar running down to the time out, and Yes and No. Only the mouse answers it, so play goes on
/// around it.
pub fn draw_visit(ui: &mut Ui, lay: &Layout, v: &crate::game::VisitAsk, now: i32, mouse: (f64, f64)) {
    let s = lay.s;
    let vl = visit_layout(lay);
    let f = vl.frame;
    hud_box(ui, f, s);
    let x0 = f[0] + 10.0 * s;
    let size = lay.font(13.0);
    // the name stands out wherever the language puts it in the line
    let line = if v.summon { tr("{name} wants to summon you") } else { tr("{name} wants to visit you") };
    let (before, after) = line.split_once("{name}").unwrap_or(("", line));
    let bw = ui.measure(before, size, false);
    let name_w = ui.measure(&v.name, size, true);
    ui.label(before, x0, f[1] + 8.0 * s, size, false, color::TEXT);
    ui.label(&v.name, x0 + bw, f[1] + 8.0 * s, size, true, color::ACCENT_HI);
    ui.label(after, x0 + bw + name_w, f[1] + 8.0 * s, size, false, color::TEXT);
    let left_ms = (v.until - now).max(0);
    let small = lay.font(11.0);
    let secs = (left_ms + 999) / 1000;
    let detail = match (v.world.is_empty(), v.summon) {
        (true, _) => tf!("{secs} s to answer", secs),
        (false, true) => tf!("to their {world}  ·  {secs} s", world = v.world, secs),
        (false, false) => tf!("in your {world}  ·  {secs} s", world = v.world, secs),
    };
    ui.label(&detail, x0, f[1] + 27.0 * s, small, false, color::TEXT_DIM);
    // the time left, as a thin bar over the buttons
    let full = f[2] - 20.0 * s;
    let share = (left_ms as f32 / v.total.max(1) as f32).min(1.0);
    theme::fill(ui.renderer, [x0, f[1] + 43.0 * s, full, 3.0 * s], 1.5 * s, 0xFFFFFF, 0.10);
    theme::fill(ui.renderer, [x0, f[1] + 43.0 * s, (full * share).max(0.0), 3.0 * s], 1.5 * s, color::ACCENT, 0.9);
    ui.button(vl.yes, tr("Yes"), Kind::Primary, inside(vl.yes, mouse), s);
    ui.button(vl.no, tr("No"), Kind::Secondary, inside(vl.no, mouse), s);
}

/// Break coloured pieces into rows no wider than `max_w`, at spaces where possible; the first
/// row starts `indent` in.
pub(crate) fn wrap(
    ui: &mut Ui,
    pieces: &[(String, u32, bool)],
    size: f32,
    max_w: f32,
    indent: f32,
) -> Vec<Vec<(String, u32, bool)>> {
    let mut rows = vec![Vec::new()];
    let mut x = indent;
    for (piece, color, clickable) in pieces {
        for word in piece.split_inclusive(' ') {
            let w = ui.measure_rich(word, size);
            if x + w > max_w && x > 0.0 {
                rows.push(Vec::new());
                x = 0.0;
            }
            // A word longer than a row is cut wherever it runs out.
            let mut rest = word;
            while ui.measure_rich(rest, size) > max_w {
                let mut cut = 0;
                for (i, c) in rest.char_indices() {
                    if ui.measure_rich(&rest[..i + c.len_utf8()], size) > max_w {
                        break;
                    }
                    cut = i + c.len_utf8();
                }
                let cut = cut.max(rest.chars().next().map_or(1, |c| c.len_utf8()));
                rows.last_mut().unwrap().push((rest[..cut].to_owned(), *color, *clickable));
                rows.push(Vec::new());
                rest = &rest[cut..];
                x = 0.0;
            }
            if !rest.is_empty() {
                rows.last_mut().unwrap().push((rest.to_owned(), *color, *clickable));
                x += ui.measure_rich(rest, size);
            }
        }
    }
    rows
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn ignore_asks_for_a_second_click() {
        let lay = Layout::new(1920, 1080);
        let menu = |opt: MenuOpt| Panel {
            slots: Vec::new(),
            buttons: vec![(Button::Menu(opt, 7), [100.0, 100.0, 140.0, 26.0])],
            interact: None,
            has_backpack: false,
            shop_icon: None,
            trade_rect: None,
            menu_rect: Some([94.0, 70.0, 160.0, 64.0]),
            pinned: None,
            members: Vec::new(),
            minimap_players: Vec::new(),
            minimap: None,
            history: Vec::new(),
        };
        let mut state = HudState { menu: Some((7, (94.0, 70.0))), ..Default::default() };
        let mut actions = Vec::new();
        // The first click only asks: the menu stays open and nothing is sent.
        assert!(menu(MenuOpt::Ignore).press(&mut state, &lay, (110.0, 110.0), false, 0, &mut actions));
        assert!(actions.is_empty());
        assert_eq!(state.ignore_asked, Some(7));
        assert!(state.menu.is_some());
        // The second, on the option now asking to confirm, ignores them and closes the menu.
        menu(MenuOpt::ConfirmIgnore).press(&mut state, &lay, (110.0, 110.0), false, 0, &mut actions);
        assert!(matches!(actions.as_slice(), [Action::Button(Button::Menu(MenuOpt::Ignore, 7))]));
        assert_eq!((state.menu, state.ignore_asked), (None, None));
        // A click elsewhere after asking forgets the question.
        let mut state = HudState { menu: Some((7, (94.0, 70.0))), ignore_asked: Some(7), ..Default::default() };
        let mut actions = Vec::new();
        menu(MenuOpt::ConfirmIgnore).press(&mut state, &lay, (600.0, 600.0), false, 0, &mut actions);
        assert!(actions.is_empty());
        assert_eq!((state.menu, state.ignore_asked), (None, None));
    }

    #[test]
    fn glass_lines_are_marked_and_local() {
        let line = |recipient: &str| ChatLine { name: "Seer".into(), recipient: recipient.into(), text: "nice dodge".into(), name_color: 0, text_color: 0, stars: 3, title: 0, at: 0, reply: false };
        let pieces = line("*Glass*").pieces("Me");
        assert_eq!(pieces[0].0, "[Scrying Glass] ");
        assert_eq!(pieces[1].0, "<Seer> ");
        assert_eq!(pieces[2], ("nice dodge".to_owned(), GLASS_COLOUR, false));
        assert_eq!(channel_of(&line("*Glass*")), ChatChannel::Local);
        assert_eq!(channel_of(&line("*All*")), ChatChannel::All);
        assert_eq!(channel_of(&line("*Guild*")), ChatChannel::Guild);
        assert_eq!(channel_of(&line("*Party*")), ChatChannel::Party);
        assert_eq!(channel_of(&line("")), ChatChannel::Local);
    }

    #[test]
    fn chat_kinds_and_what_shows() {
        let line = |name: &str, recipient: &str| ChatLine { name: name.into(), recipient: recipient.into(), text: "hi".into(), name_color: 0, text_color: 0, stars: -1, title: 0, at: 0, reply: false };
        // the game's own: the server's notices, help, errors, NPCs and bosses, the Support Bot
        for name in ["", "&", "*Client*", "*Help*", "*Error*", "#The Warden of the Seal", "#Support Bot", "@Event"] {
            assert_eq!(kind_of(&line(name, "")), ChatKind::System, "{name}");
        }
        // players and the Scrying Glass are Local, whispers (either way) their own, the channels
        // theirs
        assert_eq!(kind_of(&line("Bob", "")), ChatKind::Local);
        assert_eq!(kind_of(&line("Bob", "Me")), ChatKind::Whispers);
        assert_eq!(kind_of(&line("Me", "Bob")), ChatKind::Whispers);
        assert_eq!(kind_of(&line("Bob", "*Glass*")), ChatKind::Local);
        assert_eq!(kind_of(&line("Bob", "*All*")), ChatKind::All);
        assert_eq!(kind_of(&line("Bob", "*Guild*")), ChatKind::Guild);
        assert_eq!(kind_of(&line("", "*Party*")), ChatKind::Party);
        // the bits are apart and make up EVERY
        assert_eq!(ChatKind::ALL.iter().fold(0, |m, k| m | k.bit()), ChatKind::EVERY);
        let no_system = ChatKind::System.bit();
        assert!(chat_shows(&line("#Oryx", ""), 0));
        assert!(!chat_shows(&line("#Oryx", ""), no_system));
        assert!(chat_shows(&line("Bob", ""), no_system));
        assert!(!chat_shows(&line("Bob", "*Guild*"), ChatKind::Guild.bit()));
        assert!(!chat_shows(&line("Bob", "Me"), ChatKind::Whispers.bit()));
        assert!(chat_shows(&line("Bob", "Me"), ChatKind::Local.bit()));
        // an answer to our own command shows whatever is hidden
        assert!(chat_shows(&ChatLine { reply: true, ..line("", "") }, no_system));
    }

    #[test]
    fn tooltip_credits_a_players_sprite() {
        let mut data = GameData::default();
        data.add_objects(
            r#"<Objects>
                <Object type="0x7001" id="Drawn Potion"><Class>Equipment</Class><Item/><SlotType>10</SlotType>
                    <Texture><File>communitySprites8x8</File><Index>0x0</Index></Texture><SpriteBy>Painter</SpriteBy>
                    <Description>Tasty.</Description><Consumable/></Object>
                <Object type="0x7002" id="Plain Potion"><Class>Equipment</Class><Item/><SlotType>10</SlotType><Consumable/></Object>
            </Objects>"#,
        )
        .unwrap();
        let text = |item: i32| -> Vec<String> {
            item_tooltip(&data, item, None, SlotKind::Shop).iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect()
        };
        assert_eq!(text(0x7001).last().map(String::as_str), Some("Sprite by Painter"));
        assert!(!text(0x7002).iter().any(|l| l.starts_with("Sprite by")));
    }

    #[test]
    fn apotheosis_of_balance_shows_what_it_changes() {
        use bsk_data::imprint::{with_choice, APOTHEOSIS_OF_BALANCE};
        let mut data = GameData::default();
        data.add_objects(
            r#"<Objects>
                <Object type="0x20" id="Hero"><Class>Player</Class><Player/></Object>
                <Object type="0x7101" id="Worn Ring"><Class>Equipment</Class><Item/><SlotType>9</SlotType><Ascended/>
                    <ActivateOnEquip stat="0" amount="200">IncrementStat</ActivateOnEquip>
                    <ActivateOnEquip stat="26" amount="10">IncrementStat</ActivateOnEquip>
                    <ActivateOnEquip stat="27" amount="10">IncrementStat</ActivateOnEquip></Object>
                <Object type="0x7102" id="Other Ring"><Class>Equipment</Class><Item/><SlotType>9</SlotType><Ascended/>
                    <ActivateOnEquip stat="0" amount="100">IncrementStat</ActivateOnEquip></Object>
            </Objects>"#,
        )
        .unwrap();
        // HP raised, Vitality and Wisdom lowered, on the worn ring: the server's boosts are then
        // HP 200 + 20, Vitality (40 + 10) less 10, Wisdom (50 + 10) less 12
        let balance = with_choice(APOTHEOSIS_OF_BALANCE, 0, [6, 7]);
        let int = |id: u8, v: i32| bsk_proto::StatData { id, value: bsk_proto::StatValue::Int(v) };
        let stats = vec![
            int(stat::MAX_HP, 920),
            int(stat::MAX_HP_BOOST, 220),
            int(stat::VITALITY, 40),
            int(stat::VITALITY_BOOST, 0),
            int(stat::WISDOM, 48),
            int(stat::WISDOM_BOOST, -2),
            int(slot_stat(3), 0x7101),
            bsk_proto::StatData { id: slot_data_stat(3), value: bsk_proto::StatValue::Str(format!(r#"{{"Imprints":[0,0,0,{balance}]}}"#)) },
        ];
        let hero = bsk_proto::ObjectData {
            object_type: 0x20,
            status: bsk_proto::ObjectStatus { object_id: 1, pos: bsk_proto::WorldPos { x: 1.5, y: 1.5 }, stats: stats.into() },
        };
        let mut world = World::new(4, 4, "test", 1);
        world.apply_update(&bsk_proto::Update { new_objs: vec![hero].into(), ..Default::default() }, &data, 0);
        world.me = Some(1);
        let me = world.player().unwrap();
        assert_eq!(slot_imprints(me, 3)[3], balance);
        assert_eq!(apotheosis_change(&data, me, 0x7101, balance), Some([20, 0, 0, 0, 0, 0, -10, -12]));
        // another ring in its place: what it adds counts instead of the worn one's
        assert_eq!(apotheosis_change(&data, me, 0x7102, balance), Some([10, 0, 0, 0, 0, 0, -8, -10]));
        // and in the tooltip
        let text: Vec<String> = imprint_lines(&data, 0x7101, [0, 0, 0, balance], Some(me)).iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect();
        for want in ["+20 Maximum HP", "-10 Vitality", "-12 Wisdom"] {
            assert!(text.iter().any(|l| l == want), "{want} in {text:?}");
        }
    }

    #[test]
    fn layout_fits_any_window() {
        for (w, h) in [(800, 600), (1920, 1080), (3840, 2160), (640, 1200), (1200, 400), (320, 240)] {
            let l = Layout::new(w, h);
            let small = l.s == 0.45;
            assert!(HUD_H * l.s <= h as f32 + 0.5 || small, "{w}×{h}: HUD too tall");
            // The card fills the space down to the Nexus button, and has room for its page.
            let card = l.card_box();
            assert!(card[1] + card[3] <= l.nexus_button()[1] + 0.5 || small, "{w}×{h}: the card runs into the Nexus button");
            assert!(l.card_body()[3] >= 60.0 * l.s - 0.5, "{w}×{h}: the card's page is too short");
            assert!(l.column()[0] >= 0.0, "{w}×{h}: the bar is off the window");
            assert!(l.credits_right() > 0.0);
            assert_eq!(l.view_w(), w as f32);
        }
    }

    #[test]
    fn grids_line_up() {
        let l = Layout::new(1920, 1080);
        // The equipment and the inventory line up slot for slot, inside the bar.
        for i in 0..4 {
            let (e, v) = (grid_slot(l.equip_box(), l.s, 4, i), grid_slot(l.inventory_box(), l.s, 4, i));
            assert_eq!(e[0], v[0]);
            assert!(v[1] > e[1]);
        }
        // The last inventory slot sits inside its box, and the box inside the bar.
        let (inv, last) = (l.inventory_box(), grid_slot(l.inventory_box(), l.s, 4, 7));
        assert!(last[0] + last[2] <= inv[0] + inv[2] + 0.5 && last[1] + last[3] <= inv[1] + inv[3] + 0.5);
        assert!(inv[0] + inv[2] <= l.w + 0.5);
        assert!(l.on_panel(inv[0] as f64 + 1.0, inv[1] as f64 + 1.0));
        assert!(!l.on_panel(l.w as f64 / 2.0, l.h as f64 / 2.0));
    }

    #[test]
    fn chat_colours() {
        let line = |name: &str, recipient: &str| ChatLine {
            name: name.into(),
            recipient: recipient.into(),
            text: "hi".into(),
            name_color: 0,
            text_color: 0,
            stars: -1,
            title: 0,
            at: 0,
            reply: false,
        };
        assert_eq!(line("Bob", "").pieces("Me"), vec![("<Bob> ".into(), 0x00FF00, false), ("hi".into(), 0xFFFFFF, false)]);
        assert_eq!(line("", "").pieces("Me"), vec![("hi".into(), 0xFFFF00, false)]);
        assert_eq!(line("#Oryx", "").pieces("Me")[0], ("<Oryx> ".into(), 0xFFA800, false));
        // A tell we sent shows who it went to.
        assert_eq!(line("Me", "Bob").pieces("Me")[0], ("To: ".into(), 0x00F0FF, false));
        // a Gilded speaker's tag comes before the name; the server's own lines never have one
        let gilded = ChatLine { title: TITLE_GILDED, ..line("Bob", "") };
        assert_eq!(gilded.pieces("Me")[0], ("[Gilded] ".into(), GILDED_TAG, false));
        assert_eq!(gilded.pieces("Me")[1].0, "<Bob> ");
        assert_eq!(ChatLine { title: TITLE_GILDED, ..line("", "") }.pieces("Me")[0].1, 0xFFFF00);
    }

    #[test]
    fn help_call_link_is_clickable_but_ordinary_chat_is_not() {
        let mut line = ChatLine {
            name: "Bob".into(),
            recipient: "".into(),
            text: "is requesting help in Snake Pit. Accept the call or /visit them, or click here to join and help.".into(),
            name_color: 0,
            text_color: 0,
            stars: -1,
            title: 0,
            at: 0,
            reply: false,
        };
        assert!(line
            .pieces("Me")
            .iter()
            .any(|(piece, _, clickable)| piece == HELP_CALL_LINK && *clickable));
        assert!(line.pieces("Me").iter().any(|(piece, _, _)| piece == "Snake Pit. Accept the call or /visit them, or "));
        line.text = "click here to join and help".into();
        assert!(line.pieces("Me").iter().all(|(_, _, clickable)| !clickable));
    }

    #[test]
    fn portal_button_waits_for_its_panel() {
        let (locked, fame) = (Default::default(), HashMap::new());
        let social = Social { trade: None, invite: None, locked: &locked, ignored: &locked, now: 0, history: &[], fame: &fame, pet: None, arena_votes: None, arena_next: None, visit: None, crucible_ask: None , death_fame: None};
        let (lay, data, world) = (Layout::new(1920, 1080), GameData::default(), World::new(10, 10, "test", 1));
        let mut state = HudState::default();
        let mut panel = Panel::new(&lay, &world, &data, &state, &social);
        // The portal under an emptied bag shows in its place, its button where the bag's slots were.
        panel.interact = Some(Interact { id: 7, name: "Portal".into(), kind: InteractKind::Portal });
        let r = [10.0, 10.0, 50.0, 20.0];
        panel.buttons.push((Button::Enter(7), r));
        let at = (20.0, 20.0);
        let press = |state: &mut HudState, now: i32| {
            let mut actions = Vec::new();
            assert!(panel.press(state, &lay, at, false, now, &mut actions));
            actions.iter().any(|a| matches!(a, Action::Button(Button::Enter(7))))
        };
        state.see_interact(Some(3), 0); // the bag
        state.see_interact(Some(7), 1000);
        assert!(!press(&mut state, 1000), "a click on the bag pressed the portal's button");
        assert!(!press(&mut state, 1200));
        state.see_interact(Some(7), 1600);
        assert!(press(&mut state, 1600), "the portal's button doesn't work");
        // The bag shown again, and then the portal: it waits again.
        state.see_interact(Some(3), 1700);
        state.see_interact(Some(7), 1800);
        assert!(!press(&mut state, 1900));
    }

    #[test]
    fn slot_stats() {
        assert_eq!(slot_stat(0), 8);
        assert_eq!(slot_stat(11), 19);
        assert_eq!(slot_stat(12), 67);
        assert_eq!(slot_stat(19), 74);
        assert_eq!(slot_stat(20), 144);
        assert_eq!(slot_stat(23), 147);
    }

    #[test]
    fn cooldown_labels_count_down_cleanly() {
        assert_eq!(cooldown_label(5_001), "6");
        assert_eq!(cooldown_label(999), "0.9");
        assert_eq!(cooldown_label(850), "0.9");
    }

    #[test]
    fn tome_buffs_show_their_reach() {
        use bsk_data::xml::Element;
        let el = |name: &str, text: &str, attrs: &[(&str, &str)], children: Vec<Element>| Element {
            name: name.into(),
            attrs: attrs.iter().map(|(k, v)| (k.to_string(), v.to_string())).collect(),
            text: text.into(),
            children,
        };
        let act = |text: &str, attrs: &[(&str, &str)]| el("Activate", text, attrs, vec![]);
        let tome = |slot: &str| {
            el(
                "Object",
                "",
                &[],
                vec![
                    el("SlotType", slot, &[], vec![]),
                    act("HealNova", &[("amount", "200"), ("range", "5")]),
                    act("ConditionEffectAura", &[("effect", "Healing"), ("range", "6"), ("duration", "6")]),
                ],
            )
        };
        assert_eq!(tome_share_range(&tome("4")), 6.0);
        assert_eq!(tome_share_range(&tome("11")), 0.0);
        let has_range = |a: &Element, share: f64| activate_rows(a, share).1.iter().any(|(l, _)| l == tr("Range"));
        assert!(has_range(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), 6.0));
        assert!(has_range(&act("StatBoostSelf", &[("stat", "20"), ("amount", "2"), ("duration", "4")]), 6.0));
        assert!(!has_range(&act("ConditionEffectSelf", &[("effect", "Curse"), ("duration", "4")]), 6.0));
        assert!(!has_range(&act("StatBoostSelf", &[("stat", "21"), ("amount", "-5"), ("duration", "3")]), 6.0));
        assert!(!has_range(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), 0.0));
        // A tome's Speedy is Swift; anything else's stays Speedy.
        let gives = |share: f64| activate_rows(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), share).1[0].1.clone();
        assert_eq!(gives(6.0), "Swift");
        assert_eq!(gives(0.0), "Speedy");
    }
}
