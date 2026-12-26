//! The Summit, the Crucible's tenth floor (the server's `Summit.cs`), and the First Climber's Band.
//! `ShowEffect` 41 look 136 (`relic::look::SUMMIT`), `object_type` the kind (angles are `source_id`
//! in thousandths of a radian):
//!
//! - 0, a craft called over the target's head for `duration` ms, `source_id` which (`CRAFTS`);
//! - 1, a lane from pos1, pos2.x tiles long, about to be struck in `duration` ms: `source_id` % 10,000
//!   its angle and the rest its half width in tenths of a tile;
//! - 2, the target dashing to pos1 in `duration` ms;
//! - 3, the target gone in smoke at pos1 for `duration` ms;
//! - 4, a cut from pos1 along pos2.x tiles;
//! - 5, the target thrown off balance (or struck by what was his) for `duration` ms;
//! - 6, an arrow storm down a lane from pos1, pos2.x tiles long, there in `duration` ms;
//! - 7, a spell bursting over pos2.x tiles;
//! - 8, a prayer within pos2.x tiles of the target for `duration` ms (0: broken);
//! - 9, a light to stand in at pos1, pos2.x tiles out, for `duration` ms;
//! - 10, the prayer answered;
//! - 11, a memory rising (or going) at pos1;
//! - 12, a light taken at pos1, flying to the target;
//! - 13, `source_id` steps of the climb round the target for `duration` ms, pos2.x 1 as the last is reached;
//! - 14, noon: the sun down over pos2.x tiles at pos1;
//! - 15, a shockwave of its colour at pos1.

use super::relic::{DecalKind, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

const WHITE: u32 = 0xFFFFFF;
const DAWN: u32 = 0xFFB04A;
const GOLD: u32 = 0xFFE07A;
const FLAME: [u32; 4] = [0xFFF4C0, 0xFFC84A, 0xFF8A2C, 0xD8501C];
const ECHO: [u32; 3] = [0x7CC4FF, 0xC8ECFF, 0x3C78E0];
const SMOKE: [u32; 3] = [0x1C1020, 0x3A2038, 0x5C2C48];
/// Each craft's colour: blade, bow, arcane, shadow, faith (the server's `Craft`).
const CRAFTS: [u32; 5] = [0x6CB4FF, 0x5CE07C, 0xB07CFF, 0xFF4A6C, 0xFFD860];

/// A shape on the floor or in the air for a while.
struct Shape {
    kind: Kind,
    x: f64,
    y: f64,
    /// How long it is, or how far out.
    out: f64,
    angle: f64,
    half: f64,
    color: u32,
    start: i32,
    ms: i32,
    /// Whoever it goes with.
    follow: Option<i32>,
}

#[derive(Clone, Copy, PartialEq)]
enum Kind {
    Lane,
    Cut,
    Arrows,
    Streak,
    Prayer,
    Haven,
    /// Stars going round a dazed head.
    Dazed,
    /// Rays turning behind a called craft.
    Called,
    /// The steps climbed, `half` of them, as lights round their climber.
    Steps,
    /// Light coming straight down.
    Noon,
}

#[derive(Default)]
pub(super) struct Top {
    shapes: Vec<Shape>,
    /// Whoever is gone in smoke: from when, until when.
    gone: Vec<(i32, i32, i32)>,
}

/// Triangles in the world, on the floor or at a height.
struct Pen<'a> {
    cam: &'a Camera,
    r: &'a mut Renderer,
    x: f64,
    y: f64,
    z: f64,
    cos: f64,
    sin: f64,
}

