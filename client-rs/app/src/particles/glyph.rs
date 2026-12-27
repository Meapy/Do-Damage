//! The Adept's glyphs (the server's `Player.Glyph.cs`): the line of light they draw as they run, and
//! the glyphs its loops close into.
//!
//! The line isn't sent: while a player has the `GLYPH` stat (`GlyphStat`) each frame's position is
//! another point of it (`Line::walk`), the oldest dropped past its length. It's drawn on the ground,
//! thin and fading at its far end, brighter with each glyph closed, with a heart of gold once the
//! next is the Grand Glyph. Our own has a ring round our feet too, running down with its time. It
//! matters to whoever draws it, so our own shows even with particles off.
//!
//! `ShowEffect` 41 looks 125 and 126 (`relic::look`), the Adept in `target_object_id`:
//!
//! - 125, a glyph closed: `pos1` where the line crossed, `duration` how much line it took in
//!   hundredths of a tile, `pos2.x` the radius of a circle of its size, `object_type` the quill's look
//!   + 16 x which glyph of the cast it was (0 a line tied off when its time ran out) + 128 for the
//!   Grand Glyph. The loop is found again in the line we drew (`find_loop`); one we didn't see drawn
//!   is a circle. It fills with light, a star drawn inside it corner to corner (five points, seven,
//!   then nine; the Grand Glyph's with a second border of gold), then flares as it strikes
//!   `STRIKE_MS` later, and fades. Each chimes, a step higher than the last (`lute.rs`).
//! - 126, the line ended with nothing in it: it fades (as it does when the stat goes).
//!
//! The untiered quills' looks: the Plumed Serpent's throws feathers (`SERPENT`), the ground the
//! Devil's Signature runs over burns (`DEVIL`, `Cinder`, from our own line of it), Nevermore's glyphs
//! stay as pools of ink (`RAVEN`) and the Last Archivist's send up motes that heal (`ARCHIVIST`).
//! The Stolen Dawn's are aurora, green round a violet heart (`DAWN`).

use super::relic::{look, mix, DecalKind, Pen};
use super::{Motion, Particle, Particles};
use crate::lute::Cue;
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::Renderer;
use bsk_world::World;
use std::f64::consts::TAU;

/// The quills' colours: T0 to T8, then the untiered ones' looks (the server's `Player.QuillColors`).
pub const COLORS: [u32; 14] = [
    0xC8D8FF, 0x8FE0C8, 0xFFB870, 0x70C8FF, 0xC890FF, 0xFF80B0, 0x70FFD0, 0xFFD860, 0xB8A0FF, 0x38E070, 0xFF4A28, 0x8068E0, 0xFFF0C8,
    0xA0FFC8,
];
const SERPENT: usize = 9;
const DEVIL: usize = 10;
const RAVEN: usize = 11;
const ARCHIVIST: usize = 12;
const DAWN: usize = 13;
/// The glyphs a cast can close, what each one after the first adds and what a line tied off does,
/// percent (the server's `GlyphMax`, `GlyphStepPercent`, `GlyphKnotPercent`).
pub const MOST: i32 = 3;
pub const STEP_PERCENT: i32 = 30;
pub const KNOT_PERCENT: i32 = 60;
/// How long a glyph flares before it strikes (the server's `GlyphStrikeMs`).
const STRIKE_MS: i32 = 120;
const GLYPH_MS: i32 = 900;
const GRAND_MS: i32 = 1500;
const FADE_MS: i32 = 350;
/// How long the Devil's Signature's ground burns (the server's `CinderMs`), and Nevermore's ink
/// stays (its `linger`) and hurts (`GlyphPulseMs`).
const CINDER_MS: i32 = 3000;
const INK_MS: i32 = 3000;
const PULSE_MS: i32 = 500;
/// How far apart the fires are, tiles, and how often each throws up a flame.
const CINDER_GAP: f64 = 0.4;
const FLAME_MS: i32 = 220;
const MAX_CINDERS: usize = 400;
const GOLD: u32 = 0xFFD860;
/// How far a point of the line is from the one before, at least, tiles.
const SPACING: f64 = 0.12;
/// Further than this in a frame is a jump, not a step.
const JUMP: f64 = 4.0;
/// Our own steps are drawn before the server has them, so the line is kept a little longer.
const SLACK: f64 = 2.0;
const MAX_LOOKS: usize = 24;

