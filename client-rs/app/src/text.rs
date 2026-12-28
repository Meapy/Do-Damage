//! Text in the AIR client's fonts (Myriad Pro), rasterised glyph by glyph into the atlas. Each
//! glyph has a white fill and a black glow, drawn in two passes so one glyph's glow never covers
//! its neighbour; the fill takes the text colour as a tint.
//!
//! Letters Myriad Pro lacks come from the manifest's other fonts (`fonts.others`: Noto Sans for
//! Korean, Japanese, Chinese, Vietnamese and Thai; tools/build_fonts.py). The language's own is loaded
//! at the start; another when a letter needs it (a chat line in Korean): `Fonts::wanted`, which
//! the app loads and hands to `Fonts::add`, the letters left blank meanwhile. The big ones have no
//! bold file: their bold is the regular one's letters thickened (`thickened`).

use ab_glyph::{Font, FontArc, GlyphId, PxScale, ScaleFont};
use bsk_render::{AtlasRect, Filter, Quad, Renderer, Tint};
use rustc_hash::FxHashMap;
use std::borrow::Cow;
use std::cell::RefCell;
use std::collections::HashMap;

/// Room around each glyph for its glow.
const PAD: i32 = 3;

/// How much a letter grows on each side for bold where its font has no bold file, in ems: what
/// Noto Sans' own Korean, Japanese and Chinese bold adds to the regular (which is as wide).
const THICKEN: f32 = 0.0175;

/// The sizes glyphs are made at for smooth text (`draw_smooth`): each at most a quarter bigger
/// than the one before, so text drawn at any size between is only ever shrunk a little.
const SMOOTH_SIZES: [u32; 15] = [6, 8, 10, 12, 14, 16, 20, 24, 28, 32, 40, 48, 56, 64, 80];

/// The glyphs' size for smooth text at `size`: the first at least as big.
fn smooth_size(size: f32) -> u32 {
    SMOOTH_SIZES.iter().copied().find(|&s| s as f32 >= size).unwrap_or_else(|| size.ceil().max(1.0) as u32)
}

/// The letters another font is for, by the name the manifest gives it.
fn covers(font: &str, ch: char) -> bool {
    let c = ch as u32;
    match font {
        "kr" => is_hangul(c),
        "jp" => matches!(c, 0x3040..=0x30FF | 0xFF66..=0xFF9F) || is_han(c) || is_cjk_mark(c),
        "sc" | "tc" => is_han(c) || is_cjk_mark(c),
        "thai" => is_thai(c) || matches!(c, 0xF700..=0xF73F),
        "latin" => matches!(c, 0x100..=0x24F | 0x300..=0x36F | 0x1E00..=0x1EFF | 0x20AB),
        _ => false,
    }
}

fn is_hangul(c: u32) -> bool {
    matches!(c, 0x1100..=0x11FF | 0x3130..=0x318F | 0xAC00..=0xD7A3)
}

fn is_thai(c: u32) -> bool {
    matches!(c, 0x0E01..=0x0E5B)
}

/// Bytes in a run of Thai without marked breaks before it may break at a syllable: 12 letters.
const LONG_THAI: usize = 36;

/// Where a line may break inside a Thai phrase, which has no spaces between words: put into the
/// translations by tools/thai_breaks.py, never drawn.
const BREAK: char = '\u{200B}';

