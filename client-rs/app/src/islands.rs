//! What hangs under floating islands (a world of stacked floors in the sunset sky, the Nexus
//! islands: `sunset::SKY_SUNSET`), worked out here from the floors' squares, which the client
//! always has (an object would only come while the player is near it):
//!
//! - each island's rocky underside: under every square of ground with nothing on a floor below
//!   it, a column of rock as deep as the square is far in from the island's edge (`depth`), so
//!   the columns step down to a ragged point, square by square as the rim above them (nothing
//!   between them for the sky to show through). Each column a little deeper or shallower than its
//!   neighbours, now and then a spur hanging lower, its stone a shade lighter or darker; the top
//!   band soil and roots under the rim, the rest rock, hazier the deeper it hangs;
//! - under a bridge's deck (grounds with `<Piers/>`): under wood, piers every `PIER_EVERY`
//!   squares fading into the haze below and cross beams; under stone (`<Piers>stone</Piers>`)
//!   arches along its sides, and no piers;
//! - in the Duat (`Style::temple`), not rough rock but a temple hung upside down under every
//!   platform and way: tiers of dark masonry, each a square in from the one above and `TIER_H`
//!   deeper, a line of old gold along its foot, every other one banded with glyphs whose pale
//!   light runs round it; under each platform's middle a keel, an obelisk hanging point down with
//!   a light at its tip that sheds motes into the dark; and lamps on chains under the ways. Its
//!   tiers are whole courses of its masonry high, and every face of a tier the same stone in the
//!   same light, so the courses and joints run on round it unbroken.
//!
//! All of it is drawn before any floor, back to front (`view::draw`), so the islands and
//! everything on them stand in front of it.

use std::rc::Rc;

use bsk_data::GameData;
use bsk_render::{AtlasRect, Renderer};
use bsk_world::World;

use crate::sprites::Sprites;
use crate::view::Camera;

/// Squares worked out at a time (as `view::FloorCache`).
const CHUNK: i32 = 16;
/// The floors' slab under their edges (`view::SLAB`): the rock starts below it.
const SLAB: f64 = 0.35;
/// How deep the rock hangs: at the edge, more per square further in, at most. The view shows a
/// tile of height as a tile up the screen, so the rock only shows below an island's edge where it
/// deepens more than a tile a square in.
const EDGE_DEPTH: f64 = 0.6;
const PER_SQUARE: f64 = 1.55;
const MAX_DEPTH: f64 = 12.0;
/// The soil band under the rim, how deep.
const SOIL: f64 = 0.8;
/// Bridges: a pier every this many squares along, how long, how wide; the stone arches' depth at
/// their crown and every `PIER_EVERY` squares.
const PIER_EVERY: i32 = 4;
const PIER_LENGTH: f64 = 5.0;
const PIER_WIDTH: f64 = 0.3;
const ARCH_CROWN: f64 = 0.3;
const ARCH_SPRING: f64 = 1.7;
/// What the undersides are made of, by the sky they hang into: the rock's ground (its pictures),
/// the band of soil (or dressed stone) just under the rim (a ground's `<Face>`, else its pictures),
/// the haze the deep rock fades into, and whether it's a temple's tiers rather than rock.
pub struct Style {
    pub rock: &'static str,
    pub soil: &'static str,
    pub haze: u32,
    pub temple: Option<&'static Temple>,
}

/// The Nexus islands in the sunset: grey rock, soil and roots, fading into the sky's lavender.
pub const SUNSET: Style = Style { rock: "NI Sky Rock", soil: "NI Island Rim", haze: 0xC6B4D4, temple: None };
/// The Black Between's platform over the void (tools/build_black_between.py): dark violet stone
/// veined with starlight under a band of dressed stone and gold, fading into the void's black.
pub const VOID: Style = Style { rock: "BB Underside Rock", soil: "BB Underside Rim", haze: 0x07051A, temple: None };
/// The Crucible's floors in their sky (tools/build_crucible.py): dark stone flecked with embers
/// under a band of dressed stone and gold, fading into the dusk.
pub const CRUCIBLE: Style = Style { rock: "Crucible Underside Rock", soil: "Crucible Underside Rim", haze: 0x1A1220, temple: None };
/// The Arena's floating ring (tools/build_arena_sky.py): the Crucible's dark stone, fading into
/// the stage's sky.
pub const ARENA: Style = Style { rock: "Crucible Underside Rock", soil: "Crucible Underside Rim", haze: 0x1A1424, temple: None };
/// The Ice Tomb over its polar abyss (tools/build_ice_tomb.py): the glacier it is cut into, blue
/// ice streaked with light under a band of snow, fading into the night.
pub const ICE: Style = Style { rock: "Ice Tomb Underside Rock", soil: "Ice Tomb Underside Rim", haze: 0x081430, temple: None };
/// The Nexus islands at Christmas (tools/build_nexus_christmas.py): the same rock under a band of
/// snow over soil, fading into the winter night's horizon.
pub const WINTER: Style = Style { rock: "NI Sky Rock", soil: "NX Island Rim", haze: 0x343E72, temple: None };
/// The Duat's platforms and ways (tools/build_duat.py): a temple upside down, its masonry one
/// dark slate-blue stone under a cornice and old gold, fading into the Duat's night.
pub const DUAT: Style = Style { rock: "Duat Underside Rock", soil: "Duat Underside Rim", haze: 0x060A1C, temple: Some(&DUAT_TEMPLE) };

/// A temple's pictures (grounds never on the map, tools/build_duat.py) and lights: each tier's
/// gilded foot and its band of glyphs (each the top rows of its pictures, at a picture's pixel a
/// row), the keel's faces, the lamps (each picture a lamp, and its light's colour, in order),
/// and the keels' lights by the ground at their platform's middle (else `light`).
pub struct Temple {
    pub lip: &'static str,
    pub glyph: &'static str,
    pub keel: &'static str,
    pub lamp: &'static str,
    pub lamp_lights: &'static [u32],
    pub lights: &'static [(&'static str, u32)],
    pub light: u32,
}

/// The Duat's: oil lamps' warm white under the ways; under the dais the sun's pale gold, under
/// each keeper's arena its own light.
pub const DUAT_TEMPLE: Temple = Temple {
    lip: "Duat Underside Lip",
    glyph: "Duat Underside Glyph",
    keel: "Duat Underside Keel",
    lamp: "Duat Underside Lamp",
    lamp_lights: &[0xF0D088, 0xF4DCA0],
    lights: &[
        ("Duat Dais", 0xF0D8A0),
        ("Duat Sun", 0xF0D8A0),
        ("Duat Marble", 0xF4F0FF),
        ("Duat Weighing Floor", 0xFFD86A),
        ("Duat Nebula Stone", 0x9AE8FF),
        ("Duat Orrery Brass", 0xFFB04A),
        ("Duat Ember Ash", 0x6AF0FF),
    ],
    light: 0x27C6E4,
};

