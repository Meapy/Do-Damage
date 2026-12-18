//! The Blademaster's Blade Arts (the server's `Player.BladeArts.cs`): four cuts, chosen by how the
//! feet move against the aim, and the Thousand Cuts that three different ones in a row set off.
//!
//! `ShowEffect` 41 looks 130 and 131 (`relic::look`), the Blademaster in `target_object_id`:
//!
//! - 130, an art: `pos1` where it goes, `pos2.x` how wide it is, `duration` how long until it's there
//!   or strikes, `object_type` the jacket's look + 16 x the art + 64 x how many the chain had with it.
//!   The Gale Cut's crossed crescents fly from the Blademaster to `pos1`, leaving themselves behind;
//!   the Whirl Cut sweeps round the Blademaster, going with them; the Parting Cut draws a thin cross
//!   that bursts open; the Still Cut is a gleam, a held breath and one great stroke.
//! - 131, Thousand Cuts: `pos1` its middle, `pos2.x` its radius, `duration` when the last cut falls.
//!   The ground goes dark, cuts flash through it in the arts' colours (an untiered jacket's in its
//!   own), and the last is a great cross that cracks the floor.
//!
//! The chain is the `BLADES` stat, on everyone: three marks over the head, an art's lit in its colour,
//! with its time running out under them (`draw_chain`, from `view.rs`). Our own has an arc at the feet
//! too, toward the aim: the art a cut would be right now, faint if the chain has it already.

use super::relic::{hash, look, mix, DecalKind, Pen};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::{FRAC_PI_2, PI, TAU};

/// The arts, in the order the server numbers them.
pub const GALE: i32 = 0;
pub const WHIRL: i32 = 1;
pub const PARTING: i32 = 2;
pub const STILL: i32 = 3;
const STORM: i32 = 4;
/// `UseItem.use_type` for an art is this plus the art (the server's `ART_USE`).
pub const ART_USE: u8 = 4;
/// The arts' colours (the server's `Player.ArtColors`).
pub const COLORS: [u32; 4] = [0x58C8FF, 0x6AF0A0, 0xFF5068, 0xFFE27A];
/// The server's `ChainLinks`, `ChainMs`, `StillPercent`, `WhirlRadius`, `PartingRadius`, and how long
/// the Whirl Cut's Armored and the Parting Cut's Speedy last.
pub const LINKS: i32 = 3;
pub const CHAIN_MS: i32 = 4000;
pub const STILL_PERCENT: i32 = 160;
pub const WHIRL_RADIUS: f64 = 3.2;
pub const PARTING_RADIUS: f64 = 2.2;
pub const MOMENT_MS: i32 = 1500;
/// Thousand Cuts' times (the server's `StormOpenMs`, `StormCuts`, `StormStepMs`).
const OPEN_MS: i32 = 250;
const CUTS: i32 = 8;
const STEP_MS: i32 = 80;
/// How long each goes on after it strikes.
const AFTER_MS: [i32; 5] = [320, 420, 520, 520, 900];
const CUT_MS: f64 = 230.0;
const MAX_LOOKS: usize = 32;
const GOLD: u32 = 0xFFD860;
const NIGHT: u32 = 0x080814;

type Pt = (f64, f64);

/// Which art a cut is, walking along `heading` (none: standing still) with the aim along `aim`: the
/// server's `Player.ArtOf`.
pub fn art_of(heading: Option<f64>, aim: f64) -> i32 {
    match heading.map(|h| (h - aim).cos()) {
        None => STILL,
        Some(c) if c >= 0.5 => GALE,
        Some(c) if c <= -0.5 => PARTING,
        Some(_) => WHIRL,
    }
}

/// What the `BLADES` stat holds (the server's `Player.BladesStat`): a bit for each art in the chain
/// and the time left as it was sent.
fn chain_of(stat: i32) -> Option<(i32, i32)> {
    (stat & 1 == 1).then_some(((stat >> 1) & 15, ((stat >> 9) & 255) * 100))
}

/// The colours Thousand Cuts flash in: the arts', or an untiered jacket's own (its `look`).
fn storm_colors(which: i32) -> [u32; 4] {
    match which {
        // the Jacket of Balance: black and white
        9 => [0xFFFFFF, 0x50506A, 0xE0E0F0, 0x34344C],
        // the Chronarch's: the hours' brass
        10 => [0xFFD070, 0xC88838, 0xFFF0C0, 0x7FE0D8],
        // the Lost Lands': crystal
        11 => [0x8FE8FF, 0xC0A0FF, 0xE0FBFF, 0x58B8FF],
        _ => COLORS,
    }
}

