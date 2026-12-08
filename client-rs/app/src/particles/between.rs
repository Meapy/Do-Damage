//! The Black Between's gear at work (the server's `Player.BetweenPowers.cs`, the Mysterious One's
//! white bags), and Kheperu's end: `ShowEffect` 41 looks 104 to 110 (`relic::look::SOLAR` to
//! `VOID_POP`). pos1 is where it happens, pos2.x its radius, `duration` how long it takes, the
//! target the player whose power it is, and `object_type` which part of it (below). The server
//! sends the gear's before the plain throw, bursts and lightning older clients draw instead, which
//! this client then leaves out (`Particles::dusk_on`).
//!
//! - 104, the Quiver of the Solar Cyclone's arrow coming down: Aurel's tornado touching the ground
//!   and bursting, its three arms of gold wind flung open, the sun's rays across the floor.
//! - 105, the Trinity Trap, by `object_type`: 3 its flight from the player to pos1 over
//!   `duration` ms, after which it lies there, its triple spiral lighting a colour for each stage;
//!   0 Aurel's lightning opening there and 4 a bolt out of the sky onto an enemy it strikes; 1
//!   Vesper's veil rising round it; 2 their father's rift tearing open in the floor, drawing in
//!   the stars, and bursting.
//! - 106, the Cloak of the Planar Rift: a rift tearing open in the air where its wearer lands,
//!   stepping them out, and the dawn bursting round them.
//! - 107, the Helm of the Dawn Blade: Aurel's three swords rising from its crest and turning to
//!   fly along `object_type` (degrees), the dawn ringing out to pos2.x.
//! - 108, the Prism of the Dusk Veil: one of its decoys (pos1) casting Vesper's bolts along
//!   `object_type` (degrees), her veil turning round it.
//!
//! - 109 and 110, Kheperu's end in the Duat (the server's `BehaviorDb.Duat.cs`): his last form
//!   (`tools/duat/figures.py` `void_form`) swelling as the void in him gives way, on him for
//!   `duration` ms, his mist drawn in and the eclipse's light splitting out of him (109); then
//!   popping (110), the void's mist, light and shards thrown across pos2.x. `object_type` is how
//!   wide his sprite is in pixels (32), for how tall he stands.
//!
//! - 111 to 117, the Duat's gear (the server's `Player.DuatPowers.cs`): 111 the Cannon of the
//!   Star-Forge's cone glowing red-hot on the ground ahead of its user (pos1) along `object_type`
//!   (degrees) out to pos2.x while they brace for `duration` ms, then its four waves of sparks
//!   rolling out along it; 112 the Seal of the Weighing's heart on its user for `duration` ms; 113
//!   to 115 a square (pos1) of the Shield of the Broken Wall's wall rising, struck (`object_type`
//!   the percent of the wall left) and gone (`object_type` 1 broken, 0 its time up); 116 one of
//!   the Scroll of the Ka's clones stepping out (`object_type` 1) or going back (0); 117 the
//!   Essence Stabilizer used, over its user's head.
//!
//! The colours are the gear's own (`tools/black_between/items16.py`, `tools/duat/items16.py`):
//! Aurel's gold, ivory and sky; Vesper's violets and magenta; their father's night and rift.
//! Kheperu's void is his last form's mist and the pink rim of his eclipse; the Duat's gear has the
//! Star-Forge's embers, the Weigher's heart, the Warden's marble and turquoise ward, and the ka's
//! violet.

