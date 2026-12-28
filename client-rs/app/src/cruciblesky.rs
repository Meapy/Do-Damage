//! The sky round the Crucible's floors (`Background` `SKY_CRUCIBLE`): the tower's open air, its
//! colours changing floor by floor as the climb goes up (dusk over the Threshold, a forge-lit
//! twilight round the Iron Bastion, a sea-green deep round the Drowned Sanctum, smoke and fire
//! round the Ember Foundry, a starry night round the Clockwork Orrery, a golden dawn above the
//! clouds round the Apex, and above it the inside of a thunderhead round the Stormspire, lightning
//! walking through it, a dark with nothing in it but motes round the Lightless Gallery, and a high
//! bright gale round the Wyrmcoil, until its serpent swallows you and there's only his throat; lamps and falling cards about the Gilded Table,
//! and over the Summit the sun coming up out of a sea of cloud). Embers drift up past the floor; banks of cloud drift by below. In an
//! ascent (`crucible::Climb::sky`) the colours blend from one floor's to the next, and the clouds
//! and embers stream down past us as we rise; on a way up, the same, slowly, as far as the climb
//! has walked it. It stays put as the camera moves and is drawn first,
//! wherever there is no ground; the floors' rocky undersides hang into it (`islands.rs`). Drawn in
//! cells the size of the art's pixels, as `voidsky.rs` is.

use bsk_render::Renderer;

use crate::view::{Camera, TILE_PX};

/// `MapInfo.background` for this sky (Dungeons.xml `<Background>`).
pub const SKY_CRUCIBLE: u8 = bsk_world::BACKGROUND_OPEN_AIR;

/// Each floor's sky (0 the Threshold): top, horizon, embers, cloud, stars (how many show).
#[derive(Clone, Copy)]
pub struct Palette {
    pub top: u32,
    pub low: u32,
    pub ember: u32,
    pub cloud: u32,
    pub stars: f32,
}

const PALETTES: [Palette; 12] = [
    Palette { top: 0x161220, low: 0x3A2430, ember: 0xFFB060, cloud: 0x4A3446, stars: 0.5 },
    Palette { top: 0x10141C, low: 0x4A2A1C, ember: 0xFF9A2A, cloud: 0x3A3E4A, stars: 0.3 },
    Palette { top: 0x041A22, low: 0x0E4A54, ember: 0x8AF0E0, cloud: 0x1A5A66, stars: 0.2 },
    Palette { top: 0x160604, low: 0x6A1E0A, ember: 0xFFB03A, cloud: 0x4A1A12, stars: 0.0 },
    Palette { top: 0x080618, low: 0x2A2050, ember: 0xF2D282, cloud: 0x2A2448, stars: 1.0 },
    Palette { top: 0x3A2A6A, low: 0xF0A860, ember: 0xFFF0B0, cloud: 0xFFD8B0, stars: 0.0 },
    Palette { top: 0x0A0A1E, low: 0x342E62, ember: 0xC8B8FF, cloud: 0x4A4680, stars: 0.0 },
    Palette { top: 0x05040A, low: 0x221C30, ember: 0xE8E0F4, cloud: 0x16122A, stars: 0.12 },
    Palette { top: 0x0E3A5C, low: 0x66BCC4, ember: 0xF4FFE8, cloud: 0xCFF0EC, stars: 0.0 },
    Palette { top: 0x16060F, low: 0x6A1C2C, ember: 0xFFD860, cloud: 0x44122A, stars: 0.35 },
    // (before the sun: the rest of it is `SUNRISE`, as far as `CrucibleSky::dawn` says)
    Palette { top: 0x0A0C24, low: 0x4A3A6C, ember: 0xE8F0FF, cloud: 0x5A5488, stars: 1.0 },
    // the last, whatever floors there are: down Ouroveth's throat (`THROAT`)
    Palette { top: 0x14030E, low: 0x5C1530, ember: 0x7AF4DC, cloud: 0x7E2140, stars: 0.0 },
];

/// The Summit's sky with the sun half up, and up.
const SUNRISE: [Palette; 2] = [
    Palette { top: 0x2C2A66, low: 0xE87A5C, ember: 0xFFF0D8, cloud: 0xC87C94, stars: 0.35 },
    Palette { top: 0x4C8CD8, low: 0xFFE0A0, ember: 0xFFFFFF, cloud: 0xFFF0DC, stars: 0.0 },
];

/// The sky inside Ouroveth (`crucible::Climb::sky`), past every floor's.
pub const THROAT: u8 = u8::MAX;

