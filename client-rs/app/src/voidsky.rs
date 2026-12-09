//! The sky behind the Black Between (`Background` `SKY_VOID`): the void between the stars, deep
//! indigo fading to black, faint drifts of nebula in the Mysterious One's two colours (his
//! daughter's violet, his son's gold), stars that twinkle, and now and then one falling. It stays
//! put as the camera moves, as the Nexus's sunset does (`sunset.rs`), and is drawn first, so it
//! shows wherever there is no ground, past the map's edges too; the platform's rocky undersides
//! hang into it (`islands.rs`). Drawn in cells the size of the art's pixels, so it reads as pixel
//! art. The Duat (`SKY_DUAT`, the Black Between: Part II) is the same sky in a deeper night blue,
//! his two lights, cyan and lime, in its nebulae, and across it the river of the sky the Duat's
//! old tellers saw (`River`): a broad band of starlight, a dark rift wandering down its middle.

use bsk_render::Renderer;

use crate::view::{Camera, TILE_PX};

/// `MapInfo.background` for this sky (Dungeons.xml `<Background>`).
pub const SKY_VOID: u8 = 8;
/// The Duat's: the same void in Kheperu's cyan and lime (11 is the Christmas Nexus's,
/// aurorasky::SKY_WINTER).
pub const SKY_DUAT: u8 = 12;

/// A sky's colours.
pub struct Palette {
    /// Bands from the top of the screen to the bottom: the deepest black low down, where the drop
    /// goes on for ever.
    pub bands: [u32; 12],
    /// Nebula clouds, faint: colour and strength.
    pub nebulae: [(u32, f32); 3],
    /// Stars, brightest first.
    pub stars: [u32; 3],
    /// A falling star's trail, from its head.
    pub trail: [u32; 4],
    /// A river of stars across it, or none.
    pub river: Option<River>,
}

/// A band of starlight across the sky, low on the left to high on the right: its glow, outer to
/// inner, its rift's darkness, and its own crowd of faint stars.
pub struct River {
    pub glow: [(u32, f32); 3],
    pub rift: (u32, f32),
    pub dust: [u32; 2],
}

/// The Black Between's: deep indigo, nebulae in his daughter's violet and his son's gold.
pub const VOID: Palette = Palette {
    bands: [0x1A1236, 0x181134, 0x161031, 0x140E2D, 0x120D29, 0x100B24, 0x0E0A20, 0x0C081B, 0x0A0717, 0x080512, 0x06040E, 0x05030A],
    nebulae: [(0x5A2A90, 0.16), (0x7A3AD0, 0.10), (0x8A6420, 0.10)],
    stars: [0xFFFFFF, 0xD8D0FF, 0x8A80C0],
    trail: [0xFFFFFF, 0xE0B0FF, 0xB040FF, 0xFFD24A],
    river: None,
};

/// The Duat's: night blue deepening to black, nebulae of Djet's cyan and Neheh's lime, and the
/// river of the sky across it.
pub const DUAT: Palette = Palette {
    bands: [0x0D1430, 0x0C132D, 0x0B122A, 0x0A1026, 0x090F23, 0x080D1F, 0x070C1B, 0x060A17, 0x050813, 0x04070F, 0x03050B, 0x020408],
    nebulae: [(0x127A90, 0.14), (0x27C6E4, 0.07), (0x5A9A12, 0.09)],
    stars: [0xFFFFFF, 0xD8E6FF, 0x7080A8],
    trail: [0xFFFFFF, 0xFFF0B0, 0x27C6E4, 0x97DE26],
    river: Some(River { glow: [(0x2A3E78, 0.10), (0x4A64A8, 0.09), (0x9AB0E0, 0.07)], rift: (0x03050C, 0.5), dust: [0xC8D6FF, 0x8090C0] }),
};

/// A falling star in a window of `STAR_EVERY` ms, most windows.
const STAR_EVERY: i64 = 14_000;
const STAR_MS: f32 = 800.0;

struct Lcg(u32);

impl Lcg {
    fn next(&mut self) -> f32 {
        self.0 = self.0.wrapping_mul(1664525).wrapping_add(1013904223);
        self.0 as f32 / 4294967296.0
    }
}

/// A star: its cell, its brightness (0 dim to 1), and the phase and speed of its twinkle.
struct Star {
    x: f32,
    y: f32,
    bright: f32,
    phase: f32,
    speed: f32,
}

