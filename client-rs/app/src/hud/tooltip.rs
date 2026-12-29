//! Tooltips: their lines, and drawing them.

use super::*;

/// How a tooltip line is laid out.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub enum LineKind {
    /// Its pieces one after another, wrapped to the box.
    #[default]
    Plain,
    /// The first piece a label in its column, the rest its value beside it, wrapped there.
    Column,
    /// Each piece a keyword in a little frame.
    Chips,
    /// Its pieces in four columns across the box (On Equip's stats).
    Cells,
    /// A thin line across the box, between the tooltip's parts.
    Rule,
}

/// One line of a tooltip: one or more pieces, each in its colour. A piece starting with
/// `itemtip::UP` or `DOWN` has a ▲ or ▼ drawn before its text.
pub struct Line {
    pub(crate) pieces: Vec<(String, u32)>,
    pub(crate) size: f32,
    pub(crate) bold: bool,
    /// Its first piece bold (an item's tag, a power's trigger).
    pub(crate) lead_bold: bool,
    /// Centred across the box rather than from its left.
    pub(crate) centred: bool,
    /// A bar of this colour across the box behind it (the Imprints section's title and sum).
    pub(crate) band: Option<u32>,
    pub(crate) kind: LineKind,
}

impl Line {
    pub(crate) fn new(text: &str, size: f32, bold: bool, color: u32) -> Self {
        Line::of(vec![(text.to_owned(), color)], size, bold)
    }

    pub(crate) fn of(pieces: Vec<(String, u32)>, size: f32, bold: bool) -> Self {
        Line { pieces, size, bold, lead_bold: false, centred: false, band: None, kind: LineKind::Plain }
    }

    /// A little space between the tooltip's parts.
    pub(crate) fn gap() -> Self {
        Line::new("", 5.0, false, ATTR)
    }

    /// A thin line between the tooltip's parts.
    pub(crate) fn rule() -> Self {
        Line { kind: LineKind::Rule, ..Line::gap() }
    }
}

const TOOLTIP_W: f32 = 270.0;
/// Where a row's value starts (`LineKind::Column`), from the box's left.
const TOOLTIP_COLUMN: f32 = 88.0;
/// A stat's name; its value; an item's flavour.
pub(super) const ATTR: u32 = 0xB3B3B3;
pub(super) const VALUE: u32 = 0xFFFF8F;
pub(super) const DESCRIPTION: u32 = 0xA9A3C2;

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