#[derive(Clone, Debug)]
pub(super) struct BladeLook {
    /// An art, or `STORM`.
    kind: i32,
    id: i32,
    mine: bool,
    start: i32,
    /// When it's there, or strikes.
    ms: i32,
    from: Pt,
    to: Pt,
    r: f64,
    look: i32,
    seed: u64,
    z: f64,
    level: u8,
    dim: f32,
}

impl BladeLook {
    fn until(&self) -> i32 {
        self.start + self.ms + AFTER_MS[self.kind as usize]
    }
}

/// A player's chain as we last saw it: the stat, and when its time began.
#[derive(Clone, Copy, Debug)]
pub struct Chain {
    id: i32,
    stat: i32,
    since: i32,
}

fn ease(t: f64) -> f64 {
    1.0 - (1.0 - t.clamp(0.0, 1.0)).powi(3)
}

impl Particles {
    /// Looks 130 and 131 (`relic` hands them here).
    pub(super) fn blade_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let id = e.target_object_id;
        let to = (e.pos1.x as f64, e.pos1.y as f64);
        let from = world.objects.get(&id).map_or((to.0 - 2.0, to.1), |o| (o.x, o.y));
        let code = e.object_type as i32;
        let kind = if which == look::BLADE_STORM { STORM } else { (code >> 4) & 3 };
        // the same art again leaves the stat as it was, its time begun anew
        if let Some(c) = self.chains.iter_mut().find(|c| c.id == id) {
            c.since = now;
        }
        let (z, level) = self.here;
        if self.blades.len() >= MAX_LOOKS {
            self.blades.remove(0);
        }
        let look = BladeLook {
            kind,
            id,
            mine: Some(id) == world.me,
            start: now,
            ms: e.duration.clamp(1, 3000),
            from,
            to,
            r: (e.pos2.x as f64).clamp(0.3, 8.0),
            look: code & 15,
            seed: (now as u64) << 8 ^ id as u64 ^ (to.0 * 97.0) as i64 as u64,
            z,
            level,
            dim: 1.0 - self.muting,
        };
        self.blade_sparks(&look, now);
        self.blades.push(look);
    }

    fn blade_spark(&mut self, at: Pt, way: f64, speed: f64, color: u32, size: f64, life: i32, delay: i32) {
        let mut s = Particle::new(at.0, at.1, 0.45, color, size, life, Motion::Spark).moving(way.cos() * speed, way.sin() * speed, 0.0004);
        s.delay = delay;
        s.fade = true;
        self.add(s);
    }

    /// What an art or the storm throws up as it strikes.
    fn blade_sparks(&mut self, l: &BladeLook, now: i32) {
        let (x, y) = l.to;
        let ms = l.ms;
        let aim = (l.to.1 - l.from.1).atan2(l.to.0 - l.from.0);
        match l.kind {
            // the wind off its edges, and where it ends
            GALE => {
                let light = mix(COLORS[0], 0xFFFFFF, 0.5);
                let n = ((l.from.0 - x).hypot(l.from.1 - y) * 3.0).clamp(3.0, 24.0) as usize;
                for i in 0..n {
                    let f = (i as f64 + 0.5) / n as f64;
                    let side = if i % 2 == 0 { 1.0 } else { -1.0 };
                    let at = (l.from.0 + (x - l.from.0) * f - aim.sin() * 0.5 * side, l.from.1 + (y - l.from.1) * f + aim.cos() * 0.5 * side);
                    let c = self.pick(&[COLORS[0], light]);
                    self.blade_spark(at, aim + side * 0.9, 0.0024, c, 70.0, 260, (f * ms as f64) as i32);
                }
                for i in 0..8 {
                    let way = aim + (i as f64 - 3.5) * 0.28;
                    self.blade_spark(l.to, way, 0.004, if i % 2 == 0 { 0xFFFFFF } else { COLORS[0] }, 90.0, 260, ms);
                }
            }
            WHIRL => {
                for i in 0..18 {
                    let a = i as f64 * TAU / 18.0 + self.pm(0.1);
                    let at = (l.from.0 + l.r * 0.75 * a.cos(), l.from.1 + l.r * 0.75 * a.sin());
                    let c = self.pick(&[COLORS[1], 0xFFFFFF, 0xB8FFD0]);
                    // flung the way the blades turn
                    self.blade_spark(at, a + 1.1, 0.0045, c, 80.0, 300, ms / 2 + i * 8);
                }
            }
            PARTING => {
                for i in 0..22 {
                    let arm = FRAC_PI_2 * (i % 4) as f64 + PI / 4.0 + aim;
                    let speed = 0.002 + 0.006 * self.random();
                    let (way, c) = (arm + self.pm(0.16), self.pick(&[COLORS[2], 0xFFFFFF, 0xFF9AA6]));
                    self.blade_spark(l.to, way, speed, c, 100.0, 340, ms);
                }
                self.decal(DecalKind::Ring, x, y, l.r * 1.05, COLORS[2], now + ms, 300, None);
            }
            STILL => {
                for i in 0..26 {
                    // two halves flying apart, off the stroke
                    let side = if i % 2 == 0 { 1.0 } else { -1.0 };
                    let speed = 0.002 + 0.007 * self.random();
                    let (way, c) = (stroke(l) + side * (FRAC_PI_2 + self.pm(0.5)), self.pick(&[COLORS[3], 0xFFFFFF, 0xFFC040]));
                    self.blade_spark(l.to, way, speed, c, 110.0, 380, ms);
                }
                let mut flash = Particle::new(x, y, 0.45, 0xFFFFFF, 700.0, 110, Motion::Spark);
                flash.delay = ms;
                self.add(flash);
                self.decal(DecalKind::Ring, x, y, 1.7, COLORS[3], now + ms, 320, None);
            }
            _ => {
                let colors = storm_colors(l.look);
                for cut in 0..CUTS {
                    let (a, b) = cut_line(l, cut as u64);
                    let c = colors[cut as usize % 4];
                    for k in 0..5 {
                        let f = 0.15 + 0.175 * k as f64;
                        let at = (x + a.0 + (b.0 - a.0) * f, y + a.1 + (b.1 - a.1) * f);
                        let way = (b.1 - a.1).atan2(b.0 - a.0) + self.pm(0.5);
                        self.blade_spark(at, way, 0.004, if k % 2 == 0 { 0xFFFFFF } else { c }, 80.0, 260, OPEN_MS + cut * STEP_MS);
                    }
                }
                // the last: the night breaks
                self.debris(x, y, 26, &[colors[0], colors[1], colors[2], colors[3], 0xFFFFFF], 110.0, l.r * 1.2, 6.0, 900, ms);
                for (size, c, life) in [(1600.0, GOLD, 220), (900.0, 0xFFFFFF, 140)] {
                    let mut p = Particle::new(x, y, 0.45, c, size, life, Motion::Spark);
                    p.delay = ms;
                    self.add(p);
                }
                self.decal(DecalKind::Cracks, x, y, l.r * 0.9, GOLD, now + ms, 1100, None);
                self.decal(DecalKind::Ring, x, y, l.r * 1.35, 0xFFFFFF, now + ms, 360, None);
                self.decal(DecalKind::Ring, x, y, l.r * 1.1, GOLD, now + ms + 70, 420, None);
            }
        }
    }

    pub(super) fn blades_update(&mut self, world: &World, now: i32) {
        self.blades.retain(|l| now < l.until());
        // a Whirl Cut goes with its Blademaster
        for l in self.blades.iter_mut().filter(|l| l.kind == WHIRL) {
            if let Some(o) = world.objects.get(&l.id) {
                l.from = (o.x, o.y);
            }
        }
        for o in world.objects.values() {
            let Some(stat) = o.stat_int(bsk_proto::stat::BLADES) else { continue };
            match self.chains.iter_mut().find(|c| c.id == o.id) {
                Some(c) if c.stat != stat => (c.stat, c.since) = (stat, now),
                Some(_) => {}
                None if stat != 0 => self.chains.push(Chain { id: o.id, stat, since: now }),
                None => {}
            }
        }
        self.chains.retain(|c| c.stat != 0 && world.objects.contains_key(&c.id));
    }

    /// The night Thousand Cuts bring down, on the ground of floor `level` (0 the map).
    pub(super) fn draw_blades_ground(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        for l in self.blades.iter().filter(|l| l.kind == STORM && l.level == level && (l.mine || !self.disabled)) {
            let t = (self.now - l.start) as f64;
            let open = ease(t / OPEN_MS as f64);
            let left = (1.0 - (t - l.ms as f64) / 420.0).clamp(0.0, 1.0) as f32;
            let colors = storm_colors(l.look);
            let mut pen = Pen { cam, renderer: &mut *renderer, x: l.to.0, y: l.to.1, z: l.z, dim: l.dim * left };
            pen.disc(l.r * open, NIGHT, 0.5);
            pen.disc(l.r * 0.72 * open, NIGHT, 0.3);
            pen.band(l.r * open - 0.07, l.r * open, 0xFFFFFF, 0.75);
            // four arcs of light chasing round its edge
            for (i, c) in colors.iter().enumerate() {
                let a = t * 0.009 + i as f64 * FRAC_PI_2;
                swoosh(&mut pen, l.r * open * 1.04, a, 1.2, 0.2, *c, 0.9);
            }
        }
    }

    /// The cuts themselves, in the air over everyone.
    pub fn draw_blades_air(&self, cam: &Camera, renderer: &mut Renderer) {
        let now = self.now;
        for l in self.blades.iter().filter(|l| l.mine || !self.disabled) {
            let t = (now - l.start) as f64;
            let at = if l.kind == WHIRL { l.from } else { l.to };
            let mut pen = Pen { cam, renderer: &mut *renderer, x: at.0, y: at.1, z: l.z + 0.4, dim: l.dim };
            match l.kind {
                GALE => draw_gale(&mut pen, l, t),
                WHIRL => draw_whirl(&mut pen, l, t),
                PARTING => draw_parting(&mut pen, l, t),
                STILL => draw_still(&mut pen, l, t),
                _ => draw_storm(&mut pen, l, t),
            }
        }
    }

    /// A player's chain (`draw_chain`).
    pub fn chain(&self, id: i32) -> Option<&Chain> {
        self.chains.iter().find(|c| c.id == id)
    }

    /// `--effect 330` and `331` (tests): 330 the four arts by turns; 331 Thousand Cuts, in the arts'
    /// colours and then each untiered jacket's. Either lights two marks of our chain.
    pub(super) fn test_blades(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        // one storm at a time: this comes every half second
        if which == look::BLADE_STORM && self.blades.iter().any(|b| now - b.start < 1900) {
            return;
        }
        let art = (now / 500).rem_euclid(4);
        let (size, ms, to) = match art {
            _ if which == look::BLADE_STORM => (4.0, OPEN_MS + (CUTS - 1) * STEP_MS + 120, (me.x + 3.0, me.y)),
            GALE => (1.3, 360, (me.x + 8.0, me.y)),
            WHIRL => (WHIRL_RADIUS, 80, (me.x, me.y)),
            PARTING => (PARTING_RADIUS, 350, (me.x + 5.0, me.y + 1.0)),
            _ => (0.9, 200, (me.x + 4.0, me.y - 1.5)),
        };
        let object_type = if which == look::BLADE_STORM { 8 + (now / 2000).rem_euclid(4) as u16 } else { 8 | (art as u16) << 4 | 1 << 6 };
        let e = ShowEffect {
            effect_type: 41,
            target_object_id: me.id,
            pos1: bsk_proto::WorldPos { x: to.0 as f32, y: to.1 as f32 },
            pos2: bsk_proto::WorldPos { x: size as f32, y: which as f32 },
            color: 0xFF00_0000 | COLORS[art as usize],
            duration: ms,
            object_type,
            source_id: Some(me.id),
        };
        self.relic(&e, world, now);
    }
}

