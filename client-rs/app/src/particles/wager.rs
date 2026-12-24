//! The Gilded Table, the Crucible's ninth floor (the server's `Wager.cs`), and Mirabel's Marked
//! Deck. `ShowEffect` 41 look 135 (`relic::look::WAGER`), `object_type` the kind:
//!
//! - 0, a card dealt from the target to pos1 in `duration` ms, its spot pos2.x tiles across;
//! - 1, the card taken: gold thrown up, the card itself flying to the target (`source_id` its face);
//! - 2, a card left on the table, burning;
//! - 3, a die thrown from the target to pos1 in `duration` ms, landing on `source_id`;
//! - 4, the ball round the wheel at pos1, pos2.x tiles out, for `duration` ms: `source_id` % 10,000
//!   where it starts and the rest how far it goes, both in thousandths of a radian;
//! - 5, winnings bursting over pos2.x tiles in its colour: coins, and light going up;
//! - 6, a card held over the target's head for `duration` ms, `source_id` its suit;
//! - 7, the marked card turning over at pos1, or Mirabel's bluff called;
//! - 8, somebody gone in a flutter of cards at pos1.
//!
//! The cards, the dice and the ball in the air are drawn here (`draw_table`); the panel of what's on
//! offer is `crate::wager`'s.

use super::relic::{DecalKind, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::PI;

const WHITE: u32 = 0xFFFFFF;
const IVORY: u32 = 0xF8F0DC;
const GOLD: u32 = 0xFFD860;
const BRASS: u32 = 0xC8862A;
const RED: u32 = 0xE02C48;
const WINE: u32 = 0x7A1030;
const VIOLET: u32 = 0x9A6CFF;
const NIGHT: u32 = 0x1A0E24;
const FIRE: [u32; 4] = [0xFFE46A, 0xFFA62C, 0xEC5A18, 0xA82014];

/// The suits' shapes, in cells: hearts, diamonds, clubs, spades (the server's `Suit`).
const SUITS: [[&str; 7]; 4] = [
    [".##.##.", "#######", "#######", "#######", ".#####.", "..###..", "...#..."],
    ["...#...", "..###..", ".#####.", "#######", ".#####.", "..###..", "...#..."],
    ["..###..", "..###..", "##.#.##", "#######", "##.#.##", "...#...", "..###.."],
    ["...#...", "..###..", ".#####.", "#######", "##.#.##", "...#...", "..###.."],
];

/// Something of hers in the air.
pub(super) struct Toss {
    kind: Thing,
    from: (f64, f64, f64),
    to: (f64, f64, f64),
    /// How high it arcs over the line between them.
    arc: f64,
    /// Turns it makes on the way.
    turns: f64,
    start: i32,
    ms: i32,
    /// How long it stays where it lands.
    stays: i32,
}

#[derive(Clone, Copy)]
enum Thing {
    /// Red-backed, or a face of `suit`.
    Card(Option<u8>),
    Die(u8),
}

/// The ball on its way round the wheel.
pub(super) struct Ball {
    x: f64,
    y: f64,
    out: f64,
    from: f64,
    far: f64,
    start: i32,
    ms: i32,
}

/// Where a card lies to be stood on, until the deal is settled.
pub(super) struct Spot {
    x: f64,
    y: f64,
    radius: f64,
    start: i32,
    ms: i32,
}

/// A card held over someone's head (the Marked Deck's next).
pub(super) struct Held {
    id: i32,
    at: (f64, f64, f64),
    suit: u8,
    start: i32,
    ms: i32,
}

/// How long the climbers have to choose (`TheDeal.OpenMs`).
const OPEN_MS: i32 = 5500;
/// How long the ball lies in its pocket.
const BALL_RESTS: i32 = 700;

#[derive(Default)]
pub(super) struct Table {
    tosses: Vec<Toss>,
    ball: Option<Ball>,
    spots: Vec<Spot>,
    held: Vec<Held>,
}

/// Where the ball is, `t` of the way through its run (0 to 1): fast, then slower and slower, falling
/// in from the rim over the last of it.
fn rolls(from: f64, far: f64, out: f64, t: f64) -> (f64, f64) {
    let t = t.clamp(0.0, 1.0);
    let drop = ((t - 0.72) / 0.28).max(0.0);
    (from + far * (1.0 - (1.0 - t).powf(2.4)), out * (1.0 - 0.22 * drop * drop))
}

/// Quads in screen pixels, turned about a middle.
struct Pen<'a> {
    r: &'a mut Renderer,
    x: f32,
    y: f32,
    cos: f32,
    sin: f32,
    /// How much of its width shows (a card turning over).
    wide: f32,
    a: f32,
}

