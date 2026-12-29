//! The Arena's Season 3 stages (the server's `ArenaStages`, docs/plans/arena-season-3.md): the ring
//! floats in its own sky (`SKY_ARENA`, drawn by `cruciblesky::CrucibleSky` in this module's
//! colours) and takes a new shape every tenth wave. The server sends `ArenaRound` kind 5 as a
//! shift begins and kind 6 (the stage now) to whoever arrives; each carries one round, its title
//! the stage's name, its `format` the stage and its `twist` the stage's tier.
//!
//! A shift (`Ring`), timed as the server's `DoomedBattleArena.Shift*Ms`:
//!
//! - the call (`CALL_MS`): runes race round the rim in the stage's colour, a column of light rises
//!   from the middle, the ground starts to rumble;
//! - the cracks (`WARN_MS`) and the wave (`SPREAD_MS`): the server changes the floor itself; here a
//!   shockwave rolls out from the middle with it, flecks thrown up along its front, the rumble at
//!   its height, and the sky's colours blend into the stage's;
//! - the title: a card names the stage (`draw`), and a flash as the wave reaches the rim.

use crate::crucible::{centred, diamond, ease_out, fade};
use crate::cruciblesky::Palette;
use crate::hud::{Layout, Ui};
use crate::i18n::{tf, tr};
use crate::theme::color;
use crate::view::Camera;
use bsk_proto::ArenaRound;
use bsk_render::{Renderer, Tint};
use std::f32::consts::TAU;

/// `MapInfo.background` for the Arena's sky (DoomedRealmsWorlds.xml `<Background>`).
pub const SKY_ARENA: u8 = 13;

/// `ArenaRound` kinds for the stages.
pub mod kind {
    pub const SHIFT: u8 = 5;
    pub const STAGE: u8 = 6;
}

/// The shift's parts, ms: as the server's (`DoomedBattleArena.ShiftCallMs` and the rest).
const CALL_MS: i32 = 2500;
const WARN_MS: i32 = 1600;
const SPREAD_MS: i32 = 2400;
/// When the wave reaches the rim, and how long the title card shows from then.
const FORMED_MS: i32 = CALL_MS + WARN_MS + SPREAD_MS;
const CARD_MS: i32 = 4200;
/// The ring's middle in the world (tools/build_arena_sky.py's map: the tile between the Oryx
/// Doors, `DoomedBattleArena.FindGates`) and how far the stages' floor reaches, the moat and the
/// walls beyond it (`ArenaStages.OwnRadius`).
const MIDDLE: (f64, f64) = (62.5, 66.5);
const REACH: f64 = 30.5;