/// A temple's tiers: each this much deeper than the one above, a square further in; this many
/// at most (inside them the underside is flat, and the keel hangs from it).
const TIER_H: f64 = 2.25;
const TIERS: u8 = 6;
/// The bands on a tier's face, top to bottom, in tiles (a picture's row is an eighth): the
/// frieze under the rim (the first tier only), the glyphs (every other tier), the gilded foot.
/// Whatever bands a tier has, the masonry between them is whole courses (half a tile each:
/// `TIER_H` less the foot, or less the foot and a frieze or the glyphs), so no course is cut.
const FRIEZE: f64 = 0.5;
const GLYPH: f64 = 0.5;
const LIP: f64 = 0.25;

/// A side of a column of rock, from a to b (going round its square clockwise), from `top` down to
/// `bottom`: `deep` how deep its foot is (0 to 1 of `MAX_DEPTH`, for the haze), `tone` its stone's
/// shade (about 1), `under_rim` how far below the rim its top is (for the soil band); in a temple,
/// `tier` the tier it's the face of (0 the first, under the rim), `pick` which picture.
#[derive(Clone, Copy)]
struct RockFace {
    a: [f64; 2],
    b: [f64; 2],
    top: f64,
    bottom: f64,
    deep: f32,
    tone: f32,
    under_rim: f64,
    tier: u8,
    pick: u32,
}

/// A temple's keel: an obelisk hanging point down from the flat underside in the middle of a
/// platform, at (x, y) from height `top`, `length` long, `half` its shaft's half width; its light.
#[derive(Clone, Copy)]
struct Keel {
    x: f64,
    y: f64,
    top: f64,
    length: f64,
    half: f64,
    light: u32,
    phase: f32,
}

/// A lamp hung on a chain under a way: from (x, y, top), `drop` down; which picture, its light.
#[derive(Clone, Copy)]
struct Lamp {
    x: f64,
    y: f64,
    top: f64,
    drop: f64,
    pick: usize,
    light: u32,
    phase: f32,
}

/// A bridge's pier (a post fading down into the haze), cross beam (under the deck, from a to b)
/// or arch band (from the deck's underside down to the arch's curve).
#[derive(Clone, Copy)]
enum Timber {
    Pier { top: [f64; 3], length: f64, width: f64, rect: Option<AtlasRect> },
    Beam { a: [f64; 3], b: [f64; 3], rect: Option<AtlasRect> },
    Arch { a: [f64; 3], b: [f64; 3], drop_a: f64, drop_b: f64, rect: Option<AtlasRect> },
}

#[derive(Default)]
pub struct Undersides {
    world_id: u64,
    layers_gen: u32,
    log_seen: usize,
    /// Draws since the map's squares last changed and were caught up with (a new square redoes
    /// every floor's distances: not more than every few draws while they stream in).
    since: u32,
    /// Each floor's squares' distance in from its edge (255: no rock), worked out when the floors
    /// come or the map's squares change.
    dist: Vec<Vec<u8>>,
    chunks: rustc_hash::FxHashMap<(u8, i32, i32), Rc<Vec<RockFace>>>,
    timbers: Vec<Timber>,
    /// Whether `dist` was worked out for a temple (straight-line distances, not steps).
    temple: bool,
    keels: Vec<Keel>,
    lamps: Vec<Lamp>,
}

fn hash(x: i32, y: i32, k: u32) -> u32 {
    let mut h = (x as u32).wrapping_mul(374_761_393) ^ (y as u32).wrapping_mul(668_265_263) ^ k.wrapping_mul(2_246_822_519);
    h = (h ^ (h >> 13)).wrapping_mul(1_274_126_177);
    h ^ (h >> 16)
}

fn unit(h: u32) -> f64 {
    (h & 0xFFFF) as f64 / 65535.0
}

/// A triangle to draw: depth on the screen, picture, corners, their uvs and tints.
type Tri = (f32, AtlasRect, [[f32; 2]; 3], [[f32; 2]; 3], [[f32; 4]; 3]);

/// Two triangles over the quad p0 p1 p2 p3 (clockwise), the picture across it, the top edge's
/// tint `t0` and the bottom's `t1`.
fn quad(out: &mut Vec<Tri>, depth: f32, rect: AtlasRect, p: [[f32; 2]; 4], v: (f32, f32), t0: [f32; 4], t1: [f32; 4]) {
    out.push((depth, rect, [p[0], p[1], p[2]], [[0.0, 0.0], [1.0, 0.0], [1.0, v.1]], [t0, t0, t1]));
    out.push((depth, rect, [p[0], p[2], p[3]], [[0.0, 0.0], [1.0, v.1], [0.0, v.0]], [t0, t1, t1]));
}

impl Undersides {
    fn sync(&mut self, world: &World, data: &GameData, sprites: &Sprites, temple: Option<&Temple>) {
        let fresh = self.world_id != world.id() || self.layers_gen != world.layers_gen() || self.temple != temple.is_some();
        let grown = world.tile_log().len() != self.log_seen;
        self.since = self.since.saturating_add(1);
        if !fresh && (!grown || self.since < 20) {
            return;
        }
        self.since = 0;
        self.world_id = world.id();
        self.layers_gen = world.layers_gen();
        self.log_seen = world.tile_log().len();
        self.temple = temple.is_some();
        let bare: rustc_hash::FxHashSet<u16> =
            data.grounds.iter().filter(|(_, g)| g.xml.has("Piers") || g.xml.has("NoUnderside")).map(|(&t, _)| t).collect();
        self.chunks.clear();
        self.timbers.clear();
        self.keels.clear();
        self.lamps.clear();
        self.dist = (0..world.level_count() as u8)
            .map(|l| if self.temple { round_distances(world, &bare, l) } else { distances(world, &bare, l) })
            .collect();
        for level in 0..world.level_count() as u8 {
            bridges(world, data, sprites, level, &mut self.timbers);
            if let Some(t) = temple {
                keels_and_lamps(world, data, t, &self.dist, level, &mut self.keels, &mut self.lamps);
            }
        }
        log::debug!(
            "undersides: {:?} squares of rock a floor, {} bridge pieces",
            self.dist.iter().map(|d| d.iter().filter(|&&v| v != 255).count()).collect::<Vec<_>>(),
            self.timbers.len()
        );
    }

