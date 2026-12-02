//! The Vaelith's Wings of Judgement (the server's `Player.Judgement.cs`): `ShowEffect` 41 looks 74
//! to 76 (`relic::look`), each with the wings' tier in `object_type` and their colour
//! (`Player.WingColors`), the Vaelith in `target_object_id`.
//!
//! - 74, the wings folding round her for `duration` ms: feathers drawn in to her, a ring closing.
//!   The folded wings themselves come from the `WINGS` stat (lances ready + 16 x tier + 256 x the
//!   percent off), drawn on whoever has it (`draw_wings`, from `view.rs`): two great wings wrapped
//!   round her, light showing through, and her lances standing in a fan of light behind her head,
//!   one more for each blow the wings take. This look only sets when they began to close.
//! - 75, the wings flung open at `pos1`, striking `pos2.x` round: the wings spread wide as a burst
//!   of feathers, a flash, shockwaves, and the Sovereign's star turning on the ground; `duration`
//!   is how many blows they took, each making it flare brighter.
//! - 76, the lances: flying out from `pos1`, `pos2.x` tiles, at the server's `LanceSpeed`;
//!   `object_type` is the tier plus 16 for each lance plus 256 when they're fanned `FAN_DEGREES`
//!   apart; `duration` the first lance's heading in degrees. Each: a shard of light streaking out
//!   with a trail, bursting where it stops.