use super::relic::{hash, look, mix, DecalKind, Pen, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::{GameObj, World};
use std::f64::consts::{PI, TAU};

/// The most looks kept at once.
const MAX_LOOKS: usize = 48;

const GOLD_DEEP: u32 = 0xB07A1C;
const GOLD: u32 = 0xE8B034;
const GOLD_HI: u32 = 0xFFE27A;
const SUN: u32 = 0xFFF6C8;
const IVORY: u32 = 0xECE4D0;
const IVORY_SHADE: u32 = 0xC8BCA2;
const SKY: u32 = 0x8EE8FF;
const SKY_DEEP: u32 = 0x3AA0D8;
const VIOLET_DEEP: u32 = 0x5A2A9A;
const VIOLET: u32 = 0x9A50E0;
const VIOLET_HI: u32 = 0xD8A8FF;
const MAGENTA: u32 = 0xFF5AD0;
const MAGENTA_HI: u32 = 0xFFC8F0;
const NIGHT_DEEP: u32 = 0x0A0716;
const NIGHT: u32 = 0x18122E;
const RIFT: u32 = 0xA040E0;
const RIFT_HI: u32 = 0xF0B0FF;
const VOID_DEEP: u32 = 0x12082A;
const MIST_DEEP: u32 = 0x2E1058;
const MIST: u32 = 0x5A24A0;
const MIST_LIGHT: u32 = 0x9446E0;
const MIST_HI: u32 = 0xD4A4FF;
const FORGE_DEEP: u32 = 0x4A1006;
const FORGE_RED: u32 = 0xC8321A;
const EMBER: u32 = 0xFF8A2A;
const EMBER_HI: u32 = 0xFFD080;
const SMOKE: u32 = 0x3A3238;
const HEART_DEEP: u32 = 0x7A0E1C;
const HEART_RED: u32 = 0xE0343A;
const HEART_HI: u32 = 0xFF9AA0;
const MARBLE: u32 = 0xECE8DE;
const MARBLE_SHADE: u32 = 0xB4AC9C;
const WARD: u32 = 0x2AB8A8;
const WARD_HI: u32 = 0xA0F4E8;
const KA: u32 = 0xB48CFF;
const KA_HI: u32 = 0xE8DCFF;
const KA_DEEP: u32 = 0x4A2E86;

/// The cannon's cone: half its width (the server's `ForgeWidth`), how fast its sparks fly (tiles a
/// ms), its waves and how far apart they go (`ForgeWaves`, `ForgeWaveMs`), and how long it shows
/// after it goes off.
const FORGE_HALF: f64 = 40.0 * PI / 180.0;
const FORGE_SPEED: f64 = 0.009;
const FORGE_WAVES: i32 = 4;
const FORGE_WAVE_MS: i32 = 160;
const FORGE_AFTER: i32 = 1700;
/// The heart's beat, ms, and how long it's seen over its user's head.
const BEAT_MS: f64 = 900.0;
const HEART_SHOWN: f64 = 1700.0;
/// When the Stabilizer's essence is held still, ms in.
const STABLE_HELD: i32 = 1150;

/// How tall an 8-pixel sprite stands at size 100, tiles (drawn 5 times over, 50 pixels a tile).
const TALL_8: f64 = 0.8;
/// Where a figure's heart is, up it.
const HEART: f64 = 0.55;

/// The Trinity Trap's parts (look 105's `object_type`).
pub(super) const TRAP_LIGHTNING: u16 = 0;
pub(super) const TRAP_VEIL: u16 = 1;
pub(super) const TRAP_RIFT: u16 = 2;
pub(super) const TRAP_FLIGHT: u16 = 3;
pub(super) const TRAP_BOLT: u16 = 4;
/// After the trap lands, when its stages come (the server's `TrinityTrap`: 300, 900, 1500 ms).
const TRAP_STAGES: [i32; 3] = [300, 900, 1500];
/// How high the trap flies at the middle of its throw, tiles.
const TRAP_PEAK: f64 = 2.0;

/// What a look draws.
#[derive(Clone, Copy, Debug, PartialEq)]
pub(super) enum Kind {
    /// The Cyclone Arrow bursting.
    Solar,
    /// The Trinity Trap thrown, then lying where it landed.
    Flight,
    /// Its stages: Aurel's lightning, Vesper's veil, the rift.
    Lightning,
    Veil,
    Rift,
    /// The Cloak's step through the Between.
    Step,
    /// The Helm's swords and the dawn.
    Crest,
    /// A Prism decoy's cast.
    Cast,
    /// Kheperu's void swelling, then popping.
    Swell,
    Pop,
    /// The Cannon of the Star-Forge's cone, its user bracing, then its waves.
    Forge,
    /// The Seal of the Weighing's heart, on its user.
    Heart,
    /// The Essence Stabilizer at work, over its user's head.
    Stable,
}

/// A look as it's drawn: on the ground (`draw_between_ground`) and standing over it
/// (`draw_between_air`).
#[derive(Clone, Copy, Debug)]
pub(super) struct BetweenLook {
    kind: Kind,
    start: i32,
    /// How long it takes (a flight, its way there).
    ms: i32,
    x: f64,
    y: f64,
    /// Where a flight comes from.
    from: (f64, f64),
    r: f64,
    /// On the ground, radians.
    heading: f64,
    /// How long before it goes off, ms (the cannon's brace).
    lead: i32,
    /// The object it stays on (the Helm's wearer, Kheperu).
    follow: Option<i32>,
    /// How tall that object stands (Kheperu), tiles, and how wide its sprite is, pixels.
    tall: f64,
    px: f64,
    z: f64,
    level: u8,
    dim: f32,
    seed: u64,
}

impl BetweenLook {
    /// How long after `ms` it still shows.
    fn tail(&self) -> i32 {
        match self.kind {
            // the trap lies there through its stages
            Kind::Flight => TRAP_STAGES[2] + 200,
            _ => 0,
        }
    }

    fn until(&self) -> i32 {
        self.start + self.ms + self.tail()
    }

    /// How far through `ms` it is, 0 to 1.
    fn t(&self, now: i32) -> f64 {
        ((now - self.start) as f64 / self.ms.max(1) as f64).clamp(0.0, 1.0)
    }
}

/// How tall `o` stands, tiles, its sprite `px` pixels wide.
fn tall_of(o: &GameObj, px: f64) -> f64 {
    o.stat_int(2).unwrap_or(100) as f64 / 100.0 * TALL_8 * px / 8.0
}

fn ease(t: f64) -> f64 {
    let t = t.clamp(0.0, 1.0);
    1.0 - (1.0 - t).powi(3)
}

/// Where something thrown is at `f` (0 to 1) of its way from `from` to `to`, arcing `peak` high.
fn arc(from: (f64, f64), to: (f64, f64), f: f64, peak: f64) -> (f64, f64, f64) {
    let f = f.clamp(0.0, 1.0);
    (from.0 + (to.0 - from.0) * f, from.1 + (to.1 - from.1) * f, 0.5 + 4.0 * peak * f * (1.0 - f))
}

/// Up, then holding, then closing: how open a rift is at `t`.
fn opening(t: f64, open: f64, hold: f64, close: f64) -> f64 {
    if t < open {
        ease(t / open)
    } else if t < hold {
        1.0
    } else {
        1.0 - ease((t - hold) / close)
    }
}

impl Particles {
    /// Looks 104 to 110 (`relic` hands them here).
    pub(super) fn between_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let id = e.target_object_id;
        let on = world.objects.get(&id).map(|o| (o.x, o.y));
        // the plain throw, bursts and lightning sent after the gear's, for older clients, aren't
        // drawn
        if which <= look::VEIL_CAST {
            self.dusk_on = Some((id, now));
        }
        // the Duat's gear's looks that are only particles: the wall's squares, the ka
        match which {
            look::WALL_RISE => {
                self.wall_rise(x, y, now);
                return;
            }
            look::WALL_STRUCK => {
                self.wall_struck(x, y, e.object_type, now);
                return;
            }
            look::WALL_GONE => {
                self.wall_gone(x, y, e.object_type == 1, now);
                return;
            }
            look::KA_STEP => {
                self.ka_step(x, y, e.object_type == 1, now);
                return;
            }
            _ => {}
        }
        let kind = match which {
            look::SOLAR => Kind::Solar,
            look::TRINITY => match e.object_type {
                TRAP_VEIL => Kind::Veil,
                TRAP_RIFT => Kind::Rift,
                TRAP_FLIGHT => Kind::Flight,
                TRAP_BOLT => {
                    self.trap_bolt(x, y, now);
                    return;
                }
                _ => Kind::Lightning,
            },
            look::RIFT_STEP => Kind::Step,
            look::DAWN_CREST => Kind::Crest,
            look::VOID_SWELL => Kind::Swell,
            look::VOID_POP => Kind::Pop,
            look::FORGE_CONE => Kind::Forge,
            look::WEIGHING_HEART => Kind::Heart,
            look::ANVIL_STABLE => Kind::Stable,
            _ => Kind::Cast,
        };
        let void = matches!(kind, Kind::Swell | Kind::Pop);
        let r = (e.pos2.x as f64).clamp(0.3, if void || kind == Kind::Forge { 14.0 } else { 8.0 });
        let px = if void && e.object_type != 0 { e.object_type.clamp(8, 64) as f64 } else { 8.0 };
        let tall = world.objects.get(&id).map_or(TALL_8 * px / 8.0, |o| tall_of(o, px));
        let ms = match kind {
            Kind::Flight => e.duration.clamp(200, 3000),
            Kind::Solar => 950,
            Kind::Lightning => 700,
            Kind::Veil => 1100,
            Kind::Rift => 1200,
            Kind::Step => 1000,
            Kind::Crest => 900,
            Kind::Cast => 480,
            Kind::Swell => e.duration.clamp(500, 6000),
            Kind::Pop => 2600,
            Kind::Forge => e.duration.clamp(0, 2000) + FORGE_AFTER,
            Kind::Heart => e.duration.clamp(1000, 10_000),
            Kind::Stable => 1900,
        };
        let lead = if kind == Kind::Forge { e.duration.clamp(0, 2000) } else { 0 };
        let from = on.unwrap_or((x - 1.0, y - 1.0));
        // the Helm's swords rise from its wearer, wherever they go, Kheperu's void is in him, and
        // the heart and the essence are on their user
        let stays = matches!(kind, Kind::Crest | Kind::Swell | Kind::Heart | Kind::Stable);
        let (x, y) = if stays || kind == Kind::Pop { on.unwrap_or((x, y)) } else { (x, y) };
        let follow = (stays && on.is_some()).then_some(id);
        let heading = if void { 0.0 } else { (e.object_type as f64).to_radians() };
        if !self.disabled && self.muting < 1.0 {
            if self.betweens.len() >= MAX_LOOKS {
                self.betweens.remove(0);
            }
            let seed = (self.random() * u32::MAX as f64) as u64;
            let (z, level) = self.here;
            self.betweens.push(BetweenLook { kind, start: now, ms, x, y, from, r, heading, lead, follow, tall, px, z, level, dim: 1.0 - self.muting, seed });
        }
        match kind {
            Kind::Solar => self.solar_burst(x, y, r, now),
            Kind::Flight => self.trap_flight(from, (x, y), ms, now),
            Kind::Lightning => self.trap_lightning(x, y, r, now),
            Kind::Veil => self.trap_veil(x, y, r, now),
            Kind::Rift => self.trap_rift(x, y, r, now),
            Kind::Step => self.rift_step(x, y, r, now),
            Kind::Crest => self.dawn_crest(x, y, r, now),
            Kind::Cast => self.veil_cast(x, y),
            Kind::Swell => self.void_swell(x, y, r, tall * HEART, ms),
            Kind::Pop => self.void_pop(x, y, r, tall * HEART, now),
            Kind::Forge => self.forge_cone(x, y, r, heading, lead, now),
            Kind::Heart => self.weighing_heart(id, x, y, tall, now),
            Kind::Stable => self.anvil_stable(id, x, y, tall, now),
        }
    }

    /// The cannon braced: embers lifting off its cone as it heats; then it goes off, a flash at
    /// the muzzle, each wave's sparks thrown out along the cone, smoke rolling and a scorch, and a
    /// kick of dust behind its user.
    fn forge_cone(&mut self, x: f64, y: f64, reach: f64, heading: f64, lead: i32, now: i32) {
        for i in 0..26 {
            let a = heading + self.pm(FORGE_HALF * 0.9);
            let d = 0.6 + (reach - 0.6) * self.random().powf(0.8);
            let c = self.pick(&[EMBER, EMBER_HI, FORGE_RED, EMBER]);
            let life = 500 + (self.random() * 300.0) as i32;
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.05, c, 70.0 + 40.0 * self.random(), life, Motion::Spark)
                .moving(self.pm(0.2) / 1000.0, self.pm(0.2) / 1000.0, 0.0012 + 0.001 * self.random());
            p.delay = (i as f64 / 26.0 * lead as f64 * 0.9) as i32;
            self.add(p);
        }
        // the muzzle, a little ahead of its user
        let (mx, my) = (x + 0.55 * heading.cos(), y + 0.55 * heading.sin());
        for (size, c, life) in [(1100.0, EMBER, 220), (650.0, EMBER_HI, 160), (320.0, 0xFFFFFF, 110)] {
            let mut p = Particle::new(mx, my, 0.45, c, size, life, Motion::Spark);
            p.delay = lead;
            self.add(p);
        }
        for k in 0..FORGE_WAVES {
            for i in 0..8 {
                let a = heading + self.pm(FORGE_HALF);
                let s = (4.0 + 5.0 * self.random()) / 1000.0;
                let c = self.pick(&[EMBER_HI, EMBER, 0xFFFFFF, EMBER]);
                let life = 350 + (self.random() * 250.0) as i32;
                let mut p = Particle::new(mx, my, 0.45, c, 75.0 + 35.0 * self.random(), life, Motion::Ballistic { g: GRAVITY * 0.5 })
                    .moving(a.cos() * s, a.sin() * s, 0.0015 * self.random());
                p.delay = lead + k * FORGE_WAVE_MS + i * 6;
                p.fade = true;
                self.add(p);
            }
        }
        self.puffs(mx, my, 7, &[SMOKE, 0x5A4A44, 0x2A2428], 260.0, 0.8, 1.0, 1300, lead + 40);
        self.decal(DecalKind::Scorch, mx, my, 0.8, FORGE_DEEP, now + lead, 1800, None);
        let (bx, by) = (x - 0.45 * heading.cos(), y - 0.45 * heading.sin());
        self.puffs(bx, by, 4, &[0x8A7A64, 0x6A5C4C], 180.0, 0.5, 0.3, 700, lead);
    }

    /// The heart weighing in: rings of its red racing out from its user, motes of it swirling up
    /// round them, and a heal's white sparks rising.
    fn weighing_heart(&mut self, id: i32, x: f64, y: f64, tall: f64, now: i32) {
        self.decal(DecalKind::Ring, x, y, 2.4, HEART_RED, now, 520, Some(id));
        self.decal(DecalKind::Ring, x, y, 1.4, HEART_HI, now + 90, 420, Some(id));
        for i in 0..18 {
            let angle = i as f64 * TAU / 18.0;
            let c = if i % 3 == 0 { HEART_HI } else { HEART_RED };
            let motion = Motion::Swirl { id, angle, speed: 0.14, rad: 0.7, out: -0.0003, rise: 0.0016 };
            let mut p = Particle::new(x, y, 0.2, c, 95.0 + 40.0 * self.random(), 1100, motion);
            p.delay = i * 20;
            self.add(p);
        }
        for i in 0..10 {
            let (ox, oy) = (self.pm(0.5), self.pm(0.5));
            let mut p = Particle::new(x + ox, y + oy, tall * 0.3, 0xFFFFFF, 70.0, 800, Motion::Spark).moving(0.0, 0.0, 0.0018);
            p.delay = 100 + i * 30;
            self.add(p);
        }
    }

    /// The essence held still: motes of the void drawn in to it over its user's head; as it's
    /// held, a ring of gold and the stars on the floor, and sparks thrown off it.
    fn anvil_stable(&mut self, id: i32, x: f64, y: f64, tall: f64, now: i32) {
        let z = tall + 0.8;
        for i in 0..24 {
            let a = TAU * self.random();
            let d = 1.4 + 0.8 * self.random();
            let dz = self.pm(0.6);
            let life = 600;
            let c = self.pick(&[KA, KA_HI, MIST_HI, GOLD_HI]);
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), z + dz, c, 70.0 + 40.0 * self.random(), life, Motion::Plain)
                .moving(-d * a.cos() / life as f64, -d * a.sin() / life as f64, -dz / life as f64);
            p.delay = i * 22;
            self.add(p);
        }
        self.decal(DecalKind::Ring, x, y, 2.2, GOLD_HI, now + STABLE_HELD, 520, Some(id));
        self.decal(DecalKind::Stars, x, y, 1.4, KA_HI, now + STABLE_HELD, 1400, Some(id));
        for i in 0..12 {
            let a = i as f64 * TAU / 12.0;
            let mut p = Particle::new(x, y, z, if i % 2 == 0 { GOLD_HI } else { KA_HI }, 80.0, 500, Motion::Spark).moving(a.cos() * 0.0022, a.sin() * 0.0022, 0.0004);
            p.delay = STABLE_HELD;
            self.add(p);
        }
    }

    /// A square of the Warden's wall rising: the floor cracking, marble dust kicked up and chips
    /// thrown, the ward's light running up it.
    fn wall_rise(&mut self, x: f64, y: f64, now: i32) {
        self.decal(DecalKind::Cracks, x, y, 0.85, MARBLE_SHADE, now, 1400, None);
        self.decal(DecalKind::Ring, x, y, 0.75, WARD_HI, now + 60, 320, None);
        self.puffs(x, y, 5, &[MARBLE, MARBLE_SHADE, 0xD8D0C0], 200.0, 0.7, 0.6, 800, 0);
        self.debris(x, y, 7, &[MARBLE, MARBLE_SHADE, GOLD], 55.0, 1.4, 4.0, 520, 0);
        for i in 0..6 {
            let (ox, oy) = (self.pm(0.4), self.pm(0.4));
            let mut p = Particle::new(x + ox, y + oy, 0.1, if i % 2 == 0 { WARD_HI } else { WARD }, 75.0, 600, Motion::Spark).moving(0.0, 0.0, 0.0026);
            p.delay = 80 + i * 25;
            self.add(p);
        }
    }

    /// A shot stopped on the wall: its ward flaring, sparks and chips of marble; redder as less of
    /// it is left (`left`, percent).
    fn wall_struck(&mut self, x: f64, y: f64, left: u16, now: i32) {
        let c = mix(WARD_HI, 0xFF7A5A, 1.0 - left.min(100) as f64 / 100.0);
        self.decal(DecalKind::Ring, x, y, 0.6, c, now, 220, None);
        self.add(Particle::new(x, y, 0.6, c, 300.0, 110, Motion::Spark));
        self.debris(x, y, 4, &[MARBLE, MARBLE_SHADE], 45.0, 1.2, 3.0, 400, 0);
        for _ in 0..5 {
            let a = TAU * self.random();
            let s = (1.5 + 1.5 * self.random()) / 1000.0;
            let mut p = Particle::new(x, y, 0.6, self.pick(&[c, 0xFFFFFF]), 60.0, 300, Motion::Ballistic { g: GRAVITY * 0.4 }).moving(a.cos() * s, a.sin() * s, 0.002);
            p.fade = true;
            self.add(p);
        }
    }

    /// The wall gone: broken, its marble bursting apart, chunks thrown and its ward shattered; its
    /// time up, crumbling into dust as its ward lifts away.
    fn wall_gone(&mut self, x: f64, y: f64, broken: bool, now: i32) {
        if broken {
            self.decal(DecalKind::Ring, x, y, 1.1, WARD_HI, now, 360, None);
            self.decal(DecalKind::Cracks, x, y, 0.9, MARBLE_SHADE, now, 1600, None);
            self.debris(x, y, 14, &[MARBLE, MARBLE, MARBLE_SHADE, GOLD], 90.0, 2.4, 5.0, 750, 0);
            self.debris(x, y, 8, &[WARD_HI, WARD, 0xFFFFFF], 60.0, 2.8, 4.0, 500, 0);
            self.puffs(x, y, 6, &[MARBLE, MARBLE_SHADE, 0xD8D0C0], 240.0, 1.0, 0.7, 1000, 0);
            return;
        }
        self.puffs(x, y, 7, &[MARBLE, MARBLE_SHADE, 0xD8D0C0], 220.0, 0.5, 0.25, 1100, 0);
        self.debris(x, y, 6, &[MARBLE_SHADE, MARBLE], 45.0, 0.6, 1.0, 500, 0);
        for i in 0..8 {
            let (ox, oy) = (self.pm(0.4), self.pm(0.4));
            let mut p = Particle::new(x + ox, y + oy, 0.3 + 0.5 * self.random(), if i % 2 == 0 { WARD_HI } else { WARD }, 70.0, 900, Motion::Plain).moving(0.0, 0.0, 0.0012);
            p.delay = i * 40;
            p.fade = true;
            self.add(p);
        }
    }

    /// One of the ka stepping out of its player (`out`), or going back: violet mist, a ring, and
    /// motes of it circling up out of the floor; going back, the motes lift away.
    fn ka_step(&mut self, x: f64, y: f64, out: bool, now: i32) {
        self.decal(DecalKind::Ring, x, y, if out { 1.1 } else { 0.8 }, KA, now, 380, None);
        self.puffs(x, y, 5, &[KA_DEEP, KA, 0x7A5AC0], 200.0, 0.5, 0.5, 900, 0);
        for i in 0..14 {
            let angle = i as f64 * TAU / 14.0;
            let (out_by, rise) = if out { (-0.0002, 0.0012) } else { (0.0004, 0.0022) };
            let motion = Motion::Soul { cx: x, cy: y, angle, speed: 0.16, rad: 0.45, out: out_by, rise };
            let mut p = Particle::new(x, y, 0.15, if i % 3 == 0 { KA_HI } else { KA }, 80.0 + 30.0 * self.random(), 700, motion);
            p.alpha = 0.0;
            p.delay = i * 15;
            self.add(p);
        }
        if out {
            self.add(Particle::new(x, y, 0.5, KA_HI, 500.0, 150, Motion::Spark));
        }
    }

    /// The Cyclone Arrow bursting: a white-hot flash, the sun's sparks whirled out along the
    /// wind's arms, gold thrown wide, a shockwave and a scorch.
    fn solar_burst(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for (size, c, life) in [(1500.0, GOLD, 300), (950.0, GOLD_HI, 230), (500.0, 0xFFFFFF, 150)] {
            self.add(Particle::new(x, y, 0.45, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r * 1.2, GOLD_HI, now, 440, None);
        self.decal(DecalKind::Ring, x, y, r * 0.75, SUN, now + 90, 360, None);
        self.decal(DecalKind::Scorch, x, y, r * 0.5, GOLD_DEEP, now, 1500, None);
        for i in 0..30 {
            let angle = i as f64 * TAU / 30.0;
            let c = if i % 5 == 0 { 0xFFFFFF } else if i % 2 == 0 { GOLD_HI } else { GOLD };
            let motion = Motion::Soul { cx: x, cy: y, angle, speed: 0.17, rad: 0.3 + 0.4 * self.random(), out: r * 0.0011, rise: 0.0024 };
            let mut p = Particle::new(x, y, 0.2, c, 110.0 + 60.0 * self.random(), 650 + (self.random() * 300.0) as i32, motion);
            p.alpha = 0.0;
            p.delay = i * 6;
            self.add(p);
        }
        self.debris(x, y, 22, &[GOLD_HI, GOLD, SUN, GOLD_DEEP], 95.0, r * 1.6, 6.0, 700, 0);
        self.puffs(x, y, 6, &[0xFFE8B0, 0xE8C070], 230.0, r * 0.5, 1.4, 900, 60);
    }

    /// The trap's flight: a ribbon of its three colours behind it, stars shaken loose; a clink of
    /// gold where it lands.
    fn trap_flight(&mut self, from: (f64, f64), to: (f64, f64), ms: i32, now: i32) {
        let steps = (ms / 22).max(1);
        for i in 0..steps {
            let t = i as f64 * ms as f64 / steps as f64;
            let (px, py, pz) = arc(from, to, t / ms as f64, TRAP_PEAK);
            let c = [GOLD_HI, VIOLET_HI, MAGENTA][i as usize % 3];
            let mut p = Particle::new(px + self.pm(0.05), py + self.pm(0.05), pz, c, 115.0 + 50.0 * self.random(), 380, Motion::Spark)
                .moving(self.pm(0.15) / 1000.0, self.pm(0.15) / 1000.0, -0.0004);
            p.delay = t as i32;
            self.add(p);
            if i % 5 == 2 {
                let mut s = Particle::new(px, py, pz, 0xFFF4FF, 75.0, 650, Motion::Ballistic { g: GRAVITY * 0.2 })
                    .moving(self.pm(0.5) / 1000.0, self.pm(0.5) / 1000.0, 0.0006);
                s.delay = t as i32;
                s.fade = true;
                self.add(s);
            }
        }
        let mut flash = Particle::new(to.0, to.1, 0.3, SUN, 380.0, 140, Motion::Spark);
        flash.delay = ms;
        self.add(flash);
        self.decal(DecalKind::Ring, to.0, to.1, 1.1, GOLD_HI, now + ms, 300, None);
        self.debris(to.0, to.1, 8, &[GOLD_HI, GOLD, 0xFFFFFF], 60.0, 2.0, 3.0, 400, ms);
    }

    /// Aurel's lightning: a bolt onto the trap and three more round it, a shockwave, sparks.
    fn trap_lightning(&mut self, x: f64, y: f64, r: f64, now: i32) {
        self.sky_bolt(x, y, GOLD_HI, 1.3);
        let turn = TAU * self.random();
        for k in 0..3 {
            let a = turn + k as f64 * TAU / 3.0;
            let d = r * (0.45 + 0.3 * self.random());
            self.sky_bolt(x + d * a.cos(), y + d * a.sin(), GOLD, 0.8);
        }
        self.decal(DecalKind::Ring, x, y, r, GOLD_HI, now, 380, None);
        self.decal(DecalKind::Scorch, x, y, r * 0.45, GOLD_DEEP, now, 1100, None);
        self.debris(x, y, 18, &[0xFFFFFF, GOLD_HI, GOLD], 80.0, r * 1.5, 4.0, 500, 0);
    }

    /// A bolt onto an enemy the lightning struck, and gold sparks circling it while it's held.
    fn trap_bolt(&mut self, x: f64, y: f64, now: i32) {
        self.sky_bolt(x, y, GOLD_HI, 0.9);
        self.decal(DecalKind::Ring, x, y, 0.9, SUN, now, 300, None);
        for i in 0..6 {
            let angle = i as f64 * TAU / 6.0;
            let motion = Motion::Soul { cx: x, cy: y, angle, speed: 0.12, rad: 0.55, out: 0.0, rise: 0.0 };
            let mut p = Particle::new(x, y, 0.55, if i % 2 == 0 { GOLD_HI } else { SUN }, 85.0, 1800, motion);
            p.alpha = 0.0;
            self.add(p);
        }
    }

    /// Vesper's veil: her dusk falling in motes and drifting in, mist over the floor, a ring of
    /// stars under it.
    fn trap_veil(&mut self, x: f64, y: f64, r: f64, now: i32) {
        self.decal(DecalKind::Ring, x, y, r * 1.1, VIOLET_HI, now, 520, None);
        self.decal(DecalKind::Stars, x, y, r * 0.8, VIOLET_HI, now + 60, 1500, None);
        for i in 0..28 {
            let (a, d) = (TAU * self.random(), r * self.random().sqrt());
            let (px, py) = (x + d * a.cos(), y + d * a.sin());
            let c = self.pick(&[VIOLET, VIOLET_HI, MAGENTA, MAGENTA_HI, 0xFFFFFF]);
            let mut p = Particle::new(px, py, 1.6 + 0.8 * self.random(), c, 90.0 + 50.0 * self.random(), 1000, Motion::Ballistic { g: GRAVITY * 0.12 })
                .moving((x - px) * 0.0004, (y - py) * 0.0004, 0.0);
            p.delay = i * 18;
            p.fade = true;
            self.add(p);
        }
        self.puffs(x, y, 9, &[VIOLET_DEEP, 0x2C1450, VIOLET], 240.0, r * 0.6, 0.4, 1200, 60);
    }

    /// The rift: the stars about it drawn in as it opens, then it bursts, shards of the night
    /// thrown out.
    fn trap_rift(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for i in 0..30 {
            let a = TAU * self.random();
            let d = r * (0.8 + 0.4 * self.random());
            let c = self.pick(&[0xFFFFFF, RIFT_HI, VIOLET_HI, GOLD_HI]);
            // drifting straight in, there as the rift bursts
            let life = 820 - i * 14;
            let z = 0.3 + 0.6 * self.random();
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), z, c, 70.0 + 40.0 * self.random(), life, Motion::Plain)
                .moving(-d * a.cos() / life as f64, -d * a.sin() / life as f64, -z / life as f64);
            p.delay = i * 14;
            self.add(p);
        }
        let burst = 850;
        let mut flash = Particle::new(x, y, 0.4, RIFT_HI, 1200.0, 260, Motion::Spark);
        flash.delay = burst;
        self.add(flash);
        let mut core = Particle::new(x, y, 0.4, 0xFFFFFF, 520.0, 150, Motion::Spark);
        core.delay = burst;
        self.add(core);
        self.decal(DecalKind::Ring, x, y, r * 1.15, RIFT, now + burst, 460, None);
        self.decal(DecalKind::Ring, x, y, r * 0.7, MAGENTA_HI, now + burst + 70, 360, None);
        self.debris(x, y, 26, &[RIFT, RIFT_HI, MAGENTA, VIOLET_HI, 0xFFFFFF], 100.0, r * 1.6, 6.0, 750, burst);
        self.puffs(x, y, 6, &[VIOLET_DEEP, VIOLET, 0x3A2468], 200.0, r * 0.5, 0.8, 900, burst + 40);
    }

    /// The Cloak's step: stars spilling from the rift as it opens; as its wearer steps out, the
    /// dawn bursting round them, gold and the night thrown wide.
    fn rift_step(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for i in 0..18 {
            let z = 0.5 + 1.3 * self.random();
            let c = self.pick(&[RIFT_HI, 0xFFFFFF, MAGENTA_HI, VIOLET_HI]);
            let mut p = Particle::new(x + self.pm(0.25), y + self.pm(0.25), z, c, 70.0 + 40.0 * self.random(), 800, Motion::Ballistic { g: GRAVITY * 0.25 })
                .moving(self.pm(0.9) / 1000.0, self.pm(0.9) / 1000.0, 0.001);
            p.delay = 60 + i * 12;
            p.fade = true;
            self.add(p);
        }
        let out = 300;
        for (size, c, life) in [(1200.0, GOLD, 260), (700.0, SUN, 190), (360.0, 0xFFFFFF, 130)] {
            let mut p = Particle::new(x, y, 0.35, c, size, life, Motion::Spark);
            p.delay = out;
            self.add(p);
        }
        self.decal(DecalKind::Ring, x, y, r, GOLD_HI, now + out, 420, None);
        self.decal(DecalKind::Ring, x, y, r * 0.6, RIFT, now + out + 60, 360, None);
        self.debris(x, y, 18, &[GOLD_HI, GOLD, RIFT_HI, VIOLET], 85.0, r * 1.4, 5.0, 650, out);
    }

    /// The Helm: gold motes rising round its wearer, the dawn ringing out.
    fn dawn_crest(&mut self, x: f64, y: f64, r: f64, now: i32) {
        self.decal(DecalKind::Ring, x, y, r, GOLD_HI, now + 120, 650, None);
        for i in 0..16 {
            let (a, d) = (TAU * self.random(), 0.3 + 0.5 * self.random());
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.2, if i % 3 == 0 { SUN } else { GOLD_HI }, 90.0 + 40.0 * self.random(), 700, Motion::Spark).moving(0.0, 0.0, 0.0028);
            p.delay = i * 15;
            self.add(p);
        }
    }

    /// A Prism decoy's cast: a few motes of Vesper's light thrown off.
    fn veil_cast(&mut self, x: f64, y: f64) {
        for i in 0..7 {
            let a = TAU * i as f64 / 7.0 + self.pm(0.3);
            let c = if i % 2 == 0 { MAGENTA } else { VIOLET_HI };
            let mut p = Particle::new(x, y, 0.6, c, 80.0, 420, Motion::Spark).moving(a.cos() * 0.0016, a.sin() * 0.0016, 0.0012);
            p.fade = true;
            self.add(p);
        }
    }

    /// The void in Kheperu swelling over `ms`: wisps of his mist drawn in to his heart (`heart`
    /// tiles up) from all round, ever quicker (the clouds of it are drawn in `air`); motes of the
    /// eclipse's light shaken off him.
    fn void_swell(&mut self, x: f64, y: f64, r: f64, heart: f64, ms: i32) {
        let n = (ms / 25).clamp(12, 140);
        for i in 0..n {
            let f = i as f64 / n as f64;
            let a = TAU * self.random();
            let d = r * (0.8 + 0.6 * self.random());
            let z = heart * (0.1 + 1.6 * self.random());
            let life = (700.0 - 320.0 * f) as i32;
            let c = self.pick(&[MIST, MIST_LIGHT, MIST_LIGHT, MIST_HI, MAGENTA, 0xFFFFFF]);
            let (dx, dy) = (d * a.cos(), d * a.sin());
            let delay = (f * ms as f64) as i32;
            let mut p = Particle::new(x + dx, y + dy, z, c, 80.0 + 60.0 * self.random(), life, Motion::Plain)
                .moving(-dx / life as f64, -dy / life as f64, (heart - z) / life as f64);
            p.delay = delay;
            self.add(p);
            if i % 4 == 1 {
                // a mote of the eclipse shaken off him
                let b = TAU * self.random();
                let c = self.pick(&[MAGENTA, MAGENTA_HI, MIST_HI]);
                let mut s = Particle::new(x + 0.6 * b.cos(), y + 0.6 * b.sin(), heart * (0.6 + 0.8 * self.random()), c, 75.0, 750, Motion::Ballistic { g: GRAVITY * 0.15 })
                    .moving(b.cos() * 0.003, b.sin() * 0.003, 0.002);
                s.delay = delay;
                s.fade = true;
                self.add(s);
            }
        }
    }

    /// Kheperu popping: rings racing out, stars flung from his heart, motes of the void rising
    /// after. Its flash and his mist thrown wide are drawn in `air`: as particles, which are
    /// square, they showed as blocks.
    fn void_pop(&mut self, x: f64, y: f64, r: f64, heart: f64, now: i32) {
        self.decal(DecalKind::Ring, x, y, r, MAGENTA_HI, now, 650, None);
        self.decal(DecalKind::Ring, x, y, r * 0.65, 0xFFFFFF, now + 50, 450, None);
        self.decal(DecalKind::Ring, x, y, r * 1.35, MIST_LIGHT, now + 160, 900, None);
        self.decal(DecalKind::Stars, x, y, r * 0.6, MIST_HI, now + 120, 2400, None);
        // shards of him and stars, flung from his heart, falling slowly and glittering out
        for i in 0..48 {
            let a = TAU * self.random();
            let s = r * (0.3 + 0.9 * self.random()) / 1000.0;
            let c = self.pick(&[0xFFFFFF, MIST_HI, MAGENTA_HI, MAGENTA, MIST_LIGHT]);
            let size = if i % 3 == 0 { 140.0 } else { 70.0 + 50.0 * self.random() };
            let life = 1100 + (self.random() * 900.0) as i32;
            let mut p = Particle::new(x, y, heart * (0.7 + 0.6 * self.random()), c, size, life, Motion::Ballistic { g: GRAVITY * 0.35 })
                .moving(a.cos() * s, a.sin() * s, (1.0 + 4.0 * self.random()) / 1000.0);
            p.fade = true;
            self.add(p);
        }
        // the void's motes rising where he was, long after
        for i in 0..14 {
            let angle = i as f64 * TAU / 14.0;
            let motion = Motion::Soul { cx: x, cy: y, angle, speed: 0.05, rad: r * (0.2 + 0.3 * self.random()), out: r * 0.0002, rise: 0.0016 };
            let mut p = Particle::new(x, y, 0.3, self.pick(&[MIST_HI, MAGENTA_HI, 0xFFFFFF]), 90.0, 2200, motion);
            p.alpha = 0.0;
            p.delay = 250 + i * 40;
            self.add(p);
        }
    }

    pub(super) fn between_update(&mut self, world: &World, now: i32) {
        self.betweens.retain(|l| now < l.until());
        for l in self.betweens.iter_mut() {
            if let Some(o) = l.follow.and_then(|id| world.objects.get(&id)) {
                (l.x, l.y) = (o.x, o.y);
                l.tall = tall_of(o, l.px);
            }
        }
    }

    /// The looks' marks on floor `level` (0 the map), with the other marks on the ground.
    pub(super) fn draw_between_ground(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        let now = self.now;
        for l in self.betweens.iter().filter(|l| l.level == level && now >= l.start) {
            let mut pen = Pen { cam, renderer: &mut *renderer, x: l.x, y: l.y, z: l.z, dim: l.dim };
            ground(&mut pen, l, now);
        }
    }

    /// What stands or flies over the looks, after the particles.
    pub fn draw_between_air(&self, cam: &Camera, renderer: &mut Renderer) {
        let now = self.now;
        for l in self.betweens.iter().filter(|l| now >= l.start) {
            let mut sky = Sky { cam, r: &mut *renderer, dim: l.dim };
            air(&mut sky, l, now);
        }
    }
}

