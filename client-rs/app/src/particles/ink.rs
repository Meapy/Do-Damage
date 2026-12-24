//! The Lightless Gallery, the Crucible's seventh floor (the server's `Gallery.cs`, `Gallery.Fx`),
//! and Nocthul's Brush. `ShowEffect` 41 look 133 (`relic::look::INK`), `object_type` the kind:
//!
//! - 0, a stroke of his great brush from the target to pos1, pos2.x tiles either side of its line,
//!   crossing it in `duration` ms: a head of wet ink racing out, bristles of light in it, drying up
//!   from where it began;
//! - 1, a blot bursting at pos1 over pos2.x tiles;
//! - 2, the champion (the target) unveiled: light breaking out of him;
//! - 3, light and ink changing places over the whole canvas (pos1 its middle);
//! - 4, a portrait (the target, at pos1) wiped clean;
//! - 5, the champion burnt inside a ring of light;
//! - 6, ink pouring out over the canvas from pos1 for `duration` ms;
//! - 7, a dab of Nocthul's Brush, wet for `duration` ms.
//!
//! Every frame ink runs off Nocthul, light in the Negative (`nocthul_aura`).

use super::relic::{DecalKind, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

const WHITE: u32 = 0xFFFFFF;
const CYAN: u32 = 0x7AF0FF;
const VIOLET: u32 = 0x8A5CFF;
const GOLD: u32 = 0xFFD860;
const BLACK: u32 = 0x0A0814;
const SLICK: u32 = 0x29244A;
const PAINTS: [u32; 4] = [0xFF3D6E, 0xFFB02E, 0x26D6C4, 0x8A5CFF];

/// A stroke of paint across the floor.
pub(super) struct Sweep {
    from: (f64, f64),
    to: (f64, f64),
    half: f64,
    start: i32,
    /// How long its head takes to cross; it dries over as long again and `DRY`.
    ms: i32,
    seed: f32,
}

/// How long a stroke stays wet once it's laid (ms).
const DRY: i32 = 520;

impl Sweep {
    pub(super) fn over(&self, now: i32) -> bool {
        now >= self.start + self.ms + DRY
    }
}

impl Particles {
    pub(super) fn ink_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let radius = (e.pos2.x as f64).clamp(0.5, 18.0);
        let on = |world: &World| world.objects.get(&e.target_object_id).map_or((x, y), |o| (o.x, o.y));
        match e.object_type {
            0 => {
                let from = on(world);
                let ms = e.duration.clamp(120, 2000);
                if self.sweeps.len() < 24 {
                    let seed = self.random() as f32 * 40.0;
                    self.sweeps.push(Sweep { from, to: (x, y), half: radius, start: now, ms, seed });
                }
                // flung off its head as it goes
                let (dx, dy) = (x - from.0, y - from.1);
                let len = dx.hypot(dy).max(0.1);
                for i in 0..34 {
                    let t = i as f64 / 34.0;
                    let side = self.pm(radius);
                    let c = if i % 5 == 0 { CYAN } else if i % 7 == 0 { self.pick(&PAINTS) } else { SLICK };
                    let (vx, vy) = (dx / len * 0.006 + self.pm(2.0) / 1000.0, dy / len * 0.006 + self.pm(2.0) / 1000.0);
                    let vz = 0.003 + 0.004 * self.random();
                    let mut p = Particle::new(from.0 + dx * t - dy / len * side, from.1 + dy * t + dx / len * side, 0.3, c, 150.0, 620, Motion::Ballistic { g: GRAVITY })
                        .moving(vx, vy, vz);
                    p.delay = (ms as f64 * t) as i32;
                    self.add(p);
                }
            }
            1 => {
                self.decal(DecalKind::Puddle, x, y, radius * 1.25, BLACK, now, 1300, None);
                self.decal(DecalKind::Ring, x, y, radius * 1.2, CYAN, now, 320, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.8, VIOLET, now + 60, 360, None);
                self.debris(x, y, 26, &[BLACK, SLICK, SLICK, 0x4C5A96, CYAN], 150.0, 4.5, 8.0, 760, 0);
            }
            2 => {
                let (x, y) = on(world);
                self.add(Particle::new(x, y, 1.2, WHITE, 2000.0, 240, Motion::Spark));
                self.add(Particle::new(x, y, 1.2, GOLD, 1300.0, 520, Motion::Spark));
                for (i, r) in [10.0, 7.0, 4.0].into_iter().enumerate() {
                    self.decal(DecalKind::Ring, x, y, r, if i == 1 { WHITE } else { GOLD }, now + 90 * i as i32, 760, None);
                }
                self.decal(DecalKind::Cracks, x, y, 5.0, GOLD, now, 2600, None);
                // the ink blown off him
                self.debris(x, y, 60, &[BLACK, SLICK, SLICK, 0x4C5A96], 180.0, 8.0, 9.0, 1100, 0);
                self.debris(x, y, 24, &PAINTS, 120.0, 6.0, 8.0, 1000, 60);
                // and light turning round him while it lasts
                for i in 0..48 {
                    let mut p = Particle::new(x, y, 0.1 + self.random() * 1.4, if i % 3 == 0 { WHITE } else { GOLD }, 120.0, 1500,
                        Motion::Swirl { id: e.target_object_id, angle: i as f64 * PI / 6.0, speed: 0.05, rad: 1.6 + 0.6 * self.random(), out: 0.0, rise: 0.0016 });
                    p.delay = i * (e.duration.clamp(600, 9000) - 1200).max(1) / 48;
                    p.fade = true;
                    self.add(p);
                }
            }
            3 => {
                self.decal(DecalKind::Ring, x, y, radius * 1.1, WHITE, now, 620, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.75, VIOLET, now + 90, 560, None);
                for i in 0..70 {
                    let (a, d) = (2.0 * PI * self.random(), radius * self.random().sqrt());
                    let c = [WHITE, 0xE4D4FF, VIOLET, BLACK][i % 4];
                    let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, c, 150.0, 700, Motion::Rising { acc: 2.0 });
                    p.delay = (d * 14.0) as i32;
                    p.fade = true;
                    self.add(p);
                }
            }
            4 => {
                self.add(Particle::new(x, y, 1.6, WHITE, 1100.0, 200, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius * 1.4, GOLD, now, 520, None);
                self.decal(DecalKind::Ring, x, y, radius, WHITE, now + 100, 420, None);
                self.debris(x, y, 30, &[BLACK, SLICK, GOLD, WHITE], 130.0, 4.0, 8.0, 900, 0);
            }
            5 => {
                let (x, y) = on(world);
                self.add(Particle::new(x, y, 0.8, WHITE, 1600.0, 200, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, 5.5, GOLD, now, 520, None);
                self.decal(DecalKind::Scorch, x, y, 3.4, 0xFFB02E, now, 1700, None);
                // columns of light where the ring closed
                for i in 0..40 {
                    let a = 2.0 * PI * i as f64 / 20.0;
                    let mut p = Particle::new(x + 3.0 * a.cos(), y + 3.0 * a.sin(), 0.1, if i % 2 == 0 { WHITE } else { GOLD }, 170.0, 640, Motion::Rising { acc: 6.0 });
                    p.delay = i * 5;
                    p.fade = true;
                    self.add(p);
                }
            }
            6 => {
                let ms = e.duration.clamp(300, 4000);
                for i in 0..4 {
                    self.decal(DecalKind::Ring, x, y, radius * 1.6, if i % 2 == 0 { SLICK } else { VIOLET }, now + i * 130, ms, None);
                }
                self.decal(DecalKind::Puddle, x, y, 4.0, BLACK, now, 1500, None);
                self.debris(x, y, 50, &[BLACK, SLICK, 0x4C5A96, CYAN], 170.0, 9.0, 7.0, 1100, 0);
            }
            7 => {
                let c = self.pick(&PAINTS);
                let ms = e.duration.clamp(300, 6000);
                self.decal(DecalKind::Puddle, x, y, radius, c, now, ms, None);
                self.debris(x, y, 5, &[c, WHITE, CYAN], 90.0, 2.2, 4.0, 480, 0);
            }
            _ => {}
        }
    }

    /// The strokes of paint, over the floor and whoever stands in them.
    pub(super) fn draw_sweeps(&self, cam: &Camera, r: &mut Renderer) {
        for s in self.sweeps.iter().filter(|s| self.now >= s.start) {
            let age = (self.now - s.start) as f64;
            // its head races out easing in to a stop; once there, it dries from its tail
            let t = (age / s.ms as f64).clamp(0.0, 1.0);
            let head = 1.0 - (1.0 - t).powi(2);
            let dry = ((age - s.ms as f64 * 0.7) / DRY as f64).clamp(0.0, 1.0);
            let tail = dry * dry * head;
            let (dx, dy) = (s.to.0 - s.from.0, s.to.1 - s.from.1);
            let len = dx.hypot(dy).max(0.1);
            let (nx, ny) = (-dy / len, dx / len);
            let fade = (1.0 - dry * 0.75) as f32;
            const LANES: i32 = 11;
            const STEPS: i32 = 14;
            for lane in 0..LANES {
                let v = (lane as f64 + 0.5) / LANES as f64 * 2.0 - 1.0;
                // each bristle its own length: the outer ones fall behind, some run dry early
                let own = ((s.seed + lane as f32 * 1.7).sin() * 0.5 + 0.5) as f64;
                let end = head - (0.10 * v * v + 0.035 * own) * head;
                let begin = tail + 0.06 * own * (1.0 - tail);
                if end <= begin {
                    continue;
                }
                let color = match lane {
                    2 | 7 => CYAN,
                    4 => VIOLET,
                    9 => PAINTS[(s.seed as usize) % 4],
                    _ if lane % 2 == 0 => BLACK,
                    _ => SLICK,
                };
                let bright = matches!(lane, 2 | 4 | 7 | 9);
                let wide = s.half / LANES as f64 * if bright { 0.42 } else { 1.35 };
                let point = |u: f64, side: f64| {
                    let sway = (u * len * 0.8 + s.seed as f64 + lane as f64).sin() * 0.07;
                    let off = v * s.half + sway + side;
                    cam.to_screen(s.from.0 + dx * u + nx * off, s.from.1 + dy * u + ny * off, 0.06)
                };
                for k in 0..STEPS {
                    let (a, b) = (begin + (end - begin) * k as f64 / STEPS as f64, begin + (end - begin) * (k + 1) as f64 / STEPS as f64);
                    // tapering at both ends
                    let taper = |u: f64| ((end - u) * len / 1.2).clamp(0.12, 1.0) * ((u - begin) * len / 1.6).clamp(0.25, 1.0);
                    let (wa, wb) = (wide * taper(a), wide * taper(b));
                    let p = [point(a, -wa), point(b, -wb), point(b, wb), point(a, wa)];
                    let tint = Tint::color(color, fade * if bright { 0.9 } else { 0.94 });
                    r.triangle(r.white(), [p[0], p[1], p[2]], [[0.5, 0.5]; 3], tint);
                    r.triangle(r.white(), [p[0], p[2], p[3]], [[0.5, 0.5]; 3], tint);
                }
            }
        }
    }

    /// Nocthul: ink running off him to the floor, colour drifting out of the broken frame behind
    /// him; in the Negative the ink runs up, and white.
    pub(super) fn nocthul_aura(&mut self, id: i32, x: f64, y: f64, negative: bool, fury: f64, now: i32, dt: i32) {
        let k = dt as f64 / 1000.0;
        let due = |p: &mut Self, rate: f64| usize::from(p.random() < rate * k);
        for _ in 0..due(self, 16.0 + 20.0 * fury) {
            let c = if negative { self.pick(&[WHITE, 0xE4D4FF, VIOLET]) } else { self.pick(&[BLACK, SLICK, SLICK, 0x4C5A96, CYAN]) };
            let (px, z) = (x + self.pm(1.3), if negative { 0.1 } else { 1.2 + 1.6 * self.random() });
            let mut p = Particle::new(px, y + self.pm(0.3), z, c, 110.0, 620, if negative { Motion::Rising { acc: 3.0 } } else { Motion::Ballistic { g: GRAVITY * 0.7 } });
            p.fade = true;
            self.add(p);
        }
        for _ in 0..due(self, 7.0 + 9.0 * fury) {
            let c = self.pick(&PAINTS);
            let a = 2.0 * PI * self.random();
            let mut p = Particle::new(x, y, 1.8 + 1.8 * self.random(), c, 85.0, 1100, Motion::Swirl { id, angle: a, speed: 0.06, rad: 1.7 + 0.7 * self.random(), out: 0.0, rise: 0.0005 });
            p.fade = true;
            self.add(p);
        }
        // a ripple out over the canvas from where he stands
        let every = (1500.0 - 700.0 * fury) as i32;
        if now / every != (now - dt) / every {
            self.decal(DecalKind::Ring, x, y, 2.6, if negative { VIOLET } else { SLICK }, now, 900, None);
        }
    }

    /// An unfinished portrait: ink dripping from it as it nears done (`stage` 0 to 2), light rising
    /// off it once wiped (3).
    pub(super) fn portrait_aura(&mut self, x: f64, y: f64, stage: i32, dt: i32) {
        let rate = [2.0, 7.0, 16.0, 26.0][stage.clamp(0, 3) as usize];
        if self.random() >= rate * dt as f64 / 1000.0 {
            return;
        }
        let px = x + self.pm(1.2);
        let mut p = if stage == 3 {
            let c = self.pick(&[WHITE, GOLD]);
            Particle::new(px, y, 0.6 + self.random() * 1.6, c, 110.0, 700, Motion::Rising { acc: 3.0 })
        } else {
            let c = self.pick(&[BLACK, SLICK, 0x4C5A96]);
            Particle::new(px, y + 0.05, 0.7, c, 110.0, 420, Motion::Ballistic { g: GRAVITY * 0.7 })
        };
        p.fade = true;
        self.add(p);
    }
}
