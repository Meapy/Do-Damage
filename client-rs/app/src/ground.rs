//! Ground tiles as the AIR client draws them (`Square.rebuild3D`, `SquareFace`, `TileRedrawer`):
//! a tile whose neighbours have a higher blend priority gets their texture blended into its
//! corners through the edge masks; animated tiles (water, lava) scroll their texture. Composite
//! tiles take a quarter from each neighbour; tiles with `<Edge>` draw it toward empty squares.

use crate::sprites::Sprites;
use bsk_data::{AnimateKind, GameData, TextureData, TextureRef};
use bsk_render::{AtlasRect, Quad, Renderer, Tint};
use bsk_world::World;
use image::RgbaImage;

const INNER: usize = 0;
const SIDE0: usize = 1;
const SIDE1: usize = 2;
const OUTER: usize = 3;
const INNER_P1: usize = 4;
const INNER_P2: usize = 5;

/// The part of a picture a square shows: its corner and size, of the whole picture's 0 to 1. All
/// of it, but for a flowing mosaic, whose pictures are one that runs on under every square.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Part {
    pub at: [f64; 2],
    pub size: [f64; 2],
}

impl Part {
    pub const WHOLE: Part = Part { at: [0.0, 0.0], size: [1.0, 1.0] };

    /// Square (x, y)'s of a picture `w` by `h` squares big.
    fn of((w, h): (i32, i32), x: i32, y: i32) -> Part {
        let (fw, fh) = (w as f64, h as f64);
        Part { at: [x.rem_euclid(w) as f64 / fw, y.rem_euclid(h) as f64 / fh], size: [1.0 / fw, 1.0 / fh] }
    }
}

/// What to draw for one square.
#[derive(Clone, Copy)]
pub struct TileLayers {
    /// The tile's own texture (scrolling if animated), unless the blended image replaces it.
    pub base: Option<(AtlasRect, AnimateKind, f64, f64)>,
    /// Which part of `base`'s picture, and of `film`'s, this square shows.
    pub base_part: Part,
    pub film_part: Part,
    /// The lamplight on it (`Ground::light`); the blended image has its own in it.
    pub light: Option<[f32; 3]>,
    /// The blended corners, over the base.
    pub overlay: Option<AtlasRect>,
    /// A `<Roof/>` ground's `<Top>`, drawn a tile up over whoever walks under it (the Woodland
    /// Labyrinth's covered passages).
    pub roof: Option<(AtlasRect, AnimateKind, f64, f64)>,
    /// A `<Top>` that lies on the ground (`Ground::top_on_ground`), over the tile and its blended
    /// corners. Other grounds' tops aren't drawn.
    pub film: Option<(AtlasRect, AnimateKind, f64, f64)>,
    /// How far objects standing here sink, in sprite pixels (`Square.sink_`).
    pub sink: i32,
}

/// The side of a chunk of `Squares`, in squares.
const CHUNK: usize = 32;

/// Something kept for each square of a map once it's worked out, in chunks made as they're first
/// needed: a realm is 2048 squares a side, and we only ever see a little of it.
struct Squares<T> {
    width: usize,
    height: usize,
    chunks: Vec<Option<Box<[Option<T>]>>>,
}

impl<T: Copy> Squares<T> {
    fn new(width: i32, height: i32) -> Self {
        let (width, height) = (width.max(0) as usize, height.max(0) as usize);
        let chunks = width.div_ceil(CHUNK) * height.div_ceil(CHUNK);
        Self { width, height, chunks: std::iter::repeat_with(|| None).take(chunks).collect() }
    }

    /// Square (x, y)'s chunk and its place there, if it's on the map.
    fn at(&self, x: i32, y: i32) -> Option<(usize, usize)> {
        let (x, y) = (usize::try_from(x).ok()?, usize::try_from(y).ok()?);
        (x < self.width && y < self.height).then(|| (x / CHUNK + y / CHUNK * self.width.div_ceil(CHUNK), x % CHUNK + y % CHUNK * CHUNK))
    }

    /// What's kept for a square (None: not worked out).
    fn get(&self, x: i32, y: i32) -> Option<T> {
        let (chunk, i) = self.at(x, y)?;
        self.chunks[chunk].as_ref()?[i]
    }

    fn set(&mut self, x: i32, y: i32, value: T) {
        if let Some((chunk, i)) = self.at(x, y) {
            self.chunks[chunk].get_or_insert_with(|| vec![None; CHUNK * CHUNK].into_boxed_slice())[i] = Some(value);
        }
    }

    fn forget(&mut self, x: i32, y: i32) {
        if let Some((chunk, i)) = self.at(x, y) {
            if let Some(chunk) = &mut self.chunks[chunk] {
                chunk[i] = None;
            }
        }
    }
}

