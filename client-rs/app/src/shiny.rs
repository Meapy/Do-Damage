//! How a Shiny UT looks (its rolls: `bsk_data::shiny`): a twinkling star on its slot in every
//! window, its section in the tooltip, sparkles rising from a bag that holds one and round a
//! player who wears one, and a glow under the shots of a Shiny weapon.

use crate::auras::Pen;
use crate::hud::{stat_name, Line, Ui};
use crate::i18n::{tf, tr};
use crate::itemtip::num;
use crate::theme::color;
use bsk_data::shiny::Shiny;
use bsk_data::GameData;
use bsk_render::Renderer;
use bsk_world::{GameObj, World};
use std::collections::HashMap;
use std::sync::atomic::{AtomicI32, Ordering};

/// A Shiny item's colour: its name, its tag, its marks.
pub const COLOR: u32 = 0x6FFFE9;
/// The other light in its sparkle.
const PINK: u32 = 0xFFB3F4;

/// The frame's time, for the marks in the windows (their drawing has no clock of its own).
static NOW: AtomicI32 = AtomicI32::new(0);

pub fn set_time(now: i32) {
    NOW.store(now, Ordering::Relaxed);
}

/// How far a sparkle is through its life, 0 to 1, `n` telling one from another; and which life.
fn life(now: i32, n: i32, ms: i32) -> (f32, i32) {
    let t = now.wrapping_add(n * ms * 37 / 100).rem_euclid(ms * 1000);
    ((t % ms) as f32 / ms as f32, t / ms)
}

/// 0 at both ends of a life, 1 in the middle.
fn swell(t: f32) -> f32 {
    (t * std::f32::consts::PI).sin()
}

/// A number from 0 to 1 that looks random, the same for the same `a` and `b`.
fn rand(a: i32, b: i32) -> f32 {
    let mut h = (a as u32).wrapping_mul(0x9E37_79B1) ^ (b as u32).wrapping_mul(0x85EB_CA77);
    h ^= h >> 15;
    h = h.wrapping_mul(0x2C1B_3C6D);
    h ^= h >> 12;
    (h & 0xFFFF) as f32 / 65535.0
}

/// The mark on a Shiny item's slot `r`: a star in its lower left corner, always there, and now and
/// then a glint somewhere on the item.
pub(crate) fn mark(ui: &mut Ui, r: [f32; 4], s: f32) {
    let now = NOW.load(Ordering::Relaxed);
    let k = s * (r[2] / (40.0 * s)).clamp(0.7, 1.4);
    let mut p = Pen { r: ui.renderer, alpha: 1.0 };
    let (t, _) = life(now, 0, 1600);
    p.twinkle(r[0] + 7.0 * k, r[1] + r[3] - 7.0 * k, (3.2 + 1.3 * swell(t)) * k, COLOR, 0.95);
    let (t, n) = life(now, 1, 2300);
    // (shown for the first part of its life, so the slot rests between two)
    if t < 0.35 {
        let (x, y) = (0.25 + 0.6 * rand(n, 1), 0.15 + 0.5 * rand(n, 2));
        p.twinkle(r[0] + r[2] * x, r[1] + r[3] * y, 4.0 * k * swell(t / 0.35), PINK, swell(t / 0.35));
    }
}

/// `mark` for an item with this data, if it's Shiny.
pub(crate) fn mark_data(ui: &mut Ui, data: &str, r: [f32; 4], s: f32) {
    if bsk_data::shiny::is(data) {
        mark(ui, r, s);
    }
}

/// An item's name as a Shiny's: "Shiny Doom Bow (87%)", its quality after it (the server's
/// `Marketplace.Named`); a plain one's own.
pub fn name(name: String, data: &str) -> String {
    match bsk_data::shiny::parse(data) {
        Some(s) => tf!("Shiny {item} ({quality}%)", item = name, quality = s.quality / 10),
        None => name,
    }
}

/// "+8.3%", from tenths.
fn percent(tenths: i32) -> String {
    format!("{}{}%", if tenths >= 0 { "+" } else { "−" }, num(tenths.abs() as f64 / 10.0))
}

/// The Shiny section of an item's tooltip: what its rolls add, in green, or take, in red (already
/// counted in the numbers above), how good they are, and which one it is.
pub fn lines(s: &Shiny) -> Vec<Line> {
    let mut lines = vec![Line::gap(), Line { band: Some(COLOR), ..Line::new(tr("Shiny"), 13.0, true, COLOR) }];
    let mut parts: Vec<(String, String, bool)> = Vec::new();
    for (label, tenths) in [(tr("Damage"), s.damage), (tr("Rate of Fire"), s.rate), (tr("Range"), s.range), (tr("Power"), s.power), (tr("MP Cost"), -s.mana)] {
        if tenths != 0 {
            // (less mana is better)
            let mana = label == tr("MP Cost");
            parts.push((label.to_owned(), percent(tenths), (tenths > 0) != mana));
        }
    }
    for &(stat, amount) in &s.stats {
        parts.push((stat_name(stat).to_owned(), format!("{amount:+}"), amount > 0));
    }
    let mut pieces = Vec::new();
    for (label, value, better) in parts {
        if !pieces.is_empty() {
            pieces.push(("   ".to_owned(), color::TEXT_DIM));
        }
        pieces.push((format!("{label} "), color::TEXT_DIM));
        pieces.push((value, if better { color::GOOD } else { color::DANGER }));
    }
    if !pieces.is_empty() {
        lines.push(Line::of(pieces, 12.0, false));
    }
    let quality = num(s.quality as f64 / 10.0);
    lines.push(Line::new(&tf!("Quality {quality}%", quality), 12.0, true, COLOR));
    if s.number > 0 {
        let found = if s.finder.is_empty() { tf!("No. {n} found", n = s.number) } else { tf!("No. {n} found, by {name}", n = s.number, name = s.finder) };
        lines.push(Line::new(&found, 12.0, false, color::TEXT_DIM));
    }
    lines
}