// ---- on the ground ----

fn ground(pen: &mut Pen, l: &BetweenLook, now: i32) {
    let t = l.t(now);
    let el = (now - l.start) as f64;
    match l.kind {
        // the sun's light on the floor, its rays turning, the wind's three arms flung open
        Kind::Solar => {
            let fade = (1.0 - t).powf(1.3) as f32;
            let open = ease(t / 0.3);
            pen.disc(l.r * (0.35 + 0.6 * open), GOLD, 0.2 * fade);
            pen.disc(l.r * 0.32 * (1.0 - t), SUN, 0.5 * fade);
            let spin = hash(l.seed, 1) * TAU + el * 0.0012;
            for i in 0..16 {
                let a = spin + i as f64 * TAU / 16.0;
                let long = if i % 2 == 0 { 1.15 } else { 0.72 };
                let (r0, r1) = (l.r * 0.22, l.r * long * (0.3 + 0.7 * open));
                let w = if i % 2 == 0 { 0.15 } else { 0.09 };
                let ray = [pen.at(r0, a - w), pen.at(r1, a), pen.at(r0, a + w)];
                pen.tri(ray, if i % 2 == 0 { GOLD_HI } else { GOLD }, 0.7 * fade);
            }
            pen.arms(l.r * (0.5 + 0.6 * open), 3, -el * 0.009, &[GOLD_HI, SUN, GOLD], 0.5 * fade);
            pen.band(l.r * (0.2 + 0.8 * open) - 0.1, l.r * (0.2 + 0.8 * open), SUN, 0.6 * fade);
        }
        // in flight, its shadow racing along the floor; landed, the trap itself, lying there
        Kind::Flight => {
            let since = now - (l.start + l.ms);
            if since < 0 {
                let (x, y, _) = arc(l.from, (l.x, l.y), t, TRAP_PEAK);
                pen.disc_at(x - l.x, y - l.y, 0.26, 0x000000, 0.3);
                return;
            }
            let fade = (1.0 - (since - TRAP_STAGES[2]).max(0) as f64 / 200.0).clamp(0.0, 1.0) as f32;
            trap_on_ground(pen, since, l.seed, fade);
        }
        // the lightning crackling across the circle, its rim burning gold
        Kind::Lightning => {
            let fade = (1.0 - t) as f32;
            pen.disc(l.r, GOLD, 0.12 * fade);
            pen.band(l.r - 0.12, l.r, GOLD_HI, 0.65 * fade);
            let flick = (now / 45) as u64;
            for k in 0..7u64 {
                let a0 = hash(l.seed, k) * TAU;
                let mut prev = (0.0, 0.0);
                for s in 1..=6u64 {
                    let f = s as f64 / 6.0;
                    let jitter = hash(l.seed ^ flick, k * 16 + s) - 0.5;
                    let a = a0 + jitter * 0.45 / f.max(0.35);
                    let p = (l.r * f * a.cos(), l.r * f * a.sin());
                    pen.line(prev, p, 0.09 * (1.2 - f * 0.6), if s % 2 == 0 { 0xFFFFFF } else { GOLD_HI }, 0.85 * fade);
                    prev = p;
                }
            }
        }
        // the veil's light on the floor inside it
        Kind::Veil => {
            let fade = (1.0 - ((t - 0.55).max(0.0) / 0.45)) as f32 * ease(t / 0.15) as f32;
            pen.disc(l.r, VIOLET_DEEP, 0.25 * fade);
            pen.band(l.r - 0.1, l.r, VIOLET_HI, 0.7 * fade);
            pen.band(l.r * 0.55 - 0.05, l.r * 0.55, MAGENTA, 0.35 * fade);
        }
        // the rift torn in the floor, the ring round it pulled in
        Kind::Rift => {
            let open = opening(t, 0.25, 0.68, 0.22);
            let pull = l.r * (1.0 - 0.75 * ease(t / 0.72));
            pen.band(pull - 0.12, pull, RIFT, 0.55 * (1.0 - t as f32));
            pen.disc(l.r * 0.95, NIGHT_DEEP, 0.18 * open as f32);
            let ang = hash(l.seed, 2) * PI;
            rift_floor(pen, ang, l.r * 0.68 * (0.35 + 0.65 * open), l.r * 0.24 * open, open as f32, l.seed, now);
        }
        // the rift's shadow on the floor under it; then the dawn bursting round its wearer
        Kind::Step => {
            let open = opening(t, 0.2, 0.42, 0.25);
            pen.disc(0.55 * open, NIGHT_DEEP, 0.4 * open as f32);
            let tb = (t - 0.3) / 0.7;
            if tb >= 0.0 {
                let e = ease(tb / 0.45);
                let fade = (1.0 - tb) as f32;
                pen.disc(l.r * 0.65 * e, GOLD, 0.2 * fade);
                let spin = hash(l.seed, 3) * TAU;
                for i in 0..10 {
                    let a = spin + i as f64 * TAU / 10.0;
                    let ray = [pen.at(0.25, a - 0.12), pen.at(l.r * (0.4 + 0.7 * e), a), pen.at(0.25, a + 0.12)];
                    pen.tri(ray, if i % 2 == 0 { GOLD_HI } else { SUN }, 0.75 * fade);
                }
                pen.band(l.r * e - 0.12, l.r * e, SUN, 0.7 * fade);
            }
        }
        // the dawn ringing out to the Berserk's reach, rays round it
        Kind::Crest => {
            let e = ease(t / 0.6);
            let fade = (1.0 - t) as f32;
            pen.disc(0.9, GOLD, 0.25 * fade);
            let rr = l.r * e;
            pen.band(rr - 0.12, rr, GOLD_HI, 0.4 * fade);
            pen.band(rr * 0.93 - 0.05, rr * 0.93, SUN, 0.25 * fade);
            for i in 0..24 {
                let a = i as f64 * TAU / 24.0;
                pen.line((rr * 0.85 * a.cos(), rr * 0.85 * a.sin()), (rr * a.cos(), rr * a.sin()), 0.06, GOLD_HI, 0.35 * fade);
            }
        }
        // a small ring of her light under the decoy
        Kind::Cast => {
            let fade = (1.0 - t) as f32;
            let rr = 0.35 + 0.45 * ease(t);
            pen.band(rr - 0.07, rr, MAGENTA, 0.6 * fade);
            pen.disc(rr * 0.8, VIOLET_DEEP, 0.2 * fade);
        }
        // the void pooling under Kheperu, its pink rim; rings of his mist closing in and his mist
        // drawn in along the floor, ever quicker
        Kind::Swell => {
            let fade_in = ease(t / 0.15) as f32;
            let ph = swell_phase(el);
            let pool = l.r * (0.2 + 0.45 * ease(t / 0.7));
            pen.disc(pool * 1.25, MIST_DEEP, 0.25 * fade_in);
            pen.disc(pool, VOID_DEEP, 0.55 * fade_in);
            pen.band(pool - 0.14, pool, MAGENTA, 0.6 * fade_in);
            for k in 0..3 {
                let f = (ph + k as f64 / 3.0).fract();
                let rr = l.r * 1.5 * (1.0 - f) + pool * f;
                pen.band(rr - 0.2, rr, MIST_LIGHT, 0.45 * f as f32 * fade_in);
            }
            for i in 0..28u64 {
                let a = hash(l.seed, 300 + i) * TAU;
                let f = (ph * 1.4 + hash(l.seed, 330 + i)).fract();
                let r0 = l.r * 1.4 * (1.0 - f) + pool * f;
                let r1 = r0 + 0.5 + 0.6 * (1.0 - f);
                let c = if i % 3 == 0 { MIST_HI } else { MIST_LIGHT };
                pen.line((r0 * a.cos(), r0 * a.sin()), (r1 * a.cos(), r1 * a.sin()), 0.08, c, 0.55 * f as f32 * fade_in);
            }
        }
        // where he was: the flash on the floor, then his mist lying over it, thinning
        Kind::Pop => {
            let flash = (1.0 - el / 320.0).max(0.0) as f32;
            pen.disc(l.r * 0.7, MAGENTA_HI, 0.55 * flash);
            let spread = l.r * 0.95 * ease(t / 0.25);
            let fade = (1.0 - t).powf(1.4) as f32;
            pen.disc(spread, MIST_DEEP, 0.4 * fade);
            pen.disc(spread * 0.58, VOID_DEEP, 0.35 * fade);
            pen.band(spread - 0.25, spread, MIST_LIGHT, 0.35 * fade);
        }
        // the cannon's cone: while its user braces, heating from the muzzle out to its reach, the
        // sparks' paths glowing along it; gone off, white-hot a moment and cooling, each wave's
        // front rolling out along it with its sparks
        Kind::Forge => {
            let (a, half) = (l.heading, FORGE_HALF);
            let lead = l.lead.max(1) as f64;
            if el < lead {
                let h = ease(el / lead);
                let hf = h as f32;
                let reach = l.r * (0.2 + 0.8 * h);
                let throb = 0.85 + 0.15 * (el * 0.035).sin() as f32;
                wedge_fade(pen, 0.35, reach, a, half, FORGE_DEEP, 0.5 * throb, 0.18 * throb);
                wedge_fade(pen, 0.35, reach * 0.75, a, half * 0.85, FORGE_RED, 0.45 * hf * throb, 0.05);
                wedge_fade(pen, 0.35, reach * 0.4, a, half * 0.6, EMBER, 0.5 * hf * throb, 0.0);
                for i in 0..11 {
                    let b = a - half + i as f64 * 2.0 * half / 10.0;
                    pen.line((0.5 * b.cos(), 0.5 * b.sin()), (reach * b.cos(), reach * b.sin()), 0.05, EMBER, 0.45 * hf * throb);
                }
                for b in [a - half, a + half] {
                    pen.line((0.35 * b.cos(), 0.35 * b.sin()), (reach * b.cos(), reach * b.sin()), 0.09, EMBER_HI, 0.75 * throb);
                }
                wedge(pen, reach - 0.14, reach, a, half, EMBER_HI, 0.75 * throb);
            } else {
                let s = el - lead;
                let cool = (1.0 - s / FORGE_AFTER as f64).max(0.0) as f32;
                let flash = (1.0 - s / 220.0).max(0.0) as f32;
                wedge_fade(pen, 0.35, l.r, a, half, FORGE_DEEP, 0.4 * cool, 0.1 * cool);
                wedge_fade(pen, 0.35, l.r * 0.55, a, half, EMBER_HI, 0.6 * flash, 0.0);
                for k in 0..FORGE_WAVES {
                    let sk = s - (k * FORGE_WAVE_MS) as f64;
                    let d = 0.4 + FORGE_SPEED * sk;
                    if sk < 0.0 || d > l.r {
                        continue;
                    }
                    let f = (1.0 - d / l.r) as f32;
                    wedge(pen, (d - 0.9).max(0.35), (d - 0.3).max(0.35), a, half, FORGE_RED, 0.35 * f);
                    wedge(pen, (d - 0.3).max(0.35), d, a, half, EMBER_HI, 0.6 * f);
                }
            }
        }
        // the heart beating under its user, its red throbbing with it, fading at the end
        Kind::Heart => {
            let fade = (((l.ms as f64 - el) / 600.0).min(1.0) * ease(el / 150.0)) as f32;
            let b = beat(el);
            pen.disc(0.85 + 0.2 * b, HEART_DEEP, (0.16 + 0.16 * b as f32) * fade);
            pen.band(0.8 + 0.45 * b, 0.9 + 0.45 * b, HEART_RED, 0.55 * b as f32 * fade);
            pen.band(0.98, 1.04, HEART_HI, 0.25 * fade);
        }
        // a still violet glow under its user as the essence settles
        Kind::Stable => {
            let fade = (ease(t / 0.15) * (1.0 - ((t - 0.7).max(0.0) / 0.3))) as f32;
            pen.disc(0.9, KA_DEEP, 0.22 * fade);
            pen.band(0.84, 0.94, KA, 0.45 * fade);
        }
    }
}