#[derive(Default)]
pub struct VoidSky {
    /// The window size and cell size it was built for.
    built: (u32, u32, u32),
    stars: Vec<Star>,
    /// Nebula puffs: (cell x, cell y, radius in cells, colour index).
    puffs: Vec<(f32, f32, f32, usize)>,
    /// The river's own faint stars: cell x, offset from its middle (-1 to 1 of its half width),
    /// brightness.
    dust: Vec<(f32, f32, f32)>,
}

/// The river's middle and half width at a column, in cells, for a window `cw` × `ch` cells.
fn river_at(x: f32, cw: f32, ch: f32) -> (f32, f32) {
    let mid = ch * 0.72 - x / cw * ch * 0.5 + (x * 0.021).sin() * ch * 0.05 + (x * 0.0073 + 1.3).sin() * ch * 0.04;
    let half = ch * (0.13 + 0.03 * (x * 0.031 + 0.7).sin() + 0.02 * (x * 0.011).sin());
    (mid, half)
}

impl VoidSky {
    fn build(&mut self, w: u32, h: u32, cell: u32) {
        self.built = (w, h, cell);
        let (cw, ch) = (w as f32 / cell as f32, h as f32 / cell as f32);
        let mut r = Lcg(0xB1AC_B37E);
        self.stars.clear();
        let count = ((cw * ch) / 90.0).clamp(60.0, 900.0) as usize;
        for _ in 0..count {
            self.stars.push(Star {
                x: (r.next() * cw).floor(),
                y: (r.next() * ch).floor(),
                bright: r.next().powf(2.2),
                phase: r.next() * std::f32::consts::TAU,
                speed: 0.6 + r.next() * 2.2,
            });
        }
        self.dust.clear();
        let grains = ((cw * ch) / 40.0).clamp(80.0, 2400.0) as usize;
        for _ in 0..grains {
            // crowded towards the middle
            let off = (r.next() - 0.5) * 2.0;
            self.dust.push(((r.next() * cw).floor(), off * off.abs().sqrt(), r.next().powf(1.8)));
        }
        self.puffs.clear();
        let clouds = ((cw * ch) / 5000.0).clamp(3.0, 10.0) as usize;
        for i in 0..clouds {
            let (cx, cy) = (r.next() * cw, r.next() * ch);
            let k = i % 3;
            // a cloud is a few overlapping puffs
            for _ in 0..5 {
                self.puffs.push((cx + (r.next() - 0.5) * 30.0, cy + (r.next() - 0.5) * 16.0, 6.0 + r.next() * 12.0, k));
            }
        }
    }