use super::relic::{hash, look, mix, DecalKind, Pen, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

/// The wings' colours by tier (the server's `Player.WingColors`).
pub const COLORS: [u32; 9] = [0xD8CCB8, 0xF4F6FF, 0xE0A870, 0xDCE8FF, 0xFFD050, 0xFF9A70, 0xFFE890, 0xA890FF, 0xFF8A3C];
/// How fast a lance flies, tiles a millisecond (the server's `Player.LanceSpeed`), and how far
/// apart fanned lances fly (`Player.LanceFanDegrees`).
const LANCE_SPEED: f64 = 18.0 / 1000.0;
const FAN_DEGREES: f64 = 9.0;
/// How long the wings take to close round her, ms.
const FOLD_MS: i32 = 180;
const GOLD: u32 = 0xFFC83C;
const GOLD_LIGHT: u32 = 0xFFF0A0;
const FEATHER: u32 = 0xF8FAFF;
const FEATHER_SHADE: u32 = 0xB8C4E4;
/// How long the star stays on the ground once the wings open, ms.
const MARK_MS: i32 = 1400;
const MAX_MARKS: usize = 16;
const MAX_FOLDS: usize = 32;

/// When a Vaelith's wings began to fold round her.
#[derive(Clone, Copy, Debug)]
pub(super) struct FoldLook {
    id: i32,
    start: i32,
    until: i32,
}

/// The Sovereign's star on the ground where the wings opened.
#[derive(Clone, Copy, Debug)]
pub(super) struct StarMark {
    x: f64,
    y: f64,
    z: f64,
    level: u8,
    radius: f64,
    color: u32,
    lands: i32,
    tier: u8,
    dim: f32,
    seed: u64,
}

fn ease(t: f64) -> f64 {
    let t = t.clamp(0.0, 1.0);
    1.0 - (1.0 - t).powi(3)
}

/// The lances' headings, radians: `n` fanned from `first`, or all round from it (the server's
/// `Player.LanceHeadings`, from its first).
pub fn lance_headings(n: usize, first: f64, fanned: bool) -> Vec<f64> {
    (0..n).map(|i| if fanned { first + i as f64 * FAN_DEGREES.to_radians() } else { first + i as f64 * 2.0 * PI / n as f64 }).collect()
}

/// What the `WINGS` stat holds: the lances ready, the tier and the percent off each hit.
pub fn wings_parts(stat: i32) -> (usize, usize, i32) {
    ((stat & 15) as usize, ((stat >> 4) & 15).min(8) as usize, (stat >> 8).clamp(0, 90))
}

impl Particles {
    /// Looks 74 to 76 (`relic` hands them here).
    pub(super) fn judgement_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let color = e.color & 0xFF_FFFF;
        let tier = (e.object_type % 16).min(8) as u8;
        let id = e.target_object_id;
        let at = world.objects.get(&id).map_or((x, y), |o| (o.x, o.y));
        match which {
            look::FOLD => {
                let ms = e.duration.clamp(200, 5000);
                self.folds.retain(|f| f.id != id);
                if self.folds.len() < MAX_FOLDS {
                    self.folds.push(FoldLook { id, start: now, until: now + ms });
                }
                self.wings_fold(at, color, now);
            }
            look::UNFOLD => {
                self.folds.retain(|f| f.id != id);
                let r = (e.pos2.x as f64).clamp(0.5, 8.0);
                self.wings_open((x, y), r, color, tier, e.duration.clamp(0, 3) as u32, now);
            }
            _ => {
                let n = ((e.object_type >> 4) & 15) as usize;
                let fanned = e.object_type & 256 != 0;
                let reach = (e.pos2.x as f64).clamp(1.0, 12.0);
                let first = (e.duration as f64).to_radians();
                self.lances((x, y), &lance_headings(n, first, fanned), reach, color, tier, now);
            }
        }
    }

    /// When a Vaelith's wings began to fold, if we saw them.
    pub fn fold_start(&self, id: i32) -> Option<i32> {
        self.folds.iter().find(|f| f.id == id).map(|f| f.start)
    }

    /// The wings closing: feathers drawn in to her from all round, a ring closing on her.
    fn wings_fold(&mut self, at: (f64, f64), color: u32, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.5);
        for i in 0..12 {
            let a = 2.0 * PI * i as f64 / 12.0 + self.pm(0.2);
            let d = 1.3 + 0.4 * self.random();
            let ms = 200;
            let s = d / ms as f64;
            let c = if i % 3 == 0 { color } else if i % 2 == 0 { FEATHER_SHADE } else { FEATHER };
            let mut p = Particle::new(at.0 + d * a.cos(), at.1 + d * a.sin(), 0.5 + 0.3 * self.random(), c, 90.0, ms, Motion::Plain)
                .moving(-a.cos() * s, -a.sin() * s, 0.0);
            p.fade = true;
            self.add(p);
        }
        self.decal(DecalKind::Ring, at.0, at.1, 0.9, light, now, 200, None);
        let mut p = Particle::new(at.0, at.1, 0.6, light, 520.0, 160, Motion::Spark);
        p.delay = FOLD_MS - 30;
        self.add(p);
    }

    /// The wings flung open at `to`, striking `r` round: they spread wide in a burst of
    /// feathers, a flash, shockwaves and cracks, and the Sovereign's star turns on the ground.
    /// Each blow they took (`blows`) makes it flare brighter.
    fn wings_open(&mut self, to: (f64, f64), r: f64, color: u32, tier: u8, blows: u32, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.5);
        let flare = 1.0 + 0.25 * blows as f64;
        // the wings sweeping open to either side: two arcs of feathers flung out and up
        for side in [-1.0f64, 1.0] {
            for k in 0..9 {
                let t = k as f64 / 8.0;
                let a = if side > 0.0 { -0.35 * PI + 0.7 * PI * t } else { 1.35 * PI - 0.7 * PI * t };
                let s = (0.9 + 0.5 * t) * r / 260.0;
                let c = if k % 3 == 0 { color } else if k % 2 == 0 { FEATHER_SHADE } else { FEATHER };
                let mut p = Particle::new(to.0 + side * 0.3, to.1, 0.8 + 0.4 * t, c, 150.0 - 40.0 * t, 260, Motion::Plain)
                    .moving(a.cos() * s, a.sin() * s * 0.6, 0.0012 * (1.0 - t));
                p.fade = true;
                self.add(p);
            }
        }
        // the light at its heart, the shockwaves and cracks
        for (s, c, life) in [(900.0 * flare, GOLD_LIGHT, 200), (600.0, 0xFFFFFF, 120), (1300.0 * flare, color, 240)] {
            let mut p = Particle::new(to.0, to.1, 0.5, c, s, life, Motion::Spark);
            if c == color {
                p.alpha = 0.4;
            }
            self.add(p);
        }
        self.decal(DecalKind::Ring, to.0, to.1, r * 1.1, GOLD_LIGHT, now, 340, None);
        self.decal(DecalKind::Ring, to.0, to.1, r * 0.7, color, now + 50, 300, None);
        if blows > 0 {
            self.decal(DecalKind::Cracks, to.0, to.1, r * 0.5, GOLD, now, 700, None);
        }
        self.debris(to.0, to.1, 6 + 3 * blows as usize, &[GOLD, GOLD_LIGHT, color], 70.0, 1.0 + 0.2 * r, 6.0, 700, 0);
        // feathers drifting down after
        for _ in 0..10 {
            let a = 2.0 * PI * self.random();
            let d = r * (0.3 + 0.7 * self.random());
            let c = if self.random() < 0.3 { color } else { FEATHER };
            let mut p = Particle::new(to.0 + d * a.cos(), to.1 + d * a.sin(), 1.0 + 1.2 * self.random(), c, 80.0, 1200 + (self.random() * 500.0) as i32, Motion::Ballistic { g: GRAVITY * 0.05 })
                .moving(self.pm(0.0004), self.pm(0.0004), 0.0);
            p.delay = 60 + (self.random() * 120.0) as i32;
            p.fade = true;
            self.add(p);
        }
        // the Starlit Host's and the Apex's: a second, wider shockwave in their colour
        if tier >= 7 {
            self.decal(DecalKind::Ring, to.0, to.1, r * 1.5, light, now + 120, 440, None);
        }
        if self.stars.len() >= MAX_MARKS {
            self.stars.remove(0);
        }
        if !self.disabled && self.muting < 1.0 {
            let (z, level) = self.here;
            let seed = (self.random() * u32::MAX as f64) as u64;
            self.stars.push(StarMark { x: to.0, y: to.1, z, level, radius: r, color, lands: now, tier, dim: 1.0 - self.muting, seed });
        }
    }

    /// The lances flying out from `from` along `headings`, `reach` tiles.
    fn lances(&mut self, from: (f64, f64), headings: &[f64], reach: f64, color: u32, tier: u8, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.5);
        self.add(Particle::new(from.0, from.1, 0.7, light, 700.0, 140, Motion::Spark));
        let _ = now;
        let travel = (reach / LANCE_SPEED) as i32;
        for &a in headings {
            let (ux, uy) = (a.cos(), a.sin());
            let (sx, sy) = (from.0 + ux * 0.6, from.1 + uy * 0.6);
            // the lance's head: a bright shard and its glow
            for (c, s, al) in [(color, 380.0, 0.4f32), (0xFFFFFF, 170.0, 1.0)] {
                let mut p = Particle::new(sx, sy, 0.6, c, s, travel, Motion::Plain).moving(ux * LANCE_SPEED, uy * LANCE_SPEED, 0.0);
                p.alpha = al;
                self.add(p);
            }
            // its trail, left as it passes
            let steps = (reach / 0.3) as i32;
            for k in 0..steps {
                let d = k as f64 * 0.3;
                let c = if k % 2 == 0 { light } else { color };
                let mut p = Particle::new(sx + ux * d, sy + uy * d, 0.6, c, 140.0 - 40.0 * (k as f64 / steps as f64), 240, Motion::Spark);
                p.delay = (d / LANCE_SPEED) as i32;
                self.add(p);
            }
            // bursting where it stops
            let (ex, ey) = (sx + ux * reach, sy + uy * reach);
            let mut p = Particle::new(ex, ey, 0.6, light, 420.0, 160, Motion::Spark);
            p.delay = travel;
            self.add(p);
            if tier >= 7 {
                self.debris(ex, ey, 3, &[light, GOLD_LIGHT], 60.0, 1.0, 4.0, 400, travel);
            }
        }
    }

    pub(super) fn judgement_update(&mut self, now: i32) {
        self.folds.retain(|f| now < f.until + 400);
        self.stars.retain(|s| now < s.lands + MARK_MS);
    }

    /// The stars where the wings opened, on floor `level` (0 the map).
    pub(super) fn draw_stars(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        let now = self.now;
        for s in self.stars.iter().filter(|s| s.level == level && now >= s.lands) {
            let mut pen = Pen { cam, renderer: &mut *renderer, x: s.x, y: s.y, z: s.z, dim: s.dim };
            draw_star(&mut pen, s, now);
        }
    }

    /// `--effect 274` to `276` (tests): a pair of Wings of the Apex: from 274 the wings folding
    /// on us, then flung open with two blows taken and nine lances fanned out; 275 just the
    /// opening; 276 the lances bursting out all round us.
    pub(super) fn test_judgement(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let here = bsk_proto::WorldPos { x: me.x as f32, y: me.y as f32 };
        let e = |look: u8, x: f32, duration: i32, object_type: u16| ShowEffect {
            effect_type: 41,
            target_object_id: me.id,
            pos1: here,
            pos2: bsk_proto::WorldPos { x, y: look as f32 },
            color: 0xFFFF8A3C,
            duration,
            object_type,
            source_id: Some(me.id),
        };
        match which {
            look::FOLD => {
                self.relic(&e(look::FOLD, 55.0, 1600, 8), world, now);
                self.delayed.push((now + 1600, e(look::UNFOLD, 3.5, 2, 8)));
                self.delayed.push((now + 1600, e(look::LANCES, 8.0, 324, 8 + 16 * 9 + 256)));
            }
            look::UNFOLD => self.relic(&e(look::UNFOLD, 3.5, 3, 8), world, now),
            _ => self.relic(&e(look::LANCES, 7.5, 0, 8 + 16 * 6), world, now),
        }
    }
}