/// `text` as its letters are drawn. Thai stacks marks over and under a letter: a tone mark over a
/// vowel sign is raised, those over a letter with a tall stem move left of it, and some letters
/// lose their tail to a vowel sign below. tools/build_fonts.py gives those shapes characters of
/// their own (from U+F700, the same numbers there).
pub fn shaped(text: &str) -> Cow<'_, str> {
    if text.is_ascii() || !text.chars().any(|c| c == BREAK || is_thai(c as u32)) {
        return Cow::Borrowed(text);
    }
    const LEFT: &str = "\u{E31}\u{E34}\u{E35}\u{E36}\u{E37}\u{E47}\u{E4D}\u{E48}\u{E49}\u{E4A}\u{E4B}\u{E4C}";
    let at = |base: u32, i: usize| char::from_u32(base + i as u32).unwrap_or(' ');
    let left = |c: char| LEFT.chars().position(|l| l == c).map_or(c, |i| at(0xF710, i));
    let mut out = String::with_capacity(text.len());
    // whether the letter the marks go on has a tall stem, and the vowel sign over it
    let (mut tall, mut over) = (false, None);
    let mut rest = text.chars().filter(|&c| c != BREAK).peekable();
    while let Some(c) = rest.next() {
        match c {
            '\u{E31}' | '\u{E34}'..='\u{E37}' | '\u{E47}' | '\u{E4D}' => {
                over = Some(c);
                out.push(if tall { left(c) } else { c });
            }
            '\u{E48}'..='\u{E4C}' => {
                let i = (c as u32 - 0xE48) as usize;
                let under = over.or((rest.peek() == Some(&'\u{E33}')).then_some('\u{E4D}'));
                out.push(match under {
                    Some('\u{E34}'..='\u{E37}') if tall => at(0xF720, i),
                    Some(_) if tall => at(0xF728, i),
                    Some(_) => at(0xF700, i),
                    None if tall => left(c),
                    None => c,
                });
            }
            // am: its ring moves from the stem, its other half stays
            '\u{E33}' if tall => out.extend([left('\u{E4D}'), '\u{E32}']),
            '\u{E38}'..='\u{E3A}' => out.push(c),
            _ => {
                (tall, over) = (matches!(c, 'ป' | 'ฝ' | 'ฟ'), None);
                let below = matches!(rest.peek(), Some('\u{E38}'..='\u{E3A}'));
                let cut = "ญฐฎฏ".chars().position(|l| l == c).filter(|_| below);
                out.push(cut.map_or(c, |i| at(0xF730, i)));
            }
        }
    }
    Cow::Owned(out)
}

fn is_han(c: u32) -> bool {
    matches!(c, 0x3400..=0x4DBF | 0x4E00..=0x9FFF | 0xF900..=0xFAFF | 0x20000..=0x3FFFF)
}

/// Chinese and Japanese punctuation and the full-width letters.
fn is_cjk_mark(c: u32) -> bool {
    matches!(c, 0x3000..=0x303F | 0x3100..=0x312F | 0xFF00..=0xFF65 | 0xFFE0..=0xFFEE)
}

/// Myriad Pro, and the fonts beside it for what it lacks.
pub struct Fonts {
    regular: FontArc,
    bold: FontArc,
    others: Vec<Other>,
    /// Which font each letter comes from, as looked up so far (cleared when a font is added or
    /// the language changes).
    picked: RefCell<Picked>,
}

struct Other {
    name: String,
    state: std::cell::Cell<State>,
    /// (regular, bold if it has one), once loaded.
    fonts: Option<(FontArc, Option<FontArc>)>,
}

#[derive(Clone, Copy, PartialEq, Debug)]
enum State {
    Unasked,
    Wanted,
    Loading,
    Ready,
    Failed,
}

#[derive(Default)]
struct Picked {
    language: &'static str,
    of: FxHashMap<(char, bool), u8>,
}

/// Myriad Pro among `Picked::of`; the others are from 1 on.
const MYRIAD: u8 = 0;

impl Fonts {
    /// Myriad Pro, and the names of the other fonts there are.
    pub fn new(regular: Vec<u8>, bold: Vec<u8>, others: impl IntoIterator<Item = String>) -> Result<Self, String> {
        let load = |b: Vec<u8>| FontArc::try_from_vec(b).map_err(|e| e.to_string());
        let others = others.into_iter().map(|name| Other { name, state: State::Unasked.into(), fonts: None }).collect();
        Ok(Self { regular: load(regular)?, bold: load(bold)?, others, picked: Default::default() })
    }

    /// Another font's files, or why they didn't load (its letters then show as empty boxes).
    pub fn add(&mut self, name: &str, files: Result<(Vec<u8>, Option<Vec<u8>>), String>) {
        let Some(o) = self.others.iter_mut().find(|o| o.name == name) else { return };
        let load = |b: Vec<u8>| FontArc::try_from_vec(b).map_err(|e| e.to_string());
        match files.and_then(|(r, b)| Ok((load(r)?, b.map(load).transpose()?))) {
            Ok(fonts) => {
                o.fonts = Some(fonts);
                o.state.set(State::Ready);
            }
            Err(e) => {
                log::warn!("font {name}: {e}");
                o.state.set(State::Failed);
            }
        }
        self.picked.borrow_mut().of.clear();
    }

    /// The fonts letters have needed since last asked, for the caller to load.
    pub fn wanted(&self) -> Vec<String> {
        let wanted = self.others.iter().filter(|o| o.state.get() == State::Wanted);
        wanted.map(|o| {
            o.state.set(State::Loading);
            o.name.clone()
        }).collect()
    }