#[derive(Default)]
pub struct Ground {
    /// Per quadrant (0..4): the six mask sets, each a list of 4×4 alpha images.
    masks: Option<Vec<[Vec<RgbaImage>; 6]>>,
    /// Blended tiles by the nine types, whether over the tile's own picture, and which picture
    /// each mosaic among them shows there (0 for the rest).
    cache: rustc_hash::FxHashMap<([u16; 9], bool, [u8; 9]), Option<AtlasRect>>,
    composites: rustc_hash::FxHashMap<([u16; 4], [u8; 4]), Option<AtlasRect>>,
    /// Edged tiles by (type, which of the eight neighbours need no edge, a mosaic's picture).
    edges: rustc_hash::FxHashMap<(u16, u8, u8), Option<AtlasRect>>,
    /// The flowing mosaics' pictures (a ground's own, or its Top's: true) put together as one.
    flows: rustc_hash::FxHashMap<(u16, bool), Option<AtlasRect>>,
    /// Each square's layers once worked out (outer None: not yet), a list per floor (one on a
    /// flat map), for the World `world_id`, up to `log_seen` of its tile log and `layers_seen`
    /// of its floors (`World::layers_gen`). A square is worked out again when it or a neighbour
    /// changes.
    squares: Vec<Squares<Option<TileLayers>>>,
    /// The map's size `squares` is for.
    size: (i32, i32),
    world_id: u64,
    log_seen: usize,
    layers_seen: u32,
    /// Connected walls' faces and top texture by object id, with the CONNECT stat and type
    /// they were worked out for (they only change if those do).
    pub walls: rustc_hash::FxHashMap<i32, (i32, u16, std::rc::Rc<WallLook>)>,
    /// On stacked floors, each floor's ground, faces and railings (`view::floors`).
    pub floors: crate::view::FloorCache,
    /// The sunset sky behind the islands (`sunset`), built for the window's size.
    pub sky: crate::sunset::Sunset,
    /// What hangs under the islands into that sky (`islands`).
    pub undersides: crate::islands::Undersides,
    /// The void's starry sky behind the Black Between (`voidsky`).
    pub void_sky: crate::voidsky::VoidSky,
    /// The ember sky round the Crucible's floors (`cruciblesky`).
    pub crucible_sky: crate::cruciblesky::CrucibleSky,
    /// The polar night round the Ice Tomb (`aurorasky`).
    pub aurora_sky: crate::aurorasky::AuroraSky,
    /// The falling code round The Machine (`machinesky`).
    pub machine_sky: crate::machinesky::MachineSky,
}

/// What a connected wall draws: its faces, its side and top textures.
pub struct WallLook {
    pub faces: Vec<crate::connected::Face>,
    pub rotation: i32,
    pub side: Option<AtlasRect>,
    pub top: Option<AtlasRect>,
}

/// One floor's squares (the map's on a flat map): what the blending looks at.
#[derive(Clone, Copy)]
struct Floor<'a> {
    world: &'a World,
    level: u8,
}

impl Floor<'_> {
    fn tile(&self, x: i32, y: i32) -> Option<u16> {
        self.world.level_tile(self.level, x, y)
    }
}

/// The tile type of a composite square (`TileRedrawer`'s 253).
const COMPOSITE: u16 = 253;
/// `getCompositeSig`'s "nothing here".
const NONE: u16 = 255;

/// `BitmapUtil.rotateBitmapData` for square images: `turns` quarter turns clockwise.
fn rotate(img: &RgbaImage, turns: i32) -> RgbaImage {
    let n = img.width();
    RgbaImage::from_fn(n, n, |x, y| {
        let (sx, sy) = match turns.rem_euclid(4) {
            0 => (x, y),
            1 => (y, n - 1 - x),
            2 => (n - 1 - x, n - 1 - y),
            _ => (n - 1 - y, x),
        };
        *img.get_pixel(sx, sy)
    })
}

/// Which of its pictures a ground lends the squares it's blended into or edged at (x, y):
/// texture 0, even for random textures (`GroundLibrary.getBitmapData(type)`), but a mosaic's own
/// one there, so that its pattern runs on to the seam.
fn picture_at(data: &GameData, tile: u16, x: i32, y: i32) -> u8 {
    data.grounds.get(&tile).filter(|g| g.mosaic.is_some()).map_or(0, |g| g.picture(x, y).clamp(0, 255) as u8)
}

/// A ground's `picture_at`, as its lamp lights it.
fn lit_texture(data: &GameData, sprites: &Sprites, tile: u16, picture: u8) -> Option<RgbaImage> {
    let ground = data.grounds.get(&tile)?;
    let mut img = match &ground.texture.pick(picture as i32).main {
        TextureRef::Image { set, index } => sprites.tile_src(set, *index).map(|r| sprites.pixels(r)),
        _ => None,
    }?;
    if let Some(light) = ground.light {
        for p in img.pixels_mut() {
            for (c, l) in light.iter().enumerate() {
                p[c] = (p[c] as f32 * l).round().min(255.0) as u8;
            }
        }
    }
    Some(img)
}

/// `TextureData.getTexture(0)` of a ground's Edge, Corner or InnerCorner.
fn image0(sprites: &Sprites, tex: &TextureData) -> Option<RgbaImage> {
    match &tex.pick(0).main {
        TextureRef::Image { set, index } => sprites.tile_src(set, *index).map(|r| sprites.pixels(r)),
        _ => None,
    }
}