impl Pen<'_> {
    fn at(&self, u: f32, v: f32) -> [f32; 2] {
        let u = u * self.wide;
        [self.x + u * self.cos - v * self.sin, self.y + u * self.sin + v * self.cos]
    }

    fn rect(&mut self, u: f32, v: f32, w: f32, h: f32, c: u32) {
        let p = [self.at(u, v), self.at(u + w, v), self.at(u + w, v + h), self.at(u, v + h)];
        let tint = Tint::color(c, self.a);
        let white = self.r.white();
        self.r.triangle(white, [p[0], p[1], p[2]], [[0.5, 0.5]; 3], tint);
        self.r.triangle(white, [p[0], p[2], p[3]], [[0.5, 0.5]; 3], tint);
    }

    /// A card `w` pixels wide about the middle.
    fn card(&mut self, w: f32, face: Option<u8>) {
        let h = w * 1.42;
        let b = w / 11.0;
        self.rect(-w / 2.0 - b, -h / 2.0 - b, w + 2.0 * b, h + 2.0 * b, NIGHT);
        self.rect(-w / 2.0, -h / 2.0, w, h, IVORY);
        match face {
            None => {
                self.rect(-w / 2.0 + b, -h / 2.0 + b, w - 2.0 * b, h - 2.0 * b, RED);
                self.rect(-w / 2.0 + 2.0 * b, -h / 2.0 + 2.0 * b, w - 4.0 * b, h - 4.0 * b, WINE);
                self.rect(-w * 0.16, -h * 0.2, w * 0.32, h * 0.4, GOLD);
                self.rect(-w * 0.08, -h * 0.1, w * 0.16, h * 0.2, RED);
            }
            Some(suit) => {
                let c = if suit < 2 { RED } else { NIGHT };
                let cell = w * 0.66 / 7.0;
                for (j, row) in SUITS[(suit as usize).min(3)].iter().enumerate() {
                    for (i, _) in row.bytes().enumerate().filter(|(_, q)| *q == b'#') {
                        self.rect((i as f32 - 3.5) * cell, (j as f32 - 3.5) * cell, cell * 1.06, cell * 1.06, c);
                    }
                }
                for s in [-1.0, 1.0] {
                    self.rect(s * w * 0.36 - b * 0.7, s * h * 0.4 - b * 0.7, b * 1.4, b * 1.4, c);
                }
            }
        }
        // the light along its edge
        self.rect(-w / 2.0, -h / 2.0, b * 0.8, h, WHITE);
    }

    fn die(&mut self, w: f32, pips: u8) {
        let b = w / 9.0;
        self.rect(-w / 2.0 - b, -w / 2.0 - b, w + 2.0 * b, w + 2.0 * b, NIGHT);
        self.rect(-w / 2.0, -w / 2.0, w, w, 0xD4C4B0);
        self.rect(-w / 2.0, -w / 2.0, w - b, w - b, IVORY);
        self.rect(-w / 2.0, -w / 2.0, w - b, b, WHITE);
        let q = w * 0.27;
        let spots: &[(f32, f32)] = match pips {
            1 => &[(0.0, 0.0)],
            2 => &[(-1.0, -1.0), (1.0, 1.0)],
            3 => &[(-1.0, -1.0), (0.0, 0.0), (1.0, 1.0)],
            4 => &[(-1.0, -1.0), (1.0, 1.0), (-1.0, 1.0), (1.0, -1.0)],
            5 => &[(-1.0, -1.0), (1.0, 1.0), (-1.0, 1.0), (1.0, -1.0), (0.0, 0.0)],
            _ => &[(-1.0, -1.0), (1.0, 1.0), (-1.0, 1.0), (1.0, -1.0), (-1.0, 0.0), (1.0, 0.0)],
        };
        for (u, v) in spots {
            self.rect(u * q - b * 0.8, v * q - b * 0.8, b * 1.6, b * 1.6, RED);
        }
    }
}