    fn font(&self, bold: bool) -> &FontArc {
        if bold { &self.bold } else { &self.regular }
    }

    fn font_at(&self, at: u8, bold: bool) -> &FontArc {
        match at.checked_sub(1).and_then(|i| self.others[i as usize].fonts.as_ref()) {
            Some((regular, b)) => b.as_ref().filter(|_| bold).unwrap_or(regular),
            None => self.font(bold),
        }
    }

    /// Whether the font at `at` has no bold of its own, so its letters are thickened for it.
    fn lacks_bold(&self, at: u8) -> bool {
        at.checked_sub(1).and_then(|i| self.others[i as usize].fonts.as_ref()).is_some_and(|(_, b)| b.is_none())
    }

    /// The font `ch` is drawn in, or `None` while the one it needs loads.
    fn pick(&self, ch: char, bold: bool) -> Option<u8> {
        let language = crate::i18n::current();
        if ch.is_ascii() && !language.whole_font {
            return Some(MYRIAD);
        }
        let mut picked = self.picked.borrow_mut();
        if picked.language != language.code {
            picked.language = language.code;
            picked.of.clear();
        }
        if let Some(&at) = picked.of.get(&(ch, bold)) {
            return Some(at);
        }
        let at = self.look_up(ch, bold, language)?;
        picked.of.insert((ch, bold), at);
        Some(at)
    }

    fn look_up(&self, ch: char, bold: bool, language: &crate::i18n::Language) -> Option<u8> {
        let has = |f: &FontArc| f.glyph_id(ch).0 != 0;
        let has_other = |o: &Other| o.fonts.as_ref().is_some_and(|(r, b)| has(b.as_ref().filter(|_| bold).unwrap_or(r)));
        let own = self.others.iter().position(|o| Some(o.name.as_str()) == language.font);
        // The language's own font: for all of its text, or for the quotes and dots Chinese and
        // Japanese draw a letter wide.
        let wide_mark = language.wide_marks && matches!(ch, '\u{2018}'..='\u{201D}' | '\u{2026}' | '\u{2014}');
        if let Some(i) = own.filter(|_| language.whole_font || wide_mark) {
            match self.others[i].state.get() {
                State::Ready if has_other(&self.others[i]) => return Some(i as u8 + 1),
                State::Unasked | State::Wanted | State::Loading => {
                    self.ask(i);
                    return None;
                }
                _ => {}
            }
        }
        if has(self.font(bold)) {
            return Some(MYRIAD);
        }
        // One that's here already, the language's own first; else the one for the letter's script.
        let order = || own.into_iter().chain((0..self.others.len()).filter(|i| Some(*i) != own));
        if let Some(i) = order().find(|&i| has_other(&self.others[i])) {
            return Some(i as u8 + 1);
        }
        for i in order().filter(|&i| covers(&self.others[i].name, ch)) {
            if matches!(self.others[i].state.get(), State::Unasked | State::Wanted | State::Loading) {
                self.ask(i);
                return None;
            }
        }
        // Nobody has it: Myriad Pro's empty box.
        Some(MYRIAD)
    }

    fn ask(&self, i: usize) {
        if self.others[i].state.get() == State::Unasked {
            self.others[i].state.set(State::Wanted);
        }
    }

    /// `scale` for a letter from the font at `at`: Noto Sans' Latin letters are drawn a little
    /// larger than Myriad Pro's at the same size.
    fn scale_at(&self, at: u8, font: &FontArc, size: f32) -> PxScale {
        let latin = at > MYRIAD && matches!(self.others[at as usize - 1].name.as_str(), "latin" | "names");
        scale(font, if latin { size * 0.93 } else { size })
    }
}

/// Whether a line may break beside this character without a space: Chinese and Japanese.
/// (Korean breaks between words, as its readers prefer.)
fn breaks_beside(c: char) -> bool {
    let u = c as u32;
    is_han(u) || is_cjk_mark(u) || matches!(u, 0x3040..=0x30FF | 0xFF66..=0xFF9F)
}

/// What no line starts with: closing marks, small kana, the long vowel mark.
fn never_starts(c: char) -> bool {
    "、。，．・：；？！」』】〕〉》）］｝〗〙…‥—～ーゝゞ々ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ％,.:;?!)]}%\u{2019}\u{201D}".contains(c)
}