/// `copyPixels(src, src.rect, origin, null, null, mergeAlpha = true)`: `src` laid over `out`.
fn draw_over(out: &mut RgbaImage, src: &RgbaImage) {
    let opaque = RgbaImage::from_pixel(4, 4, image::Rgba([0, 0, 0, 255]));
    for py in [0, 4] {
        for px in [0, 4] {
            copy_masked(out, src, &opaque, px, py);
        }
    }
}

fn texture_rect(sprites: &Sprites, tex: &TextureData, pick: i32) -> Option<AtlasRect> {
    match &tex.pick(pick).main {
        TextureRef::Image { set, index } => sprites.tile(set, *index),
        _ => None,
    }
}

/// A ground's own texture at a square, with no blending or edges (the floors of a world of
/// stacked floors, `view::floors`).
pub fn plain(data: &GameData, sprites: &Sprites, tile: u16, x: i32, y: i32) -> Option<AtlasRect> {
    let ground = data.grounds.get(&tile)?;
    texture_rect(sprites, &ground.texture, ground.picture(x, y))
}

/// Every picture a ground has, in its XML's order (one, unless it's a `<RandomTexture>`).
pub fn pictures(data: &GameData, sprites: &Sprites, tile: u16) -> Vec<AtlasRect> {
    let Some(g) = data.grounds.get(&tile) else { return Vec::new() };
    let n = match &g.texture.main {
        TextureRef::Random(choices) => choices.len().max(1),
        _ => 1,
    };
    (0..n as i32).filter_map(|i| texture_rect(sprites, &g.texture, i)).collect()
}

/// What a ground shows on its sides where it drops, on stacked floors: its `<Face>` (stone under
/// a floor's edge) and true, or its own texture and false.
pub fn face(data: &GameData, sprites: &Sprites, tile: u16, x: i32, y: i32) -> Option<(AtlasRect, bool)> {
    match data.grounds.get(&tile)?.xml.child("Face") {
        Some(face) => texture_rect(sprites, &TextureData::from_xml(face), bsk_data::ground::tile_hash(x, y)).map(|r| (r, true)),
        None => plain(data, sprites, tile, x, y).map(|r| (r, false)),
    }
}

impl Ground {
    fn masks(&mut self, sprites: &Sprites) -> &Vec<[Vec<RgbaImage>; 6]> {
        self.masks.get_or_insert_with(|| {
            let set = |name: &str| -> Vec<RgbaImage> {
                let count = sprites.set(name).map_or(0, |s| s.count);
                (0..count).filter_map(|i| sprites.tile_src(name, i)).map(|r| sprites.pixels(r)).collect()
            };
            let (inner, side, outer, p1, p2) =
                (set("inner_mask"), set("sides_mask"), set("outer_mask"), set("innerP1_mask"), set("innerP2_mask"));
            let rot = |v: &Vec<RgbaImage>, t: i32| v.iter().map(|m| rotate(m, t)).collect::<Vec<_>>();
            [-1, 0, 2, 1]
                .iter()
                .map(|&i| [rot(&inner, i), rot(&side, i - 1), rot(&side, i), rot(&outer, i), rot(&p1, i), rot(&p2, i)])
                .collect()
        })
    }

    /// Forget squares whose tile, or a neighbour's, changed since last time (all of them for a
    /// new map).
    fn sync(&mut self, world: &World) {
        let floors = world.level_count();
        let size = (world.width, world.height);
        if self.world_id != world.id() || self.squares.is_empty() || self.size != size {
            self.world_id = world.id();
            self.size = size;
            self.squares = (0..floors).map(|_| Squares::new(size.0, size.1)).collect();
            self.log_seen = 0;
            self.layers_seen = world.layers_gen();
            self.walls.clear();
        }
        // the floors above the map came (or came again): work them out afresh
        if self.layers_seen != world.layers_gen() || self.squares.len() != floors {
            self.layers_seen = world.layers_gen();
            self.squares.truncate(1);
            self.squares.resize_with(floors, || Squares::new(size.0, size.1));
        }
        let log = world.tile_log();
        if self.log_seen == log.len() {
            return;
        }
        // on every floor: a square of one changed mid-run (`World::patch_floors`) is logged as
        // the map's are
        let w = world.width;
        for &i in &log[self.log_seen..] {
            let (x, y) = (i as i32 % w, i as i32 / w);
            for dy in -1..=1 {
                for dx in -1..=1 {
                    for floor in self.squares.iter_mut() {
                        floor.forget(x + dx, y + dy);
                    }
                }
            }
        }
        self.log_seen = log.len();
    }

    /// The layers for square (x, y) (of the map: the lowest floor).
    pub fn layers(&mut self, world: &World, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, x: i32, y: i32) -> Option<TileLayers> {
        self.layers_on(world, data, sprites, renderer, 0, x, y)
    }

