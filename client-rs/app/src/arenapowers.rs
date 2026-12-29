//! The Arena's Season 3 pickups and their powers (the server's `ArenaPickups.cs`,
//! `DoomedBattleArena.Pickups.cs`, `Player.ArenaPowers.cs`; docs/plans/arena-season-3.md "Pickups").
//! The server tells of them with `ShowEffect` 41 (relic) looks the particles pass over:
//!
//! - `look::PICKUP` (121): a pickup put down (the target object), `object_type` its power,
//!   `duration` until it fades: a column of light and a glow in its colour, a ring turning under
//!   it, blinking through its last seconds;
//! - `look::TAKEN` (119): one taken at pos1: a burst of its colour;
//! - `look::POWER` (118): a power starting on its player (the target), `duration` its time
//!   (0: ended): an aura round them, an icon over their head, and for us a row of icons with
//!   timers and the power's name and words as it starts;
//! - `look::CHAIN` (120): a bolt from pos1 to the target object (the Stormcaller's lightning, and
//!   the Phantom Veil's parting blow).
//!
//! The rest the particles draw already (Starfall's meteors, the Chrono Hourglass's clock, the
//! Aegis Altar's dome). `effects` here also tells `game.rs` about our Overcharge (an ability with
//! no cost or wait) and Gambler's Skull (twice the damage taken).

use crate::arena::{beam, glow, hash, line};
use crate::crucible::{centred, diamond, ease_out, fade};
use crate::hud::{Layout, Ui};
use crate::i18n::tr;
use crate::theme::color;
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::Renderer;
use bsk_world::World;
use std::collections::HashMap;
use std::f32::consts::TAU;

/// The looks, as the server numbers them (`Player.ArenaPowerLook` and the rest).
pub mod look {
    pub const POWER: i32 = 118;
    pub const TAKEN: i32 = 119;
    pub const CHAIN: i32 = 120;
    pub const PICKUP: i32 = 121;
}

/// The powers, as the server's `ArenaPower`.
pub mod power {
    pub const EMBER_HEART: u8 = 1;
    pub const STORMCALLER: u8 = 2;
    pub const QUICKSILVER: u8 = 3;
    pub const VAMPIRIC_FANG: u8 = 4;
    pub const FROST_CROWN: u8 = 5;
    pub const TITANS_BLOOD: u8 = 6;
    pub const PHANTOM_VEIL: u8 = 7;
    pub const MIRROR_SHARD: u8 = 8;
    pub const OVERCHARGE: u8 = 9;
    pub const GOLDEN_IDOL: u8 = 10;
    pub const GAMBLERS_SKULL: u8 = 11;
    pub const AEGIS_ALTAR: u8 = 12;
    pub const CHRONO_HOURGLASS: u8 = 13;
    pub const STARFALL: u8 = 14;
    pub const LAST: u8 = 14;
}

/// A pickup's object type: `0xC700` and its power (CustomObjects.xml "Arena Pickup ...").
pub fn object_type(p: u8) -> u16 {
    0xC700 + p as u16
}

/// Its colour (the server's `ArenaPickups.Color`).
pub fn power_color(p: u8) -> u32 {
    match p {
        power::EMBER_HEART => 0xFF6A2A,
        power::STORMCALLER => 0x8AC8FF,
        power::QUICKSILVER => 0xE0E8F0,
        power::VAMPIRIC_FANG => 0xD0204A,
        power::FROST_CROWN => 0x8AEAFF,
        power::TITANS_BLOOD => 0xE04040,
        power::PHANTOM_VEIL => 0xB090FF,
        power::MIRROR_SHARD => 0xC070FF,
        power::OVERCHARGE => 0x4AA0FF,
        power::GOLDEN_IDOL => 0xFFD040,
        power::GAMBLERS_SKULL => 0xFF3030,
        power::AEGIS_ALTAR => 0xFFE8A0,
        power::CHRONO_HOURGLASS => 0x4AF0FF,
        power::STARFALL => 0xFFB050,
        _ => 0xFFFFFF,
    }
}