/// What no line ends with: opening marks.
fn never_ends(c: char) -> bool {
    "「『【〔〈《（［｛〖〘([{\u{2018}\u{201C}".contains(c)
}

/// `text` cut wherever a line may break: after each space (kept, at the piece's end), between
/// Chinese and Japanese characters, and at Thai's marked breaks (`BREAK`). Thai without them (a
/// player's chat) breaks before a vowel that starts a syllable, once a piece is long.
pub fn pieces(text: &str) -> Vec<&str> {
    let mut out = Vec::new();
    let mut from = 0;
    let mut before: Option<char> = None;
    for (at, c) in text.char_indices() {
        let cut = before.is_some_and(|b| {
            b == ' '
                || b == BREAK
                || matches!(c, 'เ'..='ไ') && is_thai(b as u32) && at - from > LONG_THAI
                || (breaks_beside(b) || breaks_beside(c)) && c != ' ' && !never_starts(c) && !never_ends(b)
                    // a number stays with its counter
                    && !b.is_ascii_digit()
        });
        if cut {
            out.push(&text[from..at]);
            from = at;
        }
        before = Some(c);
    }
    if from < text.len() {
        out.push(&text[from..]);
    }
    out
}

/// `pieces` for putting a line together: each with what goes before it when it isn't the line's
/// first (a space, or nothing between Chinese and Japanese characters).
pub fn words(text: &str) -> impl Iterator<Item = (&'static str, &str)> {
    let mut gap = "";
    pieces(text).into_iter().map(move |p| {
        let p = p.strip_suffix(BREAK).unwrap_or(p);
        let word = p.strip_suffix(' ');
        let out = (gap, word.unwrap_or(p));
        gap = if word.is_some() { " " } else { "" };
        out
    })
}

/// `SimpleText` sizes are em sizes in pixels; ab_glyph scales by ascent-to-descent height.
fn scale(font: &FontArc, size: f32) -> PxScale {
    let em = font.units_per_em().unwrap_or(1000.0);
    PxScale::from(size * font.height_unscaled() / em)
}

#[derive(Clone, Copy)]
struct Glyph {
    /// (fill, glow) in the atlas, with the offset of their top-left from the pen position on
    /// the baseline. `None` for blank glyphs (spaces).
    images: Option<(AtlasRect, AtlasRect, [f32; 2])>,
    advance: f32,
}

#[derive(Clone, Copy, PartialEq, Eq, Hash)]
struct Key {
    bold: bool,
    size: u32,
    ch: char,
}

/// A letter's pixels, how much of each it covers, with `PAD` around it; `left` and `top` from the
/// pen position on the baseline.
struct Shape {
    left: i32,
    top: i32,
    w: i32,
    h: i32,
    coverage: Vec<f32>,
}

fn plain(font: &FontArc, id: GlyphId, scale: PxScale) -> Option<Shape> {
    let outlined = font.outline_glyph(id.with_scale(scale))?;
    let bounds = outlined.px_bounds();
    let (w, h) = (bounds.width() as i32 + 2 * PAD, bounds.height() as i32 + 2 * PAD);
    let mut coverage = vec![0f32; (w * h) as usize];
    outlined.draw(|x, y, c| {
        let i = ((y as i32 + PAD) * w + x as i32 + PAD) as usize;
        if let Some(v) = coverage.get_mut(i) {
            *v = c.min(1.0);
        }
    });
    Some(Shape { left: bounds.min.x as i32 - PAD, top: bounds.min.y as i32 - PAD, w, h, coverage })
}