impl Particles {
    pub(super) fn wager_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let radius = (e.pos2.x as f64).clamp(0.3, 20.0);
        let ms = e.duration.clamp(0, 60_000);
        let on = world.objects.get(&e.target_object_id).map(|o| (o.x, o.y));
        let (hx, hy) = on.unwrap_or((x, y));
        let told = e.source_id.unwrap_or(0);
        match e.object_type {
            0 => {
                self.toss(Thing::Card(None), (hx, hy, 1.4), (x, y, 0.7), 2.2, 1.5, now, ms.max(150), 0);
                self.decal(DecalKind::Ring, x, y, radius, GOLD, now + ms, 420, None);
                self.debris(x, y, 14, &[GOLD, IVORY, BRASS], 90.0, 2.6, 6.0, 650, ms);
                if self.table.spots.len() < 6 {
                    self.table.spots.push(Spot { x, y, radius, start: now + ms, ms: OPEN_MS - ms });
                }
            }
            1 => {
                self.table.spots.clear();
                self.add(Particle::new(x, y, 1.0, WHITE, 1300.0, 220, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius * 1.5, e.color, now, 520, None);
                self.decal(DecalKind::Ring, x, y, radius, WHITE, now + 80, 420, None);
                self.fountain(x, y, 34, e.color, 0.6 * radius);
                self.toss(Thing::Card(Some((told & 3) as u8)), (x, y, 0.9), (hx, hy, 1.6), 3.0, 2.0, now, ms.max(300), 0);
            }
            2 => {
                for i in 0..34 {
                    let c = self.pick(&FIRE);
                    let mut p = Particle::new(x + self.pm(0.55), y + self.pm(0.2), 0.1 + 1.6 * self.random(), c, 130.0, 620, Motion::Rising { acc: 5.0 });
                    p.delay = i * 9;
                    p.fade = true;
                    self.add(p);
                }
                self.debris(x, y, 12, &[NIGHT, WINE, 0xEC5A18], 90.0, 2.0, 5.0, 800, 120);
            }
            3 => {
                self.toss(Thing::Die(told.clamp(1, 6) as u8), (hx, hy, 1.5), (x, y, 0.35), 4.5, 3.0, now, ms.max(200), 650);
                self.debris(x, y, 24, &[IVORY, GOLD, RED], 120.0, 4.0, 7.0, 800, ms);
                self.decal(DecalKind::Cracks, x, y, radius * 1.2, GOLD, now + ms, 1300, None);
            }
            4 => {
                self.table.ball = Some(Ball {
                    x,
                    y,
                    out: radius,
                    from: (told % 10_000) as f64 / 1000.0,
                    far: (told / 10_000) as f64 / 1000.0,
                    start: now,
                    ms: ms.max(500),
                });
            }
            5 => {
                let (x, y) = if e.target_object_id > 0 { (hx, hy) } else { (x, y) };
                self.add(Particle::new(x, y, 0.8, WHITE, 1100.0, 200, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius, e.color, now, 520, None);
                self.decal(DecalKind::Ring, x, y, radius * 0.6, WHITE, now + 70, 380, None);
                self.fountain(x, y, 20 + (radius * 7.0) as i32, e.color, radius * 0.6);
            }
            6 => {
                self.table.held.retain(|h| h.id != e.target_object_id);
                if self.table.held.len() < 24 {
                    self.table.held.push(Held { id: e.target_object_id, at: (hx, hy, 0.0), suit: (told & 3) as u8, start: now, ms });
                }
            }
            7 => {
                self.add(Particle::new(x, y, 1.0, WHITE, 1700.0, 240, Motion::Spark));
                self.decal(DecalKind::Ring, x, y, radius * 2.0, VIOLET, now, 620, None);
                self.decal(DecalKind::Ring, x, y, radius * 1.2, GOLD, now + 90, 480, None);
                self.debris(x, y, 36, &[VIOLET, 0xD8C4FF, GOLD, NIGHT], 140.0, 5.5, 8.0, 950, 0);
                if radius > 3.0 {
                    self.decal(DecalKind::Cracks, x, y, 5.5, GOLD, now, 3200, None);
                    self.flutter(x, y, 14, 5.0, now);
                }
            }
            8 => {
                self.decal(DecalKind::Ring, x, y, radius, e.color, now, 420, None);
                self.flutter(x, y, 10, radius * 1.4, now);
                self.debris(x, y, 16, &[VIOLET, GOLD, IVORY], 90.0, 3.0, 5.0, 600, 0);
            }
            _ => {}
        }
    }

    #[allow(clippy::too_many_arguments)]
    fn toss(&mut self, kind: Thing, from: (f64, f64, f64), to: (f64, f64, f64), arc: f64, turns: f64, start: i32, ms: i32, stays: i32) {
        if !self.disabled && self.table.tosses.len() < 90 {
            self.table.tosses.push(Toss { kind, from, to, arc, turns, start, ms, stays });
        }
    }

    /// Cards thrown out all round, turning over as they fall.
    fn flutter(&mut self, x: f64, y: f64, n: i32, reach: f64, now: i32) {
        for i in 0..n {
            let a = 2.0 * PI * (i as f64 + self.random()) / n as f64;
            let d = reach * (0.45 + 0.55 * self.random());
            let face = if i % 3 == 0 { None } else { Some((i % 4) as u8) };
            let (ms, turns) = (420 + (380.0 * self.random()) as i32, 1.0 + 2.0 * self.random());
            self.toss(Thing::Card(face), (x, y, 1.0), (x + d * a.cos(), y + d * a.sin(), 0.1), 1.8, turns, now, ms, 160);
        }
    }

    /// Coins thrown up over `out` tiles and coming down, light rising among them.
    fn fountain(&mut self, x: f64, y: f64, n: i32, color: u32, out: f64) {
        self.debris(x, y, n as usize, &[GOLD, WHITE, BRASS, color], 125.0, 1.5 + out, 10.0, 1100, 0);
        for i in 0..n {
            let (a, d) = (2.0 * PI * self.random(), out * self.random().sqrt());
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, if i % 3 == 0 { WHITE } else { color }, 110.0, 850, Motion::Rising { acc: 4.0 });
            p.delay = i * 8;
            p.fade = true;
            self.add(p);
        }
    }