/// A slice of a ring on the floor, from `r0` to `r1` out, `half` radians each side of `a`.
#[allow(clippy::too_many_arguments)]
fn wedge(pen: &mut Pen, r0: f64, r1: f64, a: f64, half: f64, rgb: u32, alpha: f32) {
    const N: usize = 16;
    if r1 <= r0 {
        return;
    }
    for i in 0..N {
        let a0 = a - half + 2.0 * half * i as f64 / N as f64;
        let a1 = a - half + 2.0 * half * (i + 1) as f64 / N as f64;
        pen.quad([pen.at(r1, a0), pen.at(r1, a1), pen.at(r0, a1), pen.at(r0, a0)], rgb, alpha);
    }
}

/// `wedge`, its alpha going from `inner` at `r0` to `outer` at `r1`.
#[allow(clippy::too_many_arguments)]
fn wedge_fade(pen: &mut Pen, r0: f64, r1: f64, a: f64, half: f64, rgb: u32, inner: f32, outer: f32) {
    const STEPS: usize = 7;
    for k in 0..STEPS {
        let (f0, f1) = (k as f64 / STEPS as f64, (k + 1) as f64 / STEPS as f64);
        let alpha = inner + (outer - inner) * ((f0 + f1) / 2.0) as f32;
        wedge(pen, r0 + (r1 - r0) * f0, r0 + (r1 - r0) * f1, a, half, rgb, alpha);
    }
}