type Pt = (f64, f64);

/// What the `GLYPH` stat holds (the server's `Player.GlyphStat`): the glyphs closed, the quill's look
/// (its tier, or an untiered one's), how long the line may be, whether the next glyph is the Grand
/// Glyph, and the time left as it was sent.
#[derive(Clone, Copy, Debug, PartialEq)]
struct GlyphStat {
    closed: i32,
    look: usize,
    reach: f64,
    grand_next: bool,
    left: i32,
}

impl GlyphStat {
    fn read(stat: i32) -> Option<Self> {
        (stat & 1 == 1).then(|| GlyphStat {
            closed: (stat >> 1) & 7,
            look: ((stat >> 4) & 15) as usize % COLORS.len(),
            reach: ((stat >> 8) & 255) as f64,
            grand_next: stat & (1 << 16) != 0,
            left: ((stat >> 17) & 255) * 100,
        })
    }

    fn of(obj: &bsk_world::GameObj) -> Option<(i32, Self)> {
        let stat = obj.stat_int(bsk_proto::stat::GLYPH)?;
        Some((stat, Self::read(stat)?))
    }
}

/// A line being drawn, or one that's done and fading (`ended`).
#[derive(Clone, Debug)]
pub(super) struct Line {
    id: i32,
    points: Vec<Pt>,
    /// The stat as it last was, and when it came and its time runs out.
    stat: i32,
    s: GlyphStat,
    since: i32,
    until: i32,
    z: f64,
    level: u8,
    dim: f32,
    ended: Option<i32>,
}

/// A glyph on the ground.
#[derive(Clone, Debug)]
pub(super) struct GlyphLook {
    mine: bool,
    shape: Vec<Pt>,
    centre: Pt,
    color: u32,
    look: usize,
    closed: i32,
    grand: bool,
    start: i32,
    z: f64,
    level: u8,
    dim: f32,
}

impl GlyphLook {
    /// How long it's on the ground: the light, then Nevermore's ink.
    fn ms(&self) -> i32 {
        let light = if self.grand { GRAND_MS } else { GLYPH_MS };
        if self.look == RAVEN { light.max(STRIKE_MS + INK_MS) } else { light }
    }
}

/// A fire on the ground behind a Devil's Signature.
#[derive(Clone, Debug)]
pub(super) struct Cinder {
    id: i32,
    at: Pt,
    start: i32,
    flame: i32,
    z: f64,
    level: u8,
    dim: f32,
}

fn dist(a: Pt, b: Pt) -> f64 {
    (a.0 - b.0).hypot(a.1 - b.1)
}

fn length(line: &[Pt]) -> f64 {
    line.windows(2).map(|w| dist(w[0], w[1])).sum()
}

/// The loop the server closed, in the line as we drew it: from a point near `at` (where it crossed),
/// along about `len` tiles, back to another near it; their places in the line. A line tied off
/// (`knot`) ends near `at` and isn't back at its start. None if we have no such stretch.
fn find_loop(line: &[Pt], at: Pt, len: f64, knot: bool) -> Option<(usize, usize)> {
    let mut along = vec![0.0; line.len()];
    for i in 1..line.len() {
        along[i] = along[i - 1] + dist(line[i - 1], line[i]);
    }
    let mut best = None;
    let mut least = if knot { 3.0 } else { 3.5 };
    for j in (1..line.len()).rev() {
        let end = dist(line[j], at);
        if end > 1.6 {
            continue;
        }
        for i in (0..j).rev() {
            let walked = along[j] - along[i];
            if walked > len + 2.0 {
                break;
            }
            let start = if knot { 0.0 } else { dist(line[i], at) };
            let off = end + start + (walked - len).abs() * 0.6;
            if off < least {
                (best, least) = (Some((i, j)), off);
            }
        }
    }
    best
}

