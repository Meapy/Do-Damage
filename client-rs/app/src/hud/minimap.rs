//! The minimap: its colours, its view and what's drawn on it.

use super::*;

/// Minimap colours, worked out once per type (`GroundLibrary.getColor`,
/// `GameObject.getColor`: the `<Color>`, else the texture's most common colour).
#[derive(Default)]
pub struct MapColors {
    tiles: rustc_hash::FxHashMap<u16, u32>,
    /// `tiles` by tile type (u32::MAX: not worked out yet).
    tile_fast: Vec<u32>,
    objects: rustc_hash::FxHashMap<u16, u32>,
}

fn most_common_color(img: &image::RgbaImage) -> u32 {
    let mut counts: HashMap<u32, u32> = HashMap::new();
    for p in img.pixels() {
        if p[3] != 0 {
            *counts.entry(u32::from_be_bytes([p[3], p[0], p[1], p[2]])).or_default() += 1;
        }
    }
    // Ties go to the larger ARGB value, as BitmapUtil.mostCommonColor does.
    counts.into_iter().max_by_key(|&(c, n)| (n, c)).map_or(0, |(c, _)| c & 0xFF_FFFF)
}

impl MapColors {
    pub(super) fn tile(&mut self, ui: &Ui, tile: u16) -> u32 {
        // Looked up for every minimap cell, every frame: by index once known.
        if self.tile_fast.is_empty() {
            self.tile_fast = vec![u32::MAX; 1 << 16];
        }
        let fast = self.tile_fast[tile as usize];
        if fast != u32::MAX {
            return fast;
        }
        let c = *self.tiles.entry(tile).or_insert_with(|| {
            let Some(g) = ui.data.grounds.get(&tile) else { return 0 };
            g.color.unwrap_or_else(|| ui.src(&g.texture).map_or(0, |r| most_common_color(&ui.sprites.pixels(r))))
        });
        self.tile_fast[tile as usize] = c & 0xFF_FFFF;
        c
    }

    fn object(&mut self, ui: &Ui, object_type: u16) -> u32 {
        *self.objects.entry(object_type).or_insert_with(|| {
            let Some(d) = ui.data.objects.get(&object_type) else { return 0 };
            // Walls show their top (Wall.getColor).
            let tex = if d.class.is_wall() { d.top.as_ref().unwrap_or(&d.texture) } else { &d.texture };
            d.color.unwrap_or_else(|| ui.src(tex).map_or(0, |r| most_common_color(&ui.sprites.pixels(r))))
        })
    }
}

/// The minimap's ground where nothing is known.
const MINIMAP_FILL: u32 = 0x1B1B1B;

/// The minimap's design size (HUD units).
const MINIMAP_SIDE: f32 = MAP_BOX;

/// `MiniMap.zoomLevels`: pixels a tile, halving from 4 until the whole map nearly fits.
pub fn minimap_levels(world: &World) -> Vec<f32> {
    let min = (MINIMAP_SIDE / world.width.max(1) as f32).max(MINIMAP_SIDE / world.height.max(1) as f32);
    let mut levels = Vec::new();
    let mut z = 4.0;
    while z > min && levels.len() < 8 {
        levels.push(z);
        z /= 2.0;
    }
    levels.push(min.min(4.0));
    levels
}

/// Where the minimap shows the world this frame.
#[derive(Clone, Copy, Debug)]
pub struct MiniView {
    pub rect: [f32; 4],
    /// Screen pixels a tile.
    pub zoom: f32,
    /// The world point at the centre.
    pub cx: f64,
    pub cy: f64,
}

impl MiniView {
    pub fn new(lay: &Layout, world: &World, me: &GameObj, zoom_index: usize) -> Self {
        let r = lay.minimap_box();
        let ms = lay.mini_s();
        let inset = (MAP_BOX - MINIMAP_SIDE) / 2.0 * ms;
        let (x0, y0) = (r[0] + inset, r[1] + inset);
        let side = MINIMAP_SIDE * ms;
        let levels = minimap_levels(world);
        let level = levels[zoom_index.min(levels.len() - 1)];
        // Keep the map's edge from leaving a gap: the view stops at the map's sides.
        let span = (MINIMAP_SIDE / level) as f64;
        let clamp = |c: f64, size: i32| if size as f64 <= span { size as f64 / 2.0 } else { c.clamp(span / 2.0, size as f64 - span / 2.0) };
        MiniView { rect: [x0, y0, side, side], zoom: level * ms, cx: clamp(me.x, world.width), cy: clamp(me.y, world.height) }
    }

    pub fn to_map(self, x: f64, y: f64) -> (f32, f32) {
        let [x0, y0, side, _] = self.rect;
        (x0 + side / 2.0 + ((x - self.cx) as f32) * self.zoom, y0 + side / 2.0 + ((y - self.cy) as f32) * self.zoom)
    }

