//! The realm's signature items at work (the server's `Player.Realmforged.cs` `RealmFx` and
//! `Realmforge.cs`): `ShowEffect` 41 looks 81 to 103 (`relic::look::CUBES` to `LOOT`) and 127 to 129 (`CURE` to `TITAN`), each power's
//! own. pos1 is where it happens, pos2.x its radius, `duration` how long it lasts (or how long it
//! takes to fly), the target the object it stays on or flies to and `object_type` which part of the
//! power it is (each look's comment says).
//!
//! A look is particles and a `RealmLook`: what's drawn on the ground under it (`draw_realm_ground`,
//! with the other marks) and what stands or flies over it (`draw_realm_air`, after the particles):
//! cubes, eyes, crystals, a ghostly gunner, coins, skulls, dragon scales, bees, stars, a moon,
//! mushrooms, snowflakes and the forge's runes, drawn as shapes so they stay sharp at any zoom.

use super::relic::{hash, look, mix, DecalKind, Pen, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use std::f64::consts::{PI, TAU};

/// The most looks kept at once.
const MAX_LOOKS: usize = 96;

/// What a `RealmLook` draws.
#[derive(Clone, Copy, Debug, PartialEq)]
pub(super) enum Kind {
    /// Cubic Split: a cube flying from where an enemy burst to the one it strikes.
    CubeFly,
    /// Tesseract: a turning four-dimensional cube closing round an enemy.
    Tesseract,
    /// Five Eyes: an eye opening over the player a blow was turned from.
    EyeOpen,
    /// All-Seeing: a great eye opening on the ground round the Ascendant, another over them.
    AllSeeing,
    /// Crystal Guard: `n` crystals circling their Blademaster.
    Guard,
    /// A Realmforged field (`n` its style: 1 Crystal Wall, 2 Shell Ward, 3 Shield Generator).
    Field,
    /// Haunted Wake: the cannonball's way, haunted (`heading`, `r` long).
    Haunt,
    /// Ghost Crew: the spectral gunner, aiming along `heading`.
    Gunner,
    /// Riddle of the Sands: the riddle's glyphs whirling round the Monk.
    Glyphs,
    /// Sleight of Hand: a stolen coin flipping from the enemy to its thief.
    CoinFly,
    /// Tide Pull: the pool's whirl drawing in.
    TidePull,
    /// Bone Toll: a skull flying from the fallen to its Father.
    SkullFly,
    /// Skullbrand: the brand burnt into the ground where the ward broke.
    Brand,
    /// A Skullbrand's curse: a burning skull over the enemy.
    Curse,
    /// Garnet and Jade's jade: rings of jade binding the enemy.
    JadeBind,
    /// Scales: `n` dragon scales circling the Samurai.
    Scales,
    /// Dragon's Breath: dragonfire on the enemy.
    Breath,
    /// Overclock: the turret running red-hot, lightning round it.
    Overclock,
    /// Swarm: `n` bees round where the Monk landed.
    Hive,
    /// A bee darting at an enemy.
    BeeFly,
    /// Royal Jelly: honeycomb lit under a player.
    Jelly,
    /// Starfall: a star falling out of the sky onto the spot.
    Star,
    /// Long Night: the night round the Vaelith, a crescent moon over her.
    Night,
    /// Sporelings: a mushroom risen where an enemy fell.
    Shroom,
    /// A sporeling's lash at an enemy.
    Lash,
    /// Blighted Bond: `n` stacks of blight on an enemy.
    Blight,
    /// Barrow Chill: frost locking round an Inspired player.
    Chill,
    /// Frozen Refrain: the ice ringing out from the Bard.
    Refrain,
    /// The Realmforge at work (`n` the action, `heading` the rank).
    Forge,
    /// An event's materials flying from its boss to a player.
    Loot,
    /// Side Effects: an enemy going through one (`n` which: slowed, exposed, cursed).
    Ailment,
    /// Bedside Manner: the pool of cure where the flask broke.
    Pool,
    /// The Jack-o'-Lantern Trap set, grinning till it springs.
    Lantern,
    /// Trick: its face lighting up across the ground before it bursts again.
    Grin,
    /// Treat: `n` sweets flying to a player.
    Sweet,
    /// Atomic Breath: the plates over the Knight lighting one by one.
    Plates,
    /// Its beam, from its Knight along `heading`.
    Beam,
    /// Aftershock: the ground breaking out to `r` (`n` which shock).
    Shock,
}

/// One look as it's drawn.
#[derive(Clone, Copy, Debug)]
pub(super) struct RealmLook {
    kind: Kind,
    start: i32,
    ms: i32,
    /// Where it is (the object it stays on, while that's there).
    x: f64,
    y: f64,
    /// Where it flies to (the object it flies to, while that's there).
    to: (f64, f64),
    follow: Option<i32>,
    target: Option<i32>,
    r: f64,
    color: u32,
    n: u8,
    heading: f64,
    z: f64,
    level: u8,
    seed: u64,
    dim: f32,
    /// When it next gives off particles.
    next: i32,
}

impl RealmLook {
    fn t(&self, now: i32) -> f64 {
        ((now - self.start) as f64 / self.ms.max(1) as f64).clamp(0.0, 1.0)
    }

    fn until(&self) -> i32 {
        self.start + self.ms + tail(self.kind)
    }
}

/// How long a look is still drawn after its time (fading or landing).
fn tail(kind: Kind) -> i32 {
    match kind {
        Kind::Field | Kind::Guard | Kind::Scales | Kind::Night | Kind::Shroom | Kind::Hive => 350,
        Kind::Pool | Kind::Shock => 400,
        Kind::Ailment | Kind::Plates => 200,
        Kind::Tesseract | Kind::AllSeeing | Kind::Brand | Kind::Refrain | Kind::Forge => 250,
        _ => 0,
    }
}

/// How often a look gives off particles while it lasts, ms (0: never).
fn period(kind: Kind) -> i32 {
    match kind {
        Kind::Haunt | Kind::Breath | Kind::Grin => 70,
        Kind::Plates | Kind::Beam => 30,
        Kind::Ailment | Kind::Lantern => 130,
        Kind::Pool => 90,
        Kind::Sweet => 25,
        Kind::Overclock | Kind::Curse => 90,
        Kind::Field | Kind::Night | Kind::Blight | Kind::Shroom | Kind::Hive => 140,
        Kind::Glyphs | Kind::Jelly | Kind::Chill | Kind::JadeBind => 120,
        Kind::CubeFly | Kind::CoinFly | Kind::SkullFly | Kind::BeeFly | Kind::Star | Kind::Loot => 25,
        _ => 0,
    }
}

fn ease(t: f64) -> f64 {
    let t = t.clamp(0.0, 1.0);
    1.0 - (1.0 - t).powi(3)
}

/// In over `fade_in` of t, out over the last `fade_out`.
fn envelope(t: f64, fade_in: f64, fade_out: f64) -> f32 {
    let a = if fade_in > 0.0 { (t / fade_in).min(1.0) } else { 1.0 };
    let b = if fade_out > 0.0 { ((1.0 - t) / fade_out).min(1.0) } else { 1.0 };
    (a * b).clamp(0.0, 1.0) as f32
}

// the powers' own colours beside the one the server sends
const WHITE: u32 = 0xFFFFFF;
const CUBE_FACES: [u32; 3] = [0xD8F4FF, 0x60C8FF, 0x2A70C8];
const TESS_EDGE: u32 = 0xE8C8FF;
const EYE_DARK: u32 = 0x2A0A48;
const CRYSTAL: [u32; 3] = [0xEAFBFF, 0x9FE8FF, 0x3C8CC0];
const SPECTRE_DARK: u32 = 0x10402E;
const SAND: [u32; 3] = [0xFFF0C4, 0xE8C068, 0xA0742C];
const GOLD: [u32; 3] = [0xFFF4B0, 0xFFD040, 0xB8860B];
const BONE: [u32; 3] = [0xFFFBEA, 0xE8E0C8, 0x8C7E62];
const BRAND: [u32; 3] = [0xFFD080, 0xFF4030, 0x6A0A08];
const JADE: [u32; 3] = [0xC8FFE0, 0x50E090, 0x146E42];
const SCALE: [u32; 3] = [0xFFC890, 0xE05030, 0x781A10];
const SENTRY: [u32; 3] = [0xE0FFFF, 0x60F0FF, 0x1A7890];
const HEAT: [u32; 3] = [0xFFF0A0, 0xFF8A30, 0xC02810];
const HONEY: [u32; 3] = [0xFFF4B0, 0xFFC830, 0xB07010];
const NIGHT: [u32; 3] = [0x0A0A28, 0x283070, 0xC8D0FF];
const SPORE: [u32; 3] = [0xE8FFB0, 0x9AD040, 0x4A6A14];
const SPORE_CAP: u32 = 0x8A4AB0;
const RIME: [u32; 3] = [0xFFFFFF, 0xB8E8FF, 0x5A9AD0];
const BREW: [u32; 3] = [0xE6FF9A, 0x96E250, 0x2E7A34];
const GLASS: [u32; 3] = [0xFFFFFF, 0xD0F0E8, 0x7AA8A8];
/// Side Effects, one after another: slowed, exposed, cursed.
const AILMENTS: [u32; 3] = [0x58D8C8, 0xFF7058, 0xB050F0];
const GOURD: [u32; 4] = [0xFFC060, 0xF28A20, 0xC05A10, 0x6A2C0A];
const CANDLE: [u32; 3] = [0xFFFBD0, 0xFFD040, 0xFF7A18];
const SWEETS: [u32; 5] = [0xFF5A8A, 0x60E0FF, 0xFFE050, 0x8AF060, 0xD080FF];
const ATOMIC: [u32; 4] = [0xFFFFFF, 0xC0F4FF, 0x5AC8FF, 0x1A58D0];
const EARTH: [u32; 3] = [0x8A7660, 0x5E4E40, 0x342A24];

impl Particles {
    /// Looks 81 to 103 and 127 to 129 (`relic` hands them here).
    pub(super) fn realm_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let r = (e.pos2.x as f64).clamp(0.0, 10.0);
        let color = e.color & 0xFF_FFFF;
        let ms = e.duration.clamp(0, 10_000);
        let kind = e.object_type;
        let id = e.target_object_id;
        let on = world.objects.get(&id).map(|o| (o.x, o.y));
        let source = e.source_id.and_then(|s| world.objects.get(&s)).map(|o| (o.x, o.y));
        match which {
            // Cubic Split. 0: an enemy burst into cubes at pos1, pos2.x the reach; 1: a cube flying
            // from pos1 to the target in `duration` ms, striking it
            look::CUBES => {
                if kind == 1 {
                    let to = on.unwrap_or((x + 1.5, y));
                    self.realm(Kind::CubeFly, now, ms.max(120), (x, y), to, None, Some(id), 0.0, color, 0, 0.0);
                } else {
                    self.cube_burst(x, y, r.max(1.0), now);
                }
            }
            // Tesseract. 0: the fold closing round the target over `duration`; 1: the fold struck
            look::TESSERACT => {
                if kind == 1 {
                    self.tesseract_strike(x, y, r.max(1.0), color, now);
                } else {
                    self.realm(Kind::Tesseract, now, ms.max(300), (x, y), (x, y), Some(id), None, r.max(0.8), color, 0, 0.0);
                    self.decal(DecalKind::Ring, x, y, 1.2, color, now, 400, None);
                }
            }
            // Five Eyes: an eye opens over pos1 (the shielded player) and its bolt flies to the
            // target in `duration`. All-Seeing (1): the great eye round the Ascendant, pos2.x across.
            look::EYE => {
                if kind == 1 {
                    self.realm(Kind::AllSeeing, now, ms.max(600), (x, y), (x, y), Some(id), None, r.max(2.0), color, 0, 0.0);
                    self.all_seeing(x, y, r.max(2.0), color, now);
                } else {
                    let to = on.unwrap_or((x + 2.0, y));
                    let fly = ms.max(150);
                    self.realm(Kind::EyeOpen, now, fly + 250, (x, y), to, None, Some(id), 0.4, color, 0, 0.0);
                    self.eye_bolt((x, y), id, to, fly, color);
                }
            }
            // Crystal Guard on the target: `object_type` the crystals left; 16 more when one broke
            look::GUARD => {
                let n = (kind % 16).min(8) as u8;
                let broke = kind >= 16;
                let (cx, cy) = on.unwrap_or((x, y));
                if broke {
                    self.crystal_shatter(cx, cy, 0.4, 1.0);
                } else {
                    self.debris(cx, cy, 14, &CRYSTAL, 90.0, 1.6, 4.0, 500, 0);
                    self.decal(DecalKind::Ring, cx, cy, 1.2, CRYSTAL[1], now, 350, None);
                }
                self.realms.retain(|l| !(l.kind == Kind::Guard && l.follow == Some(id)));
                if n > 0 {
                    self.realm(Kind::Guard, now, ms.max(300), (cx, cy), (cx, cy), Some(id), None, r.max(0.6), color, n, 0.0);
                }
            }
            // A Realmforged field (Forcefield.cs, its style in `object_type`, 16 more if it was
            // already up, 32 x its percent, which game.rs keeps): the target its anchor, pos2.x
            // across, for `duration`
            look::REALM_FIELD => {
                let style = (kind % 16).clamp(1, 3) as u8;
                let seen = (kind / 16) % 2 == 1;
                self.fields.retain(|f| f.0 != id);
                self.fields.push((id, now + ms + 500));
                let start = if seen { now - 600 } else { now };
                self.realm(Kind::Field, start, ms.max(600) + (now - start), (x, y), (x, y), Some(id), None, r.max(1.0), color, style, 0.0);
                if !seen {
                    self.field_rise(x, y, r.max(1.0), style, color, now);
                }
            }
            // Haunted Wake: from pos1, pos2.x tiles along `object_type` degrees, for `duration`
            look::HAUNT => {
                let heading = (kind as f64).to_radians();
                self.realm(Kind::Haunt, now, ms.max(500), (x, y), (x + heading.cos() * r, y + heading.sin() * r), None, None, r.max(1.0), color, 0, heading);
            }
            // Ghost Crew: the gunner rising at pos1, firing along `object_type` degrees after
            // `duration` ms
            look::GUNNER => {
                let heading = (kind as f64).to_radians();
                let fire = ms.clamp(100, 1500);
                self.realm(Kind::Gunner, now, fire + 650, (x, y), (x, y), None, None, 1.0, color, 0, heading);
                self.puffs(x, y, 10, &[color, SPECTRE_DARK, mix(color, WHITE, 0.5)], 220.0, 0.6, 1.0, 700, 0);
                self.gunner_fire(x, y, heading, color, fire);
            }
            // The Wraps. 0: Lion's Pounce, claws raking the enemy at pos1; 1: the riddle's glyphs
            // whirling round the Monk (the target) for `duration`
            look::SAND => {
                if kind == 1 {
                    self.realm(Kind::Glyphs, now, ms.max(600), (x, y), (x, y), Some(id), None, r.max(1.0), color, 0, 0.0);
                    self.debris(x, y, 18, &SAND, 90.0, 2.5, 5.0, 700, 0);
                } else {
                    self.claws(x, y, r.max(0.6), now);
                }
            }
            // The Twinblades. 0: Sleight of Hand, a coin flipped from pos1 to its thief (the
            // target) over `duration`; 1: Gilded Greed, the coins bursting from pos1
            look::COIN => {
                if kind == 1 {
                    self.coin_burst(x, y, r.max(1.0), now);
                } else {
                    let to = on.unwrap_or((x - 1.5, y));
                    self.realm(Kind::CoinFly, now, ms.max(200), (x, y), to, None, Some(id), 0.0, color, 0, 0.0);
                    self.add(Particle::new(x, y, 0.5, GOLD[0], 360.0, 140, Motion::Spark));
                    self.debris(x, y, 6, &GOLD, 70.0, 1.5, 3.0, 400, 0);
                }
            }
            // Tide Pull: the pool at pos1, pos2.x across, drawing in over `duration`
            look::TIDE_PULL => {
                self.realm(Kind::TidePull, now, ms.max(400), (x, y), (x, y), None, None, r.max(1.0), color, 0, 0.0);
                self.tide_pull(x, y, r.max(1.0), color, ms.max(400), now);
            }
            // The censer. 0: Bone Toll, a skull flying from pos1 to its Father (the target) over
            // `duration`; 1: Skullbrand, the brand at pos1 pos2.x across; 2: a curse on the target
            // for `duration`
            look::BONE => match kind {
                1 => {
                    self.realm(Kind::Brand, now, ms.max(600), (x, y), (x, y), None, None, r.max(1.0), color, 0, 0.0);
                    self.brand_burst(x, y, r.max(1.0), now);
                }
                2 => {
                    let (cx, cy) = on.unwrap_or((x, y));
                    self.realm(Kind::Curse, now, ms.max(500), (cx, cy), (cx, cy), Some(id), None, 0.5, color, 0, 0.0);
                }
                _ => {
                    let to = on.unwrap_or((x - 1.5, y));
                    self.realm(Kind::SkullFly, now, ms.max(250), (x, y), to, None, Some(id), 0.0, color, 0, 0.0);
                    self.puffs(x, y, 6, &BONE, 180.0, 0.5, 1.2, 600, 0);
                }
            },
            // Kageboshi. 0: a garnet star's strike at pos1; 1: jade binding the target for
            // `duration`; 2 + 4 x degrees: a jade echo setting off from pos1
            look::JADE => match kind % 4 {
                0 => self.garnet(x, y, now),
                1 => {
                    let (cx, cy) = on.unwrap_or((x, y));
                    self.realm(Kind::JadeBind, now, ms.clamp(400, 4000), (cx, cy), (cx, cy), Some(id), None, r.max(0.5), color, 0, 0.0);
                    self.debris(cx, cy, 12, &JADE, 80.0, 1.4, 3.0, 500, 0);
                }
                _ => {
                    let heading = ((kind / 4) as f64).to_radians();
                    self.jade_echo(x, y, heading);
                }
            },
            // Scales on the target: `object_type` scales, for `duration`
            look::SCALES => {
                let (cx, cy) = on.unwrap_or((x, y));
                let n = (kind as u8).clamp(1, 8);
                let had = self.realms.iter().find(|l| l.kind == Kind::Scales && l.follow == Some(id)).map_or(0, |l| l.n);
                self.realms.retain(|l| !(l.kind == Kind::Scales && l.follow == Some(id)));
                self.realm(Kind::Scales, now, ms.max(400), (cx, cy), (cx, cy), Some(id), None, r.max(0.5), color, n, 0.0);
                if n > had {
                    self.scale_lock(cx, cy, now);
                }
            }
            // Dragon's Breath on the target for `duration`
            look::BREATH => {
                let (cx, cy) = on.unwrap_or((x, y));
                self.realms.retain(|l| !(l.kind == Kind::Breath && l.follow == Some(id)));
                self.realm(Kind::Breath, now, ms.max(400), (cx, cy), (cx, cy), Some(id), None, r.max(0.5), color, 0, 0.0);
                self.flames(cx, cy, 0.35, 14, &[SCALE[0], SCALE[1], HEAT[1], HEAT[0]], 150.0, 2.4, 500, 120);
                self.add(Particle::new(cx, cy, 0.4, HEAT[0], 480.0, 120, Motion::Spark));
            }
            // The turret. 0: Overclock, on the target (the turret) for `duration`; 1: its second
            // blast at pos1, pos2.x across
            look::SENTRY => {
                if kind == 1 {
                    self.emp(x, y, r.max(1.0), color, now);
                } else {
                    let (cx, cy) = on.unwrap_or((x, y));
                    self.realm(Kind::Overclock, now, ms.max(500), (cx, cy), (cx, cy), Some(id), None, r.max(0.8), color, 0, 0.0);
                    self.debris(cx, cy, 16, &HEAT, 80.0, 2.0, 5.0, 600, 0);
                    self.decal(DecalKind::Ring, cx, cy, 1.6, HEAT[1], now, 380, None);
                }
            }
            // The Swarm. 0 + 16 x bees: the hive at pos1 for `duration`; 1: a bee darting from
            // pos1 to the target over `duration`
            look::BEES => {
                if kind % 16 == 1 {
                    let to = on.unwrap_or((x + 2.0, y));
                    self.realm(Kind::BeeFly, now, ms.max(120), (x, y), to, None, Some(id), 0.0, color, 0, 0.0);
                } else {
                    let n = ((kind / 16) as u8).clamp(1, 6);
                    self.realm(Kind::Hive, now, ms.max(500), (x, y), (x, y), None, None, r.max(0.8), color, n, 0.0);
                    self.debris(x, y, 16, &HONEY, 90.0, 2.0, 5.0, 700, 0);
                    self.decal(DecalKind::Ring, x, y, r.max(0.8) * 1.4, HONEY[1], now, 380, None);
                }
            }
            // Royal Jelly on the target
            look::JELLY => {
                let (cx, cy) = on.unwrap_or((x, y));
                self.realm(Kind::Jelly, now, 900, (cx, cy), (cx, cy), Some(id), None, r.max(0.6), color, 0, 0.0);
                self.jelly(cx, cy);
            }
            // Starfall: a star onto pos1 in `duration`, pos2.x across
            look::STAR => {
                self.realm(Kind::Star, now, ms.max(300), (x, y), (x, y), None, None, r.max(0.8), color, 0, 0.0);
            }
            // Long Night. 0: the night round the target for `duration`, pos2.x across; 1: a blow
            // caught twice
            look::NIGHT => {
                let (cx, cy) = on.unwrap_or((x, y));
                if kind == 1 {
                    self.night_catch(cx, cy);
                } else {
                    self.realms.retain(|l| !(l.kind == Kind::Night && l.follow == Some(id)));
                    self.realm(Kind::Night, now, ms.max(500), (cx, cy), (cx, cy), Some(id), None, r.max(1.0), color, 0, 0.0);
                    self.puffs(cx, cy, 14, &[NIGHT[0], NIGHT[1], 0x403878], 320.0, r.max(1.0) * 0.5, 0.3, 900, 0);
                }
            }
            // The Blight Mother. 0: a Sporeling rising at pos1 for `duration`; 1: its lash from
            // pos1 at the target over `duration`; 2 + 16 x stacks: blight on the target for
            // `duration`
            look::SPORE => match kind % 16 {
                1 => {
                    let to = on.unwrap_or((x + 2.0, y));
                    self.realm(Kind::Lash, now, ms.max(120), (x, y), to, None, Some(id), 0.0, color, 0, 0.0);
                }
                2 => {
                    let (cx, cy) = on.unwrap_or((x, y));
                    let n = ((kind / 16) as u8).clamp(1, 6);
                    self.realms.retain(|l| !(l.kind == Kind::Blight && l.follow == Some(id)));
                    self.realm(Kind::Blight, now, ms.max(400), (cx, cy), (cx, cy), Some(id), None, r.max(0.5), color, n, 0.0);
                    self.puffs(cx, cy, 4, &SPORE, 150.0, 0.3, 0.6, 500, 0);
                }
                _ => {
                    self.realm(Kind::Shroom, now, ms.max(500), (x, y), (x, y), None, None, r.max(0.6), color, 0, hash(now as u64, 7) * TAU);
                    self.debris(x, y, 14, &[SPORE[1], SPORE[2], 0x5A3A20], 90.0, 1.5, 4.0, 600, 0);
                    self.puffs(x, y, 8, &[SPORE[0], SPORE[1], SPORE_CAP], 200.0, 0.5, 0.8, 900, 0);
                }
            },
            // The lute. 0: Barrow Chill on the target for `duration`; 1: Frozen Refrain from pos1,
            // pos2.x across
            look::FROST => {
                if kind == 1 {
                    self.realm(Kind::Refrain, now, 700, (x, y), (x, y), None, None, r.max(2.0), color, 0, 0.0);
                    self.refrain(x, y, r.max(2.0), now);
                } else {
                    let (cx, cy) = on.unwrap_or((x, y));
                    self.realms.retain(|l| !(l.kind == Kind::Chill && l.follow == Some(id)));
                    self.realm(Kind::Chill, now, ms.max(500), (cx, cy), (cx, cy), Some(id), None, r.max(0.6), color, 0, 0.0);
                    self.chill(cx, cy);
                }
            }
            // The Flask of the Last Cure. 0: it breaks at pos1, pos2.x its splash; 1 + 4 x which:
            // a side effect on the target for `duration`; 2: the pool of cure at pos1, pos2.x
            // across, for `duration`
            look::CURE => match kind % 4 {
                1 => {
                    let (cx, cy) = on.unwrap_or((x, y));
                    let n = ((kind / 4) as u8).min(2);
                    self.realms.retain(|l| !(l.kind == Kind::Ailment && l.follow == Some(id)));
                    self.realm(Kind::Ailment, now, ms.max(400), (cx, cy), (cx, cy), Some(id), None, r.max(0.5), AILMENTS[n as usize], n, 0.0);
                    self.puffs(cx, cy, 6, &[AILMENTS[n as usize], BREW[1], mix(AILMENTS[n as usize], WHITE, 0.4)], 170.0, 0.35, 0.8, 600, 0);
                }
                2 => {
                    self.realm(Kind::Pool, now, ms.max(600), (x, y), (x, y), None, None, r.max(1.0), color, 0, 0.0);
                    self.decal(DecalKind::Ring, x, y, r.max(1.0), BREW[0], now, 450, None);
                }
                _ => self.flask_break(x, y, r.max(1.0), now),
            },
            // The Jack-o'-Lantern Trap. 0: it sits at pos1 (the target the trap) for `duration`;
            // 1: it springs, pos2.x the burst; 2: its face lights up there for `duration`; 3: and
            // bursts again; 4 + 8 x sweets: they fly from pos1 to the target over `duration`
            look::LANTERN => match kind % 8 {
                0 => {
                    self.realm(Kind::Lantern, now, ms.max(500), (x, y), (x, y), None, None, r.max(1.0), color, 0, 0.0);
                    self.debris(x, y, 12, &EARTH, 80.0, 1.6, 2.5, 450, 0);
                    self.add(Particle::new(x, y, 0.4, CANDLE[1], 420.0, 160, Motion::Spark));
                }
                2 => {
                    self.realm(Kind::Grin, now, ms.max(400), (x, y), (x, y), None, None, r.max(1.5), color, 0, 0.0);
                }
                4 => {
                    let to = on.unwrap_or((x - 2.0, y));
                    let n = ((kind / 8) as u8).clamp(1, 8);
                    self.realm(Kind::Sweet, now, ms.max(250), (x, y), to, None, Some(id), 0.0, color, n, 0.0);
                }
                again => {
                    self.realms.retain(|l| !(l.kind == Kind::Lantern && (l.x - x).hypot(l.y - y) < 0.6));
                    self.lantern_burst(x, y, r.max(1.5), again == 3, now);
                }
            },
            // The Titan's Backplate. 0: light climbing the plates over the target for `duration`;
            // 1 + 4 x degrees: the beam from pos1, pos2.x long, for `duration`; 2 + 4 x which: a
            // shock round pos1, pos2.x across
            look::TITAN => match kind % 4 {
                1 => {
                    let heading = ((kind / 4) as f64).to_radians();
                    self.realm(Kind::Beam, now, ms.max(300), (x, y), (x + heading.cos() * r, y + heading.sin() * r), None, None, r.max(2.0), color, 0, heading);
                    self.beam_fires(x, y, r.max(2.0), heading, ms.max(300), now);
                }
                2 => {
                    self.realm(Kind::Shock, now, ms.max(400), (x, y), (x, y), None, None, r.max(1.5), color, ((kind / 4) as u8).min(3), 0.0);
                    self.shock(x, y, r.max(1.5), now);
                }
                _ => {
                    let (cx, cy) = on.unwrap_or((x, y));
                    self.realms.retain(|l| !(l.kind == Kind::Plates && l.follow == Some(id)));
                    self.realm(Kind::Plates, now, ms.max(250), (cx, cy), (cx, cy), Some(id), None, 1.0, color, 0, 0.0);
                }
            },
            // The Realmforge at work on the target: `object_type` the action (0 a UT forged, 1 a
            // Realmforged item, 2 tempered, 3 re-formed) + 16 x the rank, the line's colour
            look::FORGE => {
                let (cx, cy) = on.unwrap_or((x, y));
                let action = (kind % 16) as u8;
                let rank = (kind / 16).min(5) as f64;
                self.realm(Kind::Forge, now, ms.max(900), (cx, cy), (cx, cy), Some(id), None, r.max(1.0), color, action, rank);
                self.forge_strike(cx, cy, color, action, rank as u8);
            }
            // An event's materials: from pos1 (the boss) to the target, `object_type` cores
            look::LOOT => {
                let to = on.or(source).unwrap_or((x + 2.0, y));
                let n = (kind as u8).clamp(1, 6);
                self.realm(Kind::Loot, now, ms.max(300), (x, y), to, None, Some(id), 0.0, color, n, 0.0);
                self.add(Particle::new(x, y, 0.5, mix(color, WHITE, 0.5), 520.0, 160, Motion::Spark));
                self.debris(x, y, 10, &[color, WHITE, mix(color, WHITE, 0.5)], 90.0, 2.0, 5.0, 600, 0);
            }
            _ => {}
        }
    }

    /// A new look: kept unless particles are off, the oldest dropped past `MAX_LOOKS`.
    #[allow(clippy::too_many_arguments)]
    fn realm(&mut self, kind: Kind, now: i32, ms: i32, at: (f64, f64), to: (f64, f64), follow: Option<i32>, target: Option<i32>, r: f64, color: u32, n: u8, heading: f64) -> Option<&mut RealmLook> {
        if self.disabled || self.muting >= 1.0 {
            return None;
        }
        if self.realms.len() >= MAX_LOOKS {
            self.realms.remove(0);
        }
        let seed = (self.random() * u32::MAX as f64) as u64;
        let (z, level) = self.here;
        self.realms.push(RealmLook {
            kind,
            start: now,
            ms: ms.max(1),
            x: at.0,
            y: at.1,
            to,
            follow,
            target,
            r,
            color,
            n,
            heading,
            z,
            level,
            seed,
            dim: 1.0 - self.muting,
            next: now,
        });
        self.realms.last_mut()
    }

    // ---- what each look throws out as it starts ----

    /// An enemy bursting into cubes: a flash, a ring and blue shards.
    fn cube_burst(&mut self, x: f64, y: f64, r: f64, now: i32) {
        self.add(Particle::new(x, y, 0.5, WHITE, 560.0, 130, Motion::Spark));
        self.add(Particle::new(x, y, 0.5, CUBE_FACES[1], 900.0, 200, Motion::Spark));
        self.decal(DecalKind::Ring, x, y, r * 0.7, CUBE_FACES[1], now, 380, None);
        self.debris(x, y, 22, &CUBE_FACES, 130.0, 3.0, 5.0, 700, 0);
        for i in 0..12 {
            let a = i as f64 * TAU / 12.0;
            let s = r / 320.0;
            let mut p = Particle::new(x, y, 0.3, if i % 3 == 0 { WHITE } else { CUBE_FACES[1] }, 120.0, 300, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.0);
            p.fade = true;
            self.add(p);
        }
    }

    /// The tesseract folding shut on its enemy: a violet implosion, then light thrown out.
    fn tesseract_strike(&mut self, x: f64, y: f64, r: f64, color: u32, now: i32) {
        for (size, c, life) in [(1300.0, color, 240), (800.0, WHITE, 150), (400.0, TESS_EDGE, 300)] {
            self.add(Particle::new(x, y, 0.6, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r * 1.2, color, now, 450, None);
        self.decal(DecalKind::Ring, x, y, r * 0.7, WHITE, now + 90, 350, None);
        self.decal(DecalKind::BlackHole, x, y, r * 0.6, color, now, 500, None);
        // its edges flung out, square shards
        for i in 0..16 {
            let a = i as f64 * TAU / 16.0;
            let s = r / 260.0;
            let c = [WHITE, color, TESS_EDGE, 0x6A30C0][i % 4];
            let mut p = Particle::new(x, y, 0.6, c, 150.0, 380, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.002);
            p.fade = true;
            self.add(p);
        }
        // sucked in first: motes spiralling into its heart
        for i in 0..18 {
            let motion = Motion::Vortex { cx: x, cy: y, ax: 0.0, ay: 0.0, max_size: 160.0 };
            let a = i as f64 * TAU / 18.0;
            let mut p = Particle::new(x + 1.4 * a.cos(), y + 1.4 * a.sin(), 0.6, if i % 2 == 0 { color } else { TESS_EDGE }, 60.0, 260, motion);
            p.fade = true;
            self.add(p);
        }
    }

    /// The bolt out of the eye: violet light flying from `from` to the enemy, bursting on it.
    fn eye_bolt(&mut self, from: (f64, f64), id: i32, to: (f64, f64), ms: i32, color: u32) {
        let speed = ((to.0 - from.0).hypot(to.1 - from.1) / ms.max(1) as f64).max(0.004);
        for (c, size, alpha) in [(color, 320.0, 0.45), (color, 170.0, 1.0), (WHITE, 80.0, 1.0)] {
            let mut p = Particle::new(from.0, from.1, 1.3, c, size, ms * 4, Motion::Seek { id, tx: to.0, ty: to.1, speed });
            p.delay = 200;
            p.alpha = alpha;
            self.add(p);
        }
        // where it strikes
        for (size, c, life) in [(700.0, color, 200), (380.0, WHITE, 130)] {
            let mut p = Particle::new(to.0, to.1, 0.5, c, size, life, Motion::Spark);
            p.delay = 200 + ms;
            self.add(p);
        }
        self.debris(to.0, to.1, 12, &[color, WHITE, EYE_DARK], 90.0, 2.5, 3.0, 500, 200 + ms);
    }

    /// All-Seeing: violet light racing out along the floor, motes rising off the eye.
    fn all_seeing(&mut self, x: f64, y: f64, r: f64, color: u32, now: i32) {
        self.decal(DecalKind::Ring, x, y, r, color, now, 500, None);
        self.decal(DecalKind::Ring, x, y, r * 0.6, WHITE, now + 100, 400, None);
        for i in 0..32 {
            let a = i as f64 * TAU / 32.0;
            let s = r / 380.0;
            let mut p = Particle::new(x, y, 0.15, if i % 4 == 0 { WHITE } else { color }, 120.0, 380, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.0);
            p.fade = true;
            self.add(p);
        }
        self.add(Particle::new(x, y, 1.8, WHITE, 600.0, 200, Motion::Spark));
    }

    /// A crystal breaking at (x, y): shards and frost.
    fn crystal_shatter(&mut self, x: f64, y: f64, z: f64, k: f64) {
        self.add(Particle::new(x, y, z + 0.4, WHITE, 420.0 * k, 110, Motion::Spark));
        self.debris(x, y, (14.0 * k) as usize, &CRYSTAL, 110.0 * k, 2.5, 5.0, 600, 0);
        for i in 0..8 {
            let a = i as f64 * TAU / 8.0;
            let mut p = Particle::new(x, y, z + 0.4, CRYSTAL[0], 90.0, 260, Motion::Spark).moving(a.cos() * 0.006, a.sin() * 0.006, 0.002);
            p.fade = true;
            self.add(p);
        }
    }

    /// A Realmforged field rising: its own flash, ring and what's thrown up.
    fn field_rise(&mut self, x: f64, y: f64, r: f64, style: u8, color: u32, now: i32) {
        self.decal(DecalKind::Ring, x, y, r * 1.08, color, now, 520, None);
        self.decal(DecalKind::Ring, x, y, r * 0.85, WHITE, now + 100, 420, None);
        self.add(Particle::new(x, y, 0.4, mix(color, WHITE, 0.5), 1000.0, 220, Motion::Spark));
        match style {
            // crystals bursting up out of the ground all round its edge
            1 => {
                for i in 0..14 {
                    let a = i as f64 * TAU / 14.0;
                    self.debris(x + r * a.cos(), y + r * a.sin(), 4, &CRYSTAL, 90.0, 1.0, 5.0, 600, 120);
                }
                self.decal(DecalKind::Frost, x, y, r, CRYSTAL[1], now, 900, None);
            }
            // a wave of the tide rolling round and bubbles
            2 => {
                for i in 0..24 {
                    let a = i as f64 * TAU / 24.0;
                    let s = r / 420.0;
                    let mut p = Particle::new(x, y, 0.1, self.pick(&[color, 0xEAFBFF, 0x60C0B0]), 110.0, 420, Motion::Ballistic { g: GRAVITY * 0.3 }).moving(a.cos() * s, a.sin() * s, 0.0025);
                    p.fade = true;
                    self.add(p);
                }
            }
            // the projector's light sweeping out: sparks along the floor
            _ => {
                for i in 0..36 {
                    let a = i as f64 * TAU / 36.0;
                    let s = r / 300.0;
                    let mut p = Particle::new(x, y, 0.2, if i % 3 == 0 { WHITE } else { color }, 110.0, 300, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.0);
                    p.fade = true;
                    self.add(p);
                }
            }
        }
    }

    /// The gunner's ball leaving its cannon `fire` ms on: a green flash and smoke along `heading`.
    fn gunner_fire(&mut self, x: f64, y: f64, heading: f64, color: u32, fire: i32) {
        let (ux, uy) = (heading.cos(), heading.sin());
        let (mx, my) = (x + ux * 0.7, y + uy * 0.7);
        for (size, c, life) in [(700.0, color, 160), (380.0, WHITE, 100)] {
            let mut p = Particle::new(mx, my, 0.7, c, size, life, Motion::Spark);
            p.delay = fire;
            self.add(p);
        }
        for i in 0..14 {
            let a = heading + self.pm(0.6);
            let s = (0.002 + 0.004 * self.random()) * if i % 2 == 0 { 1.0 } else { 0.5 };
            let c = self.pick(&[color, SPECTRE_DARK, mix(color, WHITE, 0.5)]);
            let mut p = Particle::new(mx, my, 0.7, c, 170.0, 600, Motion::Plain).moving(a.cos() * s, a.sin() * s, 0.0008);
            p.delay = fire;
            p.fade = true;
            p.grow = 0.25;
            p.opacity = 0.6;
            self.add(p);
        }
    }

    /// Lion's Pounce: three claw marks raking across the enemy, sand thrown off them.
    fn claws(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for k in 0..3 {
            let off = (k as f64 - 1.0) * 0.22 * r;
            for i in 0..9 {
                let f = i as f64 / 8.0;
                let (px, py) = (x - 0.55 * r + 1.1 * r * f + off * 0.3, y - 0.55 * r + 1.1 * r * f - off);
                let mut p = Particle::new(px, py, 0.55 + 0.25 * (1.0 - f), if i % 2 == 0 { WHITE } else { SAND[0] }, 140.0 - 60.0 * (f - 0.5).abs(), 200, Motion::Spark);
                p.delay = k * 35 + i * 8;
                self.add(p);
            }
        }
        self.debris(x, y, 14, &SAND, 90.0, 2.0, 4.0, 600, 60);
        self.add(Particle::new(x, y, 0.4, SAND[1], 600.0, 150, Motion::Spark));
        self.decal(DecalKind::Ring, x, y, r, SAND[1], now, 300, None);
    }

    /// Gilded Greed: a fountain of coins thrown up out of the enemy, bouncing as they land.
    fn coin_burst(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for (size, c, life) in [(1100.0, GOLD[1], 220), (600.0, WHITE, 140)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r * 1.2, GOLD[1], now, 450, None);
        self.decal(DecalKind::Ring, x, y, r * 0.7, WHITE, now + 80, 350, None);
        for i in 0..30 {
            let a = TAU * self.random();
            let s = (0.8 + 2.2 * self.random()) * r / 1500.0;
            let c = [GOLD[1], GOLD[0], GOLD[2], WHITE][i % 4];
            let mut p = Particle::new(x, y, 0.6, c, 110.0, 900 + (self.random() * 400.0) as i32, Motion::Ballistic { g: GRAVITY * 0.8 })
                .moving(a.cos() * s, a.sin() * s, (5.0 + 3.0 * self.random()) / 1000.0);
            p.fade = true;
            self.add(p);
        }
    }

    /// Tide Pull: water streaming in to the pool's heart.
    fn tide_pull(&mut self, x: f64, y: f64, r: f64, color: u32, ms: i32, now: i32) {
        self.decal(DecalKind::Whirlpool, x, y, r * 0.9, color, now, ms, None);
        for i in 0..36 {
            let a = i as f64 * TAU / 36.0;
            let d = r * (0.7 + 0.3 * self.random());
            let motion = Motion::Vortex { cx: x, cy: y, ax: 0.0, ay: 0.0, max_size: 120.0 };
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, self.pick(&[color, 0xEAFBFF, mix(color, WHITE, 0.4)]), 80.0, 700, motion);
            p.delay = (i % 6) * 90;
            p.fade = true;
            self.add(p);
        }
    }

    /// Skullbrand: the ward bursting into red fire, the brand searing into the ground.
    fn brand_burst(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for (size, c, life) in [(1300.0, BRAND[1], 240), (700.0, BRAND[0], 160)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r * 1.1, BRAND[1], now, 500, None);
        self.decal(DecalKind::Scorch, x, y, r * 0.8, BRAND[1], now, 1400, None);
        self.flames(x, y, r * 0.9, 40, &[BRAND[0], BRAND[1], 0xFF8030, BONE[1]], 170.0, 3.0, 700, 300);
        self.debris(x, y, 16, &[BONE[0], BONE[1], BONE[2]], 100.0, 3.0, 5.0, 800, 0);
    }

    /// A garnet star striking: a red crystal bursting, sharp red light.
    fn garnet(&mut self, x: f64, y: f64, now: i32) {
        for (size, c, life) in [(700.0, 0xD02848, 180), (380.0, 0xFFC0D0, 110)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        for i in 0..8 {
            let a = i as f64 * TAU / 8.0 + 0.2;
            let mut p = Particle::new(x, y, 0.5, if i % 2 == 0 { 0xFF6080 } else { 0x8A1028 }, 130.0, 260, Motion::Sparker).moving(a.cos() * 0.007, a.sin() * 0.007, 0.0);
            p.fade = true;
            self.add(p);
        }
        self.debris(x, y, 10, &[0xD02848, 0xFF8098, 0x6A0A1E], 90.0, 2.0, 4.0, 500, 0);
        self.decal(DecalKind::Ring, x, y, 0.9, 0xD02848, now, 280, None);
    }

    /// A jade echo setting off: an afterimage of jade and green motes along `heading`.
    fn jade_echo(&mut self, x: f64, y: f64, heading: f64) {
        self.add(Particle::new(x, y, 0.5, JADE[0], 420.0, 160, Motion::Spark));
        for i in 0..10 {
            let a = heading + PI + self.pm(0.5);
            let s = 0.002 + 0.003 * self.random();
            let mut p = Particle::new(x, y, 0.5, JADE[i % 3], 100.0, 400, Motion::Plain).moving(a.cos() * s, a.sin() * s, 0.0006);
            p.fade = true;
            self.add(p);
        }
    }

    /// A scale locking on: a red flash and chips of scale.
    fn scale_lock(&mut self, x: f64, y: f64, now: i32) {
        self.add(Particle::new(x, y, 0.5, SCALE[0], 380.0, 120, Motion::Spark));
        self.debris(x, y, 6, &SCALE, 80.0, 1.2, 3.0, 400, 0);
        self.decal(DecalKind::Ring, x, y, 0.9, SCALE[1], now, 260, None);
    }

    /// The overclocked turret's second blast: a white-cyan pulse, lightning lashing out to its
    /// edge.
    fn emp(&mut self, x: f64, y: f64, r: f64, color: u32, now: i32) {
        for (size, c, life) in [(1400.0, color, 230), (800.0, WHITE, 150)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r * 1.15, color, now, 480, None);
        self.decal(DecalKind::Ring, x, y, r * 0.75, WHITE, now + 70, 380, None);
        self.decal(DecalKind::Scorch, x, y, r * 0.6, HEAT[1], now, 900, None);
        // forks of lightning, jagged, out along the floor
        for f in 0..7 {
            let a = f as f64 * TAU / 7.0 + self.pm(0.3);
            let (mut px, mut py) = (x, y);
            let steps = 9;
            for s in 0..steps {
                let d = r * (s + 1) as f64 / steps as f64;
                let side = self.pm(0.35);
                let (nx, ny) = (x + d * a.cos() - side * a.sin(), y + d * a.sin() + side * a.cos());
                for k in 0..3 {
                    let t = k as f64 / 3.0;
                    let mut p = Particle::new(px + (nx - px) * t, py + (ny - py) * t, 0.3, if s % 3 == 0 { WHITE } else { color }, 110.0, 200, Motion::Spark);
                    p.delay = s * 12;
                    self.add(p);
                }
                (px, py) = (nx, ny);
            }
        }
        self.debris(x, y, 18, &SENTRY, 90.0, 4.0, 5.0, 600, 0);
    }

    /// Royal Jelly: honey spilling off the player, sickness lifting away as white sparks.
    fn jelly(&mut self, x: f64, y: f64) {
        self.add(Particle::new(x, y, 0.6, HONEY[0], 520.0, 150, Motion::Spark));
        for i in 0..12 {
            let a = i as f64 * TAU / 12.0;
            let mut p = Particle::new(x + 0.35 * a.cos(), y + 0.35 * a.sin(), 0.9, HONEY[1 + i % 2], 100.0, 700, Motion::Ballistic { g: GRAVITY * 0.4 })
                .moving(a.cos() * 0.0008, a.sin() * 0.0008, 0.002);
            p.fade = true;
            self.add(p);
        }
        for i in 0..8 {
            let mut p = Particle::new(x + self.pm(0.3), y + self.pm(0.3), 0.5, WHITE, 90.0, 600, Motion::Plain).moving(0.0, 0.0, 0.003);
            p.delay = i * 40;
            p.fade = true;
            self.add(p);
        }
    }

    /// A blow the Long Night caught twice: two crescents of light flashing.
    fn night_catch(&mut self, x: f64, y: f64) {
        for k in 0..2 {
            for i in 0..10 {
                let a = PI * 0.25 + i as f64 * PI / 9.0 + k as f64 * PI;
                let mut p = Particle::new(x + 0.6 * a.cos(), y + 0.6 * a.sin(), 0.7, if i % 3 == 0 { WHITE } else { NIGHT[2] }, 110.0, 260, Motion::Spark)
                    .moving(a.cos() * 0.003, a.sin() * 0.003, 0.0);
                p.delay = k * 90;
                self.add(p);
            }
        }
    }

    /// Frozen Refrain: a wave of ice ringing out, chains breaking, snow.
    fn refrain(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for (size, c, life) in [(1200.0, RIME[1], 220), (700.0, WHITE, 150)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, r, RIME[1], now, 600, None);
        self.decal(DecalKind::Ring, x, y, r * 0.7, WHITE, now + 120, 500, None);
        self.decal(DecalKind::Frost, x, y, r * 0.8, RIME[1], now, 1200, None);
        for i in 0..40 {
            let a = i as f64 * TAU / 40.0;
            let s = r / 520.0;
            let mut p = Particle::new(x, y, 0.2, [WHITE, RIME[1], RIME[2]][i % 3], 120.0, 520, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.0);
            p.fade = true;
            self.add(p);
        }
        // snow drifting down over it
        for _ in 0..30 {
            let (a, d) = (TAU * self.random(), r * 0.9 * self.random().sqrt());
            let fall = 1400 + (self.random() * 800.0) as i32;
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 3.0 + self.random(), self.pick(&[WHITE, RIME[1]]), 70.0, fall, Motion::Plain)
                .moving(self.pm(0.3) / 1000.0, self.pm(0.3) / 1000.0, -3.0 / fall as f64);
            p.delay = (self.random() * 400.0) as i32;
            p.fade = true;
            self.add(p);
        }
    }

    /// Barrow Chill: frost shards flying in round the player.
    fn chill(&mut self, x: f64, y: f64) {
        for i in 0..10 {
            let a = i as f64 * TAU / 10.0;
            let d = 1.1;
            let speed = 0.006;
            let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.8, if i % 2 == 0 { WHITE } else { RIME[1] }, 110.0, 220, Motion::Seek { id: -1, tx: x, ty: y, speed });
            p.fade = true;
            self.add(p);
        }
        self.add(Particle::new(x, y, 0.6, RIME[0], 460.0, 140, Motion::Spark));
    }

    /// The Realmforge's hammer falling: a flash and sparks of the line's colour, a pillar of light
    /// for a Realmforged item and stars for each rank tempered.
    fn forge_strike(&mut self, x: f64, y: f64, color: u32, action: u8, rank: u8) {
        let light = mix(color, WHITE, 0.55);
        for (size, c, life) in [(1300.0, color, 260), (700.0, WHITE, 160)] {
            self.add(Particle::new(x, y, 0.6, c, size, life, Motion::Spark));
        }
        self.debris(x, y, 30, &[color, light, WHITE, 0xFFC040], 100.0, 4.0, 7.0, 900, 0);
        if action == 1 || action == 2 {
            for row in 0..26 {
                for (ox, c, size) in [(0.0, WHITE, 240.0), (-0.2, light, 210.0), (0.2, light, 210.0), (-0.36, color, 160.0), (0.36, color, 160.0)] {
                    let mut p = Particle::new(x + ox, y, row as f64 * 0.3, c, size, 620 - row * 8, Motion::Plain).moving(0.0, 0.0, 0.0015);
                    p.delay = 60 + row * 8;
                    p.fade = true;
                    self.add(p);
                }
            }
        }
        for i in 0..rank as i32 {
            let a = i as f64 * TAU / rank.max(1) as f64;
            let mut p = Particle::new(x + 0.4 * a.cos(), y + 0.4 * a.sin(), 0.8, 0xFFD040, 220.0, 1100, Motion::Rising { acc: -1.2 }).moving(0.0, 0.0, 0.003);
            p.delay = 250 + i * 90;
            p.fade = true;
            self.add(p);
        }
    }

    /// The flask breaking: glass flung up, the brew thrown out in a splash and a fume off it.
    fn flask_break(&mut self, x: f64, y: f64, r: f64, now: i32) {
        for (size, c, life) in [(1100.0, BREW[1], 200), (560.0, BREW[0], 140)] {
            self.add(Particle::new(x, y, 0.4, c, size, life, Motion::Spark));
        }
        self.debris(x, y, 22, &GLASS, 80.0, 3.2, 6.0, 750, 0);
        self.debris(x, y, 26, &BREW, 130.0, r * 0.7, 4.0, 700, 0);
        self.decal(DecalKind::Puddle, x, y, r * 0.55, BREW[1], now, 1400, None);
        self.decal(DecalKind::Ring, x, y, r, BREW[1], now, 450, None);
        self.puffs(x, y, 18, &[BREW[1], BREW[2], mix(BREW[1], WHITE, 0.4)], 300.0, r * 0.45, 0.9, 1100, 60);
    }

    /// The lantern going off: fire out of it on every side, its shell in pieces; `again` as the
    /// face bursts with no shell left, in the ghost's green.
    fn lantern_burst(&mut self, x: f64, y: f64, r: f64, again: bool, now: i32) {
        let hot: [u32; 3] = if again { [0xF6FFD0, 0x9CF050, 0x2E8A30] } else { CANDLE };
        for (size, c, life) in [(1500.0, hot[2], 240), (800.0, hot[1], 180), (400.0, WHITE, 120)] {
            self.add(Particle::new(x, y, 0.5, c, size, life, Motion::Spark));
        }
        if !again {
            self.debris(x, y, 26, &[GOURD[0], GOURD[1], GOURD[2], 0x508030], 150.0, r * 0.55, 6.5, 900, 0);
        }
        self.decal(DecalKind::Ring, x, y, r, hot[1], now, 420, None);
        self.decal(DecalKind::Ring, x, y, r * 0.7, hot[0], now + 80, 350, None);
        self.decal(DecalKind::Scorch, x, y, r * 0.6, hot[2], now, 1300, None);
        for i in 0..12 {
            let a = i as f64 * TAU / 12.0 + self.pm(0.15);
            let s = r * (0.8 + 0.25 * self.random()) / 420.0;
            let mut p = Particle::new(x, y, 0.35, hot[i % 3], 190.0, 420, Motion::Sparker).moving(a.cos() * s, a.sin() * s, 0.0008);
            p.fade = true;
            self.add(p);
        }
        self.flames(x, y, r * 0.35, 30, &hot, 190.0, 3.2, 650, 60);
        // a wall of fire racing out
        for i in 0..30 {
            let a = i as f64 * TAU / 30.0;
            let s = r / 460.0;
            let mut p = Particle::new(x, y, 0.2, hot[i % 3], 260.0, 460, Motion::Plain).moving(a.cos() * s, a.sin() * s, 0.0006);
            p.fade = true;
            p.opacity = 0.85;
            self.add(p);
        }
        // bats out of it
        for i in 0..7 {
            let a = i as f64 * TAU / 7.0 + self.random();
            let motion = Motion::Soul { cx: x, cy: y, angle: a, speed: 0.06, rad: 0.3, out: 0.003, rise: 0.002 };
            let mut p = Particle::new(x, y, 0.5, if again { 0x183018 } else { 0x2A1430 }, 190.0, 900, motion);
            p.fade = true;
            self.add(p);
        }
    }

    /// The beam let go: the flash at the plates, the ground lit and scorched all its way, fire
    /// thrown up off it and a burst where it ends.
    fn beam_fires(&mut self, x: f64, y: f64, r: f64, heading: f64, ms: i32, now: i32) {
        let (ux, uy) = (heading.cos(), heading.sin());
        for (size, c, life) in [(1500.0, ATOMIC[2], 260), (850.0, ATOMIC[1], 180), (420.0, WHITE, 140)] {
            self.add(Particle::new(x + ux * 0.4, y + uy * 0.4, 0.7, c, size, life, Motion::Spark));
        }
        self.decal(DecalKind::Ring, x, y, 1.6, ATOMIC[2], now, 350, None);
        let n = (r * 1.3) as i32;
        for i in 0..n {
            let d = r * (i as f64 + 0.8) / n as f64;
            let (px, py) = (x + ux * d, y + uy * d);
            let delay = i * 12;
            self.decal(DecalKind::Scorch, px, py, 0.95, ATOMIC[2], now + delay, 1300, None);
            self.flames(px, py, 0.5, 3, &[ATOMIC[1], ATOMIC[2], ATOMIC[3]], 150.0, 2.6, 600, delay + ms / 3);
            let side = if i % 2 == 0 { 1.0 } else { -1.0 };
            let s = (0.002 + 0.003 * self.random()) * side;
            let mut p = Particle::new(px, py, 0.4, ATOMIC[(i % 3) as usize], 130.0, 450, Motion::Ballistic { g: GRAVITY * 0.7 }).moving(-uy * s, ux * s, 0.004);
            p.delay = delay;
            p.fade = true;
            self.add(p);
        }
        let (ex, ey) = (x + ux * r, y + uy * r);
        let mut p = Particle::new(ex, ey, 0.6, ATOMIC[1], 1000.0, 300, Motion::Spark);
        p.delay = 90;
        self.add(p);
        self.debris(ex, ey, 18, &ATOMIC, 110.0, 3.0, 5.0, 650, 90);
    }

    /// The ground breaking out to `r`: slabs heaved up round its edge, dust, light in the cracks.
    fn shock(&mut self, x: f64, y: f64, r: f64, now: i32) {
        self.add(Particle::new(x, y, 0.2, ATOMIC[2], 700.0, 160, Motion::Spark));
        self.decal(DecalKind::Cracks, x, y, r, ATOMIC[2], now, 1100, None);
        self.decal(DecalKind::Ring, x, y, r, ATOMIC[1], now, 420, None);
        let n = (r * 5.0) as i32;
        for i in 0..n {
            let a = i as f64 * TAU / n as f64;
            let d = r * (0.82 + 0.16 * self.random());
            let (px, py) = (x + d * a.cos(), y + d * a.sin());
            self.debris(px, py, 2, &EARTH, 170.0, 0.6, 4.5, 650, 90);
            if i % 2 == 0 {
                self.puffs(px, py, 1, &[0x9A8A78, 0x6E6054], 230.0, 0.3, 0.6, 800, 110);
            }
        }
    }

    // ---- while they last ----

    pub(super) fn realm_update(&mut self, world: &World, now: i32) {
        let mut looks = std::mem::take(&mut self.realms);
        for l in looks.iter_mut() {
            if let Some(o) = l.follow.and_then(|id| world.objects.get(&id)) {
                (l.x, l.y) = (o.x, o.y);
            }
            if let Some(o) = l.target.and_then(|id| world.objects.get(&id)) {
                l.to = (o.x, o.y);
            }
            let p = period(l.kind);
            if p > 0 && now <= l.start + l.ms {
                let mut n = 0;
                self.muting = 1.0 - l.dim;
                while l.next <= now && n < 4 {
                    l.next += p;
                    n += 1;
                    self.realm_tick(l, now);
                }
                self.muting = 0.0;
                l.next = l.next.max(now - p);
            }
        }
        // what lands or breaks as it ends
        let (gone, kept): (Vec<RealmLook>, Vec<RealmLook>) = looks.into_iter().partition(|l| now >= l.start + l.ms && !l.ended());
        let mut kept = kept;
        for mut l in gone {
            self.muting = 1.0 - l.dim;
            self.realm_end(&l, now);
            self.muting = 0.0;
            l.seed |= 1 << 63;
            kept.push(l);
        }
        kept.retain(|l| now < l.until());
        self.realms = kept;
    }

    /// Particles a look gives off as it lasts.
    fn realm_tick(&mut self, l: &RealmLook, now: i32) {
        let t = l.t(now);
        let (x, y) = (l.x, l.y);
        match l.kind {
            Kind::CubeFly | Kind::CoinFly | Kind::SkullFly | Kind::BeeFly | Kind::Loot | Kind::Sweet => {
                let (px, py, pz) = flight(l, t);
                let colors: &[u32] = match l.kind {
                    Kind::CubeFly => &CUBE_FACES,
                    Kind::CoinFly => &GOLD,
                    Kind::SkullFly => &[BONE[0], 0x9AF0FF, 0x60C0E0],
                    Kind::BeeFly => &HONEY,
                    Kind::Sweet => &SWEETS,
                    _ => &[l.color, WHITE],
                };
                let c = self.pick(colors);
                let mut p = Particle::new(px, py, pz, c, if l.kind == Kind::SkullFly { 130.0 } else { 80.0 }, 260, Motion::Plain).moving(0.0, 0.0, 0.0006);
                p.fade = true;
                self.add(p);
            }
            Kind::Star => {
                let (px, py, pz) = star_at(l, t);
                for c in [WHITE, l.color, 0xFFD070] {
                    let mut p = Particle::new(px + self.pm(0.08), py + self.pm(0.08), pz + 0.15, c, 130.0, 360, Motion::Spark);
                    p.fade = true;
                    self.add(p);
                }
            }
            Kind::Haunt => {
                // wisps rising off the way, now and then a soul turning as it goes
                let f = self.random();
                let (wx, wy) = (x + (l.to.0 - x) * f + self.pm(0.35), y + (l.to.1 - y) * f + self.pm(0.35));
                let c = self.pick(&[l.color, mix(l.color, WHITE, 0.5), SPECTRE_DARK]);
                let mut p = Particle::new(wx, wy, 0.1, c, 150.0, 900, Motion::Rising { acc: 0.6 }).moving(0.0, 0.0, 0.0008);
                p.fade = true;
                p.opacity = 0.7;
                self.add(p);
                if self.random() < 0.25 {
                    let motion = Motion::Soul { cx: wx, cy: wy, angle: TAU * self.random(), speed: 0.12, rad: 0.25, out: 0.0002, rise: 0.0015 };
                    let mut s = Particle::new(wx, wy, 0.2, mix(l.color, WHITE, 0.6), 170.0, 900, motion);
                    s.alpha = 0.0;
                    self.add(s);
                }
            }
            Kind::Field => match l.n {
                1 => {
                    let a = TAU * self.random();
                    let (px, py) = (x + l.r * a.cos(), y + l.r * a.sin());
                    let mut p = Particle::new(px, py, 0.3 + self.random(), self.pick(&CRYSTAL), 80.0, 700, Motion::Plain).moving(0.0, 0.0, 0.0008);
                    p.fade = true;
                    self.add(p);
                }
                2 => {
                    let (a, d) = (TAU * self.random(), l.r * self.random().sqrt());
                    let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.1, self.pick(&[0xEAFBFF, l.color]), 90.0, 1000, Motion::Rising { acc: 0.5 }).moving(0.0, 0.0, 0.0006);
                    p.fade = true;
                    p.opacity = 0.75;
                    self.add(p);
                }
                _ => {
                    let a = TAU * self.random();
                    let (px, py) = (x + l.r * a.cos(), y + l.r * a.sin());
                    let mut p = Particle::new(px, py, 0.1, self.pick(&[WHITE, l.color]), 70.0, 500, Motion::Plain).moving(0.0, 0.0, 0.0025);
                    p.fade = true;
                    self.add(p);
                }
            },
            Kind::Glyphs => {
                let a = TAU * self.random();
                let mut p = Particle::new(x + 0.9 * a.cos(), y + 0.9 * a.sin(), 0.1, self.pick(&SAND), 70.0, 600, Motion::Plain).moving(-a.sin() * 0.002, a.cos() * 0.002, 0.0012);
                p.fade = true;
                self.add(p);
            }
            Kind::Ailment => {
                // the brew bubbling off it
                let a = TAU * self.random();
                let mut p = Particle::new(x + 0.35 * a.cos(), y + 0.35 * a.sin(), 0.2, self.pick(&[l.color, BREW[1], mix(l.color, WHITE, 0.5)]), 100.0, 800, Motion::Rising { acc: 0.5 }).moving(0.0, 0.0, 0.0008);
                p.fade = true;
                p.opacity = 0.8;
                self.add(p);
            }
            Kind::Pool => {
                for _ in 0..2 {
                    let (a, d) = (TAU * self.random(), l.r * 0.9 * self.random().sqrt());
                    let c = self.pick(&[BREW[0], BREW[1], WHITE, 0xFFE890]);
                    let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.05, c, 90.0, 900, Motion::Rising { acc: 0.6 }).moving(0.0, 0.0, 0.0007);
                    p.fade = true;
                    self.add(p);
                }
            }
            Kind::Lantern => {
                // sparks off the candle
                self.flames(x, y, 0.12, 1, &CANDLE, 90.0, 1.8, 500, 0);
                if self.random() < 0.3 {
                    self.puffs(x, y, 1, &[0x4A3040, 0x30202C], 150.0, 0.1, 1.2, 800, 0);
                }
            }
            Kind::Grin => {
                let (a, d) = (TAU * self.random(), l.r * 0.8 * self.random().sqrt());
                self.flames(x + d * a.cos(), y + d * a.sin(), 0.2, 2, &[0xF6FFD0, 0x9CF050, CANDLE[1]], 110.0 + 90.0 * t, 2.2, 450, 0);
            }
            Kind::Plates => {
                // light drawn in to the Knight's back, faster as it fills
                let a = TAU * self.random();
                let motion = Motion::Vortex { cx: x, cy: y, ax: 0.0, ay: 0.0, max_size: 170.0 };
                let mut p = Particle::new(x + 1.7 * a.cos(), y + 1.7 * a.sin(), 0.7, self.pick(&ATOMIC), 60.0, 280, motion);
                p.fade = true;
                self.add(p);
            }
            Kind::Beam => {
                // motes torn along it
                let d = l.r * self.random();
                let (ux, uy) = (l.heading.cos(), l.heading.sin());
                let off = self.pm(0.5);
                let mut p = Particle::new(x + ux * d - uy * off, y + uy * d + ux * off, 0.7, self.pick(&ATOMIC), 130.0, 320, Motion::Sparker).moving(ux * 0.012, uy * 0.012, 0.0);
                p.fade = true;
                self.add(p);
            }
            Kind::Curse => {
                self.flames(x, y, 0.15, 1, &[BRAND[0], BRAND[1]], 100.0, 1.6, 400, 0);
            }
            Kind::JadeBind => {
                let a = TAU * self.random();
                let mut p = Particle::new(x + 0.45 * a.cos(), y + 0.45 * a.sin(), 0.2 + 0.6 * self.random(), self.pick(&JADE), 70.0, 500, Motion::Plain).moving(0.0, 0.0, 0.0008);
                p.fade = true;
                self.add(p);
            }
            Kind::Breath => {
                self.flames(x, y, 0.35, 2, &[SCALE[0], SCALE[1], HEAT[1], HEAT[0]], 130.0, 2.2, 450, 0);
                if self.random() < 0.3 {
                    self.puffs(x, y, 1, &[0x302020, 0x4A3030], 160.0, 0.2, 0.9, 700, 0);
                }
            }
            Kind::Overclock => {
                // sparks spitting and heat shimmering off it
                let a = TAU * self.random();
                let mut p = Particle::new(x, y, 0.6, self.pick(&HEAT), 80.0, 400, Motion::Ballistic { g: GRAVITY * 0.7 })
                    .moving(a.cos() * 0.0025, a.sin() * 0.0025, 0.004);
                p.fade = true;
                self.add(p);
                if self.random() < 0.4 {
                    self.puffs(x, y, 1, &[0x5A5A60, 0x3A3A40], 140.0, 0.1, 1.2, 700, 0);
                }
            }
            Kind::Hive => {
                if self.random() < 0.5 {
                    let a = TAU * self.random();
                    let mut p = Particle::new(x + 0.5 * a.cos(), y + 0.5 * a.sin(), 0.3, HONEY[1], 60.0, 500, Motion::Ballistic { g: GRAVITY * 0.5 }).moving(0.0, 0.0, 0.0);
                    p.fade = true;
                    self.add(p);
                }
            }
            Kind::Jelly | Kind::Chill => {
                let a = TAU * self.random();
                let c = if l.kind == Kind::Jelly { self.pick(&HONEY) } else { self.pick(&RIME) };
                let mut p = Particle::new(x + 0.4 * a.cos(), y + 0.4 * a.sin(), 0.2, c, 70.0, 600, Motion::Plain).moving(0.0, 0.0, 0.0015);
                p.fade = true;
                self.add(p);
            }
            Kind::Night => {
                // stars winking on round her
                let (a, d) = (TAU * self.random(), l.r * self.random().sqrt());
                let mut p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.3 + 1.2 * self.random(), self.pick(&[WHITE, NIGHT[2], 0xFFE8A0]), 90.0, 600, Motion::Spark);
                p.fade = true;
                self.add(p);
            }
            Kind::Shroom => {
                let mut p = Particle::new(x + self.pm(0.2), y + self.pm(0.2), 0.7, self.pick(&[SPORE[0], SPORE[1], SPORE_CAP]), 90.0, 900, Motion::Rising { acc: 0.3 })
                    .moving(self.pm(0.4) / 1000.0, self.pm(0.4) / 1000.0, 0.0006);
                p.fade = true;
                p.opacity = 0.7;
                self.add(p);
            }
            Kind::Blight => {
                for _ in 0..l.n.min(3) {
                    let a = TAU * self.random();
                    let mut p = Particle::new(x + 0.3 * a.cos(), y + 0.3 * a.sin(), 0.4, self.pick(&SPORE), 80.0, 600, Motion::Rising { acc: 0.4 }).moving(0.0, 0.0, 0.0008);
                    p.fade = true;
                    self.add(p);
                }
            }
            _ => {}
        }
    }

    /// What a look does as its time is up: what flew lands, what stood breaks.
    fn realm_end(&mut self, l: &RealmLook, now: i32) {
        let (tx, ty) = l.to;
        match l.kind {
            Kind::CubeFly => {
                self.add(Particle::new(tx, ty, 0.5, WHITE, 420.0, 110, Motion::Spark));
                self.debris(tx, ty, 10, &CUBE_FACES, 100.0, 2.2, 3.5, 450, 0);
                self.decal(DecalKind::Ring, tx, ty, 0.7, CUBE_FACES[1], now, 260, None);
            }
            Kind::CoinFly => {
                self.add(Particle::new(tx, ty, 0.6, GOLD[0], 360.0, 120, Motion::Spark));
                self.debris(tx, ty, 6, &GOLD, 70.0, 1.2, 3.0, 400, 0);
            }
            Kind::SkullFly => {
                self.add(Particle::new(tx, ty, 0.6, BONE[0], 420.0, 140, Motion::Spark));
                self.decal(DecalKind::Ring, tx, ty, 1.0, BONE[1], now, 320, None);
                self.puffs(tx, ty, 5, &[0x9AF0FF, BONE[1]], 160.0, 0.4, 1.0, 600, 0);
            }
            Kind::BeeFly => {
                self.add(Particle::new(tx, ty, 0.5, HONEY[0], 300.0, 100, Motion::Spark));
                self.debris(tx, ty, 5, &HONEY, 60.0, 1.5, 2.0, 350, 0);
            }
            Kind::Lash => {
                self.add(Particle::new(tx, ty, 0.5, SPORE[0], 380.0, 120, Motion::Spark));
                self.puffs(tx, ty, 4, &[SPORE[1], SPORE_CAP], 160.0, 0.4, 0.6, 600, 0);
            }
            Kind::Loot => {
                self.add(Particle::new(tx, ty, 0.6, mix(l.color, WHITE, 0.5), 460.0, 140, Motion::Spark));
                self.decal(DecalKind::Ring, tx, ty, 0.9, l.color, now, 300, None);
            }
            Kind::Sweet => {
                // unwrapped: a burst of their colours
                self.add(Particle::new(tx, ty, 0.6, WHITE, 420.0, 140, Motion::Spark));
                self.debris(tx, ty, 6 + 2 * l.n as usize, &SWEETS, 80.0, 1.6, 4.0, 600, 0);
                self.decal(DecalKind::Ring, tx, ty, 0.9, SWEETS[0], now, 300, None);
            }
            Kind::Star => {
                let (x, y, r) = (l.x, l.y, l.r);
                for (size, c, life) in [(1200.0, l.color, 220), (650.0, WHITE, 150)] {
                    self.add(Particle::new(x, y, 0.4, c, size, life, Motion::Spark));
                }
                self.decal(DecalKind::Ring, x, y, r * 1.2, l.color, now, 420, None);
                self.decal(DecalKind::Stars, x, y, r, l.color, now, 900, None);
                self.decal(DecalKind::Scorch, x, y, r * 0.5, 0xFFD070, now, 800, None);
                for i in 0..10 {
                    let a = i as f64 * TAU / 10.0;
                    let mut p = Particle::new(x, y, 0.3, if i % 2 == 0 { WHITE } else { 0xFFE8A0 }, 140.0, 380, Motion::Sparker).moving(a.cos() * 0.006, a.sin() * 0.006, 0.0);
                    p.fade = true;
                    self.add(p);
                }
                self.debris(x, y, 14, &[WHITE, l.color, 0xFFD070], 90.0, 3.0, 5.0, 600, 0);
            }
            Kind::Field if l.n == 1 => {
                // the crystal wall shattering
                for i in 0..12 {
                    let a = i as f64 * TAU / 12.0;
                    self.crystal_shatter(l.x + l.r * a.cos(), l.y + l.r * a.sin(), 0.3, 0.5);
                }
            }
            Kind::Field => {
                self.decal(DecalKind::Ring, l.x, l.y, l.r, l.color, now, 300, None);
            }
            Kind::Guard => {
                for i in 0..l.n {
                    let a = i as f64 * TAU / l.n as f64;
                    self.crystal_shatter(l.x + 0.6 * a.cos(), l.y + 0.6 * a.sin(), 0.3, 0.5);
                }
            }
            Kind::Shroom => {
                self.puffs(l.x, l.y, 10, &[SPORE[1], SPORE[2], SPORE_CAP], 200.0, 0.5, 0.6, 800, 0);
                self.debris(l.x, l.y, 8, &[SPORE[2], 0x5A3A20], 70.0, 1.2, 2.5, 500, 0);
            }
            Kind::Overclock => {
                self.debris(l.x, l.y, 10, &HEAT, 80.0, 2.5, 4.0, 500, 0);
            }
            _ => {}
        }
    }

    // ---- drawing ----

    /// The looks' marks on floor `level` (0 the map), with the other marks on the ground.
    pub(super) fn draw_realm_ground(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        let now = self.now;
        for l in self.realms.iter().filter(|l| l.level == level && now >= l.start) {
            let mut pen = Pen { cam, renderer: &mut *renderer, x: l.x, y: l.y, z: l.z, dim: l.dim };
            ground(&mut pen, l, now);
        }
    }

    /// What stands or flies over the looks, after the particles.
    pub fn draw_realm_air(&self, cam: &Camera, renderer: &mut Renderer) {
        let now = self.now;
        for l in self.realms.iter().filter(|l| now >= l.start) {
            let zoom = match l.kind {
                Kind::Gunner => 1.7,
                Kind::Hive | Kind::BeeFly => 1.7,
                Kind::Shroom => 1.5,
                Kind::Lantern | Kind::Sweet => 1.5,
                _ => 1.0,
            };
            let mut up = Up { cam, r: &mut *renderer, dim: l.dim, zoom };
            air(&mut up, l, now);
        }
    }
}