/// `n` points evenly spaced along the closed `shape`, the first at its start.
fn around(shape: &[Pt], n: usize) -> Vec<Pt> {
    let mut closed = shape.to_vec();
    closed.push(shape[0]);
    let step = length(&closed) / n as f64;
    let (mut out, mut walked, mut next) = (Vec::with_capacity(n), 0.0, 0.0);
    for w in closed.windows(2) {
        let d = dist(w[0], w[1]);
        while out.len() < n && next <= walked + d {
            let t = if d > 1e-9 { (next - walked) / d } else { 0.0 };
            out.push((w[0].0 + (w[1].0 - w[0].0) * t, w[0].1 + (w[1].1 - w[0].1) * t));
            next += step;
        }
        walked += d;
    }
    out
}

impl Particles {
    /// Everyone's lines a frame on: each Adept drawing walks theirs to where they are now.
    pub(super) fn glyph_update(&mut self, world: &World, now: i32) {
        for obj in world.objects.values() {
            let Some((stat, s)) = GlyphStat::of(obj) else { continue };
            let mine = Some(obj.id) == world.me;
            let z = obj.z;
            let level = world.levels.as_ref().map_or(0, |l| ((z + 0.01) / l.height).floor().max(0.0) as u8);
            let dim = if mine { 1.0 } else { self.others };
            let here = (obj.x, obj.y);
            let line = match self.lines.iter().position(|l| l.id == obj.id && l.ended.is_none()) {
                Some(i) => &mut self.lines[i],
                None => {
                    self.lines.push(Line { id: obj.id, points: vec![here], stat, s, since: now, until: now + s.left, z, level, dim, ended: None });
                    continue;
                }
            };
            if line.stat != stat {
                (line.stat, line.s, line.since, line.until) = (stat, s, now, now + s.left);
            }
            (line.z, line.level, line.dim) = (z, level, dim);
            line.walk(here);
            if s.look == DEVIL && self.cinders.len() < MAX_CINDERS && self.cinders.iter().rev().find(|c| c.id == obj.id).is_none_or(|c| dist(c.at, here) >= CINDER_GAP) {
                self.cinders.push(Cinder { id: obj.id, at: here, start: now, flame: now, z, level, dim });
            }
        }
        for l in self.lines.iter_mut().filter(|l| l.ended.is_none()) {
            if world.objects.get(&l.id).and_then(GlyphStat::of).is_none() {
                l.ended = Some(now);
            }
        }
        self.lines.retain(|l| l.ended.is_none_or(|t| now < t + FADE_MS));
        self.glyphs.retain(|g| now < g.start + g.ms());
        self.cinders.retain(|c| now < c.start + CINDER_MS);
        // the fires' flames
        let due: Vec<(Pt, f32)> = self.cinders.iter_mut().filter(|c| now >= c.flame).map(|c| {
            c.flame = now + FLAME_MS;
            (c.at, c.dim)
        }).collect();
        for ((x, y), dim) in due {
            self.muting = 1.0 - dim;
            self.flames(x, y, 0.22, 1, &[0xFF4A28, 0xFF8A30, 0xFFC040], 120.0, 1.6, 420, FLAME_MS);
        }
        self.muting = 0.0;
    }

