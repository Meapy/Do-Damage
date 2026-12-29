//! What the HUD and the windows draw with: `Ui`, its boxes, icons, ticks and text fields.

use super::*;

/// A glass box over the world, as the HUD's parts sit in.
pub fn hud_box(ui: &mut Ui, r: [f32; 4], s: f32) {
    styled_box(ui, r, s, (color::PANEL_TOP, color::PANEL_BOTTOM), 0.94);
}

/// The body of the HUD's groups.
pub(super) const GROUP_FILL: u32 = 0x1A132C;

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
pub(super) fn square_corner(ui: &mut Ui, rgb: u32, s: f32) {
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
        let size = crate::redraw::fit_item(size, scale, src);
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
    pub(super) fn silhouette(&mut self, set: &str, index: u32, x: f32, y: f32, side: f32, rgb: u32) {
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
    ui_icon_faded(ui, cell, cx, cy, px, 1.0);
}

/// `ui_icon`, see-through by `alpha`.
pub fn ui_icon_faded(ui: &mut Ui, cell: u32, cx: f32, cy: f32, px: f32, alpha: f32) {
    let Some(src) = ui.sprites.tile_src("uiIcons16x16", cell) else { return };
    let side = src.w.max(src.h).max(1) as f32;
    let size = ((px * 20.0 / side).floor() as i32).max(1);
    let Some(icon) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, None) else { return };
    let (w, h) = (icon.w as f32, icon.h as f32);
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), Tint { mul: [alpha; 4], add: [0.0; 3] });
}

pub fn object_icon(ui: &mut Ui, object_type: u16, cx: f32, cy: f32, px: f32) {
    alt_icon(ui, object_type, 0, cx, cy, px);
}

/// The same in one of its other looks (its `<AltTexture>`; 0, or one it hasn't, is its own).
pub fn alt_icon(ui: &mut Ui, object_type: u16, alt: i32, cx: f32, cy: f32, px: f32) {
    let Some(desc) = ui.data.objects.get(&object_type) else { return };
    let texture = desc.texture.alt.get(&alt).unwrap_or(&desc.texture);
    let src = match &texture.pick(0).main {
        TextureRef::Animated { set, index } => ui.sprites.char_src(set, *index, 0, 0),
        _ => ui.src(texture),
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
pub(super) fn tick_box(ui: &mut Ui, b: [f32; 4], on: bool, rgb: u32, hover: bool, s: f32) {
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
    let lines = pieces.iter().flat_map(|(piece, color, clickable)| piece.trim_end_matches('\n').split('\n').enumerate().map(move |(n, l)| (n, l, color, clickable)));
    for (n, piece, color, clickable) in lines {
        // (a line of its own in what a server sent: who's online)
        if n > 0 {
            rows.push(Vec::new());
            x = 0.0;
        }
        for word in crate::text::pieces(piece) {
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