/// The Sovereign's star where the wings opened: an eight-pointed star of light turning slowly
/// inside a ring of gold, its long points in the wings' colour; flaring as it opens, fading.
fn draw_star(pen: &mut Pen, s: &StarMark, now: i32) {
    let t = (now - s.lands) as f64;
    let open = ease(t / 180.0);
    let fade = (1.0 - (t / MARK_MS as f64)).clamp(0.0, 1.0).powf(0.7) as f32;
    let flare = (1.0 - t / 220.0).max(0.0) as f32;
    let r = s.radius * open;
    let spin = hash(s.seed, 1) * PI + t / 1000.0 * 0.35;
    pen.disc(r, mix(s.color, 0x100818, 0.65), 0.12 * fade);
    pen.band(r * 0.93, r, GOLD, (0.35 + 0.4 * flare) * fade);
    for i in 0..8 {
        let a = spin + i as f64 * PI / 4.0;
        let long = i % 2 == 0;
        let tip = if long { r * 0.88 } else { r * 0.55 };
        let w = if long { 0.16 } else { 0.22 };
        let c = if long { s.color } else { GOLD_LIGHT };
        pen.tri([pen.at(r * 0.12, a - w * 2.0), pen.at(tip, a), pen.at(r * 0.12, a + w * 2.0)], c, 0.45 * fade);
    }
    pen.disc(r * 0.12, 0xFFFFFF, 0.7 * fade);
    if s.tier >= 7 {
        pen.band(r * 0.62, r * 0.66, s.color, 0.3 * fade);
    }
    if flare > 0.0 {
        pen.disc(r, 0xFFFFFF, 0.25 * flare * fade);
    }
}