/// How rare it is: 0 common, 1 rare, 2 cursed, 3 legendary (`ArenaPickups.Rarity`).
pub fn rarity(p: u8) -> u8 {
    match p {
        power::TITANS_BLOOD..=power::GOLDEN_IDOL => 1,
        power::GAMBLERS_SKULL => 2,
        power::AEGIS_ALTAR..=power::STARFALL => 3,
        _ => 0,
    }
}

pub fn power_name(p: u8) -> &'static str {
    match p {
        power::EMBER_HEART => tr("Ember Heart"),
        power::STORMCALLER => tr("Stormcaller"),
        power::QUICKSILVER => tr("Quicksilver"),
        power::VAMPIRIC_FANG => tr("Vampiric Fang"),
        power::FROST_CROWN => tr("Frost Crown"),
        power::TITANS_BLOOD => tr("Titan's Blood"),
        power::PHANTOM_VEIL => tr("Phantom Veil"),
        power::MIRROR_SHARD => tr("Mirror Shard"),
        power::OVERCHARGE => tr("Overcharge"),
        power::GOLDEN_IDOL => tr("Golden Idol"),
        power::GAMBLERS_SKULL => tr("Gambler's Skull"),
        power::AEGIS_ALTAR => tr("Aegis Altar"),
        power::CHRONO_HOURGLASS => tr("Chrono Hourglass"),
        power::STARFALL => tr("Starfall"),
        _ => "",
    }
}

pub fn power_hint(p: u8) -> &'static str {
    match p {
        power::EMBER_HEART => tr("Berserk, and a trail of fire behind you."),
        power::STORMCALLER => tr("Every fourth hit calls down chain lightning."),
        power::QUICKSILVER => tr("Swift, and nothing slows or holds you."),
        power::VAMPIRIC_FANG => tr("Your shots heal you for some of their damage."),
        power::FROST_CROWN => tr("Your shots slow what they hit."),
        power::TITANS_BLOOD => tr("You grow huge and Armored, and knock monsters back."),
        power::PHANTOM_VEIL => tr("Monsters lose you; your next hit after deals triple."),
        power::MIRROR_SHARD => tr("A ghost of you fights at your side."),
        power::OVERCHARGE => tr("Your ability is ready at once and costs no mana."),
        power::GOLDEN_IDOL => tr("Double fame from kills, and full loot."),
        power::GAMBLERS_SKULL => tr("You deal double damage, and take double damage."),
        power::AEGIS_ALTAR => tr("A dome where you stand: all inside take half damage."),
        power::CHRONO_HOURGLASS => tr("Every monster in the ring is slowed."),
        power::STARFALL => tr("Meteors fall on the monsters round you."),
        _ => "",
    }
}

/// The words over a rarity, for the banner.
fn rarity_word(r: u8) -> &'static str {
    match r {
        1 => tr("RARE"),
        2 => tr("CURSED"),
        3 => tr("LEGENDARY"),
        _ => tr("COMMON"),
    }
}

const BURST_MS: i32 = 900;
const BOLT_MS: i32 = 350;
const BANNER_MS: i32 = 3200;
const BLINK_MS: i32 = 5000;
const TRAIL_MS: i32 = 2500;

#[derive(Clone, Debug)]
struct Running {
    id: i32,
    power: u8,
    start: i32,
    until: i32,
}

/// The pickups on the floor, the powers running and their effects.
#[derive(Default, Debug)]
pub struct Powers {
    /// pickups by object: power, put down, until
    pickups: HashMap<i32, (u8, i32, i32)>,
    running: Vec<Running>,
    bursts: Vec<(f64, f64, u32, i32)>,
    /// bolts: from, to, colour, when
    bolts: Vec<((f64, f64), (f64, f64), u32, i32)>,
    /// the Ember Heart's fire, where its players have walked: x, y, when
    trails: HashMap<i32, Vec<(f64, f64, i32)>>,
    /// our own power just taken, for the banner
    banner: Option<(u8, i32)>,
}