/// The sky round each stage (`ArenaStage`, 0 the Proving Ground): top, horizon, embers, cloud,
/// stars.
pub const PALETTES: [Palette; 22] = [
    Palette { top: 0x1A1424, low: 0x6A3A2A, ember: 0xFFC070, cloud: 0x5A3E48, stars: 0.3 },
    Palette { top: 0x2A3A6A, low: 0xE8B890, ember: 0xFFF0C0, cloud: 0xF0D0C0, stars: 0.0 },
    Palette { top: 0x141030, low: 0x4A3870, ember: 0xE0C8FF, cloud: 0x3A3060, stars: 0.6 },
    Palette { top: 0x10141C, low: 0x4A2A1C, ember: 0xFF9A2A, cloud: 0x3A3E4A, stars: 0.3 },
    Palette { top: 0x160604, low: 0x7A220A, ember: 0xFFB03A, cloud: 0x4A1A12, stars: 0.0 },
    Palette { top: 0x041A22, low: 0x0E4A54, ember: 0x8AF0E0, cloud: 0x1A5A66, stars: 0.2 },
    Palette { top: 0x08142E, low: 0x3A6A9A, ember: 0xDFF6FF, cloud: 0x8AB0D0, stars: 0.7 },
    Palette { top: 0x05041A, low: 0x1E1A48, ember: 0xF2D282, cloud: 0x231E44, stars: 1.0 },
    Palette { top: 0x12040E, low: 0x5A1020, ember: 0xFF6A3A, cloud: 0x3A1020, stars: 0.2 },
    Palette { top: 0x1E1810, low: 0x8A6A2A, ember: 0xFFE8A0, cloud: 0x5A4A30, stars: 0.1 },    Palette { top: 0x0C1030, low: 0x3A4A80, ember: 0xE8F0FF, cloud: 0x2A3460, stars: 0.9 },
    Palette { top: 0x2A2040, low: 0xC08A5A, ember: 0xFFE0B0, cloud: 0x8A6A60, stars: 0.1 },
    Palette { top: 0x0A0820, low: 0x3A2A6A, ember: 0xB8A8FF, cloud: 0x2A2050, stars: 0.8 },
    Palette { top: 0x1A2A3A, low: 0x6A8A7A, ember: 0xF0E0A0, cloud: 0x4A6A60, stars: 0.1 },
    Palette { top: 0x1A0604, low: 0x9A3A10, ember: 0xFFC040, cloud: 0x5A2010, stars: 0.0 },
    Palette { top: 0x14080A, low: 0x6A2A1A, ember: 0xFF8A4A, cloud: 0x3A1A18, stars: 0.1 },
    Palette { top: 0x0A1A14, low: 0x2A4A30, ember: 0xB0F0A0, cloud: 0x2A3A2A, stars: 0.2 },
    Palette { top: 0x0A1A30, low: 0x5A8AB0, ember: 0xE8FAFF, cloud: 0xA0C0D8, stars: 0.4 },
    Palette { top: 0x06021A, low: 0x401A60, ember: 0xFFB0F0, cloud: 0x2A1048, stars: 1.0 },
    Palette { top: 0x100A1A, low: 0x5A4A6A, ember: 0xF0F0FF, cloud: 0x3A3048, stars: 0.6 },
    Palette { top: 0x1A0A10, low: 0x6A2A3A, ember: 0xFFA0A0, cloud: 0x4A2030, stars: 0.3 },
    Palette { top: 0x082030, low: 0x2A7090, ember: 0xC0FFF0, cloud: 0x4A90A8, stars: 0.2 },
];

/// Each stage's colour: its runes, its light, its title.
pub fn stage_color(stage: u8) -> u32 {
    match stage {
        1 => 0xFFE6B0,
        2 => 0xC8A8FF,
        3 => 0xFFAA50,
        4 => 0xFF7A2A,
        5 => 0x5AE8D8,
        6 => 0xBEEBFF,
        7 => 0xF2D282,
        8 => 0xFF5A3A,
        9 => 0xFFD860,
        10 => 0xD8E4FF,
        11 => 0xF0C890,
        12 => 0xB8A0FF,
        13 => 0x9AE0C0,
        14 => 0xFF9A30,
        15 => 0xFF7A50,
        16 => 0x9AE08A,
        17 => 0xA8E0FF,
        18 => 0xFF9AE8,
        19 => 0xF0F0FF,
        20 => 0xFF8A9A,
        21 => 0x6AE0F0,
        _ => 0xFFC070,
    }
}

/// A stage's name as players read it; the server's English when the stage is one we don't know.
pub fn stage_name(stage: u8, english: &str) -> String {
    match stage {
        0 => tr("The Proving Ground").to_owned(),
        1 => tr("The Shattered Isles").to_owned(),
        2 => tr("The Crossroads").to_owned(),
        3 => tr("The Bloom").to_owned(),
        4 => tr("The Molten Cross").to_owned(),
        5 => tr("The Tidal Ring").to_owned(),
        6 => tr("The Frostglass").to_owned(),
        7 => tr("The Narrow Halo").to_owned(),
        8 => tr("The Serpent Coil").to_owned(),
        9 => tr("The Shattered Crown").to_owned(),
        10 => tr("The Twin Moons").to_owned(),
        11 => tr("The Colonnade").to_owned(),
        12 => tr("The Orbits").to_owned(),
        13 => tr("The Courtyard").to_owned(),
        14 => tr("The Lava Rivers").to_owned(),
        15 => tr("The Ember Steps").to_owned(),
        16 => tr("The Marsh").to_owned(),
        17 => tr("The Glacier Maze").to_owned(),
        18 => tr("The Galaxy").to_owned(),
        19 => tr("The Needle").to_owned(),
        20 => tr("The Broken Rim").to_owned(),
        21 => tr("The Archipelago").to_owned(),
        _ => english.to_owned(),
    }
}