    /// The layers for square (x, y) of a floor (stacked floors: each blends with its own
    /// neighbours, its water flows, as the map's does).
    #[allow(clippy::too_many_arguments)]
    pub fn layers_on(&mut self, world: &World, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, level: u8, x: i32, y: i32) -> Option<TileLayers> {
        self.sync(world);
        if x < 0 || y < 0 || x >= world.width || y >= world.height {
            return None;
        }
        if let Some(cached) = self.squares.get(level as usize)?.get(x, y) {
            return cached;
        }
        let at = Floor { world, level };
        let layers = self.work_out(at, data, sprites, renderer, x, y);
        self.squares[level as usize].set(x, y, layers);
        layers
    }

    fn work_out(&mut self, world: Floor, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, x: i32, y: i32) -> Option<TileLayers> {
        let tile = world.tile(x, y)?;
        let ground = data.grounds.get(&tile)?;
        let animated = ground.animate.kind != AnimateKind::None;
        let mut base_rect = texture_rect(sprites, &ground.texture, ground.picture(x, y));
        let (mut base_part, mut film_part) = (Part::WHOLE, Part::WHOLE);
        if let Some(size) = ground.mosaic.filter(|_| animated) {
            if let Some(whole) = self.flow(sprites, renderer, (tile, false), &ground.texture, size) {
                (base_rect, base_part) = (Some(whole), Part::of(size, x, y));
            }
        }
        // TileRedrawer.redraw: composite, else edges, else blending.
        let overlay = if tile == COMPOSITE {
            self.composite(world, data, sprites, renderer, x, y)
        } else if ground.edge.is_some() {
            self.edged(world, data, sprites, renderer, x, y)
        } else {
            self.blended(world, data, sprites, renderer, x, y, !animated)
        };
        let sink = if ground.sink { if overlay.is_some() { 6 } else { 12 } } else { 0 };
        let base = if animated {
            base_rect.map(|r| (r, ground.animate.kind, ground.animate.dx, ground.animate.dy))
        } else if overlay.is_some() {
            // The blended image already holds the tile's own texture underneath.
            None
        } else {
            base_rect.map(|r| (r, AnimateKind::None, 0.0, 0.0))
        };
        let top = ground.top.as_ref().and_then(|(tex, a)| {
            if let Some(size) = ground.top_mosaic {
                if let Some(whole) = self.flow(sprites, renderer, (tile, true), tex, size) {
                    film_part = Part::of(size, x, y);
                    return Some((whole, a.kind, a.dx, a.dy));
                }
            }
            texture_rect(sprites, tex, bsk_data::ground::tile_hash(x, y)).map(|r| (r, a.kind, a.dx, a.dy))
        });
        let (roof, film) = (top.filter(|_| ground.xml.has("Roof")), top.filter(|_| ground.top_on_ground));
        Some(TileLayers { base, base_part, film_part, light: ground.light, overlay, roof, film, sink })
    }

    /// A mosaic's pictures put together, so that it can flow on from square to square.
    fn flow(&mut self, sprites: &Sprites, renderer: &mut Renderer, key: (u16, bool), tex: &TextureData, (w, h): (i32, i32)) -> Option<AtlasRect> {
        *self.flows.entry(key).or_insert_with(|| {
            let mut out: Option<RgbaImage> = None;
            for i in 0..w * h {
                let TextureRef::Image { set, index } = &tex.pick(i).main else { return None };
                let piece = sprites.pixels(sprites.tile_src(set, *index)?);
                let (pw, ph) = piece.dimensions();
                let out = out.get_or_insert_with(|| RgbaImage::new(pw * w as u32, ph * h as u32));
                image::imageops::replace(out, &piece, ((i % w) as u32 * pw) as i64, ((i / w) as u32 * ph) as i64);
            }
            renderer.add_image(&out?)
        })
    }

    /// `getCompositeSig` and `buildComposite`: each quarter shows the neighbour beside it with
    /// the higher composite priority, or the diagonal one if neither side takes part.
    fn composite(&mut self, world: Floor, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, x: i32, y: i32) -> Option<AtlasRect> {
        let priority = |t: Option<u16>| t.and_then(|t| data.grounds.get(&t)).map_or(-1, |g| g.composite_priority);
        let at = |dx: i32, dy: i32| world.tile(x + dx, y + dy);
        let (n1, n3, n5, n7) = (at(0, -1), at(-1, 0), at(1, 0), at(0, 1));
        let (p1, p3, p5, p7) = (priority(n1), priority(n3), priority(n5), priority(n7));
        let pick = |pa: i32, a: Option<u16>, pb: i32, b: Option<u16>, diagonal: (i32, i32)| -> u16 {
            if pa < 0 && pb < 0 {
                let d = at(diagonal.0, diagonal.1);
                if priority(d) < 0 { NONE } else { d.unwrap_or(NONE) }
            } else if pa < pb {
                b.unwrap_or(NONE)
            } else {
                a.unwrap_or(NONE)
            }
        };
        let sig = [
            pick(p1, n1, p3, n3, (-1, -1)),
            pick(p1, n1, p5, n5, (1, -1)),
            pick(p3, n3, p7, n7, (-1, 1)),
            pick(p5, n5, p7, n7, (1, 1)),
        ];
        let shown = sig.map(|t| picture_at(data, t, x, y));
        if let Some(cached) = self.composites.get(&(sig, shown)) {
            return *cached;
        }
        // Opaque black, as fine as the finest neighbour, with each neighbour's quarter copied in.
        let fine = sig.iter().zip(shown).filter(|(&t, _)| t != NONE).filter_map(|(&t, p)| lit_texture(data, sprites, t, p)).map(|t| t.width() / 8).max().unwrap_or(1).clamp(1, 4);
        let mut out = RgbaImage::from_pixel(8 * fine, 8 * fine, image::Rgba([0, 0, 0, 255]));
        let half = 4 * fine;
        for (q, &t) in sig.iter().enumerate() {
            let Some(tex) = (t != NONE).then(|| lit_texture(data, sprites, t, shown[q])).flatten() else { continue };
            let tex = finer(tex, fine);
            let (px, py) = ((q as u32 % 2) * half, (q as u32 / 2) * half);
            for yy in py..py + half {
                for xx in px..px + half {
                    let p = tex.get_pixel(xx, yy);
                    out.put_pixel(xx, yy, image::Rgba([p[0], p[1], p[2], 255]));
                }
            }
        }
        let result = renderer.add_image(&out);
        self.composites.insert((sig, shown), result);
        result
    }