/// The letter grown by `by` pixels on every side: made a few times bigger, each point spread over
/// a disc, then shrunk.
fn thickened(font: &FontArc, id: GlyphId, scale: PxScale, by: f32) -> Option<Shape> {
    let k = if scale.y <= 48.0 { 4 } else { 2 };
    let big = plain(font, id, PxScale { x: scale.x * k as f32, y: scale.y * k as f32 })?;
    let r = by * k as f32;
    let reach = r.ceil() as i32;
    // where each point goes, and how much of that place it covers
    let disc: Vec<(i32, i32, f32)> = (-reach..=reach)
        .flat_map(|dy| (-reach..=reach).map(move |dx| (dx, dy)))
        .map(|(dx, dy)| (dx, dy, (r + 1.0 - ((dx * dx + dy * dy) as f32).sqrt()).clamp(0.0, 1.0)))
        .filter(|d| d.2 > 0.0)
        .collect();
    let (left, top) = ((big.left - reach).div_euclid(k) - PAD, (big.top - reach).div_euclid(k) - PAD);
    let w = (big.left + big.w + reach).div_euclid(k) + 1 + PAD - left;
    let h = (big.top + big.h + reach).div_euclid(k) + 1 + PAD - top;
    let (wide, tall) = (w * k, h * k);
    let mut spread = vec![0f32; (wide * tall) as usize];
    for (i, &c) in big.coverage.iter().enumerate().filter(|(_, c)| **c > 0.0) {
        let (x, y) = (i as i32 % big.w + big.left - left * k, i as i32 / big.w + big.top - top * k);
        for &(dx, dy, part) in &disc {
            let v = &mut spread[((y + dy) * wide + x + dx) as usize];
            *v = v.max(c * part);
        }
    }
    let mut coverage = vec![0f32; (w * h) as usize];
    for (i, c) in spread.iter().enumerate() {
        let (x, y) = (i as i32 % wide / k, i as i32 / wide / k);
        coverage[(y * w + x) as usize] += c / (k * k) as f32;
    }
    Some(Shape { left, top, w, h, coverage })
}

/// A letter as kept: the same one may come from another font after the language changes.
type Kept = (Key, u8);

/// The glow: `GlowFilter(black, alpha 1, blur 3, strength 2)` as a 3×3 box blur doubled.
#[derive(Clone, Copy)]
pub struct Style {
    pub size: f32,
    pub bold: bool,
    pub color: u32,
}

#[derive(Default)]
pub struct Text {
    glyphs: HashMap<Kept, Glyph>,
}

impl Text {
    fn glyph(&mut self, fonts: &Fonts, renderer: &mut Renderer, key: Key) -> Glyph {
        let Some(at) = fonts.pick(key.ch, key.bold) else {
            // its font is on the way: a gap of about its width
            return Glyph { images: None, advance: key.size as f32 };
        };
        if let Some(g) = self.glyphs.get(&(key, at)) {
            return *g;
        }
        let font = fonts.font_at(at, key.bold);
        let scaled = font.as_scaled(fonts.scale_at(at, font, key.size as f32));
        let id = font.glyph_id(key.ch);
        let advance = scaled.h_advance(id);
        let shape = if key.bold && fonts.lacks_bold(at) {
            thickened(font, id, scaled.scale(), key.size as f32 * THICKEN)
        } else {
            plain(font, id, scaled.scale())
        };
        let images = shape.and_then(|Shape { left, top, w, h, coverage }| {
            let fill = image::RgbaImage::from_fn(w as u32, h as u32, |x, y| {
                image::Rgba([255, 255, 255, (coverage[(y as i32 * w + x as i32) as usize] * 255.0).round() as u8])
            });
            let glow = image::RgbaImage::from_fn(w as u32, h as u32, |x, y| {
                let mut sum = 0.0;
                for dy in -1..=1 {
                    for dx in -1..=1 {
                        let (sx, sy) = (x as i32 + dx, y as i32 + dy);
                        if sx >= 0 && sy >= 0 && sx < w && sy < h {
                            sum += coverage[(sy * w + sx) as usize];
                        }
                    }
                }
                let a = (sum / 9.0 * 2.0).min(1.0);
                image::Rgba([0, 0, 0, (a * 255.0).round() as u8])
            });
            let fill_rect = renderer.add_image(&fill)?;
            let glow_rect = renderer.add_image(&glow)?;
            Some((fill_rect, glow_rect, [left as f32, top as f32]))
        });
        let g = Glyph { images, advance };
        self.glyphs.insert((key, at), g);
        g
    }

    /// How far below a line's top (the `y` given to `draw`) the middle of its digits sits, to
    /// line a number up with an icon beside it.
    pub fn digit_middle(&self, fonts: &Fonts, size: f32, bold: bool) -> f32 {
        let size = size.round();
        let font = fonts.font(bold);
        let scaled = font.as_scaled(scale(font, size));
        let glyph = scaled.scaled_glyph('0');
        let mid = font.outline_glyph(glyph).map_or(-scaled.ascent() * 0.35, |o| {
            let b = o.px_bounds();
            (b.min.y + b.max.y) / 2.0
        });
        scaled.ascent() + mid
    }

    /// Width of a line in pixels.
    pub fn measure(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, style: Style) -> f32 {
        let size = style.size.round() as u32;
        shaped(text).chars().map(|ch| self.glyph(fonts, renderer, Key { bold: style.bold, size, ch }).advance).sum()
    }

