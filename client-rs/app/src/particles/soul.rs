//! The Palemaster's pale hand and the souls it drags out (the server's `Player.PaleHand.cs` and
//! `PaleSoul.cs`). `ShowEffect` 41 look 138 (`relic::look::SOUL`), in the graft's colour, the
//! Palemaster in `source_id`; `object_type` is what happens + 16 x the graft's tier:
//!
//! - 0, the hand flies from the Palemaster to the target (or pos1, finding nobody) over `duration` ms,
//!   opening, a thread of light behind it back to them;
//! - 1, it closes on the target and drags its soul to pos1, where it stays `duration` ms;
//! - 2, the soul at pos1 snaps back to the target;
//! - 3, the soul at pos1 tears, and bursts pos2.x tiles across round the target;
//! - 4, the hand leaps from pos1 to the target over `duration` ms.
//!
//! The soul itself is an object (`<PaleSoul/>`), drawn by `view::draw_soul` as a ghost of its body in
//! the graft's colour (the SOUL_LOOK stat), coming apart down the middle as it nears tearing, with a
//! cord to its body (`draw_cord`) that frays in its last second.

use super::relic::{look, mix, DecalKind};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;

const WHITE: u32 = 0xFFFFFF;
/// The dark round the hand and the cord, so they're told apart from any ground.
const INK: u32 = 0x120E1C;
/// How long a soul takes from its body to where it's dragged, ms.
pub const DRAG_MS: i32 = 240;
/// The hand's last moment once it has let go or found nobody, ms.
const LETS_GO: i32 = 160;
/// How long before it snaps back a soul's cord frays, ms.
const FRAYS: i32 = 1000;
const MAX_HANDS: usize = 24;
const MAX_RIPS: usize = 48;

/// A hand on its way.
#[derive(Clone, Copy, Debug)]
pub(super) struct HandLook {
    /// The Palemaster its thread runs back to, if we see them.
    who: Option<i32>,
    /// Who it's after (it follows them), and where they were.
    target: Option<i32>,
    from: (f64, f64),
    to: (f64, f64),
    z: f64,
    start: i32,
    ms: i32,
    color: u32,
    size: f64,
    /// Closed round a soul, dragging it.
    drags: bool,
    dim: f32,
}

/// A soul's time out of its body, for its ghost and cord.
#[derive(Clone, Copy, Debug)]
pub struct Rip {
    body: i32,
    pub start: i32,
    pub until: i32,
}

fn ease(t: f64) -> f64 {
    1.0 - (1.0 - t.clamp(0.0, 1.0)).powi(3)
}