    /// The world point a point on the minimap shows (`to_map` backwards).
    pub fn from_map(self, px: f32, py: f32) -> (f64, f64) {
        let [x0, y0, side, _] = self.rect;
        (self.cx + ((px - x0 - side / 2.0) / self.zoom) as f64, self.cy + ((py - y0 - side / 2.0) / self.zoom) as f64)
    }
}

pub(super) fn draw_minimap(ui: &mut Ui, lay: &Layout, world: &World, colors: &mut MapColors, mini: &MiniView) {
    let [x0, y0, side, _] = mini.rect;
    ui.rect(x0, y0, side, side, MINIMAP_FILL, 1.0);
    // Zoomed far out, a cell covers several tiles (each at least two pixels wide).
    let step = ((2.0 / mini.zoom).ceil() as i32).max(1);
    let zoom = mini.zoom * step as f32;
    let half = (side / 2.0 / mini.zoom).ceil() as i32 + step;
    let (cx, cy) = (mini.cx, mini.cy);
    let to_map = |x: f64, y: f64| mini.to_map(x, y);
    let (tx, ty) = ((cx.floor() as i32).div_euclid(step) * step, (cy.floor() as i32).div_euclid(step) * step);
    // Static objects that fill their square, by cell of the box (u32::MAX: none).
    let cells = (2 * half / step + 1) as usize;
    let mut marks = vec![u32::MAX; cells * cells];
    let cell_of = |x: i32, y: i32| -> Option<usize> {
        let (dx, dy) = (x - (tx - half), y - (ty - half));
        (dx >= 0 && dy >= 0 && dx % step == 0 && dy % step == 0 && (dx / step) < cells as i32 && (dy / step) < cells as i32)
            .then(|| (dy / step) as usize * cells + (dx / step) as usize)
    };
    // On stacked floors (the Nexus islands), our floor's ground, and where it has none the
    // ground of the floors above and below it, faded, so the other islands show as outlines.
    let layered = world.levels.is_some();
    let my_level = world.player().map_or(0, |p| p.level);
    let floors = world.level_count() as u8;
    let ground_at = |x: i32, y: i32| -> Option<(u16, bool)> {
        if !layered {
            return world.tile(x, y).map(|t| (t, false));
        }
        world
            .level_tile(my_level, x, y)
            .map(|t| (t, false))
            .or_else(|| (0..floors).rev().filter(|&l| l != my_level).find_map(|l| world.level_tile(l, x, y)).map(|t| (t, true)))
    };
    for o in world.objects.values() {
        if layered && o.level != my_level {
            continue;
        }
        if let Some(d) = ui.data.objects.get(&o.object_type) {
            if d.is_static && d.occupy_square && !d.no_mini_map {
                if let Some(i) = cell_of(o.x.floor() as i32, o.y.floor() as i32) {
                    marks[i] = colors.object(ui, o.object_type);
                }
            }
        }
    }
    // Each row as runs of one colour, one rectangle a run.
    for (row, y) in (ty - half..=ty + half).step_by(step as usize).enumerate() {
        let mut run: Option<([f32; 4], u32)> = None;
        for (col, x) in (tx - half..=tx + half).step_by(step as usize).enumerate() {
            let cell = ground_at(x, y).and_then(|(tile, other)| {
                let (px, py) = to_map(x as f64, y as f64);
                // Whole tiles only, clipped to the box.
                let (l, t) = (px.max(x0), py.max(y0));
                let (r, b) = ((px + zoom).min(x0 + side), (py + zoom).min(y0 + side));
                if r <= l || b <= t {
                    return None;
                }
                let mark = marks.get(row * cells + col).copied().unwrap_or(u32::MAX);
                let color = if other {
                    fade_toward(colors.tile(ui, tile), MINIMAP_FILL, 0.6)
                } else if mark != u32::MAX {
                    mark
                } else {
                    colors.tile(ui, tile)
                };
                Some(([l, t, r, b], color))
            });
            match (&mut run, cell) {
                (Some((rr, rc)), Some((c, color))) if *rc == color && rr[1] == c[1] && rr[3] == c[3] && rr[2] == c[0] => rr[2] = c[2],
                (_, next) => {
                    if let Some(([l, t, r, b], color)) = run {
                        ui.rect(l, t, r - l, b - t, color, 1.0);
                    }
                    run = next;
                }
            }
        }
        if let Some(([l, t, r, b], color)) = run {
            ui.rect(l, t, r - l, b - t, color, 1.0);
        }
    }
    // Enemies red, other characters their colour, portals blue; at the box's edge when out of
    // it. Players come last, over the realm's marks (draw_minimap_top).
    for o in world.objects.values() {
        if Some(o.id) == world.me {
            continue;
        }
        let Some(d) = ui.data.objects.get(&o.object_type) else { continue };
        if d.no_mini_map || d.player {
            continue;
        }
        let color = if d.class == ObjectClass::Character {
            if d.enemy { 0xFF0000 } else { colors.object(ui, o.object_type) }
        } else if matches!(d.class, ObjectClass::Portal | ObjectClass::GuildHallPortal) {
            0x0000FF
        } else {
            continue;
        };
        let (px, py) = to_map(o.x, o.y);
        let d2 = 2.0 * lay.s;
        let (px, py) = (px.clamp(x0 + d2, x0 + side - d2), py.clamp(y0 + d2, y0 + side - d2));
        ui.rect(px - d2, py - d2, 2.0 * d2, 2.0 * d2, color, 1.0);
    }
}

