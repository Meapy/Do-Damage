//! The sky round The Machine (`Background` `SKY_MACHINE`): there isn't one, only its code, falling.
//! Columns of green figures run down a dark that is nearly black, a far layer slow and dim behind a
//! near one, each column's head pale and the rest fading up behind it, the figures changing as they
//! go; now and then a band of the picture slips sideways, as a bad signal does. It stays put as the
//! camera moves and is drawn first, so it shows round the room's walls and through the floor where a
//! quarter of it has been disconnected (server MachineWorld). Drawn in cells the size of the art's
//! pixels, as `voidsky.rs` is.

use bsk_render::Renderer;

use crate::view::{Camera, TILE_PX};

/// `MapInfo.background` for this sky (Dungeons.xml `<Background>`).
pub const SKY_MACHINE: u8 = 14;

/// The dark behind the code, from the top of the screen to the bottom.
const BANDS: [u32; 8] = [0x020806, 0x030B08, 0x030E0A, 0x04110C, 0x04130D, 0x04100B, 0x030C08, 0x020705];
/// A column's head, the figures right behind it, and its tail.
const HEAD: u32 = 0xD8FFE8;
const BODY: u32 = 0x4CE08A;
const TAIL: u32 = 0x1C8A50;

/// The figures, 3 x 5 cells each, a row's three bits at a time from the top: 0 to 9, then six that
/// are no letters anyone knows.
const FIGURES: [u16; 16] = [
    0b111_101_101_101_111, 0b010_110_010_010_111, 0b111_001_111_100_111, 0b111_001_011_001_111,
    0b101_101_111_001_001, 0b111_100_111_001_111, 0b100_100_111_101_111, 0b111_001_010_010_010,
    0b111_101_111_101_111, 0b111_101_111_001_001, 0b111_001_011_010_100, 0b010_111_101_001_010,
    0b101_111_101_010_100, 0b111_000_111_001_110, 0b001_010_110_010_010, 0b010_111_010_101_001,
];
/// A figure's own height, and the space it stands in.
const STEP: f32 = 7.0;
/// How often a band slips, and for how long.
const TEAR_EVERY: i64 = 5200;
const TEAR_MS: i64 = 260;

struct Lcg(u32);

impl Lcg {
    fn next(&mut self) -> f32 {
        self.0 = self.0.wrapping_mul(1664525).wrapping_add(1013904223);
        (self.0 >> 8) as f32 / 16777216.0
    }
}

fn hash(a: u32, b: u32) -> u32 {
    let mut h = a.wrapping_mul(0x9E37_79B1) ^ b.wrapping_mul(0x85EB_CA77);
    h ^= h >> 15;
    h = h.wrapping_mul(0xC2B2_AE3D);
    h ^ (h >> 13)
}

struct Column {
    x: f32,
    /// Cells a second, figures long, how far down it starts, and how bright its layer is.
    speed: f32,
    len: u32,
    from: f32,
    light: f32,
    seed: u32,
}

#[derive(Default)]
pub struct MachineSky {
    built: (u32, u32, u32),
    columns: Vec<Column>,
}

impl MachineSky {
    fn build(&mut self, w: u32, h: u32, cell: u32) {
        self.built = (w, h, cell);
        let cw = w as f32 / cell as f32;
        let mut r = Lcg(0x4E_554C4C);
        self.columns.clear();
        // the far layer first, so the near one falls in front of it
        for (gap, speed, light) in [(9.0, 7.0, 0.3), (13.0, 16.0, 0.75)] {
            for i in 0..(cw / gap).ceil() as usize {
                self.columns.push(Column {
                    x: (i as f32 * gap + (r.next() * (gap - 4.0)).floor()).round(),
                    speed: speed * (0.7 + r.next() * 0.8),
                    len: 7 + (r.next() * 11.0) as u32,
                    from: r.next(),
                    light,
                    seed: (r.next() * 1e6) as u32,
                });
            }
        }
    }

    pub fn draw(&mut self, renderer: &mut Renderer, cam: &Camera, time: i32) {
        let (w, h) = renderer.size();
        let cell = ((cam.scale / TILE_PX * 5.0).round() as u32).clamp(2, 12);
        if self.built != (w, h, cell) {
            self.build(w, h, cell);
        }
        let px = cell as f32;
        let rows = (h as f32 / px).ceil();
        let per = rows / BANDS.len() as f32;
        for (i, &c) in BANDS.iter().enumerate() {
            let (top, end) = ((i as f32 * per).round(), ((i + 1) as f32 * per).round());
            renderer.fill(0.0, top * px, w as f32, (end - top) * px, c, 1.0);
        }

        // the band that slips: where, how thick and how far (0 when none does)
        let t = time as i64;
        let window = t.div_euclid(TEAR_EVERY);
        let mut r = Lcg(hash(window as u32, 0x7EA2));
        let start = (r.next() * (TEAR_EVERY - TEAR_MS) as f32) as i64;
        let slipping = (0..TEAR_MS).contains(&(t - window * TEAR_EVERY - start));
        let (tear_y, tear_h) = (r.next() * rows, 6.0 + r.next() * 14.0);
        let slip = if slipping { ((r.next() - 0.5) * 24.0).round() } else { 0.0 };

        let secs = time as f32 / 1000.0;
        for c in &self.columns {
            // head to tail and the wait before it comes round again
            let run = rows + c.len as f32 * STEP + 20.0;
            let fallen = c.from * run + secs * c.speed;
            let round = (fallen / run).floor();
            let head = ((fallen - round * run) / STEP).floor();
            for k in 0..c.len {
                let row = head - k as f32;
                let y = row * STEP;
                if row < 0.0 || y > rows {
                    continue;
                }
                let fade = 1.0 - k as f32 / c.len as f32;
                let colour = if k == 0 { HEAD } else if k < 4 { BODY } else { TAIL };
                let alpha = c.light * (0.15 + 0.85 * fade);
                // a figure holds for a while, the head's changing all the way down
                let turn = if k == 0 { (time / 90) as u32 } else { ((time as u32).wrapping_add(row as u32 * 377 + c.seed)) / 1700 };
                let figure = FIGURES[(hash(c.seed ^ row as u32, turn ^ round as u32) & 15) as usize];
                for line in 0..5u32 {
                    let bits = (figure >> (12 - 3 * line)) & 7;
                    let at = y + line as f32;
                    let x = c.x + if slip != 0.0 && (tear_y..tear_y + tear_h).contains(&at) { slip } else { 0.0 };
                    // the row's lit cells, side by side ones as one
                    let runs: &[(f32, f32)] = match bits {
                        0b111 => &[(0.0, 3.0)],
                        0b110 => &[(0.0, 2.0)],
                        0b011 => &[(1.0, 2.0)],
                        0b101 => &[(0.0, 1.0), (2.0, 1.0)],
                        0b100 => &[(0.0, 1.0)],
                        0b010 => &[(1.0, 1.0)],
                        0b001 => &[(2.0, 1.0)],
                        _ => &[],
                    };
                    for &(dx, n) in runs {
                        renderer.fill((x + dx) * px, at * px, n * px, px, colour, alpha);
                    }
                }
            }
        }
        if slipping {
            renderer.fill(0.0, tear_y.floor() * px, w as f32, px, BODY, 0.35);
            renderer.fill(0.0, (tear_y + tear_h).floor() * px, w as f32, px, BODY, 0.2);
        }
    }
}