/// A button's hint by the mouse: its name and its key in a key cap, on one line, as the interact
/// button shows them ("Quest log [J]"); the key cap left out when nothing is bound.
pub(super) fn draw_key_hint(ui: &mut Ui, lay: &Layout, label: &str, key: &str, mouse: (f64, f64)) {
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

/// How many of a tooltip's first lines sit beside its icon: the title and the tag under it, or the
/// title alone when a rule comes straight after it (a pet's).
pub(super) fn lines_beside_icon(lines: &[Line]) -> usize {
    lines.iter().take(2).position(|l| l.kind == LineKind::Rule).unwrap_or(2)
}

/// A tooltip box beside the mouse, kept inside the window: the item's icon and title on top, then
/// the lines laid out by their kinds (`LineKind`) and wrapped to the box.
pub(crate) fn draw_tooltip(ui: &mut Ui, lay: &Layout, lines: &[Line], icon: Option<i32>, accent: Option<u32>, mouse: (f64, f64)) {
    let s = lay.s;
    let w = TOOLTIP_W * s;
    let pad = 10.0 * s;
    let inner = w - 2.0 * pad;
    let icon_w = if icon.is_some() { 44.0 * s } else { 0.0 };
    // What to draw, from the box's inner top left: text (x, y, size, bold), a keyword's frame, a
    // rule between parts, a band behind a line.
    enum Mark {
        Text(String, u32, f32, f32, f32, bool),
        Chip([f32; 4]),
        Rule(f32),
        Band([f32; 4], u32),
    }
    let mut marks: Vec<Mark> = Vec::new();
    let mut y: f32 = 0.0;
    let beside = if icon.is_some() { lines_beside_icon(lines) } else { 2 };
    for (i, line) in lines.iter().enumerate() {
        let size = lay.font(line.size);
        let lh = size * 1.25;
        let indent = if i < beside { icon_w } else { 0.0 };
        if i == beside {
            if beside == 1 {
                // a title alone is level with the icon's middle
                let down = ((icon_w - 4.0 * s - y) / 2.0).max(0.0).round();
                for m in &mut marks {
                    if let Mark::Text(_, _, _, ty, ..) = m {
                        *ty += down;
                    }
                }
                y += down;
            }
            y = y.max(icon_w) + 4.0 * s;
        }
        match line.kind {
            LineKind::Rule => {
                marks.push(Mark::Rule(y + 4.0 * s));
                y += 9.0 * s;
            }
            LineKind::Chips => {
                let (padx, gap, h) = (5.0 * s, 4.0 * s, lh + 3.0 * s);
                let mut x = 0.0;
                for (text, c) in &line.pieces {
                    let cw = piece_width(ui, text, size, true) + 2.0 * padx;
                    if x > 0.0 && x + cw > inner {
                        x = 0.0;
                        y += h + gap;
                    }
                    marks.push(Mark::Chip([x, y, cw, h]));
                    marks.push(Mark::Text(text.clone(), *c, x + padx, y + 1.5 * s, size, true));
                    x += cw + gap;
                }
                y += h + gap;
            }
            LineKind::Cells => {
                let cw = inner / 4.0;
                for (k, (text, c)) in line.pieces.iter().enumerate() {
                    marks.push(Mark::Text(text.clone(), *c, (k % 4) as f32 * cw, y, size, line.bold));
                }
                y += lh;
            }
            LineKind::Plain | LineKind::Column => {
                let column = line.kind == LineKind::Column && !line.pieces.is_empty();
                let start = if column {
                    let (label, c) = &line.pieces[0];
                    marks.push(Mark::Text(label.clone(), *c, 0.0, y, size, line.bold));
                    (TOOLTIP_COLUMN * s).max(ui.measure(label, size, line.bold) + 8.0 * s)
                } else {
                    indent
                };
                // its words, each with its width (a piece with an arrow kept whole)
                let mut words: Vec<(String, u32, bool, f32)> = Vec::new();
                for (k, (piece, c)) in line.pieces.iter().enumerate().skip(usize::from(column)) {
                    let bold = line.bold || line.lead_bold && k == 0;
                    let parts: Vec<&str> = if piece.trim_start().starts_with([UP, DOWN]) { vec![piece.as_str()] } else { crate::text::pieces(piece) };
                    for part in parts {
                        words.push((part.to_owned(), *c, bold, piece_width(ui, part, size, bold)));
                    }
                }
                let mut rows: Vec<Vec<(String, u32, bool, f32)>> = vec![Vec::new()];
                let mut x = start;
                for word in words {
                    if x + word.3 > inner && x > start {
                        rows.push(Vec::new());
                        x = start;
                    }
                    x += word.3;
                    rows.last_mut().unwrap().push(word);
                }
                for row in rows {
                    if let Some(c) = line.band {
                        marks.push(Mark::Band([3.0 * s - pad, y - 2.0 * s, w - 6.0 * s, lh + 2.0 * s], c));
                    }
                    let rw: f32 = row.iter().map(|w| w.3).sum();
                    let mut x = start + if line.centred { ((inner - start - rw) / 2.0).max(0.0) } else { 0.0 };
                    for (text, c, bold, ww) in row {
                        marks.push(Mark::Text(text, c, x, y, size, bold));
                        x += ww;
                    }
                    y += lh;
                }
            }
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
    let (ox, oy) = (x0 + pad, y0 + pad);
    for m in &marks {
        match *m {
            Mark::Band(b, c) => {
                let br = [ox + b[0], oy + b[1], b[2], b[3]];
                theme::fill(ui.renderer, br, 3.0 * s, c, 0.22);
                theme::fill(ui.renderer, [br[0], br[1], br[2], s.max(1.0)], 0.0, c, 0.7);
            }
            Mark::Chip(c) => {
                let cr = [ox + c[0], oy + c[1], c[2], c[3]];
                theme::frame(ui.renderer, cr, 3.0 * s, s.max(1.0), (color::CHIP_HI, 0.95), ((color::CHIP, 0.7), (color::CHIP, 0.7)));
            }
            Mark::Rule(ry) => theme::fill(ui.renderer, [ox, oy + ry, inner, s.max(1.0)], 0.0, color::BORDER_HI, 0.8),
            Mark::Text(..) => {}
        }
    }
    for m in marks {
        if let Mark::Text(text, c, x, y, size, bold) = m {
            draw_piece(ui, &text, ox + x, oy + y, size, bold, c);
        }
    }
}

/// How wide a ▲ or ▼ is drawn beside a number.
fn arrow_width(size: f32) -> f32 {
    size * 0.62
}

/// A tooltip piece's width, its arrow included.
fn piece_width(ui: &mut Ui, text: &str, size: f32, bold: bool) -> f32 {
    let rest = text.trim_start();
    match rest.chars().next() {
        Some(c @ (UP | DOWN)) => ui.measure(&text[..text.len() - rest.len()], size, bold) + arrow_width(size) + ui.measure(&rest[c.len_utf8()..], size, bold),
        _ => ui.measure(text, size, bold),
    }
}

/// A tooltip piece: its text, with the ▲ or ▼ it starts with drawn, as the font has neither.
fn draw_piece(ui: &mut Ui, text: &str, x: f32, y: f32, size: f32, bold: bool, color: u32) {
    let rest = text.trim_start();
    let Some(c @ (UP | DOWN)) = rest.chars().next() else {
        ui.label(text, x, y, size, bold, color);
        return;
    };
    let x = x + ui.measure(&text[..text.len() - rest.len()], size, bold);
    let (half, h, top) = (size * 0.25, size * 0.42, y + size * 0.36);
    let cx = x + arrow_width(size) / 2.0 - size * 0.04;
    let pts = if c == UP { [[cx, top], [cx + half, top + h], [cx - half, top + h]] } else { [[cx - half, top], [cx + half, top], [cx, top + h]] };
    let white = ui.renderer.white();
    ui.renderer.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(color, 1.0));
    ui.label(&rest[c.len_utf8()..], x + arrow_width(size), y, size, bold, color);
}