    /// Draw a line with its top-left at (x, y).
    pub fn draw(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, x: f32, y: f32, style: Style) {
        let size = style.size.round() as u32;
        let font = fonts.font(style.bold);
        let ascent = font.as_scaled(scale(font, size as f32)).ascent();
        let baseline = (y + ascent).round();
        let placed = self.place(fonts, renderer, text, x, baseline, size, style.bold);
        for &(_, glow, gx, gy) in &placed {
            renderer.sprite(glow, Quad::rect(gx, gy, glow.w as f32, glow.h as f32), Tint::NONE);
        }
        let [r, gc, b] = bsk_render::rgb_f32(style.color);
        let tint = Tint { mul: [r, gc, b, 1.0], add: [0.0; 3] };
        for &(fill, _, gx, gy) in &placed {
            renderer.sprite(fill, Quad::rect(gx, gy, fill.w as f32, fill.h as f32), tint);
        }
    }

    /// Lay out a line: each glyph on a whole pixel, so none is blurred across two.
    #[allow(clippy::too_many_arguments)]
    fn place(
        &mut self,
        fonts: &Fonts,
        renderer: &mut Renderer,
        text: &str,
        x: f32,
        baseline: f32,
        size: u32,
        bold: bool,
    ) -> Vec<(AtlasRect, AtlasRect, f32, f32)> {
        let mut placed = Vec::with_capacity(text.len());
        let mut pen = x.round();
        for ch in shaped(text).chars() {
            let g = self.glyph(fonts, renderer, Key { bold, size, ch });
            if let Some((fill, glow, off)) = g.images {
                placed.push((fill, glow, (pen + off[0]).round(), baseline + off[1]));
            }
            pen += g.advance;
        }
        placed
    }

    /// Interface text: crisp glyphs with a soft one-pixel shadow (none under dark text, which
    /// sits on light buttons), instead of the glow that keeps world text readable.
    pub fn draw_ui(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, x: f32, y: f32, style: Style) {
        self.draw_ui_alpha(fonts, renderer, text, x, y, style, 1.0);
    }

    /// `draw_ui`, faded to `alpha` (a banner coming and going).
    #[allow(clippy::too_many_arguments)]
    pub fn draw_ui_alpha(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, x: f32, y: f32, style: Style, alpha: f32) {
        let alpha = alpha.clamp(0.0, 1.0);
        let size = style.size.round() as u32;
        let font = fonts.font(style.bold);
        let ascent = font.as_scaled(scale(font, size as f32)).ascent();
        let baseline = (y + ascent).round();
        let placed = self.place(fonts, renderer, text, x, baseline, size, style.bold);
        let [r, gc, b] = bsk_render::rgb_f32(style.color);
        let light = 0.299 * r + 0.587 * gc + 0.114 * b > 0.45;
        if light {
            let shadow = Tint { mul: [0.0, 0.0, 0.0, 0.55 * alpha], add: [0.0; 3] };
            let drop = (size as f32 / 14.0).round().max(1.0);
            for &(fill, _, gx, gy) in &placed {
                renderer.sprite(fill, Quad::rect(gx, gy + drop, fill.w as f32, fill.h as f32), shadow);
            }
        }
        let tint = Tint { mul: [r, gc, b, alpha], add: [0.0; 3] };
        for &(fill, _, gx, gy) in &placed {
            renderer.sprite(fill, Quad::rect(gx, gy, fill.w as f32, fill.h as f32), tint);
        }
    }

    /// Width of a line drawn with `draw_smooth` at `size` (any size, not only whole pixels).
    pub fn measure_smooth(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, size: f32, bold: bool) -> f32 {
        let gs = smooth_size(size);
        let k = size / gs as f32;
        shaped(text).chars().map(|ch| self.glyph(fonts, renderer, Key { bold, size: gs, ch }).advance).sum::<f32>() * k
    }