/// The heart's beat `el` ms in: two thumps, lub-dub, each `BEAT_MS`; 0 to 1.
fn beat(el: f64) -> f64 {
    let p = el % BEAT_MS;
    let thump = |at: f64| (-((p - at) / 55.0).powi(2)).exp();
    (thump(40.0) + 0.65 * thump(250.0)).min(1.0)
}

/// How far the swell's rings have come in, `el` ms into it: once a second at first, quicker as it
/// goes.
fn swell_phase(el: f64) -> f64 {
    let s = el / 1000.0;
    s * 1.1 + s * s * 0.45
}

/// The Trinity Trap lying on the floor, `since` ms after landing: its gold toothed rim, the night
/// plate and the triple spiral turning, each arm lighting as its stage comes (gold, violet,
/// magenta), then sinking into the rift.
fn trap_on_ground(pen: &mut Pen, since: i32, seed: u64, fade: f32) {
    let spin = hash(seed, 4) * TAU + since as f64 * 0.003;
    let rad = 0.5;
    for i in 0..12 {
        let a = spin * 0.3 + i as f64 * TAU / 12.0;
        pen.tri([pen.at(rad * 0.92, a - 0.16), pen.at(rad * 1.24, a), pen.at(rad * 0.92, a + 0.16)], GOLD, fade);
    }
    pen.disc(rad, GOLD_DEEP, fade);
    pen.band(rad * 0.84, rad, GOLD, fade);
    pen.band(rad * 0.84, rad * 0.9, GOLD_HI, 0.8 * fade);
    pen.disc(rad * 0.82, NIGHT, fade);
    for (k, colour) in [GOLD_HI, VIOLET_HI, MAGENTA].into_iter().enumerate() {
        let lit = since >= TRAP_STAGES[k];
        let flare = if lit { (1.0 - (since - TRAP_STAGES[k]) as f64 / 400.0).max(0.0) } else { 0.0 };
        let base = spin + k as f64 * TAU / 3.0;
        for s in 0..9 {
            let u = s as f64 / 8.0;
            let rr = rad * (0.08 + 0.62 * u);
            let a = base + u * 2.4;
            let size = 0.06 * (1.0 - 0.4 * u) * (1.0 + flare);
            let c = if lit { mix(colour, 0xFFFFFF, flare * 0.6) } else { mix(colour, NIGHT, 0.45) };
            pen.disc_at(rr * a.cos(), rr * a.sin(), size, c, fade);
        }
        if flare > 0.0 {
            pen.disc(rad * (1.0 + 1.6 * (1.0 - flare)), colour, (0.35 * flare) as f32 * fade);
        }
    }
    pen.disc(0.07, 0xFFFFFF, fade);
}

/// An almond `half_len` long and `half_wid` wide each way from the middle, along `ang`, round
/// (ox, oy) on the floor.
#[allow(clippy::too_many_arguments)]
fn almond(pen: &mut Pen, ox: f64, oy: f64, ang: f64, half_len: f64, half_wid: f64, rgb: u32, alpha: f32) {
    if half_len <= 0.0 || half_wid <= 0.0 {
        return;
    }
    const N: usize = 20;
    let (s, c) = ang.sin_cos();
    let at = |pen: &Pen, u: f64, v: f64| pen.pt(ox + u * c - v * s, oy + u * s + v * c);
    let mid = at(pen, 0.0, 0.0);
    let edge: Vec<[f32; 2]> = (0..2 * N)
        .map(|i| {
            let (u, side) = if i < N { (-1.0 + 2.0 * i as f64 / N as f64, 1.0) } else { (1.0 - 2.0 * (i - N) as f64 / N as f64, -1.0) };
            let w = half_wid * (1.0 - u * u).max(0.0).powf(0.7);
            at(pen, u * half_len, side * w)
        })
        .collect();
    for i in 0..edge.len() {
        pen.tri([mid, edge[i], edge[(i + 1) % edge.len()]], rgb, alpha);
    }
}

/// The rift in the floor: a glow round it, its lit edge, the night inside with its stars.
#[allow(clippy::too_many_arguments)]
fn rift_floor(pen: &mut Pen, ang: f64, len: f64, wid: f64, open: f32, seed: u64, now: i32) {
    if open <= 0.01 {
        return;
    }
    almond(pen, 0.0, 0.0, ang, len * 1.12, wid * 1.6 + 0.1, MAGENTA, 0.3 * open);
    almond(pen, 0.0, 0.0, ang, len * 1.03, wid + 0.07, RIFT_HI, 0.95 * open);
    almond(pen, 0.0, 0.0, ang, len, wid, NIGHT_DEEP, open);
    almond(pen, 0.0, 0.0, ang, len * 0.8, wid * 0.55, NIGHT, open);
    let (s, c) = ang.sin_cos();
    for i in 0..14u64 {
        let u = hash(seed, 40 + i) * 1.6 - 0.8;
        let v = (hash(seed, 60 + i) * 2.0 - 1.0) * wid * 0.75 * (1.0 - u * u).max(0.0).powf(0.7);
        let twinkle = 0.5 + 0.5 * ((now as f64) * 0.008 + i as f64 * 1.7).sin();
        let colour = [0xFFFFFF, RIFT_HI, GOLD_HI, VIOLET_HI][i as usize % 4];
        let (x, y) = (u * len * c - v * s, u * len * s + v * c);
        pen.disc_at(x, y, 0.03 + 0.03 * twinkle, colour, open * (0.5 + 0.5 * twinkle as f32));
    }
}