/// What a stage asks of players, under its name.
pub fn stage_hint(stage: u8) -> &'static str {
    match stage {
        1 => tr("The ring breaks into isles."),
        2 => tr("Four roads and a ring to run."),
        3 => tr("Pillars rise in petals."),
        4 => tr("Lava splits the ring."),
        5 => tr("The deep water slows and stings."),
        6 => tr("The ice won't let you stop."),
        7 => tr("Only a thin halo remains."),
        8 => tr("One long road, lava beside it."),
        9 => tr("Small isles, the narrowest bridges."),
        10 => tr("Great moons, and roads between them."),
        11 => tr("Rows of columns to fight between."),
        12 => tr("Rings within rings, the roads turned."),
        13 => tr("Deep pools to go round, not through."),
        14 => tr("Rivers of lava wind across the floor."),
        15 => tr("Stone steps over burning seams."),
        16 => tr("Deep water lies in pools all round."),
        17 => tr("Ice and walls: mind your slide."),
        18 => tr("Arms curl out from the middle."),
        19 => tr("Thin roads and nothing else."),
        20 => tr("A broken ring, a long way round."),
        21 => tr("Scattered isles on narrow paths."),
        _ => "",
    }
}

#[derive(Clone, Debug)]
struct Shift {
    from: u8,
    to: u8,
    /// the stage's number in the run (1 for waves 1 to 10) and its tier (1 to 3)
    number: i32,
    tier: u8,
    english: String,
    at: i32,
}

/// The ring's stage, and a shift on its way.
#[derive(Default, Debug)]
pub struct Ring {
    stage: u8,
    shift: Option<Shift>,
}

impl Ring {
    pub fn on_message(&mut self, r: &ArenaRound, now: i32) {
        let Some(first) = r.rounds.first() else { return };
        match r.kind {
            kind::SHIFT => {
                let from = self.stage_at(now);
                self.stage = first.format;
                self.shift = Some(Shift {
                    from,
                    to: first.format,
                    number: (r.wave - 1).max(0) / 10 + 1,
                    tier: first.twist,
                    english: first.title.clone(),
                    at: now,
                });
            }
            kind::STAGE => {
                self.stage = first.format;
                self.shift = None;
            }
            _ => {}
        }
    }

    /// The stage whose colours the sky shows now (the one coming once the wave has gone out).
    fn stage_at(&self, now: i32) -> u8 {
        match &self.shift {
            Some(s) if now - s.at < FORMED_MS => s.from,
            _ => self.stage,
        }
    }

    /// For the sky (`CrucibleSky::state`): the stage, the blend into the next while the wave goes
    /// out, and how fast the clouds and embers stream past meanwhile.
    pub fn sky(&self, now: i32) -> (u8, Option<(u8, u8, f32)>, f32) {
        match &self.shift {
            Some(s) if now - s.at < FORMED_MS + 600 => {
                let t = ((now - s.at - CALL_MS) as f32 / (WARN_MS + SPREAD_MS) as f32).clamp(0.0, 1.0);
                let rush = 0.12 + 0.3 * (1.0 - (2.0 * t - 1.0).abs());
                (s.to, Some((s.from, s.to, t)), rush)
            }
            _ => (self.stage, None, 0.0),
        }
    }

    /// The ground's rumble through a shift, in tiles: building through the call, at its height as
    /// the wave goes out, settling after.
    pub fn jitter(&self, now: i32) -> (f64, f64) {
        let Some(s) = &self.shift else { return (0.0, 0.0) };
        let t = now - s.at;
        if !(0..FORMED_MS + 500).contains(&t) {
            return (0.0, 0.0);
        }
        let k = if t < CALL_MS {
            0.02 + 0.03 * t as f64 / CALL_MS as f64
        } else if t < FORMED_MS {
            0.05 + 0.06 * ((t - CALL_MS) as f64 / (WARN_MS + SPREAD_MS) as f64 * std::f64::consts::PI).sin()
        } else {
            0.05 * (1.0 - (t - FORMED_MS) as f64 / 500.0)
        };
        let secs = t as f64 / 1000.0;
        (k * (secs * std::f64::consts::TAU * 13.0).sin(), k * (secs * std::f64::consts::TAU * 9.0 + 0.7).sin())
    }