/// The way a Still Cut's stroke falls: across the aim, a little askew.
fn stroke(l: &BladeLook) -> f64 {
    let aim = (l.to.1 - l.from.1).atan2(l.to.0 - l.from.0);
    let side = if hash(l.seed, 1) < 0.5 { 1.0 } else { -1.0 };
    aim + side * (0.9 + 0.3 * hash(l.seed, 2))
}

/// One of Thousand Cuts' cuts: a chord through its circle and out past both sides, from its middle.
fn cut_line(l: &BladeLook, i: u64) -> (Pt, Pt) {
    // each turned well away from the last, so they cross
    let a = hash(l.seed, 3) * TAU + i as f64 * 2.4;
    let off = (hash(l.seed, 10 + i) - 0.5) * l.r * 1.1;
    let half = (l.r * l.r - off * off).max(0.2).sqrt() * 1.12;
    let (ox, oy) = (-a.sin() * off, a.cos() * off);
    ((ox - a.cos() * half, oy - a.sin() * half), (ox + a.cos() * half, oy + a.sin() * half))
}

/// A blade's stroke from `a` to `b` (tiles from the pen): a sliver `w` wide at its middle and pointed
/// at both ends, glowing in `rgb` with a white heart. `bow` bends it, in tiles.
fn sliver(pen: &mut Pen, a: Pt, b: Pt, w: f64, bow: f64, rgb: u32, alpha: f32) {
    let (dx, dy) = (b.0 - a.0, b.1 - a.1);
    let len = dx.hypot(dy);
    if len < 1e-3 || w < 1e-3 {
        return;
    }
    let (nx, ny) = (-dy / len, dx / len);
    const N: usize = 12;
    for (k, c, al) in [(2.4, rgb, 0.2), (1.0, rgb, 0.9), (0.45, 0xFFFFFF, 1.0)] {
        let side = |i: usize, s: f64| {
            let f = i as f64 / N as f64;
            let swell = (PI * f).sin().max(0.0);
            let d = bow * swell + s * w * k / 2.0 * swell.powf(0.7);
            (a.0 + dx * f + nx * d, a.1 + dy * f + ny * d)
        };
        for i in 0..N {
            let q = [side(i, 1.0), side(i + 1, 1.0), side(i + 1, -1.0), side(i, -1.0)].map(|p| pen.pt(p.0, p.1));
            pen.quad(q, c, al * alpha);
        }
    }
}