impl RealmLook {
    /// Its ending already shown (the top bit of its seed).
    fn ended(&self) -> bool {
        self.seed >> 63 == 1
    }
}

/// Where something flying is at `t`: from its spot to where it goes, arcing up.
fn flight(l: &RealmLook, t: f64) -> (f64, f64, f64) {
    let (dx, dy) = (l.to.0 - l.x, l.to.1 - l.y);
    let len = dx.hypot(dy);
    let arc = match l.kind {
        Kind::CoinFly => 0.6 + 0.25 * len,
        Kind::SkullFly => 0.4 + 0.15 * len,
        Kind::CubeFly => 0.5 + 0.2 * len,
        Kind::Loot | Kind::Sweet => 0.8 + 0.3 * len,
        _ => 0.2,
    };
    let e = match l.kind {
        Kind::BeeFly | Kind::Lash => t,
        _ => t * t * (3.0 - 2.0 * t),
    };
    // a bee weaves as it goes
    let (wx, wy) = if l.kind == Kind::BeeFly {
        let w = (t * 18.0).sin() * 0.25 * (1.0 - t);
        (-dy / len.max(0.01) * w, dx / len.max(0.01) * w)
    } else {
        (0.0, 0.0)
    };
    (l.x + dx * e + wx, l.y + dy * e + wy, 0.5 + arc * 4.0 * t * (1.0 - t))
}