    /// The shift in the world: the runes round the rim, the column of light, the shockwave.
    pub fn draw_world(&self, cam: &Camera, r: &mut Renderer, now: i32) {
        let Some(s) = &self.shift else { return };
        let t = now - s.at;
        if !(0..FORMED_MS + 1200).contains(&t) {
            return;
        }
        let rgb = stage_color(s.to);
        let tile = cam.scale as f32;
        let at = |dx: f64, dy: f64| cam.to_screen(MIDDLE.0 + dx, MIDDLE.1 + dy, 0.0);

        // the rim: a ring of light and runes racing round it, through the call and the wave
        let rim_a = (t as f32 / 600.0).min(1.0) * fade(t, FORMED_MS + 1200, 1, 900);
        if rim_a > 0.0 {
            const SEGS: usize = 96;
            for i in 0..SEGS {
                let (a0, a1) = (i as f64 / SEGS as f64 * std::f64::consts::TAU, (i + 1) as f64 / SEGS as f64 * std::f64::consts::TAU);
                let p0 = at(a0.cos() * REACH, a0.sin() * REACH);
                let p1 = at(a1.cos() * REACH, a1.sin() * REACH);
                line(r, p0, p1, 0.18 * tile, rgb, 0.45 * rim_a);
            }
            const RUNES: usize = 28;
            let turn = t as f64 / 1000.0 * 1.4;
            for i in 0..RUNES {
                let a = i as f64 / RUNES as f64 * std::f64::consts::TAU + turn * if i % 2 == 0 { 1.0 } else { -0.6 };
                let p = at(a.cos() * REACH, a.sin() * REACH);
                let pulse = 0.6 + 0.4 * ((t as f32 / 140.0) + i as f32).sin();
                glow(r, p[0], p[1], 0.9 * tile, rgb, 0.35 * rim_a * pulse);
                rune(r, p[0], p[1], 0.22 * tile, rgb, rim_a * pulse);
            }
        }

        // the column of light from the middle, up out of the view
        let col_a = ease_out(t as f32 / 900.0) * fade(t, FORMED_MS + 900, 1, 1100);
        if col_a > 0.0 {
            let base = at(0.0, 0.0);
            let flicker = 0.85 + 0.15 * (t as f32 / 60.0).sin();
            let w = tile * (1.1 + 0.6 * ((t - CALL_MS) as f32 / 800.0).clamp(0.0, 1.0)) * flicker;
            beam(r, base[0], base[1], w * 2.2, rgb, 0.25 * col_a);
            beam(r, base[0], base[1], w, rgb, 0.55 * col_a);
            beam(r, base[0], base[1], w * 0.35, 0xFFFFFF, 0.8 * col_a);
            glow(r, base[0], base[1], 3.5 * tile, rgb, 0.5 * col_a);
        }

        // the shockwave going out with the floor's change, two rings, flecks thrown up at its front
        let wave_t = t - CALL_MS - WARN_MS;
        for (lag, width, alpha) in [(0, 0.9, 0.7), (260, 0.45, 0.45)] {
            let k = (wave_t - lag) as f32 / SPREAD_MS as f32;
            if !(0.0..1.15).contains(&k) {
                continue;
            }
            let rad = REACH * (k.min(1.0) as f64);
            let a = alpha * (1.0 - ((k - 0.85) / 0.3).clamp(0.0, 1.0));
            const SEGS: usize = 72;
            for i in 0..SEGS {
                let (a0, a1) = (i as f64 / SEGS as f64 * std::f64::consts::TAU, (i + 1) as f64 / SEGS as f64 * std::f64::consts::TAU);
                line(r, at(a0.cos() * rad, a0.sin() * rad), at(a1.cos() * rad, a1.sin() * rad), width as f32 * tile, rgb, a);
            }
            if lag == 0 {
                for i in 0..90u32 {
                    let h = hash(i);
                    let ang = h * std::f64::consts::TAU as f32;
                    let rise = ((wave_t as f32 - h * SPREAD_MS as f32 * 0.9) / 500.0).clamp(0.0, 1.0);
                    if rise <= 0.0 || rise >= 1.0 {
                        continue;
                    }
                    let fr = REACH * (h * 0.9) as f64 + 0.5;
                    let p = at(ang.cos() as f64 * fr, ang.sin() as f64 * fr);
                    let up = rise * tile * (1.2 + hash(i + 999) * 1.8);
                    let size = tile * (0.08 + 0.1 * hash(i + 77));
                    r.fill(p[0] - size / 2.0, p[1] - up, size, size, if i % 3 == 0 { 0xFFFFFF } else { rgb }, 0.9 * (1.0 - rise));
                }
            }
        }
    }