/// Whether an object holds a Shiny item in one of its first `slots` slots: a bag's eight, or what
/// a player wears.
pub fn holds(o: &GameObj, slots: u8) -> bool {
    (0..slots).any(|i| {
        o.stat_int(crate::hud::slot_stat(i)).is_some_and(|item| item > 0) && o.stat_str(crate::hud::slot_data_stat(i)).is_some_and(bsk_data::shiny::is)
    })
}

/// The players with a Shiny weapon in hand, each with the weapon: whose shots glow.
pub fn shooters(world: &World, data: &GameData) -> HashMap<i32, i32> {
    world
        .objects
        .values()
        .filter(|o| data.objects.get(&o.object_type).is_some_and(|d| d.player) && o.stat_str(crate::hud::slot_data_stat(0)).is_some_and(bsk_data::shiny::is))
        .filter_map(|o| Some((o.id, o.stat_int(crate::hud::slot_stat(0))?)))
        .collect()
}

/// The glow under a Shiny weapon's shot at (x, y), `tile` pixels to a tile.
pub fn shot(renderer: &mut Renderer, x: f32, y: f32, tile: f32, id: i32, now: i32, alpha: f32) {
    let (t, _) = life(now, id, 400);
    let colour = if id % 2 == 0 { COLOR } else { PINK };
    let r = tile * (0.42 + 0.08 * swell(t));
    Pen { r: renderer, alpha }.glow(x, y, r, r, colour, 0.34);
}

/// Sparkles rising from a bag with a Shiny in it, over a pool of light. (x, y): its foot.
pub fn bag(renderer: &mut Renderer, x: f32, y: f32, tile: f32, now: i32, alpha: f32) {
    let mut p = Pen { r: renderer, alpha };
    let (t, _) = life(now, 0, 2000);
    p.glow(x, y - 0.05 * tile, 0.75 * tile, 0.4 * tile, COLOR, 0.28 + 0.14 * swell(t));
    for i in 0..7 {
        let (t, n) = life(now, i, 1500);
        let dx = (rand(n, i) - 0.5) * 0.9;
        let up = 0.1 + t * (0.8 + 0.4 * rand(n, i + 20));
        p.twinkle(x + dx * tile, y - up * tile, 0.11 * tile * swell(t), if i % 3 == 0 { PINK } else { COLOR }, swell(t));
    }
}

/// A glint now and then on a player who wears a Shiny. (x, y): their feet; `size` as they're drawn.
pub fn wearer(renderer: &mut Renderer, x: f32, y: f32, tile: f32, id: i32, now: i32, alpha: f32) {
    let mut p = Pen { r: renderer, alpha };
    for i in 0..3 {
        let (t, n) = life(now.wrapping_add(id.wrapping_mul(131) % 5000), i, 1900);
        if t < 0.4 {
            let t = swell(t / 0.4);
            let (dx, up) = ((rand(n, i) - 0.5) * 0.8, 0.1 + 0.7 * rand(n, i + 20));
            p.twinkle(x + dx * tile, y - up * tile, 0.09 * tile * t, if i == 0 { PINK } else { COLOR }, 0.9 * t);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_shiny_names_its_quality() {
        assert_eq!(name("Doom Bow".into(), r#"{"Shiny":[1,40,0,0,0,0,874]}"#), "Shiny Doom Bow (87%)");
        assert_eq!(name("Doom Bow".into(), "{}"), "Doom Bow");
    }

    #[test]
    fn a_sparkles_life_runs_round() {
        for now in [i32::MIN, -1, 0, 799, i32::MAX] {
            for n in 0..8 {
                let (t, _) = life(now, n, 1600);
                assert!((0.0..1.0).contains(&t));
                assert!((0.0..=1.0).contains(&rand(now, n)));
            }
        }
    }

    #[test]
    fn its_section_lists_what_it_adds() {
        let s = Shiny { damage: 83, mana: 57, quality: 612, stats: vec![(28, 3)], number: 14, finder: "Finder".into(), ..Default::default() };
        let text: Vec<String> = lines(&s).iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect();
        assert!(text.iter().any(|l| l.contains("Damage +8.3%") && l.contains("MP Cost −5.7%") && l.contains("+3") && !l.contains("Range")), "{text:?}");
        // what's worse in red, and dearer mana is worse
        let s = Shiny { damage: 60, range: -57, mana: -40, stats: vec![(28, -2)], ..Default::default() };
        let lines = lines(&s);
        let colour = |value: &str| lines.iter().flat_map(|l| &l.pieces).find(|p| p.0 == value).map(|p| p.1);
        assert_eq!(colour("+6%"), Some(color::GOOD));
        assert_eq!([colour("−5.7%"), colour("+4%"), colour("-2")], [Some(color::DANGER); 3]);
        assert!(text.iter().any(|l| l.starts_with("Quality 61.2%")));
        assert!(text.iter().any(|l| l == "No. 14 found, by Finder"));
    }
}