    /// `getEdgeSig` and `drawEdges`: the tile with its edge drawn on each side that borders an
    /// empty square (or, in SameTypeEdgeMode, any other type), and corners to match.
    fn edged(&mut self, world: Floor, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, x: i32, y: i32) -> Option<AtlasRect> {
        let tile = world.tile(x, y)?;
        let ground = data.grounds.get(&tile)?;
        // Bit i set: neighbour i (row by row, 4 = the tile) needs no edge.
        let mut bits = 0u16;
        let mut i = 0;
        for ny in y - 1..=y + 1 {
            for nx in x - 1..=x + 1 {
                if i != 4 {
                    let ok = match world.tile(nx, ny) {
                        None => true,
                        Some(t) if ground.same_type_edge_mode => t == tile,
                        Some(t) => t != NONE,
                    };
                    if ok {
                        bits |= 1 << i;
                    }
                }
                i += 1;
            }
        }
        if bits == 0b1_1110_1111 {
            return None;
        }
        // Pack the eight neighbours into a byte for the cache.
        let key = ((bits & 0b1111) | ((bits >> 1) & 0b1111_0000)) as u8;
        let picture = picture_at(data, tile, x, y);
        if let Some(cached) = self.edges.get(&(tile, key, picture)) {
            return *cached;
        }
        let result = self.draw_edges(data, sprites, tile, picture, bits).and_then(|img| renderer.add_image(&img));
        self.edges.insert((tile, key, picture), result);
        result
    }

    fn draw_edges(&mut self, data: &GameData, sprites: &Sprites, tile: u16, picture: u8, bits: u16) -> Option<RgbaImage> {
        let ground = data.grounds.get(&tile)?;
        let sig = |i: usize| bits & (1 << i) != 0;
        let mut out = lit_texture(data, sprites, tile, picture)?;
        // getEdges: the edge faces west (3), turned for north, east and south.
        let edge = image0(sprites, ground.edge.as_ref()?)?;
        let mut edges: [Option<RgbaImage>; 9] = Default::default();
        edges[3] = Some(edge.clone());
        edges[1] = Some(rotate(&edge, 1));
        edges[5] = Some(rotate(&edge, 2));
        edges[7] = Some(rotate(&edge, 3));
        if let Some(corner) = ground.corner.as_ref().and_then(|c| image0(sprites, c)) {
            edges[2] = Some(rotate(&corner, 1));
            edges[8] = Some(rotate(&corner, 2));
            edges[6] = Some(rotate(&corner, 3));
            edges[0] = Some(corner);
        }
        for i in [1, 3, 5, 7] {
            if !sig(i) {
                if let Some(e) = &edges[i] {
                    draw_over(&mut out, e);
                }
            }
        }
        if edges[0].is_some() {
            for (i, a, b) in [(0, 3, 1), (2, 1, 5), (8, 5, 7), (6, 3, 7)] {
                if sig(a) && sig(b) && !sig(i) {
                    if let Some(e) = &edges[i] {
                        draw_over(&mut out, e);
                    }
                }
            }
        }
        // getInnerCorners: the edges, with the inner corner (turned) in the corner slots.
        if let Some(inner) = ground.inner_corner.as_ref().and_then(|c| image0(sprites, c)) {
            let corners = [(0, rotate(&inner, 0)), (2, rotate(&inner, 1)), (8, rotate(&inner, 2)), (6, rotate(&inner, 3))];
            for (i, img) in corners {
                let (a, b) = match i {
                    0 => (3, 1),
                    2 => (1, 5),
                    8 => (5, 7),
                    _ => (3, 7),
                };
                if !sig(a) && !sig(b) {
                    draw_over(&mut out, &img);
                }
            }
        }
        Some(out)
    }