impl Pen<'_> {
    /// `u` along the shape's angle, `v` to its side.
    fn at(&self, u: f64, v: f64) -> [f32; 2] {
        self.cam.to_screen(self.x + u * self.cos - v * self.sin, self.y + u * self.sin + v * self.cos, self.z)
    }

    fn quad(&mut self, p: [(f64, f64); 4], c: u32, a: f32) {
        let q = p.map(|(u, v)| self.at(u, v));
        let (white, tint) = (self.r.white(), Tint::color(c, a));
        self.r.triangle(white, [q[0], q[1], q[2]], [[0.5, 0.5]; 3], tint);
        self.r.triangle(white, [q[0], q[2], q[3]], [[0.5, 0.5]; 3], tint);
    }

    fn band(&mut self, u0: f64, u1: f64, v0: f64, v1: f64, c: u32, a: f32) {
        self.quad([(u0, v0), (u1, v0), (u1, v1), (u0, v1)], c, a);
    }

    fn tri(&mut self, p: [(f64, f64); 3], c: u32, a: f32) {
        let q = p.map(|(u, v)| self.at(u, v));
        let white = self.r.white();
        self.r.triangle(white, q, [[0.5, 0.5]; 3], Tint::color(c, a));
    }

    /// A ring (or, with `inner` 0, a disc) round the shape's middle.
    fn ring(&mut self, inner: f64, outer: f64, c: u32, a: f32) {
        const N: i32 = 40;
        for i in 0..N {
            let (p, q) = (2.0 * PI * i as f64 / N as f64, 2.0 * PI * (i + 1) as f64 / N as f64);
            let (o0, o1) = ((outer * p.cos(), outer * p.sin()), (outer * q.cos(), outer * q.sin()));
            if inner <= 0.0 {
                self.tri([(0.0, 0.0), o0, o1], c, a);
            } else {
                self.quad([o0, o1, (inner * q.cos(), inner * q.sin()), (inner * p.cos(), inner * p.sin())], c, a);
            }
        }
    }
}