/// Where a falling star is at `t`: out of the sky, slanting in, onto its spot.
fn star_at(l: &RealmLook, t: f64) -> (f64, f64, f64) {
    let e = t * t;
    let (sx, sy) = (l.x - 2.5, l.y - 1.5);
    (sx + (l.x - sx) * e, sy + (l.y - sy) * e, 9.0 * (1.0 - e))
}

/// The marks a look leaves on the ground.
fn ground(pen: &mut Pen, l: &RealmLook, now: i32) {
    let t = l.t(now);
    let secs = (now - l.start) as f64 / 1000.0;
    let fade = if now > l.start + l.ms { (1.0 - (now - l.start - l.ms) as f64 / tail(l.kind).max(1) as f64).max(0.0) as f32 } else { 1.0 };
    match l.kind {
        Kind::AllSeeing => {
            // the great eye on the floor: opening, its iris turning, rays out to the edge
            let open = ease(t / 0.25) * (1.0 - ease((t - 0.8) / 0.2));
            let a = envelope(t, 0.05, 0.2) * fade;
            let r = l.r;
            pen.disc(r, EYE_DARK, 0.18 * a);
            for i in 0..16 {
                let ang = i as f64 * TAU / 16.0 + secs * 0.4;
                let tip = [pen.at(r * 0.98, ang), pen.at(r * 0.5, ang - 0.05), pen.at(r * 0.5, ang + 0.05)];
                pen.tri(tip, if i % 2 == 0 { l.color } else { WHITE }, 0.35 * a);
            }
            almond(pen, r * 0.85, r * 0.42 * open, l.color, 0.5 * a);
            almond(pen, r * 0.78, r * 0.36 * open, 0xF4ECFF, 0.45 * a);
            if open > 0.2 {
                let ir = r * 0.3 * open.min(1.0);
                pen.disc(ir, l.color, 0.85 * a);
                pen.band(ir * 0.55, ir * 0.62, WHITE, 0.6 * a);
                for k in 0..10 {
                    let ang = k as f64 * TAU / 10.0 + secs;
                    pen.line((ir * 0.6 * ang.cos(), ir * 0.6 * ang.sin()), (ir * 0.95 * ang.cos(), ir * 0.95 * ang.sin()), 0.05, EYE_DARK, 0.5 * a);
                }
                pen.disc(ir * 0.42, EYE_DARK, 0.95 * a);
                pen.disc_at(-ir * 0.25, -ir * 0.25, ir * 0.14, WHITE, 0.9 * a);
            }
        }
        Kind::Field => {
            let a = envelope(t, 0.06, 0.0) * fade;
            let r = l.r;
            match l.n {
                // the crystal wall's floor: frost spreading in from its crystals, cracks of light
                1 => {
                    pen.disc(r, CRYSTAL[2], 0.12 * a);
                    pen.band(r * 0.92, r, CRYSTAL[1], 0.45 * a);
                    for i in 0..12 {
                        let ang = i as f64 * TAU / 12.0 + hash(l.seed, i) * 0.2;
                        let mid = r * (0.45 + 0.2 * hash(l.seed, i + 30));
                        let bend = ang + (hash(l.seed, i + 60) - 0.5) * 0.5;
                        pen.line((r * 0.95 * ang.cos(), r * 0.95 * ang.sin()), (mid * bend.cos(), mid * bend.sin()), 0.05, CRYSTAL[0], 0.45 * a);
                    }
                    let ph = (secs / 1.6).fract();
                    pen.band(r * ph - 0.06, r * ph, CRYSTAL[0], 0.3 * (1.0 - ph as f32) * a);
                }
                // the shell ward: a scallop's ribs fanning out, its rim scalloped, water shining
                2 => {
                    pen.disc(r, mix(l.color, 0x062830, 0.4), 0.2 * a);
                    let ribs = 11;
                    for i in 0..ribs {
                        let ang = i as f64 * TAU / ribs as f64 + secs * 0.15;
                        pen.line((0.0, 0.0), (r * 0.9 * ang.cos(), r * 0.9 * ang.sin()), 0.09, mix(l.color, WHITE, 0.4), 0.3 * a);
                        let (mx, my) = (r * 0.92 * (ang + PI / ribs as f64).cos(), r * 0.92 * (ang + PI / ribs as f64).sin());
                        pen.disc_at(mx, my, r * 0.14, l.color, 0.35 * a);
                    }
                    pen.band(r * 0.95, r, 0xEAFBFF, 0.5 * a);
                    pen.disc(r * 0.18, 0xF6E8FF, 0.6 * a);
                    pen.disc(r * 0.1, WHITE, 0.8 * a);
                }
                // the shield generator: a lattice of hexes, a scan line sweeping round
                _ => {
                    pen.disc(r, mix(l.color, 0x002030, 0.5), 0.14 * a);
                    let s = 0.55;
                    let rows = (r / (s * 0.866)).ceil() as i32 + 1;
                    let cols = (r / (s * 1.5)).ceil() as i32 + 1;
                    for q in -cols..=cols {
                        for row in -rows..=rows {
                            let cx = q as f64 * s * 1.5;
                            let cy = row as f64 * s * 1.732 + if q % 2 != 0 { s * 0.866 } else { 0.0 };
                            let d = cx.hypot(cy);
                            if d > r - s * 0.6 {
                                continue;
                            }
                            let pulse = 0.5 + 0.5 * ((secs * 3.0 - d * 1.5).sin());
                            hex(pen, cx, cy, s * 0.92, l.color, (0.12 + 0.2 * pulse) as f32 * a);
                        }
                    }
                    let sweep = secs * 2.2;
                    for k in 0..8 {
                        let ang = sweep - k as f64 * 0.06;
                        pen.tri([pen.at(0.0, 0.0), pen.at(r, ang), pen.at(r, ang - 0.06)], l.color, 0.16 * (1.0 - k as f32 / 8.0) * a);
                    }
                    pen.band(r * 0.95, r, WHITE, 0.5 * a);
                }
            }
        }
        Kind::Haunt => {
            // a band of ghostly green along the way, its edges wavering
            let a = envelope(t, 0.1, 0.3) * fade;
            let (dx, dy) = (l.to.0 - l.x, l.to.1 - l.y);
            let len = dx.hypot(dy).max(0.01);
            let (nx, ny) = (-dy / len, dx / len);
            let steps = (len * 3.0) as i32 + 2;
            for i in 0..steps {
                let f = i as f64 / (steps - 1) as f64;
                let w = 0.5 + 0.18 * (secs * 4.0 + f * 9.0).sin();
                let (px, py) = (dx * f + nx * 0.12 * (secs * 3.0 + f * 7.0).sin(), dy * f + ny * 0.12 * (secs * 3.0 + f * 7.0).sin());
                pen.disc_at(px, py, w, SPECTRE_DARK, 0.18 * a);
                pen.disc_at(px, py, w * 0.6, l.color, 0.14 * a);
            }
            pen.line((0.0, 0.0), (dx, dy), 0.08, mix(l.color, WHITE, 0.6), 0.35 * a);
        }
        Kind::Glyphs => {
            let a = envelope(t, 0.1, 0.25) * fade;
            let r = l.r;
            pen.band(r * 0.9, r, SAND[1], 0.4 * a);
            pen.band(r * 0.55, r * 0.6, SAND[1], 0.3 * a);
            for i in 0..8 {
                let ang = i as f64 * TAU / 8.0 + secs * 1.6;
                glyph(pen, r * 0.76 * ang.cos(), r * 0.76 * ang.sin(), 0.16, i, SAND[0], 0.75 * a);
            }
        }
        Kind::Ailment => {
            // a sick little whirl under it, a notch for each effect it has come to
            let a = envelope(t, 0.1, 0.0) * fade;
            pen.disc(l.r * 0.95, mix(l.color, 0x081008, 0.55), 0.3 * a);
            pen.arms(l.r, 3, secs * 3.0, &[l.color, BREW[1]], 0.4 * a);
            for i in 0..=l.n {
                let ang = secs * 1.5 + i as f64 * TAU / 3.0;
                pen.disc_at(l.r * ang.cos(), l.r * ang.sin(), 0.11, AILMENTS[i as usize % 3], 0.85 * a);
            }
        }
        Kind::Pool => {
            // the cure spilt: a pool with a lapping edge, rings running out over it, the Doctor's
            // cross lit in its middle
            let a = envelope(t, 0.05, 0.0) * fade;
            let r = l.r * ease(secs / 0.35);
            let n = 40;
            let edge = |i: usize, k: f64| {
                let ang = i as f64 * TAU / n as f64;
                (r * k * (1.0 + 0.045 * (ang * 5.0 + secs * 2.0).sin() + 0.03 * (ang * 9.0 - secs * 3.1).sin()), ang)
            };
            let c = pen.pt(0.0, 0.0);
            for (k, rgb, alpha) in [(1.0, BREW[2], 0.34), (0.93, BREW[1], 0.22), (0.6, BREW[0], 0.12)] {
                for i in 0..n {
                    let (p, q) = (edge(i, k), edge(i + 1, k));
                    pen.tri([c, pen.at(p.0, p.1), pen.at(q.0, q.1)], rgb, alpha * a);
                }
            }
            for i in 0..n {
                let (p, q) = (edge(i, 1.0), edge(i + 1, 1.0));
                pen.line((p.0 * p.1.cos(), p.0 * p.1.sin()), (q.0 * q.1.cos(), q.0 * q.1.sin()), 0.08, BREW[0], 0.65 * a);
            }
            for k in 0..2 {
                let ph = (secs / 1.5 + k as f64 * 0.5).fract();
                pen.band(r * 0.95 * ph - 0.05, r * 0.95 * ph, WHITE, 0.35 * (1.0 - ph as f32) * a);
            }
            // a beat of the cross each time it heals
            let beat = 1.0 + 0.16 * (1.0 - (secs / 0.5).fract()).powi(3);
            let (long, wide) = (l.r * 0.34 * beat, l.r * 0.12 * beat);
            pen.disc(long * 1.45, 0xF4FFE4, 0.25 * a);
            for (w, h) in [(long, wide), (wide, long)] {
                pen.quad([upright(pen, -w - 0.05, -h - 0.05), upright(pen, w + 0.05, -h - 0.05), upright(pen, w + 0.05, h + 0.05), upright(pen, -w - 0.05, h + 0.05)], WHITE, 0.6 * a);
            }
            for (w, h) in [(long, wide), (wide, long)] {
                pen.quad([upright(pen, -w, -h), upright(pen, w, -h), upright(pen, w, h), upright(pen, -w, h)], 0xE8383C, 0.75 * a);
            }
            // bubbles swelling on it and gone
            for i in 0..9u64 {
                let ph = (secs * 0.9 + hash(l.seed, i)).fract();
                let round = (secs * 0.9 + hash(l.seed, i)) as u64;
                let (ang, d) = (hash(l.seed, i * 31 + round) * TAU, r * (0.35 + 0.55 * hash(l.seed, i * 17 + round + 5)));
                pen.disc_at(d * ang.cos(), d * ang.sin(), 0.05 + 0.13 * ph, BREW[0], 0.5 * (1.0 - ph as f32) * a);
            }
        }
        Kind::Lantern => {
            // its light on the ground, flickering, the jaws round it
            let a = envelope(t, 0.02, 0.0);
            let flick = 0.8 + 0.2 * (secs * 11.0).sin() * (secs * 7.3).cos();
            pen.disc(l.r * 0.5, CANDLE[2], (0.14 * flick) as f32 * a);
            pen.disc(l.r * 0.28, CANDLE[1], (0.18 * flick) as f32 * a);
            for i in 0..12 {
                let ang = i as f64 * TAU / 12.0;
                pen.tri([pen.at(0.78, ang - 0.14), pen.at(0.78, ang + 0.14), pen.at(0.5, ang)], 0xB8BECC, 0.8 * a);
            }
            pen.band(0.74, 0.84, 0x6A7080, 0.85 * a);
        }
        Kind::Grin => {
            // the lantern's face across the ground, brighter and wider as its time runs out
            let a = envelope(t, 0.1, 0.0);
            let r = l.r;
            let lit = (0.35 + 0.65 * t * (0.75 + 0.25 * (secs * 26.0).sin())) as f32 * a;
            pen.disc(r, 0x14200C, 0.34 * a);
            pen.band(r * 0.95, r, 0x9CF050, 0.7 * a);
            pen.band(r * 0.95 * t, r * 0.95 * t + 0.08, 0xF6FFD0, 0.6 * a);
            face_ground(pen, r * 0.72, 0x9CF050, 0xF6FFD0, lit);
        }
        Kind::Beam => {
            // the ground lit along the beam
            let a = beam_alpha(t);
            let reach = l.r * ease(t / 0.16);
            let (ux, uy) = (l.heading.cos(), l.heading.sin());
            for (w, rgb, alpha) in [(2.5, ATOMIC[3], 0.22), (1.5, ATOMIC[2], 0.3), (0.7, ATOMIC[1], 0.35)] {
                pen.line((0.0, 0.0), (ux * reach, uy * reach), w, rgb, alpha * a);
                pen.disc_at(ux * reach, uy * reach, w * 0.5, rgb, alpha * a);
            }
        }
        Kind::Shock => {
            // slabs of the ground tilting up in a ring as it runs out
            let e = ease(t);
            let inner = if l.n == 0 { 0.4 } else { l.r - 2.2 };
            let r = inner + (l.r - inner) * e;
            let a = (1.0 - t * t) as f32;
            let n = 18 + 7 * l.n as usize;
            pen.band((r - 0.9).max(0.0), r, ATOMIC[3], 0.3 * a);
            for i in 0..n {
                let ang = i as f64 * TAU / n as f64 + hash(l.seed, i as u64) * 0.08;
                let w = TAU / n as f64 * 0.42;
                let d = 0.45 + 0.4 * hash(l.seed, i as u64 + 40);
                pen.quad([pen.at(r - d, ang - w), pen.at(r, ang - w * 0.8), pen.at(r, ang + w * 0.8), pen.at(r - d, ang + w)], EARTH[i % 3], 0.75 * a);
                pen.quad([pen.at(r - 0.1, ang - w), pen.at(r + 0.06, ang - w), pen.at(r + 0.06, ang + w), pen.at(r - 0.1, ang + w)], ATOMIC[1], 0.8 * a);
            }
        }
        Kind::TidePull => {
            let a = envelope(t, 0.1, 0.3);
            pen.arms(l.r, 4, -secs * 3.5, &[l.color, 0xEAFBFF], 0.4 * a);
            pen.band(l.r * 0.93, l.r, 0xEAFBFF, 0.4 * a);
        }
        Kind::Brand => {
            // a skull seared into the ground in a ring of fire, glowing then charring
            let a = envelope(t, 0.05, 0.4) * fade;
            let r = l.r;
            let hot = mix(BRAND[1], 0x200404, t * 0.7);
            pen.band(r * 0.9, r, BRAND[1], 0.55 * a);
            pen.band(r * 0.72, r * 0.76, BRAND[0], 0.35 * a);
            for i in 0..12 {
                let ang = i as f64 * TAU / 12.0 + secs * 0.5;
                pen.tri([pen.at(r * 0.9, ang - 0.12), pen.at(r * 0.9, ang + 0.12), pen.at(r * 0.78, ang)], BRAND[1], 0.5 * a);
            }
            skull_ground(pen, r * 0.55, hot, 0.45 * a);
        }
        Kind::Jelly => {
            let a = envelope(t, 0.1, 0.5);
            let s = 0.32;
            hex(pen, 0.0, 0.0, s, HONEY[1], 0.55 * a);
            for i in 0..6 {
                let ang = i as f64 * TAU / 6.0 + PI / 6.0;
                hex(pen, s * 1.732 * ang.cos(), s * 1.732 * ang.sin(), s * 0.95, HONEY[1 + i % 2], 0.35 * a);
            }
        }
        Kind::Star => {
            // where it will land: a reticle closing in, a star turning in it
            let a = envelope(t, 0.15, 0.0);
            let r = l.r * (1.4 - 0.4 * t);
            pen.band(r * 0.9, r, l.color, 0.5 * a);
            star_ground(pen, r * 0.75, r * 0.32, secs * 1.5, l.color, 0.3 * a);
            pen.disc(r * 0.2 * t, WHITE, 0.5 * a);
        }
        Kind::Night => {
            // the dark round her, its own stars and lines between them
            let a = envelope(t, 0.1, 0.0) * fade;
            let r = l.r;
            pen.disc(r, NIGHT[0], 0.4 * a);
            pen.disc(r * 0.7, NIGHT[1], 0.2 * a);
            let mut prev: Option<(f64, f64)> = None;
            for i in 0..9 {
                let ang = hash(l.seed, i) * TAU + secs * 0.08;
                let d = r * (0.3 + 0.6 * hash(l.seed, i + 20));
                let (sx, sy) = (d * ang.cos(), d * ang.sin());
                if let Some(p) = prev.filter(|_| i % 3 != 0) {
                    pen.line(p, (sx, sy), 0.025, NIGHT[2], 0.25 * a);
                }
                let tw = 0.5 + 0.5 * (secs * 4.0 + i as f64 * 1.7).sin();
                star_ground_at(pen, sx, sy, 0.09 + 0.05 * tw, 0.03, 0.0, WHITE, (0.5 + 0.4 * tw) as f32 * a);
                prev = Some((sx, sy));
            }
            pen.band(r * 0.95, r, NIGHT[2], 0.3 * a);
        }
        Kind::Shroom => {
            let a = envelope(t, 0.08, 0.2) * fade;
            pen.disc(l.r, SPORE[2], 0.3 * a);
            for i in 0..6 {
                let ang = hash(l.seed, i) * TAU;
                let d = l.r * (0.4 + 0.5 * hash(l.seed, i + 9));
                pen.disc_at(d * ang.cos(), d * ang.sin(), 0.12, SPORE[1], 0.35 * a);
            }
        }
        Kind::Blight => {
            let a = envelope(t, 0.1, 0.3);
            pen.disc(0.55, SPORE[2], 0.25 * a);
            pen.band(0.5, 0.55, SPORE[1], 0.4 * a);
        }
        Kind::Refrain => {
            // spikes of ice standing out round the ring as it goes
            let e = ease(t);
            let r = l.r * (0.2 + 0.8 * e);
            let a = (1.0 - t) as f32;
            for i in 0..28 {
                let ang = i as f64 * TAU / 28.0;
                let len = 0.35 + 0.25 * hash(l.seed, i);
                pen.tri([pen.at(r - 0.1, ang - 0.05), pen.at(r - 0.1, ang + 0.05), pen.at(r + len, ang)], if i % 2 == 0 { WHITE } else { RIME[1] }, 0.7 * a);
            }
        }
        Kind::Chill => {
            let a = envelope(t, 0.1, 0.3);
            pen.band(0.55, 0.62, RIME[1], 0.45 * a);
            for i in 0..6 {
                let ang = i as f64 * TAU / 6.0 + secs * 0.5;
                pen.line((0.3 * ang.cos(), 0.3 * ang.sin()), (0.6 * ang.cos(), 0.6 * ang.sin()), 0.05, WHITE, 0.4 * a);
            }
        }
        Kind::Overclock => {
            // hazard stripes turning round its plate
            let a = envelope(t, 0.05, 0.1) * fade;
            let r = l.r * 1.1;
            for i in 0..16 {
                let ang = i as f64 * TAU / 16.0 + secs * 2.0;
                let c = if i % 2 == 0 { HEAT[1] } else { 0x201010 };
                pen.quad([pen.at(r, ang), pen.at(r, ang + TAU / 16.0), pen.at(r * 0.85, ang + TAU / 16.0 + 0.1), pen.at(r * 0.85, ang + 0.1)], c, 0.55 * a);
            }
            let glow = 0.5 + 0.5 * (secs * 10.0).sin();
            pen.disc(r * 0.6, HEAT[2], (0.12 + 0.1 * glow) as f32 * a);
        }
        Kind::Forge => {
            // the forge's runes turning round the item
            let a = envelope(t, 0.1, 0.3) * fade;
            let r = l.r;
            pen.band(r * 0.92, r, l.color, 0.55 * a);
            pen.band(r * 0.6, r * 0.65, mix(l.color, WHITE, 0.5), 0.45 * a);
            for i in 0..12 {
                let ang = i as f64 * TAU / 12.0 - secs * 0.9;
                glyph(pen, r * 0.8 * ang.cos(), r * 0.8 * ang.sin(), 0.12, i, mix(l.color, WHITE, 0.6), 0.7 * a);
            }
            if l.n == 1 || l.n == 2 {
                star_ground(pen, r * 0.55, r * 0.22, secs * 0.6, 0xFFD040, 0.35 * a);
            }
        }
        _ => {}
    }
}