/// A sweeping edge round the pen, `r` out: its bright tip at angle `lead`, trailing back `span`
/// radians, thinner and fainter as it goes; `w` wide near the tip.
fn swoosh(pen: &mut Pen, r: f64, lead: f64, span: f64, w: f64, rgb: u32, alpha: f32) {
    const N: usize = 20;
    for (k, c, al) in [(1.7, rgb, 0.25f32), (1.0, rgb, 0.8), (0.4, 0xFFFFFF, 0.95)] {
        let edge = |i: usize, inner: bool| {
            let f = i as f64 / N as f64;
            let wide = w * k * f.powf(1.4) * if f > 0.9 { (1.0 - f) / 0.1 } else { 1.0 };
            // its outer edge the cut, its light within
            let at = r + (k - 1.0) * w * 0.3 * f - if inner { wide } else { 0.0 };
            let a = lead - span * (1.0 - f);
            (at * a.cos(), at * a.sin())
        };
        for i in 0..N {
            let q = [edge(i, false), edge(i + 1, false), edge(i + 1, true), edge(i, true)].map(|p| pen.pt(p.0, p.1));
            pen.quad(q, c, al * alpha * ((i + 1) as f32 / N as f32));
        }
    }
}

/// A crescent blade at `o` flying along `way`: its belly forward, its horns swept back.
fn crescent(pen: &mut Pen, o: Pt, way: f64, size: f64, w: f64, rgb: u32, alpha: f32) {
    let across = (-way.sin() * size, way.cos() * size);
    let back = (way.cos() * size * 0.45, way.sin() * size * 0.45);
    let (a, b) = ((o.0 - across.0 - back.0, o.1 - across.1 - back.1), (o.0 + across.0 - back.0, o.1 + across.1 - back.1));
    // (the sliver's left is against `way`)
    sliver(pen, a, b, w, -size * 0.75, rgb, alpha);
}