    /// Looks 125 and 126 (`relic` hands them here).
    pub(super) fn glyph_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let id = e.target_object_id;
        let at = (e.pos1.x as f64, e.pos1.y as f64);
        // the newest line of theirs: the stat may have gone already, with the last glyph's message
        let line = self.lines.iter().rposition(|l| l.id == id);
        if which == look::GLYPH_FADE {
            if let Some(i) = line {
                self.lines[i].ended.get_or_insert(now);
            }
            return;
        }
        let closed = ((e.object_type >> 4) & 7) as i32;
        let grand = e.object_type & 128 != 0;
        let quill = (e.object_type & 15) as usize % COLORS.len();
        let color = e.color & 0xFF_FFFF;
        let size = (e.pos2.x as f64).clamp(0.5, 6.0);
        let mut shape = Vec::new();
        if let Some(i) = line {
            let l = &mut self.lines[i];
            if let Some((from, to)) = find_loop(&l.points, at, e.duration as f64 / 100.0, closed == 0) {
                shape = l.points[from..=to].to_vec();
                // what's left of the line starts where it crossed
                l.points.drain(..to);
            }
        }
        if shape.len() < 3 {
            let centre = world.objects.get(&id).map_or(at, |o| (o.x, o.y));
            shape = (0..24).map(|i| i as f64 / 24.0 * TAU).map(|a| (centre.0 + size * a.cos(), centre.1 + size * a.sin())).collect();
        }
        let mine = Some(id) == world.me;
        let dim = 1.0 - self.muting;
        let (z, level) = self.here;
        let rim = around(&shape, 24);
        let centre = (rim.iter().map(|p| p.0).sum::<f64>() / rim.len() as f64, rim.iter().map(|p| p.1).sum::<f64>() / rim.len() as f64);
        if self.glyphs.len() >= MAX_LOOKS {
            self.glyphs.remove(0);
        }
        self.glyphs.push(GlyphLook { mine, shape, centre, color, look: quill, closed, grand, start: now, z, level, dim });
        self.cue(Cue::Glyph { closed, grand, other: !mine });
        self.glyph_burst(&rim, centre, size, color, quill, grand, now);
    }

    /// The glyph striking: sparks off its rim, light rising out of it, what the untiered quills'
    /// throw up, and the Grand Glyph's ring.
    #[allow(clippy::too_many_arguments)]
    fn glyph_burst(&mut self, rim: &[Pt], centre: Pt, size: f64, color: u32, quill: usize, grand: bool, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.5);
        for (i, p) in rim.iter().enumerate() {
            let c = if grand && i % 2 == 0 { GOLD } else if i % 3 == 0 { 0xFFFFFF } else { light };
            let rise = 0.0016 + 0.0016 * self.random();
            let mut s = Particle::new(p.0, p.1, 0.1, c, 110.0, 420 + (self.random() * 260.0) as i32, Motion::Spark).moving(
                (centre.0 - p.0) * 0.0005,
                (centre.1 - p.1) * 0.0005,
                if grand { rise * 1.5 } else { rise },
            );
            s.delay = STRIKE_MS;
            s.fade = true;
            self.add(s);
        }
        // the light at its middle
        for (s, c, life) in [(700.0, color, 220), (380.0, 0xFFFFFF, 130)] {
            let mut p = Particle::new(centre.0, centre.1, 0.4, c, s * if grand { 1.5 } else { 1.0 }, life, Motion::Spark);
            p.delay = STRIKE_MS;
            self.add(p);
        }
        match quill {
            SERPENT => self.debris(centre.0, centre.1, 10, &[0x58F088, 0xFF6048, 0xFFD850], 110.0, size * 1.2, 5.0, 800, STRIKE_MS),
            DEVIL => self.flames(centre.0, centre.1, size * 0.8, 16, &[0xFF4A28, 0xFF8A30, 0xFFC040], 170.0, 2.6, 520, 200),
            RAVEN => self.debris(centre.0, centre.1, 12, &[0x1E1A30, 0x4A4470, 0x8068E0], 110.0, size * 1.2, 4.0, 700, STRIKE_MS),
            // the healing going up where they stand
            ARCHIVIST => self.flames(centre.0, centre.1, size, 18, &[0xFFF6DC, 0xFF9CB0, 0x9CFFB0], 100.0, 1.5, 1000, 450),
            // the light it takes, going up as aurora
            DAWN => self.flames(centre.0, centre.1, size * 0.9, 16, &[0x8EFFC4, 0x40D898, 0xB07CFF], 120.0, 2.4, 800, 300),
            _ => {}
        }
        if grand {
            self.decal(DecalKind::Ring, centre.0, centre.1, size * 1.5, GOLD, now + STRIKE_MS, 420, None);
            self.decal(DecalKind::Ring, centre.0, centre.1, size * 1.1, light, now + STRIKE_MS + 70, 380, None);
            self.debris(centre.0, centre.1, 14, &[GOLD, light, color], 80.0, size, 6.0, 700, STRIKE_MS);
        }
    }

    /// The lines and the glyphs on floor `level` (0 the map), on the ground.
    pub(super) fn draw_glyphs(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        let now = self.now;
        for c in self.cinders.iter().filter(|c| c.level == level && (!self.disabled || c.dim >= 1.0)) {
            let t = (now - c.start) as f64;
            let fade = (t / 150.0).min((CINDER_MS as f64 - t) / 500.0).clamp(0.0, 1.0) as f32;
            let flick = 0.8 + 0.2 * (now as f64 * 0.013 + c.at.0 * 7.0 + c.at.1 * 5.0).sin();
            let mut pen = Pen { cam, renderer: &mut *renderer, x: c.at.0, y: c.at.1, z: c.z, dim: c.dim };
            pen.disc(0.5, 0xFF4A28, 0.16 * fade);
            pen.disc(0.27 * flick, 0xFF6A20, 0.5 * fade);
            pen.disc(0.12 * flick, 0xFFD060, 0.8 * fade);
        }
        for g in self.glyphs.iter().filter(|g| g.level == level && (g.mine || !self.disabled)) {
            let mut pen = Pen { cam, renderer: &mut *renderer, x: g.centre.0, y: g.centre.1, z: g.z, dim: g.dim };
            draw_glyph(&mut pen, g, now);
        }
        for l in self.lines.iter().filter(|l| l.level == level && (!self.disabled || l.dim >= 1.0)) {
            let left = l.ended.map_or(1.0, |t| 1.0 - (now - t) as f32 / FADE_MS as f32).clamp(0.0, 1.0);
            let Some(&head) = l.points.last() else { continue };
            let mut pen = Pen { cam, renderer: &mut *renderer, x: head.0, y: head.1, z: l.z, dim: l.dim * left };
            draw_line(&mut pen, l, now);
            // the time our own has left, round our feet
            if l.ended.is_none() && l.dim >= 1.0 && l.until > now {
                let full = (l.until - l.since).max(1) as f64;
                draw_time(&mut pen, (l.until - now) as f64 / full, if l.s.grand_next { GOLD } else { COLORS[l.s.look] });
            }
        }
    }

    /// `--effect 325` and `326` (tests): a line run round us and its Grand Glyph, the Quill of the
    /// First Word's and each untiered quill's by turns, 3.5 s each; 326 a first glyph.
    pub(super) fn test_glyph(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let grand = which == look::GLYPH;
        let closed = if grand { 3 } else { 1 };
        let quill = 8 + (now / 3500).rem_euclid(6) as usize;
        // one at a time: it comes every half second
        if self.glyphs.iter().any(|g| now - g.start < 3400) {
            return;
        }
        let points: Vec<Pt> = (0..=80)
            .map(|i| i as f64 / 80.0 * TAU)
            .map(|a| (me.x + (2.6 + 0.35 * (3.0 * a).sin()) * a.cos(), me.y + (2.6 + 0.35 * (3.0 * a).sin()) * a.sin()))
            .collect();
        let (len, at) = (length(&points), points[0]);
        let (z, level) = self.here;
        let s = GlyphStat { closed: closed - 1, look: quill, reach: 24.0, grand_next: grand, left: 0 };
        self.lines.push(Line { id: me.id, points, stat: 0, s, since: now, until: now, z, level, dim: 1.0, ended: Some(now) });
        let e = ShowEffect {
            effect_type: 41,
            target_object_id: me.id,
            pos1: bsk_proto::WorldPos { x: at.0 as f32, y: at.1 as f32 },
            pos2: bsk_proto::WorldPos { x: 2.6, y: look::GLYPH as f32 },
            color: 0xFF00_0000 | COLORS[quill],
            duration: (len * 100.0) as i32,
            object_type: quill as u16 + 16 * closed as u16 + if grand { 128 } else { 0 },
            source_id: Some(me.id),
        };
        self.relic(&e, world, now);
    }
}

