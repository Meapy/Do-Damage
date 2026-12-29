//! `FameUtil`: the rank stars. Each class has five class quests, one for each fame in `STARS`
//! that its best character reached; an account's rank is all of them together, and the star's
//! colour moves up one of eight steps for each eighth of the most stars there are, and turns white
//! only at the most (every class quest of every class).

use bsk_render::{Renderer, Tint};

/// The fame a character of a class must reach for each of its class quests.
pub const STARS: [i32; 5] = [20, 150, 400, 800, 2000];

/// `FameUtil.numStars`: the class quests a best fame completes.
pub fn num_stars(fame: i32) -> i32 {
    STARS.iter().take_while(|&&f| fame >= f).count() as i32
}

/// `FameUtil.nextStarFame`: the fame of the next class quest, if one is left.
pub fn next_star_fame(best: i32, current: i32) -> Option<i32> {
    let reached = best.max(current);
    STARS.iter().copied().find(|&f| f > reached)
}

/// `SavedCharactersList.numStars_`: the account's rank, from each class's best fame.
pub fn account_stars(list: &bsk_net::account::CharList) -> i32 {
    list.class_stats.values().map(|&(_, fame)| num_stars(fame)).sum()
}

/// `FameUtil.maxStars`: every class quest of every class.
pub fn max_stars(classes: i32) -> i32 {
    classes * STARS.len() as i32
}

/// The number of classes (`ObjectLibrary.playerChars_`), which sets the colour steps.
pub fn class_count(data: &bsk_data::GameData) -> i32 {
    crate::screens::player_classes(data).len() as i32
}

/// The colour steps, lowest first: light blue, blue, violet, red, red-orange, orange, gold,
/// pale yellow and white (the AIR client had five, `FameUtil.COLORS`, up to yellow).
pub const COLORS: [u32; 9] = [0x8A98DE, 0x314DDB, 0x7B3FD6, 0xC1272D, 0xEE5A24, 0xF7931E, 0xFFD21F, 0xFFF68F, 0xFFFFFF];

/// The rank the server gives staff (`Player.STAFF_STARS`): their star is green.
pub const STAFF: i32 = 1000;

/// The grey of an uncoloured star (the tooltips' and the class quest line's).
pub const GREY: u32 = 0xB3B3B3;

/// The star's colour: the step for each eighth of `max_stars` reached, and white only at
/// `max_stars` itself; green for staff.
pub fn color(stars: i32, classes: i32) -> u32 {
    if stars >= STAFF {
        return 0x00FF50;
    }
    let steps = COLORS.len() as i32;
    let max = max_stars(classes).max(1);
    if stars >= max {
        return COLORS[steps as usize - 1];
    }
    let step = (stars * (steps - 1) / max).clamp(0, steps - 2);
    COLORS[step as usize]
}

/// The fewest stars that show colour step `i` (the first is 0), so step `i` covers
/// `step_start(i)` to `step_start(i + 1) - 1`; the last (white) is `max_stars` alone.
pub fn step_start(i: i32, classes: i32) -> i32 {
    let (steps, max) = (COLORS.len() as i32, max_stars(classes).max(1));
    if i >= steps {
        return max + 1;
    }
    // the smallest n with n * (steps - 1) / max >= i; white starts at the most
    let k = steps - 1;
    if i >= k { max } else { (i * max + k - 1) / k }
}

/// `FameUtil.numStarsToIcon`: a star on a faint dark disc, centred on (x, y); `k` is 1 for
/// the AIR client's size (16 px across).
pub fn icon(renderer: &mut Renderer, x: f32, y: f32, k: f32, rgb: u32) {
    let white = renderer.white();
    let disc = Tint::color(0x000000, 0.4);
    let r = 8.0 * k;
    for i in 0..16 {
        let (a0, a1) = (i as f32 / 16.0 * std::f32::consts::TAU, (i + 1) as f32 / 16.0 * std::f32::consts::TAU);
        renderer.triangle(white, [[x, y], [x + r * a0.cos(), y + r * a0.sin()], [x + r * a1.cos(), y + r * a1.sin()]], [[0.5, 0.5]; 3], disc);
    }
    crate::theme::star(renderer, x, y, 6.5 * k, rgb);
}