    /// The sky over the whole window, under everything else.
    pub fn draw(&mut self, renderer: &mut Renderer, cam: &Camera, time: i32, pal: &Palette) {
        let (w, h) = renderer.size();
        let cell = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12);
        if self.built != (w, h, cell) {
            self.build(w, h, cell);
        }
        let px = cell as f32;
        let rows = (h as f32 / px).ceil() as usize;
        let per = (rows as f32 / pal.bands.len() as f32).max(1.0);
        let mut y = 0usize;
        for (i, &c) in pal.bands.iter().enumerate() {
            let end = if i + 1 == pal.bands.len() { rows } else { ((i + 1) as f32 * per).round() as usize };
            if end > y {
                renderer.fill(0.0, y as f32 * px, w as f32, (end - y) as f32 * px, c, 1.0);
            }
            y = end;
        }
        let secs = time as f32 / 1000.0;
        if let Some(river) = &pal.river {
            self.river(renderer, river, w as f32, h as f32, px, secs);
        }
        // the nebulae: each puff a few rings of cells, fainter outward, breathing slowly
        for &(cx, cy, rad, k) in &self.puffs {
            let (colour, alpha) = pal.nebulae[k];
            let breathe = 0.85 + 0.15 * (secs * 0.3 + cx * 0.1).sin();
            for ring in 0..3 {
                let rr = rad * (1.0 - ring as f32 * 0.3);
                let a = alpha * breathe * (0.35 + ring as f32 * 0.25);
                let steps = (rr * 1.2) as i32;
                for j in -steps..=steps {
                    let dy = j as f32 / 1.2;
                    let half = (rr * rr - dy * dy).max(0.0).sqrt();
                    renderer.fill(((cx - half) * px).round(), ((cy + dy) * px).round(), (2.0 * half * px).round(), px, colour, a / 3.0);
                }
            }
        }
        for s in &self.stars {
            let twinkle = 0.55 + 0.45 * (secs * s.speed + s.phase).sin();
            let a = (0.25 + 0.75 * s.bright) * twinkle;
            let colour = if s.bright > 0.8 { pal.stars[0] } else if s.bright > 0.4 { pal.stars[1] } else { pal.stars[2] };
            renderer.fill(s.x * px, s.y * px, px, px, colour, a);
            if s.bright > 0.9 {
                // the brightest have a little cross
                renderer.fill((s.x - 1.0) * px, s.y * px, 3.0 * px, px, colour, a * 0.35);
                renderer.fill(s.x * px, (s.y - 1.0) * px, px, 3.0 * px, colour, a * 0.35);
            }
        }
        self.falling_star(renderer, w as f32, h as f32, px, time, &pal.trail);
    }

    /// The river of the sky: its glow column by column of cells, brighter inward, the rift's dark
    /// wandering down its middle; then its crowd of faint stars.
    fn river(&self, renderer: &mut Renderer, river: &River, w: f32, h: f32, px: f32, secs: f32) {
        let (cw, ch) = (w / px, h / px);
        let cols = cw.ceil() as i32;
        for cx in 0..cols {
            let x = cx as f32;
            let (mid, half) = river_at(x, cw, ch);
            for (k, &(colour, alpha)) in river.glow.iter().enumerate() {
                let reach = half * [1.0, 0.62, 0.3][k];
                let wob = (x * 0.09 + k as f32 * 2.1).sin() * reach * 0.08;
                let (top, low) = ((mid - reach + wob).round(), (mid + reach + wob).round());
                renderer.fill(x * px, top * px, px, (low - top).max(1.0) * px, colour, alpha);
            }
            // the rift: dark lanes of dust down its middle, wandering, now and then broken
            let lane = (x * 0.05).sin() * half * 0.25 + (x * 0.17).sin() * half * 0.06;
            let thick = half * (0.16 + 0.1 * (x * 0.043 + 2.0).sin()).max(0.0);
            if (x * 0.013 + 0.4).sin() > -0.55 {
                let (top, low) = ((mid + lane - thick).round(), (mid + lane + thick * 0.7).round());
                renderer.fill(x * px, top * px, px, (low - top).max(1.0) * px, river.rift.0, river.rift.1);
            }
        }
        for &(x, off, bright) in &self.dust {
            let (mid, half) = river_at(x, cw, ch);
            let y = (mid + off * half).round();
            let twinkle = 0.7 + 0.3 * (secs * (0.8 + bright * 1.5) + x * 0.37).sin();
            let a = (0.12 + 0.55 * bright) * twinkle * (1.0 - off.abs() * 0.6);
            renderer.fill(x * px, y * px, px, px, river.dust[if bright > 0.6 { 0 } else { 1 }], a);
        }
    }

    /// Now and then a star falls: a white head, a trail fading through the palette's colours.
    fn falling_star(&self, renderer: &mut Renderer, w: f32, h: f32, px: f32, time: i32, trail: &[u32; 4]) {
        let t = time as i64;
        let window = t.div_euclid(STAR_EVERY);
        let mut r = Lcg((window as u32).wrapping_mul(2_654_435_761) ^ 0x5EED_B1AC);
        if r.next() > 0.8 {
            return;
        }
        let start = r.next() * (STAR_EVERY as f32 - STAR_MS - 500.0);
        let since = (t - window * STAR_EVERY) as f32 - start;
        if !(0.0..STAR_MS).contains(&since) {
            return;
        }
        let p = since / STAR_MS;
        let (x, y) = (w * (0.1 + r.next() * 0.8), h * (0.05 + r.next() * 0.5));
        let dir = if r.next() < 0.5 { -1.0 } else { 1.0 };
        let angle: f32 = 0.5 + r.next() * 0.4;
        let (dx, dy) = (dir * angle.cos(), angle.sin());
        let travel = 70.0 * px;
        let (hx, hy) = (x + dx * travel * p, y + dy * travel * p);
        let fade = (p * std::f32::consts::PI).sin().min(1.0);
        let len = 22;
        for i in 0..len {
            let k = i as f32 / len as f32;
            let (cx, cy) = (hx - dx * k * len as f32 * px * 0.9, hy - dy * k * len as f32 * px * 0.9);
            let colour = trail[((k * trail.len() as f32) as usize).min(trail.len() - 1)];
            renderer.fill((cx / px).round() * px, (cy / px).round() * px, px, px, colour, fade * (1.0 - k).powf(1.4));
        }
    }
}