impl Powers {
    /// A `ShowEffect`; true when it was one of ours.
    pub fn on_effect(&mut self, e: &ShowEffect, world: &World, now: i32) -> bool {
        if e.effect_type != 41 {
            return false;
        }
        let look = e.pos2.y.round() as i32;
        let p = e.object_type as u8;
        match look {
            look::PICKUP => {
                self.pickups.insert(e.target_object_id, (p, now, now + e.duration.clamp(0, 60_000)));
            }
            look::TAKEN => {
                self.bursts.push((e.pos1.x as f64, e.pos1.y as f64, power_color(p), now));
                self.pickups.retain(|_, v| now < v.2);
            }
            look::POWER => {
                let id = e.target_object_id;
                self.running.retain(|r| !(r.id == id && r.power == p));
                if e.duration > 0 && (1..=power::LAST).contains(&p) {
                    self.running.push(Running { id, power: p, start: now, until: now + e.duration.min(60_000) });
                    if Some(id) == world.me {
                        self.banner = Some((p, now));
                    }
                }
            }
            look::CHAIN => {
                if let Some(t) = world.objects.get(&e.target_object_id) {
                    self.bolts.push(((e.pos1.x as f64, e.pos1.y as f64), (t.x, t.y), e.color & 0xFF_FFFF, now));
                }
            }
            _ => return false,
        }
        true
    }

    /// Whether `id` has the power now.
    pub fn has(&self, id: Option<i32>, p: u8, now: i32) -> bool {
        id.is_some_and(|id| self.running.iter().any(|r| r.id == id && r.power == p && now < r.until))
    }

    /// Our Overcharge: abilities free and with no wait.
    pub fn overcharged(&self, world: &World, now: i32) -> bool {
        self.has(world.me, power::OVERCHARGE, now)
    }

    /// Our Gambler's Skull: twice the damage taken (as the server's `ArenaTaken`).
    pub fn gambling(&self, world: &World, now: i32) -> bool {
        self.has(world.me, power::GAMBLERS_SKULL, now)
    }

    /// Each frame: what's over let go, the Ember Heart's trails walked on.
    pub fn tidy(&mut self, world: &World, now: i32) {
        // (the effect comes a tick before its object: give that a moment to show)
        self.pickups.retain(|id, v| now < v.2 && (now - v.1 < 2000 || world.objects.contains_key(id)));
        self.running.retain(|r| now < r.until);
        self.bursts.retain(|b| now - b.3 < BURST_MS);
        self.bolts.retain(|b| now - b.3 < BOLT_MS);
        for r in self.running.iter().filter(|r| r.power == power::EMBER_HEART) {
            if let Some(o) = world.objects.get(&r.id) {
                let t = self.trails.entry(r.id).or_default();
                if t.last().is_none_or(|l| (l.0 - o.x).hypot(l.1 - o.y) > 0.45) {
                    t.push((o.x, o.y, now));
                }
            }
        }
        for t in self.trails.values_mut() {
            t.retain(|p| now - p.2 < TRAIL_MS);
        }
        self.trails.retain(|_, t| !t.is_empty());
    }