/// The beam's strength over its life: at once, held, then thinning out.
fn beam_alpha(t: f64) -> f32 {
    (1.0 - ease((t - 0.45) / 0.55).powi(2)).clamp(0.0, 1.0) as f32
}

/// A point on the ground `x` across and `y` down the screen from the pen's spot, whichever way the
/// camera is turned.
fn upright(pen: &Pen, x: f64, y: f64) -> [f32; 2] {
    let (o, e, s) = (pen.pt(0.0, 0.0), pen.pt(1.0, 0.0), pen.pt(0.0, 1.0));
    let k = pen.cam.scale;
    let turn = |p: [f32; 2]| ((p[0] - o[0]) as f64 / k, (p[1] - o[1]) as f64 / k);
    let (e, s) = (turn(e), turn(s));
    pen.pt(x * e.0 + y * e.1, x * s.0 + y * s.1)
}

/// A jack-o'-lantern's face flat on the ground, `s` from its middle to its edge: `rgb` the cuts,
/// `hot` the light inside them.
fn face_ground(pen: &mut Pen, s: f64, rgb: u32, hot: u32, alpha: f32) {
    for (k, c, a) in [(1.0, rgb, 0.8), (0.6, hot, 0.9)] {
        for side in [-1.0, 1.0] {
            // a slanted eye
            let (ex, ey) = (side * s * 0.45, -s * 0.32);
            let p = |x: f64, y: f64| (ex + side * x * s * k, ey + y * s * k);
            let pts = [p(-0.28, 0.12), p(0.34, -0.24), p(0.22, 0.2)];
            pen.tri([upright(pen, pts[0].0, pts[0].1), upright(pen, pts[1].0, pts[1].1), upright(pen, pts[2].0, pts[2].1)], c, a * alpha);
        }
        // the grin: a crescent of teeth
        let n = 12;
        let at = |i: usize, low: bool| {
            let u = i as f64 / n as f64 * 2.0 - 1.0;
            let mid = 0.5 - 0.42 * u * u;
            let half = 0.2 * (1.0 - u * u * 0.8) * k;
            let tooth = if i % 2 == 0 { 0.4 } else { 1.0 };
            (u * s * 0.85, s * (mid + if low { half * tooth } else { -half * (1.4 - tooth) }))
        };
        for i in 0..n {
            let (a0, a1, b1, b0) = (at(i, false), at(i + 1, false), at(i + 1, true), at(i, true));
            pen.quad([upright(pen, a0.0, a0.1), upright(pen, a1.0, a1.1), upright(pen, b1.0, b1.1), upright(pen, b0.0, b0.1)], c, a * alpha);
        }
    }
}

