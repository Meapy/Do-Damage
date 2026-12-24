//! The Stormspire, the Crucible's sixth floor (the server's `Stormspire.cs`, `Stormspire.Fx`), and
//! Tavrex's Conductor. `ShowEffect` 41 look 132 (`relic::look::STORM`), `object_type` the kind:
//!
//! - 0, one of Tavrex's bolts striking pos1: a thick stroke out of the sky with branches, a flash,
//!   the floor scorched and cracked with light over pos2.x tiles, sparks thrown out;
//! - 1, a storm rod charged (the target): light climbing it, rings running in;
//! - 2, the rods' discharge into the champion (the target): bolts from every side, a great flash;
//! - 3, a Conductor's rod standing at pos1 for `duration` ms: an aura, its own drawing (`relic.rs`
//!   auras, `conductor`), ended by the same with a duration of 1;
//! - 4, its burst: arcs out to pos2.x tiles;
//! - 5, lightning from the target to pos1 (a bolt arcing on, a rod's discharge).
//!
//! Every frame a charged rod near us crackles (`rod_aura`, from `champion_auras`).

use super::relic::{DecalKind, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

/// A stroke of lightning.
pub(super) struct Bolt {
    from: (f64, f64, f64),
    to: (f64, f64, f64),
    color: u32,
    /// Its body, in tenths of a tile.
    width: f64,
    pub(super) start: i32,
    pub(super) ms: i32,
    seed: u32,
    forks: u8,
}

/// Numbers from a seed, the same each frame.
struct Dice(u32);

impl Dice {
    /// 0 to 1.
    fn next(&mut self) -> f32 {
        self.0 ^= self.0 << 13;
        self.0 ^= self.0 >> 17;
        self.0 ^= self.0 << 5;
        (self.0 >> 8) as f32 / (1u32 << 24) as f32
    }
}

/// A jagged way from `a` to `b` (halved again and again, each middle knocked aside).
fn crooked(a: [f32; 2], b: [f32; 2], tile: f32, dice: &mut Dice) -> Vec<[f32; 2]> {
    let mut path = vec![a, b];
    let mut off = (b[0] - a[0]).hypot(b[1] - a[1]) * 0.13;
    while path.len() < 65 && off > tile * 0.025 {
        let mut next = Vec::with_capacity(path.len() * 2);
        for w in path.windows(2) {
            let (dx, dy) = (w[1][0] - w[0][0], w[1][1] - w[0][1]);
            let len = dx.hypot(dy).max(0.001);
            let (t, k) = (0.38 + 0.24 * dice.next(), (dice.next() - 0.5) * 2.0 * off / len);
            next.push(w[0]);
            next.push([w[0][0] + dx * t - dy * k, w[0][1] + dy * t + dx * k]);
        }
        next.push(b);
        path = next;
        off *= 0.54;
    }
    path
}

fn stroke(r: &mut Renderer, path: &[[f32; 2]], width: f32, color: u32, bright: f32) {
    let n = path.len().max(2) - 1;
    for (wide, c, alpha) in [(5.0, color, 0.10), (3.0, color, 0.2), (1.5, color, 0.85), (0.65, WHITE, 1.0)] {
        for (i, w) in path.windows(2).enumerate() {
            // thinner toward its end
            let half = width * wide * 0.5 * (1.0 - 0.45 * i as f32 / n as f32);
            let (dx, dy) = (w[1][0] - w[0][0], w[1][1] - w[0][1]);
            let len = dx.hypot(dy).max(0.001);
            let (nx, ny, ex, ey) = (-dy / len * half, dx / len * half, dx / len * half * 0.35, dy / len * half * 0.35);
            let p = [
                [w[0][0] + nx - ex, w[0][1] + ny - ey], [w[1][0] + nx + ex, w[1][1] + ny + ey],
                [w[1][0] - nx + ex, w[1][1] - ny + ey], [w[0][0] - nx - ex, w[0][1] - ny - ey],
            ];
            let tint = Tint::color(c, alpha * bright);
            r.triangle(r.white(), [p[0], p[1], p[2]], [[0.5, 0.5]; 3], tint);
            r.triangle(r.white(), [p[0], p[2], p[3]], [[0.5, 0.5]; 3], tint);
        }
    }
}

const WHITE: u32 = 0xFFFFFF;
const GOLD: u32 = 0xFFE45A;
const PALE: u32 = 0xC8B4FF;
const VIOLET: u32 = 0x8A6CFF;

impl Particles {
    pub(super) fn storm_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let radius = (e.pos2.x as f64).clamp(0.5, 10.0);
        match e.object_type {
            0 => self.storm_strike(x, y, radius, now),
            1 => {
                self.add(Particle::new(x, y, 1.6, WHITE, 700.0, 160, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, 1.8, GOLD, now, 380, None);
                self.decal(DecalKind::Ring, x, y, 1.0, WHITE, now + 90, 300, None);
                for i in 0..16 {
                    let mut p = Particle::new(x, y, 0.1, if i % 2 == 0 { GOLD } else { PALE }, 110.0, 520,
                        Motion::Swirl { id: e.target_object_id, angle: i as f64 * PI / 4.0, speed: 0.4, rad: 0.7, out: 0.0, rise: 0.005 });
                    p.delay = i * 14;
                    p.fade = true;
                    self.add(p);
                }
            }
            2 => {
                let (x, y) = world.objects.get(&e.target_object_id).map_or((x, y), |o| (o.x, o.y));
                for i in 0..5 {
                    let a = 2.0 * PI * i as f64 / 5.0;
                    self.storm_bolt(x + 0.7 * a.cos(), y + 0.7 * a.sin(), if i % 2 == 0 { GOLD } else { VIOLET }, 1.5);
                }
                self.add(Particle::new(x, y, 1.0, WHITE, 1700.0, 190, Motion::Spark));
                self.add(Particle::new(x, y, 1.0, GOLD, 1100.0, 420, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, 7.0, GOLD, now, 620, None);
                self.decal(DecalKind::Ring, x, y, 4.0, WHITE, now + 110, 460, None);
                self.decal(DecalKind::Cracks, x, y, 4.0, GOLD, now, 2200, None);
                self.debris(x, y, 46, &[WHITE, GOLD, PALE, 0xDC7E3A], 130.0, 8.0, 7.0, 900, 0);
            }
            3 => self.conductor(e.target_object_id, x, y, e.duration, now),
            4 => {
                self.add(Particle::new(x, y, 1.0, WHITE, 900.0, 150, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius, GOLD, now, 380, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.6, VIOLET, now + 80, 340, None);
                for i in 0..7 {
                    let a = 2.0 * PI * (i as f64 + self.random() * 0.6) / 7.0;
                    self.storm_arc((x, y, 1.2), (x + radius * a.cos(), y + radius * a.sin(), 0.2), i * 16);
                }
            }
            5 => {
                let from = world.objects.get(&e.target_object_id).map_or((x, y), |o| (o.x, o.y));
                self.bolt((from.0, from.1, 1.7), (x, y, 1.0), GOLD, 1.6, 420, 0, 3);
                self.bolt((from.0, from.1, 1.7), (x, y, 1.4), VIOLET, 1.0, 300, 70, 2);
            }
            _ => {}
        }
    }

    /// Lightning from one point (x, y and how high) to another: a stroke `width` tenths of a tile
    /// thick for `ms`, starting `delay` from now.
    #[allow(clippy::too_many_arguments)]
    fn bolt(&mut self, from: (f64, f64, f64), to: (f64, f64, f64), color: u32, width: f64, ms: i32, delay: i32, forks: u8) {
        if self.bolts.len() < 160 {
            let seed = (self.random() * 1e9) as u32;
            self.bolts.push(Bolt { from, to, color, width, start: self.now + delay, ms, seed, forks });
        }
    }

    /// Crooked lightning along the floor or down to it.
    fn storm_arc(&mut self, from: (f64, f64, f64), to: (f64, f64, f64), delay: i32) {
        self.bolt(from, to, VIOLET, 0.55, 210, delay, 1);
    }

    /// A stroke out of the sky onto (x, y), `k` as thick as most.
    pub(super) fn storm_bolt(&mut self, x: f64, y: f64, color: u32, k: f64) {
        let (dx, dy) = (self.pm(2.2), self.pm(2.2));
        self.bolt((x + dx, y + dy, 9.0), (x, y, 0.05), color, 1.5 * k, 340, 0, 5);
    }

    /// The lightning, over everything in the world. Each stroke jumps to a new path a few times in
    /// its life, brightest as it strikes; a wide glow of its colour, its body, and a white core.
    pub fn draw_bolts(&self, cam: &Camera, r: &mut Renderer) {
        self.draw_sweeps(cam, r);
        self.draw_bites(cam, r);
        self.draw_table(cam, r);
        self.draw_top(cam, r);
        for b in self.bolts.iter().filter(|b| self.now >= b.start) {
            let age = (self.now - b.start) as f64 / b.ms as f64;
            let (a, z) = (cam.to_screen(b.from.0, b.from.1, b.from.2), cam.to_screen(b.to.0, b.to.1, b.to.2));
            let tile = {
                let (o, e) = (cam.to_screen(b.to.0, b.to.1, 0.0), cam.to_screen(b.to.0 + 1.0, b.to.1, 0.0));
                (e[0] - o[0]).hypot(e[1] - o[1])
            };
            let mut dice = Dice(b.seed ^ ((self.now - b.start) / 65) as u32 ^ 0x9E37_79B9);
            // it flickers as it dies
            let bright = ((1.0 - age).powf(0.7) * if age > 0.35 { 0.55 + 0.45 * dice.next() as f64 } else { 1.0 }) as f32;
            let width = b.width as f32 * tile * 0.1;
            let path = crooked(a, z, tile, &mut dice);
            for _ in 0..b.forks {
                // a fork: off the stroke part way down, on past it and out to a side
                let at = path[(path.len() as f32 * (0.12 + 0.7 * dice.next())) as usize % path.len()];
                let (dx, dy) = (z[0] - a[0], z[1] - a[1]);
                let (k, side) = (0.12 + 0.2 * dice.next(), (dice.next() - 0.5) * 0.55);
                let end = [at[0] + dx * k - dy * side, at[1] + dy * k + dx * side];
                let fork = crooked(at, end, tile, &mut dice);
                stroke(r, &fork, width * 0.5, b.color, bright * 0.75);
            }
            stroke(r, &path, width, b.color, bright);
        }
    }

    fn storm_strike(&mut self, x: f64, y: f64, radius: f64, now: i32) {
        self.storm_bolt(x, y, GOLD, 2.0);
        self.storm_bolt(x, y, VIOLET, 1.3);
        self.add(Particle::new(x, y, 0.5, WHITE, 1300.0, 150, Motion::Spark));
        self.add(Particle::new(x, y, 0.4, VIOLET, 900.0, 380, Motion::Spark));
        self.decal(DecalKind::Ring, x, y, radius * 1.3, WHITE, now, 300, None);
        self.decal(DecalKind::Ring, x, y, radius, VIOLET, now + 70, 420, None);
        self.decal(DecalKind::Scorch, x, y, radius * 0.7, 0x2A1846, now, 1800, None);
        self.decal(DecalKind::Cracks, x, y, radius * 0.95, GOLD, now, 1200, None);
        self.debris(x, y, 22, &[WHITE, GOLD, PALE], 100.0, 6.0, 5.0, 700, 0);
        // and the current running away over the floor
        for i in 0..5 {
            let a = 2.0 * PI * (i as f64 + self.random() * 0.7) / 5.0;
            let d = radius * (0.9 + 0.5 * self.random());
            self.storm_arc((x, y, 0.3), (x + d * a.cos(), y + d * a.sin(), 0.1), 40);
        }
        self.puffs(x, y, 5, &[0x4A4680, 0x625A98], 200.0, 0.9, 1.2, 900, 90);
    }

    /// The Conductor's rod: a standing spire of light with a spark circling it, for `ms` (1: gone).
    fn conductor(&mut self, owner: i32, x: f64, y: f64, ms: i32, now: i32) {
        self.conductors.retain(|c| c.0 != owner);
        if ms > 1 && self.conductors.len() < 12 {
            self.storm_bolt(x, y, GOLD, 1.2);
            self.decal(DecalKind::Ring, x, y, 1.2, GOLD, now, 320, None);
            self.conductors.push((owner, x, y, now + ms));
        }
    }

    /// Every frame: the Conductors standing.
    pub(super) fn conductor_auras(&mut self, now: i32, dt: i32) {
        self.conductors.retain(|c| now < c.3);
        for (_, x, y, _) in self.conductors.clone() {
            // the rod itself: a column of light, copper at its foot, a glass heart at its head
            if now / 40 != (now - dt) / 40 {
                for k in 0..9 {
                    let z = k as f64 * 0.19;
                    let c = if k < 3 { 0xDC7E3A } else if k == 8 { WHITE } else { GOLD };
                    self.add(Particle::new(x, y, z, c, if k == 8 { 230.0 } else { 130.0 }, 90, Motion::Spark));
                }
            }
            if now / 260 != (now - dt) / 260 {
                let a = 2.0 * PI * self.random();
                self.storm_arc((x, y, 1.5), (x + 1.1 * a.cos(), y + 1.1 * a.sin(), 0.1), 0);
                self.decal(DecalKind::Ring, x, y, 0.9, VIOLET, now, 260, None);
            }
        }
    }

    /// A charged storm rod: sparks spat off its head, now and then an arc to the floor.
    pub(super) fn rod_aura(&mut self, x: f64, y: f64, now: i32, dt: i32) {
        if self.random() < 0.02 * dt as f64 {
            let c = self.pick(&[WHITE, GOLD, PALE]);
            let (vx, vy) = (self.pm(2.0) / 1000.0, self.pm(2.0) / 1000.0);
            self.add(Particle::new(x, y, 1.9, c, 90.0, 420, Motion::Ballistic { g: GRAVITY * 0.6 }).moving(vx, vy, 0.002));
        }
        if now / 340 != (now - dt) / 340 {
            let a = 2.0 * PI * self.random();
            self.storm_arc((x, y, 1.8), (x + 1.3 * a.cos(), y + 1.3 * a.sin(), 0.05), 0);
            self.decal(DecalKind::Ring, x, y, 1.1, GOLD, now, 330, None);
        }
    }

    /// Tavrex: the storm he carries. Sparks off his drums, a hawk's height up, rain blown round him
    /// as he's hurt; Overcharged, thundercloud rolling off him and lightning walking the floor.
    pub(super) fn tavrex_aura(&mut self, id: i32, x: f64, y: f64, over: bool, fury: f64, now: i32, dt: i32) {
        let k = dt as f64 / 1000.0;
        let due = |p: &mut Self, rate: f64| usize::from(p.random() < rate * k);
        for _ in 0..due(self, if over { 40.0 } else { 16.0 }) {
            // round the arc of the drums behind him
            let a = PI * self.random();
            let c = self.pick(&[WHITE, GOLD, PALE, VIOLET]);
            let (vx, vz) = (self.pm(1.4) / 1000.0, 0.001 + 0.002 * self.random());
            self.add(Particle::new(x + 2.1 * a.cos(), y, 2.4 + 2.1 * a.sin(), c, 85.0, 380, Motion::Ballistic { g: GRAVITY * 0.5 }).moving(vx, 0.0, vz));
        }
        for _ in 0..due(self, 10.0 + 26.0 * fury) {
            let a = 2.0 * PI * self.random();
            let c = self.pick(&[PALE, VIOLET, 0x6A80C8]);
            let mut p = Particle::new(x, y, 0.2 + self.random() * 2.0, c, 70.0, 700, Motion::Swirl { id, angle: a, speed: 0.2, rad: 1.8 + self.random(), out: 0.0, rise: 0.0004 });
            p.fade = true;
            self.add(p);
        }
        if over {
            for _ in 0..due(self, 14.0) {
                let (px, py) = (x + self.pm(1.6), y + self.pm(0.6));
                self.puffs(px, py, 1, &[0x3E3868, 0x625A98, 0x948CC8], 330.0, 1.1, 0.4, 900, 0);
            }
        }
        // his own small lightning, oftener as he's hurt
        let every = (1500.0 - 1000.0 * fury) as i32;
        if now / every != (now - dt) / every {
            let a = 2.0 * PI * self.random();
            let d = 2.0 + 1.6 * self.random();
            self.storm_arc((x, y, 2.6), (x + d * a.cos(), y + d * a.sin(), 0.05), 0);
        }
    }
}