    /// `TileRedrawer.redraw` for plain tiles (`getSig` and `redrawRect`).
    #[allow(clippy::too_many_arguments)]
    fn blended(&mut self, world: Floor, data: &GameData, sprites: &Sprites, renderer: &mut Renderer, x: i32, y: i32, with_background: bool) -> Option<AtlasRect> {
        let tile = world.tile(x, y)?;
        let priority = data.grounds.get(&tile).map_or(-1, |g| g.blend_priority);
        let mut sig = [tile; 9];
        let mut i = 0;
        for ny in y - 1..=y + 1 {
            for nx in x - 1..=x + 1 {
                if (nx, ny) != (x, y) {
                    if let Some(n) = world.tile(nx, ny) {
                        if data.grounds.get(&n).map_or(-1, |g| g.blend_priority) > priority {
                            sig[i] = n;
                        }
                    }
                }
                i += 1;
            }
        }
        if sig.iter().all(|&t| t == tile) {
            return None;
        }
        let shown = sig.map(|t| picture_at(data, t, x, y));
        if let Some(cached) = self.cache.get(&(sig, with_background, shown)) {
            return *cached;
        }
        let result = self.build(data, sprites, &sig, &shown, with_background).and_then(|img| renderer.add_image(&img));
        self.cache.insert((sig, with_background, shown), result);
        result
    }

    fn build(&mut self, data: &GameData, sprites: &Sprites, sig: &[u16; 9], shown: &[u8; 9], with_background: bool) -> Option<RgbaImage> {
        let base = sig[4];
        let s = |i: usize| sig[i] != base;
        let mut redraw = [false; 4];
        if s(1) {
            redraw[0] = true;
            redraw[1] = true;
        }
        if s(3) {
            redraw[0] = true;
            redraw[2] = true;
        }
        if s(5) {
            redraw[1] = true;
            redraw[3] = true;
        }
        if s(7) {
            redraw[2] = true;
            redraw[3] = true;
        }
        redraw[0] |= s(0);
        redraw[1] |= s(2);
        redraw[2] |= s(6);
        redraw[3] |= s(8);
        if !redraw.iter().any(|&r| r) {
            return None;
        }
        // as fine as the finest of the floors that meet here (8×8, or 16×16 as Realm 2's)
        let fine = sig.iter().zip(shown).filter_map(|(&t, &p)| lit_texture(data, sprites, t, p)).map(|t| t.width() / 8).max()?.clamp(1, 4);
        let orig = finer(lit_texture(data, sprites, base, shown[4])?, fine);
        let mut out = if with_background { orig } else { RgbaImage::new(orig.width(), orig.height()) };
        // Quadrant, its corner, and the neighbours (n0, n1, n2) around it.
        let quads = [(0, (0, 0), (3, 0, 1)), (1, (4, 0), (1, 2, 5)), (2, (0, 4), (7, 6, 3)), (3, (4, 4), (5, 8, 7))];
        let seed = sig.iter().fold(0u32, |h, &t| h.wrapping_mul(31).wrapping_add(t as u32));
        for (q, (px, py), (a, b, c)) in quads {
            if redraw[q] {
                let pick = (seed.wrapping_add(q as u32 * 7919)) as usize;
                self.redraw_rect(data, sprites, &mut out, q, px, py, base, (sig[a], shown[a]), (sig[b], shown[b]), (sig[c], shown[c]), pick);
            }
        }
        Some(out)
    }

    #[allow(clippy::too_many_arguments)]
    fn redraw_rect(&mut self, data: &GameData, sprites: &Sprites, out: &mut RgbaImage, q: usize, px: u32, py: u32, base: u16, a: (u16, u8), b: (u16, u8), c: (u16, u8), pick: usize) {
        let (n0, n2) = (a.0, c.0);
        let masks = self.masks(sprites)[q].clone();
        let choose = |kind: usize| masks[kind].get(pick % masks[kind].len().max(1)).cloned();
        let (blend, mask) = if base == n0 && base == n2 {
            (b, choose(OUTER))
        } else if base != n0 && base != n2 {
            if n0 != n2 {
                if let (Some(t0), Some(m0)) = (lit_texture(data, sprites, a.0, a.1), choose(INNER_P1)) {
                    copy_masked(out, &t0, &m0, px, py);
                }
                if let (Some(t2), Some(m2)) = (lit_texture(data, sprites, c.0, c.1), choose(INNER_P2)) {
                    copy_masked(out, &t2, &m2, px, py);
                }
                return;
            }
            (a, choose(INNER))
        } else if base != n0 {
            (a, choose(SIDE0))
        } else {
            (c, choose(SIDE1))
        };
        if let (Some(tex), Some(mask)) = (lit_texture(data, sprites, blend.0, blend.1), mask) {
            copy_masked(out, &tex, &mask, px, py);
        }
    }
}

/// A floor's picture with each pixel `fine` times as fine as an 8×8 one's (as it is, if it already is).
fn finer(tex: RgbaImage, fine: u32) -> RgbaImage {
    if tex.width() == 8 * fine && tex.height() == 8 * fine {
        return tex;
    }
    image::imageops::resize(&tex, 8 * fine, 8 * fine, image::imageops::FilterType::Nearest)
}