    /// In the world: the pickups' light, the powers' auras and marks, the bursts and bolts.
    pub fn draw_world(&self, world: &World, cam: &Camera, r: &mut Renderer, now: i32) {
        let tile = cam.scale as f32;
        let secs = now as f32 / 1000.0;

        // the pickups: a column of light, a glow, a ring turning under them; blinking at the end
        for (id, &(p, start, until)) in &self.pickups {
            let Some(o) = world.objects.get(id) else { continue };
            let rgb = power_color(p);
            let left = until - now;
            let blink = if left < BLINK_MS { if (left / 120) % 2 == 0 { 0.35 } else { 1.0 } } else { 1.0 };
            let a = ease_out((now - start) as f32 / 500.0) * blink;
            let [x, y] = cam.to_screen(o.x, o.y, 0.0);
            let grand = rarity(p);
            beam(r, x, y, tile * (0.5 + 0.15 * grand as f32), rgb, 0.3 * a);
            beam(r, x, y, tile * 0.18, 0xFFFFFF, 0.45 * a);
            glow(r, x, y, tile * (1.1 + 0.2 * (secs * 3.0).sin()), rgb, 0.45 * a);
            let n = 6 + 2 * grand as usize;
            for i in 0..n {
                let ang = i as f32 / n as f32 * TAU + secs * 1.6;
                let (px, py) = (x + ang.cos() * tile * 0.7, y + ang.sin() * tile * 0.35);
                r.fill(px - tile * 0.05, py - tile * 0.05, tile * 0.1, tile * 0.1, rgb, 0.8 * a);
            }
            // motes rising up its light
            for i in 0..5u32 {
                let k = ((secs * 0.7 + hash(i + *id as u32)) % 1.0) as f32;
                let px = x + (hash(i * 7 + 3) - 0.5) * tile * 0.6;
                r.fill(px - tile * 0.04, y - k * tile * 2.2, tile * 0.08, tile * 0.08, 0xFFFFFF, 0.7 * a * (1.0 - k));
            }
        }

        // the Ember Heart's trail of fire
        for t in self.trails.values() {
            for (i, &(fx, fy, at)) in t.iter().enumerate() {
                let age = (now - at) as f32 / TRAIL_MS as f32;
                let [x, y] = cam.to_screen(fx, fy, 0.0);
                let flick = 0.7 + 0.3 * (secs * 11.0 + i as f32).sin();
                glow(r, x, y, tile * 0.7 * (1.0 - age * 0.5), 0xFF6A2A, 0.5 * (1.0 - age) * flick);
                let rise = (secs * 2.0 + hash(i as u32)) % 1.0;
                r.fill(x - tile * 0.05, y - rise * tile * 0.8, tile * 0.1, tile * 0.1, 0xFFD060, (1.0 - age) * (1.0 - rise));
            }
        }

        // the auras round the players with powers, and their marks over their heads
        let mut marks: HashMap<i32, Vec<u8>> = HashMap::new();
        for run in &self.running {
            let Some(o) = world.objects.get(&run.id) else { continue };
            marks.entry(run.id).or_default().push(run.power);
            let rgb = power_color(run.power);
            let left = run.until - now;
            let a = ease_out((now - run.start) as f32 / 300.0) * if left < 1500 { left as f32 / 1500.0 } else { 1.0 };
            let [x, y] = cam.to_screen(o.x, o.y, 0.0);
            match run.power {
                power::STORMCALLER => {
                    // sparks jumping round them
                    for i in 0..3u32 {
                        let k = ((now / 90) as u32).wrapping_add(i * 31);
                        let (a0, a1) = (hash(k) * TAU, hash(k + 5) * TAU);
                        let p0 = [x + a0.cos() * tile * 0.6, y - tile * 0.4 + a0.sin() * tile * 0.5];
                        let p1 = [x + a1.cos() * tile * 0.6, y - tile * 0.4 + a1.sin() * tile * 0.5];
                        line(r, p0, p1, tile * 0.06, rgb, 0.9 * a);
                    }
                }
                power::GAMBLERS_SKULL | power::TITANS_BLOOD | power::VAMPIRIC_FANG => {
                    glow(r, x, y - tile * 0.3, tile * (1.2 + 0.15 * (secs * 6.0).sin()), rgb, 0.35 * a);
                }
                power::GOLDEN_IDOL | power::AEGIS_ALTAR | power::STARFALL | power::CHRONO_HOURGLASS => {
                    // a crown of light turning round them
                    glow(r, x, y - tile * 0.3, tile * 1.3, rgb, 0.25 * a);
                    for i in 0..8 {
                        let ang = i as f32 / 8.0 * TAU + secs * 2.2;
                        let (px, py) = (x + ang.cos() * tile * 0.75, y - tile * 0.3 + ang.sin() * tile * 0.3);
                        diamond_r(r, px, py, tile * 0.09, rgb, 0.9 * a);
                    }
                }
                _ => {
                    // motes circling them
                    glow(r, x, y - tile * 0.3, tile * 0.9, rgb, 0.22 * a);
                    for i in 0..5 {
                        let ang = i as f32 / 5.0 * TAU - secs * 3.0;
                        let (px, py) = (x + ang.cos() * tile * 0.55, y - tile * 0.35 + ang.sin() * tile * 0.25 - (secs * 2.0 + i as f32).sin() * tile * 0.1);
                        r.fill(px - tile * 0.05, py - tile * 0.05, tile * 0.1, tile * 0.1, rgb, 0.9 * a);
                    }
                }
            }
        }
        // the marks over the heads of the others: a diamond in each power's colour
        for (id, ps) in &marks {
            if Some(*id) == world.me {
                continue;
            }
            let Some(o) = world.objects.get(id) else { continue };
            let [x, y] = cam.to_screen(o.x, o.y, 0.0);
            let n = ps.len() as f32;
            for (i, &p) in ps.iter().enumerate() {
                let px = x + (i as f32 - (n - 1.0) / 2.0) * tile * 0.32;
                diamond_r(r, px, y - tile * 1.55, tile * 0.13, power_color(p), 0.95);
            }
        }

        // the bursts where pickups were taken: a ring racing out, sparks
        for &(bx, by, rgb, at) in &self.bursts {
            let t = (now - at) as f32 / BURST_MS as f32;
            let [x, y] = cam.to_screen(bx, by, 0.0);
            glow(r, x, y, tile * (1.0 + 1.5 * t), rgb, 0.7 * (1.0 - t));
            const SEGS: usize = 28;
            let rad = tile * 2.2 * ease_out(t);
            for i in 0..SEGS {
                let (a0, a1) = (i as f32 / SEGS as f32 * TAU, (i + 1) as f32 / SEGS as f32 * TAU);
                line(r, [x + a0.cos() * rad, y + a0.sin() * rad * 0.6], [x + a1.cos() * rad, y + a1.sin() * rad * 0.6], tile * 0.12, rgb, 0.8 * (1.0 - t));
            }
            for i in 0..16u32 {
                let ang = hash(i + at as u32) * TAU;
                let d = tile * (0.5 + 2.0 * ease_out(t) * hash(i * 3 + 1));
                let up = tile * 1.5 * (t * (1.0 - t) * 4.0) * hash(i + 9);
                r.fill(x + ang.cos() * d, y + ang.sin() * d * 0.6 - up, tile * 0.1, tile * 0.1, if i % 3 == 0 { 0xFFFFFF } else { rgb }, 1.0 - t);
            }
        }

        // the bolts: a jagged line of light, white at its heart
        for &((x0, y0), (x1, y1), rgb, at) in &self.bolts {
            let a = 1.0 - (now - at) as f32 / BOLT_MS as f32;
            let p0 = cam.to_screen(x0, y0, 0.0);
            let p1 = cam.to_screen(x1, y1, 0.0);
            let (lift0, lift1) = ([p0[0], p0[1] - tile * 0.4], [p1[0], p1[1] - tile * 0.4]);
            let mut prev = lift0;
            const STEPS: usize = 7;
            for i in 1..=STEPS {
                let k = i as f32 / STEPS as f32;
                let jag = if i == STEPS { 0.0 } else { (hash(i as u32 + at as u32) - 0.5) * tile * 0.7 };
                let (dx, dy) = (lift1[0] - lift0[0], lift1[1] - lift0[1]);
                let len = (dx * dx + dy * dy).sqrt().max(1.0);
                let p = [lift0[0] + dx * k - dy / len * jag, lift0[1] + dy * k + dx / len * jag];
                line(r, prev, p, tile * 0.2, rgb, 0.6 * a);
                line(r, prev, p, tile * 0.07, 0xFFFFFF, a);
                prev = p;
            }
            glow(r, lift1[0], lift1[1], tile * 0.9, rgb, 0.7 * a);
        }
    }