impl Particles {
    pub(super) fn summit_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let out = (e.pos2.x as f64).clamp(0.0, 30.0);
        let ms = e.duration.clamp(0, 60_000);
        let id = e.target_object_id;
        let (hx, hy) = world.objects.get(&id).map_or((x, y), |o| (o.x, o.y));
        let told = e.source_id.unwrap_or(0);
        let angle = (told % 10_000) as f64 / 1000.0;
        let shape = |kind, x, y, out, angle, half, ms: i32, follow| Shape { kind, x, y, out, angle, half, color: e.color, start: now, ms: ms.max(1), follow };
        match e.object_type {
            0 => {
                let c = CRAFTS[(told.max(0) as usize).min(4)];
                self.top.shapes.retain(|s| s.kind != Kind::Called || s.follow != Some(id));
                self.shape(Shape { color: c, ..shape(Kind::Called, hx, hy, 2.4, 0.0, 0.0, ms + 500, Some(id)) });
                self.decal(DecalKind::Ring, hx, hy, out, c, now, 480, Some(id));
                for i in 0..26 {
                    let a = 2.0 * PI * i as f64 / 26.0;
                    let mut p = Particle::new(hx + 1.5 * a.cos(), hy + 1.5 * a.sin(), 0.1, if i % 3 == 0 { WHITE } else { c }, 120.0, 620, Motion::Rising { acc: 7.0 });
                    p.fade = true;
                    self.add(p);
                }
            }
            1 => self.shape(shape(Kind::Lane, x, y, out, angle, (told / 10_000) as f64 / 10.0, ms, None)),
            2 => {
                let (dx, dy) = (x - hx, y - hy);
                let long = dx.hypot(dy).max(0.1);
                self.shape(shape(Kind::Streak, hx, hy, long, dy.atan2(dx), 0.7 * out.max(0.7), ms + 260, None));
                self.decal(DecalKind::Ring, hx, hy, 1.4 * out.max(1.0), e.color, now, 320, None);
                self.puffs(hx, hy, 5, &[0xE8D8D0, 0xB8A0A8], 240.0, 1.0, 0.4, 520, 0);
                for i in 0..22 {
                    let k = i as f64 / 22.0;
                    let c = self.pick(&[WHITE, e.color, GOLD]);
                    let mut p = Particle::new(hx + dx * k + self.pm(0.4), hy + dy * k + self.pm(0.4), 0.2 + 1.2 * self.random(), c, 110.0, 420, Motion::Plain)
                        .moving(dx / long * 0.003, dy / long * 0.003, 0.0);
                    p.delay = (k * ms as f64) as i32;
                    p.fade = true;
                    self.add(p);
                }
                self.debris(x, y, 14, &[0xE8D8D0, 0xA07888, e.color], 110.0, 3.4, 4.0, 520, ms);
            }
            3 => {
                self.top.gone.retain(|g| g.0 != id);
                self.top.gone.push((id, now + 90, now + ms));
                self.puffs(hx, hy, 18, &SMOKE, 420.0, 1.5, 1.3, 1000, 0);
                self.debris(hx, hy, 20, &[0xFF4A6C, 0x7A1838, 0x1C1020], 110.0, 4.0, 5.0, 620, 0);
                self.decal(DecalKind::Ring, hx, hy, out, 0xFF4A6C, now, 380, None);
            }
            4 => {
                self.shape(shape(Kind::Cut, x, y, out, angle, 0.5, ms + 180, None));
                let n = (out * 4.0) as i32;
                for i in 0..n {
                    let k = out * i as f64 / n as f64;
                    let side = self.pm(5.0) / 1000.0;
                    let c = self.pick(&[WHITE, e.color, 0xFFB0C0]);
                    let mut p = Particle::new(x + k * angle.cos(), y + k * angle.sin(), 0.4, c, 105.0, 420, Motion::Ballistic { g: GRAVITY * 0.5 })
                        .moving(-angle.sin() * side, angle.cos() * side, 0.003);
                    p.delay = i * 3;
                    p.fade = true;
                    self.add(p);
                }
            }
            5 => {
                self.shape(shape(Kind::Dazed, hx, hy, 1.0, 0.0, 0.0, ms, Some(id)));
                self.add(Particle::new(hx, hy, 1.0, WHITE, 1500.0, 220, Motion::Spark));
                self.decal(DecalKind::Ring, hx, hy, 4.2, GOLD, now, 520, None);
                self.decal(DecalKind::Ring, hx, hy, 2.6, WHITE, now + 80, 400, None);
                self.decal(DecalKind::Cracks, hx, hy, 3.2, DAWN, now, ms.max(1200), None);
                self.debris(hx, hy, 40, &[WHITE, GOLD, 0xB8C4D8, 0x6C7C98], 140.0, 6.0, 9.0, 950, 0);
            }
            6 => {
                self.shape(shape(Kind::Arrows, x, y, out, angle, 0.75, ms + 160, None));
                let n = (out * 1.6) as i32;
                for i in 0..n {
                    let k = out * (i as f64 + self.random()) / n as f64;
                    let c = self.pick(&[0xE8FFD8, e.color, 0x2C9C50]);
                    let mut p = Particle::new(x + k * angle.cos() + self.pm(0.6), y + k * angle.sin() + self.pm(0.6), 0.2, c, 95.0, 520, Motion::Ballistic { g: GRAVITY * 0.6 })
                        .moving(angle.cos() * 0.002, angle.sin() * 0.002, 0.004);
                    p.delay = (ms as f64 * k / out.max(0.1)) as i32;
                    p.fade = true;
                    self.add(p);
                }
            }
            7 => {
                self.add(Particle::new(x, y, 0.8, WHITE, 1200.0, 200, Motion::Spark));
                self.decal(DecalKind::Stars, x, y, out * 0.9, e.color, now, 700, None);
                self.decal(DecalKind::Ring, x, y, out * 1.1, e.color, now, 420, None);
                self.decal(DecalKind::Ring, x, y, out * 0.6, WHITE, now + 60, 320, None);
                self.debris(x, y, 34, &[WHITE, e.color, 0x6430C0, 0xE8D0FF], 135.0, 5.0, 10.0, 850, 0);
                for i in 0..18 {
                    let mut p = Particle::new(x + self.pm(out * 0.7), y + self.pm(out * 0.7), 0.1, if i % 3 == 0 { WHITE } else { e.color }, 130.0, 760, Motion::Rising { acc: 9.0 });
                    p.delay = i * 8;
                    p.fade = true;
                    self.add(p);
                }
            }
            8 => {
                self.top.shapes.retain(|s| s.kind != Kind::Prayer || s.follow != Some(id));
                if ms > 0 {
                    self.shape(shape(Kind::Prayer, hx, hy, out, 0.0, 0.0, ms, Some(id)));
                } else {
                    // his place lost: pages everywhere
                    self.debris(hx, hy, 46, &[0xFFF8E0, 0xF0DCA8, 0xFFD860, WHITE], 170.0, 6.0, 11.0, 1300, 0);
                    self.decal(DecalKind::Ring, hx, hy, 5.0, 0xFFF8E0, now, 460, None);
                }
            }
            9 => self.shape(shape(Kind::Haven, x, y, out, 0.0, 0.0, ms, None)),
            10 => {
                self.top.shapes.retain(|s| s.kind != Kind::Prayer);
                self.shape(shape(Kind::Noon, hx, hy, out * 0.5, 0.0, 0.0, 620, None));
                self.decal(DecalKind::Ring, hx, hy, out * 1.1, e.color, now, 560, None);
                self.decal(DecalKind::Ring, hx, hy, out * 0.7, WHITE, now + 80, 420, None);
                self.rise(hx, hy, out, 60, &[WHITE, e.color, 0xFFF0B0]);
            }
            11 => {
                self.decal(DecalKind::Ring, x, y, out, ECHO[0], now, 620, None);
                self.decal(DecalKind::Ring, x, y, out * 0.6, ECHO[1], now + 90, 480, None);
                self.rise(x, y, out * 0.55, 54, &ECHO);
                self.debris(x, y, 18, &ECHO, 120.0, 3.0, 8.0, 900, 0);
            }
            12 => {
                self.add(Particle::new(x, y, 0.8, WHITE, 1100.0, 200, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, out * 1.3, GOLD, now, 460, None);
                self.rise(x, y, out * 0.8, 26, &FLAME);
                if id > 0 {
                    for i in 0..12 {
                        let c = self.pick(&FLAME);
                        let a = 2.0 * PI * self.random();
                        let mut p = Particle::new(x + 0.5 * a.cos(), y + 0.5 * a.sin(), 0.8, c, 150.0, 1500, Motion::Seek { id, tx: 0.0, ty: 0.0, speed: 0.011 })
                            .moving(a.cos() * 0.006, a.sin() * 0.006, 0.0);
                        p.delay = i * 14;
                        self.add(p);
                    }
                }
            }
            13 => {
                self.top.shapes.retain(|s| s.kind != Kind::Steps || s.follow != Some(id));
                if told > 0 && ms > 0 {
                    self.shape(shape(Kind::Steps, hx, hy, 0.95, 0.0, told as f64, ms, Some(id)));
                }
                if out > 0.5 {
                    self.decal(DecalKind::Ring, hx, hy, 1.8, GOLD, now, 460, Some(id));
                    self.rise(hx, hy, 0.8, 18, &FLAME);
                }
            }
            14 => {
                self.shape(shape(Kind::Noon, x, y, (out * 0.55).min(9.0), 0.0, 0.0, 560, None));
                self.decal(DecalKind::Ring, x, y, out, GOLD, now, 620, None);
                self.decal(DecalKind::Ring, x, y, out * 0.65, WHITE, now + 70, 480, None);
                self.rise(x, y, out * 0.9, 24 + (out * 7.0) as i32, &FLAME);
            }
            15 => {
                self.decal(DecalKind::Ring, x, y, out * 1.2, e.color, now, 460, None);
                self.decal(DecalKind::Ring, x, y, out * 0.7, WHITE, now + 60, 340, None);
                self.decal(DecalKind::Cracks, x, y, out * 0.8, e.color, now, 1300, None);
                self.debris(x, y, 26, &[0xE8D8D0, 0x7E5874, e.color], 150.0, 4.5, 8.0, 850, 0);
            }
            _ => {}
        }
    }