fn tri(r: &mut Renderer, pts: [[f32; 2]; 3], rgb: u32, a: f32) {
    if a > 0.005 {
        let white = r.white();
        r.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(rgb, a.min(1.0)));
    }
}

fn quad(r: &mut Renderer, p: [[f32; 2]; 4], rgb: u32, a: f32) {
    tri(r, [p[0], p[1], p[2]], rgb, a);
    tri(r, [p[0], p[2], p[3]], rgb, a);
}

fn glow(r: &mut Renderer, x: f32, y: f32, rad: f32, rgb: u32, a: f32) {
    if a <= 0.005 {
        return;
    }
    let white = r.white();
    let mid = Tint::color(rgb, a.min(1.0)).mul;
    let edge = Tint::color(rgb, 0.0).mul;
    const N: usize = 12;
    for i in 0..N {
        let (a0, a1) = (i as f32 * std::f32::consts::TAU / N as f32, (i + 1) as f32 * std::f32::consts::TAU / N as f32);
        r.triangle_colors(white, [[x, y], [x + rad * a0.cos(), y + rad * a0.sin()], [x + rad * a1.cos(), y + rad * a1.sin()]], [[0.5, 0.5]; 3], [mid, edge, edge]);
    }
}

/// A feather of a wing on screen: from `root` along `dir` (unit, screen), `len` long, `w` wide.
fn feather(r: &mut Renderer, root: [f32; 2], dir: [f32; 2], len: f32, w: f32, rgb: u32, edge: u32, a: f32) {
    let n = [-dir[1], dir[0]];
    let at = |d: f32, s: f32| [root[0] + dir[0] * d + n[0] * s, root[1] + dir[1] * d + n[1] * s];
    quad(r, [at(0.0, 0.0), at(len * 0.35, w), at(len, 0.0), at(len * 0.35, -w)], rgb, a);
    tri(r, [at(len * 0.3, 0.0), at(len * 0.45, w * 0.85), at(len, 0.0)], edge, a * 0.8);
}