fn draw_gale(pen: &mut Pen, l: &BladeLook, t: f64) {
    let (fx, fy) = (l.from.0 - l.to.0, l.from.1 - l.to.1);
    let way = (-fy).atan2(-fx);
    let ms = l.ms as f64;
    let fade = (1.0 - (t - ms) / AFTER_MS[0] as f64).clamp(0.0, 1.0);
    let at = |t: f64| {
        let f = 1.0 - (t / ms).clamp(0.0, 1.0);
        (fx * f, fy * f)
    };
    // the wind's lines along its way
    for i in 0..4u64 {
        let side = (hash(l.seed, 20 + i) - 0.5) * 1.9;
        let off = (-way.sin() * side, way.cos() * side);
        let (tail, head) = (at(t - 190.0 - 60.0 * hash(l.seed, 30 + i)), at(t - 20.0));
        sliver(pen, (tail.0 + off.0, tail.1 + off.1), (head.0 + off.0, head.1 + off.1), 0.06, 0.0, mix(COLORS[0], 0xFFFFFF, 0.4), 0.6 * fade as f32);
    }
    // itself, and where it was
    for k in (0..5).rev() {
        let back = t - 34.0 * k as f64;
        if back < 0.0 || (k > 0 && back > ms) {
            continue;
        }
        let al = if k == 0 { (fade * fade) as f32 } else { 0.3 - 0.06 * k as f32 };
        let grow = 0.75 + 0.25 * ease(back / 120.0) + if t > ms { 0.35 * ease((t - ms) / 200.0) } else { 0.0 };
        for turn in [-0.5, 0.5] {
            crescent(pen, at(back), way + turn, l.r * 0.92 * grow, 0.4, COLORS[0], al);
        }
    }
}