/// The floor whose sky is a storm: lightning in its clouds (`CrucibleSky::storm`).
const STORMSPIRE: u8 = 6;
/// The floor whose sky is a gaming hall's: lamps hung in the dark, and cards coming down.
const GILDED_TABLE: u8 = 9;
/// The floor above everything: a sea of cloud, and the sun coming up out of it through the fight.
const SUMMIT: u8 = 10;

fn mix(a: u32, b: u32, t: f32) -> u32 {
    let ch = |s: u32| {
        let (x, y) = (((a >> s) & 255) as f32, ((b >> s) & 255) as f32);
        ((x + (y - x) * t).round() as u32).min(255) << s
    };
    ch(16) | ch(8) | ch(0)
}

fn blend(a: &Palette, b: &Palette, t: f32) -> Palette {
    Palette {
        top: mix(a.top, b.top, t),
        low: mix(a.low, b.low, t),
        ember: mix(a.ember, b.ember, t),
        cloud: mix(a.cloud, b.cloud, t),
        stars: a.stars + (b.stars - a.stars) * t,
    }
}

struct Lcg(u32);

impl Lcg {
    fn next(&mut self) -> f32 {
        self.0 = self.0.wrapping_mul(1664525).wrapping_add(1013904223);
        self.0 as f32 / 4294967296.0
    }
}

#[derive(Default)]
pub struct CrucibleSky {
    built: (u32, u32, u32),
    /// (cell x, cell y, size, speed, phase)
    embers: Vec<(f32, f32, f32, f32, f32)>,
    /// (cell x, cell y, brightness)
    stars: Vec<(f32, f32, f32)>,
    /// (cell x, cell y, radius, speed)
    clouds: Vec<(f32, f32, f32, f32)>,
    /// Which floor's colours, an ascent's or a walk's progress (from, to, 0 to 1), and how fast
    /// everything streams down past us (0 to 1; an ascent's own rush when 0): set each frame from
    /// the climb (`crucible::Climb::sky`).
    pub state: (u8, Option<(u8, u8, f32)>, f32),
    /// How far the sun is up over the Summit (`crucible::Climb::dawn`).
    pub dawn: f32,
    /// How far the ascents have carried everything down (seconds at full rush), and the last frame's time.
    rushed: f32,
    last: i32,
}

impl CrucibleSky {
    fn build(&mut self, w: u32, h: u32, cell: u32) {
        self.built = (w, h, cell);
        let (cw, ch) = (w as f32 / cell as f32, h as f32 / cell as f32);
        let mut r = Lcg(0xC2_0C1B);
        self.embers = (0..((cw * ch) / 260.0).clamp(30.0, 300.0) as usize)
            .map(|_| (r.next() * cw, r.next() * ch, 1.0 + (r.next() * 1.6).floor(), 0.6 + r.next() * 1.8, r.next() * std::f32::consts::TAU))
            .collect();
        self.stars = (0..((cw * ch) / 120.0).clamp(40.0, 600.0) as usize).map(|_| (r.next() * cw, r.next() * ch, r.next())).collect();
        self.clouds = (0..((cw * ch) / 2600.0).clamp(4.0, 16.0) as usize)
            .map(|_| (r.next() * cw, r.next() * ch, 8.0 + r.next() * 16.0, 0.3 + r.next() * 0.7))
            .collect();
    }

    pub fn draw(&mut self, renderer: &mut Renderer, cam: &Camera, time: i32) {
        let mut palettes = PALETTES;
        let up = (self.dawn * 2.0).clamp(0.0, 2.0);
        let night = palettes[SUMMIT as usize];
        palettes[SUMMIT as usize] = if up < 1.0 { blend(&night, &SUNRISE[0], up) } else { blend(&SUNRISE[0], &SUNRISE[1], up - 1.0) };
        self.draw_with(renderer, cam, time, &palettes);
        let (floor, ascent, _) = self.state;
        let near = |f: u8| if f == STORMSPIRE { 1.0 } else { 0.0 };
        let a = ascent.map_or(near(floor), |(from, to, t)| near(from) * (1.0 - t) + near(to) * t);
        if a > 0.0 {
            self.storm(renderer, cam, time, a);
        }
        let near = |f: u8| if f == GILDED_TABLE { 1.0 } else { 0.0 };
        let a = ascent.map_or(near(floor), |(from, to, t)| near(from) * (1.0 - t) + near(to) * t);
        if a > 0.0 {
            self.hall(renderer, cam, time, a);
        }
        let near = |f: u8| if f == SUMMIT { 1.0 } else { 0.0 };
        let a = ascent.map_or(near(floor), |(from, to, t)| near(from) * (1.0 - t) + near(to) * t);
        if a > 0.0 {
            self.summit(renderer, cam, time, a);
        }
        let near = |f: u8| if f == THROAT { 1.0 } else { 0.0 };
        let a = ascent.map_or(near(floor), |(from, to, t)| near(from) * (1.0 - t) + near(to) * t);
        if a > 0.0 {
            self.throat(renderer, cam, time, a);
        }
    }