// ---- standing over it ----

/// Draws in the air: points from the world (`at`), shapes in tiles round a point on the screen.
struct Sky<'a> {
    cam: &'a Camera,
    r: &'a mut Renderer,
    dim: f32,
}

impl Sky<'_> {
    /// Pixels a tile.
    fn k(&self) -> f64 {
        self.cam.scale
    }

    fn at(&self, x: f64, y: f64, z: f64) -> [f32; 2] {
        self.cam.to_screen(x, y, z)
    }

    fn tri(&mut self, pts: [[f32; 2]; 3], rgb: u32, alpha: f32) {
        let alpha = alpha * self.dim;
        if alpha <= 0.005 {
            return;
        }
        let white = self.r.white();
        self.r.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(rgb, alpha.min(1.0)));
    }

    fn quad(&mut self, p: [[f32; 2]; 4], rgb: u32, alpha: f32) {
        self.tri([p[0], p[1], p[2]], rgb, alpha);
        self.tri([p[0], p[2], p[3]], rgb, alpha);
    }

    /// The point (dx, dy) tiles off `c` on the screen, turned by `rot`.
    fn off(&self, c: [f32; 2], dx: f64, dy: f64, rot: f64) -> [f32; 2] {
        let (s, co) = rot.sin_cos();
        let k = self.k();
        [c[0] + ((dx * co - dy * s) * k) as f32, c[1] + ((dx * s + dy * co) * k) as f32]
    }

    /// A filled shape round `c` (its points in tiles round its middle), turned by `rot`.
    fn shape(&mut self, c: [f32; 2], pts: &[(f64, f64)], rot: f64, rgb: u32, alpha: f32) {
        let n = pts.len();
        let mid = pts.iter().fold((0.0, 0.0), |a, p| (a.0 + p.0 / n as f64, a.1 + p.1 / n as f64));
        let m = self.off(c, mid.0, mid.1, rot);
        for i in 0..n {
            let (a, b) = (pts[i], pts[(i + 1) % n]);
            let (pa, pb) = (self.off(c, a.0, a.1, rot), self.off(c, b.0, b.1, rot));
            self.tri([m, pa, pb], rgb, alpha);
        }
    }

    fn disc(&mut self, c: [f32; 2], r: f64, rgb: u32, alpha: f32) {
        let pts: Vec<(f64, f64)> = (0..18).map(|i| {
            let a = i as f64 * TAU / 18.0;
            (r * a.cos(), r * a.sin())
        }).collect();
        self.shape(c, &pts, 0.0, rgb, alpha);
    }

    /// A glow: discs fading out from the middle.
    fn glow(&mut self, c: [f32; 2], r: f64, rgb: u32, alpha: f32) {
        for (k, a) in [(1.0, 0.12), (0.7, 0.18), (0.45, 0.25)] {
            self.disc(c, r * k, rgb, alpha * a);
        }
    }

    /// A line between two screen points, `w` tiles wide.
    fn line(&mut self, a: [f32; 2], b: [f32; 2], w: f64, rgb: u32, alpha: f32) {
        let (dx, dy) = (b[0] - a[0], b[1] - a[1]);
        let len = (dx * dx + dy * dy).sqrt().max(1e-3);
        let h = (w * self.k() / 2.0) as f32;
        let (nx, ny) = (-dy / len * h, dx / len * h);
        self.quad([[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]], rgb, alpha);
    }

    /// A ring round `c` from `r0` to `r1` tiles out.
    fn ring(&mut self, c: [f32; 2], r0: f64, r1: f64, rgb: u32, alpha: f32) {
        const N: usize = 40;
        for i in 0..N {
            let (a0, a1) = (i as f64 * TAU / N as f64, (i + 1) as f64 * TAU / N as f64);
            let q = [self.off(c, r0 * a0.cos(), r0 * a0.sin(), 0.0), self.off(c, r1 * a0.cos(), r1 * a0.sin(), 0.0), self.off(c, r1 * a1.cos(), r1 * a1.sin(), 0.0), self.off(c, r0 * a1.cos(), r0 * a1.sin(), 0.0)];
            self.quad(q, rgb, alpha);
        }
    }

    /// A four-pointed star of light, `r` tiles long.
    fn spark(&mut self, c: [f32; 2], r: f64, rot: f64, rgb: u32, alpha: f32) {
        let pts: Vec<(f64, f64)> = (0..8).map(|i| {
            let rr = if i % 2 == 0 { r } else { r * 0.22 };
            let a = i as f64 * PI / 4.0;
            (rr * a.cos(), rr * a.sin())
        }).collect();
        self.shape(c, &pts, rot, rgb, alpha);
    }

    /// The screen's direction of a heading on the ground, from (x, y).
    fn dir(&self, x: f64, y: f64, z: f64, heading: f64) -> f64 {
        let a = self.at(x, y, z);
        let b = self.at(x + heading.cos(), y + heading.sin(), z);
        ((b[1] - a[1]) as f64).atan2((b[0] - a[0]) as f64)
    }
}