/// A Vaelith's folded wings (the `WINGS` stat: lances ready + 16 x tier + 256 x the percent off),
/// drawn over her at (x, y), `z` tiles up at the middle of her sprite: two great wings wrapped
/// round her, closing from spread over `FOLD_MS` from `start` (when we saw them fold), light
/// showing through them; her lances standing in a fan of light behind her head; a ring on the
/// ground round her feet.
#[allow(clippy::too_many_arguments)]
pub fn draw_wings(r: &mut Renderer, cam: &Camera, x: f64, y: f64, z: f64, stat: i32, start: Option<i32>, now: i32, alpha: f32) {
    if stat <= 0 || alpha <= 0.01 {
        return;
    }
    let (lances, tier, _) = wings_parts(stat);
    let color = COLORS[tier];
    let light = mix(color, 0xFFFFFF, 0.6);
    let s = cam.scale as f32;
    let shut = start.map_or(1.0, |t| ease((now - t) as f64 / FOLD_MS as f64)) as f32;
    let breathe = 0.5 + 0.5 * ((now as f64) * 0.006).sin() as f32;
    // the guard's ring round her feet
    {
        let mut pen = Pen { cam, renderer: &mut *r, x, y, z: z - 0.45, dim: alpha };
        pen.band(0.58, 0.64, color, 0.3 + 0.15 * breathe);
        pen.disc(0.62, color, 0.06);
    }
    let [cx, cy] = cam.to_screen(x, y, z);
    // the lances standing in a fan behind her head, tips up, the light gathering in them
    let n = lances.min(12);
    if n > 0 {
        let (hx, hy) = (cx, cy - 0.32 * s);
        let spread = (0.16 * (n as f32 - 1.0)).min(1.35);
        for i in 0..n {
            let t = if n == 1 { 0.0 } else { i as f32 / (n - 1) as f32 - 0.5 };
            let a = t * spread * 2.0 * shut;
            let dir = [a.sin(), -a.cos()];
            let root = [hx + dir[0] * 0.28 * s, hy + dir[1] * 0.28 * s];
            let len = 0.62 * s * (0.4 + 0.6 * shut);
            glow(r, root[0] + dir[0] * len * 0.6, root[1] + dir[1] * len * 0.6, 0.16 * s, color, 0.22 * alpha);
            feather(r, root, dir, len, 0.05 * s, light, GOLD_LIGHT, 0.85 * alpha);
            let tip = [root[0] + dir[0] * len, root[1] + dir[1] * len];
            glow(r, tip[0], tip[1], 0.07 * s, 0xFFFFFF, (0.6 + 0.4 * breathe) * alpha);
        }
    }
    // the wings wrapped round her: from spread to either side to closed in front, the light of
    // the guard behind them
    glow(r, cx, cy, 0.62 * s, color, (0.16 + 0.08 * breathe) * alpha * shut);
    for side in [-1.0f32, 1.0] {
        let shoulder = [cx + side * 0.2 * s, cy - 0.3 * s];
        for k in 0..6 {
            let kf = k as f32;
            // open: fanned out sideways and up; shut: swept down and round in front of her
            let open_a = side * (0.55 + 0.28 * kf);
            let shut_a = side * (2.55 + 0.11 * kf) + if side > 0.0 { 0.0 } else { 0.0 };
            let a = open_a + (shut_a - open_a) * shut;
            let dir = [a.sin(), -a.cos()];
            let len = (0.78 - 0.07 * kf) * s;
            let shade = if k % 2 == 0 { FEATHER } else { FEATHER_SHADE };
            let rgb = mix(shade, color, 0.25);
            feather(r, shoulder, dir, len, 0.11 * s, rgb, light, (0.42 + 0.06 * kf) * alpha);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn lances_fan_from_the_first_or_go_all_round() {
        let fan = lance_headings(3, 0.0, true);
        assert_eq!(fan.len(), 3);
        assert!((fan[2] - 2.0 * FAN_DEGREES.to_radians()).abs() < 1e-9);
        let round = lance_headings(4, 0.5, false);
        assert!((round[2] - (0.5 + PI)).abs() < 1e-9);
        assert!(lance_headings(0, 0.0, true).is_empty());
    }

    #[test]
    fn the_stat_holds_the_wings() {
        // the server's Player.WingsStat(9, 8, 55)
        assert_eq!(wings_parts(9 + 16 * 8 + 256 * 55), (9, 8, 55));
        assert_eq!(wings_parts(3 + 256 * 35), (3, 0, 35));
    }
}