/// The star in a cast's `closed`th glyph: its points (five, two more for each glyph up to eleven),
/// and how many on each stroke goes. Always an odd number, drawn in one unbroken stroke.
fn star(closed: i32) -> (usize, usize) {
    let n = 3 + 2 * closed.clamp(1, 4) as usize;
    (n, n / 2)
}

impl Line {
    fn walk(&mut self, to: Pt) {
        let step = self.points.last().map_or(f64::MAX, |&p| dist(p, to));
        if step > JUMP {
            self.points.clear();
        }
        if step >= SPACING {
            self.points.push(to);
        }
        let mut over = length(&self.points) - self.s.reach - SLACK;
        let mut gone = 0;
        while over > 0.0 && gone + 2 < self.points.len() {
            over -= dist(self.points[gone], self.points[gone + 1]);
            gone += 1;
        }
        self.points.drain(..gone);
    }
}

/// A band `w(i)` wide along `line` (world tiles), each piece as strong as `alpha(i)`; its pieces
/// meet at the corners, so see-through light has no seams.
fn ribbon(pen: &mut Pen, line: &[Pt], closed: bool, w: impl Fn(usize) -> f64, rgb: u32, alpha: impl Fn(usize) -> f32) {
    let n = line.len();
    if n < 2 {
        return;
    }
    let side = |i: usize| -> (Pt, Pt) {
        let (a, b) = if closed { (line[(i + n - 1) % n], line[(i + 1) % n]) } else { (line[i.saturating_sub(1)], line[(i + 1).min(n - 1)]) };
        let d = dist(a, b).max(1e-6);
        let (nx, ny) = (-(b.1 - a.1) / d * w(i) / 2.0, (b.0 - a.0) / d * w(i) / 2.0);
        ((line[i].0 + nx, line[i].1 + ny), (line[i].0 - nx, line[i].1 - ny))
    };
    for i in 0..if closed { n } else { n - 1 } {
        let j = (i + 1) % n;
        let ((l0, r0), (l1, r1)) = (side(i), side(j));
        let at = |p: Pt| pen.pt(p.0 - pen.x, p.1 - pen.y);
        let q = [at(l0), at(l1), at(r1), at(r0)];
        pen.quad(q, rgb, alpha(i));
    }
}