/// Hard Mode marks (the server's `Shared.resources.HardMode.Marks`): five a class, on the best base
/// fame a Hard Mode character of the class reached, ten times the class quests'.
pub const HARD_MARKS: [i32; 5] = [200, 1500, 4000, 8000, 20000];

/// The Hard Mode marks a class's best Hard Mode base fame gives.
pub fn hard_marks_for(best: i32) -> i32 {
    HARD_MARKS.iter().take_while(|&&f| best >= f).count() as i32
}

/// The base fame of a class's next Hard Mode mark, if one is left.
pub fn next_hard_mark(best: i32) -> Option<i32> {
    HARD_MARKS.iter().copied().find(|&f| f > best)
}

/// The star's Hard Mode stage, as the server works it out (`HardMode.Account`): 0 none; 1 a mark
/// anywhere (the iron rim); 2 a class with all five (the spikes); 3 every class at 8,000 (the
/// crown); 4 every class at 20,000 (the sheen). With the account's marks.
pub fn hard_stage(bests: impl IntoIterator<Item = i32>, classes: i32) -> (i32, u8) {
    let bests: Vec<i32> = bests.into_iter().collect();
    let marks = bests.iter().map(|&b| hard_marks_for(b)).sum();
    let at = |f: i32| bests.iter().filter(|&&b| b >= f).count() as i32;
    let mut stage = 0;
    if marks > 0 {
        stage = 1;
    }
    if at(HARD_MARKS[4]) > 0 {
        stage = 2;
    }
    if classes > 0 && at(HARD_MARKS[3]) >= classes {
        stage = 3;
    }
    if classes > 0 && at(HARD_MARKS[4]) >= classes {
        stage = 4;
    }
    (marks, stage)
}

/// The account's marks and stage, from its character list.
pub fn account_hard(list: &bsk_net::account::CharList, classes: i32) -> (i32, u8) {
    hard_stage(list.hard_best.values().copied(), classes)
}

/// A player's `HardMode` stat (the server's `HardMode.StatValue`): whether the character is Hard
/// Mode, the account's star stage and its marks.
pub fn hard_parts(stat: i32) -> (bool, u8, i32) {
    (stat & 1 != 0, ((stat >> 1) & 7) as u8, stat >> 4)
}

/// The metals of the Hard Mode outline, lowest first: the share of every mark there is
/// (`classes` times five) that each needs, in percent. Iron needs any mark at all; platinum every
/// mark of every class, so it moves up when a class is added (as the white star does).
pub const METALS: [(&str, i32); 5] = [("Iron", 0), ("Bronze", 10), ("Silver", 30), ("Gold", 60), ("Platinum", 100)];

/// The marks a metal (1 Iron .. 5 Platinum) needs, with `classes` classes.
pub fn metal_marks(metal: u8, classes: i32) -> i32 {
    let most = classes.max(1) * HARD_MARKS.len() as i32;
    let pct = METALS[(metal.clamp(1, 5) - 1) as usize].1;
    ((most * pct + 99) / 100).max(1)
}

/// The outline's metal for the account's marks: 0 none, 1 Iron, 2 Bronze, 3 Silver, 4 Gold,
/// 5 Platinum.
pub fn metal_for(marks: i32, classes: i32) -> u8 {
    if marks <= 0 {
        return 0;
    }
    (1..=METALS.len() as u8).filter(|&m| marks >= metal_marks(m, classes)).max().unwrap_or(1)
}

/// The metal's name, for the tooltips.
pub fn metal_name(metal: u8) -> &'static str {
    use crate::i18n::tr;
    match metal {
        1 => tr("Iron"),
        2 => tr("Bronze"),
        3 => tr("Silver"),
        4 => tr("metal::Gold"),
        5 => tr("Platinum"),
        _ => "",
    }
}

/// How a Hard Mode star looks: its shape (`hard_stage`) and the metal it's drawn in
/// (`metal_for`). The star's own colour is never part of it.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct HardLook {
    pub stage: u8,
    pub metal: u8,
}