/// While the bag preview key is held: over each loot bag in view, a row of the items in it.
pub fn draw_bag_previews(ui: &mut Ui, world: &World, camera: &crate::view::Camera, s: f32) {
    let icon = 26.0 * s;
    let pad = 3.0 * s;
    for o in world.objects.values() {
        if !ui.data.objects.get(&o.object_type).is_some_and(|d| d.class == ObjectClass::Container && d.loot) {
            continue;
        }
        let items: Vec<i32> = (0..8u8).map(|i| o.stat_int(slot_stat(i)).unwrap_or(-1)).filter(|&t| t > 0).collect();
        if items.is_empty() {
            continue;
        }
        // above the bag, which stands about a tile tall
        let [bx, by] = camera.to_screen(o.x, o.y, o.z + 1.0);
        let w = items.len() as f32 * icon + 2.0 * pad;
        let r = [(bx - w / 2.0).round(), (by - icon - 2.0 * pad - 4.0 * s).round(), w, icon + 2.0 * pad];
        theme::frame(ui.renderer, r, 4.0 * s, s.max(1.0), (color::BORDER, 0.95), ((0x000000, 0.75), (0x000000, 0.75)));
        for (i, &item) in items.iter().enumerate() {
            let cx = r[0] + pad + icon * (i as f32 + 0.5);
            ui.item_icon(item, 40, cx, r[1] + r[3] / 2.0, s);
        }
    }
}

/// The minimap's top layer, over the realm's marks (events::draw_minimap_marks): the player's
/// quest in a red box, the Lantern Company's NPCs as teal dots, the other players in yellow,
/// outlined so they stand out, and the player.
pub fn draw_minimap_top(ui: &mut Ui, lay: &Layout, world: &World, panel: &Panel, camera_angle: f64, mini: &MiniView, quest: Option<i32>) {
    let Some(me) = world.player() else { return };
    let [x0, y0, side, _] = mini.rect;
    let s = lay.s;
    let edge = |(px, py): (f32, f32), d: f32| (px.clamp(x0 + d, x0 + side - d), py.clamp(y0 + d, y0 + side - d));
    if let Some(q) = quest.and_then(|id| world.objects.get(&id)) {
        let d = 4.5 * s;
        let (px, py) = edge(mini.to_map(q.x, q.y), d);
        ui.rect(px - d - s, py - d - s, 2.0 * (d + s), 2.0 * (d + s), 0x000000, 0.85);
        ui.rect(px - d, py - d, 2.0 * d, 2.0 * d, 0xE02020, 1.0);
    }
    for &(_, _, (px, py)) in &panel.minimap_company {
        let d = 2.5 * s;
        let ring = d + s;
        theme::fill(ui.renderer, [px - ring, py - ring, 2.0 * ring, 2.0 * ring], ring, 0x000000, 0.9);
        theme::fill(ui.renderer, [px - d, py - d, 2.0 * d, 2.0 * d], d, crate::view::COMPANY_COLOR, 1.0);
    }
    for o in world.objects.values() {
        if Some(o.id) == world.me || !ui.data.objects.get(&o.object_type).is_some_and(|d| d.player && !d.no_mini_map) {
            continue;
        }
        let d = 2.5 * s;
        let (px, py) = edge(mini.to_map(o.x, o.y), d + s);
        ui.rect(px - d - s, py - d - s, 2.0 * (d + s), 2.0 * (d + s), 0x000000, 0.9);
        ui.rect(px - d, py - d, 2.0 * d, 2.0 * d, 0xFFFF00, 1.0);
    }
    // The player: lofiInterface 54 tinted blue, pointing the way the camera faces.
    let (px, py) = mini.to_map(me.x, me.y);
    if let Some(arrow) = ui.sprites.tile("lofiInterface", 54) {
        let (w, h) = (8.0 * lay.s, 32.0 * lay.s);
        let quad = Quad::rotated(px, py, w, h, camera_angle as f32);
        ui.renderer.sprite(arrow, quad, Tint { mul: [0.0, 0.0, 1.0, 1.0], add: [0.0; 3] });
    } else {
        ui.rect(px - 2.0 * lay.s, py - 2.0 * lay.s, 4.0 * lay.s, 4.0 * lay.s, 0x0000FF, 1.0);
    }
}