    fn shape(&mut self, s: Shape) {
        if !self.disabled && self.top.shapes.len() < 120 {
            self.top.shapes.push(s);
        }
    }

    /// Light going up off the floor within `out` of (x, y).
    fn rise(&mut self, x: f64, y: f64, out: f64, n: i32, colors: &[u32]) {
        for i in 0..n {
            let (a, d) = (2.0 * PI * self.random(), out * self.random().sqrt());
            let c = self.pick(colors);
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, c, 125.0, 900, Motion::Rising { acc: 6.0 });
            p.delay = i * 7;
            p.fade = true;
            self.add(p);
        }
    }

    pub(super) fn top_update(&mut self, world: &World, now: i32) {
        self.top.gone.retain(|g| now < g.2);
        self.top.shapes.retain_mut(|s| {
            if let Some(id) = s.follow {
                let Some(o) = world.objects.get(&id) else { return false };
                (s.x, s.y) = (o.x, o.y);
            }
            now < s.start + s.ms
        });
        // pages of light turning about whoever prays, and embers off a haven
        for i in 0..self.top.shapes.len() {
            let s = &self.top.shapes[i];
            let (kind, x, y, out, c) = (s.kind, s.x, s.y, s.out, s.color);
            match kind {
                Kind::Prayer if self.random() < 0.5 => {
                    let (a, d) = (2.0 * PI * self.random(), out * (0.4 + 0.6 * self.random()));
                    let c = self.pick(&[WHITE, c, 0xFFF0B0]);
                    let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, c, 130.0, 1100, Motion::Rising { acc: 3.0 });
                    p.fade = true;
                    self.add(p);
                }
                Kind::Haven if self.random() < 0.6 => {
                    let (a, d) = (2.0 * PI * self.random(), out * self.random().sqrt());
                    let c = self.pick(&FLAME);
                    let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, c, 110.0, 900, Motion::Rising { acc: 4.0 });
                    p.fade = true;
                    self.add(p);
                }
                _ => {}
            }
        }
    }

    pub(super) fn top_clear(&mut self) {
        self.top = Top::default();
    }

    /// How much of object `id` shows: nothing of whoever is gone in smoke.
    pub fn shown(&self, id: i32) -> f32 {
        let Some(g) = self.top.gone.iter().find(|g| g.0 == id && self.now >= g.1) else { return 1.0 };
        (1.0 - (self.now - g.1) as f32 / 120.0).max(0.0)
    }

    fn pen<'a>(s: &Shape, cam: &'a Camera, r: &'a mut Renderer, z: f64) -> Pen<'a> {
        Pen { cam, r, x: s.x, y: s.y, z, cos: s.angle.cos(), sin: s.angle.sin() }
    }

    /// What of the Summit's lies on the floor: lanes, a prayer's circle, the lights to stand in.
    pub(super) fn draw_top_ground(&self, cam: &Camera, r: &mut Renderer) {
        let now = self.now;
        for s in &self.top.shapes {
            let t = ((now - s.start) as f64 / s.ms as f64).clamp(0.0, 1.0);
            match s.kind {
                Kind::Lane => {
                    let mut pen = Self::pen(s, cam, r, 0.0);
                    let (l, h) = (s.out, s.half);
                    let near = (t * 1.0).min(1.0);
                    let hot = t > 0.82;
                    pen.band(0.0, l, -h - 0.09, h + 0.09, 0x140A18, 0.34);
                    pen.band(0.0, l, -h, h, s.color, 0.2);
                    // filling from its middle out to its edges
                    pen.band(0.0, l, -h * near, h * near, s.color, if hot { 0.55 } else { 0.32 });
                    for v in [-1.0, 1.0] {
                        pen.band(0.0, l, v * h - 0.06, v * h + 0.06, if hot { WHITE } else { s.color }, 0.95);
                    }
                    // chevrons running the way it will come
                    let step = 1.5;
                    let run = (now as f64 / 300.0).rem_euclid(1.0) * step;
                    let w = h.min(0.9) * 0.7;
                    let mut u = run;
                    while u < l - 0.4 {
                        let a = 0.75 * (u / 1.5).min(1.0) as f32;
                        pen.quad([(u, -w), (u + 0.42, 0.0), (u + 0.72, 0.0), (u + 0.3, -w)], WHITE, a);
                        pen.quad([(u, w), (u + 0.42, 0.0), (u + 0.72, 0.0), (u + 0.3, w)], WHITE, a);
                        u += step;
                    }
                }
                Kind::Prayer => {
                    let mut pen = Self::pen(s, cam, r, 0.0);
                    pen.ring(s.out - 0.16, s.out, s.color, 0.9);
                    pen.ring(s.out * 0.62 - 0.08, s.out * 0.62, s.color, 0.7);
                    // eight pages of script turning round between them
                    for i in 0..8 {
                        let a = now as f64 / 1500.0 + PI / 4.0 * i as f64;
                        (pen.cos, pen.sin) = (a.cos(), a.sin());
                        let m = s.out * 0.81;
                        pen.band(m - 0.52, m + 0.52, -0.42, 0.42, 0x8A5414, 0.5);
                        pen.band(m - 0.45, m + 0.45, -0.35, 0.35, 0xFFF4CC, 0.85);
                        for k in -1..=1 {
                            pen.band(m - 0.3, m + 0.3, k as f64 * 0.19 - 0.035, k as f64 * 0.19 + 0.035, 0xB87A20, 0.9);
                        }
                    }
                }
                Kind::Haven => {
                    let mut pen = Self::pen(s, cam, r, 0.0);
                    let hurry = t > 0.7 && (now / 110) % 2 == 0;
                    pen.ring(0.0, s.out, GOLD, 0.34);
                    pen.ring(0.0, s.out * (1.0 - t), WHITE, 0.3);
                    pen.ring(s.out - 0.18, s.out, if hurry { WHITE } else { DAWN }, 1.0);
                    for i in 0..12 {
                        let a = now as f64 / 1800.0 + PI / 6.0 * i as f64;
                        (pen.cos, pen.sin) = (a.cos(), a.sin());
                        let far = if i % 2 == 0 { 0.75 } else { 0.45 };
                        pen.tri([(s.out + 0.08, -0.24), (s.out + 0.08, 0.24), (s.out + 0.08 + far, 0.0)], GOLD, 0.95);
                    }
                }
                _ => {}
            }
        }
    }

    /// What of it is in the air, over everything in the world.
    pub(super) fn draw_top(&self, cam: &Camera, r: &mut Renderer) {
        let now = self.now;
        let tile = {
            let (o, e) = (cam.to_screen(0.0, 0.0, 0.0), cam.to_screen(1.0, 0.0, 0.0));
            (e[0] - o[0]).hypot(e[1] - o[1])
        };
        for s in &self.top.shapes {
            let age = now - s.start;
            let t = (age as f64 / s.ms as f64).clamp(0.0, 1.0);
            match s.kind {
                Kind::Cut => {
                    // there at once, its edge running along it, then thinning away
                    let run = (t * 3.2).min(1.0);
                    let thin = (1.0 - ((t - 0.3) / 0.7).max(0.0)).powi(2);
                    let mut pen = Self::pen(s, cam, r, 0.45);
                    let l = s.out;
                    for (h, c, a) in [(1.1, s.color, 0.3), (0.62, s.color, 0.8), (0.26, WHITE, 1.0)] {
                        let h = h * thin;
                        pen.tri([(0.0, 0.0), (l * 0.5 * run, -h), (l * 0.5 * run, h)], c, a);
                        pen.tri([(l * run, 0.0), (l * 0.5 * run, -h), (l * 0.5 * run, h)], c, a);
                    }
                }
                Kind::Streak => {
                    let run = (t * 2.0).min(1.0);
                    let tail = ((t - 0.35) / 0.65).clamp(0.0, 1.0);
                    let mut pen = Self::pen(s, cam, r, 0.5);
                    let (u0, u1) = (s.out * tail, s.out * run);
                    let fade = (1.0 - tail) as f32;
                    for (h, c, a) in [(1.0, s.color, 0.32), (0.6, s.color, 0.5), (0.24, WHITE, 0.85)] {
                        let h = h * s.half;
                        pen.quad([(u0, 0.0), (u1, -h), (u1 + 0.3, 0.0), (u1, h)], c, a * fade);
                    }
                    for (k, v) in [(0.1, -1.25), (0.35, 1.1), (0.2, 1.6), (0.45, -0.8)] {
                        pen.band(u0 + k, (u1 - 0.6).max(u0 + k), v * s.half - 0.04, v * s.half + 0.04, WHITE, 0.6 * fade);
                    }
                }
                Kind::Arrows => {
                    // seven arrows abreast and one behind another, as fast as the lane is long
                    let mut pen = Self::pen(s, cam, r, 0.5);
                    for i in 0..9i32 {
                        let v = s.half * 0.85 * ((i * 5) % 9 - 4) as f64 / 4.0;
                        let u = s.out * (t * 1.55 - 0.055 * i as f64);
                        if u <= 0.0 || u > s.out {
                            continue;
                        }
                        let back = (u - 2.6).max(0.0);
                        pen.tri([(back, v), (u - 0.5, v - 0.09), (u - 0.5, v + 0.09)], s.color, 0.7);
                        pen.band((u - 1.2).max(0.0), u - 0.3, v - 0.05, v + 0.05, WHITE, 1.0);
                        pen.tri([(u + 0.2, v), (u - 0.45, v - 0.24), (u - 0.45, v + 0.24)], 0x123C20, 0.8);
                        pen.tri([(u + 0.1, v), (u - 0.38, v - 0.17), (u - 0.38, v + 0.17)], 0xD8FFC8, 1.0);
                    }
                }
                Kind::Dazed => {
                    let end = ((s.ms - age) as f32 / 300.0).clamp(0.0, 1.0);
                    for i in 0..5 {
                        let a = now as f64 / 260.0 + 2.0 * PI * i as f64 / 5.0;
                        let p = cam.to_screen(s.x + 1.15 * a.cos(), s.y + 0.55 * a.sin(), 4.6);
                        let w = tile * 0.34;
                        star(r, p, w * 1.35, 0x7A3A10, end);
                        star(r, p, w, if i % 2 == 0 { 0xFFE07A } else { WHITE }, end);
                    }
                }
                Kind::Called => {
                    let up = (age as f32 / 180.0).min(1.0) * ((s.ms - age) as f32 / 260.0).clamp(0.0, 1.0);
                    let mid = cam.to_screen(s.x, s.y, 6.0);
                    for i in 0..10 {
                        let a = now as f32 / 900.0 + std::f32::consts::PI * i as f32 / 5.0;
                        let far = tile * if i % 2 == 0 { 2.1 } else { 1.5 } * up;
                        let (b, c) = (a - 0.13, a + 0.13);
                        let white = r.white();
                        r.triangle(white, [mid, [mid[0] + far * b.cos(), mid[1] + far * b.sin()], [mid[0] + far * c.cos(), mid[1] + far * c.sin()]], [[0.5, 0.5]; 3], Tint::color(s.color, 0.28 * up));
                    }
                }
                Kind::Steps => {
                    let n = s.half as i32;
                    let whole = n >= 10;
                    for i in 0..n {
                        let a = now as f64 / if whole { 520.0 } else { 900.0 } + 2.0 * PI * i as f64 / 10.0;
                        let p = cam.to_screen(s.x + s.out * a.cos(), s.y + s.out * a.sin(), 0.15 + 0.05 * i as f64);
                        let w = tile * if whole { 0.17 } else { 0.13 };
                        r.fill(p[0] - w * 0.8, p[1] - w * 0.8, w * 1.6, w * 1.6, 0x5A2C08, 0.6);
                        r.fill(p[0] - w / 2.0, p[1] - w / 2.0, w, w, if (now / 90 + i) % 10 == 0 { WHITE } else if whole { 0xFFD24A } else { 0xE8A838 }, 1.0);
                    }
                }
                Kind::Noon => {
                    let k = (1.0 - t).powi(2) as f32;
                    let (p, top) = (cam.to_screen(s.x, s.y, 0.0), cam.to_screen(s.x, s.y, 14.0));
                    let w = tile * s.out as f32 * (0.55 + 0.45 * k);
                    let h = p[1] - top[1];
                    for (f, c, a) in [(1.0, DAWN, 0.22), (0.66, GOLD, 0.32), (0.3, WHITE, 0.6)] {
                        r.fill(p[0] - w * f, top[1], 2.0 * w * f, h, c, a * k);
                    }
                }
                _ => {}
            }
        }
    }

    /// Caedryn: embers off his lantern, snow lifting where he stands; crowned, the sun behind him:
    /// flame off his sword, light going up all round.
    pub(super) fn caedryn_aura(&mut self, id: i32, x: f64, y: f64, crowned: bool, fury: f64, dt: i32) {
        if self.shown(id) < 0.5 {
            return;
        }
        let k = dt as f64 / 1000.0;
        let due = |p: &mut Self, rate: f64| {
            let n = rate * k;
            n.floor() as usize + usize::from(p.random() < n - n.floor())
        };
        for _ in 0..due(self, 8.0 + 10.0 * fury) {
            let c = self.pick(&FLAME);
            let a = 2.0 * PI * self.random();
            let mut p = Particle::new(x, y, 0.4 + 2.4 * self.random(), c, 85.0, 1000, Motion::Swirl { id, angle: a, speed: 0.035, rad: 1.5, out: 0.0, rise: 0.0006 });
            p.fade = true;
            self.add(p);
        }
        for _ in 0..due(self, 5.0) {
            let c = self.pick(&[WHITE, 0xD4E4FA]);
            let mut p = Particle::new(x + self.pm(1.6), y + self.pm(1.0), 0.1, c, 70.0, 1300, Motion::Rising { acc: 1.2 }).moving(0.0012, 0.0, 0.0);
            p.fade = true;
            self.add(p);
        }
        if crowned {
            for _ in 0..due(self, 46.0) {
                let c = self.pick(&FLAME);
                let (a, d) = (2.0 * PI * self.random(), 0.8 + 1.4 * self.random());
                let mut p = Particle::new(x + d * a.cos(), y + 0.6 * d * a.sin(), 0.2 + 3.0 * self.random(), c, 120.0, 760, Motion::Rising { acc: 6.0 });
                p.fade = true;
                self.add(p);
            }
        }
    }

    /// A memory of the tower: flecks of it coming away and going up.
    pub(super) fn memory_aura(&mut self, x: f64, y: f64, dt: i32) {
        if self.random() < 26.0 * dt as f64 / 1000.0 {
            let c = self.pick(&ECHO);
            let mut p = Particle::new(x + self.pm(1.3), y + self.pm(0.3), 0.2 + 2.6 * self.random(), c, 95.0, 1100, Motion::Rising { acc: 2.4 });
            p.fade = true;
            self.add(p);
        }
    }

    /// One of the lights on his last stair: its flame.
    pub(super) fn lamp_aura(&mut self, x: f64, y: f64, dt: i32) {
        if self.random() < 30.0 * dt as f64 / 1000.0 {
            let c = self.pick(&FLAME);
            let mut p = Particle::new(x + self.pm(0.45), y, 0.7 + 0.5 * self.random(), c, 105.0, 720, Motion::Rising { acc: 5.0 });
            p.fade = true;
            self.add(p);
        }
    }
}

/// A five-pointed star `w` pixels across about `p`.
fn star(r: &mut Renderer, p: [f32; 2], w: f32, c: u32, a: f32) {
    let at = |i: i32| {
        let q = std::f32::consts::PI * (i as f32 / 5.0 - 0.5);
        let d = if i % 2 == 0 { w } else { w * 0.45 };
        [p[0] + d * q.cos(), p[1] + d * q.sin()]
    };
    let white = r.white();
    for i in 0..10 {
        r.triangle(white, [p, at(i), at(i + 1)], [[0.5, 0.5]; 3], Tint::color(c, a));
    }
}