impl HardLook {
    pub const NONE: HardLook = HardLook { stage: 0, metal: 0 };

    /// The look the account's marks and stage give.
    pub fn new(marks: i32, stage: u8, classes: i32) -> Self {
        if stage == 0 {
            return Self::NONE;
        }
        HardLook { stage, metal: metal_for(marks, classes).max(1) }
    }

    /// From a player's `HardMode` stat.
    pub fn from_stat(stat: i32, classes: i32) -> Self {
        let (_, stage, marks) = hard_parts(stat);
        Self::new(marks, stage, classes)
    }

    /// An iron star of a stage, for badges and buttons.
    pub const fn iron(stage: u8) -> Self {
        HardLook { stage, metal: 1 }
    }
}

/// The stage's name, for the star's tooltip.
pub fn hard_stage_name(stage: u8) -> Option<&'static str> {
    use crate::i18n::tr;
    match stage {
        1 => Some(tr("Rimmed")),
        2 => Some(tr("Spiked")),
        3 => Some(tr("Crowned")),
        4 => Some(tr("Unbroken")),
        _ => None,
    }
}

/// A metal's three tones: its shadow, its body and its light edge.
fn metal_tones(metal: u8) -> (u32, u32, u32) {
    match metal {
        2 => (0x3E2312, 0x9A5F2E, 0xF0B070),  // bronze
        3 => (0x4A5058, 0xA9B2BC, 0xF4F8FC),  // silver
        4 => (0x5A3C06, 0xD4A021, 0xFFEC8A),  // gold
        5 => (0x56646E, 0xD2DEE6, 0xFFFFFF),  // platinum
        _ => (0x24282E, 0x3B4048, 0xA7B0BC),  // iron
    }
}

// platinum's cold glow
const PLATINUM_GLOW: u32 = 0xBFE6FF;

fn seconds() -> f32 {
    thread_local!(static START: web_time::Instant = web_time::Instant::now());
    START.with(|s| s.elapsed().as_secs_f32())
}

/// A ring between radii r0 and r1 round (x, y), each of its pieces tinted by `tint(angle)`
/// (angle from the top, clockwise, 0..1 of a turn); None leaves a piece out.
fn ring_by(renderer: &mut Renderer, x: f32, y: f32, r0: f32, r1: f32, tint: impl Fn(f32) -> Option<Tint>) {
    let white = renderer.white();
    const N: i32 = 40;
    for i in 0..N {
        let Some(t) = tint((i as f32 + 0.5) / N as f32) else { continue };
        let (a0, a1) = (i as f32 / N as f32 * std::f32::consts::TAU, (i + 1) as f32 / N as f32 * std::f32::consts::TAU);
        let p = |r: f32, a: f32| [x + r * (a - std::f32::consts::FRAC_PI_2).cos(), y + r * (a - std::f32::consts::FRAC_PI_2).sin()];
        renderer.triangle(white, [p(r0, a0), p(r1, a0), p(r1, a1)], [[0.5, 0.5]; 3], t);
        renderer.triangle(white, [p(r0, a0), p(r1, a1), p(r0, a1)], [[0.5, 0.5]; 3], t);
    }
}

/// A ring between radii r0 and r1 round (x, y).
fn ring(renderer: &mut Renderer, x: f32, y: f32, r0: f32, r1: f32, tint: Tint) {
    ring_by(renderer, x, y, r0, r1, |_| Some(tint));
}

/// Five points between the star's, from radius `from` out to `to`, `half` wide at the base.
fn points(renderer: &mut Renderer, x: f32, y: f32, from: f32, to: f32, half: f32, offset: f32, tint: Tint) {
    let white = renderer.white();
    for i in 0..5 {
        let a = -std::f32::consts::FRAC_PI_2 + offset + i as f32 * std::f32::consts::TAU / 5.0;
        let (c, s) = (a.cos(), a.sin());
        let base = |side: f32| [x + from * c - side * half * s, y + from * s + side * half * c];
        renderer.triangle(white, [base(-1.0), base(1.0), [x + to * c, y + to * s]], [[0.5, 0.5]; 3], tint);
    }
}