    /// Over the view: our powers' icons with their time left, and the banner as one starts.
    pub fn draw(&self, ui: &mut Ui, lay: &Layout, world: &World, now: i32) {
        let (w, h, sc) = (lay.view_w(), lay.h, lay.s);
        let mine: Vec<&Running> = self.running.iter().filter(|r| Some(r.id) == world.me && now < r.until).collect();
        if !mine.is_empty() {
            let size = 34.0 * sc;
            let gap = 8.0 * sc;
            let total = mine.len() as f32 * size + (mine.len() as f32 - 1.0) * gap;
            // along the bottom, clear of us and of the chat
            let y = h - size - 30.0 * sc;
            for (i, run) in mine.iter().enumerate() {
                let x = w / 2.0 - total / 2.0 + i as f32 * (size + gap);
                let rgb = power_color(run.power);
                ui.renderer.fill(x, y, size, size, 0x101018, 0.8);
                // the time left, as a bar draining down its side
                let left = (run.until - now) as f32 / (run.until - run.start).max(1) as f32;
                ui.renderer.fill(x, y + size * (1.0 - left), 3.0 * sc, size * left, rgb, 0.95);
                ui.renderer.fill(x, y, size, 1.5 * sc, rgb, 0.9);
                crate::hud::object_icon(ui, object_type(run.power), x + size / 2.0, y + size / 2.0, size * 0.8);
                let secs = ((run.until - now) as f32 / 1000.0).ceil() as i32;
                centred(ui, &secs.to_string(), x + size / 2.0, y + size + 2.0 * sc, lay.font(11.0), true, rgb, 1.0, size * 2.0);
            }
        }
        // the banner: the power's rarity, name and what it does
        let Some((p, at)) = self.banner else { return };
        let age = now - at;
        let a = fade(age, BANNER_MS, 150, 600);
        if a <= 0.0 {
            return;
        }
        let rgb = power_color(p);
        let cx = w / 2.0;
        let top = h * 0.28;
        let rise = (1.0 - ease_out(age as f32 / 300.0)) * 12.0 * sc;
        centred(ui, rarity_word(rarity(p)), cx, top + rise, lay.font(12.0), true, rgb, a, w * 0.9);
        centred(ui, power_name(p), cx, top + rise + lay.font(12.0) * 1.5, lay.font(26.0), true, color::TEXT, a, w * 0.9);
        let ly = top + rise + lay.font(12.0) * 1.5 + lay.font(26.0) * 1.25;
        let lw = ease_out(age as f32 / 500.0) * (w * 0.18).min(220.0 * sc);
        ui.renderer.fill(cx - lw, ly, lw * 2.0, 2.0 * sc, rgb, a);
        diamond(ui, cx, ly + 1.0 * sc, 5.0 * sc, rgb, a);
        centred(ui, power_hint(p), cx, ly + 10.0 * sc, lay.font(14.0), false, color::TEXT_DIM, a, w * 0.9);
    }
}

/// A small diamond in the world.
fn diamond_r(r: &mut Renderer, x: f32, y: f32, rad: f32, rgb: u32, a: f32) {
    let white = r.white();
    let tint = bsk_render::Tint::color(rgb, a.clamp(0.0, 1.0));
    r.triangle(white, [[x, y - rad], [x + rad, y], [x, y + rad]], [[0.5, 0.5]; 3], tint);
    r.triangle(white, [[x, y - rad], [x, y + rad], [x - rad, y]], [[0.5, 0.5]; 3], tint);
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn every_power_has_its_words_and_object() {
        for p in 1..=power::LAST {
            assert!(!power_name(p).is_empty() && !power_hint(p).is_empty(), "power {p}");
            assert_eq!(object_type(p), 0xC700 + p as u16);
        }
        assert_eq!(rarity(power::GOLDEN_IDOL), 1);
        assert_eq!(rarity(power::GAMBLERS_SKULL), 2);
        assert_eq!(rarity(power::STARFALL), 3);
    }
}