/// `copyPixels(source, rect at (px, py), (px, py), mask, (0, 0), mergeAlpha = true)`: the 4×4
/// block of `src` at (px, py), its alpha multiplied by the mask's, laid over `out`. On a finer
/// `out` (`finer`) the block and the mask are as many times bigger.
fn copy_masked(out: &mut RgbaImage, src: &RgbaImage, mask: &RgbaImage, px: u32, py: u32) {
    let fine = (out.width() / 8).max(1);
    let scaled = (src.width() != out.width()).then(|| finer(src.clone(), fine));
    let src = scaled.as_ref().unwrap_or(src);
    for sy in 0..mask.height().min(4) * fine {
        for sx in 0..mask.width().min(4) * fine {
            let (mx, my) = (sx / fine, sy / fine);
            let (x, y) = (px * fine + sx, py * fine + sy);
            if x >= src.width() || y >= src.height() || x >= out.width() || y >= out.height() {
                continue;
            }
            let s = src.get_pixel(x, y);
            let a = (s[3] as f32 / 255.0) * (mask.get_pixel(mx, my)[3] as f32 / 255.0);
            let d = out.get_pixel_mut(x, y);
            let da = d[3] as f32 / 255.0;
            let oa = a + da * (1.0 - a);
            if oa > 0.0 {
                for c in 0..3 {
                    d[c] = ((s[c] as f32 * a + d[c] as f32 * da * (1.0 - a)) / oa).round() as u8;
                }
            }
            d[3] = (oa * 255.0).round() as u8;
        }
    }
}

/// `q` grown by `px` screen pixels on every side. Neighbouring tiles share edges that don't
/// always land the same after rounding; along a line of pixel centres that leaves a hairline
/// gap, so ground pieces overlap a little.
fn grown(q: Quad, px: f32) -> Quad {
    let len = |a: [f32; 2]| a[0].hypot(a[1]).max(1e-3);
    let (ex, ey) = (px / len(q.x_axis), px / len(q.y_axis));
    Quad {
        origin: [
            q.origin[0] - q.x_axis[0] * ex - q.y_axis[0] * ey,
            q.origin[1] - q.x_axis[1] * ex - q.y_axis[1] * ey,
        ],
        x_axis: [q.x_axis[0] * (1.0 + 2.0 * ex), q.x_axis[1] * (1.0 + 2.0 * ex)],
        y_axis: [q.y_axis[0] * (1.0 + 2.0 * ey), q.y_axis[1] * (1.0 + 2.0 * ey)],
    }
}

/// Draw a tile texture over `quad`, its texture shifted by (ox, oy) tiles and wrapping, as
/// `SquareFace` does for animated ground. Up to four pieces.
pub fn draw_scrolled(renderer: &mut Renderer, rect: AtlasRect, part: Part, quad: Quad, ox: f64, oy: f64, tint: Tint) {
    let [tw, th] = part.size.map(|s| s as f32);
    for (x0, x1, u0) in spans(part.at[0], part.size[0], ox).into_iter().flatten() {
        for (y0, y1, v0) in spans(part.at[1], part.size[1], oy).into_iter().flatten() {
            let origin = [
                quad.origin[0] + quad.x_axis[0] * x0 + quad.y_axis[0] * y0,
                quad.origin[1] + quad.x_axis[1] * x0 + quad.y_axis[1] * y0,
            ];
            let piece = Quad {
                origin,
                x_axis: [quad.x_axis[0] * (x1 - x0), quad.x_axis[1] * (x1 - x0)],
                y_axis: [quad.y_axis[0] * (y1 - y0), quad.y_axis[1] * (y1 - y0)],
            };
            renderer.sprite_part(rect, [u0, v0, u0 + (x1 - x0) * tw, v0 + (y1 - y0) * th], grown(piece, 0.3), tint);
        }
    }
}

/// Along one axis of a square showing `size` of a picture from `at`, scrolled by `offset` squares:
/// one piece, or two where the picture starts again. Each is (start, end) on the square, and where
/// it starts in the picture.
fn spans(at: f64, size: f64, offset: f64) -> [Option<(f32, f32, f32)>; 2] {
    let u = (at + offset * size).rem_euclid(1.0);
    // how far along the square the picture runs out
    let end = (1.0 - u) / size;
    if end >= 1.0 - 1e-6 {
        return [Some((0.0, 1.0, u as f32)), None];
    }
    [Some((0.0, end as f32, u as f32)), Some((end as f32, 1.0, 0.0))]
}