    fn chunk(&mut self, world: &World, level: u8, cx: i32, cy: i32) -> Rc<Vec<RockFace>> {
        let (dist, temple) = (&self.dist, self.temple);
        self.chunks.entry((level, cx, cy)).or_insert_with(|| Rc::new(columns(world, dist, level, cx, cy, temple))).clone()
    }

    /// The undersides in view, back to front.
    #[allow(clippy::too_many_arguments)]
    pub fn draw(&mut self, world: &World, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, cam: &Camera, x0: i32, x1: i32, y0: i32, y1: i32, style: &Style, time: i32) {
        self.sync(world, data, sprites, style.temple);
        if let Some(temple) = style.temple {
            self.draw_temple(world, data, sprites, renderer, cam, (x0, x1, y0, y1), style, temple, time);
            return;
        }
        let Some(rock) = data.ground_ids.get(style.rock).and_then(|t| crate::ground::plain(data, sprites, *t, 0, 0)) else { return };
        let soil = data
            .ground_ids
            .get(style.soil)
            .and_then(|t| crate::ground::face(data, sprites, *t, 0, 0).map(|f| f.0).or_else(|| crate::ground::plain(data, sprites, *t, 0, 0)))
            .unwrap_or(rock);
        let white = renderer.white();
        let [hr, hg, hb] = bsk_render::rgb_f32(style.haze);
        let hazed = |k: f32, t: f32, a: f32| {
            let haze = 0.6 * t.clamp(0.0, 1.0);
            [k * (1.0 - haze) + hr * haze, k * (1.0 - haze) + hg * haze, k * (1.0 - haze) + hb * haze, a]
        };
        let mut tris: Vec<Tri> = Vec::new();
        let (vx0, vx1, vy0, vy1) = (x0 as f64, x1 as f64, y0 as f64, y1 as f64);
        let (cx0, cx1) = (x0.max(0).div_euclid(CHUNK), x1.min(world.width - 1).div_euclid(CHUNK));
        let (cy0, cy1) = (y0.max(0).div_euclid(CHUNK), y1.min(world.height - 1).div_euclid(CHUNK));
        for level in 0..world.level_count() as u8 {
            for cy in cy0..=cy1 {
                for cx in cx0..=cx1 {
                    let faces = self.chunk(world, level, cx, cy);
                    for f in faces.iter() {
                        let (a, b) = (f.a, f.b);
                        let depth = cam.to_screen((a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0, 0.0)[1];
                        let lit = shade([b[1] - a[1], a[0] - b[0], 0.0]) * f.tone;
                        // facing away (as a floor's sides, `view::floors`): the whole face, once
                        let (p0, p1, p3) = (cam.to_screen(a[0], a[1], f.top), cam.to_screen(b[0], b[1], f.top), cam.to_screen(a[0], a[1], f.bottom));
                        if (p1[0] - p0[0]) * (p3[1] - p0[1]) - (p1[1] - p0[1]) * (p3[0] - p0[0]) >= 0.0 {
                            continue;
                        }
                        // a tile tall at a time, the soil band just under the rim first (never a
                        // sliver of it: a face starting all but at its foot is rock from the top),
                        // the rest rock, darker and hazier the deeper
                        let mut top = f.top;
                        while top - f.bottom > 0.01 {
                            let under = f.under_rim + (f.top - top);
                            let in_soil = under < SOIL - 0.05;
                            let low = if in_soil { top - (SOIL - under) } else { top - 1.0 }.max(f.bottom);
                            let pts = [cam.to_screen(a[0], a[1], top), cam.to_screen(b[0], b[1], top), cam.to_screen(b[0], b[1], low), cam.to_screen(a[0], a[1], low)];
                            let at = |z: f64| (f.deep * ((f.top - z) / (f.top - f.bottom).max(0.01)) as f32).clamp(0.0, 1.0);
                            let (tu, tl) = (hazed(lit * (1.0 - 0.45 * at(top)), at(top), 1.0), hazed(lit * (1.0 - 0.45 * at(low)), at(low), 1.0));
                            quad(&mut tris, depth, if in_soil { soil } else { rock }, pts, (1.0, 1.0), tu, tl);
                            top = low;
                        }
                    }
                }
            }
        }
        let in_view = |a: [f64; 3], b: [f64; 3]| !(a[0].max(b[0]) < vx0 - 2.0 || a[0].min(b[0]) > vx1 + 2.0 || a[1].max(b[1]) < vy0 - 2.0 || a[1].min(b[1]) > vy1 + 2.0);
        for t in &self.timbers {
            match *t {
                Timber::Pier { top, length, width, rect } => {
                    if !in_view(top, top) {
                        continue;
                    }
                    let (a, b) = (cam.to_screen(top[0], top[1], top[2]), cam.to_screen(top[0], top[1], top[2] - length));
                    let w = (width * cam.scale) as f32 / 2.0;
                    let depth = cam.to_screen(top[0], top[1], 0.0)[1];
                    let pts = [[a[0] - w, a[1]], [a[0] + w, a[1]], [b[0] + w, b[1]], [b[0] - w, b[1]]];
                    quad(&mut tris, depth, rect.unwrap_or(white), pts, (length as f32, length as f32), hazed(0.62, 0.0, 1.0), hazed(0.5, 1.0, 0.0));
                }
                Timber::Beam { a, b, rect } => {
                    if !in_view(a, b) {
                        continue;
                    }
                    let (p, q) = (cam.to_screen(a[0], a[1], a[2]), cam.to_screen(b[0], b[1], b[2]));
                    let w = (PIER_WIDTH * cam.scale) as f32 / 2.0;
                    let (dx, dy) = (q[0] - p[0], q[1] - p[1]);
                    let len = dx.hypot(dy).max(1e-3);
                    let (nx, ny) = (-dy / len * w, dx / len * w);
                    let depth = cam.to_screen((a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0, 0.0)[1];
                    let c = hazed(0.55, 0.0, 1.0);
                    let pts = [[p[0] - nx, p[1] - ny], [q[0] - nx, q[1] - ny], [q[0] + nx, q[1] + ny], [p[0] + nx, p[1] + ny]];
                    quad(&mut tris, depth, rect.unwrap_or(white), pts, (1.0, 1.0), c, c);
                }
                Timber::Arch { a, b, drop_a, drop_b, rect } => {
                    if !in_view(a, b) {
                        continue;
                    }
                    let pts = [
                        cam.to_screen(a[0], a[1], a[2]),
                        cam.to_screen(b[0], b[1], b[2]),
                        cam.to_screen(b[0], b[1], b[2] - drop_b),
                        cam.to_screen(a[0], a[1], a[2] - drop_a),
                    ];
                    // facing away
                    let (ax, ay) = (pts[1][0] - pts[0][0], pts[1][1] - pts[0][1]);
                    let (dx, dy) = (pts[3][0] - pts[0][0], pts[3][1] - pts[0][1]);
                    if ax * dy - ay * dx >= 0.0 {
                        continue;
                    }
                    let k = shade([b[1] - a[1], a[0] - b[0], 0.0]);
                    let c = hazed(k * 0.92, 0.1, 1.0);
                    let depth = cam.to_screen((a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0, 0.0)[1];
                    quad(&mut tris, depth, rect.unwrap_or(white), pts, (drop_a as f32, drop_b as f32), c, c);
                }
            }
        }
        tris.sort_by(|a, b| a.0.total_cmp(&b.0));
        for (_, rect, pts, uvs, muls) in tris {
            renderer.triangle_colors(rect, pts, uvs, muls);
        }
    }
}

/// `view::shade` for a face whose normal is `n`.
fn shade(n: [f64; 3]) -> f32 {
    let len = (1.0f64 + 9.0 + 4.0).sqrt();
    let light = [1.0 / len, 3.0 / len, 2.0 / len];
    let nl = (n[0] * n[0] + n[1] * n[1] + n[2] * n[2]).sqrt().max(1e-9);
    let dot = (n[0] * light[0] + n[1] * light[1] + n[2] * light[2]) / nl;
    (0.62 + 0.38 * dot.max(0.0)) as f32
}

/// Whether rock hangs under a square of a floor: ground with nothing on a floor below it, that
/// isn't a bridge's deck (`<Piers/>`) nor asks for none (`<NoUnderside/>`).
fn rocky(world: &World, bare: &rustc_hash::FxHashSet<u16>, level: u8, x: i32, y: i32) -> bool {
    let Some(tile) = world.level_tile(level, x, y) else { return false };
    if bare.contains(&tile) {
        return false;
    }
    !(0..level).any(|l| world.level_tile(l, x, y).is_some())
}

/// How far each square of a floor's rock is in from its edge (a breadth-first walk in from the
/// squares beside no rock); 255 where there is none.
fn distances(world: &World, bare: &rustc_hash::FxHashSet<u16>, level: u8) -> Vec<u8> {
    let (w, h) = (world.width.max(0), world.height.max(0));
    let rocky = |x: i32, y: i32| rocky(world, bare, level, x, y);
    let mut dist = vec![255u8; (w * h) as usize];
    let mut queue = std::collections::VecDeque::new();
    for y in 0..h {
        for x in 0..w {
            if rocky(x, y) && [(1, 0), (-1, 0), (0, 1), (0, -1)].iter().any(|(dx, dy)| !rocky(x + dx, y + dy)) {
                dist[(x + y * w) as usize] = 0;
                queue.push_back((x, y));
            }
        }
    }
    while let Some((x, y)) = queue.pop_front() {
        let d = dist[(x + y * w) as usize];
        for (dx, dy) in [(1, 0), (-1, 0), (0, 1), (0, -1)] {
            let (nx, ny) = (x + dx, y + dy);
            if nx < 0 || ny < 0 || nx >= w || ny >= h {
                continue;
            }
            let i = (nx + ny * w) as usize;
            if dist[i] == 255 && rocky(nx, ny) {
                dist[i] = d.saturating_add(1).min(254);
                queue.push_back((nx, ny));
            }
        }
    }
    dist
}

/// How far below its floor's slab the rock under a square hangs: deeper the further in, each
/// column a little more or less than its neighbours, now and then one hanging lower still.
fn depth(dist: u8, x: i32, y: i32) -> f64 {
    let d = dist as f64;
    let spur = if hash(x, y, 11) % 9 == 0 { 0.8 + unit(hash(x, y, 12)) * 1.6 } else { 0.0 };
    (EDGE_DEPTH + d * PER_SQUARE + (unit(hash(x, y, 7)) - 0.4) * 1.1 + spur).clamp(EDGE_DEPTH * 0.6, MAX_DEPTH - unit(hash(x, y, 8)) * 2.0)
}

/// A chunk's columns of rock: each square's sides, from its neighbour's foot (or from under the
/// slab at the edge) down to its own, so the columns meet with nothing between them.
fn columns(world: &World, dist: &[Vec<u8>], level: u8, cx: i32, cy: i32, temple: bool) -> Vec<RockFace> {
    let mut faces = Vec::new();
    let floor_h = world.levels.as_ref().map_or(1.0, |l| l.height);
    // under a floor's slab on stacked floors (the Nexus islands, whose floors draw their slab's
    // sides); on a flat map (the Black Between) nothing draws a slab, so the rock starts right at
    // the ground, or a gap shows between them
    let base = level as f64 * floor_h - if world.levels.is_some() { SLAB } else { 0.0 };
    let (w, h) = (world.width, world.height);
    let Some(dist) = dist.get(level as usize) else { return faces };
    let at = |x: i32, y: i32| -> Option<u8> {
        if x < 0 || y < 0 || x >= w || y >= h {
            return None;
        }
        Some(dist[(x + y * w) as usize]).filter(|&d| d != 255)
    };
    let depth = |d: u8, x: i32, y: i32| if temple { tier_depth(d) } else { depth(d, x, y) };
    for y in cy * CHUNK..(cy + 1) * CHUNK {
        for x in cx * CHUNK..(cx + 1) * CHUNK {
            let Some(d) = at(x, y) else { continue };
            let bottom = base - depth(d, x, y);
            let (fx, fy) = (x as f64, y as f64);
            // a temple's stone is all one (its faces side by side one wall), rock varies
            let tone = if temple { 1.0 } else { 0.9 + unit(hash(x, y, 13)) as f32 * 0.2 };
            let sides = [
                ([fx, fy], [fx + 1.0, fy], (0, -1)),
                ([fx + 1.0, fy], [fx + 1.0, fy + 1.0], (1, 0)),
                ([fx + 1.0, fy + 1.0], [fx, fy + 1.0], (0, 1)),
                ([fx, fy + 1.0], [fx, fy], (-1, 0)),
            ];
            let deep = if temple { (d.min(TIERS - 1) as f32 + 1.0) / TIERS as f32 } else { ((base - bottom) / MAX_DEPTH) as f32 };
            for (a, b, (nx, ny)) in sides {
                // down from the neighbour's foot (or from under the slab at the edge)
                let top = match at(x + nx, y + ny) {
                    Some(n) => base - depth(n, x + nx, y + ny),
                    None => base,
                };
                if top - bottom > 0.01 {
                    faces.push(RockFace { a, b, top, bottom, deep, tone, under_rim: base - top, tier: d.min(TIERS - 1), pick: hash(x, y, 17) });
                }
            }
        }
    }
    faces
}

/// Under a floor's bridges (grounds with `<Piers/>`): under wood, on their open sides every
/// `PIER_EVERY` squares along, a pier into the haze and a beam across to the far side's; under
/// stone (`<Piers>stone</Piers>`) an arch along each side, deepest every `PIER_EVERY` squares, and
/// no piers.
fn bridges(world: &World, data: &GameData, sprites: &Sprites, level: u8, out: &mut Vec<Timber>) {
    for y in 0..world.height {
        for x in 0..world.width {
            let Some(tile) = world.level_tile(level, x, y) else { continue };
            let Some(piers) = data.grounds.get(&tile).and_then(|g| g.xml.child("Piers")) else { continue };
            let stone = piers.text.trim() == "stone";
            let Some(s) = world.surface(level, x, y, data) else { continue };
            let deck = |px: i32, py: i32| {
                (0..world.level_count() as u8).filter_map(|l| world.surface(l, px, py, data)).any(|v| (v - s).abs() <= bsk_world::STEP)
            };
            // its height where it meets the next square along (a sloped deck)
            let at = |px: i32, py: i32| (0..world.level_count() as u8).filter_map(|l| world.surface(l, px, py, data)).find(|v| (v - s).abs() <= 0.3);
            let rect = crate::ground::face(data, sprites, tile, x, y).map(|(r, _)| r);
            let top = s - SLAB;
            for (nx, ny) in [(0, -1), (0, 1), (-1, 0), (1, 0)] {
                if deck(x + nx, y + ny) {
                    continue;
                }
                // the way along this side, and whether the bridge runs that way (its ends are no sides)
                let (ax, ay) = (ny.abs(), nx.abs());
                if !deck(x + ax, y + ay) && !deck(x - ax, y - ay) {
                    continue;
                }
                let along = if ax != 0 { x } else { y };
                let edge = (x as f64 + 0.5 + nx as f64 * 0.5, y as f64 + 0.5 + ny as f64 * 0.5);
                if stone {
                    // the arch along this side: deep at the piers, shallow at the crown
                    let drop = |u: f64| {
                        let phase = u.rem_euclid(PIER_EVERY as f64) / PIER_EVERY as f64;
                        ARCH_CROWN + (ARCH_SPRING - ARCH_CROWN) * (1.0 - (phase * std::f64::consts::PI).sin()).powf(1.6)
                    };
                    let (u0, u1) = (along as f64, along as f64 + 1.0);
                    let ha = at(x - ax, y - ay).map_or(s, |v| (v + s) / 2.0) - SLAB;
                    let hb = at(x + ax, y + ay).map_or(s, |v| (v + s) / 2.0) - SLAB;
                    let (pa, pb) = if ax != 0 {
                        ([x as f64, edge.1, ha], [x as f64 + 1.0, edge.1, hb])
                    } else {
                        ([edge.0, y as f64, ha], [edge.0, y as f64 + 1.0, hb])
                    };
                    // wound as the floors' sides are (clockwise round the bridge), so the far
                    // side's faces away
                    let (a, b, da, db) = if (nx, ny) == (0, -1) || (nx, ny) == (1, 0) { (pa, pb, drop(u0), drop(u1)) } else { (pb, pa, drop(u1), drop(u0)) };
                    out.push(Timber::Arch { a, b, drop_a: da, drop_b: db, rect });
                }
                if along.rem_euclid(PIER_EVERY) != 0 {
                    continue;
                }
                // a stone bridge stands on its arches alone: no piers down into the sky
                if stone {
                    continue;
                }
                let (px, py) = (x as f64 + 0.5 + nx as f64 * 0.4, y as f64 + 0.5 + ny as f64 * 0.4);
                out.push(Timber::Pier { top: [px, py, top], length: PIER_LENGTH, width: PIER_WIDTH, rect });
                // the cross beam: to the far side, the way across (drawn once, from the north or west side)
                if nx > 0 || ny > 0 {
                    continue;
                }
                let (mut fx, mut fy) = (x, y);
                while deck(fx - nx, fy - ny) && (fx - x).abs() + (fy - y).abs() < 9 {
                    fx -= nx;
                    fy -= ny;
                }
                if (fx, fy) != (x, y) {
                    let (qx, qy) = (fx as f64 + 0.5 - nx as f64 * 0.4, fy as f64 + 0.5 - ny as f64 * 0.4);
                    out.push(Timber::Beam { a: [px, py, top - 0.12], b: [qx, qy, top - 0.12], rect });
                }
            }
        }
    }
}

// ---- the Duat's temple ----

/// A temple tier's foot: how far below the floor's slab a square `dist` in from its island's edge
/// hangs. Its tier is the square's distance in, so each tier is a square in from the one above.
fn tier_depth(dist: u8) -> f64 {
    TIER_H * (dist.min(TIERS - 1) as f64 + 1.0)
}

/// `distances` for a temple: how far each square is in from its island's edge in a straight line
/// (two sweeps, a diagonal step counting √2), whole squares, so the tiers follow the platforms'
/// round outlines rather than stepping in diamonds; 255 where there is no rock.
fn round_distances(world: &World, bare: &rustc_hash::FxHashSet<u16>, level: u8) -> Vec<u8> {
    let (w, h) = (world.width.max(0), world.height.max(0));
    let rock: Vec<bool> = (0..h).flat_map(|y| (0..w).map(move |x| (x, y))).map(|(x, y)| rocky(world, bare, level, x, y)).collect();
    let is = |x: i32, y: i32| x >= 0 && y >= 0 && x < w && y < h && rock[(x + y * w) as usize];
    let mut d = vec![f32::MAX; (w * h) as usize];
    for y in 0..h {
        for x in 0..w {
            if is(x, y) && [(1, 0), (-1, 0), (0, 1), (0, -1)].iter().any(|(dx, dy)| !is(x + dx, y + dy)) {
                d[(x + y * w) as usize] = 0.0;
            }
        }
    }
    let diag = std::f32::consts::SQRT_2;
    let mut sweep = |x: i32, y: i32, steps: &[(i32, i32, f32); 4]| {
        let i = (x + y * w) as usize;
        if !rock[i] {
            return;
        }
        for &(dx, dy, c) in steps {
            if is(x + dx, y + dy) {
                d[i] = d[i].min(d[(x + dx + (y + dy) * w) as usize] + c);
            }
        }
    };
    let ahead = [(-1, 0, 1.0), (0, -1, 1.0), (-1, -1, diag), (1, -1, diag)];
    let back = [(1, 0, 1.0), (0, 1, 1.0), (1, 1, diag), (-1, 1, diag)];
    for y in 0..h {
        for x in 0..w {
            sweep(x, y, &ahead);
        }
    }
    for y in (0..h).rev() {
        for x in (0..w).rev() {
            sweep(x, y, &back);
        }
    }
    d.iter().zip(&rock).map(|(&v, &r)| if r { (v.floor() as i32).clamp(0, 254) as u8 } else { 255 }).collect()
}

/// A floor's keels and lamps. A keel hangs under the middle of each platform (squares at least
/// three in with none beside them further in, those close together as one), longer the bigger
/// the platform, lit by the ground there. A lamp hangs under a way (a square a step or two in
/// with nothing further in near it), every few squares along it.
fn keels_and_lamps(world: &World, data: &GameData, temple: &Temple, dist: &[Vec<u8>], level: u8, keels: &mut Vec<Keel>, lamps: &mut Vec<Lamp>) {
    let Some(dist) = dist.get(level as usize) else { return };
    let (w, h) = (world.width, world.height);
    let at = |x: i32, y: i32| -> Option<u8> {
        if x < 0 || y < 0 || x >= w || y >= h {
            return None;
        }
        Some(dist[(x + y * w) as usize]).filter(|&d| d != 255)
    };
    let floor_h = world.levels.as_ref().map_or(1.0, |l| l.height);
    let base = level as f64 * floor_h - if world.levels.is_some() { SLAB } else { 0.0 };
    // (first square, sum of x, sum of y, how far in, how many)
    let mut groups: Vec<((i32, i32), f64, f64, u8, u32)> = Vec::new();
    let mut picked: Vec<(i32, i32)> = Vec::new();
    for y in 0..h {
        for x in 0..w {
            let Some(v) = at(x, y) else { continue };
            if v >= 3 {
                if (-1..=1).any(|dy| (-1..=1).any(|dx| at(x + dx, y + dy).is_some_and(|n| n > v))) {
                    continue;
                }
                let (cx, cy) = (x as f64 + 0.5, y as f64 + 0.5);
                match groups.iter_mut().find(|g| (g.0 .0 - x).abs() <= 4 && (g.0 .1 - y).abs() <= 4) {
                    Some(g) => {
                        g.1 += cx;
                        g.2 += cy;
                        g.3 = g.3.max(v);
                        g.4 += 1;
                    }
                    None => groups.push(((x, y), cx, cy, v, 1)),
                }
            } else if v >= 1 && hash(x, y, 23) % 3 == 0 {
                let narrow = (-3..=3).all(|dy| (-3..=3).all(|dx| at(x + dx, y + dy).is_none_or(|n| n <= 2)));
                if narrow && !picked.iter().any(|&(px, py)| (px - x).abs() < 7 && (py - y).abs() < 7) {
                    picked.push((x, y));
                    let pick = (hash(x, y, 24) % temple.lamp_lights.len().max(1) as u32) as usize;
                    lamps.push(Lamp {
                        x: x as f64 + 0.5,
                        y: y as f64 + 0.5,
                        top: base - tier_depth(v),
                        drop: 0.9 + unit(hash(x, y, 25)) * 0.9,
                        pick,
                        light: temple.lamp_lights.get(pick).copied().unwrap_or(temple.light),
                        phase: unit(hash(x, y, 26)) as f32 * std::f32::consts::TAU,
                    });
                }
            }
        }
    }
    for ((fx, fy), sx, sy, v, n) in groups {
        let (kx, ky) = (sx / n as f64, sy / n as f64);
        let ground = world.level_tile(level, kx as i32, ky as i32).and_then(|t| data.grounds.get(&t)).map(|g| g.id.as_str());
        let light = temple.lights.iter().find(|(name, _)| Some(*name) == ground).map_or(temple.light, |l| l.1);
        let md = v as f64;
        keels.push(Keel {
            x: kx,
            y: ky,
            top: base - tier_depth(v),
            length: (4.0 + md * 0.8).min(16.0),
            half: (0.3 + md * 0.03).min(0.75),
            light,
            phase: unit(hash(fx, fy, 21)) as f32 * std::f32::consts::TAU,
        });
    }
}

/// A light's halo: squares of a picture's pixels round (x, y) on the screen, fainter outward.
fn halo(out: &mut Vec<Tri>, depth: f32, white: AtlasRect, at: [f32; 2], px: f32, light: u32, strength: f32) {
    let [r, g, b] = bsk_render::rgb_f32(light);
    for (k, a) in [(4.5f32, 0.07f32), (3.0, 0.12), (1.8, 0.22)] {
        let s = (k * px).round();
        let pts = [[at[0] - s, at[1] - s], [at[0] + s, at[1] - s], [at[0] + s, at[1] + s], [at[0] - s, at[1] + s]];
        let c = [r, g, b, a * strength];
        quad(out, depth, white, pts, (1.0, 1.0), c, c);
    }
    // its heart: a cross of light, white in the middle
    let c = [r * 0.5 + 0.5, g * 0.5 + 0.5, b * 0.5 + 0.5, strength.min(1.0)];
    for (w, h) in [(1.5f32, 0.5f32), (0.5, 1.5)] {
        let pts = [[at[0] - w * px, at[1] - h * px], [at[0] + w * px, at[1] - h * px], [at[0] + w * px, at[1] + h * px], [at[0] - w * px, at[1] + h * px]];
        quad(out, depth, white, pts, (1.0, 1.0), c, c);
    }
}

/// Motes falling from a light at (x, y, z) into the dark, `count` of them, `fall` tiles before
/// they're gone, each taking `ms` to fall.
#[allow(clippy::too_many_arguments)]
fn motes(out: &mut Vec<Tri>, depth: f32, white: AtlasRect, cam: &Camera, (x, y, z): (f64, f64, f64), light: u32, count: u32, fall: f64, ms: f32, time: i32, seed: u32) {
    let [r, g, b] = bsk_render::rgb_f32(light);
    let px = (cam.scale / 8.0) as f32;
    for i in 0..count {
        let h = hash(seed as i32, i as i32, 31);
        let p = ((time as f32 / ms) + unit(h) as f32).fract();
        let drift = (unit(hash(seed as i32, i as i32, 32)) - 0.5) * 0.9;
        let sway = (p as f64 * 5.0 + unit(h) * 6.0).sin() * 0.12;
        let pf = p as f64;
        let at = cam.to_screen(x + drift * pf + sway, y, z - fall * pf * pf.sqrt());
        let a = (1.0 - p).powf(1.3) * 0.9 * (p * 8.0).min(1.0);
        let white_ish = i % 3 == 0;
        let c = if white_ish { [1.0, 1.0, 1.0, a] } else { [r, g, b, a] };
        let s = if i % 4 == 0 { px } else { px * 0.5 };
        let (sx, sy) = ((at[0] / px).round() * px, (at[1] / px).round() * px);
        let pts = [[sx - s / 2.0, sy - s / 2.0], [sx + s / 2.0, sy - s / 2.0], [sx + s / 2.0, sy + s / 2.0], [sx - s / 2.0, sy + s / 2.0]];
        quad(out, depth, white, pts, (1.0, 1.0), c, c);
    }
}

impl Undersides {
    /// The Duat's undersides (`Style::temple`): the tiers, then the keels and the lamps, back to
    /// front.
    #[allow(clippy::too_many_arguments)]
    fn draw_temple(&mut self, world: &World, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, cam: &Camera, (x0, x1, y0, y1): (i32, i32, i32, i32), style: &Style, temple: &Temple, time: i32) {
        let pics = |name: &str| data.ground_ids.get(name).map_or_else(Vec::new, |&t| crate::ground::pictures(data, sprites, t));
        let (rock, lip, glyph) = (pics(style.rock), pics(temple.lip), pics(temple.glyph));
        if rock.is_empty() || lip.is_empty() || glyph.is_empty() {
            return;
        }
        let frieze = Some(pics(style.soil)).filter(|v| !v.is_empty()).unwrap_or_else(|| rock.clone());
        let keel = Some(pics(temple.keel)).filter(|v| !v.is_empty()).unwrap_or_else(|| rock.clone());
        let lamp = pics(temple.lamp);
        let white = renderer.white();
        let [hr, hg, hb] = bsk_render::rgb_f32(style.haze);
        let hazed = |k: f32, t: f32, a: f32| {
            let haze = 0.7 * t.clamp(0.0, 1.0);
            [k * (1.0 - haze) + hr * haze, k * (1.0 - haze) + hg * haze, k * (1.0 - haze) + hb * haze, a]
        };
        let secs = time as f32 / 1000.0;
        let px = (cam.scale / 8.0) as f32;
        let full = TIER_H * TIERS as f64;
        let mut tris: Vec<Tri> = Vec::new();
        let (cx0, cx1) = (x0.max(0).div_euclid(CHUNK), x1.min(world.width - 1).div_euclid(CHUNK));
        let (cy0, cy1) = (y0.max(0).div_euclid(CHUNK), y1.min(world.height - 1).div_euclid(CHUNK));
        for level in 0..world.level_count() as u8 {
            for cy in cy0..=cy1 {
                for cx in cx0..=cx1 {
                    let faces = self.chunk(world, level, cx, cy);
                    for f in faces.iter() {
                        let (a, b) = (f.a, f.b);
                        let (p0, p1, p3) = (cam.to_screen(a[0], a[1], f.top), cam.to_screen(b[0], b[1], f.top), cam.to_screen(a[0], a[1], f.bottom));
                        if (p1[0] - p0[0]) * (p3[1] - p0[1]) - (p1[1] - p0[1]) * (p3[0] - p0[0]) >= 0.0 {
                            continue;
                        }
                        let depth = cam.to_screen((a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0, 0.0)[1];
                        let lit = shade([b[1] - a[1], a[0] - b[0], 0.0]) * f.tone;
                        let base = f.top + f.under_rim;
                        let at = |z: f64| ((base - z) / full) as f32;
                        let pick = |v: &Vec<AtlasRect>| v[f.pick as usize % v.len()];
                        let mut band = |hi: f64, lo: f64, rect: AtlasRect, c0: [f32; 4], c1: [f32; 4]| {
                            let pts = [cam.to_screen(a[0], a[1], hi), cam.to_screen(b[0], b[1], hi), cam.to_screen(b[0], b[1], lo), cam.to_screen(a[0], a[1], lo)];
                            let v = (hi - lo) as f32;
                            quad(&mut tris, depth, rect, pts, (v, v), c0, c1);
                        };
                        let stone = |z: f64| hazed(lit * (1.0 - 0.55 * at(z)), at(z), 1.0);
                        let mut top = f.top;
                        // the frieze under the rim, on the first tier
                        if f.under_rim < 0.01 && f.top - f.bottom > FRIEZE + LIP {
                            band(top, top - FRIEZE, pick(&frieze), stone(top), stone(top - FRIEZE));
                            top -= FRIEZE;
                        }
                        // the masonry, a tile at a time, down to the glyphs (on the second and
                        // fourth tiers, each its own signs) and the gilded foot
                        let glyphs = f.tier == 1 || f.tier == 3;
                        let foot = f.bottom + LIP + if glyphs { GLYPH } else { 0.0 };
                        let mut course = 0;
                        while top - foot > 0.01 {
                            let low = (top - 1.0).max(foot);
                            let rect = rock[(f.pick as usize + course) % rock.len()];
                            band(top, low, rect, stone(top), stone(low));
                            top = low;
                            course += 1;
                        }
                        if glyphs {
                            // their light runs round the tier
                            let (mx, my) = ((a[0] + b[0]) as f32 / 2.0, (a[1] + b[1]) as f32 / 2.0);
                            let run = 0.5 + 0.5 * (secs * 1.6 - (mx + my) * 0.35 + f.tier as f32).sin();
                            let k = (0.62 + 0.38 * run.powf(3.0)) * (1.0 - 0.45 * at(top));
                            let c = hazed(k, at(top) * 0.4, 1.0);
                            // half the pictures the second tier's signs, half the fourth's
                            let half = (glyph.len() / 2).max(1);
                            let rect = glyph[(if f.tier == 1 { 0 } else { half }) + f.pick as usize % half];
                            band(top, top - GLYPH, rect, c, c);
                            top -= GLYPH;
                        }
                        let gold = |z: f64| hazed((lit * 1.08).min(1.0) * (1.0 - 0.6 * at(z)), at(z), 1.0);
                        band(top, f.bottom, pick(&lip), gold(top), gold(f.bottom));
                    }
                }
            }
        }
        // the keels: an obelisk hanging point down, its capital first, a light at its tip
        for (i, k) in self.keels.iter().enumerate() {
            if k.x < x0 as f64 - 3.0 || k.x > x1 as f64 + 3.0 || k.y < y0 as f64 - 3.0 || k.y > y1 as f64 + 3.0 {
                continue;
            }
            let depth = cam.to_screen(k.x, k.y, 0.0)[1];
            let capital = 0.55;
            let shaft = k.length * 0.8 - capital;
            let (z_cap, z_shaft, z_tip) = (k.top - capital, k.top - capital - shaft, k.top - k.length);
            let corners = |half: f64| [[k.x - half, k.y - half], [k.x + half, k.y - half], [k.x + half, k.y + half], [k.x - half, k.y + half]];
            let at = |z: f64| ((k.top - z) / (k.length + 4.0) * 0.6 + 0.35) as f32;
            for side in 0..4 {
                let (j, n) = (side, (side + 1) % 4);
                // the capital: gold, wider than the shaft
                let cap = corners(k.half * 1.5);
                let (a, b) = (cap[j], cap[n]);
                let (p0, p1, p3) = (cam.to_screen(a[0], a[1], k.top), cam.to_screen(b[0], b[1], k.top), cam.to_screen(a[0], a[1], z_cap));
                let facing = (p1[0] - p0[0]) * (p3[1] - p0[1]) - (p1[1] - p0[1]) * (p3[0] - p0[0]) < 0.0;
                if !facing {
                    continue;
                }
                let lit = shade([b[1] - a[1], a[0] - b[0], 0.0]);
                let pts = [p0, p1, cam.to_screen(b[0], b[1], z_cap), p3];
                let c = hazed((lit * 1.05).min(1.0), at(k.top) * 0.6, 1.0);
                quad(&mut tris, depth + 0.002, lip[i % lip.len()], pts, (0.25, 0.25), c, c);
                // the shaft, tapering, a tile at a time
                let (top_half, low_half) = (k.half, k.half * 0.78);
                let mut z = z_cap;
                while z - z_shaft > 0.01 {
                    let low = (z - 1.0).max(z_shaft);
                    let t0 = (z_cap - z) / shaft;
                    let t1 = (z_cap - low) / shaft;
                    let (h0, h1) = (top_half + (low_half - top_half) * t0, top_half + (low_half - top_half) * t1);
                    let (c0, c1) = (corners(h0), corners(h1));
                    let pts = [cam.to_screen(c0[j][0], c0[j][1], z), cam.to_screen(c0[n][0], c0[n][1], z), cam.to_screen(c1[n][0], c1[n][1], low), cam.to_screen(c1[j][0], c1[j][1], low)];
                    let v = (z - low) as f32;
                    quad(&mut tris, depth + 0.001, keel[(i + side) % keel.len()], pts, (v, v), hazed(lit * (1.0 - 0.4 * at(z)), at(z), 1.0), hazed(lit * (1.0 - 0.4 * at(low)), at(low), 1.0));
                    z = low;
                }
                // the pyramidion: gold, to the point
                let c1 = corners(low_half);
                let tip = cam.to_screen(k.x, k.y, z_tip);
                let slope = low_half / (z_shaft - z_tip).max(0.1);
                let lit_p = shade([(b[1] - a[1]) * 1.0, (a[0] - b[0]) * 1.0, -slope * 2.0]);
                let c = hazed((lit_p * 1.1).min(1.0), at(z_tip) * 0.5, 1.0);
                tris.push((depth + 0.003, lip[(i + 1) % lip.len()], [cam.to_screen(c1[j][0], c1[j][1], z_shaft), cam.to_screen(c1[n][0], c1[n][1], z_shaft), tip], [[0.0, 0.0], [1.0, 0.0], [0.5, 0.25]], [c, c, c]));
            }
            // the light at its tip, breathing, and the motes it sheds
            let breathe = 0.75 + 0.25 * (secs * 1.3 + k.phase).sin();
            let orb = cam.to_screen(k.x, k.y, z_tip - 0.45);
            halo(&mut tris, depth + 0.004, white, orb, px, k.light, breathe);
            motes(&mut tris, depth + 0.005, white, cam, (k.x, k.y, z_tip - 0.6), k.light, 9, 7.0, 2600.0, time, i as u32 * 7 + 1);
            // a faint shaft of its light falling away below
            let [r, g, b] = bsk_render::rgb_f32(k.light);
            let (top_l, low_l) = (cam.to_screen(k.x, k.y, z_tip - 0.6), cam.to_screen(k.x, k.y, z_tip - 8.0));
            let w = 1.5 * px;
            quad(&mut tris, depth + 0.0045, white, [[top_l[0] - w, top_l[1]], [top_l[0] + w, top_l[1]], [low_l[0] + w * 0.3, low_l[1]], [low_l[0] - w * 0.3, low_l[1]]], (1.0, 1.0), [r, g, b, 0.16 * breathe], [r, g, b, 0.0]);
        }
        // the lamps: a chain down from the way, the lamp swinging a little on it, its light
        for (i, l) in self.lamps.iter().enumerate() {
            if l.x < x0 as f64 - 2.0 || l.x > x1 as f64 + 2.0 || l.y < y0 as f64 - 2.0 || l.y > y1 as f64 + 2.0 {
                continue;
            }
            let depth = cam.to_screen(l.x, l.y, 0.0)[1];
            let swing = (secs * 0.9 + l.phase).sin() as f64 * 0.09;
            let top = cam.to_screen(l.x, l.y, l.top);
            let low = cam.to_screen(l.x + swing, l.y, l.top - l.drop);
            let w = 0.5 * px;
            let chain = hazed(0.55, 0.3, 1.0);
            let chain = [chain[0] * 0.9, chain[1] * 0.72, chain[2] * 0.35, 1.0];
            quad(&mut tris, depth, white, [[top[0] - w, top[1]], [top[0] + w, top[1]], [low[0] + w, low[1]], [low[0] - w, low[1]]], (1.0, 1.0), chain, chain);
            let flicker = 0.8 + 0.2 * (secs * 2.3 + l.phase).sin() * (secs * 3.7 + l.phase * 2.0).sin();
            let centre = [low[0], low[1] + 3.5 * px];
            halo(&mut tris, depth + 0.001, white, centre, px * 0.8, l.light, flicker * 0.8);
            if let Some(&pic) = lamp.get(l.pick % lamp.len().max(1)) {
                let s = 4.0 * px;
                let pts = [[centre[0] - s, centre[1] - s], [centre[0] + s, centre[1] - s], [centre[0] + s, centre[1] + s], [centre[0] - s, centre[1] + s]];
                quad(&mut tris, depth + 0.002, pic, pts, (1.0, 1.0), [1.0; 4], [1.0; 4]);
            }
            motes(&mut tris, depth + 0.003, white, cam, (l.x + swing, l.y, l.top - l.drop - 0.9), l.light, 3, 3.0, 2200.0, time, 9000 + i as u32);
        }
        tris.sort_by(|a, b| a.0.total_cmp(&b.0));
        for (_, rect, pts, uvs, muls) in tris {
            renderer.triangle_colors(rect, pts, uvs, muls);
        }
    }
}
