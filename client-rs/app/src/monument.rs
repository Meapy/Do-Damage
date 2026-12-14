//! The White Star Monument in the Nexus's Arena court: a marble statue of Shoop, the first player
//! to reach the white star (every class quest of every class), on a stepped plinth with his name and
//! FIRST WHITE STAR in gold round it, a 3D model (`tools/build_white_star_monument.py`) the world
//! draws as it does the Nexus's buildings. Here, over it: the white star turning above the statue's
//! head with a glint now and then, and sparkles rising off the plinth.

use crate::hud::Ui;
use bsk_data::ObjectClass;
use bsk_render::{Quad, Renderer, Tint};
use bsk_world::World;

/// Heights above the object's foot, in tiles (`build_white_star_monument.py` prints them): the
/// plinth's top, where the statue stands, and the top of its helmet's crest.
const PLINTH_TOP: f64 = 1.138;
const STATUE_TOP: f64 = 4.468;

/// The star's glow: gold, so it shows against snow.
const GLOW: u32 = 0xE0A030;

/// The white star's gold rim.
const RIM: u32 = 0xB8892A;

fn is_monument(desc: &bsk_data::ObjectDesc) -> bool {
    matches!(&desc.class, ObjectClass::Other(c) if c == "Monument")
}

/// Every monument in the world, from any floor (the court shows from the tower's top). `now` is
/// the game's clock, ms.
pub fn draw(ui: &mut Ui, world: &World, cam: &crate::view::Camera, now: i32) {
    let k = (cam.scale / crate::view::TILE_PX) as f32;
    let t = now as f32 / 1000.0;
    let mut monuments: Vec<(f64, f64, f64)> = world
        .objects
        .values()
        .filter(|o| ui.data.objects.get(&o.object_type).is_some_and(is_monument))
        // on stacked floors, up on its floor (the model's own heights from there)
        .map(|o| (o.x, o.y, if world.levels.is_some() { o.z } else { 0.0 }))
        .collect();
    // the farther first, so the nearer stand in front
    monuments.sort_by(|a, b| a.1.total_cmp(&b.1));
    for (x, y, base) in monuments {
        let bob = 0.07 * (t as f64 * 1.7).sin();
        let [sx, sy] = cam.to_screen(x, y, base + STATUE_TOP + 0.5 + bob);
        star(ui, sx, sy, k, t);
        let [px, top] = cam.to_screen(x, y, base + PLINTH_TOP);
        sparkles(ui.renderer, px, top, k, t);
    }
}

/// The white star over the figure: a soft halo breathing behind it, the star swaying a little on
/// its gold rim, and every few seconds a four-pointed glint across it.
fn star(ui: &mut Ui, x: f32, y: f32, k: f32, t: f32) {
    let pulse = 0.5 + 0.5 * (t * 2.2).sin();
    if let Some(halo) = ui.redrawer.shadow(ui.renderer) {
        let r = (30.0 + 6.0 * pulse) * k;
        ui.renderer.sprite(halo, Quad::rect(x - r, y - r, 2.0 * r, 2.0 * r), Tint::color(0xFFFFFF, 0.45 + 0.25 * pulse));
        let r = 70.0 * k;
        ui.renderer.sprite(halo, Quad::rect(x - r, y - r, 2.0 * r, 2.0 * r), Tint::color(GLOW, 0.3 + 0.15 * pulse));
    }
    let sway = (t * 0.9).sin() * 0.22;
    let outer = 18.0 * k;
    shape(ui.renderer, x, y, outer + 4.0 * k, 0.44, 5, sway, RIM, 1.0);
    shape(ui.renderer, x, y, outer, 0.4, 5, sway, 0xFFFFFF, 1.0);
    // the glint: half a second in every four, growing and fading
    let g = (t % 4.0) / 0.5;
    if g < 1.0 {
        let a = (g * std::f32::consts::PI).sin();
        let len = (14.0 + 26.0 * a) * k;
        shape(ui.renderer, x, y, len, 0.08, 4, 0.0, 0xFFFFFF, a);
    }
}

/// Sparkles rising off the plinth: small white stars drifting up and fading, each on its own
/// beat, none kept from frame to frame.
fn sparkles(renderer: &mut Renderer, px: f32, top: f32, k: f32, t: f32) {
    const N: u32 = 12;
    const LIFE: f32 = 3.4;
    for i in 0..N {
        // a fixed scatter for each: where across the plinth, its beat, its size
        let h = i.wrapping_mul(2654435761);
        let across = ((h >> 8) % 1000) as f32 / 999.0 - 0.5;
        let phase = ((h >> 18) % 1000) as f32 / 1000.0;
        let u = (t / LIFE + phase).fract();
        let x = px + across * 120.0 * k + (t * 1.3 + i as f32).sin() * 4.0 * k;
        let y = top + 40.0 * k - u * 150.0 * k;
        let a = (u * std::f32::consts::PI).sin() * 0.85;
        let r = (2.5 + ((h >> 4) % 3) as f32) * k;
        shape(renderer, x, y, r, 0.35, 4, t * 0.8 + i as f32, if i % 3 == 0 { GLOW } else { 0xFFFFFF }, a);
    }
}

/// A star of `points` points round (cx, cy), its inner corners `inner` of `outer` out, turned by
/// `turn` radians, in `rgb` at `alpha`.
#[allow(clippy::too_many_arguments)]
fn shape(renderer: &mut Renderer, cx: f32, cy: f32, outer: f32, inner: f32, points: i32, turn: f32, rgb: u32, alpha: f32) {
    if alpha <= 0.0 {
        return;
    }
    let white = renderer.white();
    let step = std::f32::consts::PI / points as f32;
    let point = |i: i32| {
        let a = -std::f32::consts::FRAC_PI_2 + turn + i as f32 * step;
        let r = if i % 2 == 0 { outer } else { outer * inner };
        [cx + r * a.cos(), cy + r * a.sin()]
    };
    let tint = Tint::color(rgb, alpha);
    for i in 0..2 * points {
        renderer.triangle(white, [[cx, cy], point(i), point(i + 1)], [[0.5, 0.5]; 3], tint);
    }
}