fn air(sky: &mut Sky, l: &BetweenLook, now: i32) {
    let t = l.t(now);
    let el = (now - l.start) as f64;
    match l.kind {
        // the tornado touching down: three strands of gold wind winding up round its white-hot
        // heart, flung open and fading as it bursts
        Kind::Solar => {
            let fade = if t < 0.3 { 1.0 } else { (1.0 - (t - 0.3) / 0.7).powf(1.3) as f32 };
            let open = ease((t - 0.15) / 0.55);
            let spin = el * 0.013;
            let height = 2.8 * (1.0 - 0.55 * open);
            // each strand twice: a deep gold edge under it, then its light
            for pass in 0..2 {
                for s in 0..3 {
                    let base = spin + s as f64 * TAU / 3.0;
                    let n = 22;
                    let mut prev: Option<[f32; 2]> = None;
                    for i in 0..=n {
                        let h = i as f64 / n as f64;
                        let rad = (0.22 + 0.78 * h) * (0.5 + l.r * 0.6 * open);
                        let a = base + h * 4.2;
                        let p = sky.at(l.x + rad * a.cos(), l.y + rad * a.sin(), l.z + h * height);
                        if let Some(q) = prev {
                            let w = 0.24 * (1.0 - 0.45 * h);
                            if pass == 0 {
                                sky.line(q, p, w + 0.08, GOLD_DEEP, 0.55 * (1.0 - 0.5 * h as f32) * fade);
                            } else {
                                let c = if h < 0.3 { SUN } else if h < 0.7 { GOLD_HI } else { GOLD };
                                sky.line(q, p, w, c, (1.0 - 0.45 * h as f32) * fade);
                            }
                        }
                        prev = Some(p);
                    }
                }
            }
            let c = sky.at(l.x, l.y, l.z + 0.5);
            sky.glow(c, 1.5 * (1.0 - t), SUN, fade);
            sky.spark(c, 1.1 * (1.0 - t), el * 0.004, 0xFFFFFF, fade);
        }
        // the trap tumbling through the air, its rim catching the light
        Kind::Flight => {
            if now >= l.start + l.ms {
                return;
            }
            let (x, y, z) = arc(l.from, (l.x, l.y), t, TRAP_PEAK);
            let c = sky.at(x, y, l.z + z);
            let tumble = (el * 0.012).cos().abs().max(0.3);
            trap_in_air(sky, c, 0.34, el * 0.02, tumble);
        }
        // the veil rising round the circle: a curtain of her light, rippling, its top edge bright
        Kind::Veil => {
            let rise = ease(t / 0.35);
            let fade = (1.0 - ((t - 0.55).max(0.0) / 0.45)) as f32;
            let h = 1.8 * rise;
            let n = 40;
            for i in 0..n {
                let (a0, a1) = (i as f64 * TAU / n as f64, (i + 1) as f64 * TAU / n as f64);
                let wave = |a: f64| 0.14 * (a * 5.0 + el * 0.006).sin();
                let (p0, p1) = ((l.x + l.r * a0.cos(), l.y + l.r * a0.sin()), (l.x + l.r * a1.cos(), l.y + l.r * a1.sin()));
                let (h0, h1) = (h * (1.0 + wave(a0)), h * (1.0 + wave(a1)));
                let shimmer = 0.5 + 0.5 * (a0 * 3.0 + el * 0.008).sin();
                let c = mix(VIOLET, MAGENTA, shimmer);
                let (b0, b1) = (sky.at(p0.0, p0.1, l.z), sky.at(p1.0, p1.1, l.z));
                let (m0, m1) = (sky.at(p0.0, p0.1, l.z + h0 * 0.55), sky.at(p1.0, p1.1, l.z + h1 * 0.55));
                let (t0, t1) = (sky.at(p0.0, p0.1, l.z + h0), sky.at(p1.0, p1.1, l.z + h1));
                sky.quad([b0, b1, m1, m0], c, 0.26 * fade);
                sky.quad([m0, m1, t1, t0], c, 0.11 * fade);
                sky.line(t0, t1, 0.05, MAGENTA_HI, 0.65 * fade);
                sky.line(b0, b1, 0.06, VIOLET_HI, 0.6 * fade);
                // threads of her light running up it
                if i % 4 == 0 {
                    sky.line(b0, t0, 0.03, VIOLET_HI, 0.35 * fade);
                }
            }
        }
        // the rift standing in the air over where the Cloak's wearer comes through
        Kind::Step => {
            let open = opening(t, 0.2, 0.42, 0.25);
            if open <= 0.01 {
                return;
            }
            let c = sky.at(l.x, l.y, l.z + 1.1);
            rift_in_air(sky, c, 1.2 * (0.55 + 0.45 * open), 0.42 * open, open as f32, l.seed, now);
        }
        // Aurel's three swords rising from the crest, fanned, then turning and flying
        Kind::Crest => {
            let up = ease(t / 0.35);
            let turn = ease((t - 0.3) / 0.25);
            let fly = ((t - 0.55) / 0.45).clamp(0.0, 1.0);
            if fly >= 1.0 {
                return;
            }
            let fade = (1.0 - fly * fly) as f32 * (0.25 + 0.75 * up as f32);
            let dir = sky.dir(l.x, l.y, l.z, l.heading);
            let k = sky.k() as f32;
            let base = sky.at(l.x, l.y, l.z + 1.1 + 0.9 * up);
            for s in [-1.0f64, 0.0, 1.0] {
                let rot0 = -PI / 2.0 + s * 0.3;
                let mut d = dir - rot0;
                while d > PI {
                    d -= TAU;
                }
                while d < -PI {
                    d += TAU;
                }
                let rot = rot0 + d * turn;
                // fanned side by side across the way they point, the middle one ahead
                let lead = (1.0 - s.abs()) * 0.22 * up;
                let spread = s * 0.5 * up;
                let go = fly * 2.6;
                let (ox, oy) = (-rot.sin() * spread + rot.cos() * lead + dir.cos() * go, rot.cos() * spread + rot.sin() * lead + dir.sin() * go);
                let c = [base[0] + ox as f32 * k, base[1] + oy as f32 * k];
                sky.glow(c, 0.7, GOLD_HI, fade);
                sword(sky, c, rot, 1.05, fade);
            }
        }
        // her veil turning round the decoy, a glint where her bolts leave it
        Kind::Cast => {
            let fade = (1.0 - t) as f32;
            let c = sky.at(l.x, l.y, l.z + 0.6);
            for i in 0..3 {
                let a0 = el * 0.012 + i as f64 * TAU / 3.0;
                let mut prev: Option<[f32; 2]> = None;
                for s in 0..=8 {
                    let a = a0 + s as f64 * 0.16;
                    let p = sky.off(c, 0.62 * a.cos(), 0.36 * a.sin(), 0.0);
                    if let Some(q) = prev {
                        sky.line(q, p, 0.09 * (1.0 - s as f64 / 12.0), if i == 1 { VIOLET_HI } else { MAGENTA }, fade);
                    }
                    prev = Some(p);
                }
            }
            let dir = sky.dir(l.x, l.y, l.z, l.heading);
            let g = sky.off(c, 0.35 * dir.cos(), 0.35 * dir.sin(), 0.0);
            sky.glow(g, 0.6 * (1.0 - 0.5 * t), MAGENTA, fade);
            sky.spark(g, 0.5 * (1.0 - 0.6 * t), el * 0.006, MAGENTA_HI, fade);
            sky.spark(g, 0.22 * (1.0 - 0.6 * t), el * 0.006 + PI / 4.0, 0xFFFFFF, fade);
        }
        // the void in Kheperu: a dark heart pulsing ever quicker, the eclipse's light splitting
        // out of it in more and more cracks, white-hot as it gives
        Kind::Swell => {
            let fade_in = ease(t / 0.15) as f32;
            let beat = 0.5 + 0.5 * (TAU * swell_phase(el) * 1.6).sin();
            let heart = l.z + l.tall * HEART;
            let c = sky.at(l.x, l.y, heart);
            let body = l.tall * 0.5;
            // clouds of his mist spiralling in to him
            let ph = swell_phase(el);
            for i in 0..18u64 {
                let f = (ph * 0.8 + hash(l.seed, 600 + i)).fract();
                let a = hash(l.seed, 620 + i) * TAU + f * 1.2;
                let d = l.r * 1.3 * (1.0 - f);
                let z = heart + l.tall * HEART * (hash(l.seed, 640 + i) * 1.2 - 0.7) * (1.0 - f);
                let p = sky.at(l.x + d * a.cos(), l.y + d * a.sin(), z);
                let c = [MIST, MIST_LIGHT, MIST_DEEP][i as usize % 3];
                sky.glow(p, 0.6 + 1.0 * (1.0 - f), c, fade_in * (4.0 * f * (1.0 - f)) as f32);
            }
            sky.glow(c, body * (0.7 + 0.2 * beat + 0.3 * t), MIST_LIGHT, fade_in * (0.55 + 0.45 * beat as f32));
            sky.disc(c, body * 0.16 * (1.0 + 0.3 * beat), VOID_DEEP, 0.7 * fade_in);
            let cracks = 3 + (17.0 * t) as u64;
            for k in 0..cracks {
                let grow = ease((t - k as f64 / 20.0) / 0.12);
                let a = hash(l.seed, 200 + k) * TAU;
                let len = body * (0.45 + 0.5 * hash(l.seed, 220 + k)) * grow;
                let flick = (0.75 + 0.25 * (el * 0.03 + k as f64 * 2.1).sin()) as f32;
                let mut prev = c;
                for st in 1..=4u64 {
                    let f = st as f64 / 4.0;
                    let b = a + (hash(l.seed, 240 + k * 8 + st) - 0.5) * 0.7 * (1.0 - 0.5 * f);
                    let p = sky.off(c, len * f * b.cos(), len * f * b.sin(), 0.0);
                    let w = 0.2 * (1.15 - 0.7 * f);
                    sky.line(prev, p, w * 2.2, MAGENTA, 0.35 * flick * fade_in);
                    sky.line(prev, p, w, MAGENTA_HI, 0.9 * flick * fade_in);
                    sky.line(prev, p, w * 0.4, 0xFFFFFF, fade_in);
                    prev = p;
                }
            }
            let hot = ease((t - 0.72) / 0.28);
            if hot > 0.0 {
                sky.glow(c, body * 0.9 * hot, MAGENTA_HI, hot as f32);
                sky.spark(c, body * 0.55 * hot, el * 0.004, 0xFFFFFF, hot as f32);
            }
        }
        // the pop: a flash of the eclipse's light, rays from his heart, a shell of the void
        // swelling out and thinning with its pink rim, the afterglow
        Kind::Pop => {
            let c = sky.at(l.x, l.y, l.z + l.tall * HEART);
            let flash = (1.0 - el / 450.0).max(0.0);
            if flash > 0.0 {
                sky.glow(c, l.tall * (0.6 + 0.6 * (1.0 - flash)), MAGENTA_HI, flash as f32);
                sky.glow(c, l.tall * 0.35, 0xFFFFFF, flash as f32);
                sky.spark(c, l.tall * 0.6 * flash, 0.0, 0xFFFFFF, flash as f32);
            }
            let ray = (1.0 - el / 520.0).max(0.0) as f32;
            if ray > 0.0 {
                let reach = l.r * 1.3 * ease(el / 220.0);
                for i in 0..16u64 {
                    let a = i as f64 * TAU / 16.0 + (hash(l.seed, 400 + i) - 0.5) * 0.3;
                    let long = reach * (0.55 + 0.45 * hash(l.seed, 420 + i));
                    let w = 0.35 * (0.6 + 0.4 * hash(l.seed, 440 + i));
                    let (s, co) = a.sin_cos();
                    let tri = [sky.off(c, -w * s, w * co, 0.0), sky.off(c, long * co, long * s, 0.0), sky.off(c, w * s, -w * co, 0.0)];
                    sky.tri(tri, if i % 2 == 0 { MAGENTA_HI } else { MIST_HI }, 0.8 * ray);
                }
            }
            let shell = el / 700.0;
            if shell < 1.0 {
                let rs = l.r * 0.85 * ease(shell);
                let a = (1.0 - shell) as f32;
                sky.ring(c, rs * 0.72, rs, VOID_DEEP, 0.4 * a);
                sky.ring(c, rs - 0.5, rs, MAGENTA, 0.5 * a);
                sky.ring(c, rs - 0.2, rs, MAGENTA_HI, a);
            }
            sky.glow(c, l.tall * 0.35, MIST_LIGHT, (1.0 - t).powi(2) as f32);
            // his mist thrown out at every height, slowing, hanging and thinning
            let fade = (1.0 - t).powf(1.2) as f32 * ease(el / 120.0) as f32;
            let spread = ease(el / 1400.0);
            for i in 0..34u64 {
                let a = hash(l.seed, 500 + i) * TAU;
                let d = l.r * (0.15 + 0.75 * hash(l.seed, 520 + i)) * spread;
                let z = l.z + l.tall * HEART * (0.1 + 1.5 * hash(l.seed, 540 + i));
                let p = sky.at(l.x + d * a.cos(), l.y + d * a.sin(), z);
                let size = (0.9 + 1.1 * hash(l.seed, 560 + i)) * (0.6 + 0.8 * spread);
                sky.glow(p, size, [MIST_DEEP, MIST, MIST_LIGHT, MIST][i as usize % 4], 0.9 * fade);
            }
        }
        // the muzzle glowing hotter as its user braces, flaring as it goes off
        Kind::Forge => {
            let lead = l.lead as f64;
            let c = sky.at(l.x + 0.55 * l.heading.cos(), l.y + 0.55 * l.heading.sin(), l.z + 0.45);
            if el < lead {
                let h = ease(el / lead.max(1.0));
                sky.glow(c, 0.4 + 0.5 * h, EMBER, h as f32);
                sky.disc(c, 0.08 + 0.08 * h, EMBER_HI, h as f32);
            } else {
                let flash = (1.0 - (el - lead) / 260.0).max(0.0);
                if flash > 0.0 {
                    sky.glow(c, 1.6 * flash, EMBER, flash as f32);
                    let rot = sky.dir(l.x, l.y, l.z, l.heading);
                    sky.spark(c, flash, rot, 0xFFFFFF, flash as f32);
                }
            }
        }
        // the heart rising over its user's head, beating, fading as it goes
        Kind::Heart => {
            if el < HEART_SHOWN {
                let u = el / HEART_SHOWN;
                let fade = (ease(u / 0.12) * (1.0 - ((u - 0.65).max(0.0) / 0.35))) as f32;
                let size = 0.44 * (0.75 + 0.25 * ease(u / 0.2)) * (1.0 + 0.16 * beat(el));
                // above the conditions' icons over its user's head (the heart's own among them)
                let c = sky.at(l.x, l.y, l.z + l.tall + 1.15 + 0.3 * u);
                sky.glow(c, size * 2.4, HEART_RED, fade);
                heart(sky, c, size * 1.16, HEART_DEEP, fade);
                heart(sky, c, size, HEART_RED, fade);
                let shine = sky.off(c, -size * 0.24, -size * 0.12, 0.0);
                sky.disc(shine, size * 0.1, HEART_HI, 0.85 * fade);
            }
        }
        // the essence over its user's head: a violet orb, two gold rings round it wobbling wildly
        // and settling still, a flash as it's held, then fading
        Kind::Stable => {
            let fade = (ease(t / 0.1) * (1.0 - ((t - 0.75).max(0.0) / 0.25))) as f32;
            let settle = ease((el - 200.0) / (STABLE_HELD as f64 - 200.0));
            let c = sky.at(l.x, l.y, l.z + l.tall + 0.8);
            sky.glow(c, 1.05, KA, fade);
            sky.disc(c, 0.27, KA_DEEP, fade);
            sky.disc(c, 0.21, KA, fade);
            let shine = sky.off(c, -0.07, -0.07, 0.0);
            sky.disc(shine, 0.08, KA_HI, fade);
            let wild = 1.0 - settle;
            for k in 0..2 {
                let side = if k == 0 { 1.0 } else { -1.0 };
                let rot = side * 0.45 + wild * 0.9 * (el * 0.011 + k as f64 * 2.1).sin();
                let squash = 0.32 + wild * 0.3 * (el * 0.017 + k as f64).cos();
                let glint = el * 0.004 * side;
                const N: usize = 28;
                for i in 0..N {
                    let (a0, a1) = (i as f64 * TAU / N as f64, (i + 1) as f64 * TAU / N as f64);
                    let p0 = sky.off(c, 0.5 * a0.cos(), 0.5 * squash * a0.sin(), rot);
                    let p1 = sky.off(c, 0.5 * a1.cos(), 0.5 * squash * a1.sin(), rot);
                    let lit = 0.5 + 0.5 * (a0 + glint).cos();
                    sky.line(p0, p1, 0.06, mix(GOLD, GOLD_HI, lit), fade);
                }
            }
            let flash = (1.0 - ((el - STABLE_HELD as f64) / 260.0).abs()).max(0.0);
            if flash > 0.0 {
                sky.glow(c, 1.2, KA_HI, flash as f32);
                sky.spark(c, 0.9 * flash, 0.3, 0xFFFFFF, flash as f32);
            }
        }
        Kind::Lightning | Kind::Rift => {}
    }
}

/// A heart `size` tiles across round `c`, upright on the screen.
fn heart(sky: &mut Sky, c: [f32; 2], size: f64, rgb: u32, alpha: f32) {
    let pts: Vec<(f64, f64)> = (0..28).map(|i| {
        let t = i as f64 * TAU / 28.0;
        let x = 16.0 * t.sin().powi(3);
        let y = 13.0 * t.cos() - 5.0 * (2.0 * t).cos() - 2.0 * (3.0 * t).cos() - (4.0 * t).cos();
        (x / 32.0 * size, -y / 32.0 * size)
    }).collect();
    sky.shape(c, &pts, 0.0, rgb, alpha);
}