/// An almond (an eye's outline) on the ground, `w` across and `h` high.
fn almond(pen: &mut Pen, w: f64, h: f64, rgb: u32, alpha: f32) {
    if h <= 0.01 {
        return;
    }
    let n = 16;
    let top: Vec<[f32; 2]> = (0..=n).map(|i| {
        let u = i as f64 / n as f64;
        pen.pt((u - 0.5) * 2.0 * w, -h * (PI * u).sin())
    }).collect();
    let bottom: Vec<[f32; 2]> = (0..=n).map(|i| {
        let u = i as f64 / n as f64;
        pen.pt((u - 0.5) * 2.0 * w, h * (PI * u).sin())
    }).collect();
    for i in 0..n {
        pen.quad([top[i], top[i + 1], bottom[i + 1], bottom[i]], rgb, alpha);
    }
}

/// A hexagon on the ground round (x, y), `s` from its middle to its corners.
fn hex(pen: &mut Pen, x: f64, y: f64, s: f64, rgb: u32, alpha: f32) {
    let c = pen.pt(x, y);
    for i in 0..6 {
        let (a0, a1) = (i as f64 * TAU / 6.0, (i + 1) as f64 * TAU / 6.0);
        pen.tri([c, pen.pt(x + s * a0.cos(), y + s * a0.sin()), pen.pt(x + s * a1.cos(), y + s * a1.sin())], rgb, alpha * 0.5);
        pen.line((x + s * a0.cos(), y + s * a0.sin()), (x + s * a1.cos(), y + s * a1.sin()), 0.04, rgb, alpha);
    }
}