/// `SquareFace.draw`'s texture offset for an animated tile at `time` ms.
pub fn scroll(kind: AnimateKind, dx: f64, dy: f64, time: i32) -> (f64, f64) {
    let t = time as f64 / 1000.0;
    match kind {
        AnimateKind::Wave => ((dx * t).sin(), (dy * t).sin()),
        AnimateKind::Flow => (dx * t, dy * t),
        AnimateKind::None => (0.0, 0.0),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn squares_are_kept_in_chunks_made_as_needed() {
        // a realm's: nothing made until something is kept, then only its chunk
        let mut s: Squares<i32> = Squares::new(2048, 2048);
        assert_eq!((s.chunks.len(), s.get(1000, 1000)), (64 * 64, None));
        assert!(s.chunks.iter().all(|c| c.is_none()));
        for (x, y) in [(1000, 1000), (1001, 1000), (0, 0), (2047, 2047)] {
            s.set(x, y, x + y * 10_000);
        }
        for (x, y) in [(1000, 1000), (1001, 1000), (0, 0), (2047, 2047)] {
            assert_eq!(s.get(x, y), Some(x + y * 10_000));
        }
        assert_eq!(s.chunks.iter().filter(|c| c.is_some()).count(), 3);
        s.forget(1000, 1000);
        assert_eq!((s.get(1000, 1000), s.get(1001, 1000).is_some()), (None, true));
        // off the map, and a map whose sides aren't whole chunks
        let mut s: Squares<i32> = Squares::new(33, 5);
        for (x, y) in [(-1, 0), (0, -1), (33, 0), (0, 5)] {
            s.set(x, y, 1);
            s.forget(x, y);
            assert_eq!(s.get(x, y), None);
        }
        for y in 0..5 {
            for x in 0..33 {
                s.set(x, y, x * 10 + y);
            }
        }
        assert!((0..5).all(|y| (0..33).all(|x| s.get(x, y) == Some(x * 10 + y))));
        assert_eq!(Squares::<i32>::new(0, 0).get(0, 0), None);
    }

    #[test]
    fn rotation_is_clockwise() {
        // A pixel at the top right goes to the bottom right after one clockwise turn.
        let mut img = RgbaImage::new(4, 4);
        img.put_pixel(3, 0, image::Rgba([1, 2, 3, 255]));
        assert_eq!(rotate(&img, 1).get_pixel(3, 3)[3], 255);
        assert_eq!(rotate(&img, -1).get_pixel(0, 0)[3], 255);
        assert_eq!(rotate(&img, 2).get_pixel(0, 3)[3], 255);
    }

    #[test]
    fn a_flowing_picture_runs_on() {
        // a square's own picture, half a square along: its second half, then its first
        assert_eq!(spans(0.0, 1.0, 0.5), [Some((0.0, 0.5, 0.5)), Some((0.5, 1.0, 0.0))]);
        assert_eq!(spans(0.0, 1.0, 0.0), [Some((0.0, 1.0, 0.0)), None]);
        // the last of a mosaic of four: on into the first
        assert_eq!(spans(0.75, 0.25, 0.0), [Some((0.0, 1.0, 0.75)), None]);
        assert_eq!(spans(0.75, 0.25, 0.5), [Some((0.0, 0.5, 0.875)), Some((0.5, 1.0, 0.0))]);
        assert_eq!(spans(0.25, 0.25, -1.0), [Some((0.0, 1.0, 0.0)), None]);
        assert_eq!(Part::of((4, 2), 5, -1), Part { at: [0.25, 0.5], size: [0.25, 0.5] });
    }

    #[test]
    fn edge_key_packs_the_neighbours() {
        // All eight neighbours fine (bit 4, the tile, unused) packs to 0xFF.
        let bits: u16 = 0b1_1110_1111;
        assert_eq!(((bits & 0b1111) | ((bits >> 1) & 0b1111_0000)) as u8, 0xFF);
    }

    #[test]
    fn masked_copy() {
        let mut out = RgbaImage::from_pixel(8, 8, image::Rgba([0, 0, 255, 255]));
        let src = RgbaImage::from_pixel(8, 8, image::Rgba([255, 0, 0, 255]));
        let mut mask = RgbaImage::new(4, 4);
        mask.put_pixel(0, 0, image::Rgba([0, 0, 0, 255]));
        copy_masked(&mut out, &src, &mask, 4, 4);
        assert_eq!(*out.get_pixel(4, 4), image::Rgba([255, 0, 0, 255]), "masked in");
        assert_eq!(*out.get_pixel(5, 4), image::Rgba([0, 0, 255, 255]), "masked out");
        assert_eq!(*out.get_pixel(0, 0), image::Rgba([0, 0, 255, 255]), "other quadrant untouched");
    }

    #[test]
    fn masked_copy_onto_a_finer_floor() {
        // an 8×8 floor over a 16×16 one: every pixel of the mask covers two by two
        let mut out = RgbaImage::from_pixel(16, 16, image::Rgba([0, 0, 255, 255]));
        let src = RgbaImage::from_pixel(8, 8, image::Rgba([255, 0, 0, 255]));
        let mut mask = RgbaImage::new(4, 4);
        mask.put_pixel(3, 3, image::Rgba([0, 0, 0, 255]));
        copy_masked(&mut out, &src, &mask, 4, 4);
        let red = out.enumerate_pixels().filter(|(_, _, p)| p[0] == 255).map(|(x, y, _)| (x, y)).collect::<Vec<_>>();
        assert_eq!(red, [(14, 14), (15, 14), (14, 15), (15, 15)]);
    }
}