/// The Trinity Trap in the air round `c`, `rad` tiles across, turning by `spin` and seen edge-on
/// as `tumble` falls toward 0: its gold toothed rim, the night plate, the triple spiral, a white
/// star in the middle.
fn trap_in_air(sky: &mut Sky, c: [f32; 2], rad: f64, spin: f64, tumble: f64) {
    let ring = |r: f64, n: usize| -> Vec<(f64, f64)> {
        (0..n).map(|i| {
            let a = spin + i as f64 * TAU / n as f64;
            (r * a.cos(), r * a.sin() * tumble)
        }).collect()
    };
    sky.glow(c, rad * 2.2, GOLD_HI, 0.8);
    for i in 0..12 {
        let a = spin + i as f64 * TAU / 12.0;
        let p = |r: f64, a: f64| (r * a.cos(), r * a.sin() * tumble);
        let (b0, tip, b1) = (p(rad * 0.92, a - 0.16), p(rad * 1.26, a), p(rad * 0.92, a + 0.16));
        sky.tri([sky.off(c, b0.0, b0.1, 0.0), sky.off(c, tip.0, tip.1, 0.0), sky.off(c, b1.0, b1.1, 0.0)], GOLD, 1.0);
    }
    sky.shape(c, &ring(rad, 20), 0.0, GOLD_DEEP, 1.0);
    sky.shape(c, &ring(rad * 0.9, 20), 0.0, GOLD, 1.0);
    sky.shape(c, &ring(rad * 0.76, 20), 0.0, NIGHT, 1.0);
    for (k, colour) in [GOLD_HI, VIOLET_HI, MAGENTA].into_iter().enumerate() {
        let base = spin + k as f64 * TAU / 3.0;
        let mut prev: Option<[f32; 2]> = None;
        for s in 0..7 {
            let u = s as f64 / 6.0;
            let (rr, a) = (rad * (0.08 + 0.6 * u), base + u * 2.4);
            let p = sky.off(c, rr * a.cos(), rr * a.sin() * tumble, 0.0);
            if let Some(q) = prev {
                sky.line(q, p, 0.07 * (1.0 - 0.4 * u), colour, 1.0);
            }
            prev = Some(p);
        }
    }
    sky.spark(c, rad * 0.4, spin * 0.5, 0xFFFFFF, 1.0);
}

/// The rift standing in the air round `c`: `half_h` tiles up and down, `half_w` across.
#[allow(clippy::too_many_arguments)]
fn rift_in_air(sky: &mut Sky, c: [f32; 2], half_h: f64, half_w: f64, open: f32, seed: u64, now: i32) {
    let almond = |sky: &mut Sky, hh: f64, hw: f64, rgb: u32, alpha: f32| {
        const N: usize = 18;
        let pts: Vec<(f64, f64)> = (0..2 * N)
            .map(|i| {
                let (u, side) = if i < N { (-1.0 + 2.0 * i as f64 / N as f64, 1.0) } else { (1.0 - 2.0 * (i - N) as f64 / N as f64, -1.0) };
                // a little bow to it, as a tear is never straight
                let bow = 0.12 * hw * (u * PI).sin();
                (side * hw * (1.0 - u * u).max(0.0).powf(0.7) + bow, u * hh)
            })
            .collect();
        sky.shape(c, &pts, 0.0, rgb, alpha);
    };
    sky.glow(c, half_h * 1.1, MAGENTA, 0.8 * open);
    almond(sky, half_h * 1.1, half_w * 1.8 + 0.08, MAGENTA, 0.3 * open);
    almond(sky, half_h * 1.03, half_w + 0.08, RIFT_HI, 0.95 * open);
    almond(sky, half_h, half_w, NIGHT_DEEP, open);
    almond(sky, half_h * 0.8, half_w * 0.55, NIGHT, open);
    for i in 0..12u64 {
        let v = hash(seed, 80 + i) * 1.6 - 0.8;
        let u = (hash(seed, 100 + i) * 2.0 - 1.0) * half_w * 0.7 * (1.0 - v * v).max(0.0).powf(0.7);
        let twinkle = 0.5 + 0.5 * ((now as f64) * 0.009 + i as f64 * 1.9).sin();
        let colour = [0xFFFFFF, RIFT_HI, GOLD_HI, VIOLET_HI][i as usize % 4];
        let p = sky.off(c, u, v * half_h, 0.0);
        sky.spark(p, 0.06 + 0.06 * twinkle, 0.0, colour, open * (0.5 + 0.5 * twinkle as f32));
    }
}

/// One of Aurel's swords round `c`, pointing along `rot` (on the screen), `len` tiles long: an
/// ivory blade with a sky fuller and a white edge, the gold crossguard swept like wings, its grip
/// and a sky gem in the pommel.
fn sword(sky: &mut Sky, c: [f32; 2], rot: f64, len: f64, alpha: f32) {
    let l = len;
    // the blade, its far edge in shade, the fuller down it
    sky.shape(c, &[(0.62 * l, 0.0), (0.12 * l, 0.075 * l), (-0.02 * l, 0.075 * l), (-0.02 * l, -0.075 * l), (0.12 * l, -0.075 * l)], rot, IVORY, alpha);
    sky.shape(c, &[(0.62 * l, 0.0), (0.12 * l, 0.075 * l), (-0.02 * l, 0.075 * l), (-0.02 * l, 0.0), (0.12 * l, 0.0)], rot, IVORY_SHADE, alpha);
    let (f0, f1) = (sky.off(c, 0.0, 0.0, rot), sky.off(c, 0.42 * l, 0.0, rot));
    sky.line(f0, f1, 0.03 * l, SKY, alpha);
    let (e0, e1) = (sky.off(c, 0.0, -0.06 * l, rot), sky.off(c, 0.5 * l, -0.012 * l, rot));
    sky.line(e0, e1, 0.022 * l, 0xFFFFFF, alpha);
    // the crossguard, swept forward like wings
    sky.shape(c, &[(-0.02 * l, 0.27 * l), (0.08 * l, 0.33 * l), (0.02 * l, 0.2 * l), (0.02 * l, -0.2 * l), (0.08 * l, -0.33 * l), (-0.02 * l, -0.27 * l), (-0.08 * l, 0.0)], rot, GOLD, alpha);
    let (g0, g1) = (sky.off(c, 0.0, 0.24 * l, rot), sky.off(c, 0.0, -0.24 * l, rot));
    sky.line(g0, g1, 0.03 * l, GOLD_HI, alpha);
    // the grip and the pommel
    let (h0, h1) = (sky.off(c, -0.06 * l, 0.0, rot), sky.off(c, -0.24 * l, 0.0, rot));
    sky.line(h0, h1, 0.07 * l, GOLD_DEEP, alpha);
    let pommel = sky.off(c, -0.28 * l, 0.0, rot);
    sky.disc(pommel, 0.055 * l, SKY_DEEP, alpha);
    sky.disc(pommel, 0.03 * l, SKY, alpha);
}

impl Particles {
    /// `--effect 304` to `317` (tests): each look on us or a few tiles to the right of us; 305
    /// plays the Trinity Trap's whole throw, timed as the server's `TrinityTrap` has it, 309
    /// Kheperu's whole end, the swell and the pop, at his size, 313 to 315 a wall of three squares
    /// rising to our right, struck, and broken (315: falling with its time up), and 316 both ka
    /// stepping out beside us and going back.
    pub(super) fn test_between(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        // the height and floor we stand at, as `relic` notes them for the looks it hands here (on
        // stacked floors, the Nexus's, the looks would lie at another height)
        let z = world.my_z();
        self.here = (z, world.levels.as_ref().map_or(0, |l| ((z + 0.01) / l.height).floor().max(0.0) as u8));
        let (mx, my) = (me.x as f32, me.y as f32);
        let fx = |at: (f32, f32), r: f32, look: u8, color: u32, duration: i32, object_type: u16| ShowEffect {
            effect_type: 41,
            target_object_id: me.id,
            pos1: bsk_proto::WorldPos { x: at.0, y: at.1 },
            pos2: bsk_proto::WorldPos { x: r, y: look as f32 },
            color,
            duration,
            object_type,
            source_id: Some(me.id),
        };
        let there = (mx + 3.5, my);
        match which {
            look::SOLAR => self.between_look(&fx(there, 3.0, look::SOLAR, 0xFFFFD24A, 0, 0), look::SOLAR, world, now),
            look::TRINITY => {
                self.between_look(&fx(there, 3.5, look::TRINITY, 0xFFFFD24A, 1000, TRAP_FLIGHT), look::TRINITY, world, now);
                self.delayed.push((now + 1300, fx(there, 3.5, look::TRINITY, 0xFFFFD24A, 0, TRAP_LIGHTNING)));
                self.delayed.push((now + 1300, fx((there.0 + 1.5, there.1 + 1.0), 1.0, look::TRINITY, 0xFFFFD24A, 0, TRAP_BOLT)));
                self.delayed.push((now + 1900, fx(there, 3.5, look::TRINITY, 0xFFB040FF, 0, TRAP_VEIL)));
                self.delayed.push((now + 2500, fx(there, 4.0, look::TRINITY, 0xFF6A40C0, 0, TRAP_RIFT)));
            }
            look::RIFT_STEP => self.between_look(&fx((mx, my), 3.0, look::RIFT_STEP, 0xFFFFD24A, 0, 0), look::RIFT_STEP, world, now),
            look::DAWN_CREST => self.between_look(&fx((mx, my), 7.5, look::DAWN_CREST, 0xFFFFD24A, 0, 0), look::DAWN_CREST, world, now),
            look::VOID_SWELL => {
                self.between_look(&fx((mx, my), 6.0, look::VOID_SWELL, 0xFFB040FF, 2600, 32), look::VOID_SWELL, world, now);
                self.delayed.push((now + 2600, fx((mx, my), 10.0, look::VOID_POP, 0xFFFF5AD0, 2600, 32)));
            }
            look::VOID_POP => self.between_look(&fx((mx, my), 10.0, look::VOID_POP, 0xFFFF5AD0, 2600, 32), look::VOID_POP, world, now),
            look::VEIL_CAST => self.between_look(&fx(there, 1.0, look::VEIL_CAST, 0xFFB040FF, 0, 180), look::VEIL_CAST, world, now),
            look::FORGE_CONE => self.between_look(&fx((mx, my), 9.9, look::FORGE_CONE, 0xFFFF8A2A, 500, 0), look::FORGE_CONE, world, now),
            look::WEIGHING_HEART => self.between_look(&fx((mx, my), 3.0, look::WEIGHING_HEART, 0xFFE0343A, 6000, 0), look::WEIGHING_HEART, world, now),
            look::WALL_RISE..=look::WALL_GONE => {
                let squares = [(mx + 2.0, my - 1.0), (mx + 2.0, my), (mx + 2.0, my + 1.0)];
                for s in squares {
                    self.between_look(&fx(s, 0.5, look::WALL_RISE, 0xFF2AB8A8, 0, 0), look::WALL_RISE, world, now);
                }
                self.delayed.push((now + 800, fx(squares[1], 0.5, look::WALL_STRUCK, 0xFF2AB8A8, 0, 60)));
                self.delayed.push((now + 1300, fx(squares[0], 0.5, look::WALL_STRUCK, 0xFF2AB8A8, 0, 20)));
                for s in squares {
                    self.delayed.push((now + 2000, fx(s, 0.5, look::WALL_GONE, 0xFF2AB8A8, 0, u16::from(which != look::WALL_GONE))));
                }
            }
            look::KA_STEP => {
                for side in [-1.0, 1.0] {
                    let at = (mx, my + side * 0.95);
                    self.between_look(&fx(at, 1.0, look::KA_STEP, 0xFFB48CFF, 0, 1), look::KA_STEP, world, now);
                    self.delayed.push((now + 1800, fx(at, 1.0, look::KA_STEP, 0xFFB48CFF, 0, 0)));
                }
            }
            look::ANVIL_STABLE => self.between_look(&fx((mx, my), 2.0, look::ANVIL_STABLE, 0xFFB48CFF, 0, 0), look::ANVIL_STABLE, world, now),
            _ => {}
        }
    }
}