    pub(super) fn table_update(&mut self, world: &World, now: i32) {
        self.table.tosses.retain(|t| now < t.start + t.ms + t.stays);
        self.table.spots.retain(|s| now < s.start + s.ms);
        self.table.held.retain_mut(|h| {
            let Some(o) = world.objects.get(&h.id) else { return false };
            h.at = (o.x, o.y, o.z);
            now < h.start + h.ms
        });
        let Some(b) = &self.table.ball else { return };
        if now >= b.start + b.ms + BALL_RESTS {
            self.table.ball = None;
            return;
        }
        // sparks struck off the rim as it goes
        let (a, out) = rolls(b.from, b.far, b.out, (now - b.start) as f64 / b.ms as f64);
        let (x, y) = (b.x + out * a.cos(), b.y + out * a.sin());
        if now < b.start + b.ms {
            let c = self.pick(&[GOLD, WHITE, 0xFFA62C]);
            let p = Particle::new(x, y, 0.5, c, 110.0, 520, Motion::Ballistic { g: GRAVITY * 0.7 }).moving(self.pm(2.0) / 1000.0, self.pm(2.0) / 1000.0, 0.003);
            self.add(p);
        }
    }

    pub(super) fn table_clear(&mut self) {
        self.table = Table::default();
    }

    /// What of hers is in the air, over everything in the world.
    pub(super) fn draw_table(&self, cam: &Camera, r: &mut Renderer) {
        let now = self.now;
        let tile = {
            let (o, e) = (cam.to_screen(0.0, 0.0, 0.0), cam.to_screen(1.0, 0.0, 0.0));
            (e[0] - o[0]).hypot(e[1] - o[1])
        };
        let dot = |r: &mut Renderer, p: [f32; 2], w: f32, c: u32, a: f32| r.fill(p[0] - w / 2.0, p[1] - w / 2.0, w, w, c, a);
        // the time left to choose, running down round each card
        for s in self.table.spots.iter().filter(|s| now >= s.start) {
            let left = 1.0 - (now - s.start) as f64 / s.ms as f64;
            const N: i32 = 44;
            let hurry = left < 0.25 && (now / 110) % 2 == 0;
            for i in 0..N {
                let u = i as f64 / N as f64;
                let a = -PI / 2.0 + 2.0 * PI * u;
                let p = cam.to_screen(s.x + s.radius * a.cos(), s.y + s.radius * a.sin(), 0.02);
                let lit = u < left;
                let glint = ((now as f64 / 90.0) as i32 + i).rem_euclid(11) == 0;
                dot(r, p, tile * if lit { 0.17 } else { 0.08 }, NIGHT, 0.5);
                dot(r, p, tile * if lit { 0.12 } else { 0.06 }, if hurry { RED } else if glint { WHITE } else { GOLD }, if lit { 0.95 } else { 0.35 });
            }
        }
        if let Some(b) = &self.table.ball {
            let t = (now - b.start) as f64 / b.ms as f64;
            for k in (0..26).rev() {
                let (a, out) = rolls(b.from, b.far, b.out, t - k as f64 * 0.0065);
                let p = cam.to_screen(b.x + out * a.cos(), b.y + out * a.sin(), 0.4);
                let fade = 1.0 - k as f32 / 26.0;
                if k > 0 {
                    dot(r, p, tile * 0.75 * fade, if k < 6 { 0xFFF4C0 } else { GOLD }, 0.4 * fade);
                }
            }
            let (a, out) = rolls(b.from, b.far, b.out, t);
            let (x, y) = (b.x + out * a.cos(), b.y + out * a.sin());
            let ground = cam.to_screen(x, y, 0.0);
            let p = cam.to_screen(x, y, 0.45);
            r.fill(ground[0] - tile * 0.4, ground[1] - tile * 0.12, tile * 0.8, tile * 0.24, 0x000000, 0.4);
            // a chrome ball, in cells
            let cell = tile / 9.0;
            for j in -5i32..=5 {
                for i in -5i32..=5 {
                    let d = ((i * i + j * j) as f32).sqrt();
                    if d > 5.3 {
                        continue;
                    }
                    let lit = (i + 2) * (i + 2) + (j + 2) * (j + 2);
                    let c = if d > 4.4 { NIGHT } else if lit <= 2 { WHITE } else if lit <= 10 { 0xE4E0F4 } else if lit <= 26 { 0xA8A0C8 } else { 0x6C6090 };
                    r.fill(p[0] + (i as f32 - 0.5) * cell, p[1] + (j as f32 - 0.5) * cell, cell * 1.05, cell * 1.05, c, 1.0);
                }
            }
        }
        for t in self.table.tosses.iter().filter(|t| now >= t.start) {
            let age = now - t.start;
            let k = (age as f64 / t.ms as f64).min(1.0);
            let mix = |a: f64, b: f64| a + (b - a) * k;
            let (x, y) = (mix(t.from.0, t.to.0), mix(t.from.1, t.to.1));
            let p = cam.to_screen(x, y, mix(t.from.2, t.to.2) + t.arc * 4.0 * k * (1.0 - k));
            let s = cam.to_screen(x, y, 0.0);
            let fade = 1.0 - ((age - t.ms).max(0) as f32 / t.stays.max(1) as f32).powi(3);
            r.fill(s[0] - tile * 0.3, s[1] - tile * 0.1, tile * 0.6, tile * 0.2, 0x000000, 0.3 * fade);
            let turn = 2.0 * PI * t.turns * k;
            match t.kind {
                Thing::Card(face) => {
                    let (sin, cos) = ((turn * 0.5) as f32).sin_cos();
                    let wide = ((turn * 1.5).cos() as f32).abs().max(0.12);
                    let over = (turn * 1.5).cos() < 0.0;
                    let mut pen = Pen { r, x: p[0], y: p[1], cos, sin, wide, a: fade };
                    pen.card(tile * 0.72, if over { None } else { face });
                }
                Thing::Die(pips) => {
                    let (sin, cos) = (turn as f32).sin_cos();
                    // tumbling through its faces until it lands on what it shows
                    let shown = if k < 1.0 { ((age / 80) % 6 + 1) as u8 } else { pips };
                    let mut pen = Pen { r, x: p[0], y: p[1], cos, sin, wide: 1.0, a: fade };
                    pen.die(tile * 0.95, shown);
                }
            }
        }
        for h in &self.table.held {
            let age = now - h.start;
            let up = (age as f32 / 260.0).min(1.0);
            let bob = (now as f64 / 420.0).sin() * 0.06;
            let p = cam.to_screen(h.at.0, h.at.1, h.at.2 + 1.55 + bob);
            let a = up * ((h.ms - age) as f32 / 500.0).clamp(0.0, 1.0);
            let mut pen = Pen { r, x: p[0], y: p[1], cos: 1.0, sin: 0.0, wide: up, a };
            pen.card(tile * 0.4, Some(h.suit));
        }
    }

