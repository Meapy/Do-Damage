//! The Wyrmcoil, the Crucible's eighth floor (the server's `Wyrmcoil.cs`), and Ouroveth's Fang.
//! `ShowEffect` 41 look 134 (`relic::look::WYRM`), `object_type` the kind:
//!
//! - 0, a length of him bursting at pos1: scales and plumes thrown off, and light if a slice of
//!   the floor was in it;
//! - 1, his jaws shutting over pos2.x tiles of floor at pos1, coming in along `duration` / 1000
//!   radians: two rows of fangs meeting, the stone thrown up;
//! - 2, his head driven into the floor at pos1, stuck there `duration` ms;
//! - 3, his heart's beat (the target): a wave of it through the flesh;
//! - 4, his coil closing on pos1 over pos2.x tiles;
//! - 5, an artery bursting at pos1, or the heart it fed stopping;
//! - 6, the wyrmling (the target) grown a length longer.
//!
//! Every frame wind and plumes come off his head, light off a length with floor in it, and blood
//! off his heart (`wyrm_aura`, `coil_aura`). What of him bends is drawn by `view.rs` (`<Heading>`).

use super::relic::{DecalKind, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

const WHITE: u32 = 0xFFFFFF;
const JADE: u32 = 0x24A68E;
const MINT: u32 = 0x9FF4D8;
const GOLD: u32 = 0xFFD23A;
const PLUME: u32 = 0xEE4C42;
const WINE: u32 = 0x92265E;
const STONE: u32 = 0xCCB898;
const BLOOD: u32 = 0xD04658;
const DARK: u32 = 0x2A0616;
const IVORY: u32 = 0xF4E8C8;

/// His jaws shutting on the floor.
pub(super) struct Bite {
    x: f64,
    y: f64,
    radius: f64,
    angle: f64,
    start: i32,
}

/// How long they take to shut, and to be gone after (ms).
const SHUT: i32 = 170;
const GONE: i32 = 620;

impl Bite {
    pub(super) fn over(&self, now: i32) -> bool {
        now >= self.start + GONE
    }
}

impl Particles {
    pub(super) fn wyrm_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let radius = (e.pos2.x as f64).clamp(0.5, 18.0);
        let on = |world: &World| world.objects.get(&e.target_object_id).map_or((x, y), |o| (o.x, o.y));
        match e.object_type {
            0 => {
                let lit = (e.color >> 8) & 0xFF > 0x90;
                self.add(Particle::new(x, y, 0.8, if lit { WHITE } else { MINT }, 1100.0, 200, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius * 1.3, if lit { GOLD } else { PLUME }, now, 460, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.8, WHITE, now + 70, 340, None);
                self.debris(x, y, 26, &[JADE, MINT, 0x0E5C54, GOLD], 140.0, 5.5, 8.0, 900, 0);
                self.debris(x, y, 16, &[PLUME, WINE, 0xFFB0A0], 120.0, 3.6, 9.0, 1300, 30);
                if lit {
                    // the floor going back where it was
                    for i in 0..26 {
                        let a = 2.0 * PI * i as f64 / 13.0;
                        let mut p = Particle::new(x + 0.9 * a.cos(), y + 0.9 * a.sin(), 0.4, if i % 2 == 0 { GOLD } else { WHITE }, 140.0, 900, Motion::Rising { acc: 5.0 });
                        p.delay = i * 9;
                        p.fade = true;
                        self.add(p);
                    }
                }
            }
            1 => {
                if self.bites.len() < 16 {
                    self.bites.push(Bite { x, y, radius, angle: e.duration as f64 / 1000.0, start: now });
                }
                self.decal(DecalKind::Ring, x, y, radius * 1.2, MINT, now + SHUT, 420, None);
                let n = (radius * 7.0) as usize;
                self.debris(x, y, n, &[STONE, 0x6A5A5C, 0xF0E2C0, JADE], 170.0, radius * 1.1, 8.0, 1000, SHUT);
            }
            2 => {
                self.add(Particle::new(x, y, 0.6, WHITE, 1500.0, 220, Motion::Spark));
                self.decal(DecalKind::Cracks, x, y, 5.5, GOLD, now, e.duration.clamp(800, 8000), None);
                self.decal(DecalKind::Ring, x, y, 6.5, STONE, now, 560, None);
                self.decal(DecalKind::Ring, x, y, 4.0, GOLD, now + 90, 460, None);
                self.debris(x, y, 60, &[STONE, 0x6A5A5C, 0xF0E2C0, GOLD], 200.0, 8.0, 10.0, 1200, 0);
                // seeing stars
                let ms = e.duration.clamp(800, 8000);
                for i in 0..30 {
                    let mut p = Particle::new(x, y, 2.4, if i % 3 == 0 { WHITE } else { GOLD }, 150.0, 1300, Motion::Swirl { id: e.target_object_id, angle: i as f64 * PI / 2.5, speed: 0.07, rad: 1.5, out: 0.0, rise: 0.0 });
                    p.delay = i * (ms - 1200).max(1) / 30;
                    p.fade = true;
                    self.add(p);
                }
            }
            3 => {
                let (x, y) = on(world);
                self.decal(DecalKind::Ring, x, y, radius, BLOOD, now, 900, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.6, 0xFF8F86, now + 130, 700, None);
                self.debris(x, y, 14, &[BLOOD, 0xFF8F86, WINE], 120.0, 4.0, 6.0, 700, 0);
            }
            4 => {
                self.add(Particle::new(x, y, 0.4, WHITE, 1800.0, 220, Motion::Spark));
                self.decal(DecalKind::Cracks, x, y, radius, PLUME, now, 2200, None);
                self.decal(DecalKind::Ring, x, y, radius * 1.2, PLUME, now, 520, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.8, WHITE, now + 60, 420, None);
                // dust driven in from all round
                for i in 0..64 {
                    let a = 2.0 * PI * i as f64 / 64.0;
                    let c = [STONE, JADE, 0xF0E2C0, MINT][i % 4];
                    let v = -radius / 480.0;
                    self.add(Particle::new(x + radius * a.cos(), y + radius * a.sin(), 0.3, c, 190.0, 460, Motion::Plain).moving(v * a.cos(), v * a.sin(), 0.001));
                }
            }
            5 => {
                self.add(Particle::new(x, y, 1.4, MINT, 1200.0, 220, Motion::Spark));
                self.decal(DecalKind::Puddle, x, y, radius, 0x147084, now, 2600, None);
                self.decal(DecalKind::Ring, x, y, radius * 1.4, 0x7AF4DC, now, 520, None);
                self.debris(x, y, 40, &[0x26B4B0, 0x7AF4DC, 0xEAFFF8, BLOOD], 150.0, 5.0, 10.0, 1100, 0);
            }
            6 => {
                let (x, y) = on(world);
                self.decal(DecalKind::Ring, x, y, radius, MINT, now, 420, None);
                for i in 0..12 {
                    let a = 2.0 * PI * i as f64 / 12.0;
                    let mut p = Particle::new(x + 0.5 * a.cos(), y + 0.5 * a.sin(), 0.3, if i % 3 == 0 { GOLD } else { MINT }, 90.0, 620, Motion::Rising { acc: 4.0 });
                    p.fade = true;
                    self.add(p);
                }
            }
            _ => {}
        }
    }

    /// The bites: two rows of fangs over the floor, meeting along the line he came in by.
    pub(super) fn draw_bites(&self, cam: &Camera, r: &mut Renderer) {
        for b in self.bites.iter().filter(|b| self.now >= b.start) {
            let age = self.now - b.start;
            let t = (age as f64 / SHUT as f64).clamp(0.0, 1.0);
            let open = 1.0 - t * t * t;
            let fade = (1.0 - (age - SHUT) as f32 / (GONE - SHUT) as f32).clamp(0.0, 1.0).sqrt();
            let (ux, uy) = (b.angle.cos(), b.angle.sin());
            let at = |along: f64, across: f64| cam.to_screen(b.x + ux * along - uy * across, b.y + uy * along + ux * across, 0.5);
            let mut tri = |p: [[f32; 2]; 3], c: u32, a: f32| r.triangle(r.white(), p, [[0.5, 0.5]; 3], Tint::color(c, a * fade));
            const TEETH: i32 = 7;
            for side in [-1.0, 1.0] {
                for k in 0..TEETH {
                    let u = (k as f64 + 0.5) / TEETH as f64 * 2.0 - 1.0;
                    let half = b.radius / TEETH as f64;
                    let mid = u * b.radius;
                    // the gum's curve, wide open to nearly shut
                    let gum = |u: f64| side * b.radius * ((1.0 - u * u).max(0.0).sqrt() * (0.42 + 0.75 * open) + 0.1);
                    let long = b.radius * if k % 3 == 0 { 0.72 } else { 0.5 };
                    let (g0, g1) = (gum(u - 1.0 / TEETH as f64), gum(u + 1.0 / TEETH as f64));
                    let (p0, p1) = (at(mid - half, g0), at(mid + half, g1));
                    let tip = at(mid, gum(u) - side * long);
                    // its dark edge, itself, and its lit side
                    let (o0, o1) = (at(mid - half * 1.18, g0 + side * 0.14), at(mid + half * 1.18, g1 + side * 0.14));
                    tri([o0, o1, at(mid, gum(u) - side * (long + 0.28))], DARK, 0.95);
                    tri([p0, p1, tip], 0xC8A878, 1.0);
                    tri([p0, at(mid + half * 0.25, gum(u)), tip], IVORY, 1.0);
                    tri([at(mid - half * 0.7, g0), at(mid - half * 0.2, gum(u)), at(mid - half * 0.05, gum(u) - side * long * 0.8)], WHITE, 0.9);
                }
            }
        }
    }

    /// Ouroveth's head: the wind he makes, streaming back off it, and a plume shed now and then; his
    /// heart (`form` 1), blood thrown off it and the light in it going up.
    pub(super) fn wyrm_aura(&mut self, x: f64, y: f64, form: i32, heading: f64, fury: f64, dt: i32) {
        let k = dt as f64 / 1000.0;
        let due = |p: &mut Self, rate: f64| {
            let n = rate * k;
            n.floor() as usize + usize::from(p.random() < n - n.floor())
        };
        if form == 1 {
            for _ in 0..due(self, 20.0 + 26.0 * fury) {
                let c = self.pick(&[BLOOD, 0xFF8F86, WINE, 0x26B4B0]);
                let a = 2.0 * PI * self.random();
                let mut p = Particle::new(x + 1.6 * a.cos(), y + 0.5 * a.sin(), 0.4 + 3.0 * self.random(), c, 120.0, 760, Motion::Ballistic { g: GRAVITY * 0.6 })
                    .moving(a.cos() * 0.002, a.sin() * 0.002, 0.002);
                p.fade = true;
                self.add(p);
            }
            return;
        }
        for _ in 0..due(self, 26.0 + 20.0 * fury) {
            let side = self.pm(1.7);
            let (px, py) = (x - heading.sin() * side - heading.cos() * 0.4, y + heading.cos() * side - heading.sin() * 0.4);
            let c = self.pick(&[WHITE, 0x9AEAFF, 0x3CB4E4, MINT]);
            let mut p = Particle::new(px, py, 0.9 + 0.5 * self.random(), c, 80.0, 420, Motion::Plain).moving(-heading.cos() * 0.005, -heading.sin() * 0.005, 0.0);
            p.fade = true;
            self.add(p);
        }
        for _ in 0..due(self, 4.0 + 6.0 * fury) {
            let c = self.pick(&[PLUME, WINE, GOLD]);
            let p = Particle::new(x + self.pm(1.2), y + self.pm(1.2), 1.2, c, 110.0, 1200, Motion::Ballistic { g: GRAVITY * 0.18 })
                .moving(self.pm(1.4) / 1000.0, self.pm(1.4) / 1000.0, 0.001);
            self.add(p);
        }
    }

    /// A length of him with a slice of the floor in it: its light getting out.
    pub(super) fn coil_aura(&mut self, x: f64, y: f64, dt: i32) {
        if self.random() >= 13.0 * dt as f64 / 1000.0 {
            return;
        }
        let c = self.pick(&[GOLD, 0xFF9A2A, WHITE]);
        let mut p = Particle::new(x + self.pm(1.1), y + self.pm(0.9), 0.9, c, 105.0, 720, Motion::Rising { acc: 3.0 });
        p.fade = true;
        self.add(p);
    }
}