    /// The stage's title card once the wave has gone out, and the flash as it reaches the rim.
    pub fn draw(&self, ui: &mut Ui, lay: &Layout, now: i32) {
        let Some(s) = &self.shift else { return };
        let age = now - s.at;
        let (w, h, sc) = (lay.view_w(), lay.h, lay.s);
        let glow_rgb = stage_color(s.to);
        // the flash
        let flash = fade(age - FORMED_MS + 120, 700, 120, 580);
        if flash > 0.0 {
            ui.renderer.fill(0.0, 0.0, w, h, glow_rgb, 0.28 * flash);
        }
        // the call: a line over the view while the runes race
        let call = fade(age, CALL_MS + WARN_MS, 300, 600);
        if call > 0.0 {
            centred(ui, tr("THE RING SHIFTS"), w / 2.0, h * 0.16, lay.font(18.0), true, glow_rgb, call, w * 0.9);
        }
        let card = age - FORMED_MS + 200;
        if !(0..CARD_MS).contains(&card) {
            return;
        }
        let bars = ease_out(card as f32 / 500.0) * fade(card, CARD_MS, 1, 700);
        let bar_h = h * 0.1 * bars;
        ui.renderer.fill(0.0, 0.0, w, bar_h, 0x000000, 0.9);
        ui.renderer.fill(0.0, h - bar_h, w, bar_h, 0x000000, 0.9);
        ui.renderer.fill(0.0, bar_h - 2.0 * sc, w, 2.0 * sc, glow_rgb, 0.7 * bars);
        ui.renderer.fill(0.0, h - bar_h, w, 2.0 * sc, glow_rgb, 0.7 * bars);

        let a = fade(card - 150, CARD_MS - 150, 400, 800);
        let cx = w / 2.0;
        let top = h * 0.2;
        let ks = lay.font(15.0);
        let ts = lay.font(34.0);
        let kicker = if s.to == 0 { tr("THE RING RESTORED").to_owned() } else { tf!("STAGE {number}", number = s.number) };
        centred(ui, &kicker, cx, top, ks, true, glow_rgb, a, w * 0.9);
        let name = stage_name(s.to, &s.english);
        centred(ui, &name, cx, top + ks * 1.6, ts, true, color::TEXT, a, w * 0.92);
        // the line drawn out from the middle, the tier's diamonds on it
        let line_w = ease_out((card - 300) as f32 / 700.0) * (w * 0.3).min(360.0 * sc);
        let ly = top + ks * 1.6 + ts * 1.3;
        ui.renderer.fill(cx - line_w, ly, line_w * 2.0, 2.0 * sc, glow_rgb, a);
        let tiers = 3;
        for i in 0..tiers {
            let x = cx + (i as f32 - 1.0) * 16.0 * sc;
            let lit = (i as u8) < s.tier;
            diamond(ui, x, ly + 1.0 * sc, (if lit { 5.0 } else { 3.5 }) * sc, if lit { glow_rgb } else { 0x4A4060 }, a);
        }
        let hint = stage_hint(s.to);
        if !hint.is_empty() {
            let ha = fade(card - 700, CARD_MS - 700, 400, 800);
            centred(ui, hint, cx, ly + 14.0 * sc, lay.font(15.0), false, color::TEXT_DIM, ha, w * 0.9);
        }
    }
}

/// A cheap number from 0 to 1 for `i`, the same every frame.
pub(crate) fn hash(i: u32) -> f32 {
    let mut x = i.wrapping_mul(0x9E37_79B9) ^ 0x85EB_CA6B;
    x ^= x >> 15;
    x = x.wrapping_mul(0x2C1B_3C6D);
    x ^= x >> 12;
    (x & 0xFFFF) as f32 / 65535.0
}

/// A soft round light at (x, y).
pub(crate) fn glow(r: &mut Renderer, x: f32, y: f32, rad: f32, rgb: u32, a: f32) {
    if a <= 0.005 {
        return;
    }
    let white = r.white();
    let mid = Tint::color(rgb, a.min(1.0)).mul;
    let edge = Tint::color(rgb, 0.0).mul;
    const N: usize = 14;
    for i in 0..N {
        let (a0, a1) = (i as f32 * TAU / N as f32, (i + 1) as f32 * TAU / N as f32);
        r.triangle_colors(white, [[x, y], [x + rad * a0.cos(), y + rad * a0.sin()], [x + rad * a1.cos(), y + rad * a1.sin()]], [[0.5, 0.5]; 3], [mid, edge, edge]);
    }
}