/// A five-pointed star on the ground.
fn star_ground(pen: &mut Pen, ro: f64, ri: f64, spin: f64, rgb: u32, alpha: f32) {
    star_ground_at(pen, 0.0, 0.0, ro, ri, spin, rgb, alpha);
}

#[allow(clippy::too_many_arguments)]
fn star_ground_at(pen: &mut Pen, x: f64, y: f64, ro: f64, ri: f64, spin: f64, rgb: u32, alpha: f32) {
    let c = pen.pt(x, y);
    for i in 0..10 {
        let (a0, a1) = (spin + i as f64 * PI / 5.0, spin + (i + 1) as f64 * PI / 5.0);
        let (r0, r1) = if i % 2 == 0 { (ro, ri) } else { (ri, ro) };
        pen.tri([c, pen.pt(x + r0 * a0.sin(), y - r0 * a0.cos()), pen.pt(x + r1 * a1.sin(), y - r1 * a1.cos())], rgb, alpha);
    }
}

/// A glyph of the sands (or the forge's runes), one of four, at (x, y), `s` across.
fn glyph(pen: &mut Pen, x: f64, y: f64, s: f64, which: u64, rgb: u32, alpha: f32) {
    let w = 0.04;
    match which % 4 {
        // an ankh: a loop over a cross
        0 => {
            for i in 0..8 {
                let (a0, a1) = (i as f64 * TAU / 8.0, (i + 1) as f64 * TAU / 8.0);
                pen.line((x + s * 0.45 * a0.cos(), y - s * 0.6 + s * 0.45 * a0.sin()), (x + s * 0.45 * a1.cos(), y - s * 0.6 + s * 0.45 * a1.sin()), w, rgb, alpha);
            }
            pen.line((x, y - s * 0.15), (x, y + s), w, rgb, alpha);
            pen.line((x - s * 0.55, y + s * 0.1), (x + s * 0.55, y + s * 0.1), w, rgb, alpha);
        }
        // an eye
        1 => {
            pen.line((x - s, y), (x, y - s * 0.5), w, rgb, alpha);
            pen.line((x, y - s * 0.5), (x + s, y), w, rgb, alpha);
            pen.line((x - s, y), (x, y + s * 0.5), w, rgb, alpha);
            pen.line((x, y + s * 0.5), (x + s, y), w, rgb, alpha);
            pen.disc_at(x, y, s * 0.25, rgb, alpha);
        }
        // a pyramid
        2 => {
            pen.line((x - s, y + s * 0.7), (x, y - s * 0.8), w, rgb, alpha);
            pen.line((x, y - s * 0.8), (x + s, y + s * 0.7), w, rgb, alpha);
            pen.line((x - s, y + s * 0.7), (x + s, y + s * 0.7), w, rgb, alpha);
        }
        // the sun over water
        _ => {
            pen.disc_at(x, y - s * 0.3, s * 0.4, rgb, alpha);
            pen.line((x - s, y + s * 0.4), (x + s, y + s * 0.4), w, rgb, alpha);
            pen.line((x - s * 0.7, y + s * 0.75), (x + s * 0.7, y + s * 0.75), w, rgb, alpha);
        }
    }
}

/// A skull drawn flat on the ground, `s` its cranium's radius.
fn skull_ground(pen: &mut Pen, s: f64, rgb: u32, alpha: f32) {
    pen.disc_at(0.0, -s * 0.15, s, rgb, alpha);
    pen.quad([pen.pt(-s * 0.55, s * 0.5), pen.pt(s * 0.55, s * 0.5), pen.pt(s * 0.45, s * 1.15), pen.pt(-s * 0.45, s * 1.15)], rgb, alpha);
    pen.disc_at(-s * 0.4, 0.0, s * 0.28, 0x100202, alpha);
    pen.disc_at(s * 0.4, 0.0, s * 0.28, 0x100202, alpha);
    pen.tri([pen.pt(0.0, s * 0.3), pen.pt(-s * 0.12, s * 0.55), pen.pt(s * 0.12, s * 0.55)], 0x100202, alpha);
    for k in 0..4 {
        let tx = -s * 0.33 + k as f64 * s * 0.22;
        pen.line((tx, s * 0.75), (tx, s * 1.12), s * 0.05, 0x100202, alpha);
    }
}

/// Draws standing up off the ground: shapes in screen space round a point, sizes in tiles.
struct Up<'a> {
    cam: &'a Camera,
    r: &'a mut Renderer,
    dim: f32,
    /// How much bigger than its sizes in tiles a shape is drawn (the small creatures, to read at
    /// a glance).
    zoom: f64,
}

impl Up<'_> {
    /// Pixels a tile.
    fn k(&self) -> f32 {
        (self.cam.scale * self.zoom) as f32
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
        let k = self.k() as f64;
        [c[0] + ((dx * co - dy * s) * k) as f32, c[1] + ((dx * s + dy * co) * k) as f32]
    }

    /// A filled shape round `c` (its points in tiles, around its middle), turned by `rot`.
    fn shape(&mut self, c: [f32; 2], pts: &[(f64, f64)], rot: f64, rgb: u32, alpha: f32) {
        let n = pts.len();
        for i in 0..n {
            let (a, b) = (pts[i], pts[(i + 1) % n]);
            let (pa, pb) = (self.off(c, a.0, a.1, rot), self.off(c, b.0, b.1, rot));
            self.tri([c, pa, pb], rgb, alpha);
        }
    }

    fn ellipse(&mut self, c: [f32; 2], rx: f64, ry: f64, rot: f64, rgb: u32, alpha: f32) {
        let pts: Vec<(f64, f64)> = (0..18).map(|i| {
            let a = i as f64 * TAU / 18.0;
            (rx * a.cos(), ry * a.sin())
        }).collect();
        self.shape(c, &pts, rot, rgb, alpha);
    }

    fn disc(&mut self, c: [f32; 2], r: f64, rgb: u32, alpha: f32) {
        self.ellipse(c, r, r, 0.0, rgb, alpha);
    }

    /// A line between two screen points, `w` tiles wide.
    fn line(&mut self, a: [f32; 2], b: [f32; 2], w: f64, rgb: u32, alpha: f32) {
        let (dx, dy) = (b[0] - a[0], b[1] - a[1]);
        let len = (dx * dx + dy * dy).sqrt().max(1e-3);
        let h = (w * self.k() as f64 / 2.0) as f32;
        let (nx, ny) = (-dy / len * h, dx / len * h);
        self.quad([[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]], rgb, alpha);
    }

    #[allow(clippy::too_many_arguments)]
    fn star(&mut self, c: [f32; 2], ro: f64, ri: f64, points: usize, rot: f64, rgb: u32, alpha: f32) {
        let pts: Vec<(f64, f64)> = (0..points * 2).map(|i| {
            let r = if i % 2 == 0 { ro } else { ri };
            let a = i as f64 * PI / points as f64 - PI / 2.0;
            (r * a.cos(), r * a.sin())
        }).collect();
        self.shape(c, &pts, rot, rgb, alpha);
    }

    /// A glow: discs fading out from the middle.
    fn glow(&mut self, c: [f32; 2], r: f64, rgb: u32, alpha: f32) {
        for (k, a) in [(1.0, 0.12), (0.7, 0.18), (0.45, 0.25)] {
            self.disc(c, r * k, rgb, alpha * a);
        }
    }

    /// The screen's direction of a heading on the ground, from (x, y).
    fn dir(&self, x: f64, y: f64, z: f64, heading: f64) -> f64 {
        let a = self.at(x, y, z);
        let b = self.at(x + heading.cos(), y + heading.sin(), z);
        ((b[1] - a[1]) as f64).atan2((b[0] - a[0]) as f64)
    }
}