fn draw_whirl(pen: &mut Pen, l: &BladeLook, t: f64) {
    let life = (l.ms + AFTER_MS[1]) as f64;
    let turn = ease(t / 330.0) * TAU * 1.15;
    let first = hash(l.seed, 1) * TAU;
    let fade = (1.0 - (t - 200.0) / (life - 200.0)).clamp(0.0, 1.0) as f32;
    let r = l.r * (0.55 + 0.45 * ease(t / 160.0));
    pen.disc(r, COLORS[1], 0.1 * fade);
    for (k, side) in [0.0, PI].into_iter().enumerate() {
        swoosh(pen, r, first + side + turn, 2.5, 0.75, COLORS[1], fade);
        swoosh(pen, r * 0.62, first + side + 0.7 + turn * 1.1, 1.9, 0.4, mix(COLORS[1], 0xFFFFFF, 0.35), 0.7 * fade);
        // the wind it leaves, racing out
        let out = l.r * (1.0 + 0.28 * ease((t - 80.0) / 300.0));
        swoosh(pen, out, first + side + 1.2 + turn * 0.8 + k as f64 * 0.2, 1.2, 0.1, 0xFFFFFF, 0.5 * fade);
    }
}

fn draw_parting(pen: &mut Pen, l: &BladeLook, t: f64) {
    let aim = (l.to.1 - l.from.1).atan2(l.to.0 - l.from.0);
    let ms = l.ms as f64;
    let arms = [aim + PI / 4.0, aim - PI / 4.0];
    if t < ms {
        // drawn thin, then held until it opens
        let f = t / ms;
        for (i, a) in arms.into_iter().enumerate() {
            let long = l.r * ease((f - 0.2 * i as f64) / 0.45);
            let (c, s) = (a.cos() * long, a.sin() * long);
            sliver(pen, (-c, -s), (c, s), 0.05 + 0.05 * f, 0.0, COLORS[2], 0.55 + 0.4 * f as f32);
        }
        pen.band(l.r * (1.5 - 0.5 * f) - 0.05, l.r * (1.5 - 0.5 * f), COLORS[2], 0.5 * f as f32);
        // the thread back to the blades that drew it
        let (bx, by) = (l.from.0 - l.to.0, l.from.1 - l.to.1);
        sliver(pen, (bx, by), (bx * 0.1, by * 0.1), 0.07, 0.0, COLORS[2], 0.5 * (1.0 - f as f32));
        return;
    }
    let after = t - ms;
    let fade = (1.0 - after / AFTER_MS[2] as f64).clamp(0.0, 1.0);
    let burst = ease(after / 90.0);
    for a in arms {
        let long = l.r * (1.0 + 0.25 * burst);
        let (c, s) = (a.cos() * long, a.sin() * long);
        sliver(pen, (-c, -s), (c, s), 0.75 * burst * fade.powf(1.6), 0.0, COLORS[2], fade as f32);
    }
    pen.disc(l.r * burst, COLORS[2], 0.22 * (fade * fade) as f32);
}

fn draw_still(pen: &mut Pen, l: &BladeLook, t: f64) {
    let ms = l.ms as f64;
    let a = stroke(l);
    let long = 2.5 + 0.06 * l.look.min(8) as f64;
    let end = (a.cos() * long, a.sin() * long);
    if t < ms {
        let f = t / ms;
        // the gleam on the blade as it's drawn
        let (bx, by) = (l.from.0 - l.to.0, l.from.1 - l.to.1);
        let gleam = (PI * f).sin();
        for (dx, dy, k) in [(1.0, 0.0, 1.0), (0.0, 1.0, 0.7)] {
            let d = 0.75 * gleam * k;
            sliver(pen, (bx - dx * d, by - dy * d), (bx + dx * d, by + dy * d), 0.13, 0.0, COLORS[3], gleam as f32);
        }
        // a hair of light where it will fall, the world drawing in to it
        sliver(pen, (-end.0, -end.1), (end.0, end.1), 0.035, 0.0, COLORS[3], 0.7 * f as f32);
        pen.band(1.7 * (1.0 - f) + 0.2, 1.7 * (1.0 - f) + 0.26, COLORS[3], 0.6 * f as f32);
        return;
    }
    let after = t - ms;
    let fade = (1.0 - after / AFTER_MS[3] as f64).clamp(0.0, 1.0);
    // through in an instant, then closing to a line
    let reach = ease(after / 60.0) * 2.0 - 1.0;
    sliver(pen, (-end.0, -end.1), (end.0 * reach, end.1 * reach), 0.85 * fade.powi(2) + 0.04, 0.16, COLORS[3], fade as f32);
    pen.disc(0.9 * ease(after / 80.0), 0xFFFFFF, 0.5 * fade.powi(4) as f32);
}