    /// A line at any size and anywhere, not held to whole pixels: its glyphs made a little bigger
    /// and drawn shrunk, smoothly (`Filter::Smooth`), so it can move and shrink a fraction of a
    /// pixel at a time without jumping (the Duat's crawl, receding). Softer than `draw_ui`: for
    /// text on the move. A soft shadow under light text, as `draw_ui`'s.
    #[allow(clippy::too_many_arguments)]
    pub fn draw_smooth(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, x: f32, y: f32, style: Style, alpha: f32) {
        let alpha = alpha.clamp(0.0, 1.0);
        let gs = smooth_size(style.size);
        let k = style.size / gs as f32;
        let font = fonts.font(style.bold);
        let baseline = y + font.as_scaled(scale(font, gs as f32)).ascent() * k;
        let mut placed = Vec::with_capacity(text.len());
        let mut pen = x;
        for ch in shaped(text).chars() {
            let g = self.glyph(fonts, renderer, Key { bold: style.bold, size: gs, ch });
            if let Some((fill, _, off)) = g.images {
                placed.push((fill, pen + off[0] * k, baseline + off[1] * k));
            }
            pen += g.advance * k;
        }
        let [r, gc, b] = bsk_render::rgb_f32(style.color);
        if 0.299 * r + 0.587 * gc + 0.114 * b > 0.45 {
            let shadow = Tint { mul: [0.0, 0.0, 0.0, 0.55 * alpha], add: [0.0; 3] };
            let drop = (style.size / 14.0).max(1.0);
            for &(fill, gx, gy) in &placed {
                renderer.sprite_filtered(fill, [0.0, 0.0, 1.0, 1.0], Quad::rect(gx, gy + drop, fill.w as f32 * k, fill.h as f32 * k), shadow, Filter::Smooth);
            }
        }
        let tint = Tint { mul: [r, gc, b, alpha], add: [0.0; 3] };
        for &(fill, gx, gy) in &placed {
            renderer.sprite_filtered(fill, [0.0, 0.0, 1.0, 1.0], Quad::rect(gx, gy, fill.w as f32 * k, fill.h as f32 * k), tint, Filter::Smooth);
        }
    }

    /// Draw a line centred on `cx`.
    pub fn draw_centered(&mut self, fonts: &Fonts, renderer: &mut Renderer, text: &str, cx: f32, y: f32, style: Style) {
        let w = self.measure(fonts, renderer, text, style);
        self.draw(fonts, renderer, text, cx - w / 2.0, y, style);
    }
}

#[cfg(test)]
mod glyph_tests {
    use super::*;

    #[test]
    fn lines_break_where_they_may() {
        assert_eq!(pieces("a bc  d"), ["a ", "bc ", " ", "d"]);
        // between Chinese and Japanese characters, but not before a mark or after an opening one
        assert_eq!(pieces("按「開始」。"), ["按", "「開", "始」。"]);
        assert_eq!(pieces("3日 前"), ["3日 ", "前"]);
        assert_eq!(pieces("レベル10に"), ["レ", "ベ", "ル", "10に"]);
        // Korean between words
        assert_eq!(pieces("친구 초대"), ["친구 ", "초대"]);
        let put = |t: &str| words(t).fold(String::new(), |l, (gap, w)| l + gap + w);
        for t in ["one  two three", "用 WASD 移動。", "친구 초대", "", "日本語の文、長い"] {
            assert_eq!(put(t), t);
        }
    }

    /// Thai's marks go to the shapes tools/build_fonts.py makes, and its lines break at the marked places.
    #[test]
    fn thai_marks_and_breaks() {
        assert_eq!(shaped("Sword ดาบ"), "Sword ดาบ");
        // a tone mark over the letter alone, over a vowel sign, and before am
        assert_eq!(shaped("ก่ กี่ น้ำ"), "ก่ ก\u{E35}\u{F700} น\u{F701}\u{E33}");
        // beside a tall stem: alone, over a vowel sign, over a vowel sign below
        assert_eq!(shaped("ป่า ปี่ ปั้น ปุ่ม"), "ป\u{F717}า ป\u{F712}\u{F720} ป\u{F710}\u{F729}น ปุ\u{F717}ม");
        assert_eq!(shaped("ญาติ ญู ฐู ฎุ"), "ญาติ \u{F730}ู \u{F731}ู \u{F732}ุ");
        assert_eq!(shaped("ได้\u{200B}รับ"), "ได้รับ");
        assert_eq!(pieces("ได้\u{200B}รับ ดาบ"), ["ได้\u{200B}", "รับ ", "ดาบ"]);
        assert_eq!(words("ได้\u{200B}รับ ดาบ").collect::<Vec<_>>(), [("", "ได้"), ("", "รับ"), (" ", "ดาบ")]);
        // a player's chat, unmarked: never inside a syllable
        assert_eq!(pieces("ผมกำลังจะไปที่ดันเจี้ยนเดี๋ยวนี้").concat(), "ผมกำลังจะไปที่ดันเจี้ยนเดี๋ยวนี้");
        assert_eq!(pieces("ผมกำลังจะไปที่ดันเจี้ยนเดี๋ยวนี้").len(), 2);
        let root = concat!(env!("CARGO_MANIFEST_DIR"), "/../../client/src/com/company/ui/fonts/noto/");
        for file in ["Regular", "Bold"] {
            let font = FontArc::try_from_vec(std::fs::read(format!("{root}NotoSansThai-{file}.ttf")).unwrap()).unwrap();
            let shapes = (0xF700..0xF705).chain(0xF710..0xF71C).chain(0xF720..0xF725).chain(0xF728..0xF72D).chain(0xF730..0xF734);
            for c in (0xE01..0xE3B).chain(0xE40..0xE4E).chain(shapes) {
                assert!(font.glyph_id(char::from_u32(c).unwrap()).0 != 0, "{file} lacks {c:x}");
            }
        }
    }