/// What's left of our line's time: an arc round our feet, running down.
fn draw_time(pen: &mut Pen, left: f64, rgb: u32) {
    const SIDES: usize = 36;
    let at = |i: usize| (i as f64 / SIDES as f64 - 0.25) * TAU;
    let n = (left.clamp(0.0, 1.0) * SIDES as f64).ceil() as usize;
    for i in 0..SIDES {
        let (a, b) = (at(i), at(i + 1));
        let (w, alpha) = if i < n { (0.07, 0.9) } else { (0.04, 0.2) };
        pen.line((0.62 * a.cos(), 0.62 * a.sin()), (0.62 * b.cos(), 0.62 * b.sin()), w, rgb, alpha);
    }
}

/// The line as it's drawn: a glow, a ribbon of the quill's colour with a white heart (black for
/// Nevermore's ink, gold once the next is the Grand Glyph), thin and faint at its far end, little strokes of writing along it, and
/// the nib's light at its head.
fn draw_line(pen: &mut Pen, l: &Line, now: i32) {
    let color = COLORS[l.s.look];
    let total = length(&l.points);
    let mut along = Vec::with_capacity(l.points.len());
    let mut walked = 0.0;
    for (i, p) in l.points.iter().enumerate() {
        walked += if i == 0 { 0.0 } else { dist(l.points[i - 1], *p) };
        along.push(walked);
    }
    // the far end going: the last of it as the line reaches its full length
    let fade_len = (l.s.reach * 0.25).max(1.0);
    let gone = (total - l.s.reach).max(0.0);
    let live = |i: usize| ((along[i] - gone) / fade_len).clamp(0.0, 1.0).max(if gone > 0.0 { 0.0 } else { 0.35 });
    let heart = match l.s.look {
        _ if l.s.grand_next => GOLD,
        RAVEN => 0x1A1028,
        DEVIL => 0xFFD060,
        DAWN => 0x7030D0,
        _ => 0xFFFFFF,
    };
    let k = 1.0 + 0.2 * l.s.closed.min(3) as f64;
    let shimmer = |i: usize| 0.85 + 0.15 * (now as f64 * 0.012 - along[i] * 2.2).sin();
    ribbon(pen, &l.points, false, |i| 0.6 * k * live(i), color, |i| 0.2 * live(i) as f32);
    ribbon(pen, &l.points, false, |i| 0.24 * k * live(i), color, |i| (0.75 * live(i) * shimmer(i)) as f32);
    ribbon(pen, &l.points, false, |i| 0.09 * k * live(i), heart, |i| (0.95 * live(i)) as f32);
    // writing beside it: a stroke each tile or so, to either side in turn
    let mut next = 0.6;
    let mut odd = false;
    for i in 1..l.points.len() {
        if along[i] < next {
            continue;
        }
        next = along[i] + 0.9;
        odd = !odd;
        let (a, b) = (l.points[i - 1], l.points[i]);
        let d = dist(a, b).max(1e-6);
        let s = if odd { 1.0 } else { -1.0 };
        let (nx, ny) = (-(b.1 - a.1) / d * s, (b.0 - a.0) / d * s);
        let (ox, oy) = (b.0 - pen.x, b.1 - pen.y);
        let alpha = 0.6 * live(i) as f32;
        pen.line((ox + nx * 0.22, oy + ny * 0.22), (ox + nx * 0.42, oy + ny * 0.42), 0.07, color, alpha);
        pen.line((ox + nx * 0.42, oy + ny * 0.42), (ox + nx * 0.42 + ny * 0.16, oy + ny * 0.42 - nx * 0.16), 0.07, color, alpha);
    }
    if l.ended.is_none() {
        let beat = 0.5 + 0.5 * (now as f64 * 0.02).sin();
        pen.disc(0.34 + 0.06 * beat, color, 0.25);
        pen.disc(0.14, heart, 0.8);
    }
}