impl Particles {
    /// Look 138 (`relic` hands it here).
    pub(super) fn soul_look(&mut self, e: &ShowEffect, world: &World, now: i32) {
        let color = e.color & 0xFF_FFFF;
        let tier = (e.object_type / 16).min(8);
        let spot = (e.pos1.x as f64, e.pos1.y as f64);
        let at = |id: i32| world.objects.get(&id).map(|o| (o.x, o.y));
        let id = e.target_object_id;
        let light = mix(color, WHITE, 0.6);
        let size = 1.15 + 0.04 * tier as f64;
        match e.object_type % 16 {
            what @ (0 | 4) => {
                let ms = e.duration.clamp(60, 1000);
                let who = e.source_id;
                // cast at nobody, the target is the Palemaster themself
                let target = (Some(id) != who).then_some(id);
                let from = if what == 4 { spot } else { who.and_then(at).unwrap_or(spot) };
                let to = target.and_then(at).unwrap_or(spot);
                self.hand(HandLook { who: who.filter(|_| what == 0), target, from, to, z: self.here.0, start: now, ms, color, size, drags: false, dim: 1.0 });
                // cold motes shed along its way
                for i in 0..8 {
                    let t = i as f64 / 8.0;
                    let mut p = Particle::new(from.0 + (to.0 - from.0) * t + self.pm(0.12), from.1 + (to.1 - from.1) * t + self.pm(0.12), 0.45, if i % 2 == 0 { color } else { light }, 80.0, 380, Motion::Spark)
                        .moving(self.pm(0.3) / 1000.0, self.pm(0.3) / 1000.0, 0.0006);
                    p.delay = (ms as f64 * t) as i32;
                    p.fade = true;
                    self.add(p);
                }
            }
            1 => {
                let (bx, by) = at(id).unwrap_or(spot);
                self.rips.retain(|r| r.body != id);
                if self.rips.len() < MAX_RIPS {
                    self.rips.push(Rip { body: id, start: now, until: now + e.duration.clamp(0, 20_000) });
                }
                self.hand(HandLook { who: e.source_id, target: None, from: (bx, by), to: spot, z: self.here.0, start: now, ms: DRAG_MS, color, size, drags: true, dim: 1.0 });
                self.add(Particle::new(bx, by, 0.5, light, 700.0, 130, Motion::Spark));
                self.decal(DecalKind::Ring, bx, by, 1.1, color, now, 300, None);
                // what comes away with it
                for i in 0..14 {
                    let t = i as f64 / 14.0;
                    let mut p = Particle::new(bx + self.pm(0.35), by + self.pm(0.35), 0.3 + 0.5 * self.random(), if i % 3 == 0 { WHITE } else { color }, 100.0, 420, Motion::Spark)
                        .moving((spot.0 - bx) / 600.0, (spot.1 - by) / 600.0, 0.0004);
                    p.delay = (t * 140.0) as i32;
                    p.fade = true;
                    self.add(p);
                }
            }
            2 => {
                self.rips.retain(|r| r.body != id);
                let (tx, ty) = at(id).unwrap_or(spot);
                self.rush(spot, id, (tx, ty), &[color, light, WHITE], 10, 200.0);
                self.decal(DecalKind::Ring, tx, ty, 0.9, color, now + 180, 280, Some(id));
            }
            3 => {
                self.rips.retain(|r| r.body != id);
                let (tx, ty) = at(id).unwrap_or(spot);
                let r = (e.pos2.x as f64).clamp(0.5, 8.0);
                // the soul torn in two where it stood
                self.add(Particle::new(spot.0, spot.1, 0.6, WHITE, 900.0, 140, Motion::Spark));
                self.debris(spot.0, spot.1, 16, &[color, light, WHITE, mix(color, INK, 0.4)], 110.0, 2.6, 6.0, 620, 0);
                // its halves home along the cord, and the burst
                self.rush(spot, id, (tx, ty), &[light, WHITE], 12, 130.0);
                self.decal(DecalKind::Ring, tx, ty, r, light, now + 110, 380, None);
                self.decal(DecalKind::Ring, tx, ty, r * 0.62, color, now + 170, 380, None);
                let mut flash = Particle::new(tx, ty, 0.6, light, 1300.0, 180, Motion::Spark);
                flash.delay = 110;
                self.add(flash);
                self.debris(tx, ty, 18, &[color, light, color], 120.0, 1.6 + 0.6 * r, 6.0, 700, 110);
            }
            _ => {}
        }
    }

    fn hand(&mut self, mut h: HandLook) {
        h.dim = 1.0 - self.muting;
        if !self.disabled && h.dim > 0.0 && self.hands.len() < MAX_HANDS {
            self.hands.push(h);
        }
    }

    /// Motes rushing from a soul's spot home to its body, `ms` on the way.
    fn rush(&mut self, from: (f64, f64), id: i32, (tx, ty): (f64, f64), colors: &[u32], n: i32, ms: f64) {
        let speed = ((tx - from.0).hypot(ty - from.1) / ms).max(0.006);
        for i in 0..n {
            let c = colors[i as usize % colors.len()];
            let mut p = Particle::new(from.0 + self.pm(0.3), from.1 + self.pm(0.3), 0.3 + 0.5 * self.random(), c, 130.0, 900, Motion::Seek { id, tx, ty, speed });
            p.delay = i * 9;
            self.add(p);
        }
    }

    pub(super) fn soul_update(&mut self, world: &World, now: i32) {
        self.hands.retain(|h| now < h.start + h.ms + LETS_GO);
        self.rips.retain(|r| now < r.until);
        for h in &mut self.hands {
            if let Some(o) = h.target.and_then(|id| world.objects.get(&id)) {
                h.to = (o.x, o.y);
            }
        }
    }

    /// How long body `id`'s soul has been out and has left, if we saw it taken.
    pub fn rip(&self, id: i32) -> Option<&Rip> {
        self.rips.iter().find(|r| r.body == id)
    }