/// What a look draws standing up or flying.
fn air(up: &mut Up, l: &RealmLook, now: i32) {
    let t = l.t(now);
    let secs = (now - l.start) as f64 / 1000.0;
    let fz = l.z;
    let past = (now - l.start - l.ms).max(0) as f64 / tail(l.kind).max(1) as f64;
    let fade = (1.0 - past).clamp(0.0, 1.0) as f32;
    match l.kind {
        Kind::CubeFly => {
            if now >= l.start + l.ms {
                return;
            }
            let (x, y, z) = flight(l, t);
            let c = up.at(x, y, fz + z);
            up.glow(c, 0.45, CUBE_FACES[1], 1.0);
            cube(up, c, 0.24, secs * 9.0, 1.0);
        }
        Kind::Ailment => {
            // a skull turning sicklier over it, bubbles of the brew going round
            let a = envelope(t, 0.12, 0.0) * fade;
            let bob = 0.05 * (secs * 4.0).sin();
            let c = up.at(l.x, l.y, fz + 1.35 + bob);
            up.glow(c, 0.4, l.color, a);
            skull(up, c, 0.19, mix(l.color, WHITE, 0.45), mix(l.color, 0x100810, 0.8), a);
            for i in 0..4 {
                let ang = secs * 3.2 + i as f64 * TAU / 4.0;
                let b = up.at(l.x + 0.5 * ang.cos(), l.y + 0.5 * ang.sin(), fz + 0.55 + 0.25 * (secs * 2.0 + i as f64).sin());
                up.disc(b, 0.085, l.color, 0.85 * a);
                let shine = up.off(b, -0.025, -0.025, 0.0);
                up.disc(shine, 0.03, WHITE, 0.9 * a);
            }
        }
        Kind::Pool => {
            // little crosses rising off the cure
            let a = fade;
            for i in 0..7u64 {
                let clock = secs * 0.75 + hash(l.seed, i + 70);
                let (ph, round) = (clock.fract(), clock as u64);
                let (ang, d) = (hash(l.seed, i * 13 + round) * TAU, l.r * (0.2 + 0.65 * hash(l.seed, i * 7 + round + 3)));
                let c = up.at(l.x + d * ang.cos(), l.y + d * ang.sin(), fz + 0.15 + 1.3 * ph);
                let s = 0.12;
                let al = (ph / 0.15).min(1.0).min((1.0 - ph) / 0.4) as f32 * a;
                for (w, h) in [(s, s * 0.36), (s * 0.36, s)] {
                    up.shape(c, &[(-w - 0.03, -h - 0.03), (w + 0.03, -h - 0.03), (w + 0.03, h + 0.03), (-w - 0.03, h + 0.03)], 0.0, BREW[2], 0.8 * al);
                }
                for (w, h) in [(s, s * 0.36), (s * 0.36, s)] {
                    up.shape(c, &[(-w, -h), (w, -h), (w, h), (-w, h)], 0.0, BREW[0], al);
                }
            }
        }
        Kind::Lantern => {
            // it drops in, squashes and sits there grinning, rocking a little
            let land = ease(secs / 0.22);
            let squash = 1.0 + 0.22 * (1.0 - land) + 0.02 * (secs * 5.0).sin();
            let c = up.at(l.x, l.y, fz + 0.5);
            let flick = 0.75 + 0.25 * (secs * 11.0).sin() * (secs * 7.3).cos();
            up.glow(c, 0.75, CANDLE[2], flick as f32);
            jack(up, c, 0.46, squash, 0.07 * (secs * 2.3).sin(), flick as f32);
        }
        Kind::Sweet => {
            if now >= l.start + l.ms {
                return;
            }
            // the sweets one after another, tumbling
            for i in (0..l.n as usize).rev() {
                let ti = (t * 1.35 - i as f64 * 0.35 / l.n as f64).clamp(0.0, 1.0);
                if ti <= 0.0 || ti >= 1.0 {
                    continue;
                }
                let (x, y, z) = flight(l, ti);
                let w = 0.16 * (hash(l.seed, i as u64) - 0.5) * 4.0 * (ti * PI).sin();
                let c = up.at(x + w, y + w * 0.5, fz + z);
                candy(up, c, 0.12, secs * 8.0 + i as f64 * 1.3, SWEETS[i % 5]);
            }
        }
        Kind::Plates => {
            // the Kaiju's plates standing up behind the Knight, lit one by one from the outside in
            let rise = ease(t / 0.3);
            let c = up.at(l.x, l.y, fz + 0.55);
            up.glow(c, 0.6 + 0.9 * t, ATOMIC[2], t as f32 * fade);
            for (order, k) in [0i32, 4, 1, 3, 2].into_iter().enumerate() {
                let turn = (k - 2) as f64 * 0.52;
                let size = (0.62 - 0.1 * (k - 2).abs() as f64) * rise;
                let lit = ((t * 5.6 - order as f64) / 1.0).clamp(0.0, 1.0);
                let foot = up.off(c, 0.42 * turn.sin(), -0.42 * turn.cos(), 0.0);
                plate(up, foot, size, turn, lit, fade);
            }
        }
        Kind::Beam => {
            let a = beam_alpha(t);
            let reach = l.r * ease(t / 0.16);
            let (ux, uy) = (l.heading.cos(), l.heading.sin());
            let z = fz + 0.65;
            let (from, to) = (up.at(l.x + ux * 0.45, l.y + uy * 0.45, z), up.at(l.x + ux * reach, l.y + uy * reach, z));
            let thick = (1.0 + 0.12 * (secs * 60.0).sin()) * (0.35 + 0.65 * a as f64);
            for (w, rgb, alpha) in [(1.9, ATOMIC[3], 0.2), (1.25, ATOMIC[2], 0.45), (0.72, ATOMIC[1], 0.85), (0.34, WHITE, 1.0)] {
                up.line(from, to, w * thick, rgb, alpha * a);
                up.disc(from, w * thick * 0.55, rgb, alpha * a);
                up.disc(to, w * thick * 0.62, rgb, alpha * a);
            }
            // two strands of it winding round the core
            for s in [0.0, PI] {
                let mut prev: Option<[f32; 2]> = None;
                for i in 0..=26 {
                    let f = i as f64 / 26.0;
                    let off = 0.5 * thick * (f * 15.0 - secs * 30.0 + s).sin();
                    let d = 0.45 + (reach - 0.45).max(0.0) * f;
                    let p = up.at(l.x + ux * d - uy * off, l.y + uy * d + ux * off, z);
                    if let Some(q) = prev {
                        up.line(q, p, 0.08, ATOMIC[1], 0.9 * a);
                    }
                    prev = Some(p);
                }
            }
            up.star(to, 0.95 * thick, 0.3, 6, secs * 9.0, ATOMIC[1], 0.7 * a);
        }
        Kind::Tesseract => {
            // two cubes, one in the other, turning against each other and closing in
            let a = envelope(t, 0.15, 0.0) * fade;
            let c = up.at(l.x, l.y, fz + 0.7);
            let s = l.r * (0.9 - 0.55 * t * t);
            let spin = secs * (2.0 + 6.0 * t);
            up.glow(c, s * 1.4, l.color, a);
            let outer: Vec<[f32; 2]> = (0..4).map(|i| up.off(c, s * (spin + i as f64 * PI / 2.0).cos(), s * 0.7 * (spin + i as f64 * PI / 2.0).sin(), 0.0)).collect();
            let inner: Vec<[f32; 2]> = (0..4).map(|i| up.off(c, s * 0.5 * (-spin * 1.3 + i as f64 * PI / 2.0).cos(), s * 0.5 * 0.7 * (-spin * 1.3 + i as f64 * PI / 2.0).sin(), 0.0)).collect();
            // a second outer square higher, a second inner lower: a box seen in depth
            let lift = (s * 0.5 * up.k() as f64) as f32;
            let outer2: Vec<[f32; 2]> = outer.iter().map(|p| [p[0], p[1] - lift]).collect();
            let inner2: Vec<[f32; 2]> = inner.iter().map(|p| [p[0], p[1] - lift * 0.5]).collect();
            let w = 0.045;
            for sq in [&outer, &outer2, &inner, &inner2] {
                for i in 0..4 {
                    up.line(sq[i], sq[(i + 1) % 4], w, TESS_EDGE, 0.85 * a);
                }
            }
            for i in 0..4 {
                up.line(outer[i], outer2[i], w, l.color, 0.75 * a);
                up.line(inner[i], inner2[i], w, l.color, 0.75 * a);
                up.line(outer[i], inner[i], w * 0.8, l.color, 0.6 * a);
                up.line(outer2[i], inner2[i], w * 0.8, l.color, 0.6 * a);
            }
            for p in outer.iter().chain(outer2.iter()) {
                up.disc(*p, 0.05, WHITE, 0.9 * a);
            }
        }
        Kind::EyeOpen => {
            // an eye opening over the shielded player, staring, then closing as its bolt flies
            let open = ease(t / 0.3) * (1.0 - ease((t - 0.7) / 0.3));
            let c = up.at(l.x, l.y, fz + 1.35);
            eye(up, c, 0.34, open, l.color, 1.0);
        }
        Kind::AllSeeing => {
            let open = ease(t / 0.25) * (1.0 - ease((t - 0.8) / 0.2));
            let c = up.at(l.x, l.y, fz + 2.0 + 0.1 * (secs * 3.0).sin());
            up.glow(c, 0.9, l.color, envelope(t, 0.1, 0.2) * fade);
            eye(up, c, 0.55, open, l.color, fade);
        }
        Kind::Guard => {
            // crystals circling their Blademaster, rising and falling
            let a = envelope(t, 0.05, 0.0) * fade;
            let n = l.n.max(1) as usize;
            let mut order: Vec<(f64, usize)> = (0..n).map(|i| ((secs * 1.8 + i as f64 * TAU / n as f64).sin(), i)).collect();
            order.sort_by(|p, q| p.0.partial_cmp(&q.0).unwrap_or(std::cmp::Ordering::Equal));
            for (_, i) in order {
                let ang = secs * 1.8 + i as f64 * TAU / n as f64;
                let c = up.at(l.x + 0.8 * ang.cos(), l.y + 0.8 * ang.sin(), fz + 0.6 + 0.1 * (secs * 3.0 + i as f64).sin());
                up.glow(c, 0.35, CRYSTAL[1], a);
                crystal(up, c, 0.15, 0.36, a);
            }
        }
        Kind::Field => {
            match l.n {
                // the crystal wall: spires bursting up round its edge, shimmering
                1 => {
                    let a = fade;
                    let grow = ease(((now - l.start) as f64 / 260.0).min(1.0));
                    let n = (l.r * 4.5) as usize + 8;
                    let mut spires: Vec<(f32, usize)> = (0..n).map(|i| {
                        let ang = i as f64 * TAU / n as f64;
                        (up.at(l.x + l.r * ang.cos(), l.y + l.r * ang.sin(), fz)[1], i)
                    }).collect();
                    // the back ones first
                    spires.sort_by(|p, q| p.0.partial_cmp(&q.0).unwrap_or(std::cmp::Ordering::Equal));
                    for (_, i) in spires {
                        let ang = i as f64 * TAU / n as f64 + hash(l.seed, i as u64) * 0.08;
                        let h = (0.55 + 0.5 * hash(l.seed, i as u64 + 50)) * grow;
                        let base = up.at(l.x + l.r * ang.cos(), l.y + l.r * ang.sin(), fz);
                        let shine = 0.5 + 0.5 * (secs * 2.0 + i as f64 * 0.7).sin();
                        spire(up, base, 0.12 + 0.05 * hash(l.seed, i as u64 + 90), h, (0.55 + 0.25 * shine) as f32 * a);
                    }
                }
                // the shell ward: the shell's rim standing in a low wall of water
                2 => {
                    let a = 0.5 * fade;
                    let n = 40;
                    for i in 0..n {
                        let (a0, a1) = (i as f64 * TAU / n as f64, (i + 1) as f64 * TAU / n as f64);
                        let h = 0.25 + 0.08 * (secs * 3.0 + i as f64 * 0.8).sin();
                        let p0 = up.at(l.x + l.r * a0.cos(), l.y + l.r * a0.sin(), fz);
                        let p1 = up.at(l.x + l.r * a1.cos(), l.y + l.r * a1.sin(), fz);
                        let q0 = up.at(l.x + l.r * a0.cos(), l.y + l.r * a0.sin(), fz + h);
                        let q1 = up.at(l.x + l.r * a1.cos(), l.y + l.r * a1.sin(), fz + h);
                        up.quad([p0, p1, q1, q0], l.color, 0.25 * a);
                        up.line(q0, q1, 0.04, 0xEAFBFF, 0.6 * a);
                    }
                }
                // the shield generator: a curtain of light round its edge, bands rising up it
                _ => {
                    let a = fade;
                    let n = 48;
                    let h = 1.3;
                    for i in 0..n {
                        let (a0, a1) = (i as f64 * TAU / n as f64, (i + 1) as f64 * TAU / n as f64);
                        let p0 = up.at(l.x + l.r * a0.cos(), l.y + l.r * a0.sin(), fz);
                        let p1 = up.at(l.x + l.r * a1.cos(), l.y + l.r * a1.sin(), fz);
                        let q0 = up.at(l.x + l.r * a0.cos(), l.y + l.r * a0.sin(), fz + h);
                        let q1 = up.at(l.x + l.r * a1.cos(), l.y + l.r * a1.sin(), fz + h);
                        up.quad([p0, p1, q1, q0], l.color, 0.07 * a);
                        if i % 4 == 0 {
                            up.line(p0, q0, 0.02, l.color, 0.35 * a);
                        }
                        let band = (secs * 0.8 + i as f64 * 0.0).fract();
                        let b0 = up.at(l.x + l.r * a0.cos(), l.y + l.r * a0.sin(), fz + h * band);
                        let b1 = up.at(l.x + l.r * a1.cos(), l.y + l.r * a1.sin(), fz + h * band);
                        up.line(b0, b1, 0.05, WHITE, 0.4 * (1.0 - band as f32) * a);
                        up.line(q0, q1, 0.03, l.color, 0.5 * a);
                    }
                }
            }
        }
        Kind::Gunner => {
            // a ghost of the ship's crew: rising out of the floor, aiming, firing, fading
            let a = envelope((now - l.start) as f64 / 250.0, 1.0, 0.0) * (1.0 - ((now - l.start - (l.ms - 400)).max(0) as f32 / 400.0)).clamp(0.0, 1.0);
            let bob = 0.06 * (secs * 5.0).sin();
            let rise = ease(((now - l.start) as f64 / 250.0).min(1.0));
            let c = up.at(l.x, l.y, fz + 0.2 + 0.5 * rise + bob);
            let dir = up.dir(l.x, l.y, fz, l.heading);
            let fired = now - l.start >= l.ms - 650;
            ghost(up, c, dir, l.color, a, fired, secs);
        }
        Kind::CoinFly => {
            if now >= l.start + l.ms {
                return;
            }
            let (x, y, z) = flight(l, t);
            let c = up.at(x, y, fz + z);
            up.glow(c, 0.35, GOLD[1], 1.0);
            coin(up, c, 0.18, secs * 16.0, 1.0);
        }
        Kind::Loot => {
            if now >= l.start + l.ms {
                return;
            }
            // the cores, a few of them, flying in a little apart
            for i in 0..l.n.max(1) {
                let lag = i as f64 * 0.08;
                let tt = ((t - lag) / (1.0 - lag).max(0.2)).clamp(0.0, 1.0);
                let (x, y, z) = flight(l, tt);
                let c = up.at(x, y, fz + z + 0.15 * i as f64);
                up.glow(c, 0.28, l.color, 1.0);
                up.star(c, 0.13, 0.06, 4, secs * 6.0 + i as f64, mix(l.color, WHITE, 0.4), 1.0);
                up.disc(c, 0.04, WHITE, 1.0);
            }
        }
        Kind::SkullFly => {
            if now >= l.start + l.ms {
                return;
            }
            let (x, y, z) = flight(l, t);
            let c = up.at(x, y, fz + z);
            up.glow(c, 0.4, 0x9AF0FF, 1.0);
            skull(up, c, 0.19, BONE[1], 0x60E0FF, 1.0);
        }
        Kind::Curse => {
            let a = envelope(t, 0.1, 0.15);
            let c = up.at(l.x, l.y, fz + 1.35 + 0.06 * (secs * 4.0).sin());
            up.glow(c, 0.4, BRAND[1], a);
            skull(up, c, 0.15, BRAND[0], 0xFF2010, a);
        }
        Kind::JadeBind => {
            // two rings of jade turning round the enemy, one high, one low
            let a = envelope(t, 0.1, 0.25);
            for (h, dirn, rad) in [(0.25, 1.0, 0.5), (0.7, -1.0, 0.42)] {
                let n = 20;
                for i in 0..n {
                    let (a0, a1) = (secs * 2.0 * dirn + i as f64 * TAU / n as f64, secs * 2.0 * dirn + (i + 1) as f64 * TAU / n as f64);
                    let p0 = up.at(l.x + rad * a0.cos(), l.y + rad * a0.sin(), fz + h);
                    let p1 = up.at(l.x + rad * a1.cos(), l.y + rad * a1.sin(), fz + h);
                    up.line(p0, p1, 0.07, if i % 5 == 0 { JADE[0] } else { JADE[1] }, 0.75 * a);
                }
            }
        }
        Kind::Scales => {
            // dragon scales circling the Samurai, the near ones over the far
            let a = envelope(t, 0.05, 0.0) * fade;
            let n = l.n.max(1) as usize;
            let mut order: Vec<(f64, usize)> = (0..n).map(|i| ((secs * 1.2 + i as f64 * TAU / n as f64).sin(), i)).collect();
            order.sort_by(|p, q| p.0.partial_cmp(&q.0).unwrap_or(std::cmp::Ordering::Equal));
            for (_, i) in order {
                let ang = secs * 1.2 + i as f64 * TAU / n as f64;
                let c = up.at(l.x + 0.75 * ang.cos(), l.y + 0.75 * ang.sin(), fz + 0.5);
                scale(up, c, 0.19, ang.cos() * 0.4, a);
            }
        }
        Kind::Overclock => {
            // lightning crackling round the turret, new each tenth of a second
            let a = envelope(t, 0.03, 0.05) * fade;
            let frame = ((now - l.start) / 90) as u64;
            for k in 0..3u64 {
                let s = l.seed.wrapping_add(frame * 7 + k);
                let a0 = hash(s, 1) * TAU;
                let a1 = a0 + 0.8 + hash(s, 2) * 1.6;
                let pts: Vec<[f32; 2]> = (0..6).map(|i| {
                    let f = i as f64 / 5.0;
                    let ang = a0 + (a1 - a0) * f;
                    let rr = 0.45 + 0.15 * hash(s, 10 + i);
                    up.at(l.x + rr * ang.cos(), l.y + rr * ang.sin(), fz + 0.3 + 0.6 * hash(s, 20 + i))
                }).collect();
                for w in pts.windows(2) {
                    up.line(w[0], w[1], 0.06, HEAT[1], 0.5 * a);
                    up.line(w[0], w[1], 0.025, WHITE, 0.9 * a);
                }
            }
            let c = up.at(l.x, l.y, fz + 0.6);
            up.glow(c, 0.6 + 0.1 * (secs * 12.0).sin(), HEAT[1], a);
        }
        Kind::Hive | Kind::BeeFly => {
            if l.kind == Kind::BeeFly {
                if now >= l.start + l.ms {
                    return;
                }
                let (x, y, z) = flight(l, t);
                let c = up.at(x, y, fz + z + 0.3);
                let dir = up.dir(x, y, fz, (l.to.1 - l.y).atan2(l.to.0 - l.x));
                bee(up, c, dir, secs, 1.0);
                return;
            }
            let a = envelope(t, 0.05, 0.0) * fade;
            for i in 0..l.n.max(1) {
                let ph = i as f64 * TAU / l.n.max(1) as f64;
                let w = secs * (2.2 + 0.3 * i as f64) + ph;
                let (bx, by) = (l.x + l.r * w.cos(), l.y + l.r * 0.8 * (w * 1.6).sin());
                let z = fz + 0.7 + 0.2 * (w * 2.3).sin();
                let c = up.at(bx, by, z);
                let ahead = up.at(l.x + l.r * (w + 0.1).cos(), l.y + l.r * 0.8 * ((w + 0.1) * 1.6).sin(), z);
                let dir = ((ahead[1] - c[1]) as f64).atan2((ahead[0] - c[0]) as f64);
                bee(up, c, dir, secs + i as f64, a);
            }
        }
        Kind::Star => {
            if now >= l.start + l.ms {
                return;
            }
            let (x, y, z) = star_at(l, t);
            let c = up.at(x, y, fz + z);
            up.glow(c, 0.6, l.color, 1.0);
            up.star(c, 0.3, 0.13, 5, secs * 8.0, l.color, 1.0);
            up.star(c, 0.18, 0.08, 5, secs * 8.0, WHITE, 1.0);
        }
        Kind::Night => {
            // a crescent moon over her, stars round it
            let a = envelope(t, 0.12, 0.0) * fade;
            let c = up.at(l.x, l.y, fz + 2.1 + 0.06 * (secs * 2.0).sin());
            up.glow(c, 0.7, NIGHT[2], a);
            moon(up, c, 0.32, 0.4, a);
            for i in 0..5 {
                let ang = i as f64 * TAU / 5.0 + secs * 0.6;
                let p = up.off(c, 0.6 * ang.cos(), 0.35 * ang.sin(), 0.0);
                let tw = (0.5 + 0.5 * (secs * 5.0 + i as f64).sin()) as f32;
                up.star(p, 0.07, 0.025, 4, 0.0, WHITE, (0.4 + 0.6 * tw) * a);
            }
        }
        Kind::Shroom => {
            // a mushroom growing up out of the floor, swaying, withering at the end
            let grow = ease(((now - l.start) as f64 / 300.0).min(1.0));
            let a = fade;
            let sway = 0.12 * (secs * 2.5 + l.heading).sin();
            let base = up.at(l.x, l.y, fz);
            let top = up.at(l.x, l.y, fz + 0.55 * grow);
            let top = [top[0] + (sway * up.k() as f64 * 0.3) as f32, top[1]];
            up.line(base, top, 0.16 * grow, 0xE8E0C8, a);
            up.line(base, top, 0.07 * grow, WHITE, 0.5 * a);
            // its cap: a dome, spotted
            let cap: Vec<(f64, f64)> = (0..=12).map(|i| {
                let ang = PI + i as f64 * PI / 12.0;
                (0.32 * grow * ang.cos(), 0.24 * grow * ang.sin())
            }).chain([(0.3 * grow, 0.05 * grow), (-0.3 * grow, 0.05 * grow)]).collect();
            up.shape(top, &cap, sway * 0.5, SPORE_CAP, a);
            let inner: Vec<(f64, f64)> = cap.iter().map(|p| (p.0 * 0.8, p.1 * 0.8 - 0.02)).collect();
            up.shape(top, &inner, sway * 0.5, SPORE[1], a);
            for (dx, dy, r) in [(-0.13, -0.1, 0.045), (0.08, -0.15, 0.04), (0.17, -0.05, 0.035), (-0.02, -0.06, 0.03)] {
                let p = up.off(top, dx * grow, dy * grow, sway * 0.5);
                up.disc(p, r * grow, SPORE[0], a);
            }
            // eyes, glowing
            let e = up.off(top, 0.0, 0.08 * grow, 0.0);
            up.disc([e[0] - 0.08 * up.k(), e[1]], 0.03 * grow, 0xF0FF60, a);
            up.disc([e[0] + 0.08 * up.k(), e[1]], 0.03 * grow, 0xF0FF60, a);
        }
        Kind::Lash => {
            if now >= l.start + l.ms {
                return;
            }
            // a tendril of blight whipping out to the enemy
            let n = 10;
            let reach = ease(t);
            let mut prev = up.at(l.x, l.y, fz + 0.35);
            for i in 1..=n {
                let f = i as f64 / n as f64 * reach;
                let (dx, dy) = (l.to.0 - l.x, l.to.1 - l.y);
                let len = dx.hypot(dy).max(0.01);
                let wave = (f * 12.0 - secs * 20.0).sin() * 0.18 * (1.0 - f);
                let (px, py) = (l.x + dx * f - dy / len * wave, l.y + dy * f + dx / len * wave);
                let p = up.at(px, py, fz + 0.35 + 0.4 * (PI * f).sin());
                up.line(prev, p, 0.09 * (1.0 - 0.6 * f), SPORE[2], 1.0);
                up.line(prev, p, 0.04 * (1.0 - 0.5 * f), SPORE[1], 1.0);
                prev = p;
            }
        }
        Kind::Blight => {
            // spores circling the enemy, one for each stack
            let a = envelope(t, 0.1, 0.2);
            for i in 0..l.n.max(1) {
                let ang = secs * 2.5 + i as f64 * TAU / l.n.max(1) as f64;
                let c = up.at(l.x + 0.45 * ang.cos(), l.y + 0.45 * ang.sin(), fz + 0.6 + 0.12 * (secs * 4.0 + i as f64).sin());
                up.glow(c, 0.15, SPORE[1], a);
                up.disc(c, 0.07, SPORE_CAP, a);
                up.disc(c, 0.04, SPORE[0], a);
            }
        }
        Kind::Chill => {
            let a = envelope(t, 0.05, 0.3);
            let c = up.at(l.x, l.y, fz + 1.4 + 0.05 * (secs * 3.0).sin());
            up.glow(c, 0.3, RIME[1], a);
            snowflake(up, c, 0.2, secs * 0.8, a);
        }
        Kind::Forge => {
            // the line's sigil over the item, and its rank's stars turning round it
            let a = envelope(t, 0.1, 0.3) * fade;
            let c = up.at(l.x, l.y, fz + 1.6 + 0.2 * t);
            up.glow(c, 0.7, l.color, a);
            up.star(c, 0.28, 0.1, 4, secs * 2.0, mix(l.color, WHITE, 0.4), a);
            up.star(c, 0.14, 0.05, 4, -secs * 3.0, WHITE, a);
            let rank = l.heading as usize;
            for i in 0..rank {
                let ang = secs * 1.5 + i as f64 * TAU / rank.max(1) as f64;
                let p = up.off(c, 0.55 * ang.cos(), 0.25 * ang.sin(), 0.0);
                up.star(p, 0.09, 0.04, 5, 0.0, 0xFFD040, a);
            }
        }
        _ => {}
    }
}

/// A cube seen from a corner, turning: three faces, light, mid and dark.
fn cube(up: &mut Up, c: [f32; 2], s: f64, spin: f64, alpha: f32) {
    let v: Vec<(f64, f64)> = (0..6).map(|i| {
        let a = spin + i as f64 * PI / 3.0;
        (s * a.cos(), s * a.sin())
    }).collect();
    let faces = [(5, 0, 1), (1, 2, 3), (3, 4, 5)];
    for (k, (a, b, d)) in faces.iter().enumerate() {
        let pts = [(0.0, 0.0), v[*a], v[*b], v[*d]];
        let screen: Vec<[f32; 2]> = pts.iter().map(|p| up.off(c, p.0, p.1, 0.0)).collect();
        up.quad([screen[0], screen[1], screen[2], screen[3]], CUBE_FACES[k], alpha);
    }
    for i in 0..6 {
        let (a, b) = (up.off(c, v[i].0, v[i].1, 0.0), up.off(c, v[(i + 1) % 6].0, v[(i + 1) % 6].1, 0.0));
        up.line(a, b, 0.02, WHITE, 0.8 * alpha);
    }
}

/// An eye, `w` across, opened by `open` (0 shut, 1 wide).
fn eye(up: &mut Up, c: [f32; 2], w: f64, open: f64, color: u32, alpha: f32) {
    let open = open.clamp(0.0, 1.0);
    let h = w * 0.55 * open.max(0.06);
    let lid = |scale: f64| -> Vec<(f64, f64)> {
        let n = 12;
        let top = (0..=n).map(move |i| {
            let u = i as f64 / n as f64;
            ((u - 0.5) * 2.0 * w * scale, -h * scale * (PI * u).sin())
        });
        let bottom = (1..n).rev().map(move |i| {
            let u = i as f64 / n as f64;
            ((u - 0.5) * 2.0 * w * scale, h * scale * (PI * u).sin())
        });
        top.chain(bottom).collect()
    };
    up.glow(c, w * 1.3, color, alpha);
    up.shape(c, &lid(1.15), 0.0, EYE_DARK, alpha);
    up.shape(c, &lid(1.0), 0.0, 0xF4ECFF, alpha);
    if open > 0.25 {
        let ir = (h * 0.85).min(w * 0.45);
        up.disc(c, ir, color, alpha);
        up.disc(c, ir * 0.65, mix(color, EYE_DARK, 0.4), alpha);
        up.ellipse(c, ir * 0.22, ir * 0.55, 0.0, EYE_DARK, alpha);
        up.disc(up.off(c, -ir * 0.35, -ir * 0.35, 0.0), ir * 0.18, WHITE, alpha);
    }
    // its lashes
    for i in 0..5 {
        let u = 0.2 + i as f64 * 0.15;
        let from = up.off(c, (u - 0.5) * 2.0 * w * 1.1, -h * 1.1 * (PI * u).sin(), 0.0);
        let to = up.off(c, (u - 0.5) * 2.6 * w * 1.1, -h * 1.1 * (PI * u).sin() - w * 0.25, 0.0);
        up.line(from, to, 0.025, EYE_DARK, alpha);
    }
}

/// A crystal standing up: a long hexagon, its left side dark, its right light, a glint.
fn crystal(up: &mut Up, c: [f32; 2], w: f64, h: f64, alpha: f32) {
    let left = [(0.0, -h), (-w, -h * 0.45), (-w, h * 0.45), (0.0, h)];
    let right = [(0.0, -h), (w, -h * 0.45), (w, h * 0.45), (0.0, h)];
    let pts = |p: [(f64, f64); 4], up: &Up| -> [[f32; 2]; 4] { [up.off(c, p[0].0, p[0].1, 0.0), up.off(c, p[1].0, p[1].1, 0.0), up.off(c, p[2].0, p[2].1, 0.0), up.off(c, p[3].0, p[3].1, 0.0)] };
    let (l, r) = (pts(left, up), pts(right, up));
    up.quad(l, CRYSTAL[2], 0.9 * alpha);
    up.quad(r, CRYSTAL[1], 0.9 * alpha);
    up.line(up.off(c, w * 0.35, -h * 0.5, 0.0), up.off(c, w * 0.35, h * 0.2, 0.0), 0.025, WHITE, alpha);
    up.line(l[0], l[3], 0.015, CRYSTAL[0], 0.8 * alpha);
}

/// A crystal spire rising off `base`, `w` wide and `h` tall.
fn spire(up: &mut Up, base: [f32; 2], w: f64, h: f64, alpha: f32) {
    if h <= 0.02 {
        return;
    }
    let k = up.k() as f64;
    let top = [base[0], base[1] - (h * k) as f32];
    let l = [base[0] - (w * k) as f32, base[1] - (h * 0.2 * k) as f32];
    let r = [base[0] + (w * k) as f32, base[1] - (h * 0.2 * k) as f32];
    let bl = [base[0] - (w * 0.7 * k) as f32, base[1]];
    let br = [base[0] + (w * 0.7 * k) as f32, base[1]];
    up.quad([top, l, bl, base], CRYSTAL[2], alpha);
    up.quad([top, base, br, r], CRYSTAL[1], alpha);
    up.line(top, [base[0] + (w * 0.3 * k) as f32, base[1] - (h * 0.35 * k) as f32], 0.02, WHITE, alpha);
    up.glow([base[0], base[1] - (h * 0.5 * k) as f32], w * 2.0, CRYSTAL[1], alpha * 0.6);
}

