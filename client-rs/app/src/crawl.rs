//! The Duat's opening crawl (the Black Between: Part II): as we arrive the story scrolls up the
//! screen and away into the distance over a field of stars, the way films open. The server starts
//! it (`ShowEffect` `EFFECT` on us) and holds us safe meanwhile, out of the fight (behaviors/
//! Duat.cs, DuatConductor). The first time we see it in a Duat it plays out; when the server
//! says it may be skipped (`pos2.x` 1: we've been in this Duat before, or the fight has begun) a
//! click or a key skips it. Either way, as it ends, we tell the server (`/skipcrawl`) and it sends
//! us on to the others.

use crate::hud::Ui;
use crate::i18n::tr;
use bsk_render::Renderer;

/// `ShowEffect` type that starts it.
pub const EFFECT: u8 = 42;
/// How long it lasts, ms (the server lets us go a little after, in case we never say): it ends
/// with its last lines still on their way up, the screen fading out over them, rather than
/// holding everyone until every line has gone.
pub const CRAWL_MS: i32 = 19_000;
/// How long the screen takes to fade out at the end, ms.
const FADE_OUT_MS: f32 = 900.0;
/// How long the whole crawl would take to scroll right past the top, ms: its pace.
const SCROLL_MS: i32 = 32_500;
/// What we send when it's over.
pub const DONE: &str = "/skipcrawl";

/// After this long, it can be skipped (a stray click as we arrive shouldn't).
const SKIP_AFTER_MS: i32 = 1_200;

/// Whether a click or a key skips it now: only when the server said it may be skipped.
pub fn can_skip(t: i32, skippable: bool) -> bool {
    skippable && t >= SKIP_AFTER_MS
}

enum Line {
    Small(String),
    Title(String),
    Sub(String),
    Body(String),
    Gap,
}

struct Lcg(u32);

impl Lcg {
    fn next(&mut self) -> f32 {
        self.0 = self.0.wrapping_mul(1664525).wrapping_add(1013904223);
        self.0 as f32 / 4294967296.0
    }
}

/// The story's lines, wrapped to `width` at `size` (bold, as it's drawn).
fn lines(ui: &mut Ui, size: f32, width: f32) -> Vec<Line> {
    let mut out = vec![
        Line::Small(tr("The Black Between").to_uppercase()),
        Line::Title(tr("Part II").to_uppercase()),
        Line::Sub(tr("The Duat").to_uppercase()),
        Line::Gap,
    ];
    let paragraphs = [
        tr("Before the realm had a name, before the Mad God, there was the Between: the dark that holds the stars apart. In it dwelt one older than any god the realm remembers."),
        tr("Oryx was a knight once, of a kingdom now fallen to shards. He spoke the incantation that made him a god, and with his godhood he raised a wall: a realm to stand between the world and the dark. For an age he held it shut. It cost him his mind."),
        tr("You broke his castle, his cellar, his sanctuary, his inferno and his heaven. When the last Oryx fell, the wall fell with him."),
        tr("You met the shadow he cast, and his children. Now his Rift stands open, and you have followed it home, into the Duat, to the feet of Kheperu, the Many-Formed."),
    ];
    for p in paragraphs {
        let mut line = String::new();
        for (gap, word) in crate::text::words(p) {
            let candidate = if line.is_empty() { word.to_owned() } else { format!("{line}{gap}{word}") };
            if !line.is_empty() && ui.measure(&candidate, size, true) > width {
                out.push(Line::Body(std::mem::take(&mut line)));
                line = word.to_owned();
            } else {
                line = candidate;
            }
        }
        out.push(Line::Body(line));
        out.push(Line::Gap);
    }
    out
}