/// A glyph: its border, the star drawn inside it corner to corner, light filling it as it strikes.
fn draw_glyph(pen: &mut Pen, g: &GlyphLook, now: i32) {
    let t = (now - g.start) as f64;
    let grand = g.grand;
    let life = if grand { GRAND_MS } else { GLYPH_MS } as f64;
    let fade = (1.0 - t / life).clamp(0.0, 1.0).powf(0.8) as f32;
    // a line tied off is fainter
    let strong = if g.closed == 0 { 0.6 } else { 1.0 } * fade;
    let flare = if t < STRIKE_MS as f64 { 0.4 * t / STRIKE_MS as f64 } else { (1.0 - (t - STRIKE_MS as f64) / 260.0).max(0.0) } as f32;
    let light = mix(g.color, 0xFFFFFF, 0.5);
    let rim = around(&g.shape, 40);
    let off = |p: Pt| (p.0 - g.centre.0, p.1 - g.centre.1);
    if g.look == RAVEN && t >= STRIKE_MS as f64 {
        // the ink it leaves: black, its edge and a ripple violet with each of its pulses
        let wet = t - STRIKE_MS as f64;
        let a = (wet / 120.0).min((INK_MS as f64 - wet) / 400.0).clamp(0.0, 1.0) as f32;
        let beat = 1.0 - (wet % PULSE_MS as f64) / PULSE_MS as f64;
        for i in 0..rim.len() {
            let (p, q) = (off(rim[i]), off(rim[(i + 1) % rim.len()]));
            pen.tri([pen.pt(0.0, 0.0), pen.pt(p.0, p.1), pen.pt(q.0, q.1)], 0x120C1E, 0.62 * a);
            let k = 1.0 - beat;
            pen.line((p.0 * k, p.1 * k), (q.0 * k, q.1 * k), 0.07, 0x8068E0, 0.5 * beat as f32 * a);
        }
        ribbon(pen, &rim, true, |_| 0.16, 0x8068E0, |_| (0.35 + 0.35 * beat as f32) * a);
    }
    for i in 0..rim.len() {
        let (a, b) = (off(rim[i]), off(rim[(i + 1) % rim.len()]));
        let tri = [pen.pt(0.0, 0.0), pen.pt(a.0, a.1), pen.pt(b.0, b.1)];
        pen.tri(tri, g.color, 0.16 * strong + 0.3 * flare * strong);
        pen.tri(tri, 0xFFFFFF, 0.35 * flare * strong);
    }
    let edge = if grand { GOLD } else { g.color };
    ribbon(pen, &rim, true, |_| 0.5, edge, |_| 0.2 * strong);
    ribbon(pen, &rim, true, |_| 0.18, edge, |_| 0.85 * strong);
    ribbon(pen, &rim, true, |_| 0.07, 0xFFFFFF, |_| 0.9 * strong);
    // the star: its points on the border, each stroke drawn in turn as the glyph flares
    let (n, skip) = star(g.closed);
    let corners = around(&g.shape, n);
    let drawn = (t / (STRIKE_MS as f64 * 1.5)).clamp(0.0, 1.0);
    for i in 0..n {
        let (a, b) = (off(corners[i]), off(corners[(i + skip) % n]));
        let b = (a.0 + (b.0 - a.0) * drawn, a.1 + (b.1 - a.1) * drawn);
        pen.line(a, b, 0.2, g.color, 0.25 * strong);
        pen.line(a, b, 0.08, light, 0.8 * strong);
        pen.disc_at(a.0, a.1, 0.16, if grand { GOLD } else { light }, 0.9 * strong);
    }
    if grand {
        // a second border inside the first
        let inner: Vec<Pt> = rim.iter().map(|&p| off(p)).map(|p| (g.centre.0 + p.0 * 0.82, g.centre.1 + p.1 * 0.82)).collect();
        ribbon(pen, &inner, true, |_| 0.08, GOLD, |_| 0.7 * strong);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn circle(r: f64, turns: f64, step: f64) -> Vec<Pt> {
        let n = (turns * TAU * r / step) as usize;
        (0..=n).map(|i| i as f64 * step / r).map(|a| (r * a.cos(), r * a.sin())).collect()
    }

    #[test]
    fn the_stat_holds_the_line() {
        // the server's Player.GlyphStat(2, 8, 24, true, 3500)
        let want = GlyphStat { closed: 2, look: 8, reach: 24.0, grand_next: true, left: 3500 };
        assert_eq!(GlyphStat::read(1 + 2 * 2 + 16 * 8 + 256 * 24 + 65536 + 131072 * 35), Some(want));
        assert_eq!(GlyphStat::read(0), None);
    }

    #[test]
    fn the_loop_is_found_in_our_line() {
        // a run up, a lap closed at (2, 0), and on past it: ahead of the server, as our own line is
        let mut line: Vec<Pt> = (0..20).map(|i| (2.0, -4.0 + i as f64 * 0.2)).collect();
        line.extend(circle(2.0, 1.1, 0.2));
        let (i, j) = find_loop(&line, (2.0, 0.1), 2.0 * TAU, false).expect("a loop");
        assert!(dist(line[i], line[j]) < 1.0, "{:?} {:?}", line[i], line[j]);
        assert!((length(&line[i..=j]) - 2.0 * TAU).abs() < 1.5);
        assert_eq!(find_loop(&line[..20], (2.0, 0.1), 2.0 * TAU, false), None, "only the run up");
        // tied off: all but the run on
        let half = circle(3.0, 0.6, 0.2);
        let (i, j) = find_loop(&half, *half.last().unwrap(), length(&half), true).expect("a knot");
        assert!(i < 3 && j > half.len() - 4);
    }

    #[test]
    fn the_line_keeps_its_length() {
        let s = GlyphStat { closed: 0, look: 0, reach: 16.0, grand_next: false, left: 4000 };
        let mut l = Line { id: 1, points: vec![(0.0, 0.0)], stat: 1, s, since: 0, until: 4000, z: 0.0, level: 0, dim: 1.0, ended: None };
        for i in 1..300 {
            l.walk((i as f64 * 0.15, 0.0));
        }
        assert!(length(&l.points) <= 16.0 + SLACK + 0.01);
        assert!(length(&l.points) > 16.0);
        // a teleport starts it again
        l.walk((200.0, 0.0));
        assert_eq!(l.points.len(), 1);
    }

    #[test]
    fn stars_are_one_stroke_of_odd_points() {
        for closed in 0..=7 {
            let (n, skip) = star(closed);
            assert!(n % 2 == 1 && skip == n / 2, "glyph {closed}: {n} points, {skip} on");
        }
    }

    #[test]
    fn a_star_has_its_points_spread_round() {
        let shape = circle(2.0, 0.99, 0.1);
        let five = around(&shape, 5);
        assert_eq!(five.len(), 5);
        let side = dist(five[0], five[1]);
        assert!(five.windows(2).all(|w| (dist(w[0], w[1]) - side).abs() < 0.2));
    }
}