/// The ghostly gunner, facing `dir` on the screen: a hooded wisp with a cannon, glowing eyes.
fn ghost(up: &mut Up, c: [f32; 2], dir: f64, color: u32, alpha: f32, fired: bool, secs: f64) {
    let light = mix(color, WHITE, 0.45);
    up.glow(c, 0.6, color, alpha);
    // its body: a teardrop, its tail wavering
    let mut body: Vec<(f64, f64)> = (0..=10).map(|i| {
        let a = PI + i as f64 * PI / 10.0;
        (0.24 * a.cos(), -0.12 + 0.24 * a.sin())
    }).collect();
    for i in 0..=6 {
        let f = i as f64 / 6.0;
        let x = 0.24 - 0.48 * f;
        let y = 0.32 + 0.08 * (secs * 9.0 + f * 9.0).sin() * (1.0 - (2.0 * f - 1.0).abs());
        body.push((x, y));
    }
    up.shape(c, &body, 0.0, color, 0.55 * alpha);
    let inner: Vec<(f64, f64)> = body.iter().map(|p| (p.0 * 0.7, p.1 * 0.7 - 0.03)).collect();
    up.shape(c, &inner, 0.0, light, 0.35 * alpha);
    // its tricorne
    let hat = [(-0.28, -0.3), (0.0, -0.46), (0.28, -0.3), (0.0, -0.24)];
    up.shape(up.off(c, 0.0, 0.0, 0.0), &hat, 0.0, SPECTRE_DARK, 0.85 * alpha);
    // its eyes
    for dx in [-0.08, 0.08] {
        up.disc(up.off(c, dx, -0.14, 0.0), 0.04, WHITE, alpha);
        up.disc(up.off(c, dx, -0.14, 0.0), 0.06, color, 0.5 * alpha);
    }
    // its cannon, kicked back once it's fired
    let kick = if fired { 0.08 } else { 0.0 };
    let (dx, dy) = (dir.cos(), dir.sin());
    let from = up.off(c, dx * (0.05 - kick), 0.08 + dy * (0.05 - kick), 0.0);
    let to = up.off(c, dx * (0.55 - kick), 0.08 + dy * (0.55 - kick), 0.0);
    up.line(from, to, 0.17, 0x1A2A24, 0.9 * alpha);
    up.line(from, to, 0.08, color, 0.5 * alpha);
    up.disc(to, 0.09, 0x1A2A24, 0.9 * alpha);
    up.disc(to, 0.05, light, 0.6 * alpha);
}

/// A coin flipping: an ellipse narrowing and widening as it turns.
fn coin(up: &mut Up, c: [f32; 2], r: f64, spin: f64, alpha: f32) {
    let w = r * spin.cos().abs().max(0.12);
    up.ellipse(c, w * 1.15, r * 1.15, 0.0, GOLD[2], alpha);
    up.ellipse(c, w, r, 0.0, GOLD[1], alpha);
    up.ellipse(c, w * 0.6, r * 0.6, 0.0, GOLD[0], alpha);
    if spin.cos() > 0.3 {
        up.disc(up.off(c, -w * 0.3, -r * 0.4, 0.0), r * 0.15, WHITE, alpha);
    }
}

/// A skull, `s` its cranium's radius, eyes burning `eyes`.
fn skull(up: &mut Up, c: [f32; 2], s: f64, rgb: u32, eyes: u32, alpha: f32) {
    up.disc(up.off(c, 0.0, -s * 0.2, 0.0), s * 1.08, 0x201A10, 0.6 * alpha);
    up.disc(up.off(c, 0.0, -s * 0.2, 0.0), s, rgb, alpha);
    up.shape(c, &[(-s * 0.55, s * 0.45), (s * 0.55, s * 0.45), (s * 0.45, s * 1.05), (-s * 0.45, s * 1.05)], 0.0, rgb, alpha);
    for dx in [-0.4, 0.4] {
        up.disc(up.off(c, s * dx, 0.0, 0.0), s * 0.3, 0x100804, alpha);
        up.disc(up.off(c, s * dx, 0.0, 0.0), s * 0.15, eyes, alpha);
    }
    up.shape(c, &[(0.0, s * 0.28), (-s * 0.12, s * 0.5), (s * 0.12, s * 0.5)], 0.0, 0x100804, alpha);
    for k in 0..3 {
        let x = -s * 0.22 + k as f64 * s * 0.22;
        up.line(up.off(c, x, s * 0.7, 0.0), up.off(c, x, s * 1.02, 0.0), s * 0.06, 0x100804, alpha);
    }
}

/// A dragon's scale, `s` across, tipped toward us by `tilt`.
fn scale(up: &mut Up, c: [f32; 2], s: f64, tilt: f64, alpha: f32) {
    let shape = [(-s, -s * 0.5), (0.0, -s * 0.75), (s, -s * 0.5), (s * 0.85, s * 0.3), (0.0, s * 1.15), (-s * 0.85, s * 0.3)];
    up.glow(c, s * 2.0, SCALE[1], alpha * 0.8);
    up.shape(c, &shape, tilt, SCALE[2], alpha);
    let inner: Vec<(f64, f64)> = shape.iter().map(|p| (p.0 * 0.75, p.1 * 0.75 - s * 0.05)).collect();
    up.shape(c, &inner, tilt, SCALE[1], alpha);
    up.line(up.off(c, 0.0, -s * 0.5, tilt), up.off(c, 0.0, s * 0.8, tilt), s * 0.18, SCALE[0], 0.8 * alpha);
}

/// A bee flying along `dir`: wings blurring, a striped body.
fn bee(up: &mut Up, c: [f32; 2], dir: f64, secs: f64, alpha: f32) {
    let flap = (secs * 60.0).sin();
    for side in [-1.0, 1.0] {
        let w = up.off(c, -0.02, -0.05, dir);
        up.ellipse(w, 0.08, 0.04 + 0.02 * flap.abs(), dir + side * 0.9, 0xF0FAFF, 0.6 * alpha);
    }
    up.ellipse(c, 0.11, 0.065, dir, 0x2A1A06, alpha);
    up.ellipse(c, 0.095, 0.05, dir, HONEY[1], alpha);
    for dx in [-0.02, 0.035] {
        up.line(up.off(c, dx, -0.05, dir), up.off(c, dx, 0.05, dir), 0.025, 0x1A1004, alpha);
    }
    up.disc(up.off(c, 0.1, 0.0, dir), 0.045, 0x1A1004, alpha);
    up.line(up.off(c, -0.1, 0.0, dir), up.off(c, -0.15, 0.0, dir), 0.02, 0x1A1004, alpha);
}

/// A crescent moon, `r` across, its horns to the left.
fn moon(up: &mut Up, c: [f32; 2], r: f64, thin: f64, alpha: f32) {
    let n = 16;
    for i in 0..n {
        let (a0, a1) = (-PI / 2.0 + i as f64 * PI / n as f64, -PI / 2.0 + (i + 1) as f64 * PI / n as f64);
        let o0 = up.off(c, r * a0.cos(), r * a0.sin(), PI);
        let o1 = up.off(c, r * a1.cos(), r * a1.sin(), PI);
        let i0 = up.off(c, r * thin * a0.cos(), r * a0.sin(), PI);
        let i1 = up.off(c, r * thin * a1.cos(), r * a1.sin(), PI);
        up.quad([o0, o1, i1, i0], 0xF4F0D8, alpha);
    }
    up.disc(up.off(c, -r * 0.6, -r * 0.2, 0.0), r * 0.08, 0xD8D0B0, alpha);
}

/// A snowflake: six arms, each branching.
fn snowflake(up: &mut Up, c: [f32; 2], r: f64, spin: f64, alpha: f32) {
    for i in 0..6 {
        let a = spin + i as f64 * TAU / 6.0;
        let tip = up.off(c, r * a.cos(), r * a.sin(), 0.0);
        up.line(c, tip, 0.035, WHITE, alpha);
        for (f, len) in [(0.45, 0.35), (0.7, 0.25)] {
            let m = up.off(c, r * f * a.cos(), r * f * a.sin(), 0.0);
            for side in [-0.7, 0.7] {
                let b = up.off(c, r * f * a.cos() + r * len * (a + side).cos(), r * f * a.sin() + r * len * (a + side).sin(), 0.0);
                up.line(m, b, 0.025, RIME[1], alpha);
            }
        }
    }
    up.disc(c, r * 0.15, WHITE, alpha);
}

/// The trap's jack-o'-lantern at `c`, `s` its half width: ribs, a stem, its face lit by `glow`.
fn jack(up: &mut Up, c: [f32; 2], s: f64, squash: f64, tilt: f64, glow: f32) {
    let (w, h) = (s * squash, s * 0.82 / squash);
    up.ellipse(c, w * 1.12, h * 1.12, tilt, GOURD[3], 1.0);
    for (dx, rx, rgb) in [(-0.62, 0.42, GOURD[1]), (0.62, 0.42, GOURD[2]), (-0.3, 0.46, GOURD[0]), (0.32, 0.46, GOURD[1]), (0.0, 0.36, GOURD[0])] {
        let p = up.off(c, dx * w, 0.0, tilt);
        up.ellipse(p, rx * w, h * (1.0 - 0.14 * f64::abs(dx)), tilt, rgb, if dx == 0.0 { 0.75 } else { 1.0 });
    }
    up.shape(c, &[(-0.1 * w, -0.95 * h), (-0.02 * w, -1.45 * h), (0.2 * w, -1.5 * h), (0.13 * w, -0.95 * h)], tilt, 0x4E8430, 1.0);
    // the face: dark cuts, the candle inside them
    for (k, rgb, a) in [(1.25, 0x2A0C04, 1.0), (0.68, mix(CANDLE[2], CANDLE[0], glow as f64), 1.0)] {
        for side in [-1.0, 1.0] {
            let e = up.off(c, side * 0.4 * w, -0.2 * h, tilt);
            up.shape(e, &[(-0.26 * side * w * k, 0.16 * h * k), (0.3 * side * w * k, -0.3 * h * k), (0.2 * side * w * k, 0.24 * h * k)], tilt, rgb, a);
        }
        let m = up.off(c, 0.0, 0.36 * h, tilt);
        let n = 8;
        let pt = |i: usize, low: bool| {
            let u = i as f64 / n as f64 * 2.0 - 1.0;
            let mid = -0.22 * u * u;
            let half = 0.24 * (1.0 - 0.7 * u * u) * k;
            let tooth = if i % 2 == 0 { 0.35 } else { 1.0 };
            (u * 0.66 * w * k.max(0.9), h * (mid + if low { half * tooth } else { -half * (1.35 - tooth) }))
        };
        for i in 0..n {
            let q = [pt(i, false), pt(i + 1, false), pt(i + 1, true), pt(i, true)].map(|p| up.off(m, p.0, p.1, tilt));
            up.quad(q, rgb, a);
        }
    }
}

/// A wrapped sweet at `c`: a striped ball, a twist of paper either side.
fn candy(up: &mut Up, c: [f32; 2], s: f64, rot: f64, rgb: u32) {
    for side in [-1.0, 1.0] {
        up.shape(up.off(c, side * s * 1.35, 0.0, rot), &[(-side * s * 0.6, 0.0), (side * s * 0.55, -s * 0.75), (side * s * 0.3, 0.0), (side * s * 0.55, s * 0.75)], rot, mix(rgb, WHITE, 0.45), 1.0);
    }
    up.disc(c, s * 1.12, mix(rgb, 0x201020, 0.6), 1.0);
    up.disc(c, s, rgb, 1.0);
    up.shape(c, &[(-s * 0.75, -s * 0.5), (-s * 0.35, -s * 0.85), (s * 0.75, s * 0.5), (s * 0.35, s * 0.85)], rot, WHITE, 0.9);
}

/// One of the Kaiju's plates standing at `foot`, `s` tall, leaning `turn`: dark, the light rising
/// up it as `lit` goes from 0 to 1.
fn plate(up: &mut Up, foot: [f32; 2], s: f64, turn: f64, lit: f64, alpha: f32) {
    if s <= 0.01 {
        return;
    }
    const LEAF: [(f64, f64); 11] = [(-0.16, 0.0), (-0.38, -0.22), (-0.3, -0.4), (-0.46, -0.58), (-0.24, -0.72), (0.0, -1.08), (0.24, -0.72), (0.46, -0.58), (0.3, -0.4), (0.38, -0.22), (0.16, 0.0)];
    let mid = up.off(foot, 0.48 * s * turn.sin(), -0.48 * s * turn.cos(), 0.0);
    let pts = |k: f64| LEAF.map(|(x, y)| (x * s * k, (y + 0.48) * s * k));
    if lit > 0.0 {
        up.glow(mid, s * 0.95, ATOMIC[2], lit as f32 * alpha);
    }
    up.shape(mid, &pts(1.12), turn, mix(0x0C1424, ATOMIC[2], lit), alpha);
    up.shape(mid, &pts(0.96), turn, mix(0x26384E, ATOMIC[2], lit), alpha);
    up.shape(mid, &pts(0.66), turn, mix(0x3A5470, ATOMIC[1], lit), alpha);
    up.shape(mid, &pts(0.34), turn, mix(0x52708C, WHITE, lit), alpha);
}

impl Particles {
    /// `--effect 2xx` for looks 81 to 103 and 127 to 129 (tests): each as the server would send it, on us or
    /// beside us.
    pub(super) fn test_realm(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let (mx, my) = (me.x as f32, me.y as f32);
        let fx = |pos1: (f32, f32), target: i32, r: f32, color: u32, duration: i32, object_type: u16| ShowEffect {
            effect_type: 41,
            target_object_id: target,
            pos1: bsk_proto::WorldPos { x: pos1.0, y: pos1.1 },
            pos2: bsk_proto::WorldPos { x: r, y: which as f32 },
            color: 0xFF00_0000 | color,
            duration,
            object_type,
            source_id: Some(me.id),
        };
        let beside = (mx + 2.5, my);
        let list: Vec<(i32, ShowEffect)> = match which {
            look::CUBES => vec![(0, fx(beside, -1, 2.5, 0x60C8FF, 0, 0)), (0, fx(beside, me.id, 0.0, 0x60C8FF, 250, 1))],
            look::TESSERACT => vec![(0, fx(beside, -1, 1.2, 0xB070FF, 1000, 0)), (1000, fx(beside, -1, 1.5, 0xB070FF, 0, 1))],
            look::EYE => vec![(0, fx((mx, my), me.id, 6.0, 0xC890FF, 1200, 1)), (1400, fx(beside, me.id, 0.0, 0xC890FF, 350, 0))],
            look::GUARD => vec![(0, fx((mx, my), me.id, 0.9, 0x9FE8FF, 6000, 5)), (1500, fx((mx, my), me.id, 0.9, 0x9FE8FF, 4500, 16 + 4)), (2500, fx((mx, my), me.id, 0.9, 0x9FE8FF, 3500, 16 + 3))],
            look::REALM_FIELD => vec![(0, fx((mx, my), me.id, 3.0, 0x9FE8FF, 4000, 1)), (4600, fx((mx, my), me.id, 3.5, 0x80E0D0, 4000, 2)), (9200, fx((mx, my), me.id, 3.0, 0x60F0FF, 4000, 3))],
            look::HAUNT => vec![(0, fx((mx, my), me.id, 6.0, 0x90FFC8, 3000, 0))],
            look::GUNNER => vec![(0, fx((mx, my + 1.0), me.id, 1.0, 0x90FFC8, 300, 0))],
            look::SAND => vec![(0, fx(beside, -1, 1.0, 0xE8C068, 0, 0)), (500, fx((mx, my), me.id, 1.5, 0xE8C068, 3000, 1))],
            look::COIN => vec![(0, fx(beside, me.id, 0.6, 0xFFD040, 450, 0)), (700, fx(beside, -1, 1.5, 0xFFD040, 0, 1))],
            look::TIDE_PULL => vec![(0, fx(beside, -1, 3.5, 0x80E0D0, 1000, 0))],
            look::BONE => vec![(0, fx(beside, me.id, 0.6, 0xE8E0C8, 500, 0)), (700, fx(beside, -1, 3.0, 0xFF4030, 900, 1)), (700, fx(beside, -1, 0.6, 0xFF4030, 3000, 2))],
            look::JADE => vec![(0, fx(beside, -1, 0.8, 0xD02848, 0, 0)), (400, fx(beside, -1, 0.8, 0x50E090, 3000, 1)), (400, fx((mx, my), me.id, 0.6, 0x50E090, 0, 2))],
            look::SCALES => vec![(0, fx((mx, my), me.id, 0.8, 0xE05030, 4000, 1)), (400, fx((mx, my), me.id, 0.8, 0xE05030, 4000, 3)), (800, fx((mx, my), me.id, 0.8, 0xE05030, 4000, 5))],
            look::BREATH => vec![(0, fx(beside, -1, 0.8, 0xE05030, 2000, 0))],
            look::SENTRY => vec![(0, fx(beside, -1, 1.0, 0xFF8A30, 3000, 0)), (3000, fx(beside, -1, 2.5, 0x60F0FF, 0, 1))],
            look::BEES => vec![(0, fx(beside, -1, 1.2, 0xFFC830, 4000, 48)), (800, fx(beside, me.id, 0.0, 0xFFC830, 250, 1))],
            look::JELLY => vec![(0, fx((mx, my), me.id, 0.9, 0xFFC830, 0, 0))],
            look::STAR => vec![(0, fx(beside, -1, 1.5, 0xFFF4C0, 1000, 0))],
            look::NIGHT => vec![(0, fx((mx, my), me.id, 2.5, 0x283070, 3000, 0)), (1200, fx((mx, my), me.id, 1.0, 0x283070, 0, 1))],
            look::SPORE => vec![(0, fx(beside, -1, 0.8, 0x9AD040, 4000, 0)), (1000, fx(beside, me.id, 0.0, 0x9AD040, 200, 1)), (300, fx(beside, -1, 0.7, 0x9AD040, 2000, 2 + 48))],
            look::FROST => vec![(0, fx((mx, my), me.id, 0.8, 0xB8E8FF, 3000, 0)), (600, fx((mx, my), me.id, 8.0, 0xB8E8FF, 0, 1))],
            look::FORGE => vec![(0, fx((mx, my), me.id, 1.5, 0x60C8FF, 1500, 2 + 16 * 4))],
            look::LOOT => vec![(0, fx(beside, me.id, 0.6, 0xB070FF, 700, 3))],
            look::CURE => vec![(0, fx(beside, -1, 4.0, 0x96E250, 0, 0)), (100, fx(beside, -1, 3.0, 0x96E250, 4000, 2)), (200, fx((mx, my), me.id, 0.7, 0x96E250, 2000, 1)), (2200, fx((mx, my), me.id, 0.7, 0x96E250, 2000, 5)), (4200, fx((mx, my), me.id, 0.7, 0x96E250, 2000, 9))],
            look::LANTERN => vec![(0, fx(beside, -1, 4.0, 0xFF9828, 10_000, 0)), (1500, fx(beside, -1, 4.0, 0xFF9828, 0, 1)), (1500, fx(beside, me.id, 0.0, 0xFF9828, 700, 4 + 8 * 5)), (1600, fx(beside, -1, 4.0, 0xFF9828, 1000, 2)), (2600, fx(beside, -1, 4.0, 0xFF9828, 0, 3))],
            look::TITAN => vec![(0, fx((mx, my), me.id, 1.0, 0x5AC8FF, 450, 0)), (450, fx((mx, my), me.id, 10.0, 0x5AC8FF, 600, 1 + 4 * 340)), (1700, fx((mx, my), me.id, 3.5, 0x5AC8FF, 700, 2)), (2100, fx((mx, my), me.id, 5.5, 0x5AC8FF, 700, 6)), (2500, fx((mx, my), me.id, 7.5, 0x5AC8FF, 700, 10))],
            _ => return,
        };
        for (at, e) in list {
            if at == 0 {
                self.relic(&e, world, now);
            } else {
                self.delayed.push((now + at, e));
            }
        }
    }
}