    /// The hands, over everything they reach across.
    pub fn draw_hands(&self, world: &World, cam: &Camera, r: &mut Renderer) {
        for h in self.hands.iter().filter(|h| self.now >= h.start) {
            let age = self.now - h.start;
            let t = ease(age as f64 / h.ms as f64);
            let gone = ((age - h.ms) as f32 / LETS_GO as f32).clamp(0.0, 1.0);
            let alpha = h.dim * (1.0 - gone);
            let (x, y) = (h.from.0 + (h.to.0 - h.from.0) * t, h.from.1 + (h.to.1 - h.from.1) * t);
            let z = h.z + 0.5;
            let [px, py] = cam.to_screen(x, y, z);
            // it reaches fingers first, and drags a soul backwards, fingers still on it
            let (a, b) = (cam.to_screen(h.from.0, h.from.1, z), cam.to_screen(h.to.0, h.to.1, z));
            let (mut dx, mut dy) = (b[0] - a[0], b[1] - a[1]);
            if h.drags {
                (dx, dy) = (-dx, -dy);
            }
            let angle = if dx.hypot(dy) < 0.5 { 0.0 } else { dy.atan2(dx) };
            let clench = if h.drags { 1.0 - gone } else { ((t as f32 - 0.8) / 0.2).clamp(0.0, 1.0) };
            let tile = cam.scale as f32;
            if let Some(o) = h.who.and_then(|id| world.objects.get(&id)) {
                let home = cam.to_screen(o.x, o.y, z);
                strand(r, home, [px, py], 0.05 * tile, h.color, 0.55 * alpha, self.now, 0.10 * tile);
            }
            draw_hand(r, [px, py], h.size as f32 * tile, angle, clench, h.color, alpha);
        }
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
    let (mid, edge) = (Tint::color(rgb, a.min(1.0)).mul, Tint::color(rgb, 0.0).mul);
    const N: usize = 14;
    for i in 0..N {
        let (a0, a1) = (i as f32 * std::f32::consts::TAU / N as f32, (i + 1) as f32 * std::f32::consts::TAU / N as f32);
        r.triangle_colors(white, [[x, y], [x + rad * a0.cos(), y + rad * a0.sin()], [x + rad * a1.cos(), y + rad * a1.sin()]], [[0.5, 0.5]; 3], [mid, edge, edge]);
    }
}

/// A thread of light from `a` to `b`, `w` pixels wide at `b` and thinner at `a`, swaying `sway` pixels.
#[allow(clippy::too_many_arguments)]
fn strand(r: &mut Renderer, a: [f32; 2], b: [f32; 2], w: f32, color: u32, alpha: f32, now: i32, sway: f32) {
    let (dx, dy) = (b[0] - a[0], b[1] - a[1]);
    let len = dx.hypot(dy);
    if len < 2.0 {
        return;
    }
    let (nx, ny) = (-dy / len, dx / len);
    let steps = ((len / 14.0) as i32).clamp(4, 28);
    let at = |i: i32| {
        let t = i as f32 / steps as f32;
        // still at both ends
        let off = sway * (t * std::f32::consts::PI).sin() * (t * 7.0 - now as f32 * 0.009).sin();
        ([a[0] + dx * t + nx * off, a[1] + dy * t + ny * off], w * (0.35 + 0.65 * t))
    };
    for (rgb, wide, dim) in [(INK, 1.7, 0.5), (color, 1.0, 1.0), (mix(color, WHITE, 0.7), 0.4, 1.0)] {
        for i in 0..steps {
            let ((p, wp), (q, wq)) = (at(i), at(i + 1));
            let (wp, wq) = (wp * wide * 0.5, wq * wide * 0.5);
            quad(r, [[p[0] + nx * wp, p[1] + ny * wp], [q[0] + nx * wq, q[1] + ny * wq], [q[0] - nx * wq, q[1] - ny * wq], [p[0] - nx * wp, p[1] - ny * wp]], rgb, alpha * dim);
        }
    }
}

/// The cord between a body at `body` and its soul at `soul` on the screen, `tile` pixels a tile: two
/// strands wound round each other, light running home along them, fraying (thin, flickering) in its
/// last `FRAYS` ms (`left`, when we know it).
#[allow(clippy::too_many_arguments)]
pub fn draw_cord(r: &mut Renderer, body: [f32; 2], soul: [f32; 2], tile: f32, color: u32, left: Option<i32>, now: i32, alpha: f32) {
    let fray = left.map_or(0.0, |l| 1.0 - (l as f32 / FRAYS as f32).clamp(0.0, 1.0));
    let flicker = if fray > 0.0 && (now / 70) % 2 == 0 { 0.55 } else { 1.0 };
    let (w, sway) = (tile * (0.075 - 0.04 * fray), tile * (0.07 + 0.09 * fray));
    let a = alpha * flicker;
    strand(r, body, soul, w, color, 0.75 * a, now, sway);
    strand(r, body, soul, w * 0.7, mix(color, INK, 0.25), 0.7 * a, now, -sway);
    for i in 0..3 {
        let t = 1.0 - ((now as f32 / 700.0 + i as f32 / 3.0).fract());
        let (x, y) = (body[0] + (soul[0] - body[0]) * t, body[1] + (soul[1] - body[1]) * t);
        glow(r, x, y, 0.13 * tile, mix(color, WHITE, 0.6), 0.7 * a);
    }
}

/// A soul whose body can't be drawn (out of sight, or a model): a wisp of its colour at (x, y).
pub fn draw_wisp(r: &mut Renderer, x: f32, y: f32, tile: f32, color: u32, now: i32, alpha: f32) {
    let y = y - 0.45 * tile;
    glow(r, x, y, 0.62 * tile, color, 0.45 * alpha);
    // its tail, licking upwards
    for i in 0..5 {
        let t = i as f32 / 5.0;
        let sway = (now as f32 * 0.008 + t * 4.0).sin() * 0.08 * tile * t;
        glow(r, x + sway, y - 0.5 * tile * t, 0.24 * tile * (1.0 - 0.7 * t), mix(color, WHITE, 0.5 - 0.3 * t as f64), 0.8 * alpha);
    }
    for dx in [-0.08, 0.08] {
        glow(r, x + dx * tile, y - 0.02 * tile, 0.05 * tile, INK, alpha);
    }
}

/// The pale hand at `c` on the screen, `s` pixels to its unit (a bit over a tile), pointing along
/// `angle`, open (`clench` 0) to shut (1): a bony hand from above, dark round its edges, light along
/// its fingers, its wrist trailing off into nothing.
fn draw_hand(r: &mut Renderer, c: [f32; 2], s: f32, angle: f32, clench: f32, color: u32, alpha: f32) {
    if alpha <= 0.01 {
        return;
    }
    let (sin, cos) = angle.sin_cos();
    let at = |x: f32, y: f32| [c[0] + (x * cos - y * sin) * s, c[1] + (x * sin + y * cos) * s];
    glow(r, c[0], c[1], 0.55 * s, color, 0.4 * alpha);
    let (pale, shade) = (mix(color, WHITE, 0.72), mix(color, INK, 0.3));
    // a bone from (x, y) `len` long at `a`, `w0` wide to `w1`, grown `g` for the dark round it
    let bone = |r: &mut Renderer, x: f32, y: f32, a: f32, len: f32, w0: f32, w1: f32, g: f32, rgb: u32, al: f32| {
        let (bs, bc) = a.sin_cos();
        let p = |d: f32, w: f32| at(x + d * bc - w * bs, y + d * bs + w * bc);
        quad(r, [p(-g, -w0 / 2.0 - g), p(len + g, -w1 / 2.0 - g), p(len + g, w1 / 2.0 + g), p(-g, w0 / 2.0 + g)], rgb, al * alpha);
    };
    // the fingers: where each starts, its length and how far it splays
    const FINGERS: [(f32, f32, f32); 4] = [(-0.125, 0.25, -0.34), (-0.045, 0.31, -0.10), (0.04, 0.30, 0.10), (0.12, 0.23, 0.32)];
    let parts = |r: &mut Renderer, g: f32, flesh: u32, tip: u32| {
        // the wrist, in rags of light
        for (i, al) in [(0, 0.85), (1, 0.55), (2, 0.25)] {
            let x = -0.16 - 0.11 * (i + 1) as f32;
            bone(r, x, 0.0, 0.0, 0.12, 0.13 - 0.02 * i as f32, 0.15 - 0.02 * i as f32, g, flesh, al);
        }
        bone(r, -0.17, 0.0, 0.0, 0.31, 0.19, 0.31, g, flesh, 1.0);
        for (y, len, splay) in FINGERS {
            let a = splay * (1.0 - clench);
            let first = len * 0.5 * (1.0 - 0.45 * clench);
            bone(r, 0.12, y, a, first, 0.07, 0.06, g, flesh, 1.0);
            // from the knuckle on it bends in, seen shorter from above
            let (kx, ky) = (0.12 + first * a.cos(), y + first * a.sin());
            let bend = a - (y * 3.0) * (0.35 + 1.2 * clench);
            bone(r, kx, ky, bend, len * 0.58 * (1.0 - 0.62 * clench), 0.055, 0.02, g, tip, 1.0);
        }
        let thumb = 0.95 - 1.15 * clench;
        bone(r, -0.05, 0.14, thumb, 0.22, 0.08, 0.035, g, flesh, 1.0);
    };
    parts(r, 0.028, INK, INK);
    parts(r, 0.0, pale, WHITE);
    // the bones of its back
    for (y, _, _) in FINGERS {
        bone(r, -0.12, y * 0.7, y * 0.9, 0.23, 0.014, 0.02, 0.0, shade, 0.75);
    }
}

impl Particles {
    /// `--effect 338` (tests): the hand reaching three tiles right of us, dragging a soul half way back,
    /// then the soul tearing.
    pub(super) fn test_soul(&mut self, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let at = |dx: f32| bsk_proto::WorldPos { x: me.x as f32 + dx, y: me.y as f32 };
        let e = |what: u16, dx: f32, duration: i32, size: f32| ShowEffect {
            effect_type: 41,
            target_object_id: if what == 0 { me.id } else { -1 },
            pos1: at(dx),
            pos2: bsk_proto::WorldPos { x: size, y: look::SOUL as f32 },
            color: 0xFFE8F4FF,
            duration,
            object_type: what + 16 * 8,
            source_id: Some(me.id),
        };
        self.relic(&e(0, 3.5, 400, 0.0), world, now);
        self.delayed.push((now + 400, e(1, 1.5, 1500, 0.0)));
        self.delayed.push((now + 1500, e(3, 1.5, 0, 3.0)));
    }
}

/// How a soul nearing its end looks: how far apart its halves are, 0 whole to 1 torn, from its health
/// (what's left to do to tear it).
pub fn torn(hp: i32, max: i32) -> f32 {
    if max <= 0 {
        return 0.0;
    }
    (1.0 - hp as f32 / max as f32).clamp(0.0, 1.0)
}

/// How far from its body a soul just taken is, 0 to 1 (`rip`, when we saw it taken).
pub fn dragged(rip: Option<&Rip>, now: i32) -> f64 {
    rip.map_or(1.0, |r| ease((now - r.start) as f64 / DRAG_MS as f64))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_soul_comes_apart_as_its_wounds_mount() {
        assert_eq!((torn(1000, 1000), torn(250, 1000), torn(0, 1000), torn(5, 0)), (0.0, 0.75, 1.0, 0.0));
    }

    #[test]
    fn a_soul_is_dragged_out_and_stays() {
        let rip = Rip { body: 1, start: 1000, until: 5000 };
        assert_eq!(dragged(Some(&rip), 1000), 0.0);
        assert!((0.5..1.0).contains(&dragged(Some(&rip), 1000 + DRAG_MS / 2)));
        assert_eq!(dragged(Some(&rip), 3000), 1.0);
        // one taken before we came by is where it is
        assert_eq!(dragged(None, 0), 1.0);
    }

    #[test]
    fn a_hand_takes_a_soul_and_its_end_lets_go() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        let e = |what: u16, duration: i32| ShowEffect {
            effect_type: 41,
            target_object_id: 7,
            pos1: bsk_proto::WorldPos { x: 5.0, y: 5.0 },
            pos2: bsk_proto::WorldPos { x: 3.0, y: look::SOUL as f32 },
            color: 0xFFE8F4FF,
            duration,
            object_type: what + 16 * 8,
            source_id: None,
        };
        p.show_effect(&e(0, 180), &world, 0);
        assert_eq!((p.hands.len(), p.rips.len()), (1, 0));
        p.show_effect(&e(1, 4000), &world, 200);
        assert_eq!(p.rip(7).map(|r| r.until), Some(4200));
        // struck again, its time starts over
        p.show_effect(&e(1, 4000), &world, 2000);
        assert_eq!((p.rips.len(), p.rip(7).map(|r| r.until)), (1, Some(6000)));
        p.show_effect(&e(3, 0), &world, 3000);
        assert!(p.rip(7).is_none());
    }
}