fn draw_storm(pen: &mut Pen, l: &BladeLook, t: f64) {
    let colors = storm_colors(l.look);
    // the cuts that strike, with lighter ones between them, more for a better jacket
    let more = 1 + (l.look >= 4) as u64 + (l.look >= 7) as u64;
    for i in 0..CUTS as u64 {
        let since = t - (OPEN_MS + i as i32 * STEP_MS) as f64;
        let (a, b) = cut_line(l, i);
        cut_stroke(pen, a, b, since, 0.34, colors[i as usize % 4]);
        for k in 0..more {
            let (a, b) = cut_line(l, 20 + i * 3 + k);
            cut_stroke(pen, a, b, since - 18.0 - 20.0 * k as f64, 0.14, colors[(i + k + 1) as usize % 4]);
        }
    }
    // a breath, then the last: a great cross over all of it
    let after = t - l.ms as f64;
    if after < 0.0 {
        return;
    }
    let fade = (1.0 - after / 520.0).clamp(0.0, 1.0);
    let turn = hash(l.seed, 5) * 0.5 + 0.55;
    for (k, a) in [turn, turn + FRAC_PI_2].into_iter().enumerate() {
        let long = l.r * 1.45;
        let end = (a.cos() * long, a.sin() * long);
        let reach = ease((after - 35.0 * k as f64) / 60.0) * 2.0 - 1.0;
        let color = if l.look == 9 { colors[k] } else { GOLD };
        sliver(pen, (-end.0, -end.1), (end.0 * reach, end.1 * reach), 0.95 * fade.powi(2) + 0.03, 0.0, color, fade as f32);
    }
    pen.disc(l.r, 0xFFFFFF, 0.4 * fade.powi(5) as f32);
}

/// A quick cut `since` ms old: through in a moment, then thinning away.
fn cut_stroke(pen: &mut Pen, a: Pt, b: Pt, since: f64, w: f64, rgb: u32) {
    if !(0.0..CUT_MS).contains(&since) {
        return;
    }
    let reach = ease(since / 55.0);
    let fade = 1.0 - since / CUT_MS;
    let tip = (a.0 + (b.0 - a.0) * reach, a.1 + (b.1 - a.1) * reach);
    sliver(pen, a, tip, w * fade + 0.02, w * 0.3, rgb, fade as f32);
}

// ---- the chain, over the head and at the feet ----

fn quad(r: &mut Renderer, p: [[f32; 2]; 4], rgb: u32, a: f32) {
    let white = r.white();
    for t in [[p[0], p[1], p[2]], [p[0], p[2], p[3]]] {
        r.triangle(white, t, [[0.5, 0.5]; 3], Tint::color(rgb, a.clamp(0.0, 1.0)));
    }
}

/// A slanted blade of a mark, `h` tall, its middle at (x, y).
fn mark(r: &mut Renderer, x: f32, y: f32, h: f32, w: f32, rgb: u32, a: f32) {
    let lean = 0.3 * h;
    quad(r, [[x + lean, y - h / 2.0], [x + w / 2.0, y], [x - lean, y + h / 2.0], [x - w / 2.0, y]], rgb, a);
}

/// A player's chain at (x, y), `z` tiles up at the middle of their sprite: a mark for each of the
/// cuts Thousand Cuts take, those in the chain lit in their arts' colours, the last pulsing white
/// once one more sets them off, and a line under them running down. `aim`: our own, the way we
/// aim and the art a cut would be now, shown at our feet.
#[allow(clippy::too_many_arguments)]
pub fn draw_chain(r: &mut Renderer, cam: &Camera, x: f64, y: f64, z: f64, chain: Option<&Chain>, aim: Option<(f64, i32)>, now: i32, alpha: f32) {
    if alpha <= 0.01 {
        return;
    }
    let (arts, left) = chain.and_then(|c| chain_of(c.stat).map(|(arts, ms)| (arts, ms - (now - c.since)))).filter(|c| c.1 > 0).unwrap_or((0, 0));
    let lit = arts.count_ones() as i32;
    let ready = lit == LINKS - 1;
    let pulse = 0.5 + 0.5 * (now as f32 * 0.014).sin();
    if let Some((angle, art)) = aim {
        let mut pen = Pen { cam, renderer: &mut *r, x, y, z: z - 0.45, dim: alpha };
        draw_aim(&mut pen, angle, art, arts & (1 << art) == 0, ready.then_some(pulse));
    }
    if lit == 0 {
        return;
    }
    let s = cam.scale as f32;
    let [cx, cy] = cam.to_screen(x, y, z);
    // over the condition icons that sit on top of the sprite
    let base = cy - 0.98 * s;
    let (h, w, gap) = (0.34 * s, 0.13 * s, 0.24 * s);
    let colors: Vec<u32> = (0..4).filter(|a| arts & (1 << a) != 0).map(|a| COLORS[a as usize]).collect();
    for i in 0..LINKS as usize {
        let mx = cx + (i as f32 - 1.0) * gap;
        mark(r, mx, base, h * 1.35, w * 1.9, 0x000000, 0.55 * alpha);
        match colors.get(i) {
            Some(&c) => {
                mark(r, mx, base, h * 1.5, w * 2.6, c, 0.25 * alpha);
                mark(r, mx, base, h, w, c, alpha);
                mark(r, mx, base, h * 0.7, w * 0.4, 0xFFFFFF, 0.9 * alpha);
            }
            None if ready => mark(r, mx, base, h, w, 0xFFFFFF, (0.2 + 0.6 * pulse) * alpha),
            None => mark(r, mx, base, h, w, 0x707080, 0.5 * alpha),
        }
    }
    let full = 0.72 * s;
    let (lx, ly, t) = (cx - full / 2.0, base + 0.25 * s, (left as f32 / CHAIN_MS as f32).clamp(0.0, 1.0));
    let bar = |w: f32| [[lx, ly], [lx + w, ly], [lx + w, ly + 0.045 * s], [lx, ly + 0.045 * s]];
    quad(r, bar(full), 0x000000, 0.5 * alpha);
    quad(r, bar(full * t), if ready { GOLD } else { 0xFFFFFF }, 0.9 * alpha);
}