/// A small four-pointed twinkle at (x, y), `r` long.
fn twinkle(renderer: &mut Renderer, x: f32, y: f32, r: f32, tint: Tint) {
    let white = renderer.white();
    let w = r * 0.22;
    for [dx, dy] in [[1.0, 0.0], [0.0, 1.0], [-1.0, 0.0], [0.0, -1.0]] {
        let tip = [x + dx * r, y + dy * r];
        renderer.triangle(white, [[x - dy * w, y + dx * w], [x + dy * w, y - dx * w], tip], [[0.5, 0.5]; 3], tint);
    }
}

/// A round dot of radius `r` at (x, y).
fn dot(renderer: &mut Renderer, x: f32, y: f32, r: f32, tint: Tint) {
    let white = renderer.white();
    for i in 0..10 {
        let (a0, a1) = (i as f32 / 10.0 * std::f32::consts::TAU, (i + 1) as f32 / 10.0 * std::f32::consts::TAU);
        renderer.triangle(white, [[x, y], [x + r * a0.cos(), y + r * a0.sin()], [x + r * a1.cos(), y + r * a1.sin()]], [[0.5, 0.5]; 3], tint);
    }
}

/// `icon` with a Hard Mode look: the star keeps its colour; round it, in the outline's metal, the
/// rim (any mark), the spikes (a class with all five), the crown (every class at 8,000) and at the
/// last stage light running round the star's edges. The metal climbs with the account's marks,
/// iron to platinum: bronze bevels the rim, silver adds a glint that sweeps round it, gold rivets
/// between the star's points, platinum a cold halo, a shimmer and twinkles on the spikes.
pub fn icon_hard(renderer: &mut Renderer, x: f32, y: f32, k: f32, rgb: u32, look: HardLook) {
    if look.stage == 0 {
        return icon(renderer, x, y, k, rgb);
    }
    let metal = look.metal.max(1);
    let (dark, body, light) = metal_tones(metal);
    let r = 8.0 * k;
    let half_turn = std::f32::consts::PI / 5.0;
    let t = if metal >= 3 || look.stage >= 4 { seconds() } else { 0.0 };
    // platinum: a soft cold halo behind everything, breathing
    if metal >= 5 {
        let breath = 0.5 + 0.5 * (t * 2.2).sin();
        ring(renderer, x, y, r + 0.4 * k, r + 3.6 * k, Tint::color(PLATINUM_GLOW, 0.10 + 0.10 * breath));
        ring(renderer, x, y, r + 0.4 * k, r + 2.0 * k, Tint::color(PLATINUM_GLOW, 0.12 + 0.12 * breath));
    }
    // the spikes first, behind the disc: between the star's points, out past the rim
    if look.stage >= 2 {
        points(renderer, x, y, r - 1.0 * k, r + 3.4 * k, 1.7 * k, half_turn, Tint::color(dark, 1.0));
        points(renderer, x, y, r - 1.0 * k, r + 3.0 * k, 1.2 * k, half_turn, Tint::color(body, 1.0));
        points(renderer, x, y, r - 1.0 * k, r + 2.6 * k, 0.5 * k, half_turn, Tint::color(light, 0.9));
    }
    // the crown: short teeth over each of the star's points
    if look.stage >= 3 {
        points(renderer, x, y, r - 1.0 * k, r + 2.1 * k, 1.4 * k, 0.0, Tint::color(dark, 1.0));
        points(renderer, x, y, r - 1.0 * k, r + 1.8 * k, 1.0 * k, 0.0, Tint::color(body, 1.0));
        points(renderer, x, y, r - 1.0 * k, r + 1.5 * k, 0.4 * k, 0.0, Tint::color(light, 0.85));
    }
    icon(renderer, x, y, k, rgb);
    // the rim: the metal round the disc, shadow outside, light on it; from bronze up it's
    // bevelled, lit from the top left and shaded at the bottom right
    ring(renderer, x, y, r - 1.2 * k, r + 0.8 * k, Tint::color(dark, 1.0));
    if metal >= 2 {
        ring_by(renderer, x, y, r - 0.9 * k, r + 0.5 * k, |a| {
            // 0 at the bottom right, 1 at the top left
            let lit = 0.5 + 0.5 * ((a - 0.875) * std::f32::consts::TAU).cos();
            Some(Tint::color(body, 0.55 + 0.45 * lit))
        });
        ring_by(renderer, x, y, r - 0.35 * k, r + 0.05 * k, |a| {
            let lit = 0.5 + 0.5 * ((a - 0.875) * std::f32::consts::TAU).cos();
            Some(Tint::color(light, 0.25 + 0.7 * lit))
        });
    } else {
        ring(renderer, x, y, r - 0.9 * k, r + 0.5 * k, Tint::color(body, 1.0));
        ring(renderer, x, y, r - 0.4 * k, r, Tint::color(light, if look.stage >= 3 { 0.9 } else { 0.55 }));
    }
    // gold and platinum: five rivets on the rim, between the star's points
    if metal >= 4 {
        for i in 0..5 {
            let a = -std::f32::consts::FRAC_PI_2 + half_turn + i as f32 * std::f32::consts::TAU / 5.0;
            let (rx, ry) = (x + (r - 0.2 * k) * a.cos(), y + (r - 0.2 * k) * a.sin());
            dot(renderer, rx, ry, 0.95 * k, Tint::color(dark, 1.0));
            dot(renderer, rx - 0.15 * k, ry - 0.15 * k, 0.6 * k, Tint::color(light, 1.0));
        }
    }
    // silver up: a glint sweeping round the rim, every few seconds (platinum: always, faster)
    if metal >= 3 {
        let (period, len) = if metal >= 5 { (2.4, 0.22) } else { (4.0, 0.12) };
        let head = (t / period).fract() * if metal >= 5 { 1.0 } else { 2.0 };
        if head <= 1.0 {
            ring_by(renderer, x, y, r - 0.8 * k, r + 0.6 * k, |a| {
                let d = (head - a).rem_euclid(1.0);
                (d < len).then(|| Tint::color(0xFFFFFF, (1.0 - d / len) * 0.85))
            });
        }
    }
    // platinum: twinkles coming and going on the spikes' tips (on the rim without spikes)
    if metal >= 5 {
        let reach = if look.stage >= 2 { r + 3.0 * k } else { r + 0.6 * k };
        for i in 0..5 {
            let phase = ((t * 0.7 + i as f32 * 0.37) % 1.0) * 2.0;
            if phase < 1.0 {
                let a = -std::f32::consts::FRAC_PI_2 + half_turn + i as f32 * std::f32::consts::TAU / 5.0;
                let grow = (phase * std::f32::consts::PI).sin();
                twinkle(renderer, x + reach * a.cos(), y + reach * a.sin(), 2.3 * k * grow, Tint::color(0xFFFFFF, 0.95 * grow));
            }
        }
    }
    // the sheen: a light running round the star's edges, in white over its own colour
    if look.stage >= 4 {
        let white = renderer.white();
        let outer = 6.5 * k;
        let inner = outer * 0.4;
        let point = |i: i32| {
            let a = -std::f32::consts::FRAC_PI_2 + i as f32 * std::f32::consts::PI / 5.0;
            let rr = if i % 2 == 0 { outer } else { inner };
            [x + rr * a.cos(), y + rr * a.sin()]
        };
        // one edge after another, two seconds round, each fading as the light moves on
        let pos = (t * 5.0) % 10.0;
        for i in 0..10 {
            let d = (pos - i as f32).rem_euclid(10.0);
            let a = (1.0 - d / 2.5).max(0.0) * 0.6;
            if a > 0.0 {
                renderer.triangle(white, [[x, y], point(i), point(i + 1)], [[0.5, 0.5]; 3], Tint::color(0xFFFFFF, a));
            }
        }
    }
}