    /// Mirabel: glints of gold round her, a coin off her thumb now and then; all in, flame off her
    /// hat and coins pouring from her.
    pub(super) fn mirabel_aura(&mut self, id: i32, x: f64, y: f64, all_in: bool, fury: f64, now: i32, dt: i32) {
        let k = dt as f64 / 1000.0;
        let due = |p: &mut Self, rate: f64| {
            let n = rate * k;
            n.floor() as usize + usize::from(p.random() < n - n.floor())
        };
        for _ in 0..due(self, 7.0 + 8.0 * fury) {
            let c = self.pick(&[GOLD, WHITE, 0xFFE9A0]);
            let a = 2.0 * PI * self.random();
            let mut p = Particle::new(x, y, 0.4 + 2.6 * self.random(), c, 85.0, 900, Motion::Swirl { id, angle: a, speed: 0.04, rad: 1.5, out: 0.0, rise: 0.0004 });
            p.fade = true;
            self.add(p);
        }
        // a coin tossed up and caught
        for _ in 0..due(self, if all_in { 16.0 } else { 1.6 + 3.0 * fury }) {
            let c = self.pick(&[GOLD, BRASS, WHITE]);
            let spread = if all_in { 3.0 } else { 0.8 };
            let p = Particle::new(x + self.pm(0.6), y + self.pm(0.3), 1.8, c, 125.0, 1000, Motion::Ballistic { g: GRAVITY })
                .moving(self.pm(spread) / 1000.0, self.pm(spread) / 1000.0, 0.006);
            self.add(p);
        }
        if all_in {
            for _ in 0..due(self, 34.0) {
                let c = self.pick(&FIRE);
                let mut p = Particle::new(x + self.pm(0.9), y + self.pm(0.2), 2.6 + 0.8 * self.random(), c, 130.0, 620, Motion::Rising { acc: 5.0 });
                p.fade = true;
                self.add(p);
            }
        }
        let every = if all_in { 1400 } else { 3200 };
        if now / every != (now - dt) / every {
            self.flutter(x, y, if all_in { 5 } else { 3 }, 2.6, now);
        }
    }

    /// A card on the table: light going up off it.
    pub(super) fn dealt_aura(&mut self, x: f64, y: f64, dt: i32) {
        if self.random() >= 16.0 * dt as f64 / 1000.0 {
            return;
        }
        let c = self.pick(&[GOLD, WHITE, 0xFFE9A0]);
        let (a, d) = (2.0 * PI * self.random(), 0.6 + 1.6 * self.random());
        let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, c, 85.0, 900, Motion::Rising { acc: 3.0 });
        p.fade = true;
        self.add(p);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_ball_slows_and_ends_where_its_told() {
        let (from, far) = (1.2, 14.0);
        let mut last = f64::MAX;
        for i in 0..20 {
            let step = rolls(from, far, 12.0, (i + 1) as f64 / 20.0).0 - rolls(from, far, 12.0, i as f64 / 20.0).0;
            assert!(step >= 0.0 && step <= last + 1e-9);
            last = step;
        }
        let (a, out) = rolls(from, far, 12.0, 1.0);
        assert!((a - from - far).abs() < 1e-9 && out < 12.0);
    }
}