/// At our own feet: an arc toward the aim in the colour of the art a cut would be now, with a point
/// the way the feet go against it (on, back, round both ways, or none standing still); faint if the
/// chain has that art already (not `fresh`), and under a second arc of gold, beating with `ready`, if
/// it would set off Thousand Cuts.
fn draw_aim(pen: &mut Pen, angle: f64, art: i32, fresh: bool, ready: Option<f32>) {
    const N: usize = 10;
    const SPAN: f64 = 0.5;
    let color = COLORS[art as usize];
    let al = if fresh { 0.75 } else { 0.22 };
    let arc = |pen: &mut Pen, r0: f64, r1: f64, rgb: u32, al: f32| {
        for i in 0..N {
            let at = |i: usize| angle - SPAN + 2.0 * SPAN * i as f64 / N as f64;
            let q = [pen.at(r1, at(i)), pen.at(r1, at(i + 1)), pen.at(r0, at(i + 1)), pen.at(r0, at(i))];
            pen.quad(q, rgb, al);
        }
    };
    arc(pen, 0.7, 0.78, color, al);
    if let (true, Some(pulse)) = (fresh, ready) {
        arc(pen, 0.86, 0.9, GOLD, 0.35 + 0.6 * pulse);
    }
    let points = match art {
        GALE => vec![[pen.at(1.02, angle), pen.at(0.8, angle - 0.13), pen.at(0.8, angle + 0.13)]],
        PARTING => vec![[pen.at(0.48, angle), pen.at(0.68, angle - 0.15), pen.at(0.68, angle + 0.15)]],
        WHIRL => [-1.0, 1.0].map(|s| [pen.at(0.74, angle + s * (SPAN + 0.26)), pen.at(0.85, angle + s * SPAN), pen.at(0.63, angle + s * SPAN)]).to_vec(),
        _ => Vec::new(),
    };
    for t in points {
        pen.tri(t, color, al);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_feet_choose_the_art() {
        // as the server's BladeArtsTests has them, aiming east
        for (x, y, art) in [(1.0, 0.0, GALE), (0.7, 0.7, GALE), (0.0, 1.0, WHIRL), (0.0, -1.0, WHIRL), (0.3, 1.0, WHIRL), (-1.0, 0.0, PARTING), (-0.7, -0.7, PARTING)] {
            assert_eq!(art_of(Some(f64::atan2(y, x)), 0.0), art, "({x}, {y})");
        }
        assert_eq!(art_of(None, 0.0), STILL);
        // and whichever way round the angles come
        assert_eq!(art_of(Some(PI - 0.1), -PI + 0.1), GALE);
    }

    #[test]
    fn the_stat_holds_the_chain() {
        // the server's Player.BladesStat(0b0101, 8, 4000)
        assert_eq!(chain_of(1 | 0b0101 << 1 | 8 << 5 | 40 << 9), Some((0b0101, 4000)));
        assert_eq!(chain_of(0), None);
    }

    #[test]
    fn the_cuts_cross_the_circle() {
        let l = BladeLook { kind: STORM, id: 1, mine: true, start: 0, ms: 930, from: (0.0, 0.0), to: (5.0, 5.0), r: 4.0, look: 8, seed: 77, z: 0.0, level: 0, dim: 1.0 };
        for i in 0..50 {
            let (a, b) = cut_line(&l, i);
            let middle = ((a.0 + b.0) / 2.0, (a.1 + b.1) / 2.0);
            assert!(middle.0.hypot(middle.1) < 0.6 * l.r && (a.0 - b.0).hypot(a.1 - b.1) > l.r, "cut {i}");
        }
    }
}