/// `CharacterBox.getStars`: a class's five class quests in a row from (x, cy), the `done`
/// ones light and the rest dark.
pub fn row(renderer: &mut Renderer, x: f32, cy: f32, k: f32, done: i32) {
    for i in 0..STARS.len() as i32 {
        let c = if i < done { 0xCCCCCC } else { 0x333333 };
        crate::theme::star(renderer, x + (6.5 + 13.0 * i as f32) * k, cy, 6.5 * k, c);
    }
}

/// How wide `row` draws.
pub fn row_width(k: f32) -> f32 {
    13.0 * STARS.len() as f32 * k
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn quests() {
        assert_eq!(num_stars(0), 0);
        assert_eq!(num_stars(19), 0);
        assert_eq!(num_stars(20), 1);
        assert_eq!(num_stars(799), 3);
        assert_eq!(num_stars(5000), 5);
        assert_eq!(next_star_fame(0, 0), Some(20));
        assert_eq!(next_star_fame(150, 30), Some(400));
        assert_eq!(next_star_fame(10, 900), Some(2000));
        assert_eq!(next_star_fame(2000, 0), None);
    }

    #[test]
    fn hard_marks_and_stages() {
        assert_eq!(hard_marks_for(199), 0);
        assert_eq!(hard_marks_for(20000), 5);
        assert_eq!(next_hard_mark(4000), Some(8000));
        assert_eq!(next_hard_mark(20000), None);
        assert_eq!(hard_stage([], 3), (0, 0));
        assert_eq!(hard_stage([200], 3), (1, 1));
        assert_eq!(hard_stage([20000], 3), (5, 2));
        assert_eq!(hard_stage([8000, 8000, 9000], 3), (12, 3));
        assert_eq!(hard_stage([20000, 20000, 25000], 3), (15, 4));
        // the server's stat: Hard Mode, stage 2, 23 marks
        assert_eq!(hard_parts(1 | 2 << 1 | 23 << 4), (true, 2, 23));
    }

    #[test]
    fn hard_metals() {
        // 30 classes: 150 marks; bronze at 15, silver 45, gold 90, platinum all 150
        assert_eq!(metal_for(0, 30), 0);
        assert_eq!(metal_for(1, 30), 1);
        assert_eq!(metal_for(14, 30), 1);
        assert_eq!(metal_for(15, 30), 2);
        assert_eq!(metal_for(45, 30), 3);
        assert_eq!(metal_for(90, 30), 4);
        assert_eq!(metal_for(149, 30), 4);
        assert_eq!(metal_for(150, 30), 5);
        assert_eq!(metal_marks(5, 30), 150);
        // a new class moves platinum up
        assert_eq!(metal_for(150, 31), 4);
        // a star with a stage has a metal; one without has neither
        assert_eq!(HardLook::new(0, 0, 30), HardLook::NONE);
        assert_eq!(HardLook::from_stat(1 | 3 << 1 | 100 << 4, 30), HardLook { stage: 3, metal: 4 });
    }

    #[test]
    fn colours() {
        // 30 classes: 150 stars at most, a step every 18.75, white only at 150
        assert_eq!(color(0, 30), 0x8A98DE);
        assert_eq!(color(18, 30), 0x8A98DE);
        assert_eq!(color(19, 30), 0x314DDB);
        assert_eq!(color(100, 30), 0xF7931E);
        assert_eq!(color(113, 30), 0xFFD21F);
        assert_eq!(color(132, 30), 0xFFF68F);
        assert_eq!(color(149, 30), 0xFFF68F);
        assert_eq!(color(150, 30), 0xFFFFFF);
        assert_eq!(color(STAFF, 30), 0x00FF50);
    }

    #[test]
    fn steps_match_colours() {
        for classes in [14, 29, 30] {
            let steps = COLORS.len() as i32;
            assert_eq!(step_start(0, classes), 0);
            assert_eq!(step_start(steps - 1, classes), max_stars(classes));
            assert_eq!(step_start(steps, classes), max_stars(classes) + 1);
            for i in 1..steps {
                let n = step_start(i, classes);
                assert_eq!(color(n, classes), COLORS[i as usize]);
                assert_eq!(color(n - 1, classes), COLORS[i as usize - 1]);
            }
        }
        // 29 classes: 145 stars, white only at 145
        assert_eq!(step_start(8, 29), 145);
    }
}