/// Draw it, `t` ms in, over the whole window.
pub fn draw(ui: &mut Ui, t: i32, (w, h): (f32, f32), now: i32, skippable: bool) {
    let s = crate::screens::scale(w, h);
    // at the end the whole of it fades out, text and all, over the world
    let out = ((CRAWL_MS - t) as f32 / FADE_OUT_MS).clamp(0.0, 1.0);
    // the dark, and its stars (still, twinkling)
    ui.rect(0.0, 0.0, w, h, 0x02040A, out);
    stars(ui.renderer, w, h, s, now, out);

    let base = (25.0 * s).round().max(12.0);
    let width = (640.0 * s).min(w - 48.0 * s);
    let lines = lines(ui, base, width);
    // each line's height in the crawl's own space (at its full size, at the screen's foot)
    let height = |l: &Line| match l {
        Line::Small(_) => base * 1.2,
        Line::Title(_) => base * 2.4,
        Line::Sub(_) => base * 1.4,
        Line::Body(_) => base * 1.45,
        Line::Gap => base * 0.9,
    };
    let total: f32 = lines.iter().map(height).sum();
    // It lies on a plane tilted away from us: a line `u` above the screen's foot (in the crawl's
    // own space) is drawn `k = depth / (depth + u)` of its size, and sits `depth * ln(1 + u /
    // depth)` up the screen, so each line's spacing shrinks just as its text does and nothing
    // overlaps as it recedes. It starts below the foot and has gone past the top by the end.
    let depth = h * 0.55;
    let rise = |u: f32| depth * (1.0 + u.max(0.0) / depth).ln();
    let mut travel = total;
    while rise(travel - total) < h * 1.05 {
        travel += h * 0.25;
    }
    let scroll = travel * (t as f32 / SCROLL_MS as f32).min(1.0);
    let fade = (t as f32 / 600.0).min(1.0) * out;

    let mut y = 0.0;
    for l in &lines {
        let lh = height(l);
        // how far this line's top has risen above the screen's foot, in the crawl's space
        let u = scroll - y;
        y += lh;
        if u <= 0.0 {
            continue;
        }
        let k = depth / (depth + u);
        let sy = h - rise(u);
        if sy < -lh || k < 0.1 {
            continue;
        }
        // fading as it nears the top, into the distance
        let alpha = ((sy - h * 0.06) / (h * 0.22)).clamp(0.0, 1.0) * fade;
        let (text, size, color) = match l {
            Line::Small(t) => (t, base * 0.62, 0x8FA6B0),
            Line::Title(t) => (t, base * 2.0, 0xFFFFFF),
            Line::Sub(t) => (t, base * 0.8, 0xA6E43A),
            Line::Body(t) => (t, base, 0xD8F4FF),
            Line::Gap => continue,
        };
        // drawn smoothly at its own size, between pixels, so it glides and shrinks without
        // jumping a pixel or a size at a time
        let px = (size * k).max(6.0);
        let tw = ui.measure_smooth(text, px, true);
        ui.label_smooth(text, w / 2.0 - tw / 2.0, sy, px, true, color, alpha);
    }

    // that it can be skipped
    if can_skip(t, skippable) {
        let line = tr("Click or press Escape to skip");
        let size = (13.0 * s).round();
        let lw = ui.measure(line, size, true);
        let a = ((t - SKIP_AFTER_MS) as f32 / 500.0).clamp(0.0, 1.0) * (0.75 + 0.25 * (now as f32 / 420.0).sin());
        ui.label_alpha(line, w / 2.0 - lw / 2.0, h - 34.0 * s, size, true, 0x8FA6B0, a * fade.max(0.3));
    }
}

/// The field of stars behind it: fixed points, each twinkling at its own pace.
fn stars(renderer: &mut Renderer, w: f32, h: f32, s: f32, now: i32, out: f32) {
    let mut r = Lcg(0x5EED_D0A7);
    let px = (2.0 * s).round().max(1.0);
    let count = ((w * h) / 5200.0).clamp(80.0, 600.0) as usize;
    let secs = now as f32 / 1000.0;
    for _ in 0..count {
        let (x, y, b, ph) = (r.next() * w, r.next() * h, r.next(), r.next() * std::f32::consts::TAU);
        let colour = if b > 0.85 { 0xFFFFFF } else if b > 0.55 { 0xC8F6FF } else if b > 0.3 { 0xE4FF9C } else { 0x6F8F9A };
        let a = (0.35 + 0.65 * b) * (0.6 + 0.4 * (secs * (0.6 + b * 2.0) + ph).sin()) * out;
        renderer.fill((x / px).floor() * px, (y / px).floor() * px, px, px, colour, a);
    }
}