/// A band from p0 to p1, `width` across.
pub(crate) fn line(r: &mut Renderer, p0: [f32; 2], p1: [f32; 2], width: f32, rgb: u32, a: f32) {
    if a <= 0.005 {
        return;
    }
    let (dx, dy) = (p1[0] - p0[0], p1[1] - p0[1]);
    let len = (dx * dx + dy * dy).sqrt().max(0.001);
    let (nx, ny) = (-dy / len * width / 2.0, dx / len * width / 2.0);
    let white = r.white();
    let tint = Tint::color(rgb, a.min(1.0));
    let q = [[p0[0] + nx, p0[1] + ny], [p1[0] + nx, p1[1] + ny], [p1[0] - nx, p1[1] - ny], [p0[0] - nx, p0[1] - ny]];
    r.triangle(white, [q[0], q[1], q[2]], [[0.5, 0.5]; 3], tint);
    r.triangle(white, [q[0], q[2], q[3]], [[0.5, 0.5]; 3], tint);
}

/// A column of light up from (x, base), `w` across, fading as it goes up out of the view and to
/// its sides.
pub(crate) fn beam(r: &mut Renderer, x: f32, base: f32, w: f32, rgb: u32, a: f32) {
    if a <= 0.005 {
        return;
    }
    let white = r.white();
    let [cr, cg, cb] = bsk_render::rgb_f32(rgb);
    let full = [cr * a, cg * a, cb * a, a];
    let none = [0.0, 0.0, 0.0, 0.0];
    let top = base - base.max(400.0) - 200.0;
    let half = w / 2.0;
    // the middle bright, the sides fading out, all of it fading to nothing at the top
    for (x0, x1, m0, m1) in [(x - half, x, none, full), (x, x + half, full, none)] {
        r.triangle_colors(white, [[x0, base], [x1, base], [x1, top]], [[0.5, 0.5]; 3], [m0, m1, none]);
        r.triangle_colors(white, [[x0, base], [x1, top], [x0, top]], [[0.5, 0.5]; 3], [m0, none, none]);
    }
}

/// A rune on the rim: a small diamond with a bar through it.
fn rune(r: &mut Renderer, x: f32, y: f32, size: f32, rgb: u32, a: f32) {
    let white = r.white();
    let tint = Tint::color(rgb, a.clamp(0.0, 1.0));
    r.triangle(white, [[x, y - size], [x + size * 0.6, y], [x, y + size]], [[0.5, 0.5]; 3], tint);
    r.triangle(white, [[x, y - size], [x, y + size], [x - size * 0.6, y]], [[0.5, 0.5]; 3], tint);
    r.fill(x - size, y - size * 0.12, size * 2.0, size * 0.24, 0xFFFFFF, 0.8 * a.clamp(0.0, 1.0));
}

#[cfg(test)]
mod tests {
    use super::*;

    fn message(kind: u8, stage: u8, wave: i32) -> ArenaRound {
        ArenaRound {
            kind,
            season: 3,
            wave,
            last_wave: wave + 9,
            rounds: vec![bsk_proto::ArenaRoundInfo { wave, title: "The Molten Cross".into(), format: stage, twist: 2, bosses: Vec::new().into() }].into(),
        }
    }

    #[test]
    fn a_shift_blends_the_sky_into_its_stage() {
        let mut ring = Ring::default();
        ring.on_message(&message(kind::SHIFT, 4, 31), 1000);
        // through the call the sky is still the Proving Ground's, then it blends
        assert_eq!(ring.sky(1000 + 100).1, Some((0, 4, 0.0)));
        let (_, blend, _) = ring.sky(1000 + CALL_MS + WARN_MS);
        assert!(matches!(blend, Some((0, 4, t)) if t > 0.3 && t < 0.8));
        assert_eq!(ring.sky(1000 + FORMED_MS + 1000), (4, None, 0.0));
        assert_eq!(ring.jitter(1000 + FORMED_MS + 1000), (0.0, 0.0));
    }

    #[test]
    fn arriving_takes_the_stage_at_once() {
        let mut ring = Ring::default();
        ring.on_message(&message(kind::STAGE, 7, 51), 0);
        assert_eq!(ring.sky(10), (7, None, 0.0));
    }
}