    /// Bold made from the regular font is about as heavy as Noto Sans' own bold (how much more ink
    /// that has for these letters, measured on its outlines), stays where the letter was and inside
    /// its picture.
    #[test]
    fn a_font_without_bold_is_thickened() {
        let root = concat!(env!("CARGO_MANIFEST_DIR"), "/../../client/src/com/company/ui/fonts/noto/");
        let ink = |s: &Shape| s.coverage.iter().sum::<f32>();
        for (file, letters, bold) in [("KR", "전설의검공격력", 1.54), ("JP", "伝説剣攻撃かな", 1.51), ("SC", "传说之剑攻击", 1.55), ("TC", "傳說之劍攻擊", 1.47)] {
            let font = FontArc::try_from_vec(std::fs::read(format!("{root}NotoSans{file}-Regular.otf")).unwrap()).unwrap();
            for size in [12.0, 14.0, 18.0, 24.0, 40.0, 80.0] {
                let (mut thin, mut thick) = (0.0, 0.0);
                for ch in letters.chars() {
                    let (id, scale) = (font.glyph_id(ch), scale(&font, size));
                    let (a, b) = (plain(&font, id, scale).unwrap(), thickened(&font, id, scale, size * THICKEN).unwrap());
                    thin += ink(&a);
                    thick += ink(&b);
                    let middle = |s: &Shape| {
                        let x = s.coverage.iter().enumerate().map(|(i, c)| (i as i32 % s.w + s.left) as f32 * c).sum::<f32>();
                        let y = s.coverage.iter().enumerate().map(|(i, c)| (i as i32 / s.w + s.top) as f32 * c).sum::<f32>();
                        (x / ink(s), y / ink(s))
                    };
                    let ((ax, ay), (bx, by)) = (middle(&a), middle(&b));
                    assert!((ax - bx).abs() < 0.04 * size && (ay - by).abs() < 0.04 * size, "{ch} at {size} moved: {ax},{ay} to {bx},{by}");
                    let edge = (0..b.w * b.h).filter(|i| i % b.w == 0 || i % b.w == b.w - 1 || i / b.w == 0 || i / b.w == b.h - 1);
                    assert!(edge.map(|i| b.coverage[i as usize]).all(|c| c == 0.0), "{ch} at {size} is cut off");
                    assert!(b.coverage.iter().all(|&c| c <= 1.001), "{ch} at {size}: more than full");
                }
                let more = thick / thin;
                println!("{file} at {size}: {more:.2} times the ink, {bold} in Noto Sans' bold");
                assert!((more - bold).abs() < 0.12, "{file} at {size}: {more} times the ink, not {bold}");
            }
        }
    }

    /// Every special character the interface draws as text is in Myriad Pro (a missing one
    /// shows as an empty box). It has no heavy X (U+2715) or star (U+2605): those are drawn as
    /// shapes (`theme::cross`, `theme::star`).
    #[test]
    fn interface_characters_exist() {
        let root = concat!(env!("CARGO_MANIFEST_DIR"), "/../../client/src/com/company/ui/fonts/");
        for file in ["MyriadPro.otf", "MyriadProBold.otf"] {
            let font = FontArc::try_from_vec(std::fs::read(format!("{root}{file}")).unwrap()).unwrap();
            let missing: Vec<char> = "\u{b7}\u{2026}\u{2014}\u{2013}\u{2019}\u{d7}".chars().filter(|&c| font.glyph_id(c).0 == 0).collect();
            assert!(missing.is_empty(), "{file} lacks {missing:?}");
        }
    }
}