    /// Above everything: the sun coming up as the fight goes on, its rays turning, and under it a
    /// sea of cloud to the edge of the world, rows of it drifting past each other, lit along their
    /// tops, a few other peaks standing out of it.
    fn summit(&self, renderer: &mut Renderer, cam: &Camera, time: i32, a: f32) {
        let (w, h) = renderer.size();
        let px = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12) as f32;
        let (cw, ch) = ((w as f32 / px).ceil(), (h as f32 / px).ceil());
        let secs = time as f32 / 1000.0;
        let up = self.dawn.clamp(0.0, 1.0);
        let sea = ch * 0.56;
        // the sun, from behind the sea to well clear of it
        let (sx, sy, rad) = (cw * 0.5, sea + 16.0 - (ch * 0.36 + 16.0) * up, 11.0 + 9.0 * up);
        let glow = up.powf(0.6);
        let warm = if up < 0.6 { mix(0xFF6A3C, 0xFFB45C, up / 0.6) } else { mix(0xFFB45C, 0xFFF0C0, (up - 0.6) / 0.4) };
        let white = renderer.white();
        for i in 0..14 {
            let q = secs * 0.035 + std::f32::consts::TAU * i as f32 / 14.0;
            let far = (cw + ch) * px * if i % 2 == 0 { 0.62 } else { 0.4 };
            let half = if i % 2 == 0 { 0.085 } else { 0.05 };
            let at = |q: f32| [sx * px + far * q.cos(), sy * px + far * q.sin()];
            renderer.triangle(white, [[sx * px, sy * px], at(q - half), at(q + half)], [[0.5, 0.5]; 3], bsk_render::Tint::color(warm, 0.13 * glow * a));
        }
        let mut disc = |r: f32, c: u32, k: f32| {
            let n = r.ceil() as i32;
            for j in -n..=n {
                let half = (r * r - (j * j) as f32).max(0.0).sqrt().floor();
                if half > 0.0 {
                    renderer.fill((sx - half).floor() * px, (sy + j as f32).floor() * px, 2.0 * half * px, px, c, k);
                }
            }
        };
        for (r, k) in [(2.7, 0.07), (2.0, 0.1), (1.5, 0.15)] {
            disc(rad * r, warm, k * glow * a);
        }
        disc(rad, mix(warm, 0xFFE08A, 0.4), glow * a);
        disc(rad * 0.82, mix(warm, 0xFFFFFF, 0.55), glow * a);
        disc(rad * 0.6, mix(0xFFE8B0, 0xFFFFFF, up), glow * a);
        // other peaks, a long way down
        let (dark, lit) = (mix(0x241E44, 0x8C7CA8, up), mix(0x5A5488, 0xFFE4C8, up));
        let mut r = Lcg(0x5011_1100);
        for _ in 0..5 {
            let (x, tall, wide) = (r.next() * cw, 7.0 + r.next() * 13.0, 0.9 + r.next() * 0.7);
            let base = sea + 7.0;
            for j in 0..(tall as i32 + 7) {
                let half = (j as f32 * wide).floor();
                renderer.fill((x - half).floor() * px, (base - tall + j as f32).floor() * px, (2.0 * half + 1.0) * px, px, dark, a);
                if (j as f32) < tall * 0.5 {
                    // snow, on the side the sun is
                    let side = if x < sx { 0.0 } else { -half };
                    renderer.fill((x + side).floor() * px, (base - tall + j as f32).floor() * px, (half + 1.0) * px, px, lit, 0.8 * a);
                }
            }
        }
        // the sea of cloud, row after row of billows, nearer ones bigger and quicker
        const ROWS: i32 = 7;
        for i in 0..ROWS {
            let near = i as f32 / (ROWS - 1) as f32;
            let y = sea + (ch - sea) * near.powf(1.35) * 0.96;
            let size = 5.0 + 17.0 * near;
            let body = mix(mix(0x2C2850, 0x3A3464, near), mix(0xF0B8A0, 0xFFF4E6, near), up);
            let top = mix(0x7870A8, 0xFFFFFF, up);
            let shift = secs * (0.35 + 1.5 * near) + i as f32 * 37.0;
            let step = size * 1.25;
            let first = (shift / step).floor();
            let n = (cw / step) as i32 + 4;
            for k in -1..n {
                let j = first + k as f32;
                let seed = (j * 12.9898 + i as f32 * 78.233).sin() * 43758.547;
                let v = seed - seed.floor();
                let (x, rr) = (j * step - shift, size * (0.6 + 0.55 * v));
                let rows = rr.ceil() as i32;
                for q in 0..rows {
                    let dy = rows - q;
                    let half = (rr * rr - (dy * dy) as f32).max(0.0).sqrt() * 1.35;
                    if half < 0.5 {
                        continue;
                    }
                    let c = if q < 1 + rows / 5 { top } else if q < 1 + rows / 2 { mix(body, top, 0.45) } else { body };
                    renderer.fill((x - half).floor() * px, (y - dy as f32 * 0.7).floor() * px, (2.0 * half).ceil() * px, px, c, a);
                }
            }
            renderer.fill(0.0, (y - 1.0).floor() * px, w as f32, (ch - y + 2.0) * px, body, a);
        }
    }

    /// Mirabel's hall: gilded lamps hung a long way off, their light breathing, and a pack of cards
    /// coming down for ever, each turning over as it falls.
    fn hall(&self, renderer: &mut Renderer, cam: &Camera, time: i32, a: f32) {
        let (w, h) = renderer.size();
        let px = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12) as f32;
        let (cw, ch) = (w as f32 / px, h as f32 / px);
        let secs = time as f32 / 1000.0;
        let mut r = Lcg(0x7AB1_E000);
        let mut cell = |x: f32, y: f32, w: f32, h: f32, c: u32, a: f32| renderer.fill(x.floor() * px, y.floor() * px, w * px, h * px, c, a);
        for i in 0..7 {
            let x = (cw * (i as f32 + 0.25 + 0.5 * r.next()) / 7.0 + (secs * 0.35 + i as f32).sin() * 1.5).floor();
            let y = (ch * (0.05 + 0.3 * r.next())).floor();
            let glow = 0.75 + 0.25 * (secs * 1.3 + i as f32 * 2.1).sin();
            cell(x + 3.0, 0.0, 1.0, y, 0x8A5418, 0.7 * a);
            for (k, c) in [(16.0, 0xFFB04A), (10.0, 0xFFC860), (6.0, 0xFFE48A)] {
                cell(x + 3.5 - k, y + 4.0 - k * 0.7, 2.0 * k, 1.4 * k, c, 0.07 * glow * a);
            }
            cell(x, y, 7.0, 1.0, 0xE8A838, a);
            cell(x + 1.0, y - 1.0, 5.0, 1.0, 0xFFE48A, a);
            cell(x + 1.0, y + 1.0, 5.0, 5.0, 0xFFD860, glow * a);
            cell(x + 2.0, y + 2.0, 3.0, 3.0, 0xFFFFFF, glow * a);
            cell(x + 1.0, y + 6.0, 5.0, 1.0, 0xB8741C, a);
            cell(x + 3.0, y + 7.0, 1.0, 2.0, 0xE8A838, a);
        }
        for i in 0..22 {
            let (x0, y0, speed, spin, far) = (r.next() * cw, r.next() * (ch + 20.0), 2.5 + r.next() * 5.0, 0.8 + r.next() * 1.8, r.next());
            let y = (y0 + secs * speed).rem_euclid(ch + 20.0) - 10.0;
            let x = (x0 + (secs * 0.6 * spin + i as f32).sin() * 6.0).rem_euclid(cw);
            let turn = (secs * spin + i as f32 * 1.7).sin();
            let (cw_, ch_) = if far > 0.6 { (7.0, 10.0) } else { (5.0, 7.0) };
            let wide = (cw_ * turn.abs()).round().max(1.0);
            let x = x - wide / 2.0;
            let k = (0.45 + 0.45 * far) * a;
            cell(x, y, wide, ch_, 0xE8DCC4, k);
            if wide >= 3.0 {
                if turn > 0.0 {
                    cell(x + 1.0, y + 1.0, wide - 2.0, ch_ - 2.0, 0xA01C34, k);
                } else {
                    cell(x + (wide / 2.0).floor(), y + ch_ / 2.0 - 1.0, 1.0, 2.0, if i % 2 == 0 { 0xE02C48 } else { 0x241E30 }, k);
                }
            }
        }
    }

    /// Down his throat: ribs of him arching past, sliding slowly up as he swallows, and all of it
    /// lit from below at each beat of his heart.
    fn throat(&self, renderer: &mut Renderer, cam: &Camera, time: i32, a: f32) {
        let (w, h) = renderer.size();
        let px = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12) as f32;
        let (cw, ch) = ((w as f32 / px).ceil(), h as f32 / px);
        let secs = time as f32 / 1000.0;
        let gap = 34.0;
        let slide = (secs * 2.2).rem_euclid(gap);
        for i in 0..(ch / gap) as i32 + 3 {
            let y0 = i as f32 * gap - slide - 6.0;
            // each rib an arch, higher at the edges of the screen, a wide cell at a time
            let step = 4.0;
            let mut x = 0.0;
            while x < cw {
                let u = (x + step / 2.0) / cw * 2.0 - 1.0;
                let swell = (secs * 1.1 + i as f32).sin() * 1.5;
                let y = (y0 - 16.0 * u * u + swell).floor();
                renderer.fill(x * px, y * px, step * px, 9.0 * px, 0x2A0818, 0.55 * a);
                renderer.fill(x * px, y * px, step * px, 5.0 * px, 0x8C2844, 0.5 * a);
                renderer.fill(x * px, y * px, step * px, 1.0 * px, 0xE07078, 0.5 * a);
                x += step;
            }
        }
        let t = (secs * 0.75).fract();
        let beat = (-t * 7.0).exp() + 0.6 * (-((t - 0.22).max(0.0)) * 9.0).exp() * f32::from(t > 0.22);
        renderer.fill(0.0, 0.0, w as f32, h as f32, 0xD04658, 0.16 * beat * a);
    }

    /// Lightning far off in the thunderhead: every couple of seconds a flash lights the sky, and a
    /// forked bolt walks down through it, each in its own place and shape.
    fn storm(&self, renderer: &mut Renderer, cam: &Camera, time: i32, a: f32) {
        const EVERY: i32 = 2300;
        const LIFE: f32 = 420.0;
        let (w, h) = renderer.size();
        let px = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12) as f32;
        let (cw, ch) = (w as f32 / px, h as f32 / px);
        for lane in 0..2 {
            let t = time + lane * 1470;
            let turn = t.div_euclid(EVERY);
            let mut r = Lcg((turn as u32).wrapping_mul(0x9E37_79B9) ^ (0xB01F + lane as u32 * 7919));
            for _ in 0..3 {
                r.next();
            }
            let age = t.rem_euclid(EVERY) as f32 - r.next() * 900.0;
            if !(0.0..LIFE).contains(&age) {
                continue;
            }
            // it flickers twice as it dies away
            let k = (1.0 - age / LIFE) * if (90.0..150.0).contains(&age) { 0.25 } else { 1.0 };
            renderer.fill(0.0, 0.0, w as f32, h as f32, 0x9C8CFF, 0.13 * k * a);
            let (mut x, mut y) = (cw * (0.05 + 0.9 * r.next()), 0.0);
            let end = ch * (0.55 + 0.4 * r.next());
            while y < end {
                let run = 2.0 + (r.next() * 5.0).floor();
                let dx = ((r.next() * 2.0 - 1.0) * 5.0).round();
                renderer.fill(x.floor() * px, y.floor() * px, px, (run + 1.0) * px, 0xF4F0FF, 0.85 * k * a);
                renderer.fill((x.floor() - 1.0) * px, y.floor() * px, 3.0 * px, (run + 1.0) * px, 0x8A6CFF, 0.28 * k * a);
                y += run;
                renderer.fill(x.min(x + dx).floor() * px, y.floor() * px, (dx.abs() + 1.0) * px, px, 0xF4F0FF, 0.85 * k * a);
                if r.next() < 0.22 {
                    // a fork, dying out
                    let side = if r.next() < 0.5 { -1.0 } else { 1.0 };
                    for i in 1..7 {
                        renderer.fill((x + side * i as f32 * 1.5).floor() * px, (y + i as f32 * 2.0).floor() * px, px, 2.0 * px, 0xC8B8FF, (0.6 - i as f32 * 0.08) * k * a);
                    }
                }
                x += dx;
            }
        }
    }

    /// The same sky in another set of colours, by `state`'s index into them (the Arena's
    /// stages, `arena::PALETTES`).
    pub fn draw_with(&mut self, renderer: &mut Renderer, cam: &Camera, time: i32, palettes: &[Palette]) {
        let (w, h) = renderer.size();
        let cell = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12);
        if self.built != (w, h, cell) {
            self.build(w, h, cell);
        }
        let px = cell as f32;
        let (cw, ch) = (w as f32 / px, h as f32 / px);
        let (floor, ascent, drift) = self.state;
        let at = |f: u8| palettes[(f as usize).min(palettes.len() - 1)];
        // in an ascent: the next floor's colours come in through its middle, and everything
        // streams down past us, fastest at its height
        let (pal, rush) = match ascent {
            Some((from, to, t)) if drift > 0.0 => (blend(&at(from), &at(to), t * t * (3.0 - 2.0 * t)), drift),
            Some((from, to, t)) => {
                let k = ((t - 0.3) / 0.4).clamp(0.0, 1.0);
                (blend(&at(from), &at(to), k * k * (3.0 - 2.0 * k)), (1.0 - (2.0 * t - 1.0).abs()).powf(0.8))
            }
            None => (at(floor), 0.0),
        };
        let secs = time as f32 / 1000.0;
        // the rush builds up a distance of its own: positions from time * rush would jump about as
        // the rush changes
        let dt = ((time - self.last).clamp(0, 100)) as f32 / 1000.0;
        self.last = time;
        self.rushed += dt * rush;
        let rushed = self.rushed;

        // the bands, top to horizon
        const BANDS: usize = 14;
        let rows = ch.ceil() as usize;
        let per = (rows as f32 / BANDS as f32).max(1.0);
        let mut y = 0usize;
        for i in 0..BANDS {
            let end = if i + 1 == BANDS { rows } else { ((i + 1) as f32 * per).round() as usize };
            let t = i as f32 / (BANDS - 1) as f32;
            if end > y {
                renderer.fill(0.0, y as f32 * px, w as f32, (end - y) as f32 * px, mix(pal.top, pal.low, t * t), 1.0);
            }
            y = end;
        }
        // stars, high up, where the floor's sky has them
        if pal.stars > 0.01 {
            for &(x, y, b) in &self.stars {
                if y > ch * 0.7 {
                    continue;
                }
                let tw = 0.6 + 0.4 * (secs * (1.0 + b * 2.0) + x).sin();
                let a = pal.stars * (0.2 + 0.8 * b * b) * tw * (1.0 - y / (ch * 0.7));
                renderer.fill(x.floor() * px, y.floor() * px, px, px, if b > 0.85 { 0xFFFFFF } else { 0xC8C0E8 }, a);
            }
        }
        // banks of cloud drifting by below, streaming down in an ascent
        let drift = secs * 0.8;
        let fall = rushed * 90.0;
        for &(x0, y0, rad, speed) in &self.clouds {
            let x = (x0 + drift * speed).rem_euclid(cw + rad * 4.0) - rad * 2.0;
            let y = (y0 + fall * speed + secs * 0.4 * speed).rem_euclid(ch + rad * 2.0) - rad;
            for ring in 0..3 {
                let rr = rad * (1.0 - ring as f32 * 0.28);
                let a = 0.1 + ring as f32 * 0.06;
                let steps = (rr * 0.6) as i32;
                for j in -steps..=steps {
                    let dy = j as f32 / 0.6;
                    let half = (rr * rr - dy * dy).max(0.0).sqrt() * 1.8;
                    renderer.fill(((x - half) * px).round(), ((y + dy * 0.5) * px).round(), (2.0 * half * px).round(), px, pal.cloud, a);
                }
            }
        }
        // embers rising (or, in an ascent, rushing down past us, stretched into streaks)
        for &(x0, y0, size, speed, phase) in &self.embers {
            let sway = (secs * 0.7 + phase).sin() * 2.0;
            let up = secs * speed * 3.0;
            let down = rushed * speed * 60.0;
            let y = (y0 - up + down).rem_euclid(ch + 8.0) - 4.0;
            let x = (x0 + sway).rem_euclid(cw);
            let flick = 0.55 + 0.45 * (secs * speed * 3.0 + phase).sin();
            let a = (0.35 + 0.5 * flick) * (0.4 + 0.6 * (y / ch));
            let len = 1.0 + rush * 10.0 * speed;
            renderer.fill(x.floor() * px, (y - len).floor() * px, size * px, (size + len) * px, pal.ember, a * (1.0 - rush * 0.4));
        }
    }
}
